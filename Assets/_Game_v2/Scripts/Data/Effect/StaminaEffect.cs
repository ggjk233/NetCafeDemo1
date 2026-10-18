using DG.Tweening;
using UnityEngine;

[CreateAssetMenu(fileName = "NewStaminaEffect", menuName = "NetCafe/Effects/Stamina")]
public class StaminaEffect : ItemEffect
{
    [Tooltip("增加的体力值(瞬间恢复)")]
    public float staminaAmount = 0f;
    [Tooltip("体力上限增加值(持续Buff)")]
    public float staminaLimitAmount = 0f;
    [Tooltip("体力消耗速度增加值(持续Buff)")]
    public float staminaDrainRateAmount = 0f;
    [Tooltip("体力回复速度增加值(持续Buff)")]
    public float staminaRegenRateAmount = 0f;
    [Tooltip("体力回复延迟增加值(持续Buff)")]
    public float staminaRegenDelayAmount = 0f;
    [Tooltip("效果持续时间")]
    public float effectDuration = 0f;
    public Sprite effectIcon;

    public override void Execute(GameObject user)
    {
        if (user.TryGetComponent(out PlayerController_v2 player))
        {
            // 1. 瞬时效果（比如直接回血、回体力）：每次吃都应该直接生效，不需要撤销
            if (staminaAmount != 0f)
            {
                player.currentStamina += staminaAmount;
                player.currentStamina = Mathf.Min(player.currentStamina, player.maxStamina);
            }

            // 2. 持续性 Buff 逻辑
            if (effectDuration > 0f)
            {
                // 核心逻辑：检查玩家的字典里，是不是已经存在【当前这个 SO 文件】了？
                // this 指代的就是你触发的那个具体的 SO 文件（例如"道具A"）
                if (player.activeEffects.TryGetValue(this, out Tween existingTween))
                {
                    // === 已经有这个效果了：只刷新时间，不叠加属性 ===

                    existingTween.Kill(); // 杀掉旧的倒计时

                    // 重新开启一个新的倒计时，并替换掉字典里的旧记录
                    Tween newTween = StartEffectTimer(player);
                    player.activeEffects[this] = newTween;

                    Debug.Log($"[{this.name}] 效果已存在，刷新持续时间！");
                }
                else
                {
                    // === 这是一个新效果：增加属性，开启倒计时，并记录到字典 ===

                    AddBuffStats(player); // 增加上限、回复速率等

                    Tween newTween = StartEffectTimer(player);
                    player.activeEffects.Add(this, newTween);

                    Debug.Log($"[{this.name}] 新效果生效！");
                }

                EffectsContainer.Instance.AddEffect(effectIcon, effectDuration);
            }
        }
    }

    // 辅助方法：开启倒计时
    private Tween StartEffectTimer(PlayerController_v2 player)
    {
        // DOVirtual.DelayedCall 会返回一个 Tween 对象
        Tween tween = DOVirtual.DelayedCall(effectDuration, () =>
        {
            if (player != null)
            {
                RemoveBuffStats(player);          // 1. 扣除属性
                player.activeEffects.Remove(this); // 2. 效果结束，从玩家的字典里移除自己
            }
        });

        // 把这个倒计时和玩家绑定，如果玩家被销毁（比如切换场景），倒计时自动取消，防止报错
        tween.SetLink(player.gameObject);

        return tween;
    }

    // 辅助方法：增加 Buff 属性
    private void AddBuffStats(PlayerController_v2 player)
    {
        if (staminaLimitAmount != 0f) player.maxStamina += staminaLimitAmount;
        if (staminaDrainRateAmount != 0f) player.staminaDrainRate += staminaDrainRateAmount;
        if (staminaRegenRateAmount != 0f) player.staminaRegenRate += staminaRegenRateAmount;
        if (staminaRegenDelayAmount != 0f) player.staminaRegenDelay += staminaRegenDelayAmount;
        ClampStats(player);
    }

    // 辅助方法：撤销 Buff 属性
    private void RemoveBuffStats(PlayerController_v2 player)
    {
        if (staminaLimitAmount != 0f) player.maxStamina -= staminaLimitAmount;
        if (staminaDrainRateAmount != 0f) player.staminaDrainRate -= staminaDrainRateAmount;
        if (staminaRegenRateAmount != 0f) player.staminaRegenRate -= staminaRegenRateAmount;
        if (staminaRegenDelayAmount != 0f) player.staminaRegenDelay -= staminaRegenDelayAmount;
        ClampStats(player);
    }

    // 辅助方法：确保数值不为负
    private void ClampStats(PlayerController_v2 player)
    {
        player.maxStamina = Mathf.Max(0, player.maxStamina);
        player.staminaDrainRate = Mathf.Max(0, player.staminaDrainRate);
        player.staminaRegenRate = Mathf.Max(0, player.staminaRegenRate);
        player.staminaRegenDelay = Mathf.Max(0, player.staminaRegenDelay);
    }
}