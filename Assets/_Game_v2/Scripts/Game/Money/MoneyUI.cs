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

    private int lastDisplayedSeconds = -1;
    private bool timerStart;

    private void OnEnable()
    {
        // 监听金钱变动
        MoneyManager.OnMoneyChanged += UpdateTotalMoneyDisplay;
        LevelManager.OnMoneyChanged += UpdateLevelMoneyDisplay;
        LevelManager.OnCustomerCountChanged += UpdateLevelCustomerDisplay;

        LevelManager.OnPrepPhaseStarted += TimerStart;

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
}