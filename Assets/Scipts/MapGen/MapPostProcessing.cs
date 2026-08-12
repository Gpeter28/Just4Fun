using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using Unity.VisualScripting;

namespace peter28.Tools.MapGeneration
{
    public static class MapPostProcessing
    {
        public static MapPoint?[,] CenterGrid(MapPoint?[,] grid)
        {
            int col = grid.GetLength(0);
            int row = grid.GetLength(1);

            bool isTooRight = IsColumnEmpty(grid, 0) && IsColumnEmpty(grid, 1);
            bool isTooLeft = IsColumnEmpty(grid, col - 1) && IsColumnEmpty(grid, col - 2);

            int isBalance = 0;

            if (isTooRight && !isTooLeft)
            {
                isBalance = -1;
            }
            else if (!isTooRight && isTooLeft)
            {
                isBalance = 1;
            }

            if (isBalance == 0)
                return grid;

            // TooLeft (右边两个00)
            if (isBalance > 0)
            {
                for (int i = 0; i < row; i++)
                {
                    for (int newCol = col - 1; newCol >= 0; newCol--)
                    {
                        MapPoint mapPoint = grid[newCol, i];
                        grid[newCol, i] = null;
                        // 往对应的方向移动
                        int num3 = newCol + isBalance;
                        if (num3 < col)
                        {
                            grid[num3, i] = mapPoint;
                            if (mapPoint != null)
                            {
                                mapPoint.coord.col = num3;
                            }
                        }
                    }
                }
            }
            else
            {
                for (int j = 0; j < row; j++)
                {
                    for (int k = 0; k < col; k++)
                    {
                        MapPoint mapPoint2 = grid[k, j];
                        grid[k, j] = null;
                        int num4 = k + isBalance;
                        if (num4 >= 0)
                        {
                            grid[num4, j] = mapPoint2;
                            if (mapPoint2 != null)
                            {
                                mapPoint2.coord.col = num4;
                            }
                        }
                    }
                }
            }
            return grid;
        }

        // 拉直


        //  3     3                                      2
        // 2      3                                          4
        //  3     3   这种拉到 3 3 3                       3          往左一格

        public static MapPoint?[,] StraightenPaths(MapPoint?[,] grid)
        {
            int columnCount = grid.GetLength(0);
            int rowCount = grid.GetLength(1);

            for (int row = 0; row < rowCount; row++)
            {
                for (int column = 0; column < columnCount; column++)
                {
                    MapPoint node = grid[column, row];
                    if (node == null || node.parents.Count != 1 || node.Children.Count != 1)
                    {
                        continue;
                    }

                    MapPoint parent = node.parents.First();
                    MapPoint child = node.Children.First();
                    bool protrudesLeft =
                        node.coord.col < parent.coord.col &&
                        node.coord.col < child.coord.col;
                    bool protrudesRight =
                        node.coord.col > parent.coord.col &&
                        node.coord.col > child.coord.col;

                    if (protrudesLeft && column < columnCount - 1)
                    {
                        int targetColumn = column + 1;
                        if (grid[targetColumn, row] != null)
                        {
                            continue;
                        }

                        node.coord.col = targetColumn;
                        grid[column, row] = null;
                        grid[targetColumn, row] = node;
                    }

                    if (protrudesRight && column > 0)
                    {
                        int targetColumn = column - 1;
                        if (grid[targetColumn, row] == null)
                        {
                            node.coord.col = targetColumn;
                            grid[column, row] = null;
                            grid[targetColumn, row] = node;
                        }
                    }
                }
            }
            return grid;
        }

        private static bool IsColumnEmpty(MapPoint?[,] grid, int col)
        {
            int length = grid.GetLength(1);
            for (int i = 0; i < length; i++)
            {
                if (grid[col, i] != null)
                {
                    return false;
                }
            }
            return true;
        }

        public static MapPoint?[,] SpreadAdjaceentMapPoints(MapPoint?[,] grid)
        {
            int columnCount = grid.GetLength(0);
            int row = grid.GetLength(1);

            for (int i = 0; i < row; ++i)
            {
                List<MapPoint> rowNodes = new List<MapPoint>(row);
                for (int j = 0; j < columnCount; ++j)
                {
                    MapPoint point = grid[j, i];
                    if (point != null)
                        rowNodes.Add(point);
                }

                bool hasMoved = false;

                do
                {
                    hasMoved = false;

                    foreach (MapPoint node in rowNodes)
                    {
                        // 当前节点所在列。
                        int currentColumn = node.coord.col;

                        // 同时满足所有父节点、子节点连线约束的可移动列。
                        HashSet<int> allowedColumns = GetAllowedPositions(node, columnCount);

                        // 当前列到同一行其他节点的最小距离。
                        int currentGap = ComputeGap(currentColumn, rowNodes, node);

                        // 当前找到的最佳目标列及其间距。
                        int bestColumn = currentColumn;
                        int bestGap = currentGap;

                        // 选择能拉开节点间距的合法空列。
                        foreach (int candidateColumn in allowedColumns)
                        {
                            bool isDifferentColumn = candidateColumn != currentColumn;
                            bool isAvailable =
                                grid[candidateColumn, i] == null ||
                                grid[candidateColumn, i] == node;

                            if (!isDifferentColumn || !isAvailable)
                            {
                                continue;
                            }

                            int candidateGap = ComputeGap(candidateColumn, rowNodes, node);

                            if (candidateGap > bestGap)
                            {
                                bestColumn = candidateColumn;
                                bestGap = candidateGap;
                            }
                        }

                        if (bestColumn == currentColumn)
                            continue;

                        grid[currentColumn, i] = null;
                        grid[bestColumn, i] = node;
                        node.coord.col = bestColumn;
                        hasMoved = true;
                    }
                }
                while (hasMoved);
            }
            return grid;
        }

        // 拿到 两个点的重合
        private static HashSet<int> GetAllowedPositions(MapPoint node, int totalColumns)
        {
            HashSet<int> hashSet = new HashSet<int>(Enumerable.Range(0, totalColumns));
            foreach (MapPoint parent in node.parents)
            {
                hashSet.IntersectWith(GetNeighborAllowedPositions(parent.coord.col, totalColumns));
            }
            foreach (MapPoint child in node.Children)
            {
                hashSet.IntersectWith(GetNeighborAllowedPositions(child.coord.col, totalColumns));
            }
            return hashSet;
        }

        // 比如 子节点3   父节点可以为  2 3 4  同时不能出界
        // 拿到最近的位置
        private static HashSet<int> GetNeighborAllowedPositions(int column, int totalColumns)
        {
            HashSet<int> hashSet = new HashSet<int>(3);
            for (int i = -1; i <= 1; i++)
            {
                int num = column + i;
                if (num >= 0 && num < totalColumns)
                {
                    hashSet.Add(num);
                }
            }
            return hashSet;
        }

        private static int ComputeGap(int candidateCol, List<MapPoint> rowNodes, MapPoint currentNode)
        {
            int num = int.MaxValue;
            foreach (MapPoint rowNode in rowNodes)
            {
                if (rowNode != currentNode)
                {
                    num = Math.Min(num, Math.Abs(candidateCol - rowNode.coord.col));
                }
            }
            if (num != int.MaxValue)
            {
                return num;
            }
            return int.MaxValue;
        }
    }
}

