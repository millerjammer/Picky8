using System;
using System.Collections.Generic;

namespace Picky8.Utilities
{
    public static class UpCamGeometry
    {
        public static double LastMapA { get; private set; }
        public static double LastMapB { get; private set; }
        public static double LastMapC { get; private set; }
        public static double LastMapD { get; private set; }

        public static bool FitScaleAndRotation(
            IList<(double machineX, double machineY, double pixX, double pixY)> samples,
            out double mmPerPixX,
            out double mmPerPixY,
            out double rotationDeg,
            out double residualMm)
        {
            mmPerPixX = 0;
            mmPerPixY = 0;
            rotationDeg = 0;
            residualMm = 0;
            if (samples == null || samples.Count < 3)
                return false;

            // Fit machine delta = M * pixel delta, using the first sample as the origin.
            double originMx = samples[0].machineX;
            double originMy = samples[0].machineY;
            double originPx = samples[0].pixX;
            double originPy = samples[0].pixY;

            double sxx = 0, sxy = 0, syy = 0;
            double sxMx = 0, syMx = 0, sxMy = 0, syMy = 0;
            int n = 0;
            for (int i = 1; i < samples.Count; i++)
            {
                double px = samples[i].pixX - originPx;
                double py = samples[i].pixY - originPy;
                double mx = samples[i].machineX - originMx;
                double my = samples[i].machineY - originMy;
                sxx += px * px;
                sxy += px * py;
                syy += py * py;
                sxMx += px * mx;
                syMx += py * mx;
                sxMy += px * my;
                syMy += py * my;
                n++;
            }
            if (n < 2)
                return false;

            double det = (sxx * syy) - (sxy * sxy);
            if (Math.Abs(det) < 1e-6)
                return false;

            // M maps pixels to machine mm.
            double a = ((sxMx * syy) - (syMx * sxy)) / det;
            double b = ((syMx * sxx) - (sxMx * sxy)) / det;
            double c = ((sxMy * syy) - (syMy * sxy)) / det;
            double d = ((syMy * sxx) - (sxMy * sxy)) / det;
            LastMapA = a;
            LastMapB = b;
            LastMapC = c;
            LastMapD = d;

            mmPerPixX = Math.Sqrt((a * a) + (c * c));
            mmPerPixY = Math.Sqrt((b * b) + (d * d));
            rotationDeg = Math.Atan2(c, a) * 180.0 / Math.PI;

            double sumSq = 0;
            int count = 0;
            for (int i = 1; i < samples.Count; i++)
            {
                double px = samples[i].pixX - originPx;
                double py = samples[i].pixY - originPy;
                double predX = (a * px) + (b * py);
                double predY = (c * px) + (d * py);
                double ex = predX - (samples[i].machineX - originMx);
                double ey = predY - (samples[i].machineY - originMy);
                sumSq += (ex * ex) + (ey * ey);
                count++;
            }
            residualMm = count == 0 ? 0 : Math.Sqrt(sumSq / count);
            return mmPerPixX > 0.0001 && mmPerPixY > 0.0001;
        }

        public static bool TryPixelDeltaToMachineMm(double pixDx, double pixDy, CalibrationModel cal, out double machineX, out double machineY, out string warning)
        {
            warning = null;
            if (cal.UpCamPixelMapSaved)
            {
                machineX = (cal.UpCamMapA * pixDx) + (cal.UpCamMapB * pixDy);
                machineY = (cal.UpCamMapC * pixDx) + (cal.UpCamMapD * pixDy);
                return true;
            }

            double scaleX = cal.MMPerPixUpCam.X > 0 ? cal.MMPerPixUpCam.X : Constants.DEFAULT_UPCAM_MM_PER_PIXEL;
            double scaleY = cal.MMPerPixUpCam.Y > 0 ? cal.MMPerPixUpCam.Y : Constants.DEFAULT_UPCAM_MM_PER_PIXEL;
            if (cal.UpCamRotationSaved)
            {
                double rad = cal.UpCamRotationDeg * Math.PI / 180.0;
                double cos = Math.Cos(rad);
                double sin = Math.Sin(rad);
                machineX = (pixDx * scaleX * cos) - (pixDy * scaleY * sin);
                machineY = (pixDx * scaleX * sin) + (pixDy * scaleY * cos);
                warning = "Up-camera pixel map was rebuilt from saved scale and rotation.";
                return true;
            }

            // Legacy up-camera mapping: image +X is machine -Y, image +Y is machine +X.
            machineX = pixDy * scaleY;
            machineY = -pixDx * scaleX;
            warning = "Up-camera scale is not saved. Using DEFAULT_UPCAM_MM_PER_PIXEL and the legacy axis mapping.";
            return true;
        }

        public static (double xMm, double yMm) PixelOffsetToMachineMm(double pixX, double pixY, CalibrationModel cal)
        {
            double px = pixX - (Constants.CAMERA_FRAME_WIDTH / 2.0);
            double py = pixY - (Constants.CAMERA_FRAME_HEIGHT / 2.0);
            double scaleX = cal.MMPerPixUpCam.X > 0 ? cal.MMPerPixUpCam.X : Constants.DEFAULT_UPCAM_MM_PER_PIXEL;
            double scaleY = cal.MMPerPixUpCam.Y > 0 ? cal.MMPerPixUpCam.Y : Constants.DEFAULT_UPCAM_MM_PER_PIXEL;
            if (!cal.UpCamRotationSaved)
            {
                // Legacy up-camera mapping: image +X is machine -Y, image +Y is machine +X.
                return (py * scaleY, -px * scaleX);
            }

            double rad = cal.UpCamRotationDeg * Math.PI / 180.0;
            double cos = Math.Cos(rad);
            double sin = Math.Sin(rad);
            double x = (px * scaleX * cos) - (py * scaleY * sin);
            double y = (px * scaleX * sin) + (py * scaleY * cos);
            return (x, y);
        }
    }
}
