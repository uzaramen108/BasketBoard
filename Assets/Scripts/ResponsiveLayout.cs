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
            // 📱 세로 모드 (비율 자동 스캔 및 동적 할당)
            if (canvasScaler != null) canvasScaler.matchWidthOrHeight = 0f; // 가로(Width) 기준으로 맞춤

            float courtAspectRatio = 1f;
            if (courtImage != null && courtImage.sprite != null)
                courtAspectRatio = courtImage.sprite.rect.width / courtImage.sprite.rect.height;

            float currentScreenRatio = (float)Screen.width / Screen.height;
            
            // 🌟 핵심 마법: 화면 가로를 100% 쓸 때, 코트 원본 비율 유지를 위해 필요한 세로 높이 비율 계산!
            float calculatedCourtHeightRatio = currentScreenRatio / courtAspectRatio;
            
            // 코트가 너무 길쭉해서 아래 메뉴들을 다 밀어내고 화면 밖으로 쫓아내는 걸 방지 (최대 65%까지만 허용)
            float finalCourtHeightRatio = Mathf.Clamp(calculatedCourtHeightRatio, 0.3f, 0.65f);

            // 코트가 끝나는 밑단 Y좌표 (1에서 코트 높이 비율을 뺌)
            float portraitCourtBottom = 1f - finalCourtHeightRatio;
            
            // 미들 메뉴는 코트 바로 아래에서 5% 높이 차지
            float portraitMiddleBottom = portraitCourtBottom - 0.05f; 

            // 1. 코트 패널: 가로는 꽉 채우고(0~1), 세로는 계산된 비율만큼 정확히 차지함!
            SetRect(courtPanel, 0f, portraitCourtBottom, 1f, 1f);

            // 2. 미들 메뉴: 코트가 끝난 지점부터 아래로 5% 공간 차지
            SetRect(middleMenuPanel, 0f, portraitMiddleBottom, 1f, portraitCourtBottom);

            // 3. 바텀 컨트롤: 미들 메뉴 아래부터 바닥 끝까지 남은 공간 모조리 흡수!
            SetRect(bottomControlPanel, 0f, 0f, 1f, portraitMiddleBottom);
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