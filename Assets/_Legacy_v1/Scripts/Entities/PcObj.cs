using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PcObj : MonoBehaviour
{
    public bool occupied = false;//这个格子是否被占用

    private Outline outline;//电脑的轮廓组件，用于高亮显示

    [Header("呼吸灯设置")]
    public float minWidth = 2f;    // 轮廓最小宽度
    public float maxWidth = 6f;    // 轮廓最大宽度
    public float breathSpeed = 3f; // 呼吸闪烁速度

    private bool lookedByPlayer = false;//是否被玩家看着

    private void Awake()
    {
        outline = GetComponent<Outline>();
        outline.enabled = false;//默认不显示轮廓

        outline.OutlineWidth = minWidth;
    }
    private void Start()
    {
        PlayerController.onGuidingStateChanged += HandleHighLight;//订阅玩家引导状态改变的事件
        PlayerController.onPlayerActOver += LookedByPlayer;//订阅玩家动作完成的事件，用于判断是否被玩家看着了
    }

    private void OnDestroy()
    {
        PlayerController.onGuidingStateChanged -= HandleHighLight;//取消订阅玩家引导状态改变的事件
        PlayerController.onPlayerActOver -= LookedByPlayer;//取消订阅玩家动作完成的事件
    }

    private void HandleHighLight(bool isGuiding)
    {
        outline.enabled = isGuiding && !occupied;
        if (isGuiding) StartCoroutine(LightBreath());
        else StopCoroutine(LightBreath());
    }

    private void LookedByPlayer(Vector2Int playerPos, Vector2Int playerDir)
    {
        if (!outline.enabled) return;//如果轮廓没有启用，就不需要判断是否被看着了

        Vector2Int playerTargetPos = new Vector2Int(
            Mathf.RoundToInt(transform.position.x + transform.forward.x),
            Mathf.RoundToInt(transform.position.z + transform.forward.z));//电脑前方的格子坐标
        if (playerTargetPos == playerPos)
        {
            if(playerDir + new Vector2Int(Mathf.RoundToInt(transform.forward.x), Mathf.RoundToInt(transform.forward.z)) == Vector2Int.zero)
            {
                lookedByPlayer = true;
            }
            else
            {
                lookedByPlayer = false;
            }
        }
        else
        {
            lookedByPlayer = false;
        }
    }

    private IEnumerator LightBreath()
    {
        while (true)
        {
            if (lookedByPlayer)
            {
                outline.OutlineWidth = maxWidth + 1;//如果被玩家看着了，就直接把轮廓宽度设置为最大值，模拟被注视的效果
            }
            else
            {
                float pingpong = Mathf.PingPong(breathSpeed * Time.time, maxWidth - minWidth);
                outline.OutlineWidth = minWidth + pingpong;
            }

            yield return null;
        }
    }
}