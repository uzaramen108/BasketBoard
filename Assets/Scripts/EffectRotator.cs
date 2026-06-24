using UnityEngine;
using UnityEngine.EventSystems;

public class EffectRotator : MonoBehaviour, IDragHandler
{
    private Transform effectBody;

    private void Start()
    {
        effectBody = transform.parent; 
        
        // 🚨 핵심: 생성되자마자는 무조건 숨김! (UI 패널 안이나 재생 중일 때 보이지 않게)
        gameObject.SetActive(false);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (effectBody == null) return;

        Vector2 dir = eventData.position - (Vector2)effectBody.position;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        effectBody.rotation = Quaternion.Euler(0, 0, angle - 90f); 
    }

    public void SetVisible(bool visible)
    {
        gameObject.SetActive(visible);
    }
}