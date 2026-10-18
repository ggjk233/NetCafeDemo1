using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CoinBehavior : MonoBehaviour
{
    [Header("爆出喷泉设置")]
    [Tooltip("向上抛出的力度区间")]
    public float upwardForceMin = 4f;
    public float upwardForceMax = 6f;
    [Tooltip("向四周散开的力度区间")]
    public float outwardForceMin = 2f;
    public float outwardForceMax = 4f;

    [Header("碰撞器引用")]
    [Tooltip("负责弹跳的实体 Collider")]
    public Collider physicsCollider;
    [Tooltip("负责检测玩家拾取的 Trigger (要比实体稍微大一圈)")]
    public Collider pickupTrigger;

    [Header("拾取设置")]
    public int faceValue = 1; // 金币面值
    public string pickupTag = "Player"; // 用于检测的玩家的 Tag
    public AudioClip pickupSound; // 拾取音效

    private Rigidbody rb;
    //private bool isSettled = false;   // 是否已经停稳
    //private float settleTimer = 0f;   // 停稳倒计时

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        // 为了防止金币鬼畜，开启插值平滑
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void OnEnable()
    {
        // OnEnable 只负责开关和标志位重置，绝对不要在这里加力！
        if (physicsCollider != null) physicsCollider.enabled = true;
        if (pickupTrigger != null) pickupTrigger.enabled = true;

        if (LevelManager.Instance != null)
        {
            if (!LevelManager.AllActiveCoins.Contains(this))
            {
                LevelManager.AllActiveCoins.Add(this);
            }
        }
    }

    /// <summary>
    /// 对外暴露的初始化方法：先定点，再喷射！
    /// </summary>
    public void Init(Vector3 startPos)
    {
        // 1. 彻底停止物理模拟，清空所有历史速度
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // 2. 关键：同时重置 Transform 和 Rigidbody 的物理坐标，让物理引擎同步
        transform.position = startPos;
        rb.position = startPos;
        rb.isKinematic = false;

        // 3. 此时位置已经完全就绪，再施加冲量喷射
        BurstOut();
    }

    private void BurstOut()
    {
        // 计算向上的力
        float upForce = Random.Range(upwardForceMin, upwardForceMax);

        // 计算水平 360 度随机方向的力
        Vector2 randomCircle = Random.insideUnitCircle.normalized;
        Vector3 outForce = new Vector3(randomCircle.x, 0, randomCircle.y) * Random.Range(outwardForceMin, outwardForceMax);

        // 合成最终爆发力
        Vector3 finalForce = (Vector3.up * upForce) + outForce;

        // 加上一点随机的扭矩，让金币在空中快乐地翻滚
        Vector3 randomTorque = new Vector3(Random.Range(-5f, 5f), Random.Range(-5f, 5f), Random.Range(-5f, 5f));

        // 施加瞬间的物理冲量 (Impulse)
        rb.AddForce(finalForce, ForceMode.Impulse);
        rb.AddTorque(randomTorque, ForceMode.Impulse);
    }

    #region 停稳后锁死硬币移动逻辑
    //private void Update()
    //{
    //    // 如果已经停稳了，就不管了
    //    if (isSettled) return;

    //    // 【核心判定】：通过速度的平方(sqrMagnitude)来判断是否停止，性能比 magnitude 高
    //    if (rb.velocity.sqrMagnitude < 0.05f)
    //    {
    //        settleTimer += Time.deltaTime;
    //        if (settleTimer > 0.5f) // 持续 0.5 秒没有动静
    //        {
    //            LockDown();
    //        }
    //    }
    //    else
    //    {
    //        settleTimer = 0f; // 如果还在弹跳，重置计时器
    //    }
    //}

    ///// <summary>
    ///// 落地锁死逻辑
    ///// </summary>
    //private void LockDown()
    //{
    //    isSettled = true;

    //    // 1. 开启运动学，金币彻底定死在原地，神仙也推不动
    //    rb.isKinematic = true;

    //    // 2. 关掉物理碰撞，防止玩家走路时被地上的金币绊脚
    //    if (physicsCollider != null) physicsCollider.enabled = false;

    //    // 此时，pickupTrigger 依然是开启的，等待玩家来碰！
    //}
    #endregion

    private void OnTriggerEnter(Collider other)
    {
        if (other.isTrigger) return;
        // 如果碰到的是玩家
        if (other.CompareTag(pickupTag))
        {
            CollectCoin();
        }
    }

    private void CollectCoin()
    {
        // 通知全局金钱管理器增加金钱
        // MoneyManager.Instance.AddMoney(faceValue);
        LevelManager.Instance.AddMoney(faceValue);

        if (LevelManager.Instance != null)
            // 金币被吃掉或隐藏时，把自己移出列表
            if (LevelManager.AllActiveCoins.Contains(this))
                LevelManager.AllActiveCoins.Remove(this);

        Debug.Log("吃到了金币！");

        // TODO: 可以在这里播放一个“金币消失”的小特效或者音效
        if (pickupSound != null)
        {
            AudioManager.Instance.PlaySFX(pickupSound);
        }

        // 从场上消失，回收进对象池
        PoolMgr.Instance.PushObj(gameObject);
    }
}