using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Spawned : MonoBehaviour
{
    public ParticleSystem spawnVFX;
    public float spawnOffset;

    private void Start()
    {
        PlayVFX();
        Camera.main.GetComponent<CameraFollower>().target = transform;
    }

    private void PlayVFX()
    {
        if (spawnVFX != null)
        {
            // 1. 先实例化到场景中
            ParticleSystem vfxInstance = Instantiate(spawnVFX,
                transform.position + transform.up * spawnOffset, Quaternion.identity);

            // 2. 播放粒子
            vfxInstance.Play();

            // 3. 播放完毕后自动销毁，避免占用内存（利用 main.duration 或 StopAction）
            Destroy(vfxInstance.gameObject, vfxInstance.main.duration + vfxInstance.main.startLifetime.constantMax);
        }
    }
}
