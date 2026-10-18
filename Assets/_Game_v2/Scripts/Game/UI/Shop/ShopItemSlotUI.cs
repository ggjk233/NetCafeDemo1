using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class ShopItemSlotUI : MonoBehaviour
{
    [Header("商品显示")]
    public Image iconImage;
    public TextMeshProUGUI priceText;

    [Header("入场动画")]
    public float inertiaTiltAngle = 15f;
    public float inertiaTiltDuration = 0.15f;
    public float inertiaTiltReturnDuration = 0.15f;
    public float inertiaMoveDistance = 15f;

    private Vector3 originalPos;
    private ItemData item;

    public ItemData Item => item;

    public void Setup(ItemData itemData)
    {
        item = itemData;

        if (item == null)
        {
            return;
        }

        if (iconImage != null)
        {
            iconImage.sprite = item.icon;
            iconImage.enabled = item.icon != null;
        }

        if (priceText != null)
        {
            priceText.text = item.price.ToString() + "$";
        }

        transform.localScale = Vector3.one;
        transform.localEulerAngles = Vector3.zero;
    }

    public void PlayInertiaAnim()
    {
        originalPos = transform.localPosition;

        transform.DOKill(false);
        transform.localEulerAngles = Vector3.zero;
        transform.localPosition = originalPos + new Vector3(inertiaMoveDistance, 0f, 0f);

        Sequence sequence = DOTween.Sequence();
        sequence.Append(
            transform.DOLocalMove(originalPos, 0.4f)
                .SetEase(Ease.OutCubic));

        sequence.Join(
            transform.DOLocalRotate(
                    new Vector3(0f, 0f, inertiaTiltAngle),
                    inertiaTiltDuration)
                .SetEase(Ease.OutCubic));

        sequence.Append(
            transform.DOLocalRotate(Vector3.zero, inertiaTiltReturnDuration)
                .SetEase(Ease.OutBack));
    }

    public void PlayExitAnim()
    {
        transform.DOKill(false);

        Sequence sequence = DOTween.Sequence();
        sequence.Append(
            transform.DOLocalMove(
                    originalPos + new Vector3(-inertiaMoveDistance, 0f, 0f),
                    0.2f)
                .SetEase(Ease.OutCubic));

        sequence.Join(
            transform.DOLocalRotate(
                    new Vector3(0f, 0f, -inertiaTiltAngle),
                    0.15f)
                .SetEase(Ease.OutCubic));

        sequence.OnComplete(() =>
        {
            transform.localPosition = originalPos;
            transform.localEulerAngles = Vector3.zero;
            transform.localScale = Vector3.one;
        });
    }

    public void IsSelectingAnim()
    {
        transform.DOKill(false);
        transform.DOScale(1.1f, 0.2f).SetEase(Ease.OutBack);
    }

    public void PlayDeselectedAnim()
    {
        transform.DOKill(false);
        transform.DOScale(1f, 0.2f).SetEase(Ease.OutCubic);
    }
}