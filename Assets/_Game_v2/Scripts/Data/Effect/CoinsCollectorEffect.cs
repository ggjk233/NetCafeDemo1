using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

[CreateAssetMenu(fileName = "CoinsCollector", menuName = "NetCafe/Effects/Coin")]
public class CoinsCollectorEffect : ItemEffect
{
    public float effectDuration = 30f;

    public float pullRadius = 3f; // 吸引范围
    public float pullForce = 50f; // 吸引力大小

    public Sprite effectIcon;

    public override void Execute(GameObject user)
    {
        if (user == null || effectDuration <= 0f || !user.TryGetComponent(out PlayerController_v2 player))
        {
            return;
        }

        bool isRefreshing = player.activeEffects.TryGetValue(this, out Tween existingTween);
        if (isRefreshing)
        {
            existingTween.Kill();
        }

        // 刷新时复用原组件；如果组件已被其他逻辑移除，则重新添加。
        CoinsCollectorModifier modifier = player.GetComponent<CoinsCollectorModifier>();
        if (modifier == null)
        {
            modifier = AddBuffStats(player);
            modifier.pullForce = pullForce;
            modifier.pullRadius = pullRadius;
        }

        Tween newTween = StartEffectTimer(player, modifier);
        player.activeEffects[this] = newTween;

        EffectsContainer.Instance.AddEffect(effectIcon, effectDuration);

        Debug.Log(isRefreshing
            ? $"[{name}] 效果已存在，刷新持续时间！"
            : $"[{name}] 新效果生效！");
    }

    private Tween StartEffectTimer(PlayerController_v2 player, CoinsCollectorModifier modifier)
    {
        Tween tween = null;
        tween = DOVirtual.DelayedCall(effectDuration, () =>
        {
            if (player == null ||
                !player.activeEffects.TryGetValue(this, out Tween activeTween) ||
                activeTween != tween)
            {
                return;
            }

            player.activeEffects.Remove(this);

            if (modifier != null)
            {
                Destroy(modifier);
            }
        });

        tween.SetLink(player.gameObject);
        return tween;
    }

    private CoinsCollectorModifier AddBuffStats(PlayerController_v2 player)
    {
        return player.gameObject.AddComponent<CoinsCollectorModifier>();
    }
}
