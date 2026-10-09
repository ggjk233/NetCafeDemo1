using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoxInteract : MonoBehaviour, IInteractable
{
    [Header("盒子状态")]
    public GameObject boxOpen;
    public GameObject boxClose;
    private bool isOpen = false;

    [Header("特效生成")]
    public ParticleSystem openVFX;
    public float spawnOffset;

    [Header("音效设置")]
    [SerializeField] private AudioClip _interactSound;
    public AudioClip interactSound => _interactSound;

    public void OnInteract(PlayerActionHandler player)
    {
        if (isOpen) return;
        if (openVFX != null)
        {
            // 1. 先实例化到场景中
            ParticleSystem vfxInstance = Instantiate(openVFX, 
                transform.position + transform.up * spawnOffset, Quaternion.identity);

            // 2. 播放粒子
            vfxInstance.Play();

            // 3. 播放完毕后自动销毁，避免占用内存（利用 main.duration 或 StopAction）
            Destroy(vfxInstance.gameObject, vfxInstance.main.duration + vfxInstance.main.startLifetime.constantMax);
        }
        isOpen = true;
        boxOpen.SetActive(true);
        boxClose.SetActive(false);
    }
}
