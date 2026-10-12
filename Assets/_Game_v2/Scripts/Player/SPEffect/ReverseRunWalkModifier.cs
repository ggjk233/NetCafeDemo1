using UnityEngine;

/// <summary>
/// 反转移动模式：默认奔跑，按住奔跑键时改为走路。
/// 走路会消耗体力；不走路时（包括奔跑或停下）等待延迟后恢复体力。
///
/// 本组件与 PlayerStaminaController 都会控制 Rigidbody 和 Animator。
/// 使用反转模式时必须确保普通移动模式没有同时运行。
/// </summary>
[RequireComponent(typeof(PlayerController_v2))]
public class ReverseRunWalkModifier : MonoBehaviour
{
    private PlayerController_v2 playerController;
    private PlayerKick playerKick;
    private Rigidbody rb;
    private Animator animator;

    private Vector3 moveInput;
    private Vector3 lastDir;
    private bool isWalking;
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

        if (IsControlBlocked())
        {
            // UI 打开或踢球时不接受移动输入。
            moveInput = Vector3.zero;
            isWalking = false;
            isRunning = false;
            UpdateAnimator(false, false);
            return;
        }

        ReadMovementInput();

        bool hasMovementInput = moveInput.sqrMagnitude > 0f;
        bool runKeyPressed = Input.GetKey(playerController.runKey);
        bool hasStamina = playerController.currentStamina > 0f;

        // 按住奔跑键且有体力时走路；体力耗尽后，即使继续按键也改为奔跑。
        isWalking = hasMovementInput && runKeyPressed && hasStamina;
        isRunning = hasMovementInput && (!runKeyPressed || !hasStamina);

        UpdateAnimator(isWalking, isRunning);
    }

    private void FixedUpdate()
    {
        if (playerController == null || rb == null)
        {
            return;
        }

        bool controlBlocked = IsControlBlocked();
        if (controlBlocked)
        {
            isWalking = false;
            isRunning = false;
        }

        UpdateStamina(Time.fixedDeltaTime);

        if (controlBlocked)
        {
            rb.velocity = Vector3.zero;
            UpdateAnimator(false, false);
        }
        else
        {
            float currentSpeed = isWalking
                ? playerController.moveSpeed
                : playerController.runSpeed;

            rb.velocity = moveInput * currentSpeed;
        }

        UpdateRotation();
    }

    private void ReadMovementInput()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        moveInput = new Vector3(horizontal, 0f, vertical);

        // 斜向移动时归一化，避免获得额外速度。
        if (moveInput.magnitude > 1f)
        {
            moveInput.Normalize();
        }

        if (moveInput != Vector3.zero && playerKick != null && !playerKick.kickButtonUp)
        {
            lastDir = moveInput;
        }
    }

    private void UpdateStamina(float deltaTime)
    {
        float maxStamina = Mathf.Max(0f, playerController.maxStamina);

        playerController.currentStamina = Mathf.Clamp(
            playerController.currentStamina,
            0f,
            maxStamina);

        if (isWalking && playerController.currentStamina > 0f)
        {
            // 反转模式只在走路时消耗体力。
            playerController.currentStamina -= playerController.staminaDrainRate * deltaTime;
            staminaRegenTimer = 0f;

            if (playerController.currentStamina <= 0f)
            {
                playerController.currentStamina = 0f;

                // 体力耗尽时立即结束走路状态，不必等到下一帧读取按键。
                isWalking = false;
                isRunning = moveInput.sqrMagnitude > 0f;
                UpdateAnimator(moveInput.sqrMagnitude > 0f, isRunning);
            }
        }
        else if (playerController.currentStamina < maxStamina)
        {
            // 奔跑不消耗体力，因此会进入此分支；等待延迟后恢复体力。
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

    private void UpdateAnimator(bool walking, bool running)
    {
        if (animator == null)
        {
            return;
        }

        animator.SetBool("isWalking", walking);
        animator.SetBool("isRunning", running);
    }

    private void OnDisable()
    {
        // 停用反转模式时清除它留下的速度，但不触碰体力条 UI。
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
        }

        isWalking = false;
        isRunning = false;
        UpdateAnimator(false, false);
    }
}