using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerInteractor : MonoBehaviour
{
    [Header("交互范围设置")]
    public float interactRadius = 0.25f;
    public float interactDistance = 1f;
    [Header("交互层级设置")]
    public LayerMask interactLayer;
    [Header("当前交互目标")]
    public Transform currentTarget;

    private Outline currentOutline;//当前高亮的物体

    // 新增：记录当前处于“被注视”状态的可注视对象（接口）
    private IHoverable currentHoverable;
    private TrashcanInteract trashcanInteract;

    private void Update()
    {
        bool hit = Physics.SphereCast(
            transform.position,
            interactRadius,
            transform.forward,
            out RaycastHit hitInfo,
            interactDistance,
            interactLayer);

        if (hit)
        {
            currentTarget = hitInfo.transform;//把射线击中的物体记下来，方便之后进行交互

            // 处理 Outline（兼容子碰撞体命中）
            Outline hitOutline = hitInfo.collider.GetComponentInParent<Outline>();
            if (hitOutline != null)
            {
                if (hitOutline != currentOutline)//说明此时玩家看向了新目标
                {
                    trashcanInteract = hitInfo.transform.GetComponent<TrashcanInteract>();
                    //把旧目标的高光关掉（前提是真的有旧目标）
                    if (currentOutline != null)
                    {
                        currentOutline.enabled = false;
                    }

                    hitOutline.enabled = true;//把新目标亮起

                    currentOutline = hitOutline;//把新目标记起来，方便之后进行比较

                    trashcanInteract?.OnHoverEnter();
                }
                //如果 hitOutline == currentOutline，说明玩家还在看着他，啥都不用做，让他继续亮着
            }
        }
        else
        {
            // 没有命中时，清理高亮与 Hover 状态
            if (currentOutline != null)
            {
                currentOutline.enabled = false;//如果当前有高亮物体，把它关掉
                trashcanInteract?.OnHoverExit();
            }
            currentOutline = null;//把当前高亮物体清空
            currentTarget = null;//把当前交互目标清空
        }
    }
}
