using OpenCvSharp;
using System;

namespace Picky8.Utilities
{
    public class CalibrationOverlay
    {
        public bool Active { get; set; }
        public bool Found { get; set; }
        public bool DownCamera { get; set; }
        public string StepName { get; set; }
        public double ContactX { get; set; }
        public double ContactY { get; set; }
        public double ShadowX { get; set; }
        public double ShadowY { get; set; }
        public double ContactArea { get; set; }
        public OpenCvSharp.Point[] Contour { get; set; }
        public double CommandedX { get; set; }
        public double CommandedY { get; set; }
        public string OffsetSource { get; set; }
        public string NotFoundText { get; set; }
        public double BestScore { get; set; }
        public double BestX { get; set; }
        public double BestY { get; set; }
        public DateTime HoldUntilUtc { get; set; }
        public double TemplateWidth { get; set; }
        public double TemplateHeight { get; set; }
        public int RoiX { get; set; }
        public int RoiY { get; set; }
        public int RoiWidth { get; set; }
        public int RoiHeight { get; set; }
        public double MatchScore { get; set; }

        public CalibrationOverlay Clone()
        {
            return (CalibrationOverlay)MemberwiseClone();
        }
    }

    public static class CalibrationOverlayPainter
    {
        public static void Draw(Mat image, CalibrationOverlay overlay)
        {
            if (image == null || image.Empty() || overlay == null || !overlay.Active)
                return;
            if (overlay.HoldUntilUtc != DateTime.MinValue && DateTime.UtcNow > overlay.HoldUntilUtc)
            {
                overlay.Active = false;
                return;
            }

            int cx = image.Cols / 2;
            int cy = image.Rows / 2;
            Cv2.DrawMarker(image, new OpenCvSharp.Point(cx, cy), new Scalar(0, 0, 255), MarkerTypes.Cross, 40, 1);

            if (!overlay.Found)
            {
                string missing = string.IsNullOrWhiteSpace(overlay.NotFoundText) ? "No contact found" : overlay.NotFoundText;
                Cv2.PutText(image, missing, new OpenCvSharp.Point(16, 28), HersheyFonts.HersheySimplex, 0.7, new Scalar(0, 0, 255), 2);
                if (overlay.BestScore > 0)
                {
                    Cv2.DrawMarker(image, new OpenCvSharp.Point((int)overlay.BestX, (int)overlay.BestY), new Scalar(0, 0, 255), MarkerTypes.TiltedCross, 18, 1);
                    Cv2.PutText(image, string.Format("best {0:F3} at {1:F0},{2:F0}", overlay.BestScore, overlay.BestX, overlay.BestY), new OpenCvSharp.Point(16, 52), HersheyFonts.HersheySimplex, 0.5, new Scalar(0, 0, 255), 1);
                }
                return;
            }

            var contact = new OpenCvSharp.Point((int)Math.Round(overlay.ContactX), (int)Math.Round(overlay.ContactY));
            if (overlay.Contour != null && overlay.Contour.Length > 2)
                Cv2.DrawContours(image, new[] { overlay.Contour }, -1, new Scalar(0, 255, 0), 1);

            if (overlay.DownCamera)
            {
                Cv2.DrawMarker(image, contact, new Scalar(0, 255, 0), MarkerTypes.Cross, 24, 2);
                Cv2.Circle(image, contact, 16, new Scalar(0, 255, 0), 2);
                Cv2.ArrowedLine(image, new OpenCvSharp.Point(cx, cy), contact, new Scalar(0, 255, 255), 2);
                string label = string.Format(
                    "{0} mark {1:F1},{2:F1}  cmd XY {3:F3},{4:F3}  {5}",
                    overlay.StepName, overlay.ContactX, overlay.ContactY, overlay.CommandedX, overlay.CommandedY, overlay.OffsetSource);
                Cv2.PutText(image, label, new OpenCvSharp.Point(12, 28), HersheyFonts.HersheySimplex, 0.45, new Scalar(0, 255, 0), 1);
                return;
            }

            if (overlay.RoiWidth > 0 && overlay.RoiHeight > 0)
                Cv2.Rectangle(image, new OpenCvSharp.Rect(overlay.RoiX, overlay.RoiY, overlay.RoiWidth, overlay.RoiHeight), new Scalar(255, 180, 0), 1);
            if (overlay.TemplateWidth > 0 && overlay.TemplateHeight > 0)
            {
                int left = (int)Math.Round(overlay.ContactX - (overlay.TemplateWidth / 2.0));
                int top = (int)Math.Round(overlay.ContactY - (overlay.TemplateHeight / 2.0));
                Cv2.Rectangle(image, new OpenCvSharp.Rect(left, top, (int)overlay.TemplateWidth, (int)overlay.TemplateHeight), new Scalar(0, 255, 0), 2);
            }
            Cv2.DrawMarker(image, contact, new Scalar(0, 255, 0), MarkerTypes.Cross, 22, 2);
            string upLabel = string.Format(
                "{0} tip {1:F1},{2:F1} score {3:F3}",
                overlay.StepName, overlay.ContactX, overlay.ContactY, overlay.MatchScore);
            Cv2.PutText(image, upLabel, new OpenCvSharp.Point(12, 28), HersheyFonts.HersheySimplex, 0.45, new Scalar(0, 255, 0), 1);
        }
    }
}
