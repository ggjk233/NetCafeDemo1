using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class PlayerController_v2 : MonoBehaviour
{
    [Header("基础移动参数")]
    [Tooltip("普通行走和反转效果中的走路速度。")]
    public float moveSpeed = 3f;

    [Tooltip("角色转向速度。")]
    public float rotateSpeed = 500f;

    [Tooltip("普通奔跑和反转效果中的奔跑速度。")]
    public float runSpeed = 5f;

    [Header("奔跑按键设置")]
    [Tooltip("普通模式下按住此键奔跑；反转模式下按住此键走路。")]
    public KeyCode runKey = KeyCode.Space;

    [Header("体力条 UI 设置")]
    [Tooltip("体力条 UI 根对象。")]
    public GameObject staminaBar;

    [Tooltip("体力条相对屏幕中间的左右偏移量。")]
    public float staminaBarHorizontalOffset = 100f;

    [Tooltip("体力条左右切换位置时的动画时长。")]
    public float staminaBarMoveDuration = 0.35f;

    [Header("体力参数")]
    [Tooltip("当前体力。移动脚本会修改此值，当前脚本只读取它来更新 UI。")]
    public float currentStamina;

    [Tooltip("体力上限。")]
    public float maxStamina = 100f;

    [Tooltip("消耗体力的移动状态下，每秒消耗的体力。")]
    public float staminaDrainRate = 20f;

    [Tooltip("不处于消耗体力的移动状态时，每秒恢复的体力。")]
    public float staminaRegenRate = 15f;

    [Tooltip("停止消耗体力后，开始恢复前的等待时间。")]
    public float staminaRegenDelay = 2f;

    [Header("音效设置")]
    public AudioClip walkSound; // 行走音效

    private AudioSource audioSource;
    private Image staminaImage;
    private RectTransform staminaBarRectTransform;

    // 记录体力条在 Canvas 中的初始位置，左右偏移都以此为基准。
    private Vector2 staminaBarStartPosition;

    // 保存当前体力条位置动画，切换方向时先停止旧动画。
    private Tween staminaBarMoveTween;

    // -1 表示玩家朝左、体力条在右侧；1 表示玩家朝右、体力条在左侧。
    private int staminaBarHorizontalDirection = -1;

    // 供其他玩家效果使用的 Tween 集合，保留原有字段。
    public Dictionary<ItemEffect, Tween> activeEffects = new Dictionary<ItemEffect, Tween>();

    private void Awake()
    {

        audioSource = GetComponent<AudioSource>();

        // 体力值由公共参数脚本初始化。移动脚本之后只负责增减该值。
        currentStamina = Mathf.Max(0f, maxStamina);

        if (staminaBar == null)
        {
            return;
        }

        staminaBarRectTransform = staminaBar.GetComponent<RectTransform>();
        if (staminaBarRectTransform != null)
        {
            staminaBarStartPosition = staminaBarRectTransform.anchoredPosition;

            // 初始放在一侧，而不是屏幕中间。
            staminaBarRectTransform.anchoredPosition =
                staminaBarStartPosition + Vector2.right * staminaBarHorizontalOffset;
        }

        // 即使 Image 自身被禁用，也尝试从子层级中找到它。
        staminaImage = staminaBar.GetComponentInChildren<Image>(true);

        UpdateStaminaBarUI();
    }

    private void Update()
    {
        // 这里读取水平输入仅用于体力条视差，不参与玩家移动控制。
        // 水平输入为零时 UpdateStaminaBarPosition 会保持体力条在当前一侧。
        bool uiActive = UIManager.Instance != null && UIManager.Instance.isUIActive;
        if (!uiActive)
        {
            float horizontal = Input.GetAxisRaw("Horizontal");
            int horizontalDirection = horizontal < 0f ? -1 : horizontal > 0f ? 1 : 0;
            UpdateStaminaBarPosition(horizontalDirection);
        }

        // 移动脚本只改 currentStamina；这里负责将体力值呈现在 UI 上。
        UpdateStaminaBarUI();
    }

    private void UpdateStaminaBarUI()
    {
        float safeMaxStamina = Mathf.Max(0f, maxStamina);
        float normalizedStamina = safeMaxStamina > 0f
            ? Mathf.Clamp01(currentStamina / safeMaxStamina)
            : 0f;

        if (staminaImage != null)
        {
            staminaImage.fillAmount = normalizedStamina;
        }

        if (staminaBar != null)
        {
            // 满体力时隐藏；只要低于上限（消耗中或恢复中）就显示。
            staminaBar.SetActive(currentStamina < safeMaxStamina);
        }
    }

    private void UpdateStaminaBarPosition(int horizontalDirection)
    {
        if (staminaBarRectTransform == null ||
            horizontalDirection == 0 ||
            staminaBarHorizontalDirection == horizontalDirection)
        {
            return;
        }

        staminaBarHorizontalDirection = horizontalDirection;

        // 玩家朝左时体力条向右；玩家朝右时体力条向左。
        Vector2 targetPosition = staminaBarStartPosition;
        targetPosition.x -= horizontalDirection * staminaBarHorizontalOffset;

        staminaBarMoveTween?.Kill();
        staminaBarMoveTween = staminaBarRectTransform
            .DOAnchorPos(targetPosition, staminaBarMoveDuration)
            .SetEase(Ease.OutCubic);
    }

    private void OnDestroy()
    {
        staminaBarMoveTween?.Kill();
    }

    private void OnTriggerEnter(Collider other)
    {
        AIUIController aiUIController = other.GetComponent<AIUIController>();
        if (aiUIController != null)
        {
            aiUIController.SetPlayerNear(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        AIUIController aiUIController = other.GetComponent<AIUIController>();
        if (aiUIController != null)
        {
            aiUIController.SetPlayerNear(false);
        }
    }

    public void PlayWalkSound()
    {
        if (walkSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(walkSound);
        }
    }
}
