using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MoneyManager : MonoBehaviour
{
    public static MoneyManager Instance { get; private set; }

    // 金钱变动事件：外部 UI 监听该事件即可实时更新显示
    public static event Action<int> OnMoneyChanged;

    [SerializeField] private int currentMoney = 0;
    public int CurrentMoney => currentMoney;

    public int moneyAtLevelStart = 0;

    private void Awake()
    {
        // 保证全局唯一且切换场景不销毁
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// 增加金币（捡金币、杀怪奖励、通关结算）
    /// </summary>
    public void AddMoney(int amount)
    {
        if (amount <= 0) return;

        currentMoney += amount;
        OnMoneyChanged?.Invoke(currentMoney);
        // SaveData(); // 也可以选择只在局末/关键节点 Save，避免频繁 IO
    }

    /// <summary>
    /// 消耗金币（局内/局外购买物品、升级技能）
    /// </summary>
    /// <returns>扣费是否成功</returns>
    public bool SpendMoney(int amount)
    {
        if (amount <= 0) return false;

        LevelManager levelManager = LevelManager.Instance;
        int levelMoney = levelManager != null && levelManager.currentMoney > 0
            ? levelManager.currentMoney
            : 0;

        // 使用 long 避免两种余额相加时发生 int 溢出。
        long totalAvailable = (long)currentMoney + levelMoney;
        if (totalAvailable < amount)
        {
            Debug.LogWarning("金钱不足，扣费失败！");
            return false;
        }

        int amountFromTotal = Mathf.Min(currentMoney, amount);
        int amountFromLevel = amount - amountFromTotal;

        if (amountFromTotal > 0)
        {
            currentMoney -= amountFromTotal;
            OnMoneyChanged?.Invoke(currentMoney);
        }

        if (amountFromLevel > 0 && levelManager != null)
        {
            levelManager.currentMoney -= amountFromLevel;

            int targetMoney = levelManager.currentLevelData != null
                ? levelManager.currentLevelData.targetMoney
                : 0;

            LevelManager.OnMoneyChanged?.Invoke(levelManager.currentMoney, targetMoney);
        }

        return true;
    }

    public void SetMoney(int amount)
    {
        currentMoney = amount;
        //OnMoneyChanged?.Invoke(currentMoney);
    }

    /// <summary>
    /// 检查是否有足够的钱
    /// </summary>
    public bool HasEnoughMoney(int amount)
    {
        return currentMoney >= amount;
    }
}
