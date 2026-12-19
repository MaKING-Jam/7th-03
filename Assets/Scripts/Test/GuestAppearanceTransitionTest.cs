using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Unity Play Mode test for resource guests appearing and then
/// transitioning to the next guest.
///
/// Setup:
/// 1. Add this component to an active object in the test scene.
/// 2. Ensure Harry, Teacher, and SpriteCatalog exist under Resources/GuestData.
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
        gameFlow.ResultReported -= HandleResultReported;
        gameFlow.ResultReported += HandleResultReported;
    }

    private void OnDisable()
    {
        if (gameFlow == null)
            return;

        gameFlow.DayStarted -= HandleDayStarted;
        gameFlow.DayEnded -= HandleDayEnded;
        gameFlow.ResultReported -= HandleResultReported;
    }

    private void OnDestroy()
    {
        ClearGuestReferences();
    }

    private void Update()
    {
        if (Input.GetKeyDown(startKey))
            StartTransitionTest();
    }

    private void StartTransitionTest()
    {
        if (gameFlow == null)
        {
            Debug.LogError("[GuestTransitionTest] Inspector에 GameFlow를 연결해 주세요.", this);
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
        if (testGuests.Exists(guest => !guest.isMaster))
        {
            if (guestView == null) guestView = FindFirstObjectByType<GuestView>();
            if (guestView == null)
            {
                Debug.LogError("[GuestTransitionTest] GuestView is required for regular guests.", this);
                ClearGuestReferences();
                return;
            }
        }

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

    private void HandleResultReported(GuestResult result)
    {
        if (!testActive || gameFlow == null || !gameFlow.IsDayRunning
            || currentGuestIndex < 0 || currentGuestIndex >= testGuests.Count
            || result.guest != testGuests[currentGuestIndex]) return;

        currentGuestIndex++;
        if (currentGuestIndex >= testGuests.Count) return;
        interviewController.BeginGuest(null);
        if (guestView == null || guestView.Data == null)
        {
            ShowCurrentGuest();
            return;
        }
        guestView.PlayExit(() =>
        {
            if (testActive && gameFlow != null && gameFlow.IsDayRunning)
                ShowCurrentGuest();
        });
    }
    private void ShowCurrentGuest()
    {
        if (currentGuestIndex < 0 || currentGuestIndex >= testGuests.Count)
            return;

        GuestData guest = testGuests[currentGuestIndex];
        if (guest.isMaster)
        {
            // Master visuals are handled by the tutorial scene.
            if (guestView != null) guestView.SetGuestData(null);
            interviewController.BeginGuest(guest);
            return;
        }
        if (guestView == null)
            guestView = FindFirstObjectByType<GuestView>();

        if (guestView == null)
        {
            Debug.LogError("[GuestTransitionTest] GuestView를 찾지 못했습니다.", this);
            return;
        }

        guestView.SetGuestData(guest, spriteCatalog);
        guestView.PlayEnter(() =>
        {
            if (testActive && interviewController != null)
                interviewController.BeginGuest(guest);
        });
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
        if (guestView != null)
            guestView.PlayExit();
        
        ClearGuestReferences();
    }

    private void ClearGuestReferences()
    {
        testGuests.Clear();
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(12f, 12f, 420f, 135f), GUI.skin.box);
        GUILayout.Label($"Guest transition test | {startKey}: 시작");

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
