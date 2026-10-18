using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 全局 UI 管理器 (单例)
/// 职责：统管所有弹出式 UI 的开关，控制全局的 IsUIActive 状态
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("全局状态 (供外部如玩家移动脚本读取)")]
    public bool isUIActive = false;

    [Header("UI 面板引用")]
    // 把你在 Canvas 下提前摆好、隐藏起来的 UI 面板拖到这里
    public BaseUIPanel shopPanel;
    public BaseUIPanel VendingPanel;
    public BaseUIPanel qtePanel;
    public SuccessPanel successPanel;

    // 记录当前正在打开的是哪个面板，把键盘输入权交给它
    private BaseUIPanel currentActivePanel;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else Destroy(gameObject);
    }

    /// <summary>
    /// 打开指定的 UI 面板
    /// 用法示范：UIManager.Instance.OpenPanel(UIManager.Instance.shopPanel);
    /// </summary>
    public BaseUIPanel OpenPanel(BaseUIPanel panelToOpen)
    {
        if (isUIActive || panelToOpen == null) return null; // 如果已经有UI在打开了，防冲突

        isUIActive = true;
        currentActivePanel = panelToOpen;

        // 调用该面板自己的打开逻辑
        return currentActivePanel.ShowPanel();
    }

    /// <summary>
    /// 关闭当前面板
    /// 可以在 UI 内部按 K 键时调用这个方法
    /// </summary>
    public void CloseCurrentPanel()
    {
        if (!isUIActive || currentActivePanel == null) return;

        currentActivePanel.HidePanel();
        currentActivePanel = null;
        isUIActive = false;
    }

    private void Update()
    {
        // 核心按键路由：如果有 UI 打开，就把 J、K 和方向键的监听权交给当前 UI
        if (isUIActive && currentActivePanel != null)
        {
            // 监听确认键 (J)
            if (Input.GetKeyDown(KeyCode.J))
            {
                currentActivePanel.OnConfirm();
            }
            // 监听取消键 (K)
            else if (Input.GetKeyDown(KeyCode.K))
            {
                currentActivePanel.OnCancel();
                //CloseCurrentPanel(); // 取消默认直接关闭界面
            }
            // 监听方向键 (WASD 或 箭头)
            else
            {
                // 获取只有按下的那一帧才生效的方向输入 (适合 UI 光标一格格移动)
                float moveX = 0f;
                float moveY = 0f;

                if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) moveY = 1f;
                if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) moveY = -1f;
                if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) moveX = -1f;
                if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) moveX = 1f;

                if (moveX != 0 || moveY != 0)
                {
                    currentActivePanel.OnNavigate(new Vector2(moveX, moveY));
                }
            }
        }
    }
}