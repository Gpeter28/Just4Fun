using System;
using System.Collections.Generic;
using System.Text;
using Just4Fun.Utils;
using UnityEngine;

namespace peter28.Tools.MapGeneration
{
    public class StandardMap
    {
        private const int DefaultMapWidth = 7;
        private const int DefaultLastRoomRow = 13;

        private readonly MapPoint[,] grid;
        private readonly HashSet<MapPoint> startMapPoints = new();
        private readonly System.Random random = new();

        public int MapWidth => grid.GetLength(0);

        public int LastRoomRow => grid.GetLength(1) - 1;

        public int BossRow => LastRoomRow + 1;

        public MapPoint BossMapPoint { get; }

        public MapPoint StartMapPoint { get; }

        public IReadOnlyCollection<MapPoint> StartMapPoints => startMapPoints;

        public StandardMap()
        {
            grid = new MapPoint[DefaultMapWidth, DefaultLastRoomRow + 1];
            StartMapPoint = new MapPoint(MapWidth / 2, 0);
            BossMapPoint = new MapPoint(MapWidth / 2, BossRow);

            GenerateMap();
            PrintThisMap();

            MapPostProcessing.CenterGrid(grid);
            MapPostProcessing.SpreadAdjaceentMapPoints(grid);
            MapPostProcessing.StraightenPaths(grid);
            PrintThisMap(true);
        }

        private StandardMap(bool testInitializationOnly)
        {
            grid = new MapPoint[DefaultMapWidth, DefaultLastRoomRow + 1];
            StartMapPoint = new MapPoint(MapWidth / 2, 0);
            BossMapPoint = new MapPoint(MapWidth / 2, BossRow);
        }

        public IEnumerable<MapPoint> GetAllPoints()
        {
            yield return StartMapPoint;

            for (int row = 1; row <= LastRoomRow; row++)
            {
                foreach (MapPoint point in GetNodesInRow(row))
                {
                    yield return point;
                }
            }

            yield return BossMapPoint;
        }

        private static void Shuffle<T>(IList<T> list, System.Random sourceRandom)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = sourceRandom.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private void GenerateMap()
        {
            for (int i = 0; i < MapWidth; ++i)
            {
                MapPoint current = GetOrCreatePoint(random.Next(0, MapWidth), 1);

                if (i == 1)
                {
                    while (startMapPoints.Contains(current))
                    {
                        current = GetOrCreatePoint(random.Next(0, MapWidth), 1);
                    }
                }

                startMapPoints.Add(current);
                GenerateOnePath(current);
            }

            foreach (MapPoint node in GetNodesInRow(1))
            {
                StartMapPoint.AddChildPoint(node);
            }

            foreach (MapPoint node in GetNodesInRow(LastRoomRow))
            {
                node.AddChildPoint(BossMapPoint);
            }
        }

        private void GenerateOnePath(MapPoint firstNode)
        {
            MapPoint current = firstNode;

            while (current.coord.row < LastRoomRow)
            {
                MapCoord next = GenerateNextCoord(current);
                MapPoint child = GetOrCreatePoint(next.col, next.row);

                current.AddChildPoint(child);
                current = child;
            }
        }

        private MapCoord GenerateNextCoord(MapPoint current)
        {
            int currentCol = current.coord.col;
            int leftCol = Math.Max(0, currentCol - 1);
            int rightCol = Math.Min(MapWidth - 1, currentCol + 1);

            List<int> directions = new() { -1, 0, 1 };
            Shuffle(directions, random);

            foreach (int direction in directions)
            {
                int targetCol = direction switch
                {
                    -1 => leftCol,
                    0 => currentCol,
                    1 => rightCol,
                    _ => currentCol,
                };

                if (!WouldCrossAnExistingEdge(current, targetCol))
                {
                    return new MapCoord(targetCol, current.coord.row + 1);
                }
            }

            throw new InvalidOperationException(
                "No candidate direction can be used without crossing an existing map edge.");
        }

        private bool WouldCrossAnExistingEdge(MapPoint current, int targetCol)
        {
            int direction = current.coord.col - targetCol;

            if (direction == 0)
            {
                return false;
            }

            MapPoint neighbor = grid[targetCol, current.coord.row];
            if (neighbor == null)
            {
                return false;
            }

            foreach (MapPoint neighborChild in neighbor.Children)
            {
                int neighborDirection = neighborChild.coord.col - neighbor.coord.col;

                if (neighborDirection == direction)
                {
                    return true;
                }
            }

            return false;
        }

        private MapPoint GetOrCreatePoint(int col, int row)
        {
            MapPoint point = grid[col, row];

            if (point != null)
            {
                return point;
            }

            point = new MapPoint(col, row);
            grid[col, row] = point;
            return point;
        }

        private IEnumerable<MapPoint> GetNodesInRow(int row)
        {
            for (int column = 0; column < MapWidth; column++)
            {
                if (grid[column, row] is MapPoint node)
                {
                    yield return node;
                }
            }
        }

        private void PrintThisMap(bool isAfter = false)
        {
            StringBuilder output = new();
            output.AppendLine($"=== Generated Standard Map === IsAfter:{isAfter}");

            for (int row = BossRow; row >= 0; row--)
            {
                output.Append($"Row {row,2}: ");

                for (int column = 0; column < MapWidth; column++)
                {
                    bool hasPoint = row switch
                    {
                        0 => StartMapPoint.coord.col == column,
                        var bossRow when bossRow == BossRow => BossMapPoint.coord.col == column,
                        _ => grid[column, row] != null,
                    };

                    output.Append(hasPoint ? "[O]" : "[ ]");
                }

                output.AppendLine();
            }

            output.AppendLine("Connections:");
            foreach (MapPoint parent in GetAllPoints())
            {
                List<MapPoint> children = new(parent.Children);
                children.Sort();

                foreach (MapPoint child in children)
                {
                    output.AppendLine($"  {parent} -> {child}");
                }
            }

            DebugLogger.UnityLog(output.ToString());
        }

        public static StandardMap TestCreateCenterGridMap(bool testForceLeftHeavy)
        {
            StandardMap testMap = new StandardMap(testInitializationOnly: true);
            testMap.TestGenerateCenterGridMap(testForceLeftHeavy);
            return testMap;
        }

        private void TestGenerateCenterGridMap(bool testForceLeftHeavy)
        {
            int[] testColumns = testForceLeftHeavy
                ? new[] { 0, 2, 4 }
                : new[] { 2, 4, 6 };
            MapPoint[] testPreviousRow = new MapPoint[testColumns.Length];

            for (int row = 1; row <= LastRoomRow; row++)
            {
                for (int index = 0; index < testColumns.Length; index++)
                {
                    MapPoint testPoint = GetOrCreatePoint(testColumns[index], row);

                    if (row == 1)
                    {
                        StartMapPoint.AddChildPoint(testPoint);
                        startMapPoints.Add(testPoint);
                    }
                    else
                    {
                        testPreviousRow[index].AddChildPoint(testPoint);
                    }

                    testPreviousRow[index] = testPoint;
                }
            }

            foreach (MapPoint testLastPoint in testPreviousRow)
            {
                testLastPoint.AddChildPoint(BossMapPoint);
            }

            TestPrintCenterGridMap("Before CenterGrid", testForceLeftHeavy);
            MapPostProcessing.CenterGrid(grid);
            TestPrintCenterGridMap("After CenterGrid", testForceLeftHeavy);
        }

        private void TestPrintCenterGridMap(string testPhase, bool testForceLeftHeavy)
        {
            StringBuilder testOutput = new();
            string testBias = testForceLeftHeavy ? "LeftHeavy" : "RightHeavy";
            testOutput.AppendLine($"=== Test CenterGrid | {testPhase} | {testBias} ===");

            for (int row = LastRoomRow; row >= 1; row--)
            {
                testOutput.Append($"Row {row,2}: ");

                for (int column = 0; column < MapWidth; column++)
                {
                    testOutput.Append(grid[column, row] != null ? "[O]" : "[ ]");
                }

                testOutput.AppendLine();
            }

            DebugLogger.UnityLog(testOutput.ToString());
        }
    }
}
