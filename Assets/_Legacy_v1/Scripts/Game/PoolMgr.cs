using System.Collections.Generic;
using UnityEngine;

public class PoolMgr : MonoBehaviour
{
    // 单例模式，方便全局随时随地调用
    public static PoolMgr Instance { get; private set; }

    // 核心数据结构：名字 -> 存储该名字对象的队列
    private Dictionary<string, Queue<GameObject>> poolDic = new Dictionary<string, Queue<GameObject>>();

    // 根节点：用于在Hierarchy中统一管理被回收的隐藏对象，避免面板太乱
    private Transform poolRoot;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            // 切换场景时不销毁，保持对象池一直存活（如果你不需要跨场景，这行可以注释掉）
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // 创建一个空物体作为所有休眠对象的父节点
        GameObject rootObj = new GameObject("PoolRoot");
        rootObj.transform.SetParent(this.transform);
        poolRoot = rootObj.transform;
    }

    /// <summary>
    /// 从对象池获取对象 (代替 Instantiate)
    /// </summary>
    /// <param name="prefab">需要实例化的预制体</param>
    /// <returns></returns>
    public GameObject GetObj(GameObject prefab)
    {
        GameObject obj = null;
        string objName = prefab.name; // 目标名字（不带Clone）

        // 1. 检查字典里有没有这个池子，且池子里有没有存货
        if (poolDic.ContainsKey(objName) && poolDic[objName].Count > 0)
        {
            // 有存货，从队列里拿出一个
            obj = poolDic[objName].Dequeue();
        }
        else
        {
            // 没存货，只能老老实实实例化一个新的
            obj = Instantiate(prefab);
            // 【关键点】强行改名，砍掉Unity自动加的 "(Clone)" 后缀！
            obj.name = objName;
        }

        // 2. 将对象激活，并断开与垃圾箱的父子关系
        obj.SetActive(true);
        obj.transform.SetParent(null);

        return obj;
    }

    /// <summary>
    /// 将对象放回对象池 (代替 Destroy)
    /// </summary>
    /// <param name="obj">要回收的对象</param>
    public void PushObj(GameObject obj)
    {
        string objName = obj.name;

        // 1. 失活对象，并把它塞进统一的垃圾箱里收纳
        obj.SetActive(false);
        obj.transform.SetParent(poolRoot);

        // 2. 如果字典里还没有这个名字的池子，就新建一个队列
        if (!poolDic.ContainsKey(objName))
        {
            poolDic.Add(objName, new Queue<GameObject>());
        }

        // 3. 将对象塞进对应的队列里
        poolDic[objName].Enqueue(obj);
    }

    /// <summary>
    /// 清空整个对象池（通常在切换场景、或者内存吃紧时调用）
    /// </summary>
    public void ClearPool()
    {
        poolDic.Clear();
        // 销毁所有子物体（真正的Destroy内存）
        foreach (Transform child in poolRoot)
        {
            Destroy(child.gameObject);
        }
    }
}