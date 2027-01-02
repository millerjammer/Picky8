using OpenCvSharp;
using OpenCvSharp.WpfExtensions;
using Picky8;
using Picky8.Models;
using System.ComponentModel;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Image = System.Windows.Controls.Image;


namespace Picky8
{
    public class CameraModel : INotifyPropertyChanged
    {
        public MachineModel machine { get; set; }

        /* Mats for general availability */
        public Mat CaptureImage { get; set; }
        public Mat ColorImage { get; set; }     //This is the mark-up image
        public Mat GrayImage { get; set; }
        public Mat ThresImage { get; set; }
        public Mat EdgeImage { get; set; }
        public Mat DilatedImage { get; set; }
        public Mat QRDetectImage { get; set; }
        public Mat MatchImage { get; set; }
        public Mat MatchThresholdImage { get; set; }
        public Mat SearchTemplate { get; set; }

        public Mat CircleROI { get; set; }
        public Mat RectangleROI { get; set; }
        public Mat QRImageROI { get; set; }

        /* What we are currently viewing */
        public VisualizationStyle SelectedVisualizationViewItem { get; set; }

        /* What we are currently viewing */
        public ImageProcessingStyle SelectedImagrProcessingStyle { get; set; }

        /* Mats for Part/Template Identification */
        private Mat grayTemplateImage;
        private Mat matchResultImage;

        public PartModel PartToFind { get; set; }

        /* Template Request */
        private bool searchTemplateRequest = false;
        private OpenCvSharp.Rect searchTemplateROI;
        private List<Position3D> searchTemplateResults = new List<Position3D>();
        public bool IsTemplatePreviewActive { get; set; } = false;

        /* QR Request */
        private readonly object _qrZoneResultsLock = new object();
        private List<(string str, OpenCvSharp.Rect pos)> qrZoneResults = new List<(string str, OpenCvSharp.Rect pos)>();

        public bool requestQRDecode = false;
        public bool RequestQRDecode
        {
            get { return requestQRDecode; }
            set { requestQRDecode = value; OnPropertyChanged(nameof(RequestQRDecode)); }
        }

        private Image frameImage; 
        public Image FrameImage
        {
            get { return frameImage; }
            set { frameImage = value; OnPropertyChanged(nameof(FrameImage)); } //Notify listeners
        }

        private CameraSettings settings;
        public CameraSettings Settings
        {
            get { return settings; }
            set { settings = value; settings.ApplySettings(this); OnPropertyChanged(nameof(Settings)); } //Notify listeners
        }

        public Mat selectedViewMat { get; set; }
        private readonly object calibrationOverlayLock = new object();
        private Picky8.Utilities.CalibrationOverlay calibrationOverlay;
        public VideoCapture Capture { get; set; }

        private BackgroundWorker bkgWorker;
        private WriteableBitmap videoBitmap;
        public int CameraIndex { get; private set; }

        public CameraModel(int cameraIndex, MachineModel mm)
        {
            /*---------------------------------------
             * Starts the Camera but does not perform
             * image processing until you issue StartWorker();
             * --------------------------------------*/

            machine = mm;
            CaptureImage = new Mat();
            ColorImage = new Mat();
            GrayImage = new Mat();
            ThresImage = new Mat();
            EdgeImage = new Mat();
            DilatedImage = new Mat();
            QRDetectImage = new Mat();
            MatchImage = new Mat();
            MatchThresholdImage = new Mat();

            Settings = new CameraSettings();
            OpenCapture(cameraIndex);

            grayTemplateImage = new Mat();
            matchResultImage = new Mat();

            Debug.WriteLine("Camera Model Loaded: " + cameraIndex);
        }

        private void OpenCapture(int cameraIndex)
        {
            CameraIndex = cameraIndex;
            Capture = new VideoCapture(cameraIndex, VideoCaptureAPIs.DSHOW); // This is what AMCap uses - problems? verify AMCap works

            if (Capture.IsOpened())
            {
                Debug.WriteLine("Camera Opened Successfully.  Now Loading...");
            }

            // This is your warning - don't change the order of these settings if you need 5M resolution at 15fps us DShow API
            // Perhaps the key was setting MJPG last in the order
            Capture.Set(VideoCaptureProperties.FrameWidth, Constants.CAMERA_FRAME_WIDTH);
            Capture.Set(VideoCaptureProperties.FrameHeight, Constants.CAMERA_FRAME_HEIGHT);
            Capture.Set(VideoCaptureProperties.Fps, Constants.CAMERA_FPS);
            Capture.Set(VideoCaptureProperties.FourCC, OpenCvSharp.VideoWriter.FourCC('M', 'J', 'P', 'G'));

            Debug.WriteLine("-- Capture Settings ----------------------------");
            foreach (VideoCaptureProperties prop in Enum.GetValues(typeof(VideoCaptureProperties)))
            {
                double value = Capture.Get(prop);
                if (value != -1)
                {
                    Debug.WriteLine($"{prop}: {value}");
                }
            }
            Debug.WriteLine("------------------------------------------------");
        }

        public void Reopen(int cameraIndex)
        {
            bool wasRunning = IsWorkerRunning();
            StopWorkerAndWait();
            try
            {
                Capture?.Release();
                Capture?.Dispose();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Camera release failed: " + ex.Message);
            }
            OpenCapture(cameraIndex);
            if (wasRunning)
                StartWorker();
        }

        public void StartWorker()
            /*---------------------------------------
             * Start Image Processing
             * 
             * -------------------------------------*/
        {
            if (bkgWorker == null)
            {
                bkgWorker = new BackgroundWorker { WorkerSupportsCancellation = true };
                bkgWorker.DoWork += Worker_DoWork;
            }

            if (!bkgWorker.IsBusy)
            {
                bkgWorker.RunWorkerAsync();
            }
        }

        public void StopWorker()
        {
            /*---------------------------------------
             * Stop Image Processing
             * 
             * -------------------------------------*/
            if (bkgWorker != null && bkgWorker.WorkerSupportsCancellation)
            {
                bkgWorker.CancelAsync();
            }
        }

        public void StopWorkerAndWait(int timeoutMs = 2000)
        {
            StopWorker();
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (IsWorkerRunning() && DateTime.UtcNow < deadline)
                Thread.Sleep(20);
        }

        public bool IsWorkerRunning()
        {
            return bkgWorker != null && bkgWorker.IsBusy;
        }



        public void CancelAllRequests()
        {
            searchTemplateRequest = false;
            RequestQRDecode = false;
        }


        /* Default Send Notification boilerplate - properties that notify use OnPropertyChanged */
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }



        /*--------------------------------- QR Code ---------------------------------------*/

        public List<(string str, OpenCvSharp.Rect pos)> GetQrZoneResults()
        {
            /*-------------------------------------------------------------------
             * This is a thread-safe method of accessing visible QR codes 
             *
             *------------------------------------------------------------------*/
            lock (_qrZoneResultsLock)
            {
                return new List<(string str, OpenCvSharp.Rect pos)>(qrZoneResults);
            }
        }

        private bool DecodeQRCode(OpenCvSharp.Rect search_roi)
        {
            /*---------------------------------------------------------------------
             * Private function for decoding QR codes
             * By experimentation reduction to .3 is optimal
             * 
             *--------------------------------------------------------------------*/

            Point2f[] currentQRCodePoints;
            try
            {
                using (var detector = new QRCodeDetector())
                {
                    Mat iQRImageROI = new Mat(ThresImage, search_roi);

                    Mat resizedImage = new Mat();
                    Cv2.Resize(iQRImageROI, resizedImage, new OpenCvSharp.Size(0, 0), 0.3, 0.3);

                    // Perform morphology - reducing image size seems to be the best followed by .Open
                    Mat kernel = Cv2.GetStructuringElement(MorphShapes.Rect, new OpenCvSharp.Size(3, 3)); // 3x3 rectangular kernel
                    Cv2.MorphologyEx(resizedImage, QRDetectImage, MorphTypes.Open, kernel);

                    detector.DetectMulti(QRDetectImage, out currentQRCodePoints);
                    lock (_qrZoneResultsLock)
                    {
                        qrZoneResults.Clear();
                    }
                    if (currentQRCodePoints.Length <= 0)
                        return false;

                    detector.DecodeMulti(QRDetectImage, currentQRCodePoints, out string[] decodedTexts);
                    OpenCvSharp.Rect[] rects = QRCodeUtils.ConvertPointsToRects(currentQRCodePoints);
                    // Add the search_roi to return an array of rect referenced to the full frame
                    OpenCvSharp.Rect[] qrs = Array.ConvertAll(rects, rect => new OpenCvSharp.Rect((int)(rect.X / .3) + search_roi.X, (int)(rect.Y / .3) + search_roi.Y, (int)(rect.Width / .3), (int)(rect.Height / .3)));
                    // Store results
                    lock (_qrZoneResultsLock)
                    {
                        for (int i = 0; i < decodedTexts.Length; i++)
                            qrZoneResults.Add((decodedTexts[i], qrs[i]));   // Doesn't appear this will return nulls or zero location
                    }
                    if (qrZoneResults.Count > 0)
                        return true;
                    return false;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error decoding QR code: {ex.Message}");
                return false;
            }
        }

        public List<Position3D> GetTemplateMatches()
        {
            return searchTemplateResults;
        }

        public bool IsTemplateSearchActive()
        {
            return searchTemplateRequest;
        }

        public double LastTemplateScore { get; private set; }
        public double LastTemplateX { get; private set; }
        public double LastTemplateY { get; private set; }
        public string LastTemplatePath { get; private set; }

        public void RequestTemplateSearch(Mat template, OpenCvSharp.Rect roi)
        {
            /*-------------------------------------------------------------------------
             * Entry point for performing a template-based search
             * roi is the area you wanna search - usually the full image
             *------------------------------------------------------------------------*/

            SearchTemplate = template;
            searchTemplateROI = ClampSearchRoi(roi, template);
            searchTemplateResults.Clear();
            searchTemplateRequest = true;

        }

        private bool FindTemplateInImage(Mat template, OpenCvSharp.Rect search_roi, List<Position3D> search_result)
        {
            double x, y;

            try
            {
                if (template == null || template.Empty() || GrayImage == null || GrayImage.Empty())
                    return false;

                search_roi = ClampSearchRoi(search_roi, template);
                if (search_roi.Width < template.Width || search_roi.Height < template.Height)
                    return false;

                // Convert Template to Gray
                Cv2.CvtColor(template, grayTemplateImage, ColorConversionCodes.BGR2GRAY);

                using var roiImage = new Mat(GrayImage, search_roi);

                using var res_32f = new Mat(
                    roiImage.Rows - template.Rows + 1,
                    roiImage.Cols - template.Cols + 1,
                    MatType.CV_32FC1);

                Cv2.MatchTemplate(roiImage, grayTemplateImage, res_32f, TemplateMatchModes.CCoeffNormed);
                Cv2.MinMaxLoc(res_32f, out _, out double maxScore, out _, out OpenCvSharp.Point maxLoc);
                LastTemplateScore = maxScore;
                LastTemplateX = maxLoc.X + search_roi.X;
                LastTemplateY = maxLoc.Y + search_roi.Y;
                LastTemplatePath = "none";

                // Convert result
                res_32f.ConvertTo(MatchImage, MatType.CV_8U, 255.0);

                int size = ((template.Cols + template.Rows) / 4) * 2 + 1;

                using var mImage = new Mat();
                Cv2.AdaptiveThreshold(MatchImage, mImage, 255,
                    AdaptiveThresholdTypes.MeanC,
                    ThresholdTypes.Binary,
                    size,
                    Settings.TemplateThreshold);

                using var kernel = Cv2.GetStructuringElement(MorphShapes.Rect, new OpenCvSharp.Size(10, 10));

                Cv2.MorphologyEx(mImage, MatchThresholdImage, MorphTypes.Dilate, kernel);

                search_result.Clear();

                var circles = Cv2.HoughCircles(
                    MatchThresholdImage,
                    HoughModes.GradientAlt,
                    dp: 1,
                    minDist: 30,
                    param1: Settings.CircleDetectorP1,
                    param2: Settings.CircleDetectorP2,
                    minRadius: 5,
                    maxRadius: 100);

                foreach (var circle in circles)
                {
                    // Match-map coordinates are the top-left of the template. Callers add width/2 and height/2 for the center.
                    x = circle.Center.X + search_roi.X;
                    y = circle.Center.Y + search_roi.Y;
                    search_result.Add(new Position3D(x, y, 0, template.Width, template.Height));
                }

                if (search_result.Count > 0)
                {
                    LastTemplatePath = "hough";
                    return true;
                }

                double minScore = Settings?.TemplateMatchMinScore ?? 0.6;
                if (maxScore >= minScore)
                {
                    search_result.Add(new Position3D(LastTemplateX, LastTemplateY, 0, template.Width, template.Height));
                    LastTemplatePath = "peak";
                    Debug.WriteLine(string.Format("Template peak fallback score {0:F3} at {1:F1},{2:F1}", maxScore, LastTemplateX, LastTemplateY));
                    return true;
                }

                Debug.WriteLine(string.Format("Template not found. Best score {0:F3} at {1:F1},{2:F1}", maxScore, LastTemplateX, LastTemplateY));
                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Exception Find Template: " + ex);
                return false;
            }
        }



        private bool FindTemplateInImage2(Mat template, OpenCvSharp.Rect search_roi, List<Position3D> search_result)
        {
            /****************************************************************************
             * Private function for things based on a Template
             * Returns false if no matches found. Result in pixel, referenced to full frame
             * Returns true if matches found.  List of Position3D is created.
             * x, y, in pixels measured from the 0,0 of the full camera frame to center of match
             * circle. Width and height match the template dimensions.  If you want an 
             * offset you'll need to subtract half the frame.
             *****************************************************************************/

            Mat roiImage = new Mat();
            Mat mImage = new Mat();
            Mat res_32f;
            double x, y;

            try
            {
                // Convert Template to Gray, Resize Gray Image to ROI and create Match Image.
                Cv2.CvtColor(template, grayTemplateImage, OpenCvSharp.ColorConversionCodes.BGR2GRAY);
                roiImage = new Mat(GrayImage, search_roi);
                res_32f = new Mat(roiImage.Rows - template.Rows + 1, roiImage.Cols - template.Cols + 1, MatType.CV_32FC1);
                Cv2.MatchTemplate(roiImage, grayTemplateImage, res_32f, TemplateMatchModes.CCoeffNormed);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Exception Find Template: " + ex.ToString());
                return false;
            };

            /* Show Results - search area only */
            res_32f.ConvertTo(MatchImage, MatType.CV_8U, 255.0);
            int size = ((template.Cols + template.Rows) / 4) * 2 + 1; //force size to be odd
            mImage = new Mat();
            Cv2.AdaptiveThreshold(MatchImage, mImage, 255, AdaptiveThresholdTypes.MeanC, ThresholdTypes.Binary, size, Settings.TemplateThreshold);

            // Perform morphology - reducing image size seems to be the best followed by .Open
            Mat kernel = Cv2.GetStructuringElement(MorphShapes.Rect, new OpenCvSharp.Size(10, 10)); // rectangular kernel
            Cv2.MorphologyEx(mImage, MatchThresholdImage, MorphTypes.Dilate, kernel);


            search_result.Clear();
            CircleSegment[] circles = Cv2.HoughCircles(
                MatchThresholdImage,
                HoughModes.GradientAlt,
                dp: 1,           // Inverse ratio of accumulator resolution
                minDist: 30,     // Minimum distance between circle centers
                param1: Settings.CircleDetectorP1,     // Higher threshold for the Canny edge detector
                param2: Settings.CircleDetectorP2,      // Accumulator threshold for circle detection
                minRadius: 5,    // Minimum circle radius (10px diameter → radius = 5px)
                maxRadius: 100     // Maximum circle radius
            );

            // Create a list of circles referenced to the search area 
            foreach (var circle in circles)
            {
                // Reference to the full frame
                x = circle.Center.X + search_roi.X; y = circle.Center.Y + search_roi.Y;
                search_result.Add(new Position3D(x, y, 0, template.Width, template.Height));
            }

            if (search_result.Count > 0)
                return true;
            return false;
        }


        public void SetCalibrationOverlay(Picky8.Utilities.CalibrationOverlay overlay)
        {
            lock (calibrationOverlayLock)
            {
                calibrationOverlay = overlay;
            }
        }

        public void HoldCalibrationOverlay(TimeSpan hold)
        {
            lock (calibrationOverlayLock)
            {
                if (calibrationOverlay == null || !calibrationOverlay.Active)
                    return;
                calibrationOverlay.HoldUntilUtc = DateTime.UtcNow.Add(hold);
            }
        }

        private void DrawCalibrationOverlay()
        {
            lock (calibrationOverlayLock)
            {
                Picky8.Utilities.CalibrationOverlayPainter.Draw(ColorImage, calibrationOverlay);
            }
        }

        private OpenCvSharp.Rect ClampSearchRoi(OpenCvSharp.Rect roi, Mat template)
        {
            int frameW = GrayImage != null && !GrayImage.Empty() ? GrayImage.Cols : Constants.CAMERA_FRAME_WIDTH;
            int frameH = GrayImage != null && !GrayImage.Empty() ? GrayImage.Rows : Constants.CAMERA_FRAME_HEIGHT;
            int x = Math.Max(0, roi.X);
            int y = Math.Max(0, roi.Y);
            int w = Math.Min(roi.Width, frameW - x);
            int h = Math.Min(roi.Height, frameH - y);
            if (template != null && !template.Empty())
            {
                if (w < template.Width)
                {
                    w = Math.Min(template.Width, frameW);
                    x = Math.Max(0, Math.Min(x, frameW - w));
                }
                if (h < template.Height)
                {
                    h = Math.Min(template.Height, frameH);
                    y = Math.Max(0, Math.Min(y, frameH - h));
                }
            }
            if (w < 1) w = 1;
            if (h < 1) h = 1;
            return new OpenCvSharp.Rect(x, y, w, h);
        }

        public void Dispose()
        {
            bkgWorker.CancelAsync();
        }


        private void Worker_DoWork(object sender, DoWorkEventArgs e)
        {
            /*----------------------------------------------------------------
             * This is the real-time worker - don't abuse it
             * 
             * --------------------------------------------------------------*/

            var worker = (BackgroundWorker)sender;
            while (!worker.CancellationPending)
            {
                try
                {
                    do
                    {
                        Capture.Read(CaptureImage);
                    } while (CaptureImage.Empty());
                    Cv2.CopyTo(CaptureImage, ColorImage);
                    Cv2.CvtColor(CaptureImage, GrayImage, ColorConversionCodes.BGR2GRAY);
                    Cv2.GaussianBlur(GrayImage, GrayImage, new OpenCvSharp.Size(5, 5), 0);
                    Cv2.Threshold(GrayImage, ThresImage, Settings.BinaryThreshold, 255, ThresholdTypes.Binary);
                    Cv2.Canny(ThresImage, EdgeImage, 50, 150, 3);  //50 150 3
                    Cv2.Dilate(EdgeImage, DilatedImage, null, iterations: 2);
                }
                catch (Exception ex)
                {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                }

                if (searchTemplateRequest)
                {
                    bool found = FindTemplateInImage(SearchTemplate, searchTemplateROI, searchTemplateResults);
                    // Always finish the attempt. A miss must clear the request so callers can count it.
                    searchTemplateRequest = false;
                    if (found)
                    {
                        foreach (Position3D pos in searchTemplateResults)
                        {
                            Cv2.Rectangle(ColorImage, pos.GetRect(), new OpenCvSharp.Scalar(0, 255, 0), 2);
                            Cv2.DrawMarker(ColorImage, new OpenCvSharp.Point(pos.GetRect().X + (pos.GetRect().Width / 2), pos.GetRect().Y + (pos.GetRect().Height / 2)), Scalar.DarkOrange, OpenCvSharp.MarkerTypes.Cross, 50, 1);
                        }
                    }
                }
                else if (machine.CurrentArea.Name == Constants.AREA_FEEDER_QR_NAME && RequestQRDecode)
                {
                    Cv2.Rectangle(ColorImage, machine.Cal.GetQRCodeROI(), new OpenCvSharp.Scalar(0, 255, 0), 2);
                    if (DecodeQRCode(machine.Cal.GetQRCodeROI()))
                    {
                        for (int i = 0; i < qrZoneResults.Count; i++)
                            Cv2.Rectangle(ColorImage, qrZoneResults[i].pos, new OpenCvSharp.Scalar(0, 255, 0), 4);
                    }
                }
                else if (machine.CurrentArea.Name == Constants.AREA_FEEDER_QR_NAME || machine.CurrentArea.Name == Constants.AREA_FEEDER_CHANNEL_NAME)
                {
                    if (machine?.SelectedCassette?.SelectedFeeder != null && machine.IsMachineInMotion == false)
                    {
                        /* Draw the pick ROI! We're in the region, not in motion and a feeder is selected */
                        Position3D pickROI = machine.SelectedCassette.SelectedFeeder.GetPickROI();
                        OpenCvSharp.Rect rect = TranslationUtils.ConvertGlobalMMRectToFrameRectPix(pickROI);
                        if (machine?.SelectedCassette?.SelectedFeeder.Part != null && rect != default)
                        {
                            Cv2.Rectangle(ColorImage, rect, new OpenCvSharp.Scalar(255, 0, 0), 4);
                            /* Find Parts */
                            if (FindTemplateInImage(machine?.SelectedCassette?.SelectedFeeder?.Part.tMat, rect, searchTemplateResults))
                            {
                                /* Update data for the next part to pick */
                                Position3D pos_mm = TranslationUtils.ConvertFrameRectPosPixToGlobalMM(searchTemplateResults.OrderBy(pos => pos.Y).FirstOrDefault(), pickROI.Z);
                                if (machine?.SelectedCassette?.SelectedFeeder != null)
                                    machine.SelectedCassette.SelectedFeeder.NextPartOpticalLocation = pos_mm;
                                /* Draw Parts! */
                                foreach (Position3D pos in searchTemplateResults)
                                {
                                    Cv2.Rectangle(ColorImage, pos.GetRect(), new OpenCvSharp.Scalar(0, 255, 0), 2);
                                    Cv2.DrawMarker(ColorImage, new OpenCvSharp.Point(pos.GetRect().X + (pos.GetRect().Width / 2), pos.GetRect().Y + (pos.GetRect().Height / 2)), Scalar.DarkOrange, OpenCvSharp.MarkerTypes.Cross, 50, 1);
                                }
                            }
                        }
                    }
                }

                /* Draw default cursor */
                OpenCvSharp.Cv2.DrawMarker(ColorImage, new OpenCvSharp.Point(ColorImage.Cols / 2, ColorImage.Rows / 2), new OpenCvSharp.Scalar(0, 0, 255), OpenCvSharp.MarkerTypes.Cross, 100, 1);
                DrawCalibrationOverlay();
                App.Current?.Dispatcher?.Invoke(() =>
                {
                    try
                    {
                        if (frameImage != null)
                        {
                            // Replace leaky call with non-leaky call
                            frameImage.Source = MatToWriteableBitmap(selectedViewMat);
                            //frameImage.Source = selectedViewMat.ToWriteableBitmap();
                        }
                    }
                    catch (Exception ex)
                    {
                        //Console.WriteLine("Ouch - Memory Exception: " + ex.ToString());
                    }
                });
                Cv2.WaitKey(1);
            }

            if (worker.CancellationPending)
            {
                e.Cancel = true;
            }
        }
        private WriteableBitmap MatToWriteableBitmap(Mat mat)
        {
            if (mat.Empty())
                return null;

            int width = mat.Width;
            int height = mat.Height;
            int channels = mat.Channels();

            PixelFormat format = channels switch
            {
                1 => PixelFormats.Gray8,
                3 => PixelFormats.Bgr24,
                4 => PixelFormats.Bgra32,
                _ => throw new NotSupportedException("Unsupported Mat format")
            };

            int stride = (int)mat.Step();
            int bufferSize = stride * height;

            // Create once or recreate if size/format changes
            if (videoBitmap == null || videoBitmap.PixelWidth != width || videoBitmap.PixelHeight != height || videoBitmap.Format != format)
            {
                videoBitmap = new WriteableBitmap( width, height, 96, 96, format, null);
            }

            videoBitmap.WritePixels( new Int32Rect(0, 0, width, height), mat.Data, bufferSize, stride);

            return videoBitmap;
        }

    }
}