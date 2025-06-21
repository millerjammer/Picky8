using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Picky8.Utilities
{
    public class CircleFitResult
    {
        public double CenterX { get; }
        public double CenterY { get; }
        public double Radius { get; }

        public CircleFitResult(double cx, double cy, double radius)
        {
            CenterX = cx;
            CenterY = cy;
            Radius = radius;
        }

        public (double X, double Y) GetPointAtAngleDeg(double angleDeg)
        {
            double rad = angleDeg * Math.PI / 180.0;
            double x = CenterX + Radius * Math.Cos(rad);
            double y = CenterY + Radius * Math.Sin(rad);
            return (x, y);
        }
    }

    public static class CircleFitter
    {

        public static CircleFitResult FitCircle(List<Position3D> points, double? outlierThreshold = null)
        {
            if (points == null || points.Count < 3)
                throw new ArgumentException("At least 3 points are required to fit a circle.");

            var workingPoints = new List<Position3D>(points);

            CircleFitResult fit = null;
            bool repeat;
            do
            {
                fit = FitCircleBasic(workingPoints);

                if (outlierThreshold.HasValue)
                {
                    double threshold = outlierThreshold.Value;
                    var distances = workingPoints
                        .Select(p => Math.Abs(Math.Sqrt((p.X - fit.CenterX) * (p.X - fit.CenterX) + (p.Y - fit.CenterY) * (p.Y - fit.CenterY)) - fit.Radius))
                        .ToList();

                    var filtered = workingPoints
                        .Where((p, i) => distances[i] <= threshold)
                        .ToList();

                    repeat = filtered.Count < workingPoints.Count;
                    workingPoints = filtered;

                    if (workingPoints.Count < 3)
                        throw new InvalidOperationException("Too few points remaining after outlier rejection.");
                }
                else
                {
                    repeat = false;
                }

            } while (repeat);

            return fit;
        }

        private static CircleFitResult FitCircleBasic(List<Position3D> points)
        {
            // Algebraic least squares fit
            double sumX = 0, sumY = 0, sumX2 = 0, sumY2 = 0, sumXY = 0;
            double sumX3 = 0, sumY3 = 0, sumXY2 = 0, sumX2Y = 0;
            int n = points.Count;

            foreach (var p in points)
            {
                double x = p.X;
                double y = p.Y;
                double x2 = x * x;
                double y2 = y * y;

                sumX += x;
                sumY += y;
                sumX2 += x2;
                sumY2 += y2;
                sumXY += x * y;
                sumX3 += x2 * x;
                sumY3 += y2 * y;
                sumXY2 += x * y2;
                sumX2Y += x2 * y;
            }

            double C = n * sumX2 - sumX * sumX;
            double D = n * sumXY - sumX * sumY;
            double E = n * sumX3 + n * sumXY2 - (sumX2 + sumY2) * sumX;
            double G = n * sumY2 - sumY * sumY;
            double H = n * sumX2Y + n * sumY3 - (sumX2 + sumY2) * sumY;

            double denominator = 2 * (C * G - D * D);
            if (Math.Abs(denominator) < 1e-10)
                throw new InvalidOperationException("Cannot fit circle — points may be colinear or ill-conditioned.");

            double cx = (E * G - H * D) / denominator;
            double cy = (C * H - D * E) / denominator;

            double radius = points.Average(p => Math.Sqrt((p.X - cx) * (p.X - cx) + (p.Y - cy) * (p.Y - cy)));

            return new CircleFitResult(cx, cy, radius);
        }
    }
}
