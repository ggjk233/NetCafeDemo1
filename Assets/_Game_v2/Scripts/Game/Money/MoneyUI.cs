using UnityEngine;
using UnityEngine.UI; // 如果用 TextMeshPro，换成 using TMPro;

public class MoneyUI : MonoBehaviour
{
    [SerializeField] private Text moneyText; // 或者 TextMeshProUGUI

    private void OnEnable()
    {
        // 监听金钱变动
        MoneyManager.OnMoneyChanged += UpdateMoneyDisplay;

        // 如果管理器已初始化，立刻刷新一次当前数值
        if (MoneyManager.Instance != null)
        {
            UpdateMoneyDisplay(MoneyManager.Instance.CurrentMoney);
        }
    }

    private void OnDisable()
    {
        // 界面销毁或隐藏时取消监听，避免内存泄漏和空引用异常
        MoneyManager.OnMoneyChanged -= UpdateMoneyDisplay;
    }

    private void UpdateMoneyDisplay(int newAmount)
    {
        if (moneyText != null)
        {
            moneyText.text = newAmount.ToString();
        }
    }
}