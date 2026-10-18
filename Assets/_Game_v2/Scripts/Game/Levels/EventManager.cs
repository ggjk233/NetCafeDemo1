using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EventManager : MonoBehaviour
{
    public static EventManager Instance { get; private set; }

    [Header("小偷事件配置")]
    public GameObject thiefPrefab;
    public float thiefMinInterval = 25f; // 最短多久来一次
    public float thiefMaxInterval = 120f; // 最长多久来一次
    public int coinsRequiredForThief = 3; // 场上至少要有几个金币才刷小偷
    [Tooltip("文本")]
    public string spawnMessage;

    [Tooltip("生成的位置（比如网吧大门）")]
    public Transform spawnPoint;

    [Tooltip("离开的位置（比如网吧大门）")]
    public List<Transform> exitPoint;

    [Header("模型与材质")]
    private Mesh[] bodyMeshes;
    private Material[] skinMaterials;

    // 可以记录当前正在运行的协程，方便游戏失败/结束时强行停止
    private Coroutine thiefCoroutine;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        bodyMeshes = Spawner.Instance.bodyMeshes;
        skinMaterials = Spawner.Instance.skinMaterials;
    }

    private void OnEnable()
    {
        // 和普通生成器一样，听到“开始营业”的广播，就开始启动各种突发事件的倒计时
        LevelManager.OnOperatingStarted += StartAllEvents;
        LevelManager.OnLevelFailed += StopAllEvents;
        LevelManager.OnLevelSuccess += StopAllEvents;
    }

    private void OnDisable()
    {
        LevelManager.OnOperatingStarted -= StartAllEvents;
        LevelManager.OnLevelFailed -= StopAllEvents;
        LevelManager.OnLevelSuccess -= StopAllEvents;
    }

    private void StartAllEvents()
    {
        // 启动小偷的独立计时线
        if (thiefPrefab != null)
        {
            thiefCoroutine = StartCoroutine(ThiefEventRoutine());
        }

        // 未来如果你有停电事件，直接在这里再 StartCoroutine(PowerOutageRoutine());
        // 它们会平行运行，绝对互相不干扰！
    }

    private void StopAllEvents()
    {
        if (thiefCoroutine != null) StopCoroutine(thiefCoroutine);
        // 停电事件...
        Debug.Log("【事件管理器】营业结束，停止所有突发事件计时！");
    }

    // ==========================================
    // 核心事件逻辑：小偷刷新线
    // ==========================================
    private IEnumerator ThiefEventRoutine()
    {
        while (true) // 死循环，直到关卡结束被强行切断
        {
            // 1. 抽取这一次的随机等待时间
            float waitTime = Random.Range(thiefMinInterval, thiefMaxInterval);
            Debug.Log($"【事件管理器】下次小偷将在 {waitTime} 秒后试图出现...");

            // 2. 挂起，死等这些时间
            yield return new WaitForSeconds(waitTime);

            // 3. 时间到了！开始你说的“条件判定”
            // 【核心魔法】：WaitUntil 会在后台默默看着，直到里面的条件变成 true，才会放行执行下一句！
            Debug.Log("【事件管理器】小偷时间到！正在暗中观察场上金币数量...");
            yield return new WaitUntil(() => GetCoinCount() >= coinsRequiredForThief);

            // 4. 钱够了！立刻刷出小偷！
            SpawnThief(spawnPoint, exitPoint[Random.Range(0, exitPoint.Count)]);

            // 5. 本次事件结束，回到 while 循环开头，重新抽时间、重新计时！
        }
    }

    // ==========================================
    // 辅助方法
    // ==========================================
    private void SpawnThief(Transform spawnPoint, Transform exitPoint)
    {
        if (thiefPrefab == null || spawnPoint == null || bodyMeshes.Length == 0 || skinMaterials.Length == 0) return;

        Debug.Log("【事件管理器】场上金币够多，小偷出动了！");
        GameObject thief = PoolMgr.Instance.GetObj(thiefPrefab);

        // 随机换一个身体模型和皮肤材质
        SkinnedMeshRenderer smr = thief.GetComponentInChildren<SkinnedMeshRenderer>();

        if (smr != null)
        {
            // 随机抽取体型和皮肤
            Mesh randomMesh = bodyMeshes[UnityEngine.Random.Range(0, bodyMeshes.Length)];
            Material randomMaterial = skinMaterials[UnityEngine.Random.Range(0, skinMaterials.Length)];

            // 赋值给空预制体
            smr.sharedMesh = randomMesh;
            smr.sharedMaterial = randomMaterial;

            // 给生成的人物改个名字，方便在Hierarchy里查看
            thief.name = $"Char_{randomMesh.name}_{randomMaterial.name}";

            Outline outline = thief.AddComponent<Outline>();
            outline.OutlineMode = Outline.Mode.OutlineVisible;
            outline.OutlineColor = Color.white;
            outline.OutlineWidth = 5f;
            outline.enabled = false; // 默认不显示轮廓，等需要时再打开
        }
        else
        {
            Debug.LogError("预制体上没有找到SkinnedMeshRenderer组件，请检查预制体结构！");
        }

        thief.transform.position = spawnPoint.position;
        thief.GetComponent<ThiefBrain>().exitPoint = exitPoint;
        // （小偷一被激活，它自己脑子里的 Start 方法就会自动开始寻找金币）

        ToastManager.Instance.ShowMessage(spawnMessage);
    }

    private int GetCoinCount()
    {
        int coinCount = 0;
        foreach (CoinBehavior coin in LevelManager.AllActiveCoins)
        {
            if (coin.transform.position.y < 0.15f)
            {
                coinCount++;
            }
        }

        return coinCount;
    }
}