using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class GridMgr : MonoBehaviour
{
    #region 单例
    private static GridMgr instance;
    public static GridMgr Instance
    {
        get
        {
            if (instance == null)
                instance = FindFirstObjectByType<GridMgr>();
            return instance;
        }
    }
    #endregion
    private Dictionary<Vector2, EntityType> gridMap = new Dictionary<Vector2, EntityType>();
    public Vector2 exitPosition = Vector2.zero;
    private void Awake()
    {
        #region 实例化
        if (instance == null)
        {
            instance = this;
        }
        else if (instance != null && instance != this)
        {
            Destroy(this.gameObject);
        }
        #endregion
        InitGrid();
    }
    private void InitGrid()
    {
        gridMap.Clear();//清理上一关的地板信息

        exitPosition = Vector2Int.zero;//清理上一关的出口位置
        GameObject exitObj = GameObject.FindGameObjectWithTag("Exit");
        if (exitObj != null)
        {
            exitPosition = new Vector2Int(
                Mathf.RoundToInt(exitObj.transform.position.x),
                Mathf.RoundToInt(exitObj.transform.position.z));//获取出口位置
        }

        GameObject frontDeskObj = GameObject.FindGameObjectWithTag("FrontDesk"); 
        if (frontDeskObj != null)
        {
            Vector2Int frontDeskPos = new Vector2Int(
                Mathf.RoundToInt(frontDeskObj.transform.position.x),
                Mathf.RoundToInt(frontDeskObj.transform.position.z));//获取前台位置
            if (!gridMap.ContainsKey(frontDeskPos)) gridMap.Add(frontDeskPos, null);
        }

        GameObject[] allFloors = GameObject.FindGameObjectsWithTag("Floor");//给每一个地板位置注册一个信息，预留一个位置
        foreach (GameObject floor in allFloors)
        {
            //四舍五入取整获取地板坐标信息
            Vector2Int floorPos = new Vector2Int(
                Mathf.RoundToInt(floor.transform.position.x),
                Mathf.RoundToInt(floor.transform.position.z));

            //如果发现字典里没有存在对应位置的地板信息，就添加，有的话就不加
            //且将初始化地板的值设定为null，也就是先假定什么也没有，等到之后再添加。
            if (!gridMap.ContainsKey(floorPos)) gridMap.Add(floorPos, null);
        }

        EntityType[] allEntities = GameObject.FindObjectsOfType<EntityType>();
        foreach (EntityType entityType in allEntities)
        {
            Vector2Int entityPos = new Vector2Int(
                Mathf.RoundToInt(entityType.transform.position.x),
                Mathf.RoundToInt(entityType.transform.position.z));

            //如果对应坐标位置存在，则将位置上的信息改成扫描到的东西
            if (gridMap.ContainsKey(entityPos)) gridMap[entityPos] = entityType;
        }
    }

    /// <summary>
    /// 判断某个坐标是否为空且合法的方法
    /// </summary>
    /// <param name="pos"></param>
    /// <returns></returns>
    public bool isGridEmpty(Vector2Int pos)
    {
        if (!gridMap.ContainsKey(pos)) return false;//没有地板的情况
        return gridMap[pos] == null;
    }
    /// <summary>
    /// 返回某个坐标上的实体
    /// </summary>
    /// <param name="pos"></param>
    /// <returns></returns>
    public EntityType GetEntityAt(Vector2Int pos)
    {
        if (!gridMap.ContainsKey(pos)) return null;
        return gridMap[pos];
    }
    /// <summary>
    /// 交换两个坐标上的实体的方法
    /// </summary>
    /// <param name="pos1"></param>
    /// <param name="pos2"></param>
    public void EntityMove(Vector2Int pos1, Vector2Int pos2)
    {
        if (!gridMap.ContainsKey(pos1) || !gridMap.ContainsKey(pos2))
        {
            print("给的格子位置有问题: " + pos1 + ", " + pos2);
            return;
        }
        EntityType temp = gridMap[pos1];
        gridMap[pos1] = gridMap[pos2];
        gridMap[pos2] = temp;
    }
    /// <summary>
    /// 清理某个坐标上的实体的方法，也就是把它设定为null，表示这个格子上没有东西了
    /// </summary>
    /// <param name="pos"></param>
    public void ClearGrid(Vector2Int pos)
    {
        if (!gridMap.ContainsKey(pos) || gridMap[pos] == null)
        {
            return;
        }
        gridMap[pos] = null;
    }
    /// <summary>
    /// 使用A星算法寻找从startPos到endPos的路径的方法，返回一个包含路径上所有坐标的列表
    /// </summary>
    /// <param name="startPos"></param>
    /// <param name="endPos"></param>
    /// <returns></returns>
}
