using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

public class WallFade : MonoBehaviour
{
    public float targetAlpha = 0.5f;
    public float fadeDuration = 0.2f;

    private PlayerController player;

    [Header("要变透明的子组件")]
    public Renderer _renderer;

    private Coroutine currentCoroutine;

    private void Start()
    {
        player = FindObjectOfType<PlayerController>();
        if (player != null)
        {
            player.onPlayerMoved += WallBeFade;//订阅玩家移动事件，当玩家移动时调用WallBeFade方法
        }
    }
    private void OnDestroy()
    {
        if (player != null)
        {
            player.onPlayerMoved -= WallBeFade;//取消订阅事件，避免内存泄漏
        }
    }

    private void WallBeFade(Vector2Int playerPos)
    {
        //判断玩家是否在墙的正前方，如果在就开始淡出，否则就开始淡入
        bool isPlayerInFront = playerPos == new Vector2Int(Mathf.RoundToInt(transform.position.x), Mathf.RoundToInt(transform.position.z + 1));
        if (isPlayerInFront)
        {
            if(currentCoroutine != null)//如果当前有正在运行的协程，就先停止它，避免多个协程同时修改材质颜色导致冲突
            {
                StopCoroutine(currentCoroutine);
            }
            currentCoroutine = StartCoroutine(FadeToAlpha(targetAlpha));
        }
        else
        {
            if(currentCoroutine != null)
            {
                StopCoroutine(currentCoroutine);
            }
            currentCoroutine = StartCoroutine(FadeToAlpha(1f));
        }
    }

    private IEnumerator FadeToAlpha(float targetA)
    {
        float elapsed = 0f;

        Color initialColor = _renderer.material.color;
        Color targetColor = new Color(initialColor.r, initialColor.g, initialColor.b, targetA);

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            _renderer.material.color = Color.Lerp(initialColor, targetColor, elapsed / fadeDuration);
            yield return null;
        }
        //确保最终值绝对精确
        _renderer.material.color = targetColor;
    }
}
