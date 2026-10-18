using DG.Tweening; // 引入 DOTween 魔法
using TMPro; // 必须引用 TextMeshPro
using UnityEngine;
using UnityEngine.SceneManagement;

public class SuccessPanel : MonoBehaviour
{
    [Header("UI 组件")]
    public CanvasGroup panelCanvasGroup; // 整个面板的透明度控制

    public TextMeshProUGUI totalAssetText;   // 显示 "总资产：200"
    public TextMeshProUGUI earnedMoneyText;  // 显示 "+ 100"
    public TextMeshProUGUI tipText;

    public GameObject nextLevelButton;       // 下一关/返回主菜单的按钮

    [Header("动画设置")]
    public float popUpDuration = 0.5f;   // 文字弹出的时间
    public float rollDuration = 1.5f;    // 数字滚动的持续时间
    public float waitBeforeRoll = 0.5f;  // 弹出后，停顿多久开始滚动

    // 内部记录动画用
    private int currentTotalDisplay;
    private int currentEarnedDisplay;

    private void Start()
    {
        // （测试用）你可以随时删掉。在实际游戏中，这个面板一开始应该是隐藏的 (SetActive(false))
        // ShowVictorySettlement(200, 100); 
        
    }

    /// <summary>
    /// 由 LevelManager 在胜利时调用
    /// </summary>
    /// <param name="initialTotal">原来的总资产</param>
    /// <param name="earnedThisLevel">本关赚到的钱</param>
    public void ShowVictorySettlement()
    {
        int initialTotal = MoneyManager.Instance.CurrentMoney;
        int earnedThisLevel = LevelManager.Instance.currentMoney;
        tipText.text = LevelManager.Instance.currentLevelData.note;

        // 1. 初始化界面状态
        gameObject.SetActive(true);
        panelCanvasGroup.alpha = 0f;
        nextLevelButton.SetActive(false); // 先藏起按钮

        // 清除上一局的透明度残留
        earnedMoneyText.DOFade(1f, 0f);

        // 文字缩放到 0，准备弹出的动画
        totalAssetText.transform.localScale = Vector3.zero;
        earnedMoneyText.transform.localScale = Vector3.zero;
        tipText.transform.localScale = Vector3.zero;

        // 赋初值
        currentTotalDisplay = initialTotal;
        currentEarnedDisplay = earnedThisLevel;

        // 使用 SetText 实现零 GC 的字符串拼接！
        totalAssetText.SetText("{0}", currentTotalDisplay);
        earnedMoneyText.SetText("+ {0}", currentEarnedDisplay);

        // 2. 开启一场 DOTween 表演！
        Sequence seq = DOTween.Sequence();

        // 阶段 1：面板整体淡入
        seq.Append(panelCanvasGroup.DOFade(1f, 0.3f));

        // 阶段 2：总资产文本 Q 弹冒出
        seq.Append(totalAssetText.transform.DOScale(1f, popUpDuration).SetEase(Ease.OutBack));

        // 阶段 3：本关收益 "+ 100" Q 弹冒出
        seq.Append(earnedMoneyText.transform.DOScale(1f, popUpDuration).SetEase(Ease.OutBack));

        // 阶段 4：稍微停顿一下，让玩家看清楚赚了多少
        seq.AppendInterval(waitBeforeRoll);

        // 阶段 5：最爽的数字滚动动画（两个动画同时进行，所以用 Join）
        // 5.1 本关收益递减到 0
        seq.Append(DOTween.To(() => currentEarnedDisplay, x =>
        {
            currentEarnedDisplay = x;
            earnedMoneyText.SetText("+ {0}", currentEarnedDisplay);
        }, 0, rollDuration).SetEase(Ease.Linear));

        // 5.2 总资产同步增加 (initialTotal + earnedThisLevel)
        seq.Join(DOTween.To(() => currentTotalDisplay, x =>
        {
            currentTotalDisplay = x;
            totalAssetText.SetText("{0}", currentTotalDisplay);
        }, initialTotal + earnedThisLevel, rollDuration).SetEase(Ease.Linear));

        // 阶段 6：收益的那个 "+ 0" 慢慢淡出消失
        seq.Append(earnedMoneyText.DOFade(0f, 0.3f));

        seq.Join(tipText.transform.DOScale(1f, popUpDuration).SetEase(Ease.OutBack));

        seq.SetUpdate(true);

        // 阶段 7：所有动画结束，展示“下一关”按钮
        seq.OnComplete(() =>
        {
            nextLevelButton.SetActive(true);
            nextLevelButton.transform.localScale = Vector3.zero;
            nextLevelButton.transform.DOScale(1f, 0.5f).SetEase(Ease.OutBack).SetUpdate(true);

            // TODO: 在这里通知 GlobalMoneyManager 正式把钱加进去，保存到存档里
            Debug.Log($"结算动画完毕，最终总资产确认为：{initialTotal + earnedThisLevel}");
        });

    }

    public void GoToNextLevel()
    {
        Time.timeScale = 1;
        MoneyManager.Instance.AddMoney(LevelManager.Instance.currentMoney);

        UIManager.Instance.successPanel.gameObject.SetActive(false);

        int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
        SceneTransitionManager.Instance.LoadSceneByIndex(currentSceneIndex + 1);
    }
}