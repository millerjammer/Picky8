using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Picky8.Utilities
{
    public class SheetContactResult
    {
        public bool Found { get; set; }
        public double ContactX { get; set; }
        public double ContactY { get; set; }
        public double ShadowX { get; set; }
        public double ShadowY { get; set; }
        public double ContactArea { get; set; }
        public double ShadowArea { get; set; }
        public OpenCvSharp.Point[] ContactContour { get; set; }
    }

    public static class SheetContactDetector
    {
        /* The up camera looks at the underside of the sheet. The contact patch is the
         * darkest compact blob. The tip shadow is the larger, softer dark region. */
        public static SheetContactResult Detect(Mat image)
        {
            var result = new SheetContactResult();
            if (image == null || image.Empty())
                return result;

            using Mat gray = new Mat();
            if (image.Channels() == 1)
                image.CopyTo(gray);
            else
                Cv2.CvtColor(image, gray, ColorConversionCodes.BGR2GRAY);

            using Mat blur = new Mat();
            Cv2.GaussianBlur(gray, blur, new OpenCvSharp.Size(5, 5), 0);

            double contactLevel = Percentile(blur, 0.04);
            double shadowLevel = Percentile(blur, 0.18);
            using Mat contactMask = new Mat();
            using Mat shadowMask = new Mat();
            Cv2.Threshold(blur, contactMask, contactLevel, 255, ThresholdTypes.BinaryInv);
            Cv2.Threshold(blur, shadowMask, shadowLevel, 255, ThresholdTypes.BinaryInv);

            var contact = BestBlob(contactMask, blur, preferDarkest: true, minArea: 6, maxArea: 900);
            var shadow = BestBlob(shadowMask, blur, preferDarkest: false, minArea: 20, maxArea: 20000);
            if (contact == null)
                return result;

            result.Found = true;
            result.ContactX = contact.Value.x;
            result.ContactY = contact.Value.y;
            result.ContactArea = contact.Value.area;
            result.ContactContour = contact.Value.contour;
            if (shadow != null)
            {
                result.ShadowX = shadow.Value.x;
                result.ShadowY = shadow.Value.y;
                result.ShadowArea = shadow.Value.area;
            }
            else
            {
                result.ShadowX = result.ContactX;
                result.ShadowY = result.ContactY;
            }
            return result;
        }

        private static (double x, double y, double area, OpenCvSharp.Point[] contour)? BestBlob(Mat mask, Mat gray, bool preferDarkest, double minArea, double maxArea)
        {
            Cv2.FindContours(mask, out OpenCvSharp.Point[][] contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);
            (double x, double y, double area, OpenCvSharp.Point[] contour)? best = null;
            double bestScore = preferDarkest ? double.MaxValue : -1;
            double cx = gray.Cols / 2.0;
            double cy = gray.Rows / 2.0;
            foreach (var contour in contours)
            {
                double area = Cv2.ContourArea(contour);
                if (area < minArea || area > maxArea)
                    continue;
                var moments = Cv2.Moments(contour);
                if (Math.Abs(moments.M00) < 1e-6)
                    continue;
                double x = moments.M10 / moments.M00;
                double y = moments.M01 / moments.M00;
                double dist = Math.Sqrt(((x - cx) * (x - cx)) + ((y - cy) * (y - cy)));
                if (dist > Math.Min(gray.Cols, gray.Rows) * 0.45)
                    continue;
                double score;
                if (preferDarkest)
                {
                    using Mat blob = Mat.Zeros(gray.Size(), MatType.CV_8UC1);
                    Cv2.DrawContours(blob, new[] { contour }, -1, Scalar.White, -1);
                    score = Cv2.Mean(gray, blob).Val0 + (dist * 0.01);
                    if (score < bestScore)
                    {
                        bestScore = score;
                        best = (x, y, area, contour);
                    }
                }
                else
                {
                    score = area;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = (x, y, area, contour);
                    }
                }
            }
            return best;
        }

        private static double Percentile(Mat gray, double fraction)
        {
            var values = new List<byte>();
            var indexer = gray.GetGenericIndexer<byte>();
            int step = Math.Max(1, (gray.Rows * gray.Cols) / 4000);
            int i = 0;
            for (int y = 0; y < gray.Rows; y++)
            {
                for (int x = 0; x < gray.Cols; x++)
                {
                    if ((i++ % step) == 0)
                        values.Add(indexer[y, x]);
                }
            }
            values.Sort();
            int index = Math.Clamp((int)(values.Count * fraction), 0, values.Count - 1);
            return values[index];
        }
    }
}
