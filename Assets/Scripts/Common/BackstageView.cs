using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 백스테이지 화면. 카드를 누르면 그 카드만 빛나고, 공연 올리기를 누르면 확정
// 괴물 그림은 Resources/GuestData/SpriteCatalog에서 GuestData의 trueSpriteName으로 찾음
public class BackstageView : MonoBehaviour
{
    [Serializable]
    private class Card
    {
        public RectTransform root;
        public Button button;
        public Image glow;     // 골랐을 때만 보이는 빛
        public Image frame;
        public Image portrait; // 카드의 창 모양대로 잘려서 보임
        public TMP_Text nameText;
        public TMP_Text lineText;
    }

    private const string CatalogPath = "GuestData/SpriteCatalog";
    private static readonly Color Dimmed = new Color(0.45f, 0.45f, 0.45f);
    private const float CardGap = 560f;
    private const float PickedScale = 1.04f;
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
        messageText.text = count == 1 ? onlyOneMessage : chooseMessage;
        Refresh();
        panel.SetActive(true);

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

    // 고른 카드만 빛나고 살짝 커짐. 나머지는 어둡게
    private void Refresh()
    {
        for (int i = 0; i < cards.Count && i < candidates.Count; i++)
        {
            bool isPicked = i == selected;
            Color color = selected < 0 || isPicked ? Color.white : Dimmed;
            BackstageLine line = FindLine(candidates[i]);

            cards[i].glow.enabled = isPicked;
            cards[i].frame.color = color;
            cards[i].portrait.color = color;
            cards[i].root.localScale = Vector3.one * (isPicked ? PickedScale : 1f);
            cards[i].lineText.text = isPicked ? line.pickedLine : line.line;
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
}
