using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class CourtRelativeScaler : MonoBehaviour
{
    [Header("--- 기준 코트 패널 ---")]
    [Tooltip("비워두면 씬에서 'CourtPanel'이라는 이름의 오브젝트를 자동으로 찾습니다.")]
    public RectTransform courtPanel;

    [Header("--- 크기 비율 (1/n) ---")]
    public float n = 10f;

    [Header("--- 형태 유지 설정 ---")]
    public bool keepPerfectCircle = true;

    private RectTransform myRect;

    void Awake()
    {
        myRect = GetComponent<RectTransform>();

        // 🌟 인스펙터가 비어있다면 씬에서 자동으로 CourtPanel을 찾아 연결
        if (courtPanel == null)
        {
            GameObject foundCourt = GameObject.Find("CourtPanel");
            if (foundCourt != null)
            {
                courtPanel = foundCourt.GetComponent<RectTransform>();
            }
            else
            {
                // 하이어라키 구조에 따라 못 찾을 경우를 대비해 Canvas 하위 탐색
                Canvas canvas = FindFirstObjectByType<Canvas>();
                if (canvas != null)
                {
                    Transform t = canvas.transform.Find("CourtPanel");
                    if (t != null) courtPanel = t.GetComponent<RectTransform>();
                }
            }
        }
    }

    void Start()
    {
        ScaleElement();
    }

    void LateUpdate()
    {
        ScaleElement();
    }

    private void ScaleElement()
    {
        if (courtPanel == null || myRect == null || n <= 0) return;

        float courtWidth = courtPanel.rect.width;
        float courtHeight = courtPanel.rect.height;

        if (keepPerfectCircle)
        {
            float targetSize = courtWidth / n;
            myRect.sizeDelta = new Vector2(targetSize, targetSize);
        }
        else
        {
            myRect.sizeDelta = new Vector2(courtWidth / n, courtHeight / n);
        }
    }
}