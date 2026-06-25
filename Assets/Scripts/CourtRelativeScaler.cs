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
    
    // 🌟 추가: 부모에 있는 PlayerToken을 캐싱하고 사이즈 변경 완료 여부를 기억
    private PlayerToken parentToken;
    private bool isBallSizeChecked = false;

    void Awake()
    {
        myRect = GetComponent<RectTransform>();
        
        // 🌟 자신이 PlayerToken이거나 하위 오브젝트(HighlightGlow 등)일 경우 컴포넌트 확보
        parentToken = GetComponentInParent<PlayerToken>();

        // 인스펙터가 비어있다면 씬에서 자동으로 CourtPanel을 찾아 연결
        if (courtPanel == null)
        {
            GameObject foundCourt = GameObject.Find("CourtPanel");
            if (foundCourt != null)
            {
                courtPanel = foundCourt.GetComponent<RectTransform>();
            }
            else
            {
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
        if (courtPanel == null || myRect == null) return;

        // 🌟 농구공 예외 처리 로직 (이름이 배정된 순간 딱 한 번만 검사 후 락을 검!)
        if (!isBallSizeChecked && parentToken != null)
        {
            string pName = parentToken.rawName;
            string pNum = parentToken.rawNumber;

            // 토큰 데이터(이름/번호)가 세팅되었을 때만 판별 진행
            if (!string.IsNullOrEmpty(pName) || !string.IsNullOrEmpty(pNum))
            {
                if (pName == "Ball" || pNum == "Ball")
                {
                    // 🌟 내가 HighlightGlow라면 20, 본체라면 25 고정!
                    if (gameObject.name == "HighlightGlow")
                    {
                        n = 20f;
                    }
                    else
                    {
                        n = 25f;
                    }
                }
                isBallSizeChecked = true; // 공이든 일반 선수든, 검사를 마쳤으니 다신 이 if문을 안 탐!
            }
        }

        if (n <= 0) return;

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