using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class SpawnFromRoster : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public GameObject playerTokenPrefab; 
    private GameObject draggedToken; // 이름 변경: spawned -> dragged
    private Transform courtTransform;

    private void Start()
    {
        courtTransform = GameObject.Find("CourtPanel").transform;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        PlayerRow row = transform.parent.GetComponent<PlayerRow>();
        if (MoveUIManager.Instance != null && MoveUIManager.Instance.GetSegmentCount() > 0) return;
        if (row == null) return;

        // 🌟 이미 코트에 내 토큰이 있다면? 새로 만들지 않고 그걸 내 마우스로 소환!
        if (row.mySpawnedToken != null)
        {
            draggedToken = row.mySpawnedToken.gameObject;
        }
        else
        {
            // 없다면 새로 생성하고 Row에 끈으로 연결해 둠
            draggedToken = Instantiate(playerTokenPrefab, courtTransform);
            PlayerToken tokenScript = draggedToken.GetComponent<PlayerToken>();
            
            row.mySpawnedToken = tokenScript; // 끈 연결!
            tokenScript.SetTokenData(row.backNumber, row.playerName, row.playerPosition, row.iconImage.color);
        }
        
        // 마우스 위치로 이동시키고, 코트 맨 위로 표시되게 순서를 올림
        draggedToken.transform.position = eventData.position;
        draggedToken.transform.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (MoveUIManager.Instance != null && MoveUIManager.Instance.GetSegmentCount() > 0) return;
        if (draggedToken != null) draggedToken.transform.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        draggedToken = null; 
    }
}