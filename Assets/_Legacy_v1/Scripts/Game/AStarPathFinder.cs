using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PathNode
{
    public Vector2Int pos;
    public PathNode parent;
    public int gCost;//从起点到当前节点的实际代价
    public int hCost;//从当前节点到目标节点的估计代价
    public int fCost => gCost + hCost;//总代价
    public PathNode(Vector2Int pos)
    {
        this.pos = pos;
    }
}

public class AStarPathFinder
{
    /// <summary>
    /// 使用A星算法寻找从startPos到endPos的路径，返回一个包含路径上所有坐标的列表
    /// </summary>
    public static List<Vector2Int> FindPath(Vector2Int startPos, Vector2Int endPos)
    {
        // 如果起点和终点一样，直接返回空路径
        if (startPos == endPos) return new List<Vector2Int>();

        // 开启列表：存放已经发现、但还没被评估的格子
        List<PathNode> openList = new List<PathNode>();
        // 关闭列表：存放已经评估过、不需要再看的格子
        HashSet<Vector2Int> closedList = new HashSet<Vector2Int>(); // 用 HashSet 查询速度更快

        PathNode startNode = new PathNode(startPos);
        startNode.gCost = 0;
        startNode.hCost = GetManhattanDistance(startPos, endPos);

        openList.Add(startNode);

        while (openList.Count > 0)
        {
            // 1. 找到开启列表中 F 值最小的节点（如果 F 值一样，选 H 值更小的，更靠近终点）
            PathNode currentNode = openList[0];
            for (int i = 1; i < openList.Count; i++)
            {
                if (openList[i].fCost < currentNode.fCost ||
                   (openList[i].fCost == currentNode.fCost && openList[i].hCost < currentNode.hCost))
                {
                    currentNode = openList[i];
                }
            }

            // 2. 把当前节点移出开启列表，加入关闭列表
            openList.Remove(currentNode);
            closedList.Add(currentNode.pos);

            // 3. 如果当前节点就是终点，说明路找到了！开始回溯并返回
            if (currentNode.pos == endPos)
            {
                return RetracePath(startNode, currentNode);
            }

            // 4. 遍历当前节点周围的上下左右四个相邻格子
            foreach (Vector2Int neighborPos in GetNeighbors(currentNode.pos))
            {
                // 如果这个邻居是墙壁（这里调用你现有的判空方法，暂时不区分动态/静态），或者已经在关闭列表里了，直接跳过
                if (!GridMgr.Instance.isGridEmpty(neighborPos) || closedList.Contains(neighborPos))
                {
                    continue;
                }

                // 计算走到这个邻居的新 G 值（走一格代价算 10）
                int newMovementCostToNeighbor = currentNode.gCost + 10;

                // 查找这个邻居是否已经在开启列表里
                PathNode neighborNode = openList.FirstOrDefault(n => n.pos == neighborPos);

                // 如果邻居不在开启列表中，或者我们找到了一条更短的路去这个邻居
                if (neighborNode == null || newMovementCostToNeighbor < neighborNode.gCost)
                {
                    if (neighborNode == null)
                    {
                        neighborNode = new PathNode(neighborPos);
                        openList.Add(neighborNode);
                    }

                    // 更新邻居的数据
                    neighborNode.gCost = newMovementCostToNeighbor;
                    neighborNode.hCost = GetManhattanDistance(neighborPos, endPos);
                    neighborNode.parent = currentNode; // 认贼作父，标记来时的路
                }
            }
        }

        // 如果开启列表空了都没找到终点，说明死路一条
        return new List<Vector2Int>();
    }

    // 辅助方法：获取上下左右四个邻居坐标
    private static List<Vector2Int> GetNeighbors(Vector2Int current)
    {
        return new List<Vector2Int>
        {
            new Vector2Int(current.x, current.y + 1), // 上
            new Vector2Int(current.x, current.y - 1), // 下
            new Vector2Int(current.x - 1, current.y), // 左
            new Vector2Int(current.x + 1, current.y)  // 右
        };
    }

    // 辅助方法：计算曼哈顿距离（水平距离 + 垂直距离）
    private static int GetManhattanDistance(Vector2Int posA, Vector2Int posB)
    {
        int dstX = Mathf.Abs(posA.x - posB.x);
        int dstY = Mathf.Abs(posA.y - posB.y);
        // 为了和 G 值的刻度匹配，走一格算 10 代价
        return (dstX + dstY) * 10;
    }

    // 辅助方法：顺藤摸瓜回溯整条路径
    private static List<Vector2Int> RetracePath(PathNode startNode, PathNode endNode)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        PathNode currentNode = endNode;

        while (currentNode != startNode)
        {
            path.Add(currentNode.pos);
            currentNode = currentNode.parent;
        }

        path.Reverse(); // 因为是从终点往回找的，所以要反转一下列表
        return path;
    }
}