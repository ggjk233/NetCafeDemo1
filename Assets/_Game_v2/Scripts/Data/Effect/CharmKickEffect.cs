using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewKickEffect", menuName = "NetCafe/Effects/Kick")]
public class CharmKickEffect : ItemEffect
{
    public float recoveryTimeAmount = 0;
    public float patienceDecreaseOnKickAmount = 0;
    public GameObject loveFace;

    public float effectDuration = 0;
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

        // 修改图片表情部分
        CharmKickModifier modifier = player.GetComponent<CharmKickModifier>();
        if (modifier == null)
        {
            modifier = player.gameObject.AddComponent<CharmKickModifier>();
        }

        // 修改数值部分
        modifier.recoveryTimeAmount = recoveryTimeAmount;
        modifier.patienceDecreaseOnKickAmount = patienceDecreaseOnKickAmount;
        modifier.loveFace = loveFace;

        Tween newTween = StartEffectTimer(player, modifier);
        player.activeEffects[this] = newTween;

        EffectsContainer.Instance.AddEffect(effectIcon, effectDuration);
    }

    private Tween StartEffectTimer(PlayerController_v2 player, CharmKickModifier modifier)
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
