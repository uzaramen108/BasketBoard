using UnityEngine;
using UnityEngine.UI;
using TMPro;  // ⭐ 이 줄 추가!

public class PlayerRow : MonoBehaviour
{
    public TextMeshProUGUI orderText;
    public Image iconImage;
    public Button editButton;
    public Button deleteButton;

    [HideInInspector] public string playerName = "";
    [HideInInspector] public string backNumber = "";
    [HideInInspector] public string playerPosition = "";
    [HideInInspector] public PlayerToken mySpawnedToken;

    private PlayerManager playerManager;

    public void Init(int order, Color teamColor, PlayerManager manager = null)
    {
        orderText.text = order.ToString();
        iconImage.color = teamColor;
        playerManager = manager;
    }

    // 🌟 매 프레임마다 스스로 구간 개수를 확인하여 버튼 활성화/비활성화
    private void Update()
    {
        if (deleteButton != null && MoveUIManager.Instance != null)
        {
            // 구간이 0개 초과면 버튼이 눌리지 않게(잠금) 설정!
            bool hasSegments = MoveUIManager.Instance.GetSegmentCount() > 0;
            deleteButton.interactable = !hasSegments;
        }
    }
}