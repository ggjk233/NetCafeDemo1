using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum ThiefState
{
    Seeking, // 寻找并走向金币
    Leaving, // 偷够了或者挨揍了，准备跑路
    Stunned  // 挨揍硬直中
}

public class ThiefBrain : MonoBehaviour
{
    [Header("状态与配置")]
    public ThiefState currentState = ThiefState.Seeking;
    public int maxStolenCapacity = 10; // 最多能偷多少个
    [HideInInspector] public int currentStolenCoins = 0; // 当前偷了几个

    public GameObject collectorObject;

    private AIMover mover;
    private ThiefUIController uiController;
    private AIRewards rewards;
    private AIGetKicked getKicked;

    public Transform exitPoint; // 逃跑的大门出口

    [HideInInspector] public CoinBehavior targetCoin; // 当前盯上的金币

    [Header("金币寻找设置")]
    [SerializeField] private float targetTimeout = 10f; // 追踪金币超过此时间仍未偷到，则放弃
    public List<CoinBehavior> abandonedCoins = new List<CoinBehavior>(); // 暂时无法拾取的金币
    private float targetStartTime; // 开始追踪当前金币的时间

    private Coroutine waitCoroutine;

    private void Awake()
    {
        mover = GetComponent<AIMover>();
        uiController = GetComponent<ThiefUIController>();
        rewards = GetComponent<AIRewards>();
        getKicked = GetComponent<AIGetKicked>();

        currentState = ThiefState.Seeking;

        getKicked.getKickedEvent += PlayOnEvent;
    }

    private void PlayOnEvent(GameObject master)
    {
        uiController.TriggerEmotion(ThiefUIEmotion.Kicked); // 冒出生气/晕眩表情
        //gameObject.layer = LayerMask.NameToLayer("Npc");
        ChangeState(ThiefState.Stunned);
    }

    private void Start()
    {
        // 小偷一出生，就开始找钱
        ChangeState(ThiefState.Seeking);
    }

    private void Update()
    {
        if (currentState != ThiefState.Seeking)
        {
            return;
        }

        // 当前目标已被拾取、回收或禁用时，重新寻找金币。
        if (targetCoin == null || !targetCoin.gameObject.activeInHierarchy)
        {
            targetCoin = null;
            FindNearestCoin();
            return;
        }

        // 长时间未能偷到当前目标，将它记为废弃金币并尝试寻找其他目标。
        if (Time.time - targetStartTime >= targetTimeout)
        {
            if (!abandonedCoins.Contains(targetCoin))
            {
                abandonedCoins.Add(targetCoin);
            }

            Debug.Log($"小偷放弃了无法拾取的金币：{targetCoin.name}");
            targetCoin = null;
            FindNearestCoin();
            return;
        }

        // 实时追踪目标金币的位置。
        mover.SetTarget(targetCoin.transform);
    }

    public void ChangeState(ThiefState newState)
    {
        if (currentState == newState) return;

        currentState = newState;

        if (currentState == ThiefState.Seeking)
        {
            FindNearestCoin();
        }
        else if (currentState == ThiefState.Leaving)
        {
            collectorObject.gameObject.SetActive(false);

            Debug.Log("小偷开始逃跑！");
            targetCoin = null;
            if (mover != null && mover.agent != null) mover.agent.enabled = true;

            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = false; // 恢复物理碰撞属性

            mover.SetTarget(exitPoint);
        }
        else if (currentState == ThiefState.Stunned)
        {
            Debug.Log("小偷挨揍了！");
            DropAllCoins(); // 挨揍瞬间爆出所有偷来的金币

            if (waitCoroutine != null)
            {
                StopCoroutine(waitCoroutine);
            }
            waitCoroutine = StartCoroutine(WaitAndLeave());
        }
    }

    // ==========================================
    // 核心行为逻辑
    // ==========================================

    public void FindNearestCoin()
    {
        List<CoinBehavior> allCoins = LevelManager.AllActiveCoins;

        // 对象池回收的金币会变为非激活状态；从废弃列表移除，
        // 这样金币之后重新启用时，可以再次被小偷考虑。
        for (int i = abandonedCoins.Count - 1; i >= 0; i--)
        {
            CoinBehavior abandonedCoin = abandonedCoins[i];

            if (abandonedCoin == null || !abandonedCoin.gameObject.activeInHierarchy)
            {
                abandonedCoins.RemoveAt(i);
            }
        }

        float closestDistance = Mathf.Infinity;
        CoinBehavior closestCoin = null;

        foreach (CoinBehavior coin in allCoins)
        {
            // 跳过无效金币、过高的金币，以及此前已经放弃的金币。
            if (coin == null
                || !coin.gameObject.activeInHierarchy
                || coin.transform.position.y >= 0.15f
                || abandonedCoins.Contains(coin))
            {
                continue;
            }

            float distance = Vector3.Distance(transform.position, coin.transform.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestCoin = coin;
            }
        }

        if (closestCoin == null)
        {
            // 没有符合拾取条件的金币，直接离开。
            targetCoin = null;

            // 拾取了所有符合条件的金币，满足离开
            if (currentStolenCoins > 0) uiController.TriggerEmotion(ThiefUIEmotion.Satisfy);
            else uiController.TriggerEmotion(ThiefUIEmotion.Boring);

            ChangeState(ThiefState.Leaving);
            return;
        }

        targetCoin = closestCoin;
        targetStartTime = Time.time;
    }

    // ==========================================
    // 挨揍与掉落逻辑
    // ==========================================

    private void DropAllCoins()
    {
        if (currentStolenCoins <= 0) return;

        // 借用你之前写的奖励生成器逻辑，或者直接在这里用对象池生成金币
        // 这里提供一个简单的直接爆出逻辑：
        rewards.SpawnRewards(currentStolenCoins);

        currentStolenCoins = 0; // 包包清空
    }

    private void OnDestroy()
    {
        getKicked.getKickedEvent -= PlayOnEvent;

    }

    private IEnumerator WaitAndLeave()
    {
        if (mover != null && mover.agent != null)
        {
            // 【关键1】：先等一帧！因为 AIGetKicked 是先发广播再关 Agent。
            // 等一帧，确保 AIGetKicked 已经把 agent.enabled 设为 false，并且布娃娃已经弹飞了。
            yield return null;

            // 【关键2】：死等大腿脚本复活！
            // AIGetKicked 里的 SmartRecovery 跑完 3 秒后，一定会执行 ResetPhysicsState() 将 agent 设为 true。
            // 只要它变成 true，就说明起身、瞬移扶正等一切动作彻底结束，安全了！
            yield return new WaitUntil(() => mover.agent.enabled == true);
        }
        else
        {
            yield return new WaitForSeconds(3.5f);
        }

        // 确认物理环境彻底安全后，认怂跑路
        ChangeState(ThiefState.Leaving);
    }
}
