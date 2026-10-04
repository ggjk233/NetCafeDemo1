using UnityEngine;
using DG.Tweening;

public class DoorController : MonoBehaviour
{
    [Header("门动画设置")]
    public float openAngle = 100f;          // 开门的角度（如果是反向开门，可以设为 -90）
    public float animDuration = 0.5f;      // 开/关门所需的时间
    public Ease doorEase = Ease.OutBack;   // 动画缓动（OutQuad 比较平滑自然）

    private bool isOpen = false;           // 记录当前门的状态
    private Vector3 closedRotation;        // 记录门关着时的初始角度（基准角度）

    void Start()
    {
        // 游戏开始时，记录门当前的旋转角度，作为“关门”状态的绝对参考值
        closedRotation = transform.localEulerAngles;

        LevelManager.OnOperatingStarted += OpenDoorOnly; // 订阅事件：当游戏进入运营阶段时，开门
    }

    /// <summary>
    /// 开关门切换方法（推荐使用这个，调用一次开，再调用一次关）
    /// </summary>
    public void ToggleDoor()
    {
        // 核心细节：在播放新动画前，杀掉这个物体上正在播放的旋转动画。
        // 防止玩家在门还没开完时疯狂点击，导致动画错乱打架
        transform.DOKill();

        if (!isOpen)
        {
            // 开门：在关门基准角度的 Y 轴上加上目标角度
            Vector3 targetRot = closedRotation + new Vector3(0, openAngle, 0);
            transform.DOLocalRotate(targetRot, animDuration).SetEase(doorEase);
        }
        else
        {
            // 关门：回到记录好的初始绝对角度
            transform.DOLocalRotate(closedRotation, animDuration).SetEase(doorEase);
        }

        isOpen = !isOpen; // 翻转状态
    }

    /// <summary>
    /// 单纯的开门方法（如果你不需要它关上，只需它开一次）
    /// </summary>
    public void OpenDoorOnly()
    {
        if (isOpen) return; // 如果已经开了，就什么都不做

        transform.DOKill();
        Vector3 targetRot = closedRotation + new Vector3(0, openAngle, 0);
        transform.DOLocalRotate(targetRot, animDuration).SetEase(doorEase);
        isOpen = true;
    }
}