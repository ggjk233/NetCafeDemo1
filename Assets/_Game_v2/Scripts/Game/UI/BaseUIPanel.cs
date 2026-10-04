using UnityEngine;

/// <summary>
/// 所有弹窗 UI（商店、出餐、QTE）的老祖宗。
/// 你的 ShopUI、FoodUI 都必须继承这个类，而不是 MonoBehaviour。
/// </summary>
public abstract class BaseUIPanel : MonoBehaviour
{
    public PlayerActionHandler currentPlayer; // 当前操作的玩家 (UIManager 会在打开时赋值)

    private void Awake()
    {
        // 默认隐藏
        gameObject.SetActive(false);
    }


    /// <summary>
    /// 当 UI 被激活时执行
    /// </summary>
    public virtual BaseUIPanel ShowPanel()
    {
        gameObject.SetActive(true);
        // TODO: 这里可以加一些弹出的缩放动画 (如 DOTween.DOScale)

        OnPanelOpened();

        return this;
    }

    /// <summary>
    /// 当 UI 被关闭时执行
    /// </summary>
    public virtual void HidePanel()
    {
        UIManager.Instance.isUIActive = false;
        gameObject.SetActive(false);
        OnPanelClosed();
    }

    // ==========================================
    // 子类可以选择性重写 (Override) 的方法
    // ==========================================

    /// <summary>
    /// 按下方向键时 (传过来的是 (1,0) (-1,0) 这种单纯的方向)
    /// </summary>
    public virtual void OnNavigate(Vector2 dir) { }

    /// <summary>
    /// 按下确认键 (J) 时
    /// </summary>
    public virtual void OnConfirm() { }

    /// <summary>
    /// 按下取消键 (K) 时 (如果子类没写，就执行空的，UIManager 会自动关掉它)
    /// </summary>
    public virtual void OnCancel() { }

    /// <summary>
    /// 面板刚打开时的初始化逻辑（比如商店要刷出三个随机商品）
    /// </summary>
    protected virtual void OnPanelOpened() { }

    /// <summary>
    /// 面板关闭时的清理逻辑
    /// </summary>
    protected virtual void OnPanelClosed() { }
}