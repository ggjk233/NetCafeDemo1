using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using DG.Tweening;

public class ToastManager : MonoBehaviour
{
    // 单例模式，方便全局调用
    public static ToastManager Instance { get; private set; }

    [Header("UI 引用")]
    public RectTransform panelRect;        // 提示框的 RectTransform
    public TextMeshProUGUI contentText;    // 显示文字的组件

    [Header("音效设置")]
    public AudioSource audioSource;        // 需要在面板上挂载一个 AudioSource
    public AudioClip typeSound;            // “得得得”的单字短语音效
    [Range(0.8f, 1.2f)]
    public float minPitch = 0.95f;         // 音调下限
    [Range(0.8f, 1.2f)]
    public float maxPitch = 1.05f;         // 音调上限

    [Header("动画与排期设置")]
    public float showPosY = 50f;           // 屏幕内显示的 Y 坐标（根据你的UI锚点调整）
    public float hidePosY = -150f;         // 屏幕外隐藏的 Y 坐标
    public float moveDuration = 0.4f;      // 滑动进出的时间
    public float typeSpeed = 0.05f;        // 打字速度（每个字耗时）
    public float stayDuration = 2f;        // 文字显示完毕后的停留时间

    private Queue<string> messageQueue = new Queue<string>(); // 消息队列
    private Coroutine displayCoroutine;    // 当前正在运行的显示协程

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            // 如果你希望它跨场景存在，可以取消下面的注释
            DontDestroyOnLoad(gameObject); 
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // 游戏开始时，确保它在屏幕外隐藏，并且清空文字
        panelRect.anchoredPosition = new Vector2(panelRect.anchoredPosition.x, hidePosY);
        contentText.text = "";
    }

    /// <summary>
    /// 对外接口：显示单条消息
    /// </summary>
    public void ShowMessage(string message)
    {
        messageQueue.Clear();
        messageQueue.Enqueue(message);
        RestartDisplay();
    }

    /// <summary>
    /// 对外接口：依次显示多条消息
    /// </summary>
    public void ShowMessages(IEnumerable<string> messages)
    {
        messageQueue.Clear();
        foreach (var msg in messages)
        {
            messageQueue.Enqueue(msg);
        }
        RestartDisplay();
    }

    // 重启/打断当前的显示流程
    private void RestartDisplay()
    {
        // 1. 打断宏观的队列协程
        if (displayCoroutine != null)
        {
            StopCoroutine(displayCoroutine);
        }

        // 2. 打断微观的 DOTween 动画（这是打断机制的核心）
        panelRect.DOKill();
        contentText.DOKill();

        // 核心保护：打断时必须停止音效，防止短时间内高频点击导致声音重叠爆炸
        if (audioSource != null)
        {
            audioSource.Stop();
        }

        // 3. 开启新的流程
        displayCoroutine = StartCoroutine(DisplayRoutine());
    }

    // 核心流程控制
    private IEnumerator DisplayRoutine()
    {
        // 第一步：如果面板当前在屏幕外（或正在滑下去的路上），让它滑上来
        // 给一个 Ease.OutBack 会有一点点可爱的回弹感
        if (panelRect.anchoredPosition.y < showPosY)
        {
            panelRect.DOAnchorPosY(showPosY, moveDuration).SetEase(Ease.OutBack, 0.7f).WaitForCompletion();
        }

        // 第二步：循环播放队列中的文字
        while (messageQueue.Count > 0)
        {
            string currentMsg = messageQueue.Dequeue();
            contentText.text = ""; // 打字前先清空

            // 计算这段话的总打字时长
            float typeDuration = currentMsg.Length * typeSpeed;

            // 【核心修改】：添加一个变量，记录上一次显示的字数
            int lastCharCount = 0;

            // 利用 DOTween 原生的数字变化，从 0 变到 字符串总长度，然后不断截取原句来显示
            yield return DOTween.To(
                () => 0,                                             // 起始值：0个字
                x =>
                {
                    // 只有当 x（当前应显示的字数）大于已显示的字数时，才代表真的蹦出了新字
                    if (x > lastCharCount)
                    {
                        if (audioSource != null && typeSound != null)
                        {
                            // 随机改变一点点音调，让“得得得”听起来像人在嘀咕，非常生动！
                            audioSource.pitch = Random.Range(minPitch, maxPitch);
                            audioSource.PlayOneShot(typeSound);
                        }
                        lastCharCount = x; // 更新记录
                    }
                    contentText.text = currentMsg.Substring(0, x);  // 每次数值变化时，截取字符串赋给文本框
                },
                currentMsg.Length,                                   // 目标值：总字数
                typeDuration                                         // 动画总时长
            ).SetEase(Ease.Linear).WaitForCompletion();

            if (TutorialText.Instance != null && messageQueue.Count == 0)
            {
                stayDuration = 999;
            }
            else
            {
                stayDuration = 2.5f;
            }

            // 停留一段时间让玩家阅读
            yield return new WaitForSeconds(stayDuration);
        }
        // 第三步：所有队列播放完毕，清空文本，滑下隐藏
        contentText.text = "";
        yield return panelRect.DOAnchorPosY(hidePosY, moveDuration).SetEase(Ease.InBack, 0.7f).WaitForCompletion();

        displayCoroutine = null; // 流程彻底结束，置空协程引用
    }
}