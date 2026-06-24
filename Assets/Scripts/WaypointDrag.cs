using UnityEngine;
using UnityEngine.EventSystems;

public class WaypointDrag : MonoBehaviour, IDragHandler, IEndDragHandler
{
    [HideInInspector] public PlayerToken ownerToken; // 이 점의 주인이 누구인지 기억
    private RectTransform myRect; // 🌟 [추가]

    private void Awake()
    {
        myRect = GetComponent<RectTransform>(); // 🌟 [추가]
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (MoveUIManager.Instance != null && MoveUIManager.Instance.currentlySelectedToken != ownerToken) return;

        // 1. 마우스 위치로 점 이동
        transform.position = new Vector3(eventData.position.x, eventData.position.y, 0);

        // 2. 매니저에게 선(Line)을 다시 그리라고 실시간 보고!
        if (MoveUIManager.Instance != null && ownerToken != null)
        {
            MoveUIManager.Instance.RedrawLinesForPlayer(ownerToken);
        }
    }
    // 🌟 [신설] 드래그가 끝날 때 딱 한 번 앵커 고정
    public void OnEndDrag(PointerEventData eventData)
    {
        if (MoveUIManager.Instance != null && MoveUIManager.Instance.courtPanelRect != null)
        {
            RectTransform courtRect = MoveUIManager.Instance.courtPanelRect;
            Vector3 localPos = courtRect.InverseTransformPoint(transform.position);
            Vector2 normPos = CoordinateConverter.ToNormalizedPosition(courtRect, localPos);

            myRect.anchorMin = normPos;
            myRect.anchorMax = normPos;
            myRect.anchoredPosition = Vector2.zero;
        }
    }
}