using UnityEngine;

public class TitleMenuManager : MonoBehaviour
{
    [Header("Menu Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject creditsPanel;

    private UnityEngine.UI.Button startButton;

    public void StartGame()
    {
        GameManager.LoadScene("Main");
    }

    private void OnDestroy()
    {
        if (startButton != null) startButton.onClick.RemoveListener(StartGame);
    }

    private void Start()
    {
        ShowMainMenu();
        foreach (var button in FindObjectsOfType<UnityEngine.UI.Button>(true))
        {
            if (button.name != "StartButton") continue;
            startButton = button;
            startButton.onClick.AddListener(StartGame);
            break;
        }
    }

    // 환경설정 열기
    public void OpenSettings()
    {
        mainMenuPanel.SetActive(false);
        creditsPanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    // 제작진 열기
    public void OpenCredits()
    {
        mainMenuPanel.SetActive(false);
        settingsPanel.SetActive(false);
        creditsPanel.SetActive(true);
    }

    // 타이틀 메뉴로 돌아가기
    public void ShowMainMenu()
    {
        settingsPanel.SetActive(false);
        creditsPanel.SetActive(false);
        mainMenuPanel.SetActive(true);
    }

    // 게임 종료
    public void QuitGame()
    {
        PlayerPrefs.Save();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
    }

    // ESC 키로 팝업 닫기
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (settingsPanel.activeSelf ||
                creditsPanel.activeSelf)
            {
                ShowMainMenu();
            }
        }
    }
}