using UnityEngine;
using UnityEngine.XR;
using UnityEngine.UI;
using TMPro;
using System.IO;
using System;
using System.Collections.Generic;

public class ExperimentManager : MonoBehaviour
{
    [System.Serializable]
    public class QuestionData
    {
        [Header("Question Text")]
        [TextArea(2, 5)]
        public string questionText = "질문을 입력하세요.";

        [Header("Score Range")]
        public int minScore = 1;
        public int maxScore = 7;

        [Tooltip("처음 화면에 보여줄 값. 응답 완료 여부와는 별개")]
        public int initialDisplayScore = 0;

        [Header("Anchor Labels")]
        public string minLabel = "전혀 아님";
        public string maxLabel = "매우 그럼";
    }

    [Header("1. 실험 조건 세팅")]
    [Tooltip("조건 오브젝트 15개까지 넣기")]
    public GameObject[] conditions = new GameObject[15];

    [Tooltip("CSV에 기록될 각 조건 이름")]
    public string[] conditionNames = new string[15]
    {
        "Cond_01", "Cond_02", "Cond_03", "Cond_04", "Cond_05",
        "Cond_06", "Cond_07", "Cond_08", "Cond_09", "Cond_10",
        "Cond_11", "Cond_12", "Cond_13", "Cond_14", "Cond_15"
    };

    [Header("2. 질문 목록")]
    public List<QuestionData> questions = new List<QuestionData>();

    [Header("3. UI 연결")]
    public TextMeshProUGUI mainQuestionText;
    public TextMeshProUGUI questionIndexText;
    public TextMeshProUGUI scoreValueText;
    public TextMeshProUGUI minLabelText;
    public TextMeshProUGUI maxLabelText;
    public TextMeshProUGUI statusText;   // 추가: 상태/경고/제출확인용
    public Slider scoreSlider;

    [Header("4. 입력 설정")]
    [Tooltip("이 값보다 크게 밀어야 점수 변화 시작")]
    public float horizontalDeadzone = 0.2f;

    [Tooltip("이 값보다 크게 밀어야 질문 이동")]
    public float verticalThreshold = 0.6f;

    [Tooltip("좌우 연속 입력 기본 속도 (steps/sec)")]
    public float baseRepeatRate = 6f;

    [Tooltip("스틱을 끝까지 밀었을 때 추가 속도")]
    public float maxExtraRepeatRate = 18f;

    [Tooltip("질문 이동 후 재입력 방지 시간")]
    public float questionMoveCooldown = 0.25f;

    [Header("5. 저장 설정")]
    public bool autoMoveToNextCondition = false;

    private InputDevice leftController;

    private int currentConditionIndex = 0;
    private int currentQuestionIndex = 0;

    // 질문별 현재 점수
    private List<int> currentScores = new List<int>();

    // 질문별 응답 여부
    private List<bool> hasAnswered = new List<bool>();

    // 연속 입력용 타이머
    private float horizontalRepeatTimer = 0f;

    // 질문 이동 쿨다운
    private float verticalCooldownTimer = 0f;

    // 트리거 중복 방지
    private bool isTriggerPressed = false;

    // 제출 확인 단계
    private bool waitingForSubmitConfirmation = false;

    private string csvFilePath;

    private readonly KeyCode[] conditionKeys = new KeyCode[15]
    {
        KeyCode.Q, KeyCode.W, KeyCode.E, KeyCode.R, KeyCode.T,
        KeyCode.A, KeyCode.S, KeyCode.D, KeyCode.F, KeyCode.G,
        KeyCode.Z, KeyCode.X, KeyCode.C, KeyCode.V, KeyCode.B
    };

    void Start()
    {
        csvFilePath = Application.dataPath + "/ExperimentData_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv";

        if (!File.Exists(csvFilePath))
        {
            File.WriteAllText(
                csvFilePath,
                "Timestamp,Condition_Number,Condition_Name,Question_Number,Question_Text,Min_Score,Max_Score,Score\n"
            );
        }

        ValidateQuestionData();
        InitializeState();

        if (questions.Count == 0)
        {
            Debug.LogWarning("질문이 없습니다. Inspector에서 questions를 추가하세요.");
            if (mainQuestionText != null)
                mainQuestionText.text = "질문이 없습니다.\nInspector에서 questions를 추가하세요.";
            return;
        }

        ActivateCondition(0);
    }

    void Update()
    {
        if (!leftController.isValid)
            leftController = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);

        HandleConditionHotkeys();
        HandleParticipantInput();

        if (verticalCooldownTimer > 0f)
            verticalCooldownTimer -= Time.deltaTime;
    }

    void ValidateQuestionData()
    {
        for (int i = 0; i < questions.Count; i++)
        {
            if (questions[i].maxScore < questions[i].minScore)
                questions[i].maxScore = questions[i].minScore;
        }
    }

    void InitializeState()
    {
        currentScores.Clear();
        hasAnswered.Clear();

        for (int i = 0; i < questions.Count; i++)
        {
            currentScores.Add(GetInitialDisplayScore(questions[i]));
            hasAnswered.Add(false);
        }
    }

    int GetInitialDisplayScore(QuestionData q)
    {
        if (q.initialDisplayScore >= q.minScore && q.initialDisplayScore <= q.maxScore)
            return q.initialDisplayScore;

        return Mathf.RoundToInt((q.minScore + q.maxScore) * 0.5f);
    }

    void HandleConditionHotkeys()
    {
        for (int i = 0; i < conditionKeys.Length; i++)
        {
            if (i < conditions.Length && Input.GetKeyDown(conditionKeys[i]))
            {
                ActivateCondition(i);
            }
        }
    }

    void ActivateCondition(int index)
    {
        if (index < 0 || index >= conditions.Length) return;

        for (int i = 0; i < conditions.Length; i++)
        {
            if (conditions[i] != null)
                conditions[i].SetActive(false);
        }

        if (conditions[index] != null)
            conditions[index].SetActive(true);

        currentConditionIndex = index;
        currentQuestionIndex = 0;
        waitingForSubmitConfirmation = false;
        horizontalRepeatTimer = 0f;
        verticalCooldownTimer = 0f;

        ResetResponsesForCurrentCondition();
        RefreshUI();
        SetStatus($"조건 {currentConditionIndex + 1}: {GetConditionName(currentConditionIndex)}");

        Debug.Log($"[조건 활성화] {currentConditionIndex + 1}: {GetConditionName(currentConditionIndex)}");
    }

    void ResetResponsesForCurrentCondition()
    {
        currentScores.Clear();
        hasAnswered.Clear();

        for (int i = 0; i < questions.Count; i++)
        {
            currentScores.Add(GetInitialDisplayScore(questions[i]));
            hasAnswered.Add(false);
        }
    }

    void HandleParticipantInput()
    {
        if (questions == null || questions.Count == 0) return;
        if (!leftController.isValid) return;

        if (leftController.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 thumbstick))
        {
            HandleContinuousScoreInput(thumbstick.x);
            HandleQuestionNavigation(thumbstick.y);
        }

        if (leftController.TryGetFeatureValue(CommonUsages.triggerButton, out bool triggerValue))
        {
            if (triggerValue && !isTriggerPressed)
            {
                HandleSubmitTrigger();
                isTriggerPressed = true;
            }
            else if (!triggerValue)
            {
                isTriggerPressed = false;
            }
        }
    }

    void HandleContinuousScoreInput(float x)
    {
        float absX = Mathf.Abs(x);

        if (absX < horizontalDeadzone)
        {
            horizontalRepeatTimer = 0f;
            return;
        }

        int direction = x > 0f ? 1 : -1;

        // deadzone 이후의 세기를 0~1로 정규화
        float intensity = Mathf.InverseLerp(horizontalDeadzone, 1f, absX);

        // 입력 속도 계산
        float repeatRate = baseRepeatRate + (maxExtraRepeatRate * intensity);
        float interval = 1f / Mathf.Max(1f, repeatRate);

        horizontalRepeatTimer -= Time.deltaTime;

        while (horizontalRepeatTimer <= 0f)
        {
            ChangeCurrentScore(direction);
            horizontalRepeatTimer += interval;
        }
    }

    void HandleQuestionNavigation(float y)
    {
        if (verticalCooldownTimer > 0f) return;

        if (y > verticalThreshold)
        {
            MoveQuestion(-1);
            verticalCooldownTimer = questionMoveCooldown;
        }
        else if (y < -verticalThreshold)
        {
            MoveQuestion(+1);
            verticalCooldownTimer = questionMoveCooldown;
        }
    }

    void ChangeCurrentScore(int delta)
    {
        QuestionData q = questions[currentQuestionIndex];
        int oldScore = currentScores[currentQuestionIndex];
        int newScore = Mathf.Clamp(oldScore + delta, q.minScore, q.maxScore);

        if (newScore != oldScore)
        {
            currentScores[currentQuestionIndex] = newScore;
            hasAnswered[currentQuestionIndex] = true;
            waitingForSubmitConfirmation = false;
            RefreshUI();
            SetStatus("");
        }
    }

    void MoveQuestion(int delta)
    {
        int newIndex = Mathf.Clamp(currentQuestionIndex + delta, 0, questions.Count - 1);

        if (newIndex != currentQuestionIndex)
        {
            currentQuestionIndex = newIndex;
            waitingForSubmitConfirmation = false;
            horizontalRepeatTimer = 0f;
            RefreshUI();
            SetStatus("");
        }
    }

    void HandleSubmitTrigger()
    {
        if (!AllQuestionsAnswered())
        {
            waitingForSubmitConfirmation = false;
            int unansweredCount = GetUnansweredCount();
            SetStatus($"모든 질문에 응답해주세요. 미응답 {unansweredCount}개");
            Debug.Log("[제출 차단] 미응답 질문 존재");
            return;
        }

        if (!waitingForSubmitConfirmation)
        {
            waitingForSubmitConfirmation = true;
            SetStatus("정말 제출하시겠습니까?\n다시 트리거를 누르면 제출됩니다.");
            Debug.Log("[제출 확인 대기]");
            return;
        }

        SaveAllQuestionDataToCSV();
        waitingForSubmitConfirmation = false;
    }

    bool AllQuestionsAnswered()
    {
        for (int i = 0; i < hasAnswered.Count; i++)
        {
            if (!hasAnswered[i]) return false;
        }
        return true;
    }

    int GetUnansweredCount()
    {
        int count = 0;
        for (int i = 0; i < hasAnswered.Count; i++)
        {
            if (!hasAnswered[i]) count++;
        }
        return count;
    }

    void RefreshUI()
    {
        if (questions == null || questions.Count == 0) return;

        QuestionData q = questions[currentQuestionIndex];
        int currentScore = currentScores[currentQuestionIndex];
        bool answered = hasAnswered[currentQuestionIndex];

        if (mainQuestionText != null)
            mainQuestionText.text = q.questionText;

        if (questionIndexText != null)
            questionIndexText.text = $"{currentQuestionIndex + 1} / {questions.Count}";

        if (scoreValueText != null)
            scoreValueText.text = answered ? $"{currentScore}" : $"{currentScore} *";

        if (minLabelText != null)
            minLabelText.text = $"{q.minLabel} ({q.minScore})";

        if (maxLabelText != null)
            maxLabelText.text = $"{q.maxLabel} ({q.maxScore})";

        if (scoreSlider != null)
        {
            scoreSlider.minValue = q.minScore;
            scoreSlider.maxValue = q.maxScore;
            scoreSlider.wholeNumbers = true;
            scoreSlider.value = currentScore;
        }
    }

    void SetStatus(string message)
    {
        if (statusText != null)
            statusText.text = message;
    }

    void SaveAllQuestionDataToCSV()
    {
        string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        string conditionName = GetConditionName(currentConditionIndex);

        for (int i = 0; i < questions.Count; i++)
        {
            QuestionData q = questions[i];
            int score = currentScores[i];

            string safeQuestionText = q.questionText.Replace(",", " ").Replace("\n", " ");

            string row =
                $"{timestamp}," +
                $"{currentConditionIndex + 1}," +
                $"\"{conditionName}\"," +
                $"{i + 1}," +
                $"\"{safeQuestionText}\"," +
                $"{q.minScore}," +
                $"{q.maxScore}," +
                $"{score}\n";

            File.AppendAllText(csvFilePath, row);
        }

        Debug.Log($"[저장 완료] 조건 {currentConditionIndex + 1} - {conditionName}");

        if (mainQuestionText != null)
            mainQuestionText.text = $"저장 완료!\n{conditionName}";

        if (questionIndexText != null)
            questionIndexText.text = "Saved";

        if (scoreValueText != null)
            scoreValueText.text = "-";

        SetStatus("응답이 저장되었습니다.");

        if (autoMoveToNextCondition)
        {
            int nextIndex = currentConditionIndex + 1;
            if (nextIndex < conditions.Length)
            {
                ActivateCondition(nextIndex);
            }
        }
    }

    string GetConditionName(int index)
    {
        if (conditionNames != null &&
            index >= 0 &&
            index < conditionNames.Length &&
            !string.IsNullOrWhiteSpace(conditionNames[index]))
        {
            return conditionNames[index];
        }

        return $"Condition_{index + 1}";
    }
}