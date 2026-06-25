using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

public class FileManager : MonoBehaviour
{
    public static FileManager Instance;

    [Header("--- 이미지 사전 (인스펙터 등록 필수!) ---")]
    public List<Sprite> effectSpriteDB = new List<Sprite>(); 
    public List<Sprite> stampSpriteDB = new List<Sprite>();  
    
    [Header("--- 프리팹 & 공 스프라이트 연결 ---")]
    public GameObject playerTokenPrefab;  
    public GameObject segmentRowPrefab;   
    public Sprite basketballSprite;       // 🌟 추가: 인스펙터에서 진짜 농구공 이미지(Sprite)를 넣는 칸!

    public Sprite GetEffectSprite(string name) => effectSpriteDB.Find(s => s.name == name);
    public Sprite GetStampSprite(string name) => stampSpriteDB.Find(s => s.name == name);

    [Header("--- 파일 저장 창 ---")]
    public GameObject saveLocalPanel;       

    [Header("--- 파일 UI 연결 ---")]
    public TMPro.TMP_InputField fileNameInput; 
    public TMPro.TextMeshProUGUI fileStatusText; 

    [Header("--- UI 피드백 (토스트 메시지) ---")]
    public CanvasGroup toastGroup;          
    public TMPro.TextMeshProUGUI toastText; 

    [Header("--- 로컬 불러오기 창 ---")]
    public GameObject loadLocalPanel;       
    public Transform fileListContent;       
    public GameObject fileRowPrefab;

    [Header("--- Players 탭 연결 ---")]
    public GameObject playerRowPrefab;       
    public Transform allyListContent;        
    public Transform enemyListContent;       
    [Header("--- 현재 파일 정보 ---")]
    public string currentFileName = "";
    public string currentFileID = "";

    private void Awake()
    {
        if (Instance == null) Instance = this;
    }

    private void Start()
    {
        if (saveLocalPanel != null) saveLocalPanel.SetActive(false);
        if (loadLocalPanel != null) loadLocalPanel.SetActive(false);
        if (toastGroup != null) toastGroup.gameObject.SetActive(false);
        
        Debug.Log("🛡️ FileManager: 모든 팝업창 초기 숨김 완료!");
    }

    public TacticSaveFile ExportCurrentData(string tacticName)
    {
        PlayerManager pManager = FindFirstObjectByType<PlayerManager>(FindObjectsInactive.Include);
        
        if (pManager != null)
        {
            if (pManager.myTeamContent != null) foreach (Transform child in pManager.myTeamContent)
                if (child.GetComponent<PlayerRow>()?.mySpawnedToken != null) 
                    child.GetComponent<PlayerRow>().mySpawnedToken.isEnemy = false;
                    
            if (pManager.enemyTeamContent != null) foreach (Transform child in pManager.enemyTeamContent)
                if (child.GetComponent<PlayerRow>()?.mySpawnedToken != null) 
                    child.GetComponent<PlayerRow>().mySpawnedToken.isEnemy = true;
        }

        TacticSaveFile saveFile = new TacticSaveFile();
        saveFile.tacticName = tacticName;

       PlayerToken[] allPlayers = FindObjectsByType<PlayerToken>(FindObjectsInactive.Exclude);
        foreach (var p in allPlayers)
        {
            PlayerSaveData pData = new PlayerSaveData();
            pData.playerID = p.playerID;
            pData.numberText = p.rawNumber;
            pData.nameText = p.rawName;
            pData.positionText = p.rawPosition;
            pData.tokenColor = p.rawColor;
            pData.isEnemy = p.isEnemy; 
            
            pData.startPosition = p.GetComponent<RectTransform>().anchorMin;
            
            saveFile.players.Add(pData);
        }

        if (MoveUIManager.Instance != null && MoveUIManager.Instance.contentTransform != null)
        {
            SegmentRow[] allRows = MoveUIManager.Instance.contentTransform.GetComponentsInChildren<SegmentRow>(true);
            foreach (var row in allRows)
            {
                if (!row.hasData) continue; 

                SegmentSaveData sData = new SegmentSaveData();
                sData.segmentID = row.segmentID;
                sData.indentLevel = row.indentLevel;
                sData.savedTimeText = row.savedTimeText;
                sData.showPathDuringPlayback = row.showPathDuringPlayback;

                foreach (var kvp in row.segmentData)
                {
                    MovementSaveData mData = new MovementSaveData();
                    mData.playerID = kvp.Key.playerID; 
                    mData.startPosition = kvp.Value.startPosition;
                    mData.waypoints = new List<Vector3>(kvp.Value.waypoints);
                    sData.movements.Add(mData);
                }

                foreach (var e in row.segmentEffects)
                {
                    EffectSaveData eData = new EffectSaveData();
                    eData.spriteName = e.effectSprite != null ? e.effectSprite.name : "";
                    eData.position = e.position;
                    eData.rotationZ = e.rotationZ;
                    sData.effects.Add(eData);
                }

                foreach (var kvp in row.segmentStamps)
                {
                    StampSaveData stData = new StampSaveData();
                    stData.playerID = kvp.Key.playerID; 
                    stData.spriteName = kvp.Value != null ? kvp.Value.name : "";
                    sData.stamps.Add(stData);
                }

                saveFile.segments.Add(sData);
            }
        }

        return saveFile;
    }

    // ==========================================
    // 📂 [불러오기] 화면에 그리기
    // ==========================================
    public void ApplySaveFileToUI(TacticSaveFile fileData)
    {
        if (MoveUIManager.Instance == null) return;

        // 🧹 1. 완벽한 대청소 (Grand Cleanup) 시작!
        
        // 1-1. 편집 모드 강제 종료 (코트 위 경로, 이펙트, 스탬프 등 찌꺼기 싹 파괴)
        MoveUIManager.Instance.ExitEditMode();
        
        // 1-2. 코트 위 모든 선수 토큰(농구공 포함) 파괴
        PlayerToken[] oldPlayers = FindObjectsByType<PlayerToken>(FindObjectsInactive.Include);
        foreach (var p in oldPlayers) Destroy(p.gameObject);

        // 1-3. Move 탭의 모든 전술 구간(SegmentRow) 파괴
        foreach (Transform child in MoveUIManager.Instance.contentTransform) Destroy(child.gameObject);
        
        // 1-4. Players 탭의 모든 선수 목록(PlayerRow) 파괴
        if (allyListContent != null) foreach (Transform child in allyListContent) Destroy(child.gameObject);
        if (enemyListContent != null) foreach (Transform child in enemyListContent) Destroy(child.gameObject);

        // ------------------------------------------
        // 📦 2. 청소 완료 후 파일 데이터 풀기 시작
        // ------------------------------------------
        Dictionary<string, PlayerToken> idToPlayerMap = new Dictionary<string, PlayerToken>();

        // 🚨 핵심 수정: 괄호 안에 (FindObjectsInactive.Include) 추가!
        PlayerManager pManager = FindFirstObjectByType<PlayerManager>(FindObjectsInactive.Include); 

        foreach (var pData in fileData.players)
        {
            // 🌟 1. 선 토큰 로드 (코트 위에 무조건 먼저 완벽하게 소환)
            GameObject pObj = Instantiate(playerTokenPrefab, MoveUIManager.Instance.courtPanelRect, false);
            
            // 🌟 핵심 수정: JSON에서 꺼낸 0~1 비율(startPosition)을 앵커에 박아넣어 해상도 대응 완벽 소환!
            RectTransform pRect = pObj.GetComponent<RectTransform>();
            pRect.anchorMin = pData.startPosition;
            pRect.anchorMax = pData.startPosition;
            pRect.anchoredPosition = Vector2.zero;
            
            PlayerToken token = pObj.GetComponent<PlayerToken>();
            token.playerID = pData.playerID; 
            token.isEnemy = pData.isEnemy; // 🚨 팀 정보 복구
            token.SetTokenData(pData.numberText, pData.nameText, pData.positionText, pData.tokenColor);

            idToPlayerMap[pData.playerID] = token; 

            // 🏀 2. 농구공 필터링 및 예외 처리
            if (pData.numberText == "Ball" || pData.nameText == "Ball") 
            {
                if (basketballSprite != null)
                {
                    token.tokenImage.sprite = basketballSprite; 
                    token.tokenImage.color = Color.white;       
                }
                continue; // 공은 명단을 만들지 않고 여기서 다음 녀석으로 패스!
            }

            // 🌟 3. 후 Row 생성 (PlayerManager에게 토큰과 데이터를 던져주고 외주 맡김!)
            if (pManager != null)
            {
                pManager.LoadPlayerRow(token, pData);
            }
        }

        foreach (var sData in fileData.segments)
        {
            GameObject rowObj = Instantiate(segmentRowPrefab, MoveUIManager.Instance.contentTransform, false);
            SegmentRow row = rowObj.GetComponent<SegmentRow>();
            
            row.segmentID = sData.segmentID;
            row.indentLevel = sData.indentLevel;
            row.savedTimeText = sData.savedTimeText;
            row.showPathDuringPlayback = sData.showPathDuringPlayback;

            foreach (var mData in sData.movements)
            {
                if (idToPlayerMap.TryGetValue(mData.playerID, out PlayerToken targetPlayer))
                {
                    MovementData mov = new MovementData(targetPlayer, mData.startPosition);
                    mov.waypoints = new List<Vector3>(mData.waypoints);
                    row.segmentData[targetPlayer] = mov;
                }
            }

            foreach (var eData in sData.effects)
            {
                EffectData ef = new EffectData();
                ef.effectSprite = GetEffectSprite(eData.spriteName); 
                ef.position = eData.position;
                ef.rotationZ = eData.rotationZ;
                row.segmentEffects.Add(ef);
            }

            foreach (var stData in sData.stamps)
            {
                if (idToPlayerMap.TryGetValue(stData.playerID, out PlayerToken targetPlayer))
                {
                    Sprite stampImg = GetStampSprite(stData.spriteName); 
                    if (stampImg != null)
                    {
                        row.segmentStamps[targetPlayer] = stampImg;
                    }
                }
            }

            row.SetDataStatus(true);
            row.UpdateTimeUI(row.savedTimeText);
        }

        MoveUIManager.Instance.UpdateSegmentNumbers();
        Debug.Log("✅ 파일 불러오기 및 UI 적용 완벽히 끝!");
    }

    public void SaveTacticToLocal(TacticSaveFile saveData, string fileName)
    {
        string path = GetFilePath(fileName);
        string json = JsonUtility.ToJson(saveData, true); 
        File.WriteAllText(path, json);
        Debug.Log($"💾 전술 저장 완료! 경로: {path}");
    }

    public TacticSaveFile LoadTacticFromLocal(string fileName)
    {
        string path = GetFilePath(fileName);

        if (File.Exists(path))
        {
            string json = File.ReadAllText(path);
            TacticSaveFile loadedData = JsonUtility.FromJson<TacticSaveFile>(json);
            Debug.Log($"📂 전술 불러오기 성공! 파일명: {loadedData.tacticName}");
            return loadedData;
        }
        else
        {
            Debug.LogWarning($"⚠️ 파일을 찾을 수 없습니다: {path}");
            return null;
        }
    }

    private string GetFilePath(string fileName)
    {
        if (!fileName.EndsWith(".json")) fileName += ".json";
        return Path.Combine(Application.persistentDataPath, fileName);
    }

    // ==========================================
    // 💾 1. [저장] 버튼 (Quick Save) - 덮어쓰기
    // ==========================================
    public void OnClickQuickSave()
    {
        // 기억하고 있는 파일이 없다면(새로 만든 상태면) '다른 이름으로 저장' 패널 열기
        if (string.IsNullOrEmpty(currentFileName))
        {
            OpenSaveLocalPanel();
            return;
        }

        // 기억하고 있는 파일이 있다면 패널 띄우지 않고 즉시 덮어쓰기!
        TacticSaveFile data = ExportCurrentData(currentFileName);
        data.uniqueID = currentFileID; // 🚨 기존의 고유 ID를 그대로 유지!
        
        SaveTacticToLocal(data, currentFileName);
        StartCoroutine(ShowToastRoutine($"'{currentFileName}' 업데이트 완료!"));
    }

    // ==========================================
    // 💾 2. [다른 이름으로 저장] 버튼 (Save As) - 패널 열기
    // ==========================================
    public void OpenSaveLocalPanel()
    {
        if (loadLocalPanel != null) loadLocalPanel.SetActive(false);
        if (saveLocalPanel != null) 
        {
            saveLocalPanel.SetActive(true);
            // 센스: 기존 작업 중이던 이름이 있으면 입력칸에 미리 띄워줌
            if (fileNameInput != null) fileNameInput.text = currentFileName; 
        }
    }

    // 패널 내부의 [저장 확인] 버튼 
    public void OnClickSaveLocal()
    {
        string fName = (fileNameInput != null && !string.IsNullOrEmpty(fileNameInput.text)) ? fileNameInput.text : "MyTactic";
        
        // ExportCurrentData는 항상 '새로운 uniqueID'를 발급함 (새로 저장하는 거니까 정상!)
        TacticSaveFile data = ExportCurrentData(fName);
        
        SaveTacticToLocal(data, fName);

        // 🌟 이제 이 파일이 '현재 진행 중인 파일'이 되도록 매니저의 기억을 갱신!
        currentFileName = fName;
        currentFileID = data.uniqueID;

        CloseSaveLocalPanel();
        StartCoroutine(ShowToastRoutine($"'{fName}' 새 이름으로 저장 완료!"));
    }

    public void CloseSaveLocalPanel()
    {
        if (saveLocalPanel != null) saveLocalPanel.SetActive(false);
    }

    private System.Collections.IEnumerator ShowToastRoutine(string msg)
    {
        if (toastGroup == null || toastText == null) yield break;
        toastText.text = msg;
        toastGroup.alpha = 1f;
        toastGroup.gameObject.SetActive(true);
        yield return new WaitForSeconds(2f); 
        float fadeTime = 0.5f;
        float t = 0;
        while (t < fadeTime)
        {
            t += Time.deltaTime;
            toastGroup.alpha = Mathf.Lerp(1f, 0f, t / fadeTime);
            yield return null;
        }
        toastGroup.gameObject.SetActive(false);
    }

    // ==========================================
    // 📂 3. 불러오기 창 제어 및 로드 
    // ==========================================
    public void OpenLoadLocalPanel()
    {
        if (saveLocalPanel != null) saveLocalPanel.SetActive(false);
        if (loadLocalPanel != null) loadLocalPanel.SetActive(true);
        
        foreach (Transform child in fileListContent) Destroy(child.gameObject);

        string dirPath = Application.persistentDataPath;
        string[] files = Directory.GetFiles(dirPath, "*.json");

        if (files.Length == 0) return;

        foreach (string filePath in files)
        {
            string fileName = Path.GetFileNameWithoutExtension(filePath);
            GameObject rowObj = Instantiate(fileRowPrefab, fileListContent, false);
            TMPro.TextMeshProUGUI[] texts = rowObj.GetComponentsInChildren<TMPro.TextMeshProUGUI>();
            if (texts.Length > 0) texts[0].text = fileName;

            Transform loadBtnTr = rowObj.transform.Find("FileLoadBtn");
            Transform deleteBtnTr = rowObj.transform.Find("DeleteBtn");

            if (loadBtnTr != null)
                loadBtnTr.GetComponent<UnityEngine.UI.Button>().onClick.AddListener(() => { LoadSpecificFile(fileName); });

            if (deleteBtnTr != null)
                deleteBtnTr.GetComponent<UnityEngine.UI.Button>().onClick.AddListener(() => { DeleteSpecificFile(fileName, filePath, rowObj); });
        }
    }

    public void LoadSpecificFile(string fileName)
    {
        TacticSaveFile data = LoadTacticFromLocal(fileName);
        if (data != null)
        {
            ApplySaveFileToUI(data);

            // 🌟 파일을 불러왔으니, 매니저에게 "현재 이 파일을 작업 중이야"라고 기억시킴!
            currentFileName = data.tacticName;
            currentFileID = data.uniqueID;

            CloseLoadLocalPanel(); 
            StartCoroutine(ShowToastRoutine($"'{fileName}' 불러오기 완료!"));
        }
    }

    public void DeleteSpecificFile(string fileName, string filePath, GameObject rowObj)
    {
        if (File.Exists(filePath))
        {
            File.Delete(filePath); 
            Destroy(rowObj); 

            // 🚨 만약 지운 파일이 '현재 작업 중인 파일'이라면 기억 상실시키기
            if (currentFileName == fileName)
            {
                currentFileName = "";
                currentFileID = "";
            }
            
            StartCoroutine(ShowToastRoutine($"'{fileName}' 삭제 완료!"));
        }
    }

    public void CloseLoadLocalPanel()
    {
        if (loadLocalPanel != null) loadLocalPanel.SetActive(false);
    }
    // ==========================================
    // 🌐 WebGL 자바스크립트 브릿지 (플러그인 연결)
    // ==========================================
#if UNITY_WEBGL
    [DllImport("__Internal")]
    private static extern void DownloadJsonFromWebGL(string fileName, string jsonContent);

    [DllImport("__Internal")]
    private static extern void UploadJsonFromWebGL(string objectName, string methodName);
#endif


    // ==========================================
    // ⬇️ 1. JSON 다운로드 (Export) 버튼 연결용
    // ==========================================
    public void ExportJsonFile()
    {
        // 파일명이 비어있으면 현재 작업 중인 이름, 그것도 없으면 MyTactic
        string fName = !string.IsNullOrEmpty(currentFileName) ? currentFileName : "MyTactic";
        if (fileNameInput != null && !string.IsNullOrEmpty(fileNameInput.text)) fName = fileNameInput.text;

        TacticSaveFile data = ExportCurrentData(fName);
        data.uniqueID = !string.IsNullOrEmpty(currentFileID) ? currentFileID : System.Guid.NewGuid().ToString();

        // 데이터를 JSON 문자열로 예쁘게 변환
        string jsonString = JsonUtility.ToJson(data, true);

#if UNITY_EDITOR
        // 💻 유니티 에디터에서 테스트할 때 (윈도우 탐색기 띄우기)
        string path = UnityEditor.EditorUtility.SaveFilePanel("전술 JSON 다운로드", "", fName + ".json", "json");
        if (!string.IsNullOrEmpty(path))
        {
            File.WriteAllText(path, jsonString);
            StartCoroutine(ShowToastRoutine("JSON 다운로드 완료!"));
        }
#elif UNITY_WEBGL
        // 🌐 웹 브라우저에서 실행할 때 (브라우저 다운로드 기능 사용)
        DownloadJsonFromWebGL(fName + ".json", jsonString);
#else
        // 모바일 등 기타 환경 대비 (보이지 않는 로컬에 일단 저장)
        SaveTacticToLocal(data, fName + "_Export");
        StartCoroutine(ShowToastRoutine("로컬 폴더에 저장되었습니다."));
#endif
    }


    // ==========================================
    // ⬆️ 2. JSON 업로드 (Import) 버튼 연결용
    // ==========================================
    public void ImportJsonFile()
    {
#if UNITY_EDITOR
        // 💻 유니티 에디터에서 테스트할 때 (윈도우 탐색기 띄우기)
        string path = UnityEditor.EditorUtility.OpenFilePanel("전술 JSON 불러오기", "", "json");
        if (!string.IsNullOrEmpty(path))
        {
            string jsonString = File.ReadAllText(path);
            ProcessImportedJson(jsonString);
        }
#elif UNITY_WEBGL
        // 🌐 웹 브라우저에서 실행할 때 (브라우저 파일 업로드 창 띄우기)
        // gameObject.name은 현재 FileManager가 붙어있는 오브젝트의 이름(대소문자 주의!)
        UploadJsonFromWebGL(gameObject.name, "ProcessImportedJson");
#else
        Debug.LogWarning("이 환경에서는 파일 탐색기를 지원하지 않습니다.");
#endif
    }

    // 🌟 파일에서 읽어온 JSON 텍스트를 실제 게임에 적용하는 공통 함수
    public void ProcessImportedJson(string jsonContent)
    {
        try
        {
            TacticSaveFile data = JsonUtility.FromJson<TacticSaveFile>(jsonContent);
            if (data != null && data.players != null)
            {
                ApplySaveFileToUI(data);

                // 현재 작업 중인 파일로 매니저 기억 갱신
                currentFileName = data.tacticName;
                currentFileID = data.uniqueID;

                StartCoroutine(ShowToastRoutine("JSON 전술 업로드 성공!"));
            }
            else
            {
                StartCoroutine(ShowToastRoutine("잘못된 JSON 파일입니다."));
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"JSON 파싱 에러: {e.Message}");
            StartCoroutine(ShowToastRoutine("업로드 실패!"));
        }
    }
}