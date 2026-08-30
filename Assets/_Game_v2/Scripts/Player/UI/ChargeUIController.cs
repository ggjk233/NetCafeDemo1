using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ChargeUIController : MonoBehaviour
{
    [Header("核心引用")]
    public GameObject chargeBarPrefab;  // 蓄力条预制体
    public Transform canvasTransform;   // UI画布
    public string fillImageName = "PowerCube"; // 填充图片的名字（在预制体里找这个名字的子物体）

    private PlayerKick playerKick;       // 盯着那个正在踢人的脚本
    private PlayerCombat playerCombat;  // 读取蓄力阶段参数的脚本

    private GameObject uiInstance;  // 实例化的 UI 对象
    private Image fillImage;         // 蓄力条填充图片
    private bool isShowing = false;

    [Header("满级时视觉特效")]
    [Tooltip("蓄力满级时，乱闪的范围（像素）")]
    public float shakeIntensity = 10f;
    [Tooltip("多久闪现一次（秒）。越小闪得越疯狂，体现卡通感")]
    public float shakeInterval = 0.05f;

    // 专门用来控制 UI 位置的组件和记忆参数
    private RectTransform uiRectTransform;
    private Vector2 originalAnchoredPos;
    private bool isShaking = false;
    private float shakeTimer = 0f;

    private void Awake()
    {
        playerKick = GetComponent<PlayerKick>();
        playerCombat = GetComponent<PlayerCombat>();
    }

    private void Start()
    {
        // 游戏开始时，静悄悄地生成 UI 并藏起来
        uiInstance = Instantiate(chargeBarPrefab, canvasTransform);

        uiRectTransform = uiInstance.GetComponent<RectTransform>();
        if (uiRectTransform != null)// 记录原始位置，以便后续抖动时恢复
        {
            originalAnchoredPos = uiRectTransform.anchoredPosition;
        }

        // 自动在生成的预制体里寻找那个叫 "ChargeBar_Fill" 的子物体（名字要和你的保持一致！）
        Transform fillTransform = uiInstance.transform.Find(fillImageName);
        if (fillTransform != null)
        {
            fillImage = fillTransform.GetComponent<Image>();
        }
        else
        {
            Debug.LogError("没有在预制体里找到名为 'ChargeBar_Fill' 的物体！请检查拼写。");
        }

        uiInstance.SetActive(false);
    }

    private void Update()
    {
        // 核心围观逻辑：盯着 PlayerKick 看
        if (playerKick != null && playerKick.IsChargingOrKicking)
        {
            float currentChargeTime = playerKick.GetChargeTime();

            // 【核心修改】：如果连第一个阶段的时间（比如0.2秒）都没达到，强制隐藏UI
            if (playerCombat.chargeStages.Count > 0 && currentChargeTime < playerCombat.chargeStages[0].timeThreshold)
            {
                if (isShowing)
                {
                    uiInstance.SetActive(false);
                    isShowing = false;
                }
                return; // 直接退出，不往下刷新UI了
            }

            // 达到第一阶段了，显示UI
            if (!isShowing)
            {
                uiInstance.SetActive(true);
                isShowing = true;
            }

            // 刷新 UI
            UpdateUIFill(currentChargeTime);
        }
        else
        {
            // 玩家松手了，或者踢完了，或者压根就没在蓄力状态，隐藏UI
            if (isShowing)
            {
                uiInstance.SetActive(false);
                isShowing = false;
                // 重置UI表现
                if (fillImage != null) fillImage.fillAmount = 0f;

                // 收起 UI 时，必须强行把它掰回原位！
                // 否则下次再按 K 键时，UI 可能会从上次闪现偏移的地方出现。
                if (isShaking && uiRectTransform != null)
                {
                    isShaking = false;
                    uiRectTransform.anchoredPosition = originalAnchoredPos;
                }
            }
        }
    }

    // 核心匹配算法
    private void UpdateUIFill(float currentChargeTime)
    {
        if (fillImage == null || playerCombat.chargeStages.Count == 0) return;

        float targetFill = 0f;

        // 遍历你配置的所有阶段
        foreach (ChargeStage stage in playerCombat.chargeStages)
        {
            // 只要当前时间 大于等于 你设定的门槛，就采纳这个阶段的 Fill Amount
            if (currentChargeTime >= stage.timeThreshold)
            {
                targetFill = stage.fillAmount;
            }
        }

        fillImage.fillAmount = targetFill;

        // 获取最后一个阶段（最高级）的门槛时间
        float maxStageTime = playerCombat.chargeStages[playerCombat.chargeStages.Count - 1].timeThreshold;

        UIShaking(currentChargeTime, maxStageTime);
    }

    private void UIShaking(float currentChargeTime, float maxStageTime)// 这个方法专门处理满级时的抖动效果
    {
        if (currentChargeTime >= maxStageTime)
        {
            isShaking = true;
            shakeTimer += Time.deltaTime;

            // 计时器触发：时间到了，瞬间换一个随机位置！
            if (shakeTimer >= shakeInterval && uiRectTransform != null)
            {
                shakeTimer = 0f;
                // 随机出一个小范围的偏移量
                Vector2 randomOffset = new Vector2(
                    Random.Range(-shakeIntensity, shakeIntensity),
                    Random.Range(-shakeIntensity, shakeIntensity)
                );
                // 基于死死记住的初始原点，加上偏移量，直接瞬间覆盖坐标
                uiRectTransform.anchoredPosition = originalAnchoredPos + randomOffset;
            }
        }
        else
        {
            // 如果还不到满级，确保它安安静静待在原位
            if (isShaking && uiRectTransform != null)
            {
                isShaking = false;
                uiRectTransform.anchoredPosition = originalAnchoredPos;
            }
        }
    }
}