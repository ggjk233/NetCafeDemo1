using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct PcQtePanelSettings
{
    [Header("可以改变的值")]
    public float arrowMoveSpeed;
    public int minQteCount;
    public int maxQteCount;
    public float interactTolerance;

    [Header("原始UI参数")]
    public float originalArrowRotationZ;
    public Vector3 originalScale;
    public Vector3 originalQteArrowIconScale;
}

public class PcQtePanel : BaseUIPanel
{
    [Header("基础数据")]
    [SerializeField]
    private PcQtePanelSettings baseSettings;
    private PcQtePanelSettings currentSettings;

    [Header("动画设置 (DOTween)")]
    public float fadeInDuration = 0.3f;   // 淡入时间
    public float fadeOutDuration = 0.3f;  // 淡出时间
    private Vector3 originalScale;        // 记录面板原比例

    [Header("UI 引用")]
    public RectTransform arrowRect;       // 箭头的 RectTransform
    public RectTransform qtePrefab;    // QTE的预制体 (UI元素)
    public RectTransform qteContainer; // 用于存放生成QTE的父节点 (通常是那个长条)

    [Header("箭头移动设置")]
    public float arrowMoveRange = 200f;   // 箭头移动的左右偏移量界限 (以 0 为中心，[-200, 200])
    public float arrowMoveSpeed = 300f;   // 箭头的移动速度
    private int arrowDirection = 1;       // 1 表示向右，-1 表示向左
    private Vector3 originalArrowScale;

    [Header("箭头交互动画设置")]
    public float arrowPunchAngle = 45f;     // 按下时箭头的Z轴瞬时偏移角度
    public float arrowRecoilDuration = 0.4f;// 恢复原角度的动画耗时
    private float originalArrowRotationZ;   // 记录箭头初始Z轴角度
    private bool isArrowAnimating = false;  // 标记是否正在播放动画（作为按键冷却）

    [Header("QTE生成设置")]
    public int minQteCount = 2;        // 最小生成数量
    public int maxQteCount = 5;        // 最大生成数量
    public float qteSpawnRange = 180f; // QTE生成的坐标范围界限 (建议略小于箭头的移动范围)
    public float minQteSpacing = 50f;  // QTE之间的最小间隔，防止重叠
    private int thisSpawnCount;

    [Header("交互设置")]
    public float interactTolerance = 30f; // 判定成功的容错距离 (箭头和QTE的X轴距离小于此值算成功)

    [Header("音效设置")]
    public AudioClip qteHitSound;       // QTE命中音效
    public AudioClip qteMissSound;      // QTE未命中音效
    public AudioClip openSound;          // 面板打开音效
    public AudioClip closeSound;         // 面板关闭音效

    // 内部运行状态
    private bool isPanelActive = false;

    // 用于管理所有生成的圆圈（负责最终的统一销毁）
    private List<RectTransform> allQtes = new List<RectTransform>();

    // 仅用于存储“还没被击中”的圆圈（负责交互判定和胜利条件判断）
    private List<RectTransform> unhitQtes = new List<RectTransform>();

    private void Awake()
    {
        thisSpawnCount = 0;

        // 自动抓取 UI 最真实的初始变换参数，覆盖掉 Inspector 里的默认值
        baseSettings.originalScale = transform.localScale;
        baseSettings.originalArrowRotationZ = arrowRect.localEulerAngles.z;
        baseSettings.originalQteArrowIconScale = arrowRect.localScale;
    }

    private void InitToSettings()
    {
        arrowMoveSpeed = currentSettings.arrowMoveSpeed;
        minQteCount = currentSettings.minQteCount;
        maxQteCount = currentSettings.maxQteCount;
        interactTolerance = currentSettings.interactTolerance;

        originalArrowRotationZ = currentSettings.originalArrowRotationZ;
        originalScale = currentSettings.originalScale;
        originalArrowScale = currentSettings.originalQteArrowIconScale;

        transform.localScale = originalScale;
        arrowRect.localScale = originalArrowScale;
    }

    private void Update()
    {
        if (!isPanelActive) return;
        // 移动箭头
        MoveArrow();
    }

    public override void HidePanel()
    {
        OnPanelClosed();
    }

    public override void OnCancel()
    {
        HidePanel(); // 关闭面板
    }

    public override void OnConfirm()
    {
        if (isArrowAnimating) return;
        PlayArrowInteractAnim(); // 无论是否命中圆圈，按下必定触发动画和冷却
        CheckQteHit();
    }

    protected override void OnPanelClosed()
    {
        if (closeSound != null)
        {
            AudioManager.Instance.PlaySFX(closeSound);
        }

        // DOTween 缩放动画：从当前缩放 到 0
        transform.DOScale(Vector3.zero, fadeOutDuration).SetEase(Ease.InBack).OnComplete(() =>
        {
            isPanelActive = false;
            currentPlayer = null;

            ClearQTEs(); // 清理残留的 QTE

            gameObject.SetActive(false);
            UIManager.Instance.isUIActive = false;
        });
    }

    protected override void OnPanelOpened()
    {
        // 先获取初始数据，再执行状态添加逻辑，最终让运行时参数变为最终数据
        currentSettings = baseSettings;
        IPcQteModifier[] modifiers = currentPlayer.GetComponents<IPcQteModifier>();
        foreach (IPcQteModifier modifier in modifiers)
        {
            modifier.ModifyPcQte(ref currentSettings);
        }

        InitToSettings();

        InitQTE();

        if (openSound != null)
        {
            AudioManager.Instance.PlaySFX(openSound);
        }

        // DOTween 缩放动画：从 0 到 原比例
        transform.localScale = Vector3.zero;
        transform.DOScale(originalScale, fadeInDuration).SetEase(Ease.OutBack).OnComplete(() =>
        {

            isPanelActive = true;
        });
    }

    // 初始化 QTE，生成圆圈
    private void InitQTE()
    {
        ClearQTEs();

        // 箭头复位到中心点
        arrowRect.anchoredPosition = new Vector2(0, arrowRect.anchoredPosition.y);
        arrowDirection = 1; // 默认先向右移动

        // 重置箭头的动画和旋转状态
        arrowRect.DOKill(); // 停止可能正在播放的动画
        arrowRect.localEulerAngles = new Vector3(0, 0, originalArrowRotationZ);
        isArrowAnimating = false;

        // 决定本次生成的圆圈数量
        int spawnCount = Random.Range(minQteCount, maxQteCount + 1);
        thisSpawnCount = spawnCount;

        for (int i = 0; i < spawnCount; i++)
        {
            float spawnX = 0f;
            bool validPositionFound = false;
            int maxAttempts = 20; // 最大尝试次数，防止死循环

            // 循环寻找不重叠的位置
            while (!validPositionFound && maxAttempts > 0)
            {
                maxAttempts--;
                spawnX = Random.Range(-qteSpawnRange, qteSpawnRange);
                validPositionFound = true;

                // 检查是否与已生成的圆圈重叠
                foreach (var qte in allQtes)
                {
                    if (Mathf.Abs(qte.anchoredPosition.x - spawnX) < minQteSpacing)
                    {
                        validPositionFound = false; // 距离太近，位置无效，重新随机
                        break;
                    }
                }
            }

            // 如果找到了合适的位置，生成圆圈
            if (validPositionFound)
            {
                RectTransform newQte = Instantiate(qtePrefab, qteContainer);
                // 保持 Y 轴原样，只改变 X 轴
                newQte.anchoredPosition = new Vector2(spawnX, 0);
                newQte.gameObject.SetActive(true);

                // 生成时，将QTE同时加入两个列表
                allQtes.Add(newQte);
                unhitQtes.Add(newQte);
            }
        }
    }

    // 箭头的来回移动逻辑
    private void MoveArrow()
    {
        // 计算下一帧的 X 坐标
        float currentX = arrowRect.anchoredPosition.x;
        float nextX = currentX + (arrowDirection * arrowMoveSpeed * Time.deltaTime);

        // 如果超出移动范围，则反弹（改变方向）
        if (nextX >= arrowMoveRange)
        {
            nextX = arrowMoveRange;
            arrowDirection = -1;
        }
        else if (nextX <= -arrowMoveRange)
        {
            nextX = -arrowMoveRange;
            arrowDirection = 1;
        }

        // 应用位移 (只改变 X 轴，保留 Y 轴不变)
        arrowRect.anchoredPosition = new Vector2(nextX, arrowRect.anchoredPosition.y);
    }

    // 交互判定
    private void CheckQteHit()
    {
        if (!isPanelActive) return;

        float arrowX = arrowRect.anchoredPosition.x;
        bool ishit = false;

        for (int i = unhitQtes.Count - 1; i >= 0; i--)
        {
            RectTransform qte = unhitQtes[i];
            float qteX = qte.anchoredPosition.x;

            // 如果箭头和圆圈的 X 轴距离在容错范围内
            if (Mathf.Abs(arrowX - qteX) <= interactTolerance)
            {
                Debug.Log($"命中圆圈！位置：{qteX}");

                // TODO: 触发成功特效（如圆圈闪烁、变色、粒子效果）

                // 从列表中移除并销毁（或隐藏）
                unhitQtes.RemoveAt(i);

                qte.GetComponent<PcQteController>()?.OnHitQTE(); // 调用圆圈的命中逻辑

                if (qteHitSound != null)
                {
                    AudioManager.Instance.PlaySFX(qteHitSound);
                }

                // 如果所有圆圈都点完了，可以触发 QTE 结束逻辑
                if (unhitQtes.Count == 0)
                {
                    Debug.Log("QTE 全部完成！");
                    currentPlayer.currentRepairingPC?.FixPC(thisSpawnCount); // 修好电脑
                    HidePanel(); // 完成后自动关闭面板
                }

                ishit = true;
            }
        }

        if (ishit) return;

        // 如果代码走到这里，说明按下了按键但是没有命中任何圆圈
        Debug.Log("未命中！");
        // TODO: 可以在这里添加 Miss 的惩罚逻辑（比如扣除时间、屏幕震动等）

        if (qteMissSound != null)
        {
            AudioManager.Instance.PlaySFX(qteMissSound);
        }
    }

    // 清理生成的圆圈
    private void ClearQTEs()
    {
        foreach (var qte in allQtes)
        {
            if (qte != null) Destroy(qte.gameObject);
        }
        allQtes.Clear();
        unhitQtes.Clear();
    }

    // 播放箭头交互动画并锁定按键
    private void PlayArrowInteractAnim()
    {
        if (!isPanelActive) return;

        isArrowAnimating = true;

        // 1. 没有任何过渡，立刻将Z轴变换到新的角度
        arrowRect.localEulerAngles = new Vector3(0, 0, originalArrowRotationZ + arrowPunchAngle);

        // 2. 使用 DOTween 回到原角度，OutBack 会自带先快后慢且结尾回弹的效果
        arrowRect.DOLocalRotate(new Vector3(0, 0, originalArrowRotationZ), arrowRecoilDuration, RotateMode.Fast)
            .SetEase(Ease.OutBack)
            .OnComplete(() =>
            {
                // 动画播放结束，解除按键锁定
                isArrowAnimating = false;
            });
    }

}
