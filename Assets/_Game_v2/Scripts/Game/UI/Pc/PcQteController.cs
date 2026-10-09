using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PcQteController : MonoBehaviour
{
    public RectTransform qteBeforeHit;
    public RectTransform qteAfterHit;

    public float scalingFactor = 1.2f; // 放大比例
    public float scalingDuration = 0.3f; // 动画持续时间

    private RectTransform rectTransform;
    private Vector3 originalScale;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        originalScale = transform.localScale;
        InitQTE();
    }

    private void InitQTE()
    {
        rectTransform.DOKill(); // 停止所有正在进行的动画
        rectTransform.localScale = originalScale;

        qteAfterHit.gameObject.SetActive(false);
        qteBeforeHit.gameObject.SetActive(true);
    }

    public void OnHitQTE()
    {
        PlayQTEInteractAnim();
        qteAfterHit.gameObject.SetActive(true);
        qteBeforeHit.gameObject.SetActive(false);
    }

    // 播放QTE交互动画并锁定按键
    private void PlayQTEInteractAnim()
    {
        // 1. 没有任何过渡，立刻转换新的大小
        rectTransform.localScale *= scalingFactor;

        // 2. 使用 DOTween 回到原大小，OutBack 会自带先快后慢且结尾回弹的效果
        rectTransform.DOScale(originalScale, scalingDuration)
            .SetEase(Ease.OutBack)
            //.OnComplete(() =>
            //{
                
            //})
            ;
    }
}
