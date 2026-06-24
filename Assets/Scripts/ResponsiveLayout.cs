using UnityEngine;
using UnityEngine.UI;

public class ResponsiveLayout : MonoBehaviour
{
    [Header("UI 패널 연결")]
    public RectTransform courtPanel;
    public RectTransform middleMenuPanel;
    public RectTransform bottomControlPanel;

    [Header("가로 모드 설정")]
    public float middleMenuHeightRatio = 0.1f; // 우측 메뉴바 높이 비율

    private bool isLandscape = false;
    private CanvasScaler canvasScaler;
    private Image courtImage;

    void Awake()
    {
        canvasScaler = GetComponentInParent<CanvasScaler>();
        if (courtPanel != null) courtImage = courtPanel.GetComponent<Image>();
    }

    void Start()
    {
        UpdateLayout();
    }

    void Update()
    {
        bool currentLandscape = Screen.width > Screen.height;
        if (isLandscape != currentLandscape)
        {
            isLandscape = currentLandscape;
            UpdateLayout();
        }
    }

    private void UpdateLayout()
    {
        if (isLandscape)
        {
            // 🌟 가로 모드 (자동 비율 계산 유지)
            if (canvasScaler != null) canvasScaler.matchWidthOrHeight = 1f;

            float courtAspectRatio = 1f;
            if (courtImage != null && courtImage.sprite != null)
                courtAspectRatio = courtImage.sprite.rect.width / courtImage.sprite.rect.height;

            float currentScreenRatio = (float)Screen.width / Screen.height;
            float calculatedCourtRatio = courtAspectRatio / currentScreenRatio;
            float finalCourtRatio = Mathf.Clamp(calculatedCourtRatio, 0.3f, 0.85f);

            SetRect(courtPanel, 0f, 0f, finalCourtRatio, 1f);
            SetRect(middleMenuPanel, finalCourtRatio, 1f - middleMenuHeightRatio, 1f, 1f);
            SetRect(bottomControlPanel, finalCourtRatio, 0f, 1f, 1f - middleMenuHeightRatio);
        }
        else
        {
            // 📱 세로 모드 (자네가 지시한 수치로 하드코딩!)
            if (canvasScaler != null) canvasScaler.matchWidthOrHeight = 0f;

            // 1. 코트 패널: X(0~1), Y(0.6~1)
            SetRect(courtPanel, 0f, 0.6f, 1f, 1f);

            // 2. 미들 메뉴: X(0~1), Y(0.55~0.6)
            SetRect(middleMenuPanel, 0f, 0.55f, 1f, 0.6f);

            // 3. 바텀 패널: X(0~1), Y(0~0.55)
            SetRect(bottomControlPanel, 0f, 0f, 1f, 0.55f);
        }
    }

    // 앵커와 사이즈를 깔끔하게 밀어버리는 헬퍼 함수
    private void SetRect(RectTransform rt, float minX, float minY, float maxX, float maxY)
    {
        if (rt == null) return;
        rt.anchorMin = new Vector2(minX, minY);
        rt.anchorMax = new Vector2(maxX, maxY);
        rt.sizeDelta = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;
    }
}