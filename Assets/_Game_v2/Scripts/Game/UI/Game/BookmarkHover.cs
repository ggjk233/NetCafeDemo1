using UnityEngine;
using UnityEngine.EventSystems;
using DG.Tweening; // 引入 DOTween

public class BookmarkHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private RectTransform rectTransform;

    [Header("动画参数")]
    [Tooltip("抽出后完全显示的位置X坐标")]
    public float shownPosX = 0f;
    [Tooltip("默认隐藏状态下的位置X坐标")]
    public float hiddenPosX = 150f;
    [Tooltip("动画持续时间")]
    public float duration = 0.3f;

    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        // 初始化时确保书签处于隐藏状态
        rectTransform.anchoredPosition = new Vector2(hiddenPosX, rectTransform.anchoredPosition.y);
    }

    // 鼠标移入（或指针进入）时触发
    public void OnPointerEnter(PointerEventData eventData)
    {
        // 杀掉当前可能正在播放的动画，防止反复横跳
        rectTransform.DOKill();
        // 抽出书签，加入 OutBack 缓动曲线让抽出时有一点点回弹的阻尼感
        rectTransform.DOAnchorPosX(shownPosX, duration).SetEase(Ease.OutBack, 1f);
    }

    // 鼠标移出时触发
    public void OnPointerExit(PointerEventData eventData)
    {
        rectTransform.DOKill();
        // 收回书签
        rectTransform.DOAnchorPosX(hiddenPosX, duration).SetEase(Ease.InQuad);
    }
}