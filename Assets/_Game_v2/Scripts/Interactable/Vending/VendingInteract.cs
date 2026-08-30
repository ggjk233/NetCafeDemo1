using System.Collections.Generic;
using UnityEngine;

public class VendingInteract : MonoBehaviour, IInteractable
{
    [Header("商品列表（测试用）")]
    [Tooltip("当玩家没有物品时，会给玩家第一个物品作为测试")]
    public List<ItemData> items = new List<ItemData>();

    /// <summary>
    /// 当玩家交互时被调用（由 PlayerActionHandler 路由）
    /// 流程：若玩家已有物品则直接返回；否则将 items[0] 赋给玩家 currentHeldItem（测试逻辑）。
    /// </summary>
    public void OnInteract(PlayerActionHandler player)
    {
        // 玩家已有物品，直接返回（不覆盖）
        if (player.currentHeldItem != null)
        {
            Debug.Log("[VendingInteract] 玩家已有物品，交互无效");
            return;
        }

        // 商品列表为空则无事发生
        if (items == null || items.Count == 0)
        {
            Debug.Log("[VendingInteract] 商品列表为空，无法提供物品");
            return;
        }

        // 给予玩家第一个物品（测试用）
        player.ChangeHeldItem(items[0]);
        Debug.Log($"[VendingInteract] 已给予玩家物品：{items[0]?.name ?? "(null)"}");
    }
}
