using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;

public static class PolygonHelper
{
    public static bool Contains(List<Point> polygon, Point testPoint)
    {
        int count = polygon.Count;
        if (count < 3)
            return false; // A valid polygon requires at least 3 points

        bool inside = false;
        for (int i = 0, j = count - 1; i < count; j = i++)
        {
            if (((polygon[i].Y > testPoint.Y) != (polygon[j].Y > testPoint.Y)) &&
                (testPoint.X < (polygon[j].X - polygon[i].X) * (testPoint.Y - polygon[i].Y) / (polygon[j].Y - polygon[i].Y) + polygon[i].X))
            {
                inside = !inside;
            }
        }
        return inside;
    }
}
