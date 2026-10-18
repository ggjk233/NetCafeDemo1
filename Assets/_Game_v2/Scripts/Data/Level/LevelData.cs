using UnityEngine;
using System.Collections.Generic; // 引入 List 泛型

// 【新增】：波次数据的结构体
// 加上这个标签，Unity 就能在 Inspector 里把它当成一个卡片画出来
[System.Serializable]
public struct WaveData
{
    [Tooltip("这一波开始前的准备/缓冲时间 (秒)")]
    public float prepTime;

    [Tooltip("这一波总共要生成多少个顾客")]
    public int customerCount;

    [Tooltip("这一波中，顾客生成的基础间隔时间 (秒)")]
    public float spawnInterval;

    [Tooltip("生成间隔的波动值 (如间隔6秒，波动2秒，则为4~8秒)")]
    public float spawnVariance;

    [Tooltip("这一波的最后一个顾客生成后，等待多久开始下一波 (秒)")]
    public float timeToNextWave;

    [Tooltip("这一波可以出现的特殊顾客的数量")]
    public int specialCustomerCount;
}

[CreateAssetMenu(fileName = "NewLevel", menuName = "NetCafe/Level Data")]
public class LevelData : ScriptableObject
{
    [Header("波次与节奏控制")]
    [Tooltip("在这里添加每一波的配置，控制游戏的节奏起伏")]
    public List<WaveData> waves = new List<WaveData>();

    [Tooltip("为了防止网吧太挤，场上最多同时允许几个顾客")]
    public int maxConcurrentCustomers = 10;

    [Header("关卡通关要求")]
    [Tooltip("本关的目标收入，达到这个数值就算通关")]
    public int targetMoney = 0;

    [Tooltip("本关的目标服务顾客数，达到这个数值就算通关")]
    public int targetCustomers = 0;

    [Tooltip("本关的容错率（生命值/红心）")]
    public int maxLives = 3;

    [Header("关卡限制与奖励")]
    [Tooltip("经营时间限制 (秒) - 如果下班时间到了还有人没走完，可能算失败")]
    public float timeLimit = 300f;

    [Tooltip("完美通关后，发给玩家的资金奖励")]
    public int rewardMoney = 10;

    [Header("特殊顾客")]
    public List<GameObject> specialCustomerPrefabs;

    [Header("本关可出售商品")]
    public List<ItemData> availableItems = new List<ItemData>();

    [Header("本关商店商品")]
    public List<ItemData> shopItems = new List<ItemData>();

    public string note;

    // 提供一个便捷方法，自动算出这关总共多少人
    public int GetTotalCustomers()
    {
        int total = 0;
        foreach (WaveData wave in waves)
        {
            total += wave.customerCount;
        }
        return total;
    }
}