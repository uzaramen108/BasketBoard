using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class TokenDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private Vector3 offset;
    private RectTransform myRect; // 🌟 [추가] 앵커 조작용 변수

    private void Awake()
    {
        myRect = GetComponent<RectTransform>(); // 🌟 [추가]
    }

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
        else
        {
            // 🌟 [추가] 드래그가 정상 종료되면 코트 패널 기준으로 앵커를 0~1 비율 박제함
            if (MoveUIManager.Instance != null && MoveUIManager.Instance.courtPanelRect != null)
            {
                RectTransform courtRect = MoveUIManager.Instance.courtPanelRect;

                // 현재 월드 좌표를 코트 기준 로컬 좌표로 변환
                Vector3 localPos = courtRect.InverseTransformPoint(transform.position);
                Vector2 normPos = CoordinateConverter.ToNormalizedPosition(courtRect, localPos);

                // 앵커 자체를 상대 비율 좌표로 변경하여 화면 전환에 대응
                myRect.anchorMin = normPos;
                myRect.anchorMax = normPos;
                myRect.anchoredPosition = Vector2.zero; // 오차 제로 정렬
            }
        }
    }
}