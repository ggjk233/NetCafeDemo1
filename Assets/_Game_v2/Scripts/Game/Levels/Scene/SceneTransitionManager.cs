using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement; // 必须引入场景管理命名空间
using UnityEngine.UI;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [Header("UI 组件")]
    [Tooltip("挂载了 CanvasGroup 的全屏 Image")]
    public CanvasGroup transitionCanvasGroup;

    [Header("过渡设置")]
    public float fadeDuration = 0.4f; // 渐变变黑/变亮的时间

    private bool isTransitioning = false;

    private void Awake()
    {
        // 经典的单例模式 + 不可销毁设定
        if (Instance == null)
        {
            Instance = this;
            // 让这个物体在场景重新加载时存活下来！
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // 游戏一开始，确保幕布是透明的，且不阻挡鼠标点击
        if (transitionCanvasGroup != null)
        {
            transitionCanvasGroup.alpha = 0f;
            transitionCanvasGroup.blocksRaycasts = false;
        }
    }

    /// <summary>
    /// 供外部调用的重新开始当前关卡的方法
    /// </summary>
    public void RestartCurrentLevel()
    {
        if (isTransitioning) return; // 防连点

        // 获取当前正在运行的场景的编号 (Build Index)
        int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;

        MoneyManager.Instance.SetMoney(MoneyManager.Instance.moneyAtLevelStart);

        // 开始拉幕布并加载
        StartCoroutine(TransitionToScene(currentSceneIndex));
    }

    /// <summary>
    /// 供外部调用的前往下一个关卡的方法 (未来拓展用)
    /// </summary>
    public void LoadSceneByIndex(int sceneIndex)
    {
        if (isTransitioning) return;
        StartCoroutine(TransitionToScene(sceneIndex));
    }

    private IEnumerator TransitionToScene(int sceneIndex)
    {
        isTransitioning = true;

        // 1. 启动幕布，阻挡玩家在黑屏期间乱点 UI
        transitionCanvasGroup.blocksRaycasts = true;

        // 2. 渐变变黑 (Alpha 0 -> 1)
        float timer = 0f;
        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            transitionCanvasGroup.alpha = timer / fadeDuration;
            yield return null;
        }
        transitionCanvasGroup.alpha = 1f;

        // 3. 【真正的后台加载】使用 AsyncOperation 后台异步加载场景
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneIndex);

        // 死等，直到场景完全加载完毕 (场景里的 Awake 和 Start 都执行完了)
        while (!asyncLoad.isDone)
        {
            yield return null;
        }

        // 4. 场景加载完毕！此时画面已经焕然一新，但玩家还被黑幕挡着。
        // 我们稍微等 0.1 秒，让引擎把画面渲染稳定，防止穿帮闪烁。
        yield return new WaitForSeconds(0.1f);

        // 【核心修复 1】：额外死等两帧！
        // 这一步是为了把 Unity 场景加载刚刚带来的那个“卡顿耗时超大帧”彻底过滤掉。
        yield return null;
        yield return null;

        // 5. 渐变变亮 (Alpha 1 -> 0)
        timer = 0f;
        while (timer < fadeDuration)
        {
            // 【核心修复 2】：防吞帧锁机制！
            // 强行限制单帧累加的时间最多只有 0.05 秒。
            // 这样哪怕玩家电脑极卡，画面也会老老实实地一点点变亮，绝不瞬间消失！
            timer += Mathf.Min(Time.deltaTime, 0.05f);

            // 倒着算：1 减去 进度
            transitionCanvasGroup.alpha = 1f - (timer / fadeDuration);
            yield return null;
        }

        // 6. 完全透明，关掉阻挡，恢复玩家控制
        transitionCanvasGroup.alpha = 0f;
        transitionCanvasGroup.blocksRaycasts = false;

        isTransitioning = false;

        UIManager.Instance.isUIActive = false;
        Time.timeScale = 1;
    }
}