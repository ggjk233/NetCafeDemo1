using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI; // 如果用 TextMeshPro，换成 using TMPro;

public class MoneyUI : MonoBehaviour
{
    [Header("总资金文本")]
    [SerializeField] private TextMeshProUGUI moneyText; // 或者 TextMeshProUGUI

    [Header("任务文本")]
    [SerializeField] protected TextMeshProUGUI goalText1;
    [SerializeField] protected TextMeshProUGUI goalText2;
    [SerializeField] protected TextMeshProUGUI goalText3;

    [Header("计时器文本")]
    [SerializeField] private TextMeshProUGUI timer;

    [Header("按钮")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button restartButton;
    [Header("按钮动画")]
    public float animDuration = 0.4f;
    public float buttonMoveDistance = 100f;

    private RectTransform startButtonRect;
    private RectTransform restartButtonRect;
    private Vector2 startButtonOriginalPosition;
    private Vector2 restartButtonOriginalPosition;
    private Tween startButtonTween;
    private Tween restartButtonTween;

    private int lastDisplayedSeconds = -1;
    private bool timerStart;

    private void Awake()
    {
        if (startButton != null)
        {
            startButtonRect = startButton.GetComponent<RectTransform>();
            startButtonOriginalPosition = startButtonRect.anchoredPosition;
        }

        if (restartButton != null)
        {
            restartButtonRect = restartButton.GetComponent<RectTransform>();
            restartButtonOriginalPosition = restartButtonRect.anchoredPosition;
        }
    }

    private void OnEnable()
    {
        // 监听金钱变动
        MoneyManager.OnMoneyChanged += UpdateTotalMoneyDisplay;
        LevelManager.OnMoneyChanged += UpdateLevelMoneyDisplay;
        LevelManager.OnCustomerCountChanged += UpdateLevelCustomerDisplay;

        LevelManager.OnPrepPhaseStarted += TimerStart;

        LevelManager.OnOperatingStarted += HideStartButton;
        LevelManager.OnLevelFailed += ShowRestartButton;

        MapBuilder.OnBuildComplete += ShowStartButton;

        lastDisplayedSeconds = -1;
        timerStart = false;
    }

    private void Start()
    {
        // 如果管理器已初始化，立刻刷新一次当前数值
        if (MoneyManager.Instance != null)
        {
            UpdateTotalMoneyDisplay(MoneyManager.Instance.CurrentMoney);
        }

        if (LevelManager.Instance != null)
        {
            UpdateLevelMoneyDisplay(LevelManager.Instance.currentMoney,
                LevelManager.Instance.currentLevelData.targetMoney);
            UpdateLevelCustomerDisplay(LevelManager.Instance.currentServedCustomers,
                LevelManager.Instance.currentLevelData.targetCustomers);
        }
    }

    private void Update()
    {
        if (timer == null || LevelManager.Instance == null || !timerStart)
        {
            return;
        }

        int totalSeconds = Mathf.CeilToInt(Mathf.Max(0f, LevelManager.Instance.timeRemaining));

        if (totalSeconds == lastDisplayedSeconds)
        {
            return;
        }

        lastDisplayedSeconds = totalSeconds;

        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        timer.text = minutes.ToString("00") + ":" + seconds.ToString("00");
    }

    private void OnDisable()
    {
        // 界面销毁或隐藏时取消监听，避免内存泄漏和空引用异常
        MoneyManager.OnMoneyChanged -= UpdateTotalMoneyDisplay;
        LevelManager.OnMoneyChanged -= UpdateLevelMoneyDisplay;
        LevelManager.OnCustomerCountChanged -= UpdateLevelCustomerDisplay;

        LevelManager.OnPrepPhaseStarted -= TimerStart;

        LevelManager.OnOperatingStarted -= HideStartButton;
        LevelManager.OnLevelFailed -= ShowRestartButton;

        MapBuilder.OnBuildComplete -= ShowStartButton;
    }

    private void UpdateTotalMoneyDisplay(int newAmount)
    {
        if (moneyText != null)
        {
            moneyText.text = newAmount.ToString() + "$";
        }
    }

    private void UpdateLevelMoneyDisplay(int newAmount, int goalAmount)
    {
        if (goalText1 != null)
        {
            goalText1.text = newAmount.ToString() + "/" + goalAmount.ToString();
        }
    }

    private void UpdateLevelCustomerDisplay(int newAmount, int goalAmount)
    {
        if (goalText2 != null)
        {
            goalText2.text = newAmount.ToString() + "/" + goalAmount.ToString();
        }
    }

    private void TimerStart()
    {
        timerStart = true;
    }

    private void HideStartButton()
    {
        if (startButton == null || startButtonRect == null)
        {
            return;
        }

        startButtonTween?.Kill();
        startButton.gameObject.SetActive(true);
        startButton.interactable = false;
        startButtonRect.anchoredPosition = startButtonOriginalPosition;

        Vector2 hiddenPosition = startButtonOriginalPosition + Vector2.up * buttonMoveDistance;

        startButtonTween = startButtonRect
            .DOAnchorPos(hiddenPosition, Mathf.Max(0f, animDuration))
            .SetEase(Ease.OutQuad)
            .OnComplete(() =>
            {
                startButtonRect.anchoredPosition = startButtonOriginalPosition;
                startButton.gameObject.SetActive(false);
            });
    }

    private void ShowStartButton()
    {
        if (startButton == null || startButtonRect == null)
        {
            return;
        }

        startButtonTween?.Kill();
        startButton.gameObject.SetActive(true);
        startButton.interactable = true;

        // 从原位置上方开始，向下移动到记录的原始位置。
        startButtonRect.anchoredPosition =
            startButtonOriginalPosition + Vector2.up * buttonMoveDistance;

        startButtonTween = startButtonRect
            .DOAnchorPos(startButtonOriginalPosition, Mathf.Max(0f, animDuration))
            .SetEase(Ease.OutQuad);
    }

    private void ShowRestartButton()
    {
        if (restartButton == null || restartButtonRect == null)
        {
            return;
        }

        restartButtonTween?.Kill();
        restartButton.gameObject.SetActive(true);
        restartButton.interactable = true;

        // 从原位置上方开始，向下移动到记录的原始位置。
        restartButtonRect.anchoredPosition =
            restartButtonOriginalPosition + Vector2.up * buttonMoveDistance;

        restartButtonTween = restartButtonRect
            .DOAnchorPos(restartButtonOriginalPosition, Mathf.Max(0f, animDuration))
            .SetEase(Ease.OutQuad);
    }

    private void ResetButtonsForCurrentState()
    {
        StopButtonTweensAndRestorePositions();

        bool isPrep = LevelManager.Instance == null
            || LevelManager.Instance.currentState == LevelState.Prep;
        bool isFailed = LevelManager.Instance != null
            && LevelManager.Instance.currentState == LevelState.Failed;

        if (startButton != null)
        {
            startButton.gameObject.SetActive(isPrep);
            startButton.interactable = isPrep;
        }

        if (restartButton != null)
        {
            restartButton.gameObject.SetActive(isFailed);
            restartButton.interactable = isFailed;
        }
    }

    private void StopButtonTweensAndRestorePositions()
    {
        startButtonTween?.Kill();
        restartButtonTween?.Kill();

        startButtonTween = null;
        restartButtonTween = null;

        if (startButtonRect != null)
        {
            startButtonRect.anchoredPosition = startButtonOriginalPosition;
        }

        if (restartButtonRect != null)
        {
            restartButtonRect.anchoredPosition = restartButtonOriginalPosition;
        }
    }
}