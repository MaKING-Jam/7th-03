using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class DecisionController : MonoBehaviour
{
    [SerializeField] private Button admitButton;
    [SerializeField] private Button denyButton;
    [SerializeField] private Button captureButton;
    [SerializeField] private GameFlow gameflow;
    [SerializeField] private GuestInterviewController interviewController;

    public GuestData CurrentGuest => interviewController != null ? interviewController.CurrentGuest : null;

    private void Awake()
    {
        if (gameflow == null) gameflow = FindFirstObjectByType<GameFlow>();
        if (interviewController == null) interviewController = FindFirstObjectByType<GuestInterviewController>();
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
            {
                if (admitButton == null && button.name == "AdmitButton") admitButton = button;
                if (denyButton == null && button.name == "RejectButton") denyButton = button;
                if (captureButton == null && button.name == "CaptureButton") captureButton = button;
            }
        }
        Bind(admitButton, SubmitAdmit);
        Bind(denyButton, SubmitReject);
        Bind(captureButton, SubmitCapture);
        RefreshButtons();
    }

    private static void Bind(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null) return;
        if (button.targetGraphic != null) button.targetGraphic.raycastTarget = true;
        button.onClick.AddListener(action);
    }

    private void Update() => RefreshButtons();

    private void RefreshButtons()
    {
        bool enabled = gameflow != null && gameflow.IsDayRunning
            && interviewController != null && interviewController.CanSubmitDecision
            && CurrentGuest != null;
        if (admitButton != null) admitButton.interactable = enabled;
        if (denyButton != null) denyButton.interactable = enabled;
        if (captureButton != null) captureButton.interactable = enabled;
    }

    private void SubmitAdmit() => Submit(GuestData.Decision.Admit);
    private void SubmitReject() => Submit(GuestData.Decision.Reject);
    private void SubmitCapture() => Submit(GuestData.Decision.Capture);

    private void Submit(GuestData.Decision decision)
    {
        GuestData guest = CurrentGuest;
        if (guest == null || gameflow == null || !gameflow.IsDayRunning
            || interviewController == null || !interviewController.CanSubmitDecision) return;
        interviewController.NotifyDecisionStarted();
        RefreshButtons();
        gameflow.ReportResult(guest, decision);
    }

    private void OnDestroy()
    {
        if (admitButton != null) admitButton.onClick.RemoveListener(SubmitAdmit);
        if (denyButton != null) denyButton.onClick.RemoveListener(SubmitReject);
        if (captureButton != null) captureButton.onClick.RemoveListener(SubmitCapture);
    }
}
