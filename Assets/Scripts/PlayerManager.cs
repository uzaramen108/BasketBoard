using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerManager : MonoBehaviour
{
    [Header("프리팹 및 부모 위치")]
    public GameObject playerRowPrefab;  
    public Transform myTeamContent;     
    public Transform enemyTeamContent;  

    [Header("팝업창 UI 요소들")]
    public GameObject editPopup;     
    // 1. 상단 [팝업창 UI 요소들] 헤더에 포지션 드롭다운 변수 추가
    public TMP_Dropdown positionDropdown; // 🌟 기존 colorDropdown 근처에 추가하게!   
    public TMP_Dropdown colorDropdown; 
    public TMP_InputField nameInput;    // 🌟 추가: 이름 입력필드
    public TMP_InputField numberInput;  // 🌟 추가: 등번호 입력필드
    public Button saveButton;           // 🌟 추가: 저장 버튼
    public Button closeButton;          // 🌟 추가: 닫기 버튼

    private Color[] teamColors = new Color[] 
    {
        Color.blue, Color.red, Color.yellow, Color.green, 
        new Color(0.5f, 0, 0.5f), Color.black, 
        new Color(0, 0.85f, 1f), new Color(1f, 0.5f, 0.85f), 
        new Color(0.6f, 0.6f, 0.6f), new Color(1f, 0.4f, 0.1f) 
    };

    private Color myTeamColor = Color.blue;  
    private Color enemyTeamColor = Color.red; 

    // 🌟 현재 어떤 'PlayerRow' 컴포넌트를 편집 중인지 기억함
    private PlayerRow currentEditingRow; 

    private void Start()
    {
        // 🌟 버튼들에 마법 부여 (드롭다운 리스너는 삭제함!)
        saveButton.onClick.AddListener(SaveAndClosePopup);
        closeButton.onClick.AddListener(CloseEditPopup);
        CloseEditPopup();
    }

    public void AddPlayerRow(bool isMyTeam)
    {
        Transform targetContent = isMyTeam ? myTeamContent : enemyTeamContent;
        GameObject newRowObj = Instantiate(playerRowPrefab, targetContent, false);
        
        PlayerRow newRow = newRowObj.GetComponent<PlayerRow>();

        int currentCount = targetContent.childCount;
        Color currentTeamColor = isMyTeam ? myTeamColor : enemyTeamColor;
        
        newRow.Init(currentCount, currentTeamColor);

        if (newRow.mySpawnedToken != null)
        {
            newRow.mySpawnedToken.isEnemy = !isMyTeam; // 내 팀이 아니면 적군(true)
        }

        // 🌟 GetChild(4), GetChild(6) 지옥 탈출! PlayerRow에서 직접 가져옴
        newRow.editButton.onClick.AddListener(() => OpenEditPopup(newRow));
        
        newRow.deleteButton.onClick.AddListener(() => {
            // 🌟 자네가 말한 '행동 전 개수 파악' 로직으로 원천 차단!
            if (MoveUIManager.Instance != null && MoveUIManager.Instance.GetSegmentCount() > 0)
            {
                Debug.LogWarning("구간이 존재하여 선수를 삭제할 수 없습니다!");
                return; // 여기서 행동 중지!
            }

            if (newRow.mySpawnedToken != null) DestroyImmediate(newRow.mySpawnedToken.gameObject);
            DestroyImmediate(newRowObj);
            UpdateRowNumbers(targetContent);
        });
    }

    // 2. OpenEditPopup 함수 내부 수정
    public void OpenEditPopup(PlayerRow row)
    {
        currentEditingRow = row;
        editPopup.SetActive(true);

        nameInput.text = currentEditingRow.playerName;
        numberInput.text = currentEditingRow.backNumber;

        // 🌟 드롭다운에 저장되어 있던 포지션 텍스트를 찾아 현재 선택값으로 로드
        int posIndex = positionDropdown.options.FindIndex(option => option.text == currentEditingRow.playerPosition);
        positionDropdown.value = posIndex >= 0 ? posIndex : 0; // 없으면 첫 번째 선택

        bool isMyTeam = currentEditingRow.transform.parent == myTeamContent;
        Color currentColor = isMyTeam ? myTeamColor : enemyTeamColor;
        int colorIndex = System.Array.IndexOf(teamColors, currentColor);
        if (colorIndex != -1) colorDropdown.value = colorIndex;
    }

    // 3. SaveAndClosePopup 함수 내부 수정
    private void SaveAndClosePopup()
    {
        if (currentEditingRow == null) return;

        currentEditingRow.playerName = nameInput.text;
        currentEditingRow.backNumber = numberInput.text;

        string selectedPos = positionDropdown.options[positionDropdown.value].text;
        currentEditingRow.playerPosition = (selectedPos == "없음" || selectedPos == "---" || selectedPos == "-") ? "" : selectedPos;

        bool isMyTeam = currentEditingRow.transform.parent == myTeamContent;
        Color selectedColor = teamColors[colorDropdown.value];

        if (isMyTeam) myTeamColor = selectedColor;
        else enemyTeamColor = selectedColor;

        // 🌟 마법 1: 내 데이터가 바뀌었으니, 코트 위 내 토큰도 즉시 업데이트 (소속 도장 쾅!)
        if (currentEditingRow.mySpawnedToken != null)
        {
            currentEditingRow.mySpawnedToken.isEnemy = !isMyTeam; // 🚨 확실하게 적군 여부 주입!
            currentEditingRow.mySpawnedToken.SetTokenData(
                currentEditingRow.backNumber, currentEditingRow.playerName, 
                currentEditingRow.playerPosition, selectedColor
            );
        }

        Transform targetContent = isMyTeam ? myTeamContent : enemyTeamContent;
        for (int i = 0; i < targetContent.childCount; i++)
        {
            PlayerRow r = targetContent.GetChild(i).GetComponent<PlayerRow>();
            if (r != null)
            {
                r.iconImage.color = selectedColor;
                // 🌟 마법 2: 팀 컬러가 바뀌면 팀원 전체의 코트 위 토큰 색상과 소속도 일괄 갱신!
                if (r.mySpawnedToken != null) 
                {
                    r.mySpawnedToken.tokenImage.color = selectedColor;
                    r.mySpawnedToken.isEnemy = !isMyTeam; // 🚨 팀원 전체 도장 쾅!
                }
            }
        }
        CloseEditPopup();
    }

    private void UpdateRowNumbers(Transform contentTransform)
    {
        for (int i = 0; i < contentTransform.childCount; i++)
        {
            PlayerRow row = contentTransform.GetChild(i).GetComponent<PlayerRow>();
            if (row != null)
            {
                row.orderText.text = (i + 1).ToString();
            }
        }
    }

    public void CloseEditPopup()
    {
        editPopup.SetActive(false);
        currentEditingRow = null;
    }
    // ===================================================
    // 🌟 추가: 파일 불러오기 시 FileManager가 호출할 전용 함수!
    // ===================================================
    public void LoadPlayerRow(PlayerToken loadedToken, PlayerSaveData pData)
    {
        // 1. 소속에 따라 생성할 위치(Content) 확실하게 결정
        Transform targetContent = pData.isEnemy ? enemyTeamContent : myTeamContent;

        // 2. 명단(PlayerRow) 프리팹 생성
        GameObject newRowObj = Instantiate(playerRowPrefab, targetContent, false);
        PlayerRow newRow = newRowObj.GetComponent<PlayerRow>();

        // 🚨 혹시 PlayerRow 프리팹 내부나 다른 곳에서 강제로 유령 토큰을 만들었다면 파괴!
        if (newRow.mySpawnedToken != null && newRow.mySpawnedToken != loadedToken)
        {
            Destroy(newRow.mySpawnedToken.gameObject);
        }

        // 3. 미리 생성된 진짜 토큰과 명단을 강력하게 연결!
        newRow.mySpawnedToken = loadedToken;
        newRow.playerName = pData.nameText;
        newRow.backNumber = pData.numberText;
        newRow.playerPosition = pData.positionText;

        // 4. UI 초기화 (순번 및 색상 갱신)
        newRow.Init(targetContent.childCount, pData.tokenColor, this);

        // 텍스트 및 아이콘 이미지 확실하게 덮어쓰기
        if (newRow.orderText != null) newRow.orderText.text = pData.numberText;
        if (newRow.iconImage != null) newRow.iconImage.color = pData.tokenColor;

        // 5. 불러온 명단에도 편집/삭제 버튼 마법 부여!
        newRow.editButton.onClick.AddListener(() => OpenEditPopup(newRow));
        newRow.deleteButton.onClick.AddListener(() => {
            if (MoveUIManager.Instance != null && MoveUIManager.Instance.GetSegmentCount() > 0)
            {
                Debug.LogWarning("구간이 존재하여 선수를 삭제할 수 없습니다!");
                return;
            }
            if (newRow.mySpawnedToken != null) DestroyImmediate(newRow.mySpawnedToken.gameObject);
            DestroyImmediate(newRowObj);
            UpdateRowNumbers(targetContent);
        });
    }
}
