using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using System;

public class MapBuilder : MonoBehaviour
{
    [Header("动画间隔时间设置")]
    public float floorInterval = 0.03f;     // 地板依次下落的间隔
    public float wallInterval = 0.05f;      // 墙壁依次下落的间隔
    public float furnitureInterval = 0.08f; // 家具依次下落的间隔

    [Header("动画基础设置")]
    public float dropHeight = 20f;          // 初始升空高度
    public float animDuration = 1f;         // 动画持续时间

    public static Action OnBuildComplete; // 动画完成的事件

    // 用一个内部类来打包记录每个物体的最终目标状态
    private class BuildItem
    {
        public Transform trans;
        public Vector3 origPos;
        public Quaternion origRot;
        public Vector3 origScale;
    }

    private List<BuildItem> floors = new List<BuildItem>();
    private List<BuildItem> walls = new List<BuildItem>();
    private List<BuildItem> furnitures = new List<BuildItem>();

    void Start()
    {
        CollectAndInitialize();
        StartBuildAnimation();
    }

    // 1. 收集物体并设置初始起跳状态
    void CollectAndInitialize()
    {
        // 获取当前物体及往下所有层级的所有 Transform
        Transform[] allChildren = GetComponentsInChildren<Transform>(true);

        // 遍历父物体下的所有一级子物体（如果有多层嵌套，可以根据需求改写）
        foreach (Transform child in allChildren)
        {
            // 排除父物体自己，避免误判
            if (child == transform) continue;

            // 筛选带有特定Tag的物体
            if (child.CompareTag("Floor") || child.CompareTag("Wall") || child.CompareTag("Furniture"))
            {
                BuildItem item = new BuildItem
                {
                    trans = child,
                    origPos = child.localPosition,
                    origRot = child.localRotation,
                    origScale = child.localScale
                };

                // 根据类型分发到不同List，并重置它们的初始位置
                if (child.CompareTag("Floor"))
                {
                    floors.Add(item);
                    SetInitialState(item, true); // 需要缩放和旋转
                }
                else if (child.CompareTag("Wall"))
                {
                    walls.Add(item);
                    SetInitialState(item, false); // 墙壁仅需要提升高度
                }
                else if (child.CompareTag("Furniture"))
                {
                    furnitures.Add(item);
                    SetInitialState(item, true); // 需要缩放和旋转
                }
            }
        }
    }

    // 设置初始状态：移到天上，按需缩放为0、加旋转
    void SetInitialState(BuildItem item, bool applyScaleAndRot)
    {
        item.trans.localPosition += Vector3.up * dropHeight;
        
        if (applyScaleAndRot)
        {
            item.trans.localScale = Vector3.zero;
        }
    }

    // 洗牌算法 (Fisher-Yates)
    void ShuffleList(List<BuildItem> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int randomIndex = UnityEngine.Random.Range(i, list.Count);
            BuildItem temp = list[i];
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }

    // 3. 执行动画分发
    void StartBuildAnimation()
    {
        // 分别打乱三个List
        ShuffleList(floors);
        ShuffleList(walls);
        ShuffleList(furnitures);

        float maxAnimTime = 0f; // 核心：记录整个演出需要的最长时间

        // -- 墙壁动画 --
        for (int i = 0; i < walls.Count; i++)
        {
            float delay = i * wallInterval;
            walls[i].trans.DOLocalMove(walls[i].origPos, animDuration).SetDelay(delay).SetEase(Ease.OutQuad);

            // 更新最大时间
            float endTime = delay + animDuration;
            if (endTime > maxAnimTime) maxAnimTime = endTime;
        }

        // -- 地板动画 --
        for (int i = 0; i < floors.Count; i++)
        {
            float delay = i * floorInterval;
            PlayComplexAnimation(floors[i], delay);

            float endTime = delay + animDuration;
            if (endTime > maxAnimTime) maxAnimTime = endTime;
        }

        // -- 家具动画 --
        float furnitureStartTime = floors.Count * floorInterval;
        for (int i = 0; i < furnitures.Count; i++)
        {
            float delay = furnitureStartTime + (i * furnitureInterval);
            PlayComplexAnimation(furnitures[i], delay);

            float endTime = delay + animDuration;
            if (endTime > maxAnimTime) maxAnimTime = endTime;
        }

        // 重点来了！使用 DoTween 的 DelayedCall，在最大时间结束后触发
        DOVirtual.DelayedCall(maxAnimTime, () =>
        {
            Debug.Log("建造动画全部播放完毕！");
            // 通知外部系统
            OnBuildComplete?.Invoke();
        });
    }

    // 封装地板和家具的复合动画（下落回弹 + 缩放 + 旋转）
    void PlayComplexAnimation(BuildItem item, float delay)
    {
        // 下落：带有惯性回弹 (Ease.OutBack)
        item.trans.DOLocalMove(item.origPos, animDuration)
            .SetDelay(delay)
            .SetEase(Ease.OutBack, 0.099f);

        // 缩放：先快后慢 (Ease.OutQuad)
        item.trans.DOScale(item.origScale, animDuration)
            .SetDelay(delay)
            .SetEase(Ease.OutQuad);

        //// 使用 SetRelative(true) 让它基于当前正确的角度，相对地再转一整圈 (360度)
        //item.trans.DOLocalRotate(new Vector3(0, 360f, 0), animDuration, RotateMode.FastBeyond360)
        //    .SetRelative(true) // 核心魔法：相对旋转
        //    .SetDelay(delay)
        //    .SetEase(Ease.OutQuad);
    }
}