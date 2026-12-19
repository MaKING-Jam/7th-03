using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuManager : MonoBehaviour
{
    public GameObject menuPanel;

    void Start()
    {
        // 게임 시작 시 메뉴 숨기기
        menuPanel.SetActive(false);
    }

    public void OpenMenu()
    {
        // 메뉴 표시
        menuPanel.SetActive(true);

        // 게임 일시정지
        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        // 메뉴 숨기기
        menuPanel.SetActive(false);

        // 게임 다시 진행
        Time.timeScale = 1f;
    }

    public void RestartGame()
    {
        // 일시정지 해제
        Time.timeScale = 1f;

        // 현재 씬 다시 불러오기
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }
}