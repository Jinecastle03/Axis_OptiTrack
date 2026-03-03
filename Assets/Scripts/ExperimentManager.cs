using UnityEngine;
using UnityEngine.XR;
using UnityEngine.UI; // 슬라이더용
using TMPro; // 텍스트용
using System.IO; // CSV 파일 저장용
using System; // 시간 기록용

public class ExperimentManager : MonoBehaviour
{
    [Header("1. 실험 조건 세팅")]
    [Tooltip("Optitrack_Origin 프리팹 9개 순서대로 넣기")]
    public GameObject[] conditions = new GameObject[9];
    
    [Tooltip("CSV에 기록될 각 조건의 이름 (예: MOI 5.0 - 15% 짧음)")]
    public string[] conditionNames = new string[9] {
        "MOI_5_Short(-15%)", "MOI_5_Standard", "MOI_5_Long(+15%)",
        "MOI_10_Short(-15%)", "MOI_10_Standard", "MOI_10_Long(+15%)",
        "MOI_20_Short(-15%)", "MOI_20_Standard", "MOI_20_Long(+15%)"
    };

    [Header("2. UI 요소 연결")]
    public TextMeshProUGUI questionText;
    public Slider scoreSlider;

    private InputDevice leftController;
    private int currentConditionIndex = 0;
    
    // 조작 변수
    private int currentScore = 4; // 중간값 4에서 시작
    private bool isThumbstickMoved = false;
    private bool isTriggerPressed = false;

    // CSV 파일 경로
    private string csvFilePath;

    void Start()
    {
        // 엑셀(CSV) 파일 저장 경로 설정 (프로젝트 폴더의 Assets 폴더 안)
        csvFilePath = Application.dataPath + "/ExperimentData_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv";
        
        // 파일이 없으면 엑셀 헤더(첫 줄) 생성
        if (!File.Exists(csvFilePath))
        {
            File.WriteAllText(csvFilePath, "Timestamp,Condition_Number,Condition_Name,Score\n");
        }

        // 슬라이더 초기 설정
        if(scoreSlider != null)
        {
            scoreSlider.minValue = 1;
            scoreSlider.maxValue = 7;
            scoreSlider.wholeNumbers = true;
        }

        ActivateCondition(0);
    }

    void Update()
    {
        if (!leftController.isValid)
            leftController = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);

        // ---------------------------------------------------------
        // [연구자 수동 조작] 1~9번 키 (조건 변경)
        // ---------------------------------------------------------
        if (Input.GetKeyDown(KeyCode.Alpha1)) ActivateCondition(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) ActivateCondition(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) ActivateCondition(2);
        if (Input.GetKeyDown(KeyCode.Alpha4)) ActivateCondition(3);
        if (Input.GetKeyDown(KeyCode.Alpha5)) ActivateCondition(4);
        if (Input.GetKeyDown(KeyCode.Alpha6)) ActivateCondition(5);
        if (Input.GetKeyDown(KeyCode.Alpha7)) ActivateCondition(6);
        if (Input.GetKeyDown(KeyCode.Alpha8)) ActivateCondition(7);
        if (Input.GetKeyDown(KeyCode.Alpha9)) ActivateCondition(8);

        // ---------------------------------------------------------
        // [피험자 응답 로직] 엄지스틱 조작 & 트리거 제출
        // ---------------------------------------------------------
        HandleParticipantInput();
    }

    void ActivateCondition(int index)
    {
        // 프리팹 껐다 켜기
        for (int i = 0; i < conditions.Length; i++)
        {
            if (conditions[i] != null) conditions[i].SetActive(false);
        }

        if (conditions[index] != null)
        {
            conditions[index].SetActive(true);
            currentConditionIndex = index;
            
            // 응답 초기화
            currentScore = 4; 
            UpdateUI($"가상 막대기와 실제 막대기의 길이감이 얼마나 일치하나요?\n<color=#FFFF00><size=90%>현재 선택: {currentScore}점</size></color>");
            Debug.Log($"\n[연구자 세팅] {index + 1}번 조건: {conditionNames[index]} 켜짐");
        }
    }

    void HandleParticipantInput()
    {
        // 1. 엄지스틱 좌우로 슬라이더(점수) 조절
        if (leftController.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 thumbstick))
        {
            if (thumbstick.x > 0.5f && !isThumbstickMoved)
            {
                currentScore = Mathf.Min(7, currentScore + 1);
                UpdateUI($"가상 막대기와 실제 막대기의 길이감이 얼마나 일치하나요?\n<color=#FFFF00><size=90%>현재 선택: {currentScore}점</size></color>");
                isThumbstickMoved = true;
            }
            else if (thumbstick.x < -0.5f && !isThumbstickMoved)
            {
                currentScore = Mathf.Max(1, currentScore - 1);
                UpdateUI($"가상 막대기와 실제 막대기의 길이감이 얼마나 일치하나요?\n<color=#FFFF00><size=90%>현재 선택: {currentScore}점</size></color>");
                isThumbstickMoved = true;
            }
            else if (thumbstick.x > -0.2f && thumbstick.x < 0.2f)
            {
                isThumbstickMoved = false; // 스틱을 놓아야 다시 움직임 가능
            }
        }

        // 2. 트리거를 당겨서 CSV에 제출
        if (leftController.TryGetFeatureValue(CommonUsages.triggerButton, out bool triggerValue))
        {
            if (triggerValue && !isTriggerPressed)
            {
                SaveDataToCSV();
                isTriggerPressed = true;
            }
            else if (!triggerValue)
            {
                isTriggerPressed = false;
            }
        }
    }

    void UpdateUI(string textContent)
    {
        if (questionText != null) questionText.text = textContent;
        if (scoreSlider != null) scoreSlider.value = currentScore;
    }

    void SaveDataToCSV()
    {
        // 현재 시간, 조건 번호, 조건 이름, 매긴 점수를 쉼표로 구분하여 작성
        string timestamp = DateTime.Now.ToString("HH:mm:ss");
        string dataRow = $"{timestamp}, {currentConditionIndex + 1}, {conditionNames[currentConditionIndex]}, {currentScore}\n";
        
        // 파일에 한 줄 추가 (Append)
        File.AppendAllText(csvFilePath, dataRow);

        // 피험자가 제출했음을 알 수 있도록 UI 텍스트 임시 변경
        if (questionText != null) questionText.text = $"<color=#00FF00>저장 완료! ({currentScore}점)</color>\n다음 조건을 기다려주세요.";
        
        Debug.Log($"🎯 [데이터 저장 완료] {dataRow}");
    }
}