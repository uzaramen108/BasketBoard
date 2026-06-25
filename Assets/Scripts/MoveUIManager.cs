using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class MoveUIManager : MonoBehaviour
{
    // 🌟 싱글톤: 어디서든 접근 가능
    public static MoveUIManager Instance; 

    [Space(10)]
    [Header("--- 1. 주요 UI 패널 및 팝업 ---")]
    public GameObject mainListPanel;    
    public GameObject segmentEditPanel; 
    public GameObject initialPlacementPopup;

    [Space(10)]
    [Header("--- 2. 구간(Segment) 관리 ---")]
    public GameObject segmentRowPrefab;
    public Transform contentTransform;
    public Button confirmPlacementBtn;
    public Button cancelPlacementBtn;

    [Space(10)]
    [Header("--- 3. 편집 모드 제어 (Edit Mode) ---")]
    public bool isEditMode = false;                 
    private SegmentRow currentEditingRow;
    public PlayerToken currentlySelectedToken;     
    public Button editSaveBtn;
    public Button editCloseBtn;
    public TMPro.TextMeshProUGUI editStatusText;    

    [Space(10)]
    [Header("--- 4. 경로 그리기 (Path & Waypoints) ---")]
    public GameObject waypointPrefab;       
    public GameObject pathLinePrefab;       
    public Transform waypointsContainer;    
    public Color finalPointColor = Color.red;    
    public Color splitPointColor = Color.blue;   
    public Button deletePathBtn; 
    public Toggle pathDisplayToggle; 

    [Space(10)]
    [Header("--- 5. 시간 및 속도 (Time & Velocity) ---")]
    public TMPro.TMP_InputField timeInput; 
    public TMPro.TextMeshProUGUI velocityText; 
    public RectTransform courtPanelRect;

    [Space(10)]
    [Header("--- 6. 런타임 데이터 (Runtime Data) ---")]
    // 🌟 각 선수마다 찍은 점(Waypoint)과 선(Line)을 기억하는 딕셔너리
    private Dictionary<PlayerToken, List<GameObject>> playerWaypoints = new Dictionary<PlayerToken, List<GameObject>>();
    private Dictionary<PlayerToken, List<GameObject>> playerLines = new Dictionary<PlayerToken, List<GameObject>>();
    
    // 🌟 재생 중 임시로 띄워둘 반투명 경로 오브젝트들을 담는 리스트
    private List<GameObject> playbackTempObjects = new List<GameObject>();
    [Header("이펙트 & 스탬프 관리")]
    public GameObject effectPrefab; // 방금 만든 이펙트 프리팹
    public GameObject stampIconPrefab; // 선수 위에 띄울 작은 스탬프 프리팹 (UI Image)
    // 편집 중 임시로 화면에 띄워둔 것들
    private List<GameObject> currentEditEffects = new List<GameObject>();
    private Dictionary<PlayerToken, GameObject> currentEditStamps = new Dictionary<PlayerToken, GameObject>();
    [Header("삭제 관리")]
    [HideInInspector] public GameObject currentlySelectedEffect; // 현재 선택된 이펙트
    [Header("--- UI Interaction Shield ---")]
    public GameObject interactionBlockerPanel; // 코트 상호작용 차단용 투명 방패

    private void Awake()
    {
        Instance = this; // 싱글톤 등록
    }

    private void Start()
    {
        if (segmentEditPanel != null) segmentEditPanel.SetActive(false);
        if (initialPlacementPopup != null) initialPlacementPopup.SetActive(false);

        if (editSaveBtn != null) editSaveBtn.onClick.AddListener(SaveAndExitEditMode);
        if (editCloseBtn != null) editCloseBtn.onClick.AddListener(ExitEditMode);
        
        if (confirmPlacementBtn != null) confirmPlacementBtn.onClick.AddListener(ConfirmPlacement);
        if (cancelPlacementBtn != null) cancelPlacementBtn.onClick.AddListener(CancelPlacement);
        if (timeInput != null)
        {
            timeInput.onValueChanged.AddListener(CalculateAndDisplayVelocity);
        }
    }

    // 🌟 현재 구간이 1개라도 있는지 실시간 판별
    public bool IsPlacementLocked()
    {
        if (contentTransform == null) return false;
        return contentTransform.GetComponentsInChildren<SegmentRow>().Length > 0;
    }

    public void AddNewSegment()
    {
        if (segmentRowPrefab == null || contentTransform == null) return;

        // 구간이 0개일 때만 팝업 띄우기
        if (!IsPlacementLocked())
        {
            if (initialPlacementPopup != null) initialPlacementPopup.SetActive(true);
            return;
        }

        CreateSegmentRow();
    }

    private void ConfirmPlacement()
    {
        if (initialPlacementPopup != null) initialPlacementPopup.SetActive(false);
        CreateSegmentRow(); 
    }

    private void CancelPlacement()
    {
        if (initialPlacementPopup != null) initialPlacementPopup.SetActive(false);
        Debug.Log("초기 배치 확정 취소됨.");
    }

    private void CreateSegmentRow()
    {
        GameObject newRow = Instantiate(segmentRowPrefab, contentTransform, false);
        UpdateSegmentNumbers(); 
        Debug.Log($"✅ 구간 추가됨 (총 {contentTransform.GetComponentsInChildren<SegmentRow>().Length}개)");
    }

    public void DeleteSegment(GameObject rowObj)
    {
        if (rowObj == null) return;
        DestroyImmediate(rowObj);
        UpdateSegmentNumbers();
    }

    // 🌟 1. 순차적 번호 부여 및 UI 갱신 (트리 번호 로직 대체)
    public void UpdateSegmentNumbers()
    {
        Canvas.ForceUpdateCanvases();
        // 🚨 반드시 (true)를 넣어 접혀서 비활성화된 오브젝트까지 모두 포함해야 번호가 안 꼬임!
        SegmentRow[] allRows = contentTransform.GetComponentsInChildren<SegmentRow>(true);
        
        int[] counters = new int[3]; 

        for (int i = 0; i < allRows.Length; i++)
        {
            SegmentRow row = allRows[i];
            int lvl = row.indentLevel;

            counters[lvl]++; 
            for (int j = lvl + 1; j < counters.Length; j++) counters[j] = 0;

            string id = counters[0].ToString();
            if (lvl >= 1) id += "-" + counters[1];
            if (lvl >= 2) id += "-" + counters[2];

            row.segmentID = id;

            // 자식 존재 여부 판별 (내 다음 항목이 나보다 레벨이 높으면 자식이 있는 것)
            bool hasChildren = false;
            if (i < allRows.Length - 1 && allRows[i + 1].indentLevel > lvl)
            {
                hasChildren = true;
            }

            row.ApplyTreeUI(hasChildren); 
        }
    }

    // 🌟 4. EnterEditMode 롤백 (GetPreviousRow 사용)
    public void EnterEditMode(SegmentRow row)
    {
        if (row == null) return;
        
        currentEditingRow = row;
        isEditMode = true; 
        
        // 🚨 핵심: 진입하자마자 기존 화면의 찌꺼기를 먼저 싹 청소!
        ClearAllEditUI(); 
        if (interactionBlockerPanel != null) interactionBlockerPanel.SetActive(false);
        
        if (editStatusText != null) editStatusText.text = "코트 위 선수를 선택하세요.";
        if (mainListPanel != null) mainListPanel.SetActive(false);
        if (segmentEditPanel != null) segmentEditPanel.SetActive(true);

        try 
        {
            if (row.hasData)
            {
                MovePlayersToSegmentStart(row);
                if (pathDisplayToggle != null) pathDisplayToggle.isOn = row.showPathDuringPlayback;
                if (timeInput != null) timeInput.text = row.savedTimeText;
                
                // 🌟 저장된 데이터를 여기서 화면에 뿌려줌 (이제 맨 밑에서 자폭하지 않음!)
                LoadSegmentDataToUI(row); 
            }
            else 
            {
                SegmentRow parentRow = GetTargetParent(row);
                if (parentRow != null && parentRow.hasData)
                {
                    foreach (var kvp in parentRow.segmentData)
                    {
                        PlayerToken player = kvp.Key;
                        MovementData parentData = parentRow.segmentData[player];
                        if (parentData.waypoints.Count > 0)
                        {
                            // 🌟 데이터에 들어있는 값 자체가 이미 0~1 앵커 비율이므로 변환기 없이 바로 사용!
                            Vector2 normPos = parentData.waypoints[parentData.waypoints.Count - 1];

                            RectTransform playerRect = player.GetComponent<RectTransform>();
                            playerRect.anchorMin = normPos;
                            playerRect.anchorMax = normPos;
                            playerRect.anchoredPosition = Vector2.zero;
                        }
                    }
                }
                if (timeInput != null) timeInput.text = "1";
                if (pathDisplayToggle != null) pathDisplayToggle.isOn = true; 
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"🚨 데이터 로드 에러: {e.Message}");
        }
    }
    public void SaveAndExitEditMode()
    {
        if (currentEditingRow != null)
        {
            // 🌟 1. 현재 UI에 그려진 경로들을 데이터로 변환해서 SegmentRow에 저장
            if (pathDisplayToggle != null) 
            {
                currentEditingRow.showPathDuringPlayback = pathDisplayToggle.isOn;
            }

            currentEditingRow.segmentData.Clear();

            // 🌟 1. 코트 패널 위에 존재하는 모든 토큰(선수, 공)을 남김없이 싹 다 찾음!
            PlayerToken[] allTokensOnCourt = courtPanelRect.GetComponentsInChildren<PlayerToken>();

            foreach (PlayerToken player in allTokensOnCourt)
            {
                // 🌟 2. 궤적 유무와 상관없이, 현재 앵커(0~1 비율)를 무조건 시작점(startPosition)으로 저장!
                Vector2 normStart = player.GetComponent<RectTransform>().anchorMin; 
                MovementData data = new MovementData(player, normStart); 
                
                // 🌟 3. 만약 이 토큰에 그려진 궤적(Waypoint)이 존재한다면, 그때만 경로를 추가해 줌
                if (playerWaypoints.ContainsKey(player) && playerWaypoints[player] != null)
                {
                    foreach (GameObject wp in playerWaypoints[player])
                    {
                        Vector2 normWp = wp.GetComponent<RectTransform>().anchorMin;
                        data.waypoints.Add(normWp);
                    }
                }
                
                // 4. 안전하게 메모리에 안착
                currentEditingRow.segmentData.Add(player, data);
            }
            // 🌟 1. 이펙트 데이터 저장
            currentEditingRow.segmentEffects.Clear();
            foreach (var effectObj in currentEditEffects)
            {
                if (effectObj != null)
                {
                    EffectData eData = new EffectData();
                    eData.effectSprite = effectObj.GetComponent<UnityEngine.UI.Image>().sprite;
                    // 🌟 현재 코트에 예쁘게 고정되어 있는 0~1 앵커 비율을 쏙 빼와서 저장!
                    eData.position = effectObj.GetComponent<RectTransform>().anchorMin; 
                    eData.rotationZ = effectObj.transform.rotation.eulerAngles.z;
                    currentEditingRow.segmentEffects.Add(eData);
                }
            }

            // 🌟 2. 스탬프 데이터 저장
            currentEditingRow.segmentStamps.Clear();
            foreach (var kvp in currentEditStamps)
            {
                if (kvp.Value != null)
                {
                    currentEditingRow.segmentStamps.Add(kvp.Key, kvp.Value.GetComponent<UnityEngine.UI.Image>().sprite);
                }
            }
            currentEditingRow.savedTimeText = timeInput != null ? timeInput.text : "";
            
            currentEditingRow.SetDataStatus(true);
            // 🌟 시간 기본값 1초, 최솟값 0.1초 제한 적용
            float timeVal = 1f;
            if (timeInput != null && float.TryParse(timeInput.text, out float parsed))
            {
                timeVal = Mathf.Max(0.1f, parsed); 
            }
            
            
            currentEditingRow.savedTimeText = timeVal.ToString("F1"); // 소수점 1자리로 통일
            currentEditingRow.UpdateTimeUI(currentEditingRow.savedTimeText); // 목록 UI에 시간 띄우기!

            currentEditingRow.SetDataStatus(true);
            Debug.Log("✅ 구간 데이터 저장 완료!");
            // 저장이 끝날 때마다 전체 구간의 시작점들을 싹 맞춰줌!
            SyncAllSegmentStartPositions();
        }

        ExitEditMode();
    }

    public void ExitEditMode()
    {
        isEditMode = false;
        
        if (currentlySelectedToken != null)
        {
            currentlySelectedToken.SetHighlight(false);
            currentlySelectedToken = null;
        }

        ClearAllEditUI();

        if (timeInput != null) timeInput.text = "";
        if (velocityText != null) velocityText.text = "0.00";

        if (segmentEditPanel != null) segmentEditPanel.SetActive(false);
        if (mainListPanel != null) mainListPanel.SetActive(true);
        currentEditingRow = null;

        // 🚨 자네의 천재적인 로직 적용: 코트 위를 투명막으로 덮어 상호작용 원천 차단!
        if (interactionBlockerPanel != null) interactionBlockerPanel.SetActive(true);
    }

    public void TogglePlay(int order, SegmentRow row)
    {
        if (!row.hasData) return;

        bool willPlay = !row.isPlaying;
        row.SetPlayState(willPlay); 

        if (willPlay)
        {
            DrawPlaybackPaths(row); // 🌟 재생 시작 시 반투명 경로 그리기
            row.playbackCoroutine = StartCoroutine(PlaySegmentRoutine(row));
        }
        else
        {
            if (row.playbackCoroutine != null) StopCoroutine(row.playbackCoroutine);
            ClearPlaybackPaths(); // 🌟 강제 정지 시 반투명 경로 지우기
        }
    }
    private System.Collections.IEnumerator PlaySegmentRoutine(SegmentRow row)
    {
        float duration = 1f;
        if (!float.TryParse(row.savedTimeText, out duration) || duration <= 0) duration = 1f;

        // 🌟 [비편집 모드 전용 소환] 편집 창이 아닐 때만 재생용 오브젝트를 처음에 한 번 소환해둠
        List<GameObject> nonEditSpawnedObjects = new List<GameObject>();
        if (!isEditMode)
        {
            foreach (var eData in row.segmentEffects)
            {
                GameObject obj = Instantiate(effectPrefab, courtPanelRect, false);
                obj.transform.position = eData.position;
                obj.transform.rotation = Quaternion.Euler(0, 0, eData.rotationZ);
                obj.transform.localScale = Vector3.one;
                obj.GetComponent<UnityEngine.UI.Image>().sprite = eData.effectSprite;
                obj.GetComponent<RectTransform>().sizeDelta = new Vector2(50f, 50f);
                obj.transform.SetAsLastSibling();
                nonEditSpawnedObjects.Add(obj);
            }
            foreach (var kvp in row.segmentStamps)
            {
                GameObject stamp = Instantiate(stampIconPrefab, kvp.Key.transform, false);
                stamp.GetComponent<UnityEngine.UI.Image>().sprite = kvp.Value;
                RectTransform rect = stamp.GetComponent<RectTransform>();
                rect.anchoredPosition = Vector2.zero;
                stamp.transform.localScale = Vector3.one;
                stamp.transform.SetAsFirstSibling();
                stamp.AddComponent<UnityEngine.UI.LayoutElement>().ignoreLayout = true;
                nonEditSpawnedObjects.Add(stamp);
            }
        }

        // 🌟 1. 재생 시작: 즉시 이펙트와 스탬프를 투명하게 숨김 (Alpha = 0)
        SetEffectsAndStampsAlpha(0f);

        MovePlayersToSegmentStart(row);
        float elapsedTime = 0f;

        // 2. 선수들 궤적 이동 시뮬레이션
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / duration);
            foreach (var kvp in row.segmentData)
            {
                if (kvp.Value.waypoints.Count == 0) continue;
                
                // 🌟 FollowMultiWaypoints에 들어간 재료(startPosition, waypoints)가 이미 0~1이므로
                // 🌟 결과값도 당연히 완벽한 0~1 비율이 나옴! 그대로 앵커에 박으면 됨.
                Vector2 normPos = FollowMultiWaypoints(kvp.Value.startPosition, kvp.Value.waypoints, t);

                RectTransform playerRect = kvp.Key.GetComponent<RectTransform>();
                playerRect.anchorMin = normPos;
                playerRect.anchorMax = normPos;
                playerRect.anchoredPosition = Vector2.zero;
            }
            yield return null; 
        }
        // 최종 위치 고정 및 경로선 청소
        foreach (var kvp in row.segmentData)
        {
            if (kvp.Value.waypoints.Count > 0)
            {
                // 🌟 변환기 싹 지우고 바로 대입!
                Vector2 normPos = kvp.Value.waypoints[kvp.Value.waypoints.Count - 1];

                RectTransform playerRect = kvp.Key.GetComponent<RectTransform>();
                playerRect.anchorMin = normPos;
                playerRect.anchorMax = normPos;
                playerRect.anchoredPosition = Vector2.zero;
            }
        }
        // ClearPlaybackPaths();

        // 🌟 3. 이동 완료: 3초 정지 타이밍에 투명도를 원래대로 되돌림 (Alpha = 1)
        SetEffectsAndStampsAlpha(1f);

        // 3초간 정지 화면 연출
        yield return new WaitForSeconds(3f);

        // 🌟 4. 재생 종료 후 마무리
        if (!isEditMode)
        {
            // 메인 목록에서 재생한 거라면 생성했던 오브젝트 청소
            foreach (var obj in nonEditSpawnedObjects) if (obj != null) Destroy(obj);
            nonEditSpawnedObjects.Clear();
        }
        else
        {
            // 편집 모드 중이었다면 계속 편집할 수 있도록 선명한 상태(Alpha 1) 유지
            SetEffectsAndStampsAlpha(1f);
        }
        ClearPlaybackPaths();
        row.SetPlayState(false);
    }

    // 📐 여러 개의 점(분할점) 리스트를 '등속(Constant Speed)'으로 부드럽게 이어주는 수학 함수
    private Vector3 FollowMultiWaypoints(Vector3 start, List<Vector3> points, float progress)
    {
        if (points == null || points.Count == 0) return start;

        // 🌟 1. 각 구간별 실제 픽셀 거리를 계산하여 저장
        List<float> segmentDistances = new List<float>();
        float totalDistance = 0f;

        Vector3 currentStart = start;
        for (int i = 0; i < points.Count; i++)
        {
            // 코트 비율이 다를 수 있으므로, 0~1 비율을 실제 픽셀 가로세로에 곱해서 거리를 잼
            Vector2 p1 = new Vector2(currentStart.x * courtPanelRect.rect.width, currentStart.y * courtPanelRect.rect.height);
            Vector2 p2 = new Vector2(points[i].x * courtPanelRect.rect.width, points[i].y * courtPanelRect.rect.height);
            
            float dist = Vector2.Distance(p1, p2);
            segmentDistances.Add(dist);
            totalDistance += dist;

            currentStart = points[i];
        }

        // 제자리걸음 방지
        if (totalDistance <= 0f) return points[points.Count - 1];

        // 🌟 2. 전체 거리 중 현재 진행도(progress)에 따라 도달해야 할 '목표 누적 거리' 계산
        float targetDistance = progress * totalDistance;
        float accumulated = 0f;

        // 🌟 3. 목표 거리가 어느 구간에 속하는지 찾아서 비율(Lerp) 연산
        for (int i = 0; i < points.Count; i++)
        {
            float segDist = segmentDistances[i];
            
            // 이 구간 안에 목표 거리가 포함된다면
            if (accumulated + segDist >= targetDistance)
            {
                // 해당 구간 안에서 몇 %나 이동했는지 로컬 비율 계산
                float localT = (segDist == 0f) ? 0f : (targetDistance - accumulated) / segDist;
                
                Vector3 pStart = (i == 0) ? start : points[i - 1];
                Vector3 pEnd = points[i];
                
                return Vector3.Lerp(pStart, pEnd, localT);
            }
            accumulated += segDist;
        }

        // 부동소수점 오차로 빠져나올 경우를 대비한 안전장치
        return points[points.Count - 1];
    }

    // 🌟 PlayerRow.cs에서 개수를 물어볼 때 대답해주는 함수
    public int GetSegmentCount()
    {
        if (contentTransform == null) return 0;
        return contentTransform.GetComponentsInChildren<SegmentRow>().Length;
    }

    // 🌟 코트 위 선수를 클릭했을 때 호출되는 함수
    public void SelectPlayerToken(PlayerToken token)
    {
        // 1. 기존에 선택된 선수가 있으면 하이라이트 끄기
        if (currentlySelectedToken != null)
        {
            currentlySelectedToken.SetHighlight(false);
        }

        // 🚨 2. 새로 추가된 핵심 로직: 선수를 골랐으니, 기존에 선택되어 있던 '이펙트'는 선택 해제!
        if (currentlySelectedEffect != null)
        {
            currentlySelectedEffect.GetComponentInChildren<EffectRotator>(true)?.SetVisible(false);
            currentlySelectedEffect = null;
        }

        // 3. 새로운 선수 선택 및 하이라이트 켜기!
        currentlySelectedToken = token;
        currentlySelectedToken.SetHighlight(true);

        if (editStatusText != null)
        {
            editStatusText.text = $"선택됨: {token.numberText.text}번 (도착 지점을 클릭/드래그하세요)";
        }

        if (deletePathBtn != null) deletePathBtn.interactable = true;

        UpdatePathVisibility();
        UpdateVelocityUI();
        Debug.Log($"🏀 {token.numberText.text}번 선수 선택 완료 (이펙트 선택 해제됨)!");
    }

    // 🌟 코트를 클릭했을 때 호출되는 함수 (이펙트 선택 해제 + 기존 경로 그리기 완벽 병합)
    public void OnCourtClicked(Vector2 screenPosition)
    {
        // 🚨 이펙트가 활성화된 상태에서 빈 코트를 누르면 회전 아이콘을 끄고 선택 해제!
        if (currentlySelectedEffect != null)
        {
            currentlySelectedEffect.GetComponentInChildren<EffectRotator>(true)?.SetVisible(false);
            currentlySelectedEffect = null;
            
            if (editStatusText != null) editStatusText.text = "코트 위 요소를 선택하세요.";
            return; // 🌟 점을 찍지 않고 여기서 바로 탈출!
        }

        PlayerToken player = currentlySelectedToken;

        // 1. 해당 선수의 경로 리스트가 없다면 최초 생성
        if (!playerWaypoints.ContainsKey(player))
        {
            playerWaypoints[player] = new List<GameObject>();
            playerLines[player] = new List<GameObject>();
        }

        List<GameObject> points = playerWaypoints[player];
        List<GameObject> lines = playerLines[player];

        // 🌟 2. 새로운 점(Waypoint) 앵커 생성
        GameObject newWaypoint = Instantiate(waypointPrefab, waypointsContainer);
        RectTransform wpRect = newWaypoint.GetComponent<RectTransform>();

        // 월드 터치 좌표 -> 코트 기준 로컬 -> 0~1 비율 변환
        Vector3 localTouchPos = courtPanelRect.InverseTransformPoint(new Vector3(screenPosition.x, screenPosition.y, 0));
        Vector2 normPos = CoordinateConverter.ToNormalizedPosition(courtPanelRect, localTouchPos);

        // 앵커에 비율 박제!
        wpRect.anchorMin = normPos;
        wpRect.anchorMax = normPos;
        wpRect.anchoredPosition = Vector2.zero;

        newWaypoint.GetComponent<WaypointDrag>().ownerToken = player;

        // 3. 점 색상 변경 로직 (이전 점은 파란색, 새 점은 빨간색)
        if (points.Count > 0)
        {
            // 이전에 찍어둔 마지막 점은 이제 분할점이 되므로 색상 변경
            points[points.Count - 1].GetComponent<UnityEngine.UI.Image>().color = splitPointColor;
        }
        
        newWaypoint.GetComponent<UnityEngine.UI.Image>().color = finalPointColor; // 새 점은 최종 도착점
        points.Add(newWaypoint);

        // 🌟 4. 선(Line) 그리기 로직 (앵커 기반 수학적 계산으로 교체)
        Vector2 normStart = (points.Count == 1) 
            ? player.GetComponent<RectTransform>().anchorMin 
            : points[points.Count - 2].GetComponent<RectTransform>().anchorMin;
        
        Vector2 normEnd = newWaypoint.GetComponent<RectTransform>().anchorMin;

        Vector3 localStart = CoordinateConverter.ToLocalPosition(courtPanelRect, normStart);
        Vector3 localEnd = CoordinateConverter.ToLocalPosition(courtPanelRect, normEnd);
        Vector3 localDir = localEnd - localStart;

        GameObject newLine = Instantiate(pathLinePrefab, waypointsContainer);
        newLine.transform.SetAsFirstSibling(); 
        RectTransform lineRect = newLine.GetComponent<RectTransform>();

        // 시작점 앵커 고정
        lineRect.anchorMin = normStart;
        lineRect.anchorMax = normStart;
        lineRect.anchoredPosition = Vector2.zero;

        // 길이 및 각도 고정
        lineRect.sizeDelta = new Vector2(localDir.magnitude, 5f); 
        lineRect.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(localDir.y, localDir.x) * Mathf.Rad2Deg);

        lines.Add(newLine);
        
        UpdateVelocityUI();
    }
    // 🌟 마법 1: 점이 움직일 때마다 선을 고무줄처럼 다시 그려주는 함수
    public void RedrawLinesForPlayer(PlayerToken player)
    {
        if (!playerWaypoints.ContainsKey(player) || !playerLines.ContainsKey(player)) return;

        List<GameObject> points = playerWaypoints[player];
        List<GameObject> lines = playerLines[player];

        for (int i = 0; i < lines.Count; i++)
        {
            // 🌟 1. 갱신이 느린 위치(position) 대신 완벽한 0~1 앵커 비율을 직접 빼옵니다.
            Vector2 normStart = (i == 0) 
                ? player.GetComponent<RectTransform>().anchorMin 
                : points[i - 1].GetComponent<RectTransform>().anchorMin;
            
            Vector2 normEnd = points[i].GetComponent<RectTransform>().anchorMin;

            // 🌟 2. 0~1 비율을 코트 기준 로컬 픽셀로 변환! (수학적 절대 계산)
            Vector3 localStart = CoordinateConverter.ToLocalPosition(courtPanelRect, normStart);
            Vector3 localEnd = CoordinateConverter.ToLocalPosition(courtPanelRect, normEnd);
            Vector3 localDir = localEnd - localStart;

            RectTransform lineRect = lines[i].GetComponent<RectTransform>();
            
            // 🌟 3. 선의 시작점을 0~1 앵커로 고정
            lineRect.anchorMin = normStart;
            lineRect.anchorMax = normStart;
            lineRect.anchoredPosition = Vector2.zero;

            // 🌟 4. 정확히 계산된 픽셀 거리와 각도 적용
            lineRect.sizeDelta = new Vector2(localDir.magnitude, 5f);
            lineRect.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(localDir.y, localDir.x) * Mathf.Rad2Deg);
        }
        UpdateVelocityUI(); 
    }

    // 🌟 마법 2: 선택된 선수만 선명하게, 나머지는 반투명하게 만드는 함수
    public void UpdatePathVisibility()
    {
        foreach (var kvp in playerWaypoints)
        {
            PlayerToken p = kvp.Key;
            
            // 🌟 현재 선택된 선수인지 확인 (true / false)
            bool isActive = (p == currentlySelectedToken); 
            float alpha = isActive ? 1f : 0.3f; 

            // 점 투명도 및 상호작용 조절
            foreach (var pt in kvp.Value)
            {
                Image img = pt.GetComponent<Image>();
                Color c = img.color;
                c.a = alpha;
                img.color = c;
                
                // 🌟 핵심: 비활성이면 마우스가 통과해버림!
                img.raycastTarget = isActive; 
            }

            // 선 투명도 및 상호작용 조절
            foreach (var line in playerLines[p])
            {
                Image img = line.GetComponent<Image>();
                Color c = img.color;
                c.a = alpha;
                img.color = c;
                
                img.raycastTarget = isActive; 
            }
        }
    }

    // 🌟 마법 3: 선택된 선수의 경로를 싹 지우는 함수 (버튼 연결용)
    public void ClearSelectedPlayerPath()
    {
        if (currentlySelectedToken == null || !playerWaypoints.ContainsKey(currentlySelectedToken)) return;

        // 화면에서 오브젝트 삭제
        foreach(var pt in playerWaypoints[currentlySelectedToken]) Destroy(pt);
        foreach(var ln in playerLines[currentlySelectedToken]) Destroy(ln);

        // 딕셔너리 리스트 비우기
        playerWaypoints[currentlySelectedToken].Clear();
        playerLines[currentlySelectedToken].Clear();

        Debug.Log($"🗑️ {currentlySelectedToken.numberText.text}번 선수의 경로 삭제 완료!");
    }
    // 🌟 1. 총 이동 거리 계산
    private float GetTotalPathDistance(PlayerToken player)
    {
        if (!playerWaypoints.ContainsKey(player) || playerWaypoints[player].Count == 0) return 0f;

        List<GameObject> points = playerWaypoints[player];
        float totalDistance = 0f;
        
        // 출발점 -> 첫 번째 점 거리
        Vector3 startPos = player.transform.position; // 🚨 이후 구간 연결 시 수정될 부분
        totalDistance += Vector3.Distance(startPos, points[0].transform.position);

        // 나머지 점들 사이의 거리
        for (int i = 0; i < points.Count - 1; i++)
        {
            totalDistance += Vector3.Distance(points[i].transform.position, points[i + 1].transform.position);
        }

        return totalDistance;
    }

    // 🌟 2. 속도 계산 및 UI 적용
    public void CalculateAndDisplayVelocity(string timeStr)
    {
        if (currentlySelectedToken == null || velocityText == null) return;

        if (float.TryParse(timeStr, out float time) && time > 0)
        {
            float pixelDistance = GetTotalPathDistance(currentlySelectedToken);
            
            // 🌟 FIBA 농구장 반코트 가로 15m 기준 비례식 계산
            float courtWidthInMeters = 15f; 
            
            // CourtPanel의 픽셀 너비를 15m로 나누어 1m당 픽셀 수를 구함 (연결 안 됐을 경우 기본값 100)
            float pixelsPerMeter = courtPanelRect != null ? courtPanelRect.rect.width / courtWidthInMeters : 100f; 
            
            // 픽셀 거리를 실제 미터(m) 거리로 변환
            float distanceInMeters = pixelDistance / pixelsPerMeter; 
            
            // 초속(m/s) 계산 후 시속(km/h)으로 변환
            float velocityMPS = distanceInMeters / time; 
            float velocityKMH = velocityMPS * 3.6f;
            
            velocityText.text = velocityKMH.ToString("F2"); 
        }
        else
        {
            velocityText.text = "0.00";
        }
    }
    public void UpdateVelocityUI()
    {
        if (currentlySelectedToken == null) 
        {
            if (velocityText != null) velocityText.text = "0.00";
            return; // 🚨 선수가 없으면 딕셔너리 접근 전에 무조건 차단!
        }
        if (timeInput != null)
        {
            CalculateAndDisplayVelocity(timeInput.text);
        }
    }
    private void LoadSegmentDataToUI(SegmentRow row)
    {
        // 1. 기존 선수들의 경로/점 불러오기 로직
        foreach (var kvp in row.segmentData)
        {
            PlayerToken player = kvp.Key;
            MovementData data = kvp.Value;
            
            playerWaypoints[player] = new List<GameObject>();
            playerLines[player] = new List<GameObject>();
            
            for (int i = 0; i < data.waypoints.Count; i++)
            {
                // GameObject newWaypoint = Instantiate(waypointPrefab, waypointsContainer);
                // newWaypoint.transform.position = data.waypoints[i];
                // newWaypoint.GetComponent<WaypointDrag>().ownerToken = player;
                // newWaypoint.GetComponent<UnityEngine.UI.Image>().color = (i == data.waypoints.Count - 1) ? finalPointColor : splitPointColor;
                // playerWaypoints[player].Add(newWaypoint);

                GameObject newWaypoint = Instantiate(waypointPrefab, waypointsContainer);
                RectTransform wpRect = newWaypoint.GetComponent<RectTransform>();

                // 🌟 이미 저장된 데이터가 완벽한 0~1 비율이므로 변환기 싹 삭제하고 바로 대입!
                Vector2 normPos = data.waypoints[i];

                wpRect.anchorMin = normPos;
                wpRect.anchorMax = normPos;
                wpRect.anchoredPosition = Vector2.zero;
                
                newWaypoint.GetComponent<WaypointDrag>().ownerToken = player;
                newWaypoint.GetComponent<UnityEngine.UI.Image>().color = (i == data.waypoints.Count - 1) ? finalPointColor : splitPointColor;
                playerWaypoints[player].Add(newWaypoint);
            }
            
            for (int i = 0; i < data.waypoints.Count; i++)
            {
                GameObject newLine = Instantiate(pathLinePrefab, waypointsContainer);
                newLine.transform.SetAsFirstSibling(); 
                playerLines[player].Add(newLine);
            }
            
            RedrawLinesForPlayer(player);
        }

        // 🌟 2. 수정: 거대화 버그 해결 (SetNativeSize 삭제 및 50x50 강제 고정)
        foreach (var eData in row.segmentEffects)
        {
            GameObject obj = Instantiate(effectPrefab, courtPanelRect, false);

            // 🌟 절대 좌표(position) 대신 0~1 앵커 비율로 완벽 고정!
            RectTransform effectRect = obj.GetComponent<RectTransform>();
            effectRect.anchorMin = eData.position;
            effectRect.anchorMax = eData.position;
            effectRect.anchoredPosition = Vector2.zero;

            obj.transform.rotation = Quaternion.Euler(0, 0, eData.rotationZ);
            obj.transform.localScale = Vector3.one;
            
            // 🚨 크기를 50x50 (또는 자네가 원하는 이펙트 크기)로 강제 고정!
            obj.GetComponent<RectTransform>().sizeDelta = new Vector2(50f, 50f); 

            UnityEngine.UI.Image img = obj.GetComponent<UnityEngine.UI.Image>();
            if (img != null)
            {
                img.sprite = eData.effectSprite;
                img.raycastTarget = true; // 편집 모드니 클릭 가능하게 켬
            }
            
            obj.transform.SetAsLastSibling();
            currentEditEffects.Add(obj);
        }

        // 🌟 3. 수정: 저장된 스탬프를 선수 밑에 물리적으로 소환 + 딕셔너리 등록
        foreach (var kvp in row.segmentStamps)
        {
            PlayerToken player = kvp.Key;
            GameObject stamp = Instantiate(stampIconPrefab, player.transform, false);
            stamp.GetComponent<UnityEngine.UI.Image>().sprite = kvp.Value;
            
            RectTransform rect = stamp.GetComponent<RectTransform>();
            rect.anchoredPosition = Vector2.zero;
            stamp.transform.SetAsFirstSibling();
            stamp.transform.localScale = Vector3.one;
            
            UnityEngine.UI.LayoutElement layout = stamp.GetComponent<UnityEngine.UI.LayoutElement>();
            if (layout == null) layout = stamp.AddComponent<UnityEngine.UI.LayoutElement>();
            layout.ignoreLayout = true;

            currentEditStamps[player] = stamp; // 🚨 재등록
        }
        
        UpdatePathVisibility();
        UpdateVelocityUI();
    }
    public void MovePlayersToSegmentStart(SegmentRow row)
    {
        if (!row.hasData) return;

        foreach (var kvp in row.segmentData)
        {
            PlayerToken player = kvp.Key;
            MovementData data = kvp.Value;
            RectTransform plRect = player.GetComponent<RectTransform>();

            // 🌟 이미 data.startPosition 자체가 0~1 비율이므로 복잡한 계산이 필요 없음!
            Vector2 normPos = data.startPosition; 

            // 앵커에 비율 박제!
            plRect.anchorMin = normPos;
            plRect.anchorMax = normPos;
            plRect.anchoredPosition = Vector2.zero;
        }
        Debug.Log($"텔레포트: {row.gameObject.name}의 초기 위치로 이동 완료!");
    }
    private void DrawPlaybackPaths(SegmentRow row)
    {
        ClearPlaybackPaths();

        if (!row.showPathDuringPlayback) return;

        foreach (var kvp in row.segmentData)
        {
            MovementData data = kvp.Value;
            if (data.waypoints.Count == 0) continue;

            // 🌟 1. 저장된 0~1 비율 데이터 바로 사용
            Vector2 normStart = data.startPosition;

            // 선(Line) 반투명하게 그리기
            for (int i = 0; i < data.waypoints.Count; i++)
            {
                Vector2 normEnd = data.waypoints[i];

                GameObject newLine = Instantiate(pathLinePrefab, waypointsContainer);
                newLine.transform.SetAsFirstSibling();
                RectTransform lineRect = newLine.GetComponent<RectTransform>();

                // 🌟 2. 0~1 비율을 코트 기준 로컬 픽셀로 환산
                Vector3 localStart = CoordinateConverter.ToLocalPosition(courtPanelRect, normStart);
                Vector3 localEnd = CoordinateConverter.ToLocalPosition(courtPanelRect, normEnd);
                Vector3 localDir = localEnd - localStart;

                // 🌟 3. 시작점 앵커 고정
                lineRect.anchorMin = normStart;
                lineRect.anchorMax = normStart;
                lineRect.anchoredPosition = Vector2.zero;

                // 🌟 4. 거리 및 각도 계산
                lineRect.sizeDelta = new Vector2(localDir.magnitude, 5f);
                lineRect.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(localDir.y, localDir.x) * Mathf.Rad2Deg);
                
                Image img = newLine.GetComponent<Image>();
                Color c = img.color;
                c.a = 0.4f; 
                img.color = c;
                img.raycastTarget = false; 

                playbackTempObjects.Add(newLine);
                
                // 다음 선을 위해 시작점을 현재 도착점으로 갱신
                normStart = normEnd; 
            }
            
            // 점(Waypoint) 반투명하게 그리기
            for (int i = 0; i < data.waypoints.Count; i++)
            {
                GameObject newWaypoint = Instantiate(waypointPrefab, waypointsContainer);
                RectTransform wpRect = newWaypoint.GetComponent<RectTransform>();

                // 🌟 0~1 비율을 앵커에 박아버림!
                wpRect.anchorMin = data.waypoints[i];
                wpRect.anchorMax = data.waypoints[i];
                wpRect.anchoredPosition = Vector2.zero;
                
                Image img = newWaypoint.GetComponent<Image>();
                Color baseColor = (i == data.waypoints.Count - 1) ? finalPointColor : splitPointColor;
                baseColor.a = 0.4f; 
                img.color = baseColor;
                img.raycastTarget = false;
                
                playbackTempObjects.Add(newWaypoint);
            }
        }
    }

    // 🌟 재생 모드 전용 반투명 경로 지우기 함수
    private void ClearPlaybackPaths()
    {
        foreach (var obj in playbackTempObjects)
        {
            if (obj != null) Destroy(obj);
        }
        playbackTempObjects.Clear();
    }
    // 모든 구간을 순회하며 '이전 구간 최종 위치'를 '다음 구간 초기 위치'로 자동 동기화
    // 🌟 3. 이전 줄 기반으로 시작점 자동 동기화 롤백
    public void SyncAllSegmentStartPositions()
    {
        if (contentTransform == null) return;
        SegmentRow[] allRows = contentTransform.GetComponentsInChildren<SegmentRow>();

        for (int i = 1; i < allRows.Length; i++) 
        {
            SegmentRow currentRow = allRows[i];
            // 🌟 수정: 무조건 윗줄(allRows[i-1])이 아니라 '직속 부모'를 기준으로 삼음!
            SegmentRow parentRow = GetTargetParent(currentRow); 

            if (parentRow != null && parentRow.hasData && currentRow.hasData)
            {
                foreach (var kvp in currentRow.segmentData)
                {
                    PlayerToken player = kvp.Key;
                    if (parentRow.segmentData.ContainsKey(player))
                    {
                        MovementData parentData = parentRow.segmentData[player];
                        Vector3 parentFinalPos = (parentData.waypoints != null && parentData.waypoints.Count > 0) 
                                               ? parentData.waypoints[parentData.waypoints.Count - 1] 
                                               : parentData.startPosition;
                        kvp.Value.startPosition = parentFinalPos;
                    }
                }
            }
        }
    }
    // 🌟 2. 역추적 함수 대신, 바로 이전 줄을 찾는 직관적 함수로 롤백
    public SegmentRow GetPreviousRow(SegmentRow currentRow)
    {
        if (currentRow == null || contentTransform == null) return null;
        
        int index = currentRow.transform.GetSiblingIndex();
        if (index > 0)
        {
            return contentTransform.GetChild(index - 1).GetComponent<SegmentRow>();
        }
        return null;
    }
    // 🌟 [+] 버튼 누를 때 하위/연속 구간 생성 로직
    public void CreateChildSegment(SegmentRow parentRow)
    {
        if (parentRow == null) return;

        // 🌟 수정: 부모 바로 밑이 아니라, 내 자손들 중 가장 맨 밑 꼬리칸을 찾아서 그 뒤에 삽입
        int targetIndex = parentRow.transform.GetSiblingIndex();
        int parentLevel = parentRow.indentLevel;

        for (int i = targetIndex + 1; i < contentTransform.childCount; i++)
        {
            SegmentRow nextRow = contentTransform.GetChild(i).GetComponent<SegmentRow>();
            if (nextRow != null && nextRow.indentLevel > parentLevel)
                targetIndex = i; // 내 자식/손자면 인덱스 밀어내기
            else
                break; // 나랑 레벨이 같거나 작으면(다른 가지면) 스톱
        }

        GameObject newRow = Instantiate(segmentRowPrefab, contentTransform, false);
        SegmentRow rowScript = newRow.GetComponent<SegmentRow>();

        newRow.transform.SetSiblingIndex(targetIndex + 1); // 꼬리칸 바로 뒤에 추가!
        rowScript.indentLevel = Mathf.Min(parentLevel + 1, 2);

        if (parentRow.indentLevel == 0 && parentRow.isFolded) ToggleFold(parentRow);
        else UpdateSegmentNumbers(); 
    }

    // 🌟 1차원 배열 중첩 폴딩 & 애니메이션 실행 로직
    public void ToggleFold(SegmentRow mainRow)
    {
        // Level 2는 버튼이 없으니 작동하면 안 됨
        if (mainRow == null || mainRow.indentLevel >= 2) return; 

        mainRow.isFolded = !mainRow.isFolded;
        
        // 🌟 회전 애니메이션 실행!
        mainRow.AnimateFoldIcon(mainRow.isFolded);

        int startIndex = mainRow.transform.GetSiblingIndex() + 1;
        
        for (int i = startIndex; i < contentTransform.childCount; i++)
        {
            SegmentRow row = contentTransform.GetChild(i).GetComponent<SegmentRow>();
            if (row != null)
            {
                // 나보다 레벨이 같거나 작으면 (예: 내가 1-1인데 1-2나 2를 만나면) 남의 구역이므로 정지!
                if (row.indentLevel <= mainRow.indentLevel) break; 
                
                row.gameObject.SetActive(!mainRow.isFolded);
                
                // 부모가 펼쳐질 때 자식들의 꼬인 상태 초기화 (옵션)
                if (!mainRow.isFolded) row.isFolded = false; 
            }
        }
        UpdateSegmentNumbers(); 
    }
    // 🌟 추가/교체: Level 1은 부모(0)를 찾고, Level 2는 바로 앞(index-1)을 찾는 마법의 함수
    public SegmentRow GetTargetParent(SegmentRow currentRow)
    {
        if (currentRow == null || contentTransform == null) return null;
        
        int currentIndex = currentRow.transform.GetSiblingIndex();
        if (currentIndex <= 0) return null;

        int myLvl = currentRow.indentLevel;

        // Level 1(1-2)이나 Level 0(2)이면, 무조건 위로 거슬러 올라가며 가장 가까운 Level 0을 찾음!
        if (myLvl == 0 || myLvl == 1)
        {
            for (int i = currentIndex - 1; i >= 0; i--)
            {
                SegmentRow prevRow = contentTransform.GetChild(i).GetComponent<SegmentRow>();
                if (prevRow != null && prevRow.indentLevel == 0) return prevRow;
            }
        }
        // Level 2(1-1-2)면 묻지도 따지지도 않고 무조건 바로 윗줄(1-1-1)을 부모로 삼음!
        else if (myLvl == 2) 
        {
            return contentTransform.GetChild(currentIndex - 1).GetComponent<SegmentRow>();
        }
        
        return null;
    }
    // 🌟 1. 우측 패널에서 스탬프 아이콘을 클릭했을 때 실행할 함수
    public void ApplyStampToSelectedPlayer(Sprite stampSprite)
    {
        if (currentlySelectedToken == null) return;

        if (currentEditStamps.ContainsKey(currentlySelectedToken))
        {
            Destroy(currentEditStamps[currentlySelectedToken]);
        }

        // false로 스케일 변조 방지하며 생성
        GameObject newStamp = Instantiate(stampIconPrefab, currentlySelectedToken.transform, false);
        newStamp.GetComponent<UnityEngine.UI.Image>().sprite = stampSprite;
        
        RectTransform rect = newStamp.GetComponent<RectTransform>();
        
        // 🌟 1. 크기: 내가 이전 코드에 썼던 sizeDelta, SetNativeSize 전부 삭제! (프리팹 설정 그대로 유지됨)
        
        // 🌟 2. 위치: Y위치 60 버리고 (0, 0) 정중앙으로 세팅!
        rect.anchoredPosition = Vector2.zero; 
        
        // 🌟 3. 정렬: 선수 이미지 '아래(뒤)'에 렌더링 되도록 계층 맨 위로 올림!
        newStamp.transform.SetAsFirstSibling(); 
        
        // 🌟 4. 무적 방어: 스케일 1 강제 고정 및 어떤 부모 레이아웃 그룹에도 구애받지 않게 코드로 못 박기!
        newStamp.transform.localScale = Vector3.one; 
        
        UnityEngine.UI.LayoutElement layout = newStamp.GetComponent<UnityEngine.UI.LayoutElement>();
        if (layout == null) layout = newStamp.AddComponent<UnityEngine.UI.LayoutElement>();
        layout.ignoreLayout = true;

        currentEditStamps[currentlySelectedToken] = newStamp;
        Debug.Log("✅ 스탬프 적용: 크기 유지, Y=0, 플레이어 뒤쪽 배치 완료!");
    }
    // 이전에 선언해 둔 currentEditEffects 리스트를 활용하는 함수네
    public void AddEditEffect(GameObject effectObj)
    {
        if (!currentEditEffects.Contains(effectObj))
        {
            currentEditEffects.Add(effectObj);
        }
    }
    // 🌟 이펙트 선택 시 회전 아이콘 토글 완벽 제어
    public void SelectEffect(GameObject effect)
    {
        // 🚨 1. 새로운 놈을 선택했다면, 기존에 켜져 있던 놈의 회전 아이콘을 칼같이 꺼버림!
        if (currentlySelectedEffect != null && currentlySelectedEffect != effect)
        {
            currentlySelectedEffect.GetComponentInChildren<EffectRotator>(true)?.SetVisible(false);
        }

        // 2. 이펙트를 잡았으니 선수 선택은 깔끔하게 해제
        if (effect != null && currentlySelectedToken != null)
        {
            currentlySelectedToken.SetHighlight(false);
            currentlySelectedToken = null;
        }

        // 3. 타겟 변경 및 새로운 이펙트의 회전 아이콘 활성화!
        currentlySelectedEffect = effect;
        if (currentlySelectedEffect != null)
        {
            currentlySelectedEffect.GetComponentInChildren<EffectRotator>(true)?.SetVisible(true);
        }
    }

    // 🌟 1. EffectBox 삭제 버튼에 연결할 함수!
    // 🌟 세그먼트를 삭제할 때 호출할 궁극의 청소/삭제 함수
    public void DeleteSegment(SegmentRow row)
    {
        if (row == null) return;

        // 🚨 1. 만약 삭제하려는 세그먼트가 '현재 편집 중'인 세그먼트라면?
        if (isEditMode && currentEditingRow == row)
        {
            // 우리가 이전에 만든 ExitEditMode() 안에 ClearAllEditUI()가 있으므로
            // 코트 위에 떠 있던 편집용 이펙트와 스탬프가 원자 단위로 분해됨.
            ExitEditMode(); 
        }

        // 🚨 2. 만약 삭제하려는 세그먼트가 '재생 중'이라면?
        if (row.isPlaying)
        {
            row.SetPlayState(false);
            StopAllCoroutines(); // 진행 중인 이동/투명도 코루틴 강제 정지
            
            // 코루틴이 멈추면서 미처 삭제되지 못한 '재생용 유령(이펙트/스탬프)'들 무식하게 강제 철거
            ForceCleanUpPlaybackGhosts();
        }

        // 🚨 3. 데이터 리스트 깔끔하게 비우기 (메모리 누수 방지)
        row.segmentEffects.Clear();
        row.segmentStamps.Clear();
        row.segmentData.Clear();

        // 🚨 4. UI 리스트에서 제거 및 실제 오브젝트 파괴
        // 만약 Manager 쪽에 segmentRows 같은 List<SegmentRow> 변수가 있다면 아래처럼 Remove 해줘야 함
        // if (allSegmentRows.Contains(row)) allSegmentRows.Remove(row);
        
        Destroy(row.gameObject);
        Debug.Log("🗑️ 세그먼트와 관련된 모든 이펙트/스탬프 찌꺼기 완벽 삭제 완료!");
    }

    // 🌟 (보조 함수) 코루틴 강제 종료 시 코트에 남은 유령 클론들을 싹 쓸어버리는 예비 청소부
    private void ForceCleanUpPlaybackGhosts()
    {
        // 1. 코트 패널 위에 남은 이펙트 유령 제거 (선수, 웨이포인트, 선은 제외)
        if (courtPanelRect != null)
        {
            for (int i = courtPanelRect.childCount - 1; i >= 0; i--)
            {
                Transform child = courtPanelRect.GetChild(i);
                if (child.name.Contains("(Clone)") && 
                    child.GetComponent<PlayerToken>() == null && 
                    !child.name.Contains("PathLine") && 
                    !child.name.Contains("Waypoint"))
                {
                    Destroy(child.gameObject);
                }
            }
        }

        // 2. 선수 머리 위에 남은 스탬프 유령 제거
        PlayerToken[] allPlayers = FindObjectsByType<PlayerToken>(FindObjectsInactive.Exclude);
        foreach (var player in allPlayers)
        {
            for (int i = player.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = player.transform.GetChild(i);
                // 이름에 Stamp가 들어가거나 IgnoreLayout이 켜진 놈들은 가차 없이 파괴
                UnityEngine.UI.LayoutElement le = child.GetComponent<UnityEngine.UI.LayoutElement>();
                if (child.name.Contains("Stamp") || (le != null && le.ignoreLayout))
                {
                    Destroy(child.gameObject);
                }
            }
        }
    }

    // 🌟 2. StampBox 삭제 버튼에 연결할 함수!
    public void DeleteStampFromSelectedPlayer()
    {
        if (currentlySelectedToken == null)
        {
            Debug.LogWarning("스탬프를 삭제할 선수를 먼저 선택해주세요!");
            return;
        }

        if (currentEditStamps.ContainsKey(currentlySelectedToken))
        {
            Destroy(currentEditStamps[currentlySelectedToken]);
            currentEditStamps.Remove(currentlySelectedToken);
            Debug.Log("🗑️ 선수 스탬프 삭제 완료!");
        }
    }
    // 🌟 추가: 자네가 짚어준 규칙대로 이펙트와 스탬프의 투명도(Alpha)를 제어하는 함수
    private void SetEffectsAndStampsAlpha(float alphaValue)
    {
        // 1. CourtPanel 산하: PlayerToken, 웨이포인트, 경로선을 제외한 전부에 대해 투명도 처리
        if (courtPanelRect != null)
        {
            for (int i = 0; i < courtPanelRect.childCount; i++)
            {
                Transform child = courtPanelRect.GetChild(i);
                string name = child.name;

                // 🚨 방패(InteractionBlocker) 투명도 조절에서 완벽 제외!
                if (child.GetComponent<PlayerToken>() != null || 
                    name.Contains("Waypoint") || 
                    name.Contains("PathLine") || 
                    name.Contains("Line") ||
                    name.Contains("InteractionBlocker")) 
                {
                    continue; 
                }

                // 그 외 모든 요소(이펙트 등) 하위의 Image 투명도 조절
                foreach (UnityEngine.UI.Image img in child.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                {
                    Color c = img.color;
                    c.a = alphaValue;
                    img.color = c;
                }
            }
        }

        // 2. Stamp 제어: 모든 PlayerToken의 자식 중 스탬프 아이콘을 찾아 투명도 처리
        PlayerToken[] allPlayers = FindObjectsByType<PlayerToken>(FindObjectsInactive.Exclude);
        foreach (var player in allPlayers)
        {
            for (int i = 0; i < player.transform.childCount; i++)
            {
                Transform child = player.transform.GetChild(i);
                UnityEngine.UI.LayoutElement le = child.GetComponent<UnityEngine.UI.LayoutElement>();
                
                // 🚨 핵심 방어: 하이라이트(Highlight) 오브젝트가 IgnoreLayout 때문에 스탬프로 오인되어 투명해지는 버그 차단!
                if (child.name.Contains("Stamp") || (le != null && le.ignoreLayout && !child.name.Contains("Highlight")))
                {
                    foreach (UnityEngine.UI.Image img in child.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                    {
                        Color c = img.color;
                        c.a = alphaValue;
                        img.color = c;
                    }
                }
            }
        }
    }
    // 🌟 추가: 코트 위의 편집용 점, 선, 이펙트, 스탬프를 모조리 파괴하는 무적의 청소부
    public void ClearAllEditUI()
    {
        // 1. 경로 청소
        foreach (var kvp in playerWaypoints) foreach (var pt in kvp.Value) if (pt != null) Destroy(pt);
        foreach (var kvp in playerLines) foreach (var ln in kvp.Value) if (ln != null) Destroy(ln);
        playerWaypoints.Clear();
        playerLines.Clear();

        // 2. 이펙트 청소
        foreach (var effect in currentEditEffects) if (effect != null) Destroy(effect);
        currentEditEffects.Clear();

        // 3. 스탬프 청소 (딕셔너리 비우기)
        foreach (var stamp in currentEditStamps.Values) if (stamp != null) Destroy(stamp);
        currentEditStamps.Clear();

        // 4. (쐐기 박기) 혹시라도 PlayerToken에 좀비처럼 남아있는 스탬프 색출 파괴
        PlayerToken[] allPlayers = FindObjectsByType<PlayerToken>(FindObjectsInactive.Exclude);
        foreach (var player in allPlayers)
        {
            for (int i = player.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = player.transform.GetChild(i);
                UnityEngine.UI.LayoutElement le = child.GetComponent<UnityEngine.UI.LayoutElement>();
                
                // 🚨 치명적 버그 수정: HighlightGlow가 스탬프 청소부에 의해 파괴되는 현상 완벽 방어!
                if (child.name.Contains("Stamp") || (le != null && le.ignoreLayout && !child.name.Contains("Highlight")))
                {
                    Destroy(child.gameObject);
                }
            }
        }

        currentlySelectedEffect = null;
    }
    // 🌟 1. EffectBox 삭제 버튼에 연결할 함수! (복구 완료)
    public void DeleteSelectedEffect()
    {
        if (currentlySelectedEffect != null)
        {
            // 1. 관리 리스트에서 제거
            currentEditEffects.Remove(currentlySelectedEffect);
            
            // 2. 화면에서 물리적 파괴
            Destroy(currentlySelectedEffect);
            
            // 3. 선택 상태 초기화
            currentlySelectedEffect = null;
            
            Debug.Log("🗑️ 선택된 이펙트 삭제 완료!");
        }
        else
        {
            Debug.LogWarning("삭제할 이펙트를 코트에서 먼저 클릭해주세요!");
        }
    }
}