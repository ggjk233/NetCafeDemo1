using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CustomerFace : MonoBehaviour
{
    public float moveSpeed = 1f;
    public float fadeDuration = 1f;
    public float faceDistance = 1.6f;//脸部表情与顾客之间的距离，默认为1.5，可以根据需要调整

    public string colorPropertyName = "_BaseColor";
    public void StartKickedFace()
    {
        GameObject kickedFace = PoolMgr.Instance.GetObj(Resources.Load<GameObject>("Face/BeKickedFace"));
        StartCoroutine(FaceAnimationRoutine(kickedFace));
    }
    private IEnumerator FaceAnimationRoutine(GameObject faceObj)
    {
        Renderer faceRenderer = faceObj.GetComponent<Renderer>();
        Material mat = faceRenderer.material;

        //重置透明度：因为是从对象池拿的，上一次可能已经被变成0了，必须重置回1
        Color color = mat.GetColor(colorPropertyName);
        color.a = 1f;
        mat.SetColor(colorPropertyName, color);

        //设置初始位置在头顶
        faceObj.transform.position = transform.position + Vector3.up * faceDistance;

        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / fadeDuration;

            //表情自身向上移动（注意这里加了 faceObj. 前缀！）
            faceObj.transform.position += Vector3.up * moveSpeed * Time.deltaTime;

            //让表情始终完美正对摄像机（这叫 Billboard 广告牌技术，比相减计算更稳定）
            faceObj.transform.rotation = Camera.main.transform.rotation;

            // 动作C：同步计算透明度并赋值
            color.a = Mathf.Lerp(1f, 0f, progress);
            mat.SetColor(colorPropertyName, color);

            yield return null;
        }

        // 动画完全结束，干干净净地把它塞回对象池
        PoolMgr.Instance.PushObj(faceObj);
    }
}
