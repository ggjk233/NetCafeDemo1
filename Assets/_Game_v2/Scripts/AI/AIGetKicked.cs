using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI; // 引入AI命名空间，控制NavMeshAgent

[System.Serializable]
public struct AIGetKickedData
{
    public float recoveryTime;
    public float patienceDecreaseOnKick;
}

[RequireComponent(typeof(Rigidbody))]
public class AIGetKicked : MonoBehaviour, IKickable
{
    private Rigidbody rb;
    private NavMeshAgent agent;
    private Animator animator;

    private RagdollController ragdoll;
    private AIBrain brain;
    private AIPatience patience;

    public Action<GameObject> getKickedEvent;

    [SerializeField] private AIGetKickedData baseSettings;
    private AIGetKickedData currentSettings;

    [Header("物理碰撞受击设置")]
    [Tooltip("相对速度阈值：大于才算被撞")]
    public float crashSpeedThreshold = 4f; // 相对速度阈值：大于才算被撞
    [Tooltip("修正参数，用来放大撞击力")]
    public float crashForceMultiplier = 1.5f; // 修正参数，用来放大撞击力
    [Header("起身相关参数")]
    [Tooltip("安静躺满多少秒才复活")]
    public float recoveryTime = 3f; // 安静躺满多少秒才复活
    [Tooltip("速度低于多少才算安静")]
    public float recoveryVelocityThreshold = 0.5f; // 速度低于多少才算安静

    [Header("受击音效")]
    public AudioClip kickSound; // 被击飞的音效

    [Header("玩法管理")]
    [Tooltip("被踢飞时，耐心值减少的值")]
    public float patienceDecreaseOnKick = 30f;

    private Coroutine recoveryCoroutine;

    private bool isKicked = false; // 标记是否已经被击飞
    private Quaternion previousRotate;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        brain = GetComponent<AIBrain>();
        patience = GetComponent<AIPatience>();

        ragdoll = GetComponentInChildren<RagdollController>();
        
        InitToSettings();

        // 确保一开始是正常的站立走路状态
        ResetPhysicsState();
    }

    private void InitToSettings()
    {
        recoveryTime = currentSettings.recoveryTime;
        patienceDecreaseOnKick = currentSettings.patienceDecreaseOnKick;
    }

    // 新增方法：主控调用这个方法来获取计算方向的坐标
    public Vector3 GetTargetPosition()
    {
        // 如果已经倒地，并且布娃娃存在，就返回布娃娃骨盆的真实世界坐标
        if (isKicked && ragdoll != null)
        {
            return ragdoll.GetHipsPosition(); // 调用 RagdollController 中已有的方法[cite: 2]
        }
        // 否则返回原本主碰撞体（父物体）的位置[cite: 1]
        return transform.position;
    }

    /// <summary>
    /// 被击飞的核心方法 (供任何物体调用，严格执行传入的参数)
    /// </summary>
    /// <param name="kickDir">受力方向 (由发起者决定是否带有向上的角度)</param>
    /// <param name="force">受力大小</param>
    public void GetKicked(KickData kickData, GameObject master)
    {
        isKicked = true;
        previousRotate = transform.rotation; // 记录当前旋转角度，方便后续复原

        currentSettings = baseSettings;
        IKickModifier[] modifiers = master.gameObject.GetComponents<IKickModifier>();
        foreach (IKickModifier modifier in modifiers)
        {
            modifier.ModifyKick(ref currentSettings);
        }
        InitToSettings();

        // 1. 关闭寻路代理和动画状态机，剥夺它对坐标的控制权
        if (agent != null) agent.enabled = false;
        if (animator != null) animator.enabled = false;

        if (patience != null)
        {
            patience?.ReducePatience(patienceDecreaseOnKick); // 扣耐心值
        }

        if (brain != null) brain?.ChangeState(AIBrain.CustomerState.Stunned); // 切换状态机为 Stunned

        if (brain != null && 
            brain.currentPlayer != null &&
            brain.currentPlayer.currentFollower != null)
        {
            if (brain.currentPlayer.currentFollower == brain)
            {
                brain.currentPlayer.currentFollower = null;
            }
        }

        if (kickSound != null)
        {
            AudioManager.Instance.PlaySFX(kickSound);
        }

        // 2. 触发布娃娃
        if (ragdoll != null)
        {
            ragdoll.ToggleRagdoll(true);

            // 把推力直接交给布娃娃内部的核心骨骼！
            Vector3 applyDir = kickData.kickDir.normalized;
            ragdoll.ApplyImpact(applyDir * kickData.force);
        }

        // 3. 停止上一次的起身倒计时，重新开始计算躺平时间

        if (recoveryCoroutine != null)
        {
            StopCoroutine(recoveryCoroutine);
        }
        recoveryCoroutine = StartCoroutine(SmartRecovery());

        getKickedEvent?.Invoke(master);
    }

    private void OnCollisionEnter(Collision collision)// 判断相撞是否会触发被击飞
    {
        // 如果自己已经被踢飞了，就不重复检测了
        if (animator != null && !animator.enabled) return;

        // 1. 获取那个“速度被清零前”的真实相对速度向量！
        Vector3 impactVelocity = collision.relativeVelocity;

        // 2. 只有速度够快（大于阈值），才视为有效撞击（防平时走路挤压）
        if (impactVelocity.magnitude > crashSpeedThreshold)
        {
            // 3. 提取撞击我们的那个肢体/箱子的质量
            float hitMass = 1f;
            if (collision.rigidbody != null)
            {
                hitMass = collision.rigidbody.mass;
            }

            // 4. 核心公式：力度 = 相对速度 × 质量 × 修正参数
            float finalForce = impactVelocity.magnitude * hitMass * crashForceMultiplier;

            // 5. 核心方向：直接取相对速度的方向，不需要算任何角度！
            // 因为是从肇事者砸向受害者，所以方向是 impactVelocity 的同向
            Vector3 finalDir = impactVelocity.normalized;
            // （可选）加一点上挑的力，让翻滚更好看
            finalDir += new Vector3(0, 0.2f, 0);

            // 6. 执行受击起飞！
            GetKicked(new KickData(finalDir.normalized, finalForce), collision.gameObject);

            Debug.Log($"发生车祸！部位质量:{hitMass}, 相对速度:{impactVelocity.magnitude}, 最终获得推力:{finalForce}");
        }
    }

    private IEnumerator SmartRecovery()
    {
        Rigidbody hipsRb = null;
        NavMeshObstacle hipsObstacle = null;

        if (ragdoll != null)
        {
            hipsRb = ragdoll.GetHipsRigidbody();
            if (hipsRb != null)
            {
                // 获取骨盆身上的路障组件
                hipsObstacle = hipsRb.GetComponent<NavMeshObstacle>();
            }
        }

        // 如果没有骨盆刚体，退化为死等 3 秒（防错机制）
        if (hipsRb == null)
        {
            yield return new WaitForSeconds(3f);
        }
        else
        {
            float restTimer = 0f;
            float requiredRestTime = recoveryTime; // 必须安静躺满 recoveryTime 秒
            float velocityThreshold = recoveryVelocityThreshold; // 速度低于 recoveryVelocityThreshold 视为“安静”

            while (restTimer < requiredRestTime)
            {
                // 如果骨盆的速度依然很快（在飞、在滚、在被别人挤）
                if (hipsRb.velocity.magnitude > velocityThreshold)
                {
                    restTimer = 0f; // 倒计时无情归零

                    // 只要不是安静状态，立刻关掉路障，避免疯狂雕刻卡顿
                    if (hipsObstacle != null && hipsObstacle.enabled)
                    {
                        hipsObstacle.enabled = false;
                    }
                }
                else
                {
                    restTimer += Time.deltaTime; // 累加安静的时间

                    // 逻辑：躺稳了，瞬间开启路障，逼迫后面排队的人绕路
                    if (hipsObstacle != null && !hipsObstacle.enabled)
                    {
                        hipsObstacle.enabled = true;
                    }
                }

                yield return null; // 等待下一帧
            }
        }
        // ==== 此时，他已经安静地躺满 3 秒了 ====

        // 在恢复之前，把最外层父物体（胶囊体）强行瞬移到布娃娃骨盆目前所在的位置
        if (hipsRb != null)
        {
            Vector3 finalPos = hipsRb.position;
            // 保持 Y 轴在合理范围，NavMeshAgent 开启时会自动贴地
            transform.position = new Vector3(finalPos.x, transform.position.y, finalPos.z);
        }

        // 恢复动画机和日常物理状态
        if (animator != null) animator.enabled = true;
        if (ragdoll != null) ragdoll.ToggleRagdoll(false);

        if (brain != null) brain.ChangeState(brain.stateBeforeStun); // 切换状态机为之前的状态

        // 【收尾】：站起来了，关掉路障
        if (hipsObstacle != null) hipsObstacle.enabled = false;

        ResetPhysicsState();

        // 瞬间扶正身体（防止复活后歪歪扭扭）
        transform.rotation = previousRotate;

        // 新增：彻底站起来后，把倒地状态改回 false
        isKicked = false;
        recoveryCoroutine = null;
    }

    // 封装好恢复默认状态的方法
    private void ResetPhysicsState()
    {
        if (agent != null) agent.enabled = true;

        // 重新锁定X和Z轴，保证走路时不摔倒
        rb.constraints = RigidbodyConstraints.FreezeRotation;

        // 确保Y轴没有乱飞
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }
}