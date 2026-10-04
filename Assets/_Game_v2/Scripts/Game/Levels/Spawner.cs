using System;
using System.Collections;
using UnityEngine;
using System.Collections.Generic;

public class Spawner : MonoBehaviour
{
    public static Spawner Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    [Header("生成设置")]
    [Tooltip("要生成的顾客预制体")]
    public GameObject customerPrefab;

    [Tooltip("顾客生成的位置（比如网吧大门）")]
    public Transform spawnPoint;

    [Tooltip("顾客离开的位置（比如网吧大门）")]
    public List<Transform> exitPoint;

    [Tooltip("顾客的排队目标位置")]
    public Transform targetPosition;

    [Header("模型与材质")]
    [Tooltip("顾客身体的网格模型数组")]
    public Mesh[] bodyMeshes;
    [Tooltip("顾客皮肤的材质数组")]
    public Material[] skinMaterials;

    // [Tooltip("当前场上顾客的数量")]
    private int concurrentCustomers = 0;

    public static Action OnSpawnCompleted; 

    private bool spawningOver = false;

    // 记录当前的生成协程，方便在失败时强行打断
    private Coroutine spawnCoroutine;

    private void OnEnable()
    {
        // 订阅大管家的全局广播
        LevelManager.OnOperatingStarted += StartSpawning;
        LevelManager.OnLevelFailed += StopSpawning;
    }

    private void OnDisable()
    {
        // 养成好习惯，销毁或隐藏时取消订阅，防止内存泄漏
        LevelManager.OnOperatingStarted -= StartSpawning;
        LevelManager.OnLevelFailed -= StopSpawning;
    }

    /// <summary>
    /// 听到营业广播后，正式开始工作
    /// </summary>
    private void StartSpawning()
    {
        if (spawnCoroutine != null) StopCoroutine(spawnCoroutine);
        spawnCoroutine = StartCoroutine(SpawnProcess());
    }

    /// <summary>
    /// 听到失败广播后，立刻停止刷人
    /// </summary>
    private void StopSpawning()
    {
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }
        Debug.Log("【生成器】收到破产通知，立即停止生成新顾客！");
    }

    /// <summary>
    /// 核心波次控制流程
    /// </summary>
    private IEnumerator SpawnProcess()
    {
        LevelData levelData = LevelManager.Instance.currentLevelData;

        if (levelData == null || levelData.waves == null || levelData.waves.Count == 0)
        {
            Debug.LogError("【生成器】没有读取到有效的波次数据！");
            yield break; // 提前退出协程
        }

        Debug.Log("【生成器】打卡上班，开始按波次生成顾客...");

        // 遍历关卡里的每一个波次
        for (int w = 0; w < levelData.waves.Count; w++)
        {
            WaveData currentWave = levelData.waves[w];
            Debug.Log($"【生成器】--- 第 {w + 1} 波开始 --- (准备缓冲: {currentWave.prepTime}秒)");

            // 1. 波次前缓冲时间
            if (currentWave.prepTime > 0)
            {
                yield return new WaitForSeconds(currentWave.prepTime);
            }

            // 2. 开始生成这一波的顾客
            for (int i = 0; i < currentWave.customerCount; i++)
            {
                // ==========================================
                // 【预留功能：上限控制】
                // 如果你想防止满屏都是人，可以取消下面这行注释：
                yield return new WaitUntil(() => concurrentCustomers < levelData.maxConcurrentCustomers);
                // ==========================================

                // 执行生成逻辑
                SpawnSingleCustomer();

                // 核心逻辑：如果这不是本波的最后一个顾客，才需要等待生成间隔
                if (i < currentWave.customerCount - 1)
                {
                    // 计算波动后的实际间隔
                    float waitTime = currentWave.spawnInterval + UnityEngine.Random.Range(-currentWave.spawnVariance, currentWave.spawnVariance);

                    // 防御性编程：万一你在面板填错了，导致算出来是负数，强行归零
                    waitTime = Mathf.Max(0f, waitTime);

                    if (waitTime > 0)
                    {
                        yield return new WaitForSeconds(waitTime);
                    }
                }
            }

            // 3. 这一波所有人生成完毕，等待进入下一波
            Debug.Log($"【生成器】第 {w + 1} 波顾客已全部刷出！距离下一波还有: {currentWave.timeToNextWave}秒");

            if (currentWave.timeToNextWave > 0)
            {
                yield return new WaitForSeconds(currentWave.timeToNextWave);
            }
        }

        // 所有波次全部循环结束
        Debug.Log("【生成器】本关所有波次的顾客已全部生成完毕！生成器正式下班！");
        spawningOver = true;
        spawnCoroutine = null;
    }

    /// <summary>
    /// 具体的物理生成执行逻辑
    /// </summary>
    private void SpawnSingleCustomer()
    {
        if (customerPrefab == null || spawnPoint == null || bodyMeshes.Length == 0 || skinMaterials.Length == 0) return;

        // 使用你的对象池来生成顾客
        GameObject customer = PoolMgr.Instance.GetObj(customerPrefab);
        concurrentCustomers += 1;

        // 给顾客随机换一个身体模型和皮肤材质
        SkinnedMeshRenderer smr = customer.GetComponentInChildren<SkinnedMeshRenderer>();

        if (smr != null)
        {
            // 随机抽取体型和皮肤
            Mesh randomMesh = bodyMeshes[UnityEngine.Random.Range(0, bodyMeshes.Length)];
            Material randomMaterial = skinMaterials[UnityEngine.Random.Range(0, skinMaterials.Length)];

            // 赋值给空预制体
            smr.sharedMesh = randomMesh;
            smr.sharedMaterial = randomMaterial;

            // 给生成的人物改个名字，方便在Hierarchy里查看
            customer.name = $"Char_{randomMesh.name}_{randomMaterial.name}";

            Outline outline = customer.AddComponent<Outline>();
            outline.OutlineMode = Outline.Mode.OutlineVisible;
            outline.OutlineColor = Color.white;
            outline.OutlineWidth = 5f;
            outline.enabled = false; // 默认不显示轮廓，等需要时再打开
        }
        else
        {
            Debug.LogError("预制体上没有找到SkinnedMeshRenderer组件，请检查预制体结构！");
        }

        // 设置到大门的位置
        customer.transform.position = spawnPoint.position;
        // customer.transform.rotation = spawnPoint.rotation;

        // 获取顾客的大脑，并执行初始化，让他知道离开点在哪里
        AIBrain brain = customer.GetComponent<AIBrain>();
        if (brain != null)
        {
            brain.Initialized(exitPoint[UnityEngine.Random.Range(0, exitPoint.Count)], targetPosition);
        }
    }

    public void CustomerIsLeave()
    {
        concurrentCustomers -= 1;
        if (spawningOver && concurrentCustomers <= 0)
        {
            OnSpawnCompleted?.Invoke();
        }
    }

    private void OnDestroy()
    {
        Destroy(gameObject);
    }
}