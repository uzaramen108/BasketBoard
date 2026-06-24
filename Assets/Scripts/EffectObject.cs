using UnityEngine;
using UnityEngine.EventSystems;

// 🚨 IPointerClickHandler 추가!
public class EffectObject : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerClickHandler
{
    public void OnPointerDown(PointerEventData eventData)
    {
        eventData.Use(); // 클릭 가로채기 (누를 때)

        if (MoveUIManager.Instance != null && MoveUIManager.Instance.isEditMode)
        {
            MoveUIManager.Instance.SelectEffect(gameObject);
        }
    }

    // 🌟 핵심 방패: 마우스를 뗄 때 클릭 이벤트가 코트(CourtPanel)로 새어나가서
    // OnCourtClicked가 억지로 실행되고 에러를 뿜는 것을 완벽 차단!
    public void OnPointerClick(PointerEventData eventData)
    {
        eventData.Use(); 
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (MoveUIManager.Instance != null && MoveUIManager.Instance.isEditMode)
        {
            transform.position = eventData.position;
        }
    }
}