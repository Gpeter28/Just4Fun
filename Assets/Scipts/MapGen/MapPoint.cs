using System;
using System.Collections.Generic;

namespace peter28.Tools.MapGeneration
{
    public class MapPoint : IComparable<MapPoint>
    {
        public MapCoord coord;

        private MapPointType pointType;
        public bool CanBeModified = true;

        public readonly HashSet<MapPoint> parents;
        public HashSet<MapPoint> Children { get; }


        // 类似于 (x, y)的表达方式        
        // 用 Row, col 也是一样的
        public MapPoint(int col, int row)
        {
            coord = new MapCoord(col, row);
            parents = new();
            Children = new();
        }

        public void SetMapPointType(MapPointType type)
        {
            pointType = type;
        }

        public void AddChildPoint(MapPoint children)
        {
            Children.Add(children);
            children.parents.Add(this);
        }

        public void RemoveChildPoint(MapPoint child)
        {
            Children.Remove(child);
            child.parents.Remove(this);
        }

        public override string ToString()
        {
            return $"Point[{coord.col},{coord.row}]";
        }

        public int CompareTo(MapPoint other)
        {
            if (other == null)
            {
                return 1;
            }
            return coord.CompareTo(other.coord);
        }
    }
}
