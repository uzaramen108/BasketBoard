using UnityEngine;
using UnityEngine.UI;

public class StampUIButton : MonoBehaviour
{
    private void Start()
    {
        Button btn = GetComponent<Button>();
        Image img = GetComponent<Image>();

        if (btn != null && img != null)
        {
            // 인스펙터 대신 코드로 직접 클릭 이벤트 연결!
            btn.onClick.AddListener(() => 
            {
                if (MoveUIManager.Instance != null)
                {
                    MoveUIManager.Instance.ApplyStampToSelectedPlayer(img.sprite);
                }
            });
        }
    }
}