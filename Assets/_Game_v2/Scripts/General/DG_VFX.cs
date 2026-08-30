using UnityEngine;
using DG.Tweening;

public static class DG_VFX
{
    /// <summary>
    /// 通用淡出并失活/销毁方法（支持单材质与多子物体材质）
    /// </summary>
    /// <param name="target">要淡出的目标 GameObject</param>
    /// <param name="delay">延迟几秒后开始淡出</param>
    /// <param name="duration">淡出动画持续时间</param>
    /// <param name="destroyOnComplete">淡出完成后是直接 Destroy 销毁 (true)，还是 SetActive(false) 失活 (false)</param>
    public static void DoFadeAndDisable(this GameObject target, float delay = 2f, float duration = 1.5f, bool destroyOnComplete = false)
    {
        if (target == null) return;

        // 1. 获取该物体及其所有子物体身上的所有 Renderer 组件（兼容复杂 3D 模型）
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
        {
            Debug.LogWarning($"[DOTweenUtils] 物体 {target.name} 上没有找到任何 Renderer 组件！");
            return;
        }

        // 2. 停止该物体身上可能正在运行的旧 DOTween 动画
        target.transform.DOKill();

        Sequence seq = DOTween.Sequence();

        // 3. 遍历所有的材质球，同步播放 DOFade
        foreach (Renderer rend in renderers)
        {
            // 考虑一个 Renderer 可能挂载了多个 Material (Materials 数组)
            foreach (Material mat in rend.materials)
            {
                // 只有包含 Alpha 通道（如 _Color 或 _BaseColor）的材质才能淡出
                if (mat.HasProperty("_Color") || mat.HasProperty("_BaseColor"))
                {
                    // 把每个材质球的 DOFade 动画用 Join 拼在一起，让他们同步淡出
                    seq.Join(mat.DOFade(0f, duration));
                }
            }
        }

        // 4. 设置延迟与播放完毕的回调
        seq.SetDelay(delay)
           .OnComplete(() =>
           {
               if (destroyOnComplete)
               {
                   Object.Destroy(target);
               }
               else
               {
                   target.SetActive(false);
               }
           });
    }
}