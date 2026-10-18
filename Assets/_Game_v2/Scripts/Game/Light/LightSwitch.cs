using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class LightSwitch : MonoBehaviour
{
    [Header("灯光过渡")]
    public float transitionDuration = 1f;

    private Light _light;
    private float originalIntensity;
    private Tween intensityTween;

    private void Awake()
    {
        _light = GetComponent<Light>();

        if (_light == null)
        {
            Debug.LogError("LightSwitch 所在物体上没有 Light 组件。", this);
            return;
        }

        originalIntensity = _light.intensity;

        DayNightCycle.OnDay += SwitchOff;
        DayNightCycle.OnNight += SwitchOn;
    }

    private void OnDestroy()
    {
        DayNightCycle.OnDay -= SwitchOff;
        DayNightCycle.OnNight -= SwitchOn;

        intensityTween?.Kill();
    }

    private void SwitchOn()
    {
        if (_light == null) return;

        intensityTween?.Kill();

        bool wasDisabled = !_light.enabled;
        _light.enabled = true;

        // 已完全关闭时，从 0 开始；若正在渐暗，则从当前亮度平滑反向渐亮。
        if (wasDisabled)
        {
            _light.intensity = 0f;
        }

        if (transitionDuration <= 0f)
        {
            _light.intensity = originalIntensity;
            return;
        }

        intensityTween = DOTween.To(
                () => _light.intensity,
                value => _light.intensity = value,
                originalIntensity,
                transitionDuration)
            .SetEase(Ease.Linear);
    }

    private void SwitchOff()
    {
        if (_light == null) return;

        intensityTween?.Kill();

        if (!_light.enabled)
        {
            return;
        }

        if (transitionDuration <= 0f)
        {
            _light.intensity = 0f;
            _light.enabled = false;
            return;
        }

        intensityTween = DOTween.To(
                () => _light.intensity,
                value => _light.intensity = value,
                0f,
                transitionDuration)
            .SetEase(Ease.Linear)
            .OnComplete(() =>
            {
                if (_light == null) return;

                _light.intensity = 0f;
                _light.enabled = false;
            });
    }
}
