using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Displays the guests supplied by GameFlow after the morning newspaper closes.
[DisallowMultipleComponent]
public sealed class GuestQueueController : MonoBehaviour
{
    [SerializeField] private GameFlow gameFlow;
    [SerializeField] private GuestView guestView;
    [SerializeField] private GuestInterviewController interviewController;
    [SerializeField] private SpriteCatalog spriteCatalog;

    private List<GuestData> guests = new List<GuestData>();
    private GuestData currentGuest;
    private int index;
    private GuestShutter shutter;
    private Coroutine shutterRoutine;
    private GameObject remainingPlate; // 질문판 위의 "남은 손님 5명"
    private TMP_Text remainingText;

    // 포획 연출 중이면 true. 그동안 창구에 놓인 신문을 숨김
    public bool IsShutterMoving => shutterRoutine != null;

    private void OnEnable()
    {
        if (gameFlow == null || interviewController == null)
        {
            Debug.LogError("[GuestQueue] Connect GameFlow and GuestInterviewController.", this);
            return;
        }
        gameFlow.DayStarted += HandleDayStarted;
        gameFlow.ResultReported += HandleResultReported;
    }

    private void OnDisable()
    {
        if (shutterRoutine != null) StopCoroutine(shutterRoutine);
        shutterRoutine = null;
        if (gameFlow != null)
        {
            gameFlow.DayStarted -= HandleDayStarted;
            gameFlow.ResultReported -= HandleResultReported;
        }
        currentGuest = null;
    }

    private void HandleDayStarted(int day, List<GuestData> order)
    {
        guests = new List<GuestData>(order);
        index = 0;
        if (remainingPlate == null) BuildRemaining();
        ShowRemaining();
        ShowNext();
    }

    // 질문판의 제목 팻말을 복제해서 질문판 바로 위에 놓음. 따로 만든 그림이나 프리팹 수정이 필요 없음
    private void BuildRemaining()
    {
        Canvas canvas = interviewController.GetComponentInParent<Canvas>();
        if (canvas == null) return;

        RectTransform questionPanel = null;
        foreach (RectTransform item in canvas.GetComponentsInChildren<RectTransform>(true))
            if (item.name == "QuestionPanel") questionPanel = item;
        Transform titlePlate = questionPanel != null ? questionPanel.Find("TitlePlate") : null;
        if (titlePlate == null)
        {
            Debug.LogWarning("[GuestQueue] QuestionPanel의 TitlePlate가 없어서 남은 손님 수를 표시하지 않음", this);
            return;
        }

        remainingPlate = Instantiate(titlePlate.gameObject, questionPanel.parent, false);
        remainingPlate.name = "RemainingGuests";
        remainingPlate.transform.SetSiblingIndex(questionPanel.GetSiblingIndex() + 1);
        var rect = (RectTransform)remainingPlate.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(250f, 54f);
        rect.anchoredPosition = new Vector2(questionPanel.anchoredPosition.x + questionPanel.sizeDelta.x * 0.5f, -83f); // 인내심 막대와 같은 높이

        remainingText = remainingPlate.GetComponentInChildren<TMP_Text>(true);
        RectTransform label = remainingText.rectTransform;
        label.anchorMin = Vector2.zero;
        label.anchorMax = Vector2.one;
        label.offsetMin = label.offsetMax = Vector2.zero;
    }

    // 지금 창구에 있는 손님까지 포함한 수
    private void ShowRemaining()
    {
        if (remainingPlate == null) return;
        int count = guests.Count - index;
        remainingPlate.SetActive(count > 0);
        remainingText.text = $"남은 손님 {count}명";
    }

    private void ShowNext()
    {
        if (index >= guests.Count) return;
        GuestData guest = guests[index];
        currentGuest = guest;
        if (guest.isMaster)
        {
            interviewController.BeginGuest(guest);
            return;
        }

        if (guestView == null)
        {
            Debug.LogError("[GuestQueue] Regular guests require a GuestView.", this);
            return;
        }
        guestView.SetGuestData(guest, spriteCatalog);
        guestView.PlayEnter(() =>
        {
            if (this != null && isActiveAndEnabled && currentGuest == guest)
                interviewController.BeginGuest(guest);
        });
    }

    private void HandleResultReported(GuestResult result)
    {
        if (currentGuest == null || result.guest != currentGuest) return;
        currentGuest = null;
        interviewController.BeginGuest(null);
        index++;
        ShowRemaining();

        if (result.decision == GuestData.Decision.Capture && guestView != null && guestView.WindowRect != null)
        {
            if (!gameFlow.IsDayRunning) // 마지막 손님이면 바로 백스테이지로 넘어가서 셔터가 안 보임
            {
                guestView.SetGuestData(null);
                return;
            }
            if (shutter == null)
            {
                shutter = gameObject.AddComponent<GuestShutter>();
                shutter.Initialize(guestView.WindowRect);
            }
            shutterRoutine = StartCoroutine(ChangeWithShutter());
            return;
        }

        if (guestView == null || guestView.Data == null)
        {
            if (gameFlow.IsDayRunning) ShowNext();
            return;
        }
        System.Action afterExit = () =>
        {
            if (this != null && isActiveAndEnabled && gameFlow.IsDayRunning)
                ShowNext();
        };
        if (result.decision == GuestData.Decision.Reject || result.decision == GuestData.Decision.Left)
            guestView.PlayExitLeft(afterExit);
        else
            guestView.PlayExit(afterExit);
    }

    // 시민이든 괴물이든 바로 셔터를 닫고, 셔터가 다 올라가면 다음 손님이 걸어옴
    private IEnumerator ChangeWithShutter()
    {
        yield return shutter.Close();
        guestView.SetGuestData(null);
        yield return new WaitForSecondsRealtime(0.15f);
        yield return shutter.Open();
        shutterRoutine = null;
        if (gameFlow.IsDayRunning) ShowNext();
    }
}
