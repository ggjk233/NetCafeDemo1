using System.Collections.Generic;
using UnityEngine;

public class CusFindPath : MonoBehaviour
{
    private CustomerObj customer;
    private bool hasTarget = false;
    private Vector2Int targetGrid;

    private void Awake()
    {
        customer = GetComponent<CustomerObj>();
    }

    /// <summary>
    /// 为顾客设置目标格子，并计算从当前格子到目标格子的 A* 路径，结果写入 customer.pathToTarget
    /// </summary>
    public void SetTarget(Vector2Int grid)
    {
        if (customer == null) return;

        targetGrid = grid;
        hasTarget = true;
        ComputePathToTarget();
    }

    /// <summary>
    /// 清除目标及路径
    /// </summary>
    public void ClearTarget()
    {
        hasTarget = false;
        if (customer != null && customer.pathToTarget != null)
        {
            customer.pathToTarget.Clear();
        }
    }

    private void ComputePathToTarget()
    {
        if (customer == null || !hasTarget) return;

        Vector2Int currentGrid = new Vector2Int(
            Mathf.RoundToInt(transform.position.x),
            Mathf.RoundToInt(transform.position.z)
        );

        // 调用 A* 查找路径（返回的路径是从 current 到 target 的格子列表）
        List<Vector2Int> path = AStarPathFinder.FindPath(currentGrid, targetGrid);

        // 直接写入顾客的 pathToTarget（覆盖之前的目标路径）
        customer.pathToTarget = path ?? new List<Vector2Int>();
    }

    // 可选择周期性刷新路径（如果目标可能动态改变或格子占用变化需要重新寻路）
    // 目前保持一次计算为主。如果需要，可以在 Update 中增加重计算逻辑。
}
