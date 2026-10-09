using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 使用枚举，让 AIBrain 在调用时不需要知道具体的预制体，保持代码解耦
public enum AIUIState { None, Following, Playing, Leaving, Ordering,
                        WaitingForRepair, WaitingForGuide, WaitingForPC }
public enum AIUIEmotion { PlayComplete, Kicked, AngryLeave }

public class AIUIController : MonoBehaviour
{
    [Header("位置追踪")]
    [Tooltip("把顾客的脑袋骨骼拖进来")]
    public Transform headBone;
    [Tooltip("图标在脑袋上方的绝对物理高度偏移")]
    public float heightOffset = 1.2f;
    public float cameraHeightOffset = 0.6f;

    [Header("状态图标预制体 (3D Object)")]
    public GameObject followStatePrefab;
    public GameObject playStatePrefab;
    public GameObject leaveStatePrefab;
    public GameObject waitingForRepairStatePrefab;
    public GameObject waitingForGuideStatePrefab;
    public GameObject waitingForPCStatePrefab;
    public GameObject orderingStatePrefab;
    private SpriteRenderer orderingState_icon;

    [Header("情绪图标预制体 (随机池)")]
    [Tooltip("打完游戏开心的表情池")]
    public List<GameObject> completeEmotions = new List<GameObject>();
    [Tooltip("挨揍被踢的表情池")]
    public List<GameObject> kickedEmotions = new List<GameObject>();
    [Tooltip("愤怒离开的表情池")]
    public List<GameObject> angryLeaveEmotions = new List<GameObject>();

    [Header("动画配置")]
    [Tooltip("出现动画持续时间")]
    public float showDuration = 0.4f;
    [Tooltip("消失动画持续时间")]
    public float hideDuration = 0.3f;

    // --- 内部数据核心 ---
    private GameObject currentActiveIcon; // 真正生成在场景里，正在显示的那个3D对象
    private GameObject currentShowingPrefab; // 记录当前正在试图显示哪个预制体，防重复生成

    private GameObject activeStatePrefab; // 当前应该显示的状态背景板（比如一直在玩游戏）
    private GameObject currentEmotionPrefab; // 当前随机抽选出来的情绪

    private bool isPlayerNear = false;   // 状态显示锁（雷达范围）
    private bool isShowingEmotion = false; // 情绪优先锁（最高级）
    private float emotionTimer = 0f;
    private bool isOrderingState = false; // 当前是否是点餐状态

    private Camera mainCamera;
    private AIHasNeeds aiHasNeeds;

    private Vector3 targetScale;
    private Tween currentTween;

    private void Awake()
    {
        targetScale = transform.localScale;
        aiHasNeeds = GetComponent<AIHasNeeds>();

        orderingState_icon = orderingStatePrefab?.GetComponent<SpeechBubble>()?.icon;
    }

    private void Start()
    {
        mainCamera = Camera.main; // 缓存主摄像机，优化性能
    }

    /// <summary>
    /// AIBrain 切换状态时调用
    /// </summary>
    public void ChangeState(AIUIState newState)
    {
        switch (newState)
        {
            case AIUIState.Following: activeStatePrefab = followStatePrefab; break;
            case AIUIState.Playing: activeStatePrefab = playStatePrefab; break;
            case AIUIState.Leaving: activeStatePrefab = leaveStatePrefab; break;
            case AIUIState.WaitingForRepair: activeStatePrefab = waitingForRepairStatePrefab; break;
            case AIUIState.WaitingForGuide: activeStatePrefab = waitingForGuideStatePrefab; break;
            case AIUIState.WaitingForPC: activeStatePrefab = waitingForPCStatePrefab; break;
            case AIUIState.Ordering: activeStatePrefab = orderingStatePrefab; break;
            default: activeStatePrefab = null; break;
        }

        if (newState == AIUIState.Ordering)
        {
            isOrderingState = true;
        }
        else
        {
            isOrderingState = false;
        }

        UpdateDisplay(); // 刷新显示
    }

    /// <summary>
    /// 触发情绪反馈（优先级最高）
    /// </summary>
    public void TriggerEmotion(AIUIEmotion emotion, float duration = 2.5f)
    {
        List<GameObject> poolToUse = null;

        if (emotion == AIUIEmotion.PlayComplete) poolToUse = completeEmotions;
        else if (emotion == AIUIEmotion.Kicked) poolToUse = kickedEmotions;
        else if (emotion == AIUIEmotion.AngryLeave) poolToUse = angryLeaveEmotions;

        // 如果池子里有东西，随机抽选一个
        if (poolToUse != null && poolToUse.Count > 0)
        {
            int randomIndex = Random.Range(0, poolToUse.Count);
            currentEmotionPrefab = poolToUse[randomIndex];

            isShowingEmotion = true;
            emotionTimer = duration; // 如果连续被踢，这里会重置时间！

            UpdateDisplay();
        }
    }

    /// <summary>
    /// 玩家身上的大号雷达进出时调用
    /// </summary>
    public void SetPlayerNear(bool isNear)
    {
        if (isPlayerNear == isNear) return; // 状态没变就不管
        isPlayerNear = isNear;
        UpdateDisplay();
    }

    /// <summary>
    /// 核心显示引擎：根据优先级，去 PoolMgr 申请或回收模型
    /// </summary>
    private void UpdateDisplay()
    {
        GameObject targetPrefab = null;

        if (isShowingEmotion) targetPrefab = currentEmotionPrefab;
        else if (isPlayerNear || isOrderingState) targetPrefab = activeStatePrefab;

        if (targetPrefab != currentShowingPrefab)
        {
            if (targetPrefab == null)
            {
                // 只需要播放隐藏动画即可，不要在这里设置为 null！
                // 把置空任务完全交给 Hide 动画结束后的 OnComplete
                if (currentActiveIcon != null)
                {
                    Hide(currentActiveIcon.transform);
                }
            }
            else
            {
                // 如果新目标不为空，去池子里拿一个新的戴在头上
                if (currentActiveIcon != null)
                {
                    // 注意：如果旧图标正在播放 Hide 动画，我们要打断它，并手动将它回收！
                    currentTween?.Kill();

                    // 恢复缩放比例，防止被缩小了一半塞进对象池，下次拿出来就看不见了
                    currentActiveIcon.transform.localScale = targetScale;
                    PoolMgr.Instance.PushObj(currentActiveIcon);
                }

                currentActiveIcon = PoolMgr.Instance.GetObj(targetPrefab);

                SpeechBubble bubble = currentActiveIcon.GetComponent<SpeechBubble>();
                if (bubble != null && bubble.icon != null && aiHasNeeds != null)
                {
                    // 如果是点餐状态，动态更新图标
                    if (isOrderingState)
                    {
                        bubble.icon.sprite = aiHasNeeds.GetCurrentNeed().icon;
                    }
                }

                Show(currentActiveIcon.transform);
            }

            currentShowingPrefab = targetPrefab;
        }
    }

    private void LateUpdate()
    {
        // 1. 处理情绪的倒计时
        if (isShowingEmotion)
        {
            emotionTimer -= Time.deltaTime;
            if (emotionTimer <= 0f)
            {
                isShowingEmotion = false;
                UpdateDisplay(); // 倒计时结束，立刻刷新显示（如果有状态图标则恢复状态）
            }
        }

        // 2. 如果头顶确实有图标，实时更新它的位置和朝向
        if (currentActiveIcon != null)
        {
            // 绝对物理上方：不管身体怎么滚，永远在头骨正上方
            if (headBone != null)
            {
                currentActiveIcon.transform.position = headBone.position + Vector3.up * heightOffset + mainCamera.transform.up * cameraHeightOffset;
            }
            else
            {
                // 容错：如果你忘了拖脑袋，就默认从脚底往上算
                currentActiveIcon.transform.position = transform.position + Vector3.up * (heightOffset + 1.5f);
            }

            // 广告牌效果 (Billboard)：永远死死盯着摄像机，3D物体也能正面朝向玩家
            if (mainCamera != null)
            {
                currentActiveIcon.transform.rotation = mainCamera.transform.rotation * Quaternion.Euler(0, 180f, 0);
            }
        }
    }

    private void Show(Transform ui)
    {
        // 1. 如果当前有正在播放的缩放动画，先打断，防止多次点击导致动画冲突
        currentTween?.Kill();

        // 2. 确保物体处于激活状态，并把缩放初始化为 0
        targetScale = ui.localScale;
        ui.localScale = Vector3.zero;

        // 3. 核心：使用 Ease.OutBack 曲线实现“变大 -> 冲过头 -> 缩回”的效果
        currentTween = ui.DOScale(targetScale, showDuration)
            .SetEase(Ease.OutBack)
            .SetUpdate(true); // 开启 SetUpdate(true) 可让动画不受 Time.timeScale = 0 (游戏暂停) 的影响
    }

    private void Hide(Transform ui)
    {
        currentTween?.Kill();

        Sequence hideSequence = DOTween.Sequence();

        hideSequence.Append(
            ui.DOScale(targetScale * 1.15f, hideDuration * 0.3f).SetEase(Ease.OutQuad)
        )
        .Append(
            ui.DOScale(Vector3.zero, hideDuration * 0.7f).SetEase(Ease.InBack)
        )
        .OnComplete(() =>
        {
            ui.localScale = targetScale;
            PoolMgr.Instance.PushObj(ui.gameObject);

            // 【关键防御逻辑】只在当前追踪的图标还是这个旧图标时，才将其置空。
            // 防止：动画期间玩家又靠近了，生成了新图标覆盖了 currentActiveIcon，这里却误把新图标的引用置空了。
            if (currentActiveIcon != null && currentActiveIcon.gameObject == ui.gameObject)
            {
                currentActiveIcon = null;
            }
        })
        .SetUpdate(true);

        currentTween = hideSequence;
    }

    // 当顾客被彻底销毁时，别忘了把头上的图标也回收掉！
    private void OnDestroy()
    {
        if (currentActiveIcon != null)
        {
            PoolMgr.Instance.PushObj(currentActiveIcon);
            currentActiveIcon = null;
        }
        currentTween?.Kill();
    }

    public void CustomerLeave()
    {
        currentTween?.Kill();
        if (currentActiveIcon != null)
        {
            Hide(currentActiveIcon.transform);
        }
    }
}
