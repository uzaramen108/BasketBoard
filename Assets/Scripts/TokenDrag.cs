using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class TokenDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private Vector3 offset;

    public void OnBeginDrag(PointerEventData eventData)
    {
        // 🌟 자네 로직 적용: 구간이 1개라도 있으면 행동 차단!
        if (MoveUIManager.Instance != null && MoveUIManager.Instance.GetSegmentCount() > 0) return;

        // 🌟 Input.mousePosition 삭제! eventData.position으로 에러 박멸
        offset = transform.position - new Vector3(eventData.position.x, eventData.position.y, 0);
        transform.SetAsLastSibling(); 
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (MoveUIManager.Instance != null && MoveUIManager.Instance.GetSegmentCount() > 0) return;

        // 마우스 위치를 안전하게 가져옴
        transform.position = new Vector3(eventData.position.x, eventData.position.y, 0) + offset;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (MoveUIManager.Instance != null && MoveUIManager.Instance.GetSegmentCount() > 0) return;

        // [이하 기존 코트 밖 삭제 로직 동일]
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        
        bool isOverCourt = false;
        foreach (RaycastResult result in results)
        {
            if (result.gameObject.name == "CourtPanel") 
            {
                isOverCourt = true;
                break;
            }
        }

        if (!isOverCourt)
        {
            Destroy(gameObject);
        }
    }
}