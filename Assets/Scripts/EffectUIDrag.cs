using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class EffectUIDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public GameObject effectPrefabToSpawn; 
    private GameObject tempDragObj; 

    public void OnBeginDrag(PointerEventData eventData)
    {
        // 1. 패널 원본은 가만히 두고, 마우스 따라다닐 가짜 잔상만 생성
        tempDragObj = new GameObject("TempDragEffect");
        tempDragObj.transform.SetParent(GetComponentInParent<Canvas>().transform, false);
        
        Image img = tempDragObj.AddComponent<Image>();
        img.sprite = GetComponent<Image>().sprite;
        img.raycastTarget = false; 
        
        // 잔상 크기는 50x50으로 작게 보이도록 설정
        img.rectTransform.sizeDelta = new Vector2(50f, 50f);
        tempDragObj.transform.position = eventData.position;
    }

    public void OnDrag(PointerEventData eventData)
    {
        // 2. 가짜 잔상만 마우스를 따라다님 (원본은 EffectBox에 그대로 있음)
        if (tempDragObj != null) tempDragObj.transform.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        Destroy(tempDragObj); // 잔상 삭제

        if (MoveUIManager.Instance != null && MoveUIManager.Instance.courtPanelRect != null)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(MoveUIManager.Instance.courtPanelRect, eventData.position))
            {
                // 3. 코트 위에 진짜 프리팹 복제! (프리팹에 설정된 50x50 크기 유지)
                GameObject newEffect = Instantiate(effectPrefabToSpawn, MoveUIManager.Instance.courtPanelRect, false);
                newEffect.transform.position = eventData.position;
                
                // SetNativeSize()를 지웠으니 프리팹에 세팅된 크기(50x50)가 그대로 유지됨
                newEffect.GetComponent<Image>().sprite = GetComponent<Image>().sprite;
                
                newEffect.transform.SetAsLastSibling(); 
                MoveUIManager.Instance.AddEditEffect(newEffect);
                MoveUIManager.Instance.SelectEffect(newEffect);
            }
        }
    }
}