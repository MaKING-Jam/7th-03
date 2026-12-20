using TMPro;
using UnityEngine;

// "남은 손님 5명" 팻말. 심사 화면과 튜토리얼이 같이 씀
public sealed class RemainingGuestsSign : MonoBehaviour
{
    private static readonly Vector2 Position = new Vector2(1662f, -780f); // 화면 왼쪽 위에서 팻말 가운데까지. 질문판과 버튼 사이
    private static readonly Vector2 Size = new Vector2(250f, 54f);

    private TMP_Text label;

    // 질문판의 제목 팻말을 복제해서 만듦. 따로 만든 그림이나 프리팹 수정이 필요 없음
    public static RemainingGuestsSign Create(Transform questionPanel)
    {
        Transform titlePlate = questionPanel != null ? questionPanel.Find("TitlePlate") : null;
        if (titlePlate == null)
        {
            Debug.LogWarning("QuestionPanel의 TitlePlate가 없어서 남은 손님 수를 표시하지 않음");
            return null;
        }

        GameObject plate = Instantiate(titlePlate.gameObject, questionPanel.parent, false);
        plate.name = "RemainingGuests";
        plate.transform.SetSiblingIndex(questionPanel.GetSiblingIndex() + 1);
        var rect = (RectTransform)plate.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = Size;
        rect.anchoredPosition = Position;

        var sign = plate.AddComponent<RemainingGuestsSign>();
        sign.label = plate.GetComponentInChildren<TMP_Text>(true);
        sign.label.fontStyle = FontStyles.Normal; // 질문 제목은 굵지만 여기는 보통 글씨
        RectTransform labelRect = sign.label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
        return sign;
    }

    // 0명이면 숨김
    public void Show(int count)
    {
        gameObject.SetActive(count > 0);
        label.text = $"남은 손님 {count}명";
    }
}
