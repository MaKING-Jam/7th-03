using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 누를 수 있을 때 마우스를 올리면 흰 테두리를 보여 줌. 티켓과 창구에 놓인 신문에 붙임
public class HoverOutline : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private GameObject outline;

    private Button button;
    private bool isHovered;

    private void Awake()
    {
        button = GetComponent<Button>();
    }

    private void OnEnable()
    {
        isHovered = false;
        outline.SetActive(false);
    }

    private void Update()
    {
        bool canClick = button == null || button.interactable;
        if (outline.activeSelf != (isHovered && canClick)) outline.SetActive(isHovered && canClick);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
    }
}
