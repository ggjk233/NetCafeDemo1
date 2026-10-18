using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class EffectsContainer : MonoBehaviour
{
    public static EffectsContainer Instance { get; private set; }

    [Header("状态效果格子")]
    public Transform gridParent;
    public GameObject effectPrefab;

    private readonly Dictionary<Sprite, Tween> effects = new Dictionary<Sprite, Tween>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 添加状态效果；如果相同图标已存在，则重置其持续时间。
    /// </summary>
    public void AddEffect(Sprite icon, float duration)
    {
        if (icon == null)
        {
            Debug.LogWarning("添加状态效果失败：图标未设置。", this);
            return;
        }

        if (duration <= 0f)
        {
            RemoveEffect(icon);
            return;
        }

        EffectSlotUI effect = null;

        if (effects.TryGetValue(icon, out Tween currentTween))
        {
            effect = currentTween != null
                ? currentTween.target as EffectSlotUI
                : null;

            if (currentTween != null && currentTween.IsActive())
            {
                currentTween.Kill(false);
            }

            effects.Remove(icon);
        }

        if (effect == null)
        {
            effect = CreateEffect(icon);
            if (effect == null)
            {
                return;
            }
        }

        ResetFillAmounts(effect);
        PlayEffectTimer(icon, effect, duration);
    }

    private EffectSlotUI CreateEffect(Sprite icon)
    {
        if (effectPrefab == null || gridParent == null)
        {
            Debug.LogWarning("添加状态效果失败：预制体或格子父物体未设置。", this);
            return null;
        }

        GameObject effectObject = PoolMgr.Instance.GetObj(effectPrefab);
        effectObject.transform.SetParent(gridParent, false);
        EffectSlotUI effect = effectObject.GetComponent<EffectSlotUI>();

        if (effect == null || !effect.HasRequiredImages())
        {
            Debug.LogWarning("添加状态效果失败：预制体缺少 EffectSlotUI 或必要的 Image 引用。", effectObject);
            Destroy(effectObject);
            return null;
        }

        effect.effectIcon = icon;
        effect.effectIcon_Light.sprite = icon;
        effect.effectIcon_Dark.sprite = icon;

        // 将暗色图层放在亮色图层下方。
        effect.effectSlotIcon_Dark.transform.SetAsFirstSibling();
        effect.effectIcon_Dark.transform.SetAsFirstSibling();
        effect.effectIcon_Light.transform.SetAsLastSibling();
        effect.effectSlotIcon_Light.transform.SetAsLastSibling();

        return effect;
    }

    private void ResetFillAmounts(EffectSlotUI effect)
    {
        effect.effectIcon_Light.fillAmount = 1f;
        effect.effectSlotIcon_Light.fillAmount = 1f;
        effect.effectIcon_Dark.fillAmount = 1f;
        effect.effectSlotIcon_Dark.fillAmount = 1f;
    }

    private void PlayEffectTimer(Sprite icon, EffectSlotUI effect, float duration)
    {
        Sequence sequence = DOTween.Sequence();
        sequence.SetTarget(effect);
        sequence.Join(effect.effectIcon_Light.DOFillAmount(0f, duration));
        sequence.Join(effect.effectSlotIcon_Light.DOFillAmount(0f, duration));
        sequence.SetEase(Ease.Linear);

        Tween effectTween = sequence;
        effects[icon] = effectTween;

        sequence.OnComplete(() =>
        {
            // 只有当前仍对应这次计时的动画才能移除图标。
            if (effects.TryGetValue(icon, out Tween currentTween) && currentTween == effectTween)
            {
                effects.Remove(icon);

                if (effect != null)
                {
                    Destroy(effect.gameObject);
                }
            }
        });
    }

    private void RemoveEffect(Sprite icon)
    {
        if (!effects.TryGetValue(icon, out Tween tween))
        {
            return;
        }

        EffectSlotUI effect = tween != null
            ? tween.target as EffectSlotUI
            : null;

        if (tween != null && tween.IsActive())
        {
            tween.Kill(false);
        }

        effects.Remove(icon);

        if (effect != null)
        {
            PoolMgr.Instance.PushObj(effect.gameObject);
        }
    }

    private void OnDestroy()
    {
        foreach (Tween tween in effects.Values)
        {
            if (tween != null && tween.IsActive())
            {
                tween.Kill(false);
            }
        }

        effects.Clear();

        if (Instance == this)
        {
            Instance = null;
        }
    }
}
