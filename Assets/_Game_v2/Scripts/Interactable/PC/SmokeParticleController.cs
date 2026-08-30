using System.Collections;
using UnityEngine;

/// <summary>
/// 挂载在烟雾/火焰等粒子效果根节点上的控制器
/// 提供干净的开启(Play)与关闭(Stop)接口，支持平滑消散后自动回收/失活
/// </summary>
public class SmokeParticleController : MonoBehaviour
{
    [Header("配置选项")]
    [Tooltip("如果是通过对象池 Instaniate 出来的，勾选此项可以在生成时自动开启")]
    [SerializeField] private bool autoPlayOnEnable = false;

    private ParticleSystem[] allParticleSystems;
    private Coroutine recycleCoroutine;

    private void Awake()
    {
        InitParticleSystems();
    }

    private void OnEnable()
    {
        if (autoPlayOnEnable)
        {
            //PlayEffect();
        }
    }

    private void OnDisable()
    {
        // 确保失活时清理正在运行的协程，防止逻辑冲突
        if (recycleCoroutine != null)
        {
            StopCoroutine(recycleCoroutine);
            recycleCoroutine = null;
        }
    }

    /// <summary>
    /// 初始化并搜集当前物体及所有子物体中的 ParticleSystem 组件
    /// </summary>
    private void InitParticleSystems()
    {
        allParticleSystems = GetComponentsInChildren<ParticleSystem>(true);
    }

    /// <summary>
    /// 外部调用的【开启】接口：激活物体并持续播放粒子
    /// </summary>
    public void PlayEffect()
    {
        // 1. 如果正在进行“关烟回收”的协程，立刻中断
        if (recycleCoroutine != null)
        {
            StopCoroutine(recycleCoroutine);
            recycleCoroutine = null;
        }

        // 2. 关键点：首先确保 GameObject 被激活（否则 Play 无效）
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        // 3. 防御性检查组件列表
        if (allParticleSystems == null || allParticleSystems.Length == 0)
        {
            InitParticleSystems();
        }

        // 4. 依次恢复发射并播放
        foreach (var ps in allParticleSystems)
        {
            if (!ps) continue;

            // 重新打开发射开关
            var emission = ps.emission;
            emission.enabled = true;

            // 播放粒子
            ps.Play(false);
        }
    }

    /// <summary>
    /// 外部调用的【关闭】接口：断绝新粒子生成，待空中存量粒子消失后自动失活/回收
    /// </summary>
    public void StopEffect()
    {
        // 如果物体本身就没激活，不需要做平滑停止逻辑
        if (!gameObject.activeInHierarchy) return;

        // 防止重复触发关闭协程
        if (recycleCoroutine != null) return;

        // 1. 停止所有子粒子的源头发射
        if (allParticleSystems != null)
        {
            foreach (var ps in allParticleSystems)
            {
                if (!ps) continue;

                // StopEmitting: 关掉源头，保留现有粒子自然消散
                ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        // 2. 开启等待协程，等烟雾全飘完后再隐藏/回收
        recycleCoroutine = StartCoroutine(WaitAndDisableRoutine());
    }

    /// <summary>
    /// 等待所有存量粒子消散完毕后，再将 GameObject 失活（或归还对象池）
    /// </summary>
    private IEnumerator WaitAndDisableRoutine()
    {
        // 等待一帧，让 StopEmitting 标记彻底生效
        yield return null;

        // 轮询判断是否还有存活烟雾
        while (IsAnyParticleAlive())
        {
            yield return new WaitForSeconds(0.1f);
        }

        // 3. 所有烟雾消失完毕，彻底收尾
        recycleCoroutine = null;
        OnEffectFinished();
    }

    /// <summary>
    /// 检查是否有任何粒子还在空中存活
    /// </summary>
    private bool IsAnyParticleAlive()
    {
        if (allParticleSystems == null) return false;

        foreach (var ps in allParticleSystems)
        {
            if (ps && ps.IsAlive(false))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// 粒子完全消散后的回收/失活行为
    /// </summary>
    private void OnEffectFinished()
    {
        // 如果你需要用你的 PoolMgr 回收，在这写：
        // PoolMgr.Instance.PushObj(gameObject);

        // 如果你的 PoolMgr 是监听 activeSelf = false 的，直接失活即可：
        gameObject.SetActive(false);
    }
}