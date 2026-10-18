using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using DG.Tweening;

public class ShopPanel : BaseUIPanel
{
    [Header("商品格子")]
    public Transform gridParent;
    public GameObject itemSlotPrefab;
    public int columnCount = 2;

    [Header("选择光标")]
    public RectTransform cursorHighlight;

    [Header("商品信息")]
    public TextMeshProUGUI itemNameText;
    public TextMeshProUGUI itemPriceText;
    public TextMeshProUGUI itemDescriptionText;

    [Header("动画设置")]
    public float animDuration = 0.3f;
    public float moveOffsetX = 250f;

    [Header("音效")]
    public AudioClip openSound;
    public AudioClip closeSound;
    public AudioClip selectSound;
    public AudioClip successSound;
    public AudioClip failSound;

    private readonly List<ShopItemSlotUI> spawnedSlots = new List<ShopItemSlotUI>();

    private RectTransform myRect;
    private Vector2 originalAnchoredPos;
    private Vector3 originalScale;
    private bool isAnimInitialized;
    private bool isPanelActive;
    private bool isClosing;
    private int currentIndex;

    private void Update()
    {
        if (!isPanelActive || isClosing)
        {
            return;
        }

        // 左键购买当前光标选中的商品
        if (Input.GetMouseButtonDown(0))
        {
            OnConfirm();
        }
    }

    protected override void OnPanelOpened()
    {
        myRect = GetComponent<RectTransform>();

        // 首次打开时先完成布局，再缓存面板的初始位置和缩放
        Canvas.ForceUpdateCanvases();

        if (!isAnimInitialized)
        {
            originalAnchoredPos = myRect.anchoredPosition;
            originalScale = transform.localScale;
            isAnimInitialized = true;

            if (originalScale == Vector3.zero)
            {
                Debug.LogWarning("ShopPanel 初始缩放为零，打开动画没有可恢复的缩放目标。请检查面板 Transform。");
            }
        }

        isClosing = false;
        isPanelActive = false;
        currentIndex = 0;

        transform.DOKill(false);
        myRect.DOKill(false);

        if (cursorHighlight != null)
        {
            cursorHighlight.gameObject.SetActive(false);
        }

        if (openSound != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(openSound);
        }

        transform.localScale = originalScale;
        GenerateGrid();
        Canvas.ForceUpdateCanvases();

        foreach (ShopItemSlotUI slot in spawnedSlots)
        {
            if (slot != null)
            {
                slot.PlayInertiaAnim();
            }
        }

        transform.localScale = Vector3.zero;
        myRect.anchoredPosition = new Vector2(
            originalAnchoredPos.x - moveOffsetX,
            originalAnchoredPos.y);

        Sequence openSequence = DOTween.Sequence();

        openSequence.Join(
            transform.DOScale(originalScale, animDuration)
                .SetEase(Ease.OutBack, 1f));

        openSequence.Join(
            myRect.DOAnchorPos(originalAnchoredPos, animDuration)
                .SetEase(Ease.OutCubic));

        openSequence.OnComplete(() =>
        {
            if (isClosing)
            {
                return;
            }

            // 避免动画被打断或浮点误差导致面板停在零缩放/偏移位置
            transform.localScale = originalScale;
            myRect.anchoredPosition = originalAnchoredPos;
            isPanelActive = true;

            if (spawnedSlots.Count > 0)
            {
                UpdateSelection();
            }
        });
    }

    protected override void OnPanelClosed()
    {
        if (isClosing)
        {
            return;
        }

        isClosing = true;
        isPanelActive = false;

        transform.DOKill(false);
        myRect.DOKill(false);

        if (cursorHighlight != null)
        {
            cursorHighlight.gameObject.SetActive(false);
        }

        if (closeSound != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(closeSound);
        }

        foreach (ShopItemSlotUI slot in spawnedSlots)
        {
            if (slot != null)
            {
                slot.PlayExitAnim();
            }
        }

        transform.DOScale(Vector3.zero, animDuration)
            .SetEase(Ease.OutCubic);

        myRect.DOAnchorPos(
                new Vector2(originalAnchoredPos.x - moveOffsetX, originalAnchoredPos.y),
                animDuration)
            .SetEase(Ease.OutCubic)
            .OnComplete(() =>
            {
                ClearGrid();
                gameObject.SetActive(false);

                if (UIManager.Instance != null)
                {
                    UIManager.Instance.isUIActive = false;
                }
            });
    }

    public override void OnNavigate(Vector2 dir)
    {
        if (!isPanelActive || isClosing || spawnedSlots.Count == 0)
        {
            return;
        }

        int newIndex = currentIndex;

        if (dir.x > 0)
        {
            newIndex++;
        }
        else if (dir.x < 0)
        {
            newIndex--;
        }
        else if (dir.y > 0)
        {
            newIndex -= Mathf.Max(1, columnCount);
        }
        else if (dir.y < 0)
        {
            newIndex += Mathf.Max(1, columnCount);
        }

        if (newIndex < 0 || newIndex >= spawnedSlots.Count)
        {
            return;
        }

        spawnedSlots[currentIndex].PlayDeselectedAnim();
        currentIndex = newIndex;
        UpdateSelection();
    }

    public override void OnConfirm()
    {
        if (!isPanelActive ||
            isClosing ||
            currentIndex < 0 ||
            currentIndex >= spawnedSlots.Count)
        {
            return;
        }

        ItemData selectedItem = spawnedSlots[currentIndex].Item;

        if (selectedItem == null)
        {
            return;
        }

        if (currentPlayer == null)
        {
            Debug.LogWarning("商店购买失败：没有设置当前玩家。");
            return;
        }

        if (selectedItem.price < 0)
        {
            Debug.LogWarning($"商店购买失败：{selectedItem.itemName} 的价格无效。");
            return;
        }

        if (currentPlayer.currentHeldItem != null)
        {
            if (failSound != null)
            {
                AudioManager.Instance.PlaySFX(failSound);
            }
            Debug.LogWarning("商店购买失败，手中已有物品");
            return;
        }

        // 零价商品免费；正价商品只有成功扣款后才会替换手持物品
        if (selectedItem.price > 0 &&
            (MoneyManager.Instance == null ||
             !MoneyManager.Instance.SpendMoney(selectedItem.price)))
        {
            if (failSound != null)
            {
                AudioManager.Instance.PlaySFX(failSound);
            }
            Debug.Log($"金钱不足，无法购买 {selectedItem.itemName}。");
            return;
        }

        if (successSound != null)
        {
            AudioManager.Instance.PlaySFX(successSound);
        }
        currentPlayer.ChangeHeldItem(selectedItem);
        CloseShop();
    }

    public override void OnCancel()
    {
        CloseShop();
    }

    private void GenerateGrid()
    {
        ClearGrid();

        if (gridParent == null || itemSlotPrefab == null)
        {
            Debug.LogError("ShopPanel 未设置商品格子父节点或格子预制体。");
            return;
        }

        GridLayoutGroup gridLayout = gridParent.GetComponent<GridLayoutGroup>();
        if (gridLayout != null)
        {
            columnCount = Mathf.Max(1, gridLayout.constraintCount);
        }
        else
        {
            columnCount = Mathf.Max(1, columnCount);
        }

        LevelManager levelManager = LevelManager.Instance;
        if (levelManager == null ||
            levelManager.currentLevelData == null ||
            levelManager.currentLevelData.shopItems == null)
        {
            Debug.LogWarning("商店无法生成商品：当前关卡或商店商品列表未设置。");
            return;
        }

        if (PoolMgr.Instance == null)
        {
            Debug.LogError("商店无法生成商品：PoolMgr.Instance 未设置。");
            return;
        }

        foreach (ItemData item in levelManager.currentLevelData.shopItems)
        {
            if (item == null)
            {
                continue;
            }

            GameObject slotObject = PoolMgr.Instance.GetObj(itemSlotPrefab);
            if (slotObject == null)
            {
                continue;
            }

            slotObject.transform.SetParent(gridParent, false);
            slotObject.transform.localScale = Vector3.one;

            ShopItemSlotUI slot = slotObject.GetComponent<ShopItemSlotUI>();
            if (slot == null)
            {
                Debug.LogError("商店格子预制体缺少 ShopItemSlotUI 组件。");
                PoolMgr.Instance.PushObj(slotObject);
                continue;
            }

            slot.Setup(item);
            spawnedSlots.Add(slot);
        }
    }

    private void ClearGrid()
    {
        foreach (ShopItemSlotUI slot in spawnedSlots)
        {
            if (slot != null)
            {
                if (PoolMgr.Instance != null)
                {
                    PoolMgr.Instance.PushObj(slot.gameObject);
                }
                else
                {
                    Destroy(slot.gameObject);
                }
            }
        }

        spawnedSlots.Clear();
    }

    private void UpdateSelection()
    {
        if (!isPanelActive ||
            currentIndex < 0 ||
            currentIndex >= spawnedSlots.Count)
        {
            return;
        }

        if (cursorHighlight != null)
        {
            cursorHighlight.gameObject.SetActive(true);
            cursorHighlight.position = spawnedSlots[currentIndex].transform.position;
        }

        spawnedSlots[currentIndex].IsSelectingAnim();

        if (selectSound != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(selectSound);
        }

        ItemData selectedItem = spawnedSlots[currentIndex].Item;
        if (selectedItem == null)
        {
            return;
        }

        if (itemNameText != null)
        {
            itemNameText.text = selectedItem.itemName;
        }

        if (itemPriceText != null)
        {
            itemPriceText.text = selectedItem.price.ToString();
        }

        if (itemDescriptionText != null)
        {
            itemDescriptionText.text = "●" + selectedItem.description;
        }
    }

    private void CloseShop()
    {
        if (!isClosing)
        {
            HidePanel();
        }
    }
}
