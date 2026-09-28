using System.Collections;
using UnityEngine;

public class AutoDestroy : MonoBehaviour
{
    [Tooltip("存活时长（秒），到时回收或销毁")]
    public float lifeTime = 1f;

    [Tooltip("是否返回对象池（若为 false 则直接 Destroy）")]
    public bool usePool = true;

    [Tooltip("是否始终面向摄像机（广告牌效果）")]
    public bool isBillboard = true; // 是否始终面向摄像机（广告牌效果）

    private Camera mainCamera;
    private Coroutine destroyCoroutine;

    private void OnEnable()
    {
        // 缓存主摄像机（可能在运行时变化，若为 null 会在 Update 中再次尝试）
        mainCamera = Camera.main;
        // 启动回收协程
        destroyCoroutine = StartCoroutine(DestroySelf());
    }

    private void OnDisable()
    {
        // 停止协程以避免多次回收冲突
        if (destroyCoroutine != null)
        {
            StopCoroutine(destroyCoroutine);
            destroyCoroutine = null;
        }
    }

    private void LateUpdate()
    {
        if (!isBillboard) return;

        // 保证物体始终朝向摄像机（广告牌效果）
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null) return;
        }

        transform.rotation = mainCamera.transform.rotation;
    }

    private IEnumerator DestroySelf()
    {
        yield return new WaitForSeconds(lifeTime);
        PoolMgr.Instance?.PushObj(gameObject);
    }

    private void ReturnToPoolOrDestroy()
    {
        // 优先返回对象池（如果存在并且允许）
        if (usePool)
        {
            try
            {
                var pool = PoolMgr.Instance;
                if (pool != null)
                {
                    pool.PushObj(gameObject);
                    return;
                }
            }
            catch
            {
                // PoolMgr 未实现或调用出错时退到 Destroy
            }
        }

        // 回收失败或不使用对象池则直接销毁
        Destroy(gameObject);
    }
}
