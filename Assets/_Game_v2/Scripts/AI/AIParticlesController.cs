using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum AIParticleType { Like, Dislike }

public class AIParticlesController : MonoBehaviour
{
    [Header("点赞")]
    public GameObject likeParticlePrefab;
    public Vector3 likeParticleOffset;
    [Header("倒赞")]
    public GameObject dislikeParticlePrefab;
    public Vector3 dislikeParticleOffset;
    
    [Header("绑定位置")]
    public Transform spawnPoint;

    private bool particleSpawned = false;

    // 生成粒子特效
    public void PlayParticle(AIParticleType type)
    {
        switch (type)
        {
            case AIParticleType.Like:
                SpawnParticle(likeParticlePrefab, likeParticleOffset);
                break;
            case AIParticleType.Dislike:
                SpawnParticle(dislikeParticlePrefab, dislikeParticleOffset);
                break;
        }
    }

    // 核心的生成逻辑
    private void SpawnParticle(GameObject prefab, Vector3 offset)
    {
        if (particleSpawned)
        {
            Debug.LogWarning("粒子特效已经生成过了，避免重复生成！");
            return;
        }

        particleSpawned = true;

        if (prefab == null || spawnPoint == null)
        {
            Debug.LogWarning("预制体或生成位置为空，请检查面板赋值！");
            return;
        }

        // 直接在指定位置生成粒子。由于粒子内部做了自动回收，所以这里生成完就不需要管了
        GameObject newParticle = PoolMgr.Instance.GetObj(prefab);
        newParticle.transform.position = spawnPoint.position + offset;
        newParticle.transform.rotation = prefab.transform.rotation;

        // 必须清理掉 GetObj() 激活那一瞬间因为“错误朝向”而射出去的废粒子，然后按新方向重新播放！
        ParticleSystem ps = newParticle.GetComponent<ParticleSystem>();
        if (ps != null)
        {
            ps.Clear(); // 清空错误发射的粒子
            ps.Play();  // 使用最新的 rotation 重新发射
        }
    }
}
