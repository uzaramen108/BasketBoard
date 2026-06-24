using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class PlayerToken : MonoBehaviour, IPointerClickHandler
{
    public TextMeshProUGUI numberText; 
    public TextMeshProUGUI nameText;   
    public Image tokenImage;           
    public GameObject highlightGlow;  

    [HideInInspector] public string playerID;
    [HideInInspector] public bool isEnemy = false; 

    [HideInInspector] public string rawNumber;
    [HideInInspector] public string rawName;
    [HideInInspector] public string rawPosition;
    [HideInInspector] public Color rawColor;

    private void Awake()
    {
        if (string.IsNullOrEmpty(playerID)) 
        {
            playerID = System.Guid.NewGuid().ToString();
        }

        if (rawColor.a == 0 && tokenImage != null) rawColor = tokenImage.color;
        if (string.IsNullOrEmpty(rawNumber) && numberText != null) rawNumber = numberText.text;
        if (string.IsNullOrEmpty(rawName) && nameText != null) rawName = nameText.text;
        if (string.IsNullOrEmpty(rawPosition)) rawPosition = "";

        // 🌟 코트에 수동 배치된 공인지 체크
        ApplyBallSettingsIfNeeded(); 
    } 

    private void Start()
    {
        SetHighlight(false);
    }

    public void SetTokenData(string number, string name, string position, Color color)
    {
        rawNumber = number;
        rawName = name;
        rawPosition = position;
        rawColor = color;

        numberText.text = number;
        tokenImage.color = color;

        if (string.IsNullOrEmpty(name)) nameText.text = "";
        else if (string.IsNullOrEmpty(position)) nameText.text = name;
        else nameText.text = $"{name}({position})";

        // 🌟 불러오기를 통해 생성된 공인지 체크
        ApplyBallSettingsIfNeeded(); 
    }

    // 🏀 추가: "Ball"일 때만 발동하는 전용 세팅 로직
    private void ApplyBallSettingsIfNeeded()
    {
        if (rawNumber == "Ball" || rawName == "Ball")
        {
            // 1. 글자 완전 투명화 및 클릭(Raycast) 방해 원천 차단
            if (numberText != null)
            {
                Color c = numberText.color;
                c.a = 0f; 
                numberText.color = c;
                numberText.raycastTarget = false;
            }
            if (nameText != null)
            {
                Color c = nameText.color;
                c.a = 0f;
                nameText.color = c;
                nameText.raycastTarget = false;
            }

            // 2. 크기 조절 (토큰 본체는 40x40)
            RectTransform myRect = GetComponent<RectTransform>();
            if (myRect != null) myRect.sizeDelta = new Vector2(45f, 45f);

            // 3. 하이라이트 크기 조절 (50x50)
            if (highlightGlow != null)
            {
                RectTransform highlightRect = highlightGlow.GetComponent<RectTransform>();
                if (highlightRect != null) highlightRect.sizeDelta = new Vector2(50f, 50f);
            }
        }
    }

    public void SetHighlight(bool isOn)
    {
        if (highlightGlow != null) highlightGlow.SetActive(isOn);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (MoveUIManager.Instance != null && MoveUIManager.Instance.isEditMode)
        {
            MoveUIManager.Instance.SelectPlayerToken(this);
        }
    }
}