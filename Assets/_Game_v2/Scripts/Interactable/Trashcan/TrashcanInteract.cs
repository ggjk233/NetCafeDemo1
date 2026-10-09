using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrashcanInteract : MonoBehaviour, IInteractable, IHoverable
{
    public Animator animator;
    private TrashcanGetKicked tgk;

    [Header("音效设置")]
    [SerializeField] private AudioClip _interactSound;
    public AudioClip interactSound => _interactSound;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        tgk = GetComponent<TrashcanGetKicked>();
    }

    /// <summary>
    /// 交互：若玩家手中有物品则清除（丢弃/销毁由后续扩展处理）
    /// </summary>
    public void OnInteract(PlayerActionHandler player)
    {
        if (player == null) return;

        if (player.currentHeldItem != null)
        {
            Debug.Log($"[TrashcanInteract] 丢弃玩家物品：{player.currentHeldItem.name}");
            player.ChangeHeldItem(null);
        }
        else
        {
            Debug.Log("[TrashcanInteract] 玩家手中无物品， nothing to do");
        }
    }

    // 实现 IHoverable：当被注视时播放打开动画
    public void OnHoverEnter()
    {
        if (tgk.isKicked) return;
        if (animator != null)
        {
            animator.SetTrigger("isOpen");
        }
    }

    // 实现 IHoverable：当离开视线时播放关闭动画
    public void OnHoverExit()
    {
        if (tgk.isKicked) return;
        if (animator != null)
        {
            animator.SetTrigger("isClose");
        }
    }
}
