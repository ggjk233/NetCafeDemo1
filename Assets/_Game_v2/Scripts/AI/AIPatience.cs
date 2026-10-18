using UnityEngine.UI;
using UnityEngine;
using DG.Tweening;

[System.Serializable]
public struct AIPatienceData
{
    
}

public class AIPatience : MonoBehaviour
{
    [SerializeField] private AIPatienceData baseSettings;
    private AIPatienceData currentSettings;

    [Header("数值设置")]
    public float maxPatience = 100f;
    public float currentPatience = 100f;
    [Tooltip("完成需求时，耐心值增加的值")]
    public float patienceIncreaseOnFinishNeed = 20f;

    [Header("UI 显示设置")]
    [Tooltip("状态不改变多久后开始掉耐心 (秒)")]
    public float toleranceTime = 10f;
    [Tooltip("开始掉耐心后，每秒掉多少")]
    public float decayRate = 5f;
    [Tooltip("耐心停止变化多久后，隐藏UI (秒)")]
    public float uiHideDelay = 3f;
    [Tooltip("UI显示位置偏移量")]
    public Vector3 uiOffset = new Vector3(0, -1.2f, 1f);

    [Header("UI 组件引用")]
    [Tooltip("负责滑动动画的整体容器 (装有外框和内条)")]
    public RectTransform barContainer;
    [Tooltip("真正负责长度变化的内部填充条")]
    public Image fillImage;
    [Tooltip("负责被跟踪位置的物体")]
    public Transform targetTransform;
    [Tooltip("负责跟踪主体位置的UI组件本体")]
    public Transform uiTransform;

    [Header("动画设置")]
    public float slideDuration = 0.3f; // 冒出/消失的动画时间
    [Tooltip("隐藏时，容器向下移动多少距离 (像素)")]
    public float hiddenYOffset = -35f;

    private float originalY = 0;
    // private Vector3 originalUiPosition;

    private AIBrain brain;
    private Camera main;

    // 计时器们
    private float stateStayTimer = 0f;    // 状态停留时间
    private float uiNoChangeTimer = 0f;   // 耐心未变化时间
    private float lastFramePatience;      // 记录上一帧的耐心，用于比对是否有变化

    private bool isUiShowing = false;
    [HideInInspector]public bool isLeaving = false;

    private Tween currentTween;

    private void Awake()
    {
        brain = GetComponent<AIBrain>();
        currentPatience = maxPatience;
        lastFramePatience = currentPatience;

        originalY = barContainer.anchoredPosition.y;
        // originalUiPosition = uiTransform.position;

        currentSettings = baseSettings;
        InitToSettings();
    }

    private void Start()
    {
        main = Camera.main;
        // 游戏一开始，瞬间把它移到下面藏起来
        barContainer.anchoredPosition = new Vector2(barContainer.anchoredPosition.x, hiddenYOffset);
    }

    private void InitToSettings()
    {
        
    }

    private void Update()
    {
        HandlePatienceDecay();
        HandleUIVisibility();

        UpdateFill(currentPatience, maxPatience);
    }

    private void LateUpdate()
    {
        if (targetTransform == null || uiTransform == null) return;

        uiTransform.rotation = main.transform.rotation;
        uiTransform.position = targetTransform.position + uiOffset;
    }

    // 处理状态不切换导致的持续掉血
    private void HandlePatienceDecay()
    {
        // 豁免状态：在这些状态下，不仅不掉耐心，而且宽容计时器死死锁在 0
        if (brain.currentState == AIBrain.CustomerState.Playing ||
            brain.currentState == AIBrain.CustomerState.Leaving ||
            brain.currentState == AIBrain.CustomerState.Stunned)
        {
            stateStayTimer = 0f;
            return;
        }

        // 其他状态下，开始累加停留时间
        stateStayTimer += Time.deltaTime;

        // 如果超过了宽容期，开始持续扣血
        if (stateStayTimer >= toleranceTime)
        {
            currentPatience -= decayRate * Time.deltaTime;
            currentPatience = Mathf.Clamp(currentPatience, 0, maxPatience);

            if (currentPatience <= 0)
            {
                OnPatienceZero();
            }
        }
    }

    // 处理 UI 的智能显示与隐藏
    private void HandleUIVisibility()
    {
        // 核心判定：这一帧的耐心值，和上一帧一样吗？
        if (currentPatience != lastFramePatience)
        {
            // 有变化！立马打断隐藏计时，并呼叫 UI 冒出来
            uiNoChangeTimer = 0f;
            if (!isUiShowing)
            {
                isUiShowing = true;
                ShowBar();
            }
        }
        else
        {
            // 没变化，开始倒计时
            uiNoChangeTimer += Time.deltaTime;
            if (uiNoChangeTimer >= uiHideDelay && isUiShowing)
            {
                // 时间到了，耐心平稳了，把 UI 藏起来
                isUiShowing = false;
                HideBar();
            }
        }

        // 更新历史记录，留给下一帧比对
        lastFramePatience = currentPatience;
    }

    // 暴露给数值脚本，用来刷新绿条长度
    private void UpdateFill(float current, float max)
    {
        if (fillImage != null)
        {
            fillImage.fillAmount = current / max;
        }
    }

    // 冒出来
    private void ShowBar()
    {
        // 每次播放新动画前，先掐死可能正在运行的旧动画，防鬼畜
        currentTween?.Kill();

        currentTween =
        barContainer.DOAnchorPosY(originalY, slideDuration)
            .SetEase(Ease.OutBack)
            .OnComplete(() =>
            {
                currentTween = null;
            }); 
    }

    // 缩回去
    private void HideBar()
    {
        // 每次播放新动画前，先掐死可能正在运行的旧动画，防鬼畜
        currentTween?.Kill();

        currentTween =
        barContainer.DOAnchorPosY(originalY + hiddenYOffset, slideDuration)
            .SetEase(Ease.InBack)
            .OnComplete(() =>
            {
                currentTween = null;
            });
    }

    // --- 给外部（如AIBrain切换状态时）调用的接口 ---

    // 每次 AIBrain 执行 ChangeState，都应该调用这个方法，重置宽容期
    public void ResetStateStayTimer()
    {
        stateStayTimer = 0f;
    }

    // 瞬间扣血（比如被踢）
    public void ReducePatience(float amount)
    {
        if (isLeaving) return;

        currentPatience -= amount;
        currentPatience = Mathf.Clamp(currentPatience, 0, maxPatience);
        if (currentPatience <= 0) OnPatienceZero();
    }

    // 瞬间回血（比如被修好电脑、喂了吃的）
    public void IncreasePatience(float amount)
    {
        if (isLeaving) return;

        currentPatience += amount;
        currentPatience = Mathf.Clamp(currentPatience, 0, maxPatience);
        if (currentPatience >= maxPatience) currentPatience = maxPatience;
    }

    // 归零终局逻辑
    private void OnPatienceZero()
    {
        // TODO: 耐心归零后的惩罚逻辑
        brain.ChangeState(AIBrain.CustomerState.Leaving);
    }

    private void OnDestroy()
    {
        // 良好习惯：物体被销毁时清理动画指针，防止报错
        currentTween?.Kill();
    }
}