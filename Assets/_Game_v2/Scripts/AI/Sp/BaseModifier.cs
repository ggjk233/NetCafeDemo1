using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class BaseModifier : MonoBehaviour
{
    public GameObject spVFX;

    public Transform target;

    [Tooltip("特殊顾客身体的网格模型数组")]
    public Mesh[] bodyMeshes;
    [Tooltip("特殊顾客皮肤的材质数组")]
    public Material[] skinMaterials;

    public virtual void Init()
    {
        // 给顾客随机换一个身体模型和皮肤材质
        SkinnedMeshRenderer smr = gameObject.GetComponentInChildren<SkinnedMeshRenderer>();

        if (smr != null)
        {
            if (bodyMeshes.Length != 0)
            {
                Mesh randomMesh = bodyMeshes[Random.Range(0, bodyMeshes.Length)];
                smr.sharedMesh = randomMesh;
            }
            if (skinMaterials.Length != 0)
            {
                Material randomMaterial = skinMaterials[Random.Range(0, skinMaterials.Length)];
                smr.sharedMaterial = randomMaterial;
            }

            if (bodyMeshes.Length != 0 || skinMaterials.Length != 0)
            {
                Outline outline = gameObject.AddComponent<Outline>();
                outline.OutlineMode = Outline.Mode.OutlineVisible;
                outline.OutlineColor = Color.white;
                outline.OutlineWidth = 5f;
                outline.enabled = false; // 默认不显示轮廓，等需要时再打开
            }
        }

        GameObject vfx = PoolMgr.Instance.GetObj(spVFX);
        // 保持世界坐标不变，Unity 会自动重新计算 localPosition
        vfx.transform.SetParent(target, true); 
        vfx.transform.position = transform.position;
    }
}
