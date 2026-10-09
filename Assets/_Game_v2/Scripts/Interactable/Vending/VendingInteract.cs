using System.Collections.Generic;
using UnityEngine;

public class VendingInteract : MonoBehaviour, IInteractable
{
    [Header("音效设置")]
    [SerializeField] private AudioClip _interactSound;
    public AudioClip interactSound => _interactSound;

    /// <summary>
    /// 当玩家交互时被调用（由 PlayerActionHandler 路由）
    /// 流程：若玩家已有物品则直接返回；否则将 items[0] 赋给玩家 currentHeldItem（测试逻辑）。
    /// </summary>
    public void OnInteract(PlayerActionHandler player)
    {
        UIManager.Instance.OpenPanel(UIManager.Instance.VendingPanel).currentPlayer = player;
    }
}
