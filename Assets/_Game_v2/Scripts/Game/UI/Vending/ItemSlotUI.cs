using DG.Tweening;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 挂在每个格子预制体上的极简脚本，只负责显示
/// </summary>
public class ItemSlotUI : MonoBehaviour
{
    [Header("UI 组件")]
    public Image iconImage;          // 物品图标
    public TextMeshProUGUI stockText;            // 库存量文本

    [Header("动画参数")]
    public float inertiaTiltAngle = 15f; // 惯性倾斜角度
    public float inertiaTiltDuration = 0.15f; // 惯性倾斜持续时间
    public float inertiaTiltReturnDuration = 0.15f; // 惯性倾斜回正持续时间
    public float inertiaMoveDistance = 15f; // 动画的位移距离

    private ItemRuntimeState myState;

    private Vector3 originalPos;
    private Vector3 originalScale;

    /// <summary>
    /// 接收数据并刷新显示
    /// </summary>
    public void Setup(ItemRuntimeState state)
    {
        myState = state;

        // ItemData 里有一个叫 icon 的 Sprite 变量
        if (state.itemSO != null)
        {
            if (state.itemSO.icon != null) iconImage.sprite = state.itemSO.icon;
            stockText.text = state.currentStock.ToString();
        } 
    }

    /// <summary>
    /// 受到货架移动惯性影响的倾斜动画
    /// </summary>
    public void PlayInertiaAnim()
    {
        originalPos = transform.localPosition;
        originalScale = transform.localScale;

        // 重置状态，防止连续打开时错乱
        transform.DOKill(false);
        transform.localEulerAngles = Vector3.zero;

        // 前置准备
        transform.localPosition = originalPos + new Vector3(inertiaMoveDistance, 0, 0);
        transform.localEulerAngles = Vector3.zero;

        DG.Tweening.Sequence seq = DOTween.Sequence();
        // 动画 1：从右侧偏移位置，回到原本坐标 (0.4秒，先快后慢)
        seq.Append(transform.DOLocalMove(originalPos, 0.4f).SetEase(Ease.OutCubic));
        // 动画 2：向左倾斜 (使用 Join 保证它和上面的位移同时发生！)
        seq.Join(transform.DOLocalRotate(new Vector3(0, 0, inertiaTiltAngle), inertiaTiltDuration).SetEase(Ease.OutCubic));
        // 动画 3：反方向回正，结尾带有回弹效果
        seq.Append(transform.DOLocalRotate(Vector3.zero, inertiaTiltReturnDuration).SetEase(Ease.OutBack));
    }

    /// <summary>
    /// 退出界面时的动画
    /// </summary>
    public void PlayExitAnim()
    {
        transform.DOKill(false);

        DG.Tweening.Sequence seq = DOTween.Sequence();

        // 位移：向右位移一小段距离
        seq.Append(transform.DOLocalMove(originalPos + new Vector3(-inertiaMoveDistance, 0, 0), 0.2f).SetEase(Ease.OutCubic));
        // 旋转：朝右旋转一定角度 (使用 Join 同步发生)
        seq.Join(transform.DOLocalRotate(new Vector3(0, 0, -inertiaTiltAngle), 0.15f).SetEase(Ease.OutCubic));

        // 动画结束时，强制把位置、角度、缩放全部恢复到标准状态！
        // 这样下一次重新打开时，一定是一张干净的“白纸”。
        seq.OnComplete(() =>
        {
            transform.localPosition = originalPos;
            transform.localEulerAngles = Vector3.zero;
            transform.localScale = Vector3.one;
        });
    }

    public void IsSelectingAnim()
    {
        transform.DOKill(false);
        transform.DOScale(1.1f, 0.2f).SetEase(Ease.OutBack);

    }

    /// <summary>
    /// 被光标选中时的“快速下压再弹起”效果
    /// </summary>
    public void PlaySelectedAnim()
    {
        transform.DOKill(false); // 停止可能存在的其他缩放动画

        DG.Tweening.Sequence seq = DOTween.Sequence();
        // 先极快地往里缩一下 (模拟压扁/抖动前摇)
        seq.Append(transform.DOScale(1f, 0.05f).SetEase(Ease.OutQuad));
        // 然后猛地放大到目标大小(1.15倍)，并伴随 OutBack 的回弹效果
        seq.Append(transform.DOScale(1.1f, 0.25f).SetEase(Ease.OutBack));
    }

    /// <summary>
    /// 光标移走时恢复原状
    /// </summary>
    public void PlayDeselectedAnim()
    {
        transform.DOKill(false);
        // 恢复到 1 倍大小，先快后慢
        transform.DOScale(1f, 0.2f).SetEase(Ease.OutCubic);
    }
}