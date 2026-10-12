using UnityEngine;

/// <summary>
/// 普通移动模式：按住奔跑键时奔跑并消耗体力。
/// 本组件只读取 PlayerController_v2 中的配置，并修改其中的 currentStamina。
/// 不负责体力条 UI，因此禁用本组件不会停止 PlayerController_v2 的 UI 更新。
/// </summary>
[RequireComponent(typeof(PlayerController_v2))]
public class NormalRunWalk : MonoBehaviour
{
    private PlayerController_v2 playerController;
    private PlayerKick playerKick;
    private Rigidbody rb;
    private Animator animator;

    private Vector3 moveInput;
    private Vector3 lastDir;
    private bool isRunning;
    private float staminaRegenTimer;

    private void Awake()
    {
        playerController = GetComponent<PlayerController_v2>();
        playerKick = GetComponent<PlayerKick>();
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();
    }

    private void Update()
    {
        if (playerController == null)
        {
            return;
        }

        // UI 打开时完全停止移动输入。
        if (IsUIActive())
        {
            moveInput = Vector3.zero;
            isRunning = false;
            UpdateAnimator(false, false);
            return;
        }

        // 踢击期间也读取方向输入，让 lastDir 能持续更新。
        // FixedUpdate 仍会阻止角色移动，只保留朝向旋转。
        ReadMovementInput();

        bool hasMovementInput = moveInput.sqrMagnitude > 0f;
        bool runKeyPressed = Input.GetKey(playerController.runKey);
        bool isKicking = IsKicking();

        // 踢击期间不能奔跑；但保留行走输入状态，以便 FixedUpdate 中维持原有动画表现。
        isRunning = !isKicking
            && hasMovementInput
            && runKeyPressed
            && playerController.currentStamina > 0f;

        UpdateAnimator(hasMovementInput, isRunning);
    }

    private void FixedUpdate()
    {
        if (playerController == null || rb == null)
        {
            return;
        }

        bool uiActive = IsUIActive();
        bool isKicking = IsKicking();
        bool movementBlocked = uiActive || isKicking;

        if (movementBlocked)
        {
            isRunning = false;
        }

        UpdateStamina(Time.fixedDeltaTime);

        if (movementBlocked)
        {
            // 踢击期间清除位移，但不跳过后面的 UpdateRotation()。
            rb.velocity = Vector3.zero;

            // UI 打开时停止全部移动动画；踢击时保留原有行走输入状态。
            UpdateAnimator(!uiActive && moveInput.sqrMagnitude > 0f, false);
        }
        else
        {
            float currentSpeed = isRunning
                ? playerController.runSpeed
                : playerController.moveSpeed;

            rb.velocity = moveInput * currentSpeed;
        }

        // 踢击蓄力期间 kickButtonUp 为 false，允许根据最新 lastDir 转向。
        UpdateRotation();
    }

    private void ReadMovementInput()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        moveInput = new Vector3(horizontal, 0f, vertical);

        // 防止斜向输入的合成速度超过直线移动速度。
        if (moveInput.magnitude > 1f)
        {
            moveInput.Normalize();
        }

        // 只在允许更新朝向时记录新的方向，保留踢球时的方向控制规则。
        if (moveInput != Vector3.zero && playerKick != null && !playerKick.kickButtonUp)
        {
            lastDir = moveInput;
        }
    }

    private void UpdateStamina(float deltaTime)
    {
        float maxStamina = Mathf.Max(0f, playerController.maxStamina);

        // 限制体力范围，避免外部效果把体力设置到负数或超过上限。
        playerController.currentStamina = Mathf.Clamp(
            playerController.currentStamina,
            0f,
            maxStamina);

        if (isRunning && playerController.currentStamina > 0f)
        {
            // 普通模式只在奔跑时消耗体力。
            playerController.currentStamina -= playerController.staminaDrainRate * deltaTime;
            staminaRegenTimer = 0f;

            if (playerController.currentStamina <= 0f)
            {
                playerController.currentStamina = 0f;
                isRunning = false;
                UpdateAnimator(moveInput.sqrMagnitude > 0f, false);
            }
        }
        else if (playerController.currentStamina < maxStamina)
        {
            // 停止消耗后先计时，达到延迟时间再开始恢复。
            staminaRegenTimer += deltaTime;

            if (staminaRegenTimer >= playerController.staminaRegenDelay)
            {
                playerController.currentStamina += playerController.staminaRegenRate * deltaTime;
                playerController.currentStamina = Mathf.Min(
                    playerController.currentStamina,
                    maxStamina);
            }
        }
        else
        {
            // 体力满格时清零计时器，下一次消耗后重新计算恢复延迟。
            staminaRegenTimer = 0f;
        }
    }

    private bool IsControlBlocked()
    {
        bool uiActive = UIManager.Instance != null && UIManager.Instance.isUIActive;
        bool isKicking = playerKick != null && playerKick.IsChargingOrKicking;

        return uiActive || isKicking;
    }

    private void UpdateRotation()
    {
        if (lastDir == Vector3.zero ||
            playerKick == null ||
            playerKick.kickButtonUp)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(lastDir);
        rb.MoveRotation(Quaternion.Slerp(
            rb.rotation,
            targetRotation,
            playerController.rotateSpeed * Time.fixedDeltaTime));
    }

    private void UpdateAnimator(bool isWalking, bool isRunning)
    {
        if (animator == null)
        {
            return;
        }

        animator.SetBool("isWalking", isWalking);
        animator.SetBool("isRunning", isRunning);
    }

    private void OnDisable()
    {
        // 禁用移动模式时停止残留速度；不操作 PlayerController_v2 或其 UI。
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
        }

        isRunning = false;
        UpdateAnimator(false, false);
    }

    private bool IsUIActive()
    {
        return UIManager.Instance != null && UIManager.Instance.isUIActive;
    }

    private bool IsKicking()
    {
        return playerKick != null && playerKick.IsChargingOrKicking;
    }
}