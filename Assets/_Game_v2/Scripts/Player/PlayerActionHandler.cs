using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerActionHandler : MonoBehaviour
{
    [Header("核心依赖")]
    [Tooltip("必须把你之前写的那个负责发高光射线的脚本拖进来")]
    private PlayerInteractor interactor;
    private Animator animator;

    [Header("玩家当前状态")]
    public AIBrain currentFollower = null;
    public ItemData currentHeldItem = null;
    public PCStation currentRepairingPC = null;

    [Header("手中物品显示")]
    public Transform root;
    public Vector3 offset;

    [Header("长按使用物品")]
    public float holdDuration = 1f; // 长按持续时间

    [Header("默认交互音效")]
    public AudioClip interactSound;       // 交互音效

    [Header("使用道具反馈")]
    public AudioClip useItemSound;
    public GameObject useItemVFX;
    public Transform targetPositon;

    [Header("交互按键")]
    public KeyCode interactKey = KeyCode.J;

    // 运行时显示的物品实体（从对象池拿出）
    private GameObject currentHeldVisual;

    private float holdTimer = 0f;

    private void Awake()
    {
        interactor = GetComponent<PlayerInteractor>();
        animator = GetComponent<Animator>();
    }

    private void Update()
    {
        if (UIManager.Instance != null && UIManager.Instance.isUIActive)
        {
            return;
        }

        // 专门监听 J 键
        if (Input.GetKeyDown(interactKey))
        {
            TryInteract();
        }
        if (Input.GetKey(interactKey))
        {
            holdTimer += Time.deltaTime;
            if (holdTimer >= holdDuration)
            {
                // 长按触发逻辑
                holdTimer = 0f; // 重置计时器
                if (currentHeldItem != null)
                {
                    UseItem();
                }
            }
        }
        else
        {
            holdTimer = 0f; // 松开按键时重置计时器
        }
    }

    /// <summary>
    /// 交互路由器：看人下菜碟
    /// 它的唯一职责就是判断面前是啥，然后把任务分发给具体的方法
    /// </summary>
    private void TryInteract()
    {
        if (interactor.currentTarget == null) return;

        // 尝试获取可交互对象
        IInteractable targetInteractable = interactor.currentTarget.GetComponent<IInteractable>();
        if (targetInteractable != null)
        {
            targetInteractable.OnInteract(this);

            // 播放交互音效
            if (targetInteractable.interactSound != null)
            {
                AudioManager.Instance.PlaySFX(targetInteractable.interactSound);
            }
            else
            {
                AudioManager.Instance.PlaySFX(interactSound);
            }
            return; // 交互成功，结束
        }

    }

    private void UseItem()
    {
        currentHeldItem.UseItem(gameObject);
        if (useItemSound != null)
        {
            AudioManager.Instance.PlaySFX(useItemSound);
        }
        if (useItemVFX != null && targetPositon != null)
        {
            GameObject vfx = PoolMgr.Instance.GetObj(useItemVFX);
            vfx.transform.position = targetPositon.transform.position;
            vfx.transform.SetParent(targetPositon.transform);
        }

        ChangeHeldItem(null); // 使用后清空手中物品
    }

    public void ChangeCustomer(AIBrain newCustomer)
    {
        currentFollower = newCustomer;
    }
    public void ChangeHeldItem(ItemData newItem)
    {
        if (animator != null)
        {
            animator.SetBool("isHolding", newItem != null);
        }
        currentHeldItem = newItem;
        UpdateItem();
    }

    private void UpdateItem()
    {
        // 回收已有的显示物体（若有）
        if (currentHeldVisual != null)
        {
            PoolMgr.Instance.PushObj(currentHeldVisual);
            currentHeldVisual = null;
        }

        // 没有物品则直接返回
        if (currentHeldItem == null) return;

        // 直接使用 ItemData 中声明的视觉 prefab
        GameObject prefab = currentHeldItem.itemPrefab;
        if (prefab == null)
        {
            Debug.LogWarning("[PlayerActionHandler] currentHeldItem.itemPrefab 为 null，无法显示物品模型。");
            return;
        }

        // 从对象池拿对象并设置父级与位置
        GameObject visual = PoolMgr.Instance.GetObj(prefab);
        if (visual == null)
        {
            Debug.LogWarning("[PlayerActionHandler] PoolMgr 返回了 null，无法显示物品模型。");
            return;
        }  
        
        visual.transform.localPosition = root.localPosition + offset;
        visual.transform.localRotation = Quaternion.identity;

        Transform parent = root != null ? root : this.transform;
        visual.transform.SetParent(parent, false);

        currentHeldVisual = visual;
    }

    private void OnDisable()
    {
        // 确保在禁用/切换场景时回收手持物体
        if (currentHeldVisual != null)
        {
            PoolMgr.Instance.PushObj(currentHeldVisual);
            currentHeldVisual = null;
        }
    }
}