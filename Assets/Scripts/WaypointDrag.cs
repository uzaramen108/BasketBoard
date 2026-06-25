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
        // 🌟 이 점의 주인이 '현재 선택된 선수'가 아니면 드래그 전면 무시!
        if (MoveUIManager.Instance != null && MoveUIManager.Instance.currentlySelectedToken != ownerToken) return;

        // 1. 마우스 위치로 점 이동 (절대 좌표)
        transform.position = new Vector3(eventData.position.x, eventData.position.y, 0);

        // 🌟 [핵심 복구] 선(PathLine)이 앵커 기준으로 그려지도록 진화했으므로, 
        // 점이 움직이는 즉시 앵커도 실시간으로 갱신해줘야 선이 고무줄처럼 따라붙습니다!
        if (MoveUIManager.Instance != null && MoveUIManager.Instance.courtPanelRect != null)
        {
            RectTransform courtRect = MoveUIManager.Instance.courtPanelRect;
            Vector3 localPos = courtRect.InverseTransformPoint(transform.position);
            Vector2 normPos = CoordinateConverter.ToNormalizedPosition(courtRect, localPos);

            myRect.anchorMin = normPos;
            myRect.anchorMax = normPos;
            myRect.anchoredPosition = Vector2.zero; // 오차 정렬
        }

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