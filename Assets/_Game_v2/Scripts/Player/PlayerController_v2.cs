using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController_v2 : MonoBehaviour
{
    [Header("基础移动相关")]
    public float moveSpeed = 3f;
    public float rotateSpeed = 500f;
    public float runSpeed = 5f;

    [Header("奔跑按键设置")]
    public KeyCode runKey = KeyCode.Space;

    [Header("音效设置")]
    public AudioClip walkSound;       // 行走音效
    private AudioSource audioSource;

    private Rigidbody rb;
    private Animator animator;

    private Vector3 moveInput;//记录玩家输入的移动方向
    private Vector3 lastDir;//记录最后一次按键的移动方向

    private PlayerKick playerKick;

    // 新增：奔跑状态标记
    private bool isRunning = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;//防止模型因碰撞而旋转
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        animator = GetComponent<Animator>();
        audioSource = GetComponent<AudioSource>();

        playerKick = GetComponent<PlayerKick>();
    }
    private void Update()
    {
        if (UIManager.Instance != null && UIManager.Instance.isUIActive)
        {
            rb.velocity = Vector3.zero;
            if (animator != null)
            {
                animator.SetBool("isWalking", false);
                animator.SetBool("isRunning", false);
            }

            // 当UI激活时确保退出奔跑状态
            isRunning = false;
            return;
        }

        //先获取玩家输入
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        moveInput = new Vector3(horizontal, 0f, vertical);

        if (moveInput.magnitude > 1f)
        {
            moveInput.Normalize();//防止斜向移动时速度过快
        }
        if (moveInput != Vector3.zero && playerKick != null && !playerKick.kickButtonUp)
        {
            lastDir = moveInput;
        }

        // 奔跑逻辑：只有在有移动输入时按住左Shift才会进入奔跑
        bool shiftPressed = Input.GetKey(runKey);
        if (moveInput.magnitude > 0f && shiftPressed)
        {
            isRunning = true;
        }
        else
        {
            isRunning = false;
        }

        if (animator != null)
        {
            //更新动画参数
            animator.SetBool("isWalking", moveInput.magnitude > 0f);
            animator.SetBool("isRunning", isRunning);
        }

    }
    private void FixedUpdate()
    {
        if (playerKick != null && playerKick.IsChargingOrKicking)//如果玩家正在抬腿或踢击，则不允许移动
        {
            rb.velocity = Vector3.zero;

            // 踢击时确保退出奔跑状态
            if (animator != null)
                animator.SetBool("isRunning", false);

            isRunning = false;
        }
        else
        {
            // 根据当前是否奔跑选择速度
            float currentSpeed = isRunning ? runSpeed : moveSpeed;
            rb.velocity = moveInput * currentSpeed;
        }

        if (lastDir != Vector3.zero && playerKick != null && !playerKick.kickButtonUp)
        {
            //让玩家朝向移动方向
            Quaternion targetRotation = Quaternion.LookRotation(lastDir);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, rotateSpeed * Time.fixedDeltaTime));
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        AIUIController aIUIController = other.GetComponent<AIUIController>();
        if (aIUIController != null)
        {
            aIUIController.SetPlayerNear(true);
        }
    }
    private void OnTriggerExit(Collider other)
    {
        AIUIController aIUIController = other.GetComponent<AIUIController>();
        if (aIUIController != null)
        {
            aIUIController.SetPlayerNear(false);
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
