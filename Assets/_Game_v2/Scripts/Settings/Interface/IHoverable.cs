using UnityEngine;

public interface IHoverable
{
    // 当物体进入玩家视线（被交互射线命中）时调用
    void OnHoverEnter();

    // 当物体离开玩家视线（不再被命中）时调用
    void OnHoverExit();
}
