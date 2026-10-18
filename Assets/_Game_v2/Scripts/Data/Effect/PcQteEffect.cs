using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

[CreateAssetMenu(fileName = "PcQteEffect", menuName = "NetCafe/Effects/PC QTE")]
public class PcQteEffect : ItemEffect
{
    public float effectDuration = 30f;
    public float arrowScaleMultiplier = 2f;
    public float interactToleranceBonus = 22.5f;

    public Sprite effectIcon;

    public override void Execute(GameObject user)
    {
        // 1、先进行判断，安全性检测，以及是否有激活过的相同效果，通用的部分
        #region
        if (user == null ||
            effectDuration <= 0f ||
            !user.TryGetComponent(out PlayerController_v2 player))
        {
            return;
        }

        bool isRefreshing = player.activeEffects.TryGetValue(this, out Tween existingTween);
        if (isRefreshing)
        {
            existingTween?.Kill();
        }
        #endregion

        // 2、逻辑部分，添加对应的组件或相应的数值
        PcQteModifier modifier = player.GetComponent<PcQteModifier>();
        if (modifier == null)
        {
            modifier = player.gameObject.AddComponent<PcQteModifier>();
        }

        modifier.arrowScaleMultiplier = arrowScaleMultiplier;
        modifier.interactToleranceBonus = interactToleranceBonus;

        Tween newTween = StartEffectTimer(player, modifier);
        player.activeEffects[this] = newTween;

        EffectsContainer.Instance.AddEffect(effectIcon, effectDuration);

        Debug.Log(isRefreshing
            ? $"[{name}] QTE 效果已存在，刷新持续时间！"
            : $"[{name}] QTE 效果生效！");
    }

    private Tween StartEffectTimer(PlayerController_v2 player, PcQteModifier modifier)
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
}
