using UnityEngine;
using UnityEngine.UI;

// 누를 수 있는 동안 살짝 커졌다 작아졌다 해서 눌러야 할 곳을 알려 줌. 튜토리얼의 티켓과 같은 움직임
[RequireComponent(typeof(Button))]
public class ClickPulse : MonoBehaviour
{
    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
    }

    private void Update()
    {
        if (!button.interactable) return; // 눌린 뒤에는 책상으로 옮기는 움직임을 방해하지 않음
        transform.localScale = Vector3.one * (1f + 0.02f * (1f + Mathf.Sin(Time.time * 5f)));
    }

    private void OnDisable()
    {
        transform.localScale = Vector3.one;
    }
}
