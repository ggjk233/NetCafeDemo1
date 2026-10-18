using DG.Tweening;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 货架主面板，继承自你的 BaseUIPanel
/// 负责动态生成商品格子，并处理网格导航
/// </summary>
public class CommodityPanel : BaseUIPanel
{
    [Header("货架生成设置")]
    public Transform gridParent;        // 挂有 GridLayoutGroup 的父节点
    public GameObject itemSlotPrefab;   // 带有 ItemSlotUI 的预制体
    public int columnCount = 2;         // 货架一行有几个商品？
    public int stockAmount = 3;

    [Header("游标设置")]
    public RectTransform cursorHighlight; // 你的独立高亮框 (在这个面板的 Canvas 下，不要放进 Grid 里)

    [Header("长短按交互设置")]
    public float longPressThreshold = 2.0f; // 长按阈值（秒）
    private bool isHolding = false;         // 是否正在按压
    private float holdTimer = 0f;           // 按压时间计时器
    private bool longPressTriggered = false;// 本次按压是否已触发长按

    [Header("商品信息组件")]
    public TextMeshProUGUI itemNameText;      // 商品名称
    public TextMeshProUGUI itemPriceText;     // 商品价格
    public TextMeshProUGUI itemRestockPriceText;// 商品补货价格
    public TextMeshProUGUI itemDescriptionText; // 商品描述

    [Header("动画设置")]
    public float animDuration = 0.3f;     // 动画总时长
    public float moveOffsetX = 250f;      // X轴移动的距离 (默认从左侧 -300 的位置往原点移动)

    [Header("UI 避让设置")]
    public float uiCameraOffsetX = 2f;    // 相机向右偏移的数值（角色就会显得偏左）

    [Header("音效设置")]
    public AudioClip openSound;       // 打开面板的音效
    public AudioClip closeSound;      // 关闭面板的音效
    public AudioClip selectSound;     // 选择商品的音效
    public AudioClip successSound;
    public AudioClip failSound;

    private RectTransform myRect;
    private Vector2 originalAnchoredPos;  // 记录面板原本的位置
    private Vector3 originalScale;        // 记录面板原本的缩放
    private bool isAnimInitialized = false;

    private bool isPanelActive = false; // 面板是否处于打开状态

    // 内部状态
    private List<ItemSlotUI> spawnedSlots = new List<ItemSlotUI>();
    private int currentIndex = 0;       // 当前光标选中的索引

    private void Awake()
    {
        columnCount = gridParent.GetComponent<UnityEngine.UI.GridLayoutGroup>()?.constraintCount ?? columnCount;
    }

    private void Update()
    {
        if (!isHolding) return;

        holdTimer += Time.deltaTime;

        // TODO: 可以在这里加入长按进度条的 UI 动画 (利用 holdTimer / longPressThreshold 算百分比)

        // 1. 到达两秒瞬间，立刻触发补货，并标记长按已触发
        if (holdTimer >= longPressThreshold && !longPressTriggered)
        {
            longPressTriggered = true;
            TriggerRestock();
        }

        // 2. 监听松开按键 (因为 UIManager 只检测下压，所以我们这里单独监听抬起)
        if (Input.GetKeyUp(KeyCode.J))
        {
            // 如果松开时还没达到两秒，算作短按取货
            if (!longPressTriggered)
            {
                TriggerTakeItem();
            }

            // 松开后重置状态
            ResetHoldState();
        }
    }

    /// <summary>
    /// 按下确认键 (J)
    /// </summary>
    public override void OnConfirm()
    {
        if (!isPanelActive) return; // 面板还没打开，先不处理
        if (spawnedSlots.Count == 0) return;

        // 开始按压计时
        isHolding = true;
        holdTimer = 0f;
        longPressTriggered = false;
    }

    public override void OnCancel()
    {
        HidePanel();
    }

    /// <summary>
    /// 面板打开时：生成格子
    /// </summary>
    protected override void OnPanelOpened()
    {
        if (!isAnimInitialized)
        {
            myRect = GetComponent<RectTransform>();
            originalAnchoredPos = myRect.anchoredPosition;
            originalScale = transform.localScale;
            isAnimInitialized = true;
        }

        gameObject.SetActive(true);
        cursorHighlight.gameObject.SetActive(false); // 先隐藏游标，等动画结束再显示

        if (openSound != null)
        {
            AudioManager.Instance.PlaySFX(openSound);
        }

        Camera.main.GetComponent<CameraFollower>().currentUIOffset = uiCameraOffsetX;

        // 先强行把缩放设为原大小，否则为0时 GridLayoutGroup 会拒绝排版！
        transform.localScale = originalScale;

        // 此时生成网格，里面的 GridLayout 才能计算出真实的排版坐标
        GenerateGrid();

        // 网格生成完毕并记录完正确坐标后，再把缩放归零，准备播放 DOTween
        transform.localScale = Vector3.zero;
        myRect.anchoredPosition = new Vector2(originalAnchoredPos.x - moveOffsetX, originalAnchoredPos.y);

        // DOTween: 缩放恢复，位置回归。Ease.OutCubic 是非常顺滑的先快后慢曲线
        transform.DOScale(originalScale, animDuration)
            .SetEase(Ease.OutBack, 1f);
        myRect.DOAnchorPos(originalAnchoredPos, animDuration)
            .SetEase(Ease.OutCubic)
            .onComplete = () =>
            {
                isPanelActive = true;
                UpdateSelection();
                UpdateInformation();
            };
    }

    /// <summary>
    /// 面板关闭时：清理格子
    /// </summary>
    protected override void OnPanelClosed()
    {
        //if (!isAnimInitialized)
        //{
        //    myRect = GetComponent<RectTransform>();
        //    originalAnchoredPos = myRect.anchoredPosition;
        //    originalScale = transform.localScale;
        //    isAnimInitialized = true;
        //}
        isPanelActive = false;
        Camera.main.GetComponent<CameraFollower>().currentUIOffset = 0f;
        ResetHoldState();

        // 关掉游标防止穿帮
        cursorHighlight.gameObject.SetActive(false);

        if (closeSound != null)
        {
            AudioManager.Instance.PlaySFX(closeSound);
        }

        foreach (var slot in spawnedSlots)
        {
            slot.PlayExitAnim();
        }

        // DOTween: 缩小到0，向左退出
        transform.DOScale(Vector3.zero, animDuration).SetEase(Ease.OutCubic);
        myRect.DOAnchorPos(new Vector2(originalAnchoredPos.x - moveOffsetX, originalAnchoredPos.y), animDuration)
            .SetEase(Ease.OutCubic)
            .OnComplete(() =>
            {
                // 动画完全结束后，再执行真正的清理和关闭
                
                ClearGrid();
                gameObject.SetActive(false);
                UIManager.Instance.isUIActive = false;
            });     
    }

    private void GenerateGrid()
    {
        ClearGrid();

        // 从数据中心拿到本局商品列表
        List<ItemRuntimeState> inventory = InventoryManager.Instance.GetInventory();

        if (inventory.Count == 0) return;

        // 循环生成格子预制体
        for (int i = 0; i < inventory.Count; i++)
        {
            GameObject slotObj = PoolMgr.Instance.GetObj(itemSlotPrefab);
            slotObj.transform.SetParent(gridParent, false); // false 保持预制体的缩放和旋转
            slotObj.transform.localScale = Vector3.one; // 确保缩放为 1

            ItemSlotUI slotUI = slotObj.GetComponent<ItemSlotUI>();

            // 把数据塞给格子显示
            slotUI.Setup(inventory[i]);
            spawnedSlots.Add(slotUI);
            
        }

        // 所有的商品都已经进到了 GridParent 下面之后，一次性强制 Canvas 更新布局
        Canvas.ForceUpdateCanvases();

        // 第二步：排版已经完成！这个时候再让所有格子播放动画，它们就能获取到完美的网格原点了
        foreach (var slot in spawnedSlots)
        {
            slot.PlayInertiaAnim();
        }

        // 默认选中第一个
        currentIndex = 0;
        UpdateSelection();
        UpdateInformation();
    }

    private void ClearGrid()
    {
        foreach (var slot in spawnedSlots)
        {
            if (slot != null) PoolMgr.Instance.PushObj(slot.gameObject);
        }
        spawnedSlots.Clear();
    }

    /// <summary>
    /// 核心逻辑：移动独立的高亮框，并通知右侧面板
    /// </summary>
    private void UpdateSelection()
    {
        if (!isPanelActive) return; // 面板还没打开，先不处理

        if (spawnedSlots.Count == 0)
        {
            cursorHighlight.gameObject.SetActive(false);
            return;
        }

        // 1. 让独立的高亮框显示，并移动到当前选中的格子位置
        cursorHighlight.gameObject.SetActive(true);
        cursorHighlight.position = spawnedSlots[currentIndex].transform.position;
        
        // 如果想做平滑移动动画，这里可以改成：
        // cursorHighlight.DOMove(spawnedSlots[currentIndex].transform.position, 0.1f);

        // 2. 拿到当前选中的物品数据
        ItemRuntimeState selectedState = InventoryManager.Instance.GetInventory()[currentIndex];

        spawnedSlots[currentIndex].IsSelectingAnim();

        if (selectSound != null)
        {
            AudioManager.Instance.PlaySFX(selectSound);
        }

        // 3. TODO: 把 selectedState 传给右侧信息面板 (InfoPanel) 显示详情
        // InfoPanel.Instance.RefreshInfo(selectedState);
        Debug.Log($"当前选中的商品是: {selectedState.itemSO.name}");
    }

    private void UpdateInformation()
    {
        if (!isPanelActive) return; // 面板还没打开，先不处理

        if (spawnedSlots.Count == 0) return;
        ItemRuntimeState selectedState = InventoryManager.Instance.GetInventory()[currentIndex];

        itemNameText.text = selectedState.itemSO.itemName;
        itemPriceText.text = selectedState.itemSO.price.ToString();
        itemRestockPriceText.text = selectedState.itemSO.restockPrice.ToString();
        itemDescriptionText.text = selectedState.itemSO.description;
    }

    /// <summary>
    /// 接收从 UIManager 传来的方向键输入
    /// </summary>
    public override void OnNavigate(Vector2 dir)
    {
        if (!isPanelActive) return; // 面板还没打开，先不处理
        if (isHolding) return; // 按压期间禁止移动光标，锁死操作
        if (spawnedSlots.Count == 0) return;

        int newIndex = currentIndex;

        spawnedSlots[currentIndex].PlayDeselectedAnim(); // 先播放当前格子的取消选中动画

        // 右移 (+1)
        if (dir.x > 0) newIndex++;
        // 左移 (-1)
        else if (dir.x < 0) newIndex--;
        // 上移 (-列数) 注意：UI 布局中，上通常意味着序号变小
        else if (dir.y > 0) newIndex -= columnCount;
        // 下移 (+列数)
        else if (dir.y < 0) newIndex += columnCount;

        // 越界保护 (限制在 0 到 最大数量 之间)
        if (newIndex >= 0 && newIndex < spawnedSlots.Count)
        {
            currentIndex = newIndex;
            UpdateSelection(); // 序号合法，刷新显示
            UpdateInformation();
        }
    }

    private void ResetHoldState()
    {
        isHolding = false;
        holdTimer = 0f;
        longPressTriggered = false;
        // TODO: 这里可以隐藏或重置你的长按 UI 进度条
    }

    private void TriggerTakeItem()
    {
        ItemRuntimeState selectedState = InventoryManager.Instance.GetInventory()[currentIndex];

        if (selectedState.currentStock > 0 && currentPlayer.currentHeldItem == null)
        {
            selectedState.currentStock--; // 取出1个

            // 立刻刷新当前格子的 UI 显示
            spawnedSlots[currentIndex].Setup(selectedState);

            currentPlayer.ChangeHeldItem(selectedState.itemSO); // 记录当前手持物品

            // 取货后自动关闭界面
            HidePanel();
        }
        else
        {
            if (failSound != null)
            {
                AudioManager.Instance.PlaySFX(failSound);
            }
            Debug.Log($"【短按】取货失败！{selectedState.itemSO.name} 库存不足或手里已经有了");
            // 这里可以加一个红色的警告动画，或者播放一个失败音效
        }
    }

    private void TriggerRestock()
    {
        ItemRuntimeState selectedState = InventoryManager.Instance.GetInventory()[currentIndex];

        if (MoneyManager.Instance.SpendMoney(selectedState.itemSO.restockPrice))
        {
            // 增加库存
            selectedState.currentStock += stockAmount;

            spawnedSlots[currentIndex].PlaySelectedAnim(); // 播放动画

            if (successSound != null)
            {
                AudioManager.Instance.PlaySFX(successSound);
            }

            Debug.Log($"补货成功！{selectedState.itemSO.name} 当前数量: {selectedState.currentStock}");
        }
        else
        {
            if (failSound != null)
            {
                AudioManager.Instance.PlaySFX(failSound);
            }
        }

        // 立刻刷新当前格子的 UI 显示
        spawnedSlots[currentIndex].Setup(selectedState);

        // TODO: 如果有右侧信息面板，这里也需要调用它的刷新方法
        // InfoPanel.Instance.RefreshInfo(selectedState);
    }
}