using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

public class SegmentRow : MonoBehaviour
{
    [Header("UI 연결")]
    public TextMeshProUGUI segmentNumberText;
    public CanvasGroup playBtnGroup;     
    public CanvasGroup deleteBtnGroup;   
    
    [Header("버튼 연결")]
    public Button playBtn;   
    public Button editBtn;   
    public Button deleteBtn; 
    public Button leftPanelButton;

    [HideInInspector] public bool hasData = false;
    [HideInInspector] public bool isPlaying = false;
    
    public Dictionary<PlayerToken, MovementData> segmentData = new Dictionary<PlayerToken, MovementData>();
    public string savedTimeText = "";

    [Header("UI 연동 (재생 및 시간)")]
    public TextMeshProUGUI segmentTimeText; 
    public Image playButtonImage;           
    public Sprite playSprite;               
    public Sprite pauseSprite;              
    public bool showPathDuringPlayback = true;

    [HideInInspector] public Coroutine playbackCoroutine;

    [Header("트리 & 폴딩 UI")]
    public Button addBranchBtn;
    public LayoutElement spacer1;      
    public GameObject foldBtnObj;      
    public CanvasGroup foldBtnGroup;   
    public Image foldIconImage;        // 🌟 텍스트 대신 이미지 컴포넌트 연결!
    [HideInInspector] public string segmentID = "";
    [HideInInspector] public int indentLevel = 0; 
    [HideInInspector] public bool isFolded = false;
    [Header("이펙트 & 스탬프 데이터")]
    public List<EffectData> segmentEffects = new List<EffectData>();
    public Dictionary<PlayerToken, Sprite> segmentStamps = new Dictionary<PlayerToken, Sprite>();

    private void Start()
    {
        // 기존 연결 유지 + 추가 버튼 연결
        if (playBtn != null) playBtn.onClick.AddListener(() => MoveUIManager.Instance.TogglePlay(0, this));
        if (editBtn != null) editBtn.onClick.AddListener(() => MoveUIManager.Instance.EnterEditMode(this));
        if (deleteBtn != null) deleteBtn.onClick.AddListener(() => MoveUIManager.Instance.DeleteSegment(this.gameObject));
        if (leftPanelButton != null) leftPanelButton.onClick.AddListener(() => MoveUIManager.Instance.MovePlayersToSegmentStart(this));

        // 🌟 [+] 버튼과 [폴드] 버튼 매니저 연결
        if (addBranchBtn != null) 
            addBranchBtn.onClick.AddListener(() => MoveUIManager.Instance.CreateChildSegment(this));
        
        Button foldBtnComp = foldBtnObj != null ? foldBtnObj.GetComponent<Button>() : null;
        if (foldBtnComp != null) 
            foldBtnComp.onClick.AddListener(() => MoveUIManager.Instance.ToggleFold(this));
    }

    // 🌟 직선형 전용 UI 업데이트 함수
    public void ApplyLinearUI()
    {
        if (playBtnGroup != null)
        {
            playBtnGroup.alpha = hasData ? 1f : 0.3f;
            playBtnGroup.interactable = hasData;
            playBtnGroup.blocksRaycasts = hasData;
        }

        // 직선형에서는 맨 마지막 항목만 삭제 가능
        bool isLast = (transform.parent != null && transform.GetSiblingIndex() == transform.parent.childCount - 1);
        if (deleteBtnGroup != null)
        {
            deleteBtnGroup.alpha = isLast ? 1f : 0.3f;
            deleteBtnGroup.interactable = isLast;
            deleteBtnGroup.blocksRaycasts = isLast;
        }
    }

    public void SetDataStatus(bool dataExists)
    {
        hasData = dataExists;
        ApplyLinearUI(); 
    }

    public void UpdateTimeUI(string timeStr)
    {
        if (segmentTimeText != null) segmentTimeText.text = $"{timeStr}s";
    }

    public void SetPlayState(bool play)
    {
        isPlaying = play;
        if (playButtonImage != null) playButtonImage.sprite = isPlaying ? pauseSprite : playSprite;
    }

    // 🌟 수정: 1-1(Level 1)도 폴드 버튼을 가지고 회전 각도를 초기화하도록 변경
    public void ApplyTreeUI(bool hasChildren)
    {
        if (segmentNumberText != null) segmentNumberText.text = segmentID;

        // 1. Spacer1 완벽 통제
        if (spacer1 != null)
        {
            spacer1.gameObject.SetActive(indentLevel > 0); 
            spacer1.minWidth = indentLevel * 100f;       
            spacer1.preferredWidth = indentLevel * 100f; 
        }

        // 2. 🌟 Level 0과 Level 1은 폴드 버튼 가짐! (Level 2만 삭제)
        if (indentLevel < 2) 
        {
            if (foldBtnObj != null) foldBtnObj.SetActive(true);
            
            if (foldBtnGroup != null)
            {
                foldBtnGroup.alpha = hasChildren ? 1f : 0f;
                foldBtnGroup.interactable = hasChildren;
                foldBtnGroup.blocksRaycasts = hasChildren;
            }
            
            // UI가 갱신될 때 애니메이션 없이 현재 각도 꽂아주기
            if (foldIconImage != null) 
                foldIconImage.rectTransform.rotation = Quaternion.Euler(0, 0, isFolded ? 0f : -90f);
        }
        else // Level 2 (ChildChild)
        {
            if (foldBtnObj != null) foldBtnObj.SetActive(false);
        }

        // 3. Level 2 (1-1-1 등) 이상이면 [+] 버튼 숨기기
        if (addBranchBtn != null)
        {
            addBranchBtn.gameObject.SetActive(indentLevel < 2);
        }

        // [이하 재생 버튼 활성화, 삭제 버튼 활성화 로직은 기존과 동일...]
        if (playBtnGroup != null)
        {
            playBtnGroup.alpha = hasData ? 1f : 0.3f;
            playBtnGroup.interactable = hasData;
            playBtnGroup.blocksRaycasts = hasData;
        }

        bool isDeletable = true;
        int myIndex = transform.GetSiblingIndex();
        if (transform.parent != null && myIndex < transform.parent.childCount - 1)
        {
            SegmentRow nextRow = transform.parent.GetChild(myIndex + 1).GetComponent<SegmentRow>();
            if (nextRow != null && nextRow.indentLevel > this.indentLevel) isDeletable = false;
        }

        if (deleteBtnGroup != null)
        {
            deleteBtnGroup.alpha = isDeletable ? 1f : 0.3f;
            deleteBtnGroup.interactable = isDeletable;
            deleteBtnGroup.blocksRaycasts = isDeletable;
        }
    }
    // 🌟 추가: 회전 애니메이션 코루틴 (0.15초 동안 부드럽게 90도 회전)
    public void AnimateFoldIcon(bool folded)
    {
        if (foldIconImage != null && gameObject.activeInHierarchy)
        {
            StartCoroutine(RotateIconRoutine(folded ? 0f : -90f));
        }
    }
    private System.Collections.IEnumerator RotateIconRoutine(float targetAngle)
    {
        Quaternion startRot = foldIconImage.rectTransform.rotation;
        Quaternion endRot = Quaternion.Euler(0, 0, targetAngle);
        float time = 0f;
        while (time < 0.15f)
        {
            time += Time.deltaTime;
            foldIconImage.rectTransform.rotation = Quaternion.Lerp(startRot, endRot, time / 0.15f);
            yield return null;
        }
        foldIconImage.rectTransform.rotation = endRot;
    }
}

[System.Serializable]
public class EffectData
{
    public Sprite effectSprite;
    public Vector3 position;
    public float rotationZ;
}