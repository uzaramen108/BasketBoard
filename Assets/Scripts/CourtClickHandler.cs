using UnityEngine;
using UnityEngine.EventSystems;

public class CourtClickHandler : MonoBehaviour, IPointerClickHandler
{
    public void OnPointerClick(PointerEventData eventData)
    {
        // 매니저가 살아있고, 현재 편집 모드일 때만 클릭 좌표를 전달함!
        if (MoveUIManager.Instance != null && MoveUIManager.Instance.isEditMode)
        {
            MoveUIManager.Instance.OnCourtClicked(eventData.position);
        }
    }
}