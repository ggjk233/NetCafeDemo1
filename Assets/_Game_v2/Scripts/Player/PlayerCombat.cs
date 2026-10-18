using System.Collections.Generic;
using UnityEngine;

// 加上这个标签，Unity 就能在 Inspector 面板里把这个自定义的结构体画出来！
[System.Serializable]
public struct ChargeStage
{
    [Tooltip("当真实的蓄力时间 (秒) 达到这个值时，进入该阶段")]
    public float timeThreshold;

    [Tooltip("该阶段对应的图片 Fill Amount (0到1)")]
    public float fillAmount;

    [Tooltip("当前阶段蓄力提供的物理力度")]
    public float kickForce;
}

public class PlayerCombat : MonoBehaviour
{
    [Header("蓄力阶段参数配置")]
    // 用 List 代替固定数组，可以在面板里可以点 "+" 号无限增加阶段！
    public List<ChargeStage> chargeStages = new List<ChargeStage>();

    [Header("核心引用")]
    private PlayerKick playerKick;           // 读取蓄力时间
    private PlayerInteractor playerInteractor; // 读取当前高亮/选中的目标
    public GameObject kickEffect;

    [Header("踢击手感微调")]
    [Tooltip("玩家踢人时附带的向上起飞角度 (0代表纯平推，0.5代表斜向上45度左右)")]
    public float upwardBias = 0.5f;

    private void Awake()
    {
        playerKick = GetComponent<PlayerKick>();
        playerInteractor = GetComponent<PlayerInteractor>();
    }
    /// <summary>
    /// 【核心方法】：这个方法专门留给动画机 (Animator) 的 Animation Event 调用。
    /// 当踢人的动画播放到“脚完全伸直”的那一帧时，触发此方法，实现“脚到人飞”的完美手感。
    /// </summary>
    public void ExecuteKickHit()
    {
        // 1. 如果面前连个高亮目标都没有（踢空气），直接结束
        if (playerInteractor.currentTarget == null) return;

        // 2. 获取真实的蓄力秒数
        float chargeTime = playerKick.finalChargeTime; // 这个值是 PlayerKick.cs 里计算好的，单位是秒

        // 3. 匹配对应的物理力度
        float finalForce = 0f;
        if (chargeStages.Count > 0)
        {
            // 你的需求：没满第一阶段（比如0.2s）的短按，也算作第一阶段的力度
            finalForce = chargeStages[0].kickForce;

            // 遍历配置表，只要时间达到了某个门槛，就采纳它的力度（因为是从小到大遍历，最终会停在最大符合的阶段）
            foreach (ChargeStage stage in chargeStages)
            {
                if (chargeTime >= stage.timeThreshold)
                {
                    finalForce = stage.kickForce;
                }
            }
        }

        // 4. 看看这个目标是不是一个“可以被踢飞的东西”
        IKickable receiver = playerInteractor.currentTarget.GetComponentInParent<IKickable>();
        if (receiver != null)
        {
            Vector3 flatDir = playerInteractor.currentTarget.position;

            AIGetKicked aiGetKicked = playerInteractor.currentTarget.GetComponent<AIGetKicked>();

            // 5. 计算纯平面方向 (目标位置 - 对象位置) (分特殊情况)
            if (aiGetKicked != null)
            {
                // 如果是 AI 的话，直接用它的 GetTargetPosition() 方法获取它的“真实位置”，而不是用 transform.position
                flatDir = aiGetKicked.GetTargetPosition() - transform.position;
            }
            else
            {
                flatDir -= transform.position;
            }

            // 6. 混入玩家专属的“上挑”动能
            // 加上 Vector3.up * upwardBias 后，原本纯水平的箭头，就变成了一个斜向上的箭头
            Vector3 finalKickDir = flatDir + (Vector3.up * upwardBias);

            // 7. 发射，将算好的方向和力度传给对象
            receiver.GetKicked(new KickData(finalKickDir, finalForce), gameObject);

            // 未来可以在这里加上特效和音效的代码
            if (kickEffect != null)
            {
                PoolMgr.Instance.GetObj(kickEffect).transform.position = playerInteractor.currentTarget.position + Vector3.up * 0.5f; // 把特效放在目标的腰部高度
            }

            Debug.Log($"踢中目标！蓄力时间：{chargeTime}秒，发力级别：{finalForce}");
        }
        else
        {
            // 如果踢到了电脑或者吧台（身上没有 IKickable 的东西），可以以后在这里写踢坏东西的逻辑
            // Debug.Log("踢到了不可击飞的坚硬物体！");
        }
    }
}