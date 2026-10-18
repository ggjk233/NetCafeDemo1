using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 纯数据类：打包了物品的静态SO和本局的动态数据
/// 加了 [System.Serializable] 可以在面板中显示，但实际上用代码动态生成
/// </summary>
[System.Serializable]
public class ItemRuntimeState
{
    public ItemData itemSO;      // 静态数据
    public int currentStock;     // 本局存货量
    public bool isUnlocked;      // 本局是否解锁
}

/// <summary>
/// 全局库存管理器 (单例)
/// </summary>
public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    [Header("关卡初始配置")]
    [Tooltip("每个商品的初始库存量")]
    public int initialStockPerItem = 3;
    //[Tooltip("本关的商品列表（拖入关卡数据）")]
    //public LevelData levelData; // 关卡数据源，里面有一个商品列表
    //[HideInInspector]
    private List<ItemData> initialLevelItems = new List<ItemData>();

    // 运行时真正使用的数据，隐藏起来避免在面板里误操作
    [HideInInspector]
    public List<ItemRuntimeState> runtimeInventory = new List<ItemRuntimeState>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject); 
    }

    private void Start()
    {
        InitializeInventory();
    }

    /// <summary>
    /// 开局时，把拖入的静态 SO 转化为带有存量属性的运行时状态
    /// </summary>
    private void InitializeInventory()
    {
        runtimeInventory.Clear();

        initialLevelItems = LevelManager.Instance.GetCurrentAvailableItems(); // 获取当前关卡的商品列表

        foreach (var so in initialLevelItems)
        {
            if (so == null) continue;

            ItemRuntimeState newState = new ItemRuntimeState();
            newState.itemSO = so;
            newState.currentStock = initialStockPerItem;   // 默认初始库存为初始库存量
            newState.isUnlocked = true;  // 默认解锁

            runtimeInventory.Add(newState);
        }
    }

    /// <summary>
    /// 供外部 UI 获取当前总库存状态
    /// </summary>
    public List<ItemRuntimeState> GetInventory()
    {
        return runtimeInventory;
    }
}