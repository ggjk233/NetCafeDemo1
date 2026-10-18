using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FatGuyModifier : BaseModifier
{
    private AIRewards rewards;

    [Header("额外商品补给数")]
    public int supplyCommodityAmount = 3;

    private void Awake()
    {
        rewards = GetComponent<AIRewards>();

        rewards.rewardsSpawn += SupplyCommodity;
    }

    // 额外奖励
    private void SupplyCommodity()
    {
        // 随机商品补充自定义个
        List<ItemRuntimeState> allItems = InventoryManager.Instance.GetInventory();
        if (allItems != null && allItems.Count != 0)
        {
            allItems[Random.Range(0, allItems.Count)].currentStock += supplyCommodityAmount;

            ToastManager.Instance.ShowMessage("你的售货机获得了额外的补给，记得看看。");
        }
    }

    private void OnDisable()
    {
        if (rewards != null)
        {
            rewards.rewardsSpawn -= SupplyCommodity;
        }
    }
}
