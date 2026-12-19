using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Unity Play Mode test for resource guests appearing and then
/// transitioning to the next guest.
///
/// Setup:
/// 1. Add this component to an active object in the test scene.
/// 2. Ensure Harry, Teacher, and SpriteCatalog exist under Resources/GuestData.
/// 3. Press F8 to start. Press Space twice to record each guest result.
/// </summary>
public sealed class GuestAppearanceTransitionTest : MonoBehaviour
{
    private const int TestDay = 1;
    private const string HarryResourcePath = "GuestData/Harry";
    private const string TeacherResourcePath = "GuestData/Teacher";
    private const string SpriteCatalogResourcePath = "GuestData/SpriteCatalog";

    [Header("Scene references")]
    [SerializeField] private GameFlow gameFlow;
    [SerializeField] private GuestView guestView;
    [SerializeField] private GuestInterviewController interviewController;

    

    [Header("Play Mode controls")]
    [SerializeField] private KeyCode startKey = KeyCode.F8;
    [SerializeField] private KeyCode advanceKey = KeyCode.Space;

    [Header("Test path")]
    [SerializeField] private bool simulateFirstGuestLeave = true;

    private readonly List<GuestData> testGuests = new List<GuestData>();
    private SpriteCatalog spriteCatalog;
    private int currentGuestIndex = -1;
    private bool testActive;






    private void OnEnable()
    {
        if (gameFlow == null)
            gameFlow = FindFirstObjectByType<GameFlow>();

        if (gameFlow == null)
        {
            Debug.LogError("[GuestTransitionTest] GameFlow를 찾지 못했습니다.", this);
            return;
        }

        gameFlow.DayStarted -= HandleDayStarted;
        gameFlow.DayStarted += HandleDayStarted;
        gameFlow.DayEnded -= HandleDayEnded;
        gameFlow.DayEnded += HandleDayEnded;
    }

    private void OnDisable()
    {
        if (gameFlow == null)
            return;

        gameFlow.DayStarted -= HandleDayStarted;
        gameFlow.DayEnded -= HandleDayEnded;
    }

    private void OnDestroy()
    {
        ClearGuestReferences();
    }

    private void Update()
    {
        if (Input.GetKeyDown(startKey))
            StartTransitionTest();

        if (Input.GetKeyDown(advanceKey))
            CompleteCurrentGuestAndAdvance();
    }

    private void StartTransitionTest()
    {
        if (gameFlow == null)
        {
            Debug.LogError("[GuestTransitionTest] Inspector에 GameFlow를 연결해 주세요.", this);
            return;
        }

        if (guestView == null)
            guestView = FindFirstObjectByType<GuestView>();

        if (guestView == null)
        {
            Debug.LogError("[GuestTransitionTest] Image 오브젝트에 GuestView를 추가해 주세요.", this);
            return;
        }

        if (gameFlow.IsDayRunning)
        {
            Debug.LogWarning("[GuestTransitionTest] 진행 중인 Day가 있어 테스트를 시작하지 않았습니다.", this);
            return;
        }

        if (interviewController == null)
            interviewController = FindFirstObjectByType<GuestInterviewController>();
        if (interviewController == null)
        {
            Debug.LogError("[GuestTransitionTest] GuestInterviewController를 찾지 못했습니다.", this);
            return;
        }

        testGuests.Clear();
        GuestData harry = Resources.Load<GuestData>(HarryResourcePath);
        GuestData teacher = Resources.Load<GuestData>(TeacherResourcePath);
        spriteCatalog = Resources.Load<SpriteCatalog>(SpriteCatalogResourcePath);

        if (harry == null || teacher == null)
        {
            Debug.LogError("[GuestTransitionTest] Resources/GuestData에서 Harry 또는 Teacher 에셋을 찾지 못했습니다.", this);
            return;
        }

        if (spriteCatalog == null)
        {
            Debug.LogError("[GuestTransitionTest] Resources/GuestData/SpriteCatalog 에셋을 찾지 못했습니다.", this);
            return;
        }

        testGuests.Add(harry);
        testGuests.Add(teacher);

        currentGuestIndex = -1;
        testActive = true;
        gameFlow.StartDay(TestDay, new List<GuestData>(testGuests));

        if (!gameFlow.IsDayRunning)
        {
            testActive = false;
            
            ClearGuestReferences();
            Debug.LogError("[GuestTransitionTest] Day 시작에 실패했습니다. GameFlow 상태를 확인해 주세요.", this);
        }
    }
    private void HandleDayStarted(int day, List<GuestData> guests)
    {
        if (!testActive || day != TestDay)
            return;

        testGuests.Clear();
        testGuests.AddRange(guests);
        currentGuestIndex = 0;
        ShowCurrentGuest();
    }

    private void CompleteCurrentGuestAndAdvance()
    {
        if (!testActive || gameFlow == null || !gameFlow.IsDayRunning)
            return;

        if (currentGuestIndex < 0 || currentGuestIndex >= testGuests.Count)
            return;

        if (interviewController != null && !interviewController.CanSubmitDecision)
        {
            Debug.LogWarning("[GuestTransitionTest] 티켓 수령과 답변 타이핑이 끝난 뒤 Space를 눌러 주세요.", this);
            return;
        }

        GuestData completedGuest = testGuests[currentGuestIndex];
        GuestData.Decision decision =
            simulateFirstGuestLeave && currentGuestIndex == 0
                ? GuestData.Decision.Left
                : GetCorrectDecision(completedGuest.type);

        if (decision == GuestData.Decision.Left)
            Debug.Log("[GuestTransitionTest] 첫 손님 이탈 경로를 모의합니다. (인내심 0% 상황)", this);

        gameFlow.ReportResult(completedGuest, decision);

        // ReportResult fires DayEnded synchronously for the final guest.
        if (!testActive)
            return;

        currentGuestIndex++;
        if (currentGuestIndex < testGuests.Count)
        {
            ShowCurrentGuest();
        }
        else
        {
            Debug.Log("[GuestTransitionTest] 마지막 손님 결과를 전달했습니다. DayEnded를 기다립니다.", this);
        }
    }

    private static GuestData.Decision GetCorrectDecision(GuestData.GuestType type)
    {
        switch (type)
        {
            case GuestData.GuestType.Human:
                return GuestData.Decision.Admit;
            case GuestData.GuestType.Monster:
                return GuestData.Decision.Capture;

            default:
                return GuestData.Decision.Left;
        }
    }

    private void ShowCurrentGuest()
    {
        if (currentGuestIndex < 0 || currentGuestIndex >= testGuests.Count)
            return;

        GuestData guest = testGuests[currentGuestIndex];
        if (guestView == null)
            guestView = FindFirstObjectByType<GuestView>();

        if (guestView == null)
        {
            Debug.LogError("[GuestTransitionTest] GuestView를 찾지 못했습니다.", this);
            return;
        }

        guestView.SetGuestData(guest, spriteCatalog);
        interviewController.BeginGuest(guest);
        Debug.Log(
            "[GuestTransitionTest] GuestView에 GuestData 전달: " + guest.id + " / " + guest.spriteName,
            this);
    }
    private void HandleDayEnded(int day, List<GuestResult> results)
    {
        if (!testActive || day != TestDay)
            return;

        bool passed = results != null && results.Count == testGuests.Count;
        if (passed)
        {
            for (int i = 0; i < testGuests.Count; i++)
            {
                if (results[i].guest != testGuests[i])
                {
                    passed = false;
                    break;
                }
            }
        }

        Debug.Log(passed
            ? "[GuestTransitionTest] PASS: 손님 결과가 예상 순서로 저장됨 - 캐릭터 전환은 화면에서 확인"
            : "[GuestTransitionTest] FAIL: 손님 수 또는 결과 순서가 예상과 다릅니다.", this);

        testActive = false;
        currentGuestIndex = -1;
        if (interviewController != null)
            interviewController.BeginGuest(null);
        
        ClearGuestReferences();
    }

    private void ClearGuestReferences()
    {
        testGuests.Clear();
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(12f, 12f, 420f, 135f), GUI.skin.box);
        GUILayout.Label($"Guest transition test | {startKey}: 시작 | {advanceKey}: 결과 입력/다음 손님");
        GUILayout.Label(simulateFirstGuestLeave ? "첫 손님: 이탈(인내심 0% 상황 모의)" : "첫 손님: 정상 판정" );

        if (testActive && currentGuestIndex >= 0 && currentGuestIndex < testGuests.Count)
        {
            GuestData guest = testGuests[currentGuestIndex];
            GUILayout.Label($"현재 손님: {currentGuestIndex + 1}/{testGuests.Count} - {guest.name} ({guest.type})");
            GUILayout.Label($"인사: {guest.firstLine}");
        }
        else
        {
            GUILayout.Label("대기 중 - F8을 눌러 Resources의 Harry와 Teacher를 시작하세요.");
        }

        GUILayout.EndArea();
    }
}
