using System;
using UnityEngine;

public class AIRewards : MonoBehaviour
{
    [Header("奖励预制体")]
    [Tooltip("要爆出的金币预制体，必须挂载了 CoinBehavior 脚本")]
    public GameObject coinPrefab;

    [Tooltip("奖励生成的中心点（如果不填则默认从顾客脚底/原点生成）")]
    public Transform spawnPoint;
    public Vector3 spawnOffset;

    [Header("金币产出配置")]
    [Tooltip("顾客正常上完网后给的保底金币数量")]
    public int baseCoinCount = 3;

    [Tooltip("每完成顾客的一个需求，额外奖励的金币数量")]
    public int bonusCoinPerNeed = 1;
    
    [Header("音效设置")]
    public AudioClip rewardSound; // 奖励生成音效
    private AudioSource audioSource;

    public Action rewardsSpawn;

    // 最终计算出的总金币数
    private int totalCoinCount;

    public bool rewardsSpawned = false; // 标记奖励是否已经生成过，防止重复生成

    private void Awake()
    {
        totalCoinCount = baseCoinCount; // 初始化为保底值
        audioSource = GetComponent<AudioSource>();
    }

    /// <summary>
    /// 增加最终应该爆出的金币总数
    /// 这个方法可以在顾客离开 (Leaving) 之前，或者结账时由外部调用
    /// </summary>
    public void IncreaseFinalRewards()
    {
        totalCoinCount += bonusCoinPerNeed;

        Debug.Log($"[奖励系统] 顾客准备结账。保底: {baseCoinCount}, 增加: {bonusCoinPerNeed}, 最终应爆金币: {totalCoinCount}枚");
    }

    public int GetTotalCoinCount()
    {
        rewardsSpawned = true; // 标记最终奖励已经生成过

        TutorialText.Instance?.NpcLeave();
        rewardsSpawn?.Invoke();

        if (rewardSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(rewardSound);
        }

        return totalCoinCount;
    }

    /// <summary>
    /// 真正的“爆金币”执行方法
    /// </summary>
    public void SpawnRewards(int coinCount)
    {
        if (coinPrefab == null)
        {
            Debug.LogError("没有配置金币预制体，无法爆金币！");
            return;
        }

        // 确定生成位置。如果有指定生成点就用指定的，没有就默认在自己身上（稍微抬高一点防止卡地）
        Vector3 spawnPos = spawnPoint != null ? spawnPoint.position + spawnOffset : transform.position + Vector3.up * 1f;

        // 循环生成最终数量的金币
        for (int i = 0; i < coinCount; i++)
        {
            // 通过对象池获取金币
            GameObject coin = PoolMgr.Instance.GetObj(coinPrefab);

            // 获取 CoinBehavior 组件并初始化位置
            if (coin.TryGetComponent<CoinBehavior>(out var coinBehavior))
            {
                coinBehavior.Init(spawnPos);
            }
            else
            {
                coin.transform.position = spawnPos;
            }
        }
    }

    // --- 预留给未来的功能扩展 ---
    // public void SpawnSpecialItem() { ... }
}