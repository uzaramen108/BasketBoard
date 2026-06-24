using UnityEngine;
using TMPro;

[RequireComponent(typeof(TMP_Text))]
public class TMPFontSync : MonoBehaviour
{
    [Header("--- 기준 텍스트 (Input) ---")]
    [Tooltip("이 텍스트의 크기와 폰트를 똑같이 따라갑니다. 비워두면 자동으로 Auto Size가 켜집니다.")]
    public TMP_Text referenceText;

    private TMP_Text myText;

    private void Awake()
    {
        // 내 오브젝트에 있는 TMP 컴포넌트를 자동으로 가져옴
        myText = GetComponent<TMP_Text>();
    }

    private void LateUpdate()
    {
        if (myText == null) return;

        if (referenceText != null)
        {
            // 🌟 기준 텍스트가 입력되어 있다면? 
            // 1. 내 Auto Size를 끄고 
            // 2. 기준 텍스트의 폰트와 크기를 실시간으로 복사!
            myText.enableAutoSizing = false;
            myText.font = referenceText.font;
            myText.fontSize = referenceText.fontSize;
        }
        else
        {
            // 🌟 기준 텍스트가 비어있다면?
            // 내 맘대로 내 상자 크기에 맞춰 Auto Size 켜기!
            if (!myText.enableAutoSizing)
            {
                myText.enableAutoSizing = true;
                myText.fontSizeMin = 10f;
                myText.fontSizeMax = 100f;
            }
        }
    }
}