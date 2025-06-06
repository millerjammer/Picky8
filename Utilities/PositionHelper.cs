using MS.WindowsAPICodePack.Internal;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;

namespace Picky8.Utilities
{
    public static class PositionHelper
    {
        public static Position3D? GetCardinalPosition(List<Position3D> positions, int xDir, int yDir)
        {
            /****************************************************************************
             * Given a 3x3 matrix of positions, a current position and x, y this will
             * return the closest cardinal position.  North would be x=0, y=1
             * Southeast would be 1, -1 and so on
             * **************************************************************************/

            if (positions == null || positions.Count == 0)
                return null; // w ArgumentException("positions list is empty.");

            // Step 1: Identify the center position (the one closest to the average)
            var avgX = positions.Average(p => p.X);
            var avgY = positions.Average(p => p.Y);
            var center = positions.OrderBy(p => Math.Pow(p.X - avgX, 2) + Math.Pow(p.Y - avgY, 2)).First();

            // Step 2: Filter out the center from candidates
            var candidates = positions.Where(p => p != center).ToList();

            // Step 3: Find the best match in the specified direction
            Position3D best = null;
            double bestScore = double.MaxValue;

            foreach (var p in candidates)
            {
                double dx = p.X - center.X;
                double dy = p.Y - center.Y;

                // Normalize direction of candidate
                double length = Math.Sqrt(dx * dx + dy * dy);
                if (length == 0)
                    continue;

                double ndx = dx / length;
                double ndy = dy / length;

                // Normalize target direction
                double tdx = xDir;
                double tdy = yDir;
                double targetLength = Math.Sqrt(tdx * tdx + tdy * tdy);
                if (targetLength == 0)
                {
                    // direction (0, 0) means "return the center"
                    return center;
                }

                tdx /= targetLength;
                tdy /= targetLength;

                // Use angle or dot product to score direction closeness
                double dot = ndx * tdx + ndy * tdy;
                double score = -dot; // we want the highest dot (closest direction), so invert for lowest score

                if (score < bestScore)
                {
                    bestScore = score;
                    best = p;
                }
            }

            // If somehow no best was found, return the center
            return best ?? center;
        }
    }
}

