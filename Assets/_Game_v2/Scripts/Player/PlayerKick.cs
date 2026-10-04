using System.Collections;
using UnityEngine;

public class PlayerKick : MonoBehaviour
{
    [Header("按键与时长设置")]
    public KeyCode kickKey = KeyCode.K;
    public float readyHoldThreshold = 0.2f; // 抬腿所需时间
    public float kickDuration = 0.3f; // 踢出动作时长（用于后备超时）

    private Animator animator;

    // 状态与协程管理
    private bool isKicking = false; // 正在执行踢出阶段(doKick=true)
    private Coroutine readyCoroutine = null; // 记录抬腿计时协程（可选）
    private Coroutine scheduledKickCoroutine = null; // 记录延迟触发踢出的协程
    private Coroutine fallbackEndCoroutine = null; // 后备结束协程（以防动画事件丢失）
    private float pressStartTime = 0f;

    //公开一个状态，让移动脚本知道玩家现在是不是正在蓄力或踢击
    public bool IsChargingOrKicking { get; private set; }
    public bool kickButtonUp { get; private set; }// 记录踢击按键是否已经抬起（用于外部判断）
    public float finalChargeTime { get; private set; } // 记录最终的蓄力时间（用于外部读取）

    private void Awake()
    {
        animator = GetComponent<Animator>();
        if (animator == null)
        {
            Debug.LogWarning($"{nameof(PlayerKick)}: 未在同一物体上找到 Animator，动画开关将无效。");
        }
    }

    private void Update()
    {
        if (UIManager.Instance != null && UIManager.Instance.isUIActive)
        {
            return;
        }

        // 如果正在踢出阶段，忽略新的按键开始，直到结束
        if (isKicking)
        {
            return;
        }

        if (Input.GetKeyDown(kickKey))
        {
            // 如果已有排队的踢出（scheduledKickCoroutine）则不重复启动
            if (scheduledKickCoroutine != null)
                return;

            IsChargingOrKicking = true;// 标记为正在抬腿/蓄力状态
            kickButtonUp = false;
            finalChargeTime = 0f;

            pressStartTime = Time.time;
            if (animator != null)
            {
                animator.SetBool("readyToKick", true);
            }

            // 启动/重启抬腿计时协程（仅用于在时间到达后自动进入保持抬腿）
            if (readyCoroutine != null)
            {
                StopCoroutine(readyCoroutine);
            }
            readyCoroutine = StartCoroutine(ReadyTimer());
        }

        if (Input.GetKeyUp(kickKey))
        {
            // 如果当前根本就没有在蓄力状态（说明 GetKeyDown 被上面的 isKicking 吞掉了）
            // 那么这个 GetKeyUp 就是非法的，绝对不允许往下执行制造“太空步”！
            if (!IsChargingOrKicking)
                return;

            // 释放时如果已经在踢出阶段则忽略
            if (isKicking)
                return;

            kickButtonUp = true;
            finalChargeTime = Time.time - pressStartTime;

            float elapsed = Time.time - pressStartTime;
            float remaining = Mathf.Max(0f, readyHoldThreshold - elapsed);

            // 抬腿协程不需要继续运行
            if (readyCoroutine != null)
            {
                StopCoroutine(readyCoroutine);
                readyCoroutine = null;
            }

            // 如果已经有排队则不再创建（防止重复快速触发）
            if (scheduledKickCoroutine == null)
            {
                scheduledKickCoroutine = StartCoroutine(KickAfterDelay(remaining));
            }
        }
    }

    private IEnumerator ReadyTimer()
    {
        // 抬腿阶段，持续 readyHoldThreshold 秒；到达后动画会转为保持抬腿（readyToKick 仍为 true）
        yield return new WaitForSeconds(readyHoldThreshold);
        readyCoroutine = null;
    }

    private IEnumerator KickAfterDelay(float delay)
    {
        // 等待剩余抬腿时间（即确保抬腿完整）
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        scheduledKickCoroutine = null;
        StartDoKick();
    }

    private void StartDoKick()
    {
        if (isKicking)
            return;

        isKicking = true;

        if (animator != null)
        {
            // 确保 readyToKick 已关闭（安全措施）
            animator.SetBool("readyToKick", false);
            animator.SetBool("doKick", true);
        }

        // 启动后备结束协程：若动画事件没有触发 EndDoKick，则在 kickDuration 后自动结束
        if (fallbackEndCoroutine != null)
        {
            StopCoroutine(fallbackEndCoroutine);
        }
        fallbackEndCoroutine = StartCoroutine(FallbackEndKick());
    }

    private IEnumerator FallbackEndKick()
    {
        // 等待踢出动作时长的后备超时
        yield return new WaitForSeconds(kickDuration + 0.05f);
        fallbackEndCoroutine = null;

        // 若动画事件尚未结束踢出，强制结束
        if (isKicking)
        {
            EndDoKick();
        }
    }

    // 公共方法：由动画事件调用以结束 doKick（将在踢出去动画末尾设置）
    public void EndDoKick()
    {
        // 关闭动画参数
        if (animator != null)
        {
            animator.SetBool("doKick", false);
            animator.SetBool("readyToKick", false);
        }

        isKicking = false;
        // 踢击动作彻底结束，解除限制
        IsChargingOrKicking = false;
        // 重置按键抬起状态
        kickButtonUp = false;

        // 清理任何后备协程
        if (fallbackEndCoroutine != null)
        {
            StopCoroutine(fallbackEndCoroutine);
            fallbackEndCoroutine = null;
        }

        // 清理任何排队的踢出（安全措施）
        if (scheduledKickCoroutine != null)
        {
            StopCoroutine(scheduledKickCoroutine);
            scheduledKickCoroutine = null;
        }
    }

    private void OnDisable()
    {
        // 禁用时清理所有协程与动画状态，避免残留
        if (readyCoroutine != null) StopCoroutine(readyCoroutine);
        if (scheduledKickCoroutine != null) StopCoroutine(scheduledKickCoroutine);
        if (fallbackEndCoroutine != null) StopCoroutine(fallbackEndCoroutine);

        readyCoroutine = null;
        scheduledKickCoroutine = null;
        fallbackEndCoroutine = null;

        if (animator != null)
        {
            animator.SetBool("readyToKick", false);
            animator.SetBool("doKick", false);
        }

        isKicking = false;
    }

    public float GetChargeTime()// 公开方法：获取当前蓄力时间
    {
        // 如果不在蓄力状态，或者按键已经松开了，返回 0
        if (!IsChargingOrKicking || kickButtonUp || isKicking)
            return 0f;

        return Time.time - pressStartTime;
    }
}
