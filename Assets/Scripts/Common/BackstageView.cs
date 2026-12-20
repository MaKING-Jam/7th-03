using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 백스테이지 화면. 마우스를 올리거나 누른 카드가 빛나고, 공연 올리기를 누르면 확정
// 괴물 그림은 Resources/GuestData/SpriteCatalog에서 GuestData의 trueSpriteName으로 찾음
public class BackstageView : MonoBehaviour
{
    [Serializable]
    private class Card
    {
        public RectTransform root;
        public Button button;
        public Image glow;     // 골랐거나 마우스를 올렸을 때 보이는 빛
        public Image frame;
        public Image portrait; // 카드의 창 모양대로 잘려서 보임
        public TMP_Text nameText;
        public TMP_Text lineText;
    }

    private const string CatalogPath = "GuestData/SpriteCatalog";
    private static readonly Color Dimmed = new Color(0.45f, 0.45f, 0.45f);
    private const float CardGap = 560f;
    private const float PickedScale = 1.04f;
    private const float HoverScale = 1.02f;
    private const float WindowBottom = 196f; // 카드 아래에서 창 바닥까지의 거리

    [SerializeField] private GameObject panel;
    [SerializeField] private List<Card> cards = new List<Card>();
    [SerializeField] private Button newsButton;
    [SerializeField] private Button confirmButton;

    [Header("위쪽 안내")]
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private string chooseMessage = "오늘 밤의 무대에는 누구를 올리시겠습니까?";
    [SerializeField] private string onlyOneMessage = "오늘 무대에 설 수 있는 분은 한 명뿐이군요.";

    private Backstage backstage;
    private SpriteCatalog catalog;
    private List<BackstageLine> lines;
    private IReadOnlyList<GuestData> candidates;
    private int selected;
    private int hovered = -1; // 마우스가 올라간 카드. 없으면 -1

    private void Awake()
    {
        panel.SetActive(false);
        backstage = FindObjectOfType<Backstage>();
        if (backstage == null)
        {
            Debug.LogError("씬에 Backstage가 없음. GameFlow 오브젝트에 추가해야 함");
            return;
        }

        for (int i = 0; i < cards.Count; i++)
        {
            int index = i;
            cards[i].button.onClick.AddListener(() => Select(index));
        }
        newsButton.onClick.AddListener(OpenNewspaper);
        confirmButton.onClick.AddListener(Confirm);
        backstage.Opened += Show;
        backstage.Closed += Hide;
    }

    private void Update()
    {
        if (!panel.activeSelf) return;
        int index = FindHovered();
        if (index == hovered) return;
        hovered = index;
        Refresh();
    }

    private int FindHovered()
    {
        Newspaper newspaper = backstage.GetComponent<Newspaper>();
        if (GameManager.IsTransitioning || (newspaper != null && newspaper.IsOpen)) return -1;
        for (int i = 0; i < cards.Count && i < candidates.Count; i++)
            if (RectTransformUtility.RectangleContainsScreenPoint(cards[i].frame.rectTransform, Input.mousePosition, null)) return i;
        return -1;
    }

    private void OnDestroy()
    {
        if (backstage == null) return;
        backstage.Opened -= Show;
        backstage.Closed -= Hide;
    }

    private void Show(IReadOnlyList<GuestData> monsters)
    {
        catalog = Resources.Load<SpriteCatalog>(CatalogPath);
        lines = GameDataLoader.LoadBackstageLines();
        candidates = monsters;
        if (monsters.Count > cards.Count) Debug.LogError($"백스테이지 카드는 {cards.Count}장인데 괴물이 {monsters.Count}명임");

        // 몇 명이든 화면 가운데를 기준으로 같은 간격으로 놓음
        int count = Mathf.Min(monsters.Count, cards.Count);
        for (int i = 0; i < cards.Count; i++)
        {
            cards[i].root.gameObject.SetActive(i < count);
            if (i >= count) continue;
            cards[i].root.anchoredPosition = new Vector2((i - (count - 1) / 2f) * CardGap, cards[i].root.anchoredPosition.y);
            Fill(cards[i], monsters[i]);
        }

        selected = -1;
        hovered = -1;
        messageText.text = count == 1 ? onlyOneMessage : chooseMessage;
        Refresh();
        panel.SetActive(true);
        StageSound.PlayMusic(); // 공연이 끝날 때까지 이어짐

        Newspaper newspaper = backstage.GetComponent<Newspaper>();
        if (newspaper != null) newspaper.HideReopenButton(); // 창구에 놓인 신문이 괴물을 가리지 않게 함
    }

    private void Fill(Card card, GuestData monster)
    {
        card.nameText.text = monster.guestName;

        Sprite sprite = null;
        bool hasSprite = catalog != null && catalog.TryGet(monster.trueSpriteName, out sprite);
        if (!hasSprite) Debug.LogError($"SpriteCatalog에 그림이 없음: {monster.trueSpriteName}");
        card.portrait.sprite = sprite;
        card.portrait.enabled = hasSprite;

        // 높이와 위아래 위치는 CSV 값, 너비는 그림 비율대로
        if (!hasSprite) return;
        BackstageLine line = FindLine(monster);
        float height = line.height;
        card.portrait.rectTransform.anchoredPosition = new Vector2(0f, WindowBottom - line.moveDown);
        card.portrait.rectTransform.sizeDelta = new Vector2(height * sprite.rect.width / sprite.rect.height, height);
    }

    private BackstageLine FindLine(GuestData monster)
    {
        BackstageLine line = lines.Find(l => l.monsterId == monster.monsterId);
        return line ?? new BackstageLine { monsterId = monster.monsterId, line = "", pickedLine = "", height = 470 };
    }

    private void Select(int index)
    {
        selected = index;
        Refresh();
    }

    // 고른 카드와 마우스를 올린 카드는 빛나고 살짝 커지고 대사가 바뀜. 하나를 고르면 나머지는 어둡게
    private void Refresh()
    {
        for (int i = 0; i < cards.Count && i < candidates.Count; i++)
        {
            bool isPicked = i == selected;
            bool isHovered = i == hovered;
            Color color = selected < 0 || isPicked || isHovered ? Color.white : Dimmed;
            BackstageLine line = FindLine(candidates[i]);

            cards[i].glow.enabled = isPicked || isHovered;
            cards[i].frame.color = color;
            cards[i].portrait.color = color;
            cards[i].root.localScale = Vector3.one * (isPicked ? PickedScale : isHovered ? HoverScale : 1f);
            cards[i].lineText.text = isPicked || isHovered ? line.pickedLine : line.line;
        }
        confirmButton.gameObject.SetActive(selected >= 0);
    }

    private void Confirm()
    {
        if (selected >= 0) backstage.Pick(candidates[selected]);
    }

    private void OpenNewspaper()
    {
        Newspaper newspaper = backstage.GetComponent<Newspaper>();
        if (newspaper != null) newspaper.Open();
    }

    private void Hide()
    {
        panel.SetActive(false);
    }

#if UNITY_EDITOR
    // 확인용: Play 중 컴포넌트 우클릭 메뉴에서 실행. 공연 올리기를 누르면 그 괴물의 공연까지 보임
    [ContextMenu("테스트: 새 괴물 3명 보기")]
    private void TestNewMonsters()
    {
        if (backstage != null) backstage.Preview("M_MARGO", "M_JACK", "M_ROSALIN");
    }

    [ContextMenu("테스트: 괴물 1명만 보기")]
    private void TestOneMonster()
    {
        if (backstage != null) backstage.Preview("M_MARGO");
    }
#endif
}
