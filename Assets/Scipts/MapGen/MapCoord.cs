using System;


namespace peter28.Tools.MapGeneration
{
    public class MapCoord : IComparable<MapCoord>
    {
        public int col;
        public int row;


        public MapCoord(int col, int row)
        {
            this.col = col;
            this.row = row;
        }

        public static bool operator ==(MapCoord first, MapCoord second)
        {
            return first.Equals(second);
        }

        public static bool operator !=(MapCoord first, MapCoord second)
        {
            return !(first == second);
        }

        public bool Equals(MapCoord other)
        {
            if (col == other.col)
            {
                return row == other.row;
            }
            return false;
        }

        public override bool Equals(object obj)
        {
            if (obj is MapCoord other)
            {
                return Equals(other);
            }
            return false;
        }

        public override int GetHashCode()
        {
            return (col, row).GetHashCode();
        }

        public int CompareTo(MapCoord other)
        {
            return (col, row).CompareTo((other.col, other.row));
        }

        public override string ToString()
        {
            return $"MapCoord ({col}, {row})";
        }
    }
}
