using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum LevelState
{
    Prep,       // 准备阶段（布置网吧）
    Operating,  // 营业阶段（倒计时进行中）
    Failed,     // 失败阶段（时间到，未达标）
    Success     // 结算阶段（达标且下班，或者达标后时间结束）
}

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [Header("本关数据源")]
    public LevelData currentLevelData;

    [Header("运行状态监控 (外部只读)")]
    public LevelState currentState = LevelState.Prep;

    // 通关目标数据
    public int currentMoney = 0;           // 当前赚到的钱
    public int currentServedCustomers = 0; // 当前成功服务的客人数
    public float timeRemaining;            // 营业倒计时

    // 核心标记：今天是否已经达标？
    public bool isTargetReached = false;

    public GameObject playerObj;
    public Transform playerSpawnPoint;

    // ==========================================
    // 核心全局广播事件 (供 UI 和生成器监听)
    // ==========================================
    public static Action OnPrepPhaseStarted; // 准备阶段开始广播
    public static Action OnOperatingStarted; // 营业阶段开始广播

    // 进度更新广播 (传出：当前值，目标值)
    public static Action<int, int> OnMoneyChanged;
    public static Action<int, int> OnCustomerCountChanged;

    // 核心转折点广播
    public static Action OnTargetReached; // 达标瞬间触发！(UI听到后，弹出提前下班按钮)
    public static Action OnLevelFailed;   // 破产
    public static Action OnLevelSuccess;  // 结算

    // 准备一个静态列表，存放全场所有的金币
    public static List<CoinBehavior> AllActiveCoins = new List<CoinBehavior>();

    public List<string> toastAtLevelStart;

    public AudioClip startSE;

    [Header("书签按钮")]
    public GameObject pausePanel;

    private void OnEnable()
    {
        Spawner.OnSpawnCompleted += HandleTimeOut;

        MapBuilder.OnBuildComplete += InitPlayer;
    }

    private void OnDisable()
    {
        Spawner.OnSpawnCompleted -= HandleTimeOut;

        MapBuilder.OnBuildComplete -= InitPlayer;
    }

    private void InitPlayer()
    {
        if (playerObj != null && playerSpawnPoint != null)
        {
            GameObject obj = PoolMgr.Instance.GetObj(playerObj);
            obj.transform.position = playerSpawnPoint.transform.position;
        }
        if (toastAtLevelStart.Count > 0)
        ToastManager.Instance.ShowMessages(toastAtLevelStart);
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else Destroy(gameObject);

        MoneyManager.Instance.moneyAtLevelStart = MoneyManager.Instance.CurrentMoney;
    }

    private void Start()
    {
        InitializeLevel();
    }

    public void InitializeLevel()
    {
        if (currentLevelData == null)
        {
            Debug.LogError("没有分配 LevelData 关卡数据！");
            return;
        }

        currentState = LevelState.Prep;

        // 重置 KPI 数据
        currentMoney = 0;
        currentServedCustomers = 0;
        timeRemaining = currentLevelData.timeLimit;
        isTargetReached = false;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayRandomBGM();
        }

        OnPrepPhaseStarted?.Invoke();
        Debug.Log("【关卡管理】准备阶段。按 UI 开始营业...");
    }

    // 供外部调用，开始营业阶段
    public void StartOperatingPhase()
    {
        if (currentState != LevelState.Prep) return;

        currentState = LevelState.Operating;

        AudioManager.Instance.PlaySFX(startSE);

        OnOperatingStarted?.Invoke();

        // 游戏一开始，先刷新一下 UI，显示 0/目标值
        OnMoneyChanged?.Invoke(currentMoney, currentLevelData.targetMoney);
        OnCustomerCountChanged?.Invoke(currentServedCustomers, currentLevelData.targetCustomers);

        Debug.Log("【关卡管理】大门敞开，开始计费倒计时！");
    }

    private void Update()
    {
        // Update 里【只负责】倒计时，绝不在此写任何通关条件的判断！
        if (currentState == LevelState.Operating)
        {
            if (timeRemaining > 0)
            {
                timeRemaining -= Time.deltaTime;
                if (timeRemaining <= 0)
                {
                    timeRemaining = 0;
                    HandleTimeOut(); // 时间到了，去进行结算
                }
            }
        }
    }

    // ==========================================
    // 事件驱动接口：只有在数据变化时，才去检查通关条件
    // ==========================================

    /// <summary>
    /// 玩家吃到金币时调用
    /// </summary>
    public void AddMoney(int amount)
    {
        if (currentState != LevelState.Operating) return;

        currentMoney += amount;
        OnMoneyChanged?.Invoke(currentMoney, currentLevelData.targetMoney); // 刷新UI

        CheckTargetCondition(); // 事件驱动：只在加钱的这一帧做一次校验！
    }

    /// <summary>
    /// 顾客满意离开（结账）时调用
    /// </summary>
    public void AddServedCustomer()
    {
        if (currentState != LevelState.Operating) return;

        currentServedCustomers++;
        OnCustomerCountChanged?.Invoke(currentServedCustomers, currentLevelData.targetCustomers); // 刷新UI

        CheckTargetCondition(); // 事件驱动：只在走人的这一帧做一次校验！
    }

    /// <summary>
    /// 核心判断：查账。
    /// </summary>
    private void CheckTargetCondition()
    {
        // 如果已经达标了，就不需要再反复触发了，随玩家怎么玩
        if (isTargetReached) return;

        // 判断：钱和人数是否都已经达标？(如果 SO 里设置某项为 0，代表该关卡没有这个要求)
        bool isMoneyMet = currentMoney >= currentLevelData.targetMoney;
        bool isCustomersMet = currentServedCustomers >= currentLevelData.targetCustomers;

        if (isMoneyMet && isCustomersMet)
        {
            isTargetReached = true;

            if (timeRemaining == 0) return;
            
            OnTargetReached?.Invoke(); // 广播达标！
            Debug.Log("【关卡管理】今日 KPI 已完成！进入狂欢时间，UI 可显示[提前下班]按钮！");
        }
    }

    // ==========================================
    // 结局处理
    // ==========================================

    /// <summary>
    /// 当 Update 里倒计时归零时触发
    /// </summary>
    private void HandleTimeOut()
    {
        int money = 0;
        // 遍历场上还没吃到的所有金币
        for (int i = AllActiveCoins.Count - 1; i >= 0; i--)
        {
            CoinBehavior currentCoin = AllActiveCoins[i];

            money += currentCoin.faceValue;
            AllActiveCoins.Remove(currentCoin);
            PoolMgr.Instance.PushObj(currentCoin.gameObject);
        }

        //MoneyManager.Instance.AddMoney(money);
        AddMoney(money);
        CheckTargetCondition();

        // 时间到了，查查今天的账本达标没有？
        if (isTargetReached)
        {
            // 虽然时间到了，但我早就达标了，算我通关！
            HandleSuccess();
        }
        else
        {
            // 时间到了还没达标，破产！
            HandleFailure();
        }
    }

    /// <summary>
    /// 供外部 UI 按钮调用的接口（玩家点击了“提前下班”）
    /// </summary>
    public void FinishDayEarly()
    {
        // 只有在营业期间，且已经达标的情况下，才能提前下班
        if (currentState == LevelState.Operating && isTargetReached)
        {
            Debug.Log($"【关卡管理】玩家选择提前下班！剩余时间: {timeRemaining}秒，可转化为额外奖励。");
            HandleSuccess();
        }
    }

    private void HandleSuccess()
    {
        currentState = LevelState.Success;

        UIManager.Instance.successPanel.ShowVictorySettlement();
        UIManager.Instance.isUIActive = true;
        Time.timeScale = 0;

        OnLevelSuccess?.Invoke();
        Debug.Log("【关卡管理】本日结算：大获成功！进入结算界面...");

        // TODO: 这里可以把剩余的 timeRemaining 转化为奖金发给玩家
    }

    private void HandleFailure()
    {
        currentState = LevelState.Failed;
        OnLevelFailed?.Invoke();
        Debug.Log("【关卡管理】本日结算：KPI 未达标，破产！进入重新挑战界面...");
    }

    public List<ItemData> GetCurrentAvailableItems()
    {
        if (currentLevelData != null)
        {
            return currentLevelData.availableItems;
        }
        else
        {
            Debug.LogWarning("Current level data is not set.");
            return new List<ItemData>();
        }
    }

    public void Restart()
    {
        // 遍历场上还没吃到的所有金币
        for (int i = AllActiveCoins.Count - 1; i >= 0; i--)
        {
            CoinBehavior currentCoin = AllActiveCoins[i];

            AllActiveCoins.Remove(currentCoin);
            PoolMgr.Instance.PushObj(currentCoin.gameObject);
        }

        SceneTransitionManager.Instance.RestartCurrentLevel();
    }

    public void ShowPausePanel()
    {
        if (pausePanel != null)
        {
            pausePanel.SetActive(true);
        }
    }
}