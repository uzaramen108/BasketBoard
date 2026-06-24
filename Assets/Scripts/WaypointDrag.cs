using UnityEngine;
using UnityEngine.EventSystems;

public class WaypointDrag : MonoBehaviour, IDragHandler
{
    [HideInInspector] public PlayerToken ownerToken; // 이 점의 주인이 누구인지 기억

    public void OnDrag(PointerEventData eventData)
    {
        // 🌟 추가: 이 점의 주인이 '현재 선택된 선수'가 아니면 드래그 전면 무시!
        if (MoveUIManager.Instance != null && MoveUIManager.Instance.currentlySelectedToken != ownerToken) return;

        // 1. 마우스 위치로 점 이동
        transform.position = new Vector3(eventData.position.x, eventData.position.y, 0);

        // 2. 매니저에게 선(Line)을 다시 그리라고 실시간 보고!
        if (MoveUIManager.Instance != null && ownerToken != null)
        {
            MoveUIManager.Instance.RedrawLinesForPlayer(ownerToken);
        }
    }
}