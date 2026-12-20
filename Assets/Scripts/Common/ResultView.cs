using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

// 노말엔딩이면 한 번 나오는 결과 화면. 왼쪽은 그동안의 정산, 오른쪽은 최종 등급
// 배드엔딩은 실패 뉴스(FailNewsView)로 끝나고, 실패 뉴스가 없을 때만 여기에 실패 이유를 보여 줌
public class ResultView : MonoBehaviour
{
    [Serializable]
    private class DayRow
    {
        public TMP_Text dayText;
        public TMP_Text performerText;
        public TMP_Text applauseText;
    }

    private const string TitleScene = "TitleScene";
    private const string ImageName = "admit_one_result.png";

    [SerializeField] private GameObject panel;

    [Header("왼쪽 정산")]
    [SerializeField] private List<DayRow> dayRows = new List<DayRow>();
    [SerializeField] private TMP_Text capturedText;
    [SerializeField] private TMP_Text wrongCaptureText;
    [SerializeField] private TMP_Text wrongAdmitText;
    [SerializeField] private TMP_Text wrongRejectText;
    [SerializeField] private TMP_Text leftText;
    [SerializeField] private TMP_Text totalText;

    [Header("오른쪽 등급")]
    [SerializeField] private TMP_Text gradeLabel;
    [SerializeField] private TMP_Text gradeText;
    [SerializeField] private TMP_Text commentText;
    [SerializeField] private GameObject buttonGroup; // 이미지로 저장할 때는 숨김
    [SerializeField] private Button saveButton;    // 노말엔딩에서만 보임
    [SerializeField] private Button restartButton; // 배드엔딩에서만 보임
    [SerializeField] private Button titleButton;

    private GameSession session;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void DownloadPng(byte[] data, int length, string fileName);
#endif

    private void Awake()
    {
        panel.SetActive(false);
        saveButton.onClick.AddListener(SaveImage);
        restartButton.onClick.AddListener(Restart);
        titleButton.onClick.AddListener(GoTitle);

        session = FindObjectOfType<GameSession>();
        if (session == null) Debug.LogError("씬에 GameSession이 없음. GameFlow 오브젝트에 추가해야 함");
        else session.GameEnded += OnGameEnded;
    }

    private void OnDestroy()
    {
        if (session != null) session.GameEnded -= OnGameEnded;
    }

    private void OnGameEnded(EndingType ending)
    {
        // 배드엔딩은 결과 화면 없이 실패 뉴스에서 끝남
        FailNewsView failNews = FindObjectOfType<FailNewsView>();
        DaySettlement last = session.GetComponent<Settlement>().Last;
        FailReason reason = last.IsFailed ? last.failReason : FailReason.LowScore; // 3일을 다 마쳤는데 배드엔딩이면 점수 부족
        if (ending == EndingType.Bad)
        {
            AudioManager.PlayBadEnding();
            if (failNews != null) failNews.Show(last.day, reason);
            else ShowResult();
        }
        else
        {
            ShowResult();
            AudioManager.PlayScoreResult();
        }
    }

    private void ShowResult()
    {
        Settlement settlement = session.GetComponent<Settlement>();
        Show(settlement.History, settlement.TotalApplause, settlement.FinalGrade);
    }

    private void Show(IReadOnlyList<DaySettlement> days, int total, string grade)
    {
        int captured = 0, wrongCapture = 0, wrongAdmit = 0, wrongReject = 0, left = 0;
        foreach (DaySettlement day in days)
        {
            captured += day.performerCount;
            wrongCapture += day.wrongCaptureCount;
            wrongAdmit += day.wrongAdmitCount;
            wrongReject += day.wrongRejectCount;
            left += day.leftCount;
        }

        for (int i = 0; i < dayRows.Count; i++)
        {
            bool hasDay = i < days.Count;
            dayRows[i].dayText.text = $"제{i + 1}일";
            dayRows[i].performerText.text = hasDay && days[i].performer != null ? days[i].performer.guestName : "-";
            dayRows[i].applauseText.text = hasDay ? days[i].total.ToString() : "-";
        }

        capturedText.text = $"{captured}명";
        wrongCaptureText.text = $"{wrongCapture}명";
        wrongAdmitText.text = $"{wrongAdmit}명";
        wrongRejectText.text = $"{wrongReject}명";
        leftText.text = $"{left}명";
        totalText.text = total.ToString();

        // 실패하면 그날로 게임이 끝나므로 마지막 날만 보면 됨
        DaySettlement lastDay = days[days.Count - 1];
        bool isBad = lastDay.IsFailed;
        gradeLabel.text = isBad ? "배드엔딩" : "최종 등급";
        gradeText.text = isBad ? "실패" : grade;
        commentText.text = GameDataLoader.LoadResultComment(isBad ? lastDay.failReason.ToString() : grade);
        saveButton.gameObject.SetActive(!isBad);
        restartButton.gameObject.SetActive(isBad);
        buttonGroup.SetActive(true);
        panel.SetActive(true);
    }

    private void SaveImage()
    {
        StartCoroutine(Capture());
    }

    // 버튼을 잠깐 숨기고 화면을 찍어서 저장
    private IEnumerator Capture()
    {
        buttonGroup.SetActive(false);
        GameMenu.SetButtonVisible(false);
        yield return new WaitForEndOfFrame();
        Texture2D image = ScreenCapture.CaptureScreenshotAsTexture();
        byte[] png = image.EncodeToPNG();
        Destroy(image);
        buttonGroup.SetActive(true);
        GameMenu.SetButtonVisible(true);

#if UNITY_WEBGL && !UNITY_EDITOR
        DownloadPng(png, png.Length, ImageName);
#else
        string path = Path.Combine(Application.persistentDataPath, ImageName);
        File.WriteAllBytes(path, png);
        Debug.Log($"결과 이미지 저장: {path}");
#endif
    }

    // 튜토리얼 없이 1일차부터 다시 시작
    private void Restart()
    {
        GameManager.FadeAction(() => { panel.SetActive(false); AudioManager.PlayForScreen("Day1"); session.StartNewGame(); });
    }

    // 타이틀 씬이 빌드 목록에 없으면 지금 씬을 처음부터 다시 시작
    private void GoTitle()
    {
        GameManager.LoadScene(TitleScene);
    }

    // 확인용: 예시 점수로 화면만 띄워 봄
    [ContextMenu("테스트: 노말엔딩 미리보기")]
    private void TestPreview()
    {
        List<GuestData> monsters = GameDataLoader.Load().guests.FindAll(g => g.type == GuestData.GuestType.Monster);
        var days = new List<DaySettlement>
        {
            new DaySettlement { day = 1, audienceCount = 4, performerCount = 1, newsBonus = 5, total = 55, performer = monsters[0] },
            new DaySettlement { day = 2, audienceCount = 5, performerCount = 2, wrongRejectCount = 1, total = 65, performer = monsters[1] },
            new DaySettlement { day = 3, audienceCount = 7, performerCount = 3, leftCount = 1, newsBonus = 5, total = 100, performer = monsters[2] }
        };
        Show(days, 220, "B");
    }

    [ContextMenu("테스트: 배드엔딩 미리보기")]
    private void TestBadPreview()
    {
        GuestData monster = GameDataLoader.Load().guests.Find(g => g.type == GuestData.GuestType.Monster);
        var days = new List<DaySettlement>
        {
            new DaySettlement { day = 1, audienceCount = 4, performerCount = 1, total = 50, performer = monster },
            new DaySettlement { day = 2, audienceCount = 6, performerCount = 1, wrongAdmitCount = 1, total = 70, failReason = FailReason.MonsterAdmitted }
        };
        Show(days, 120, "F");
    }
}
