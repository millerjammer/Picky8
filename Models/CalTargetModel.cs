using Newtonsoft.Json;
using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows.Input;
using Picky8.Dialogs;
using Picky8.ViewModels;
using System.Windows;
using Picky8.Models;
using Picky8.Utilities;
using System.Reflection.PortableExecutable;


namespace Picky8
{
    public class CalTargetModel : INotifyPropertyChanged
    {
        /* Physical properties of the Target */
        public static double GRID_DEFAULT_X_MM = 21.2;
        public static double GRID_DEFAULT_Y_MM = 32.4;
        public static double GRID_SPACING_X_MM = 90;
        public static double GRID_SPACING_Y_MM = 150;
                
        public static double LOWER_GRID_Z_OFFSET_FROM_DECK_MM = 5;
        public static double UPPER_GRID_Z_OFFSET_FROM_DECK_MM = 20;

        public static double OPTICAL_GRID_X_MM = 10;
        public static double OPTICAL_GRID_Y_MM = 10;
        public static double OPTICAL_GRID_RADIUS_MM = 1.5;

        public static double UPPER_PAD_DEFAULT_X_MM = 5.6;
        public static double UPPER_PAD_DEFAULT_Y_MM = 32.6;
        public static double UPPER_LOWER_PAD_Z_MM = 10.0;

        public static double LOWER_PAD_DEFAULT_X_MM = 5.6;
        public static double LOWER_PAD_DEFAULT_Y_MM = 52.6;

        public static double STEP_SPACING_X_MM = 13;
        public static double STEP_SPACING_Y_MM = 0;
        public static double STEP_SPACING_Z_MM = 5;
        public static double STEP_COUNT = 5;


        /* Upper and Lower Resolution Targets */
        [JsonIgnore]
        private Mat upperTemplate;
        [JsonIgnore]
        private Mat lowerTemplate;
        [JsonIgnore]
        private Mat gridTemplate;

        private Position3D actualLocUpper;
        public Position3D ActualLocUpper
        {
            get { return actualLocUpper;  }
            set { actualLocUpper = value; OnPropertyChanged(nameof(ActualLocUpper)); }
        }

        private Position3D actualLocLower;
        public Position3D ActualLocLower
        {
            get { return actualLocLower; }
            set { actualLocLower = value; OnPropertyChanged(nameof(ActualLocLower)); }
        }

        private Position3D gridOrigin = new Position3D(GRID_DEFAULT_X_MM, GRID_DEFAULT_Y_MM, 0, GRID_SPACING_X_MM, GRID_SPACING_Y_MM);
        public Position3D GridOrigin
        {
            get { return gridOrigin; }
            set { gridOrigin = value; OnPropertyChanged(nameof(GridOrigin)); }
        }

        private Position3D upperPad = new Position3D(UPPER_PAD_DEFAULT_X_MM, UPPER_PAD_DEFAULT_Y_MM);
        public Position3D UpperPad
        {
            get { return upperPad; }
            set { upperPad = value; OnPropertyChanged(nameof(UpperPad)); }
        }

        private Position3D lowerPad = new Position3D(LOWER_PAD_DEFAULT_X_MM, LOWER_PAD_DEFAULT_Y_MM);
        public Position3D LowerPad
        {
            get { return lowerPad; }
            set { lowerPad = value; OnPropertyChanged(nameof(LowerPad)); }
        }

        private Position3D grid00 { get; set; }
        private Position3D grid11 { get; set; }
        private Position3D grid10 { get; set; }
        private Position3D grid01 { get; set; }
        // Create list of positions - inline
        private List<Position3D> zStepActual = Enumerable.Range(0, 10).Select(_ => new Position3D()).ToList();

        private string upperTemplateFileName;
        public string UpperTemplateFileName
        {
            get { return upperTemplateFileName; }
            set { upperTemplateFileName = value; OnPropertyChanged(nameof(UpperTemplateFileName)); }
        }

        private string lowerTemplateFileName;
        public string LowerTemplateFileName
        {
            get { return lowerTemplateFileName; }
            set { lowerTemplateFileName = value; OnPropertyChanged(nameof(LowerTemplateFileName)); }
        }

        private string gridTemplateFileName;
        public string GridTemplateFileName
        {
            get { return gridTemplateFileName; }
            set { gridTemplateFileName = value; OnPropertyChanged(nameof(GridTemplateFileName)); }
        }

        public CameraSettings upperSettings { get; set; }   
        public CameraSettings lowerSettings { get; set; }
        public CameraSettings gridSettings { get; set; }

        public CalTargetModel()
        {
        }

        public ICommand SetUpperCalTargetCommand { get { return new RelayCommand(SetUpperCalTarget); } }
        public void SetUpperCalTarget()
        {
            MachineModel machine = MachineModel.Instance;
            ActualLocUpper = new Position3D(machine.Current.X, machine.Current.Y);
            upperSettings = machine.downCamera.Settings.Clone();
            UpperTemplateFileName = SetCalTarget(machine, upperTemplate);
        }

        public ICommand SetLowerCalTargetCommand { get { return new RelayCommand(SetLowerCalTarget); } }
        public void SetLowerCalTarget()
        {
            MachineModel machine = MachineModel.Instance;
            ActualLocLower = new Position3D(machine.Current.X, machine.Current.Y);
            lowerSettings = machine.downCamera.Settings.Clone();
            LowerTemplateFileName = SetCalTarget(machine, lowerTemplate);
        }

        public ICommand SetGridCalTargetCommand { get { return new RelayCommand(SetGridCalTarget); } }
        public void SetGridCalTarget()
        {
            MachineModel machine = MachineModel.Instance;
            GridOrigin.X = machine.Current.X; GridOrigin.Y = machine.Current.Y;
            gridSettings = machine.downCamera.Settings.Clone();
            GridTemplateFileName = SetCalTarget(machine, gridTemplate);
        }
                       
        private string SetCalTarget(MachineModel machine, Mat template) { 
        /*---------------------------------------------------------------
         * Private routine for saving calibration template template and gridOrigin
         * Don't call here directly. ROI is centered in frame
         * -------------------------------------------------------------*/
                             
            int width = (Constants.CAMERA_FRAME_WIDTH / 6);
            int height = (Constants.CAMERA_FRAME_HEIGHT / 6);
            int x = (Constants.CAMERA_FRAME_WIDTH / 2) - (width / 2);
            int y = (Constants.CAMERA_FRAME_HEIGHT / 2) - (height / 2);

            OpenCvSharp.Rect roi = new OpenCvSharp.Rect(x, y, width, height);
            template = new Mat(machine.downCamera.ColorImage, roi);
                 
            // Write Part template to file
            DateTime now = DateTime.Now;
            string appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Constants.APPLICATION_FOLDER_NAME);
            Directory.CreateDirectory(appDataPath); // Ensures the folder exists

            String filename = appDataPath + "\\calTemplate-" + now.ToString("MMddHHmmss") + ".png";
            Cv2.ImWrite(filename, template);
            while (File.Open(filename, FileMode.Open, FileAccess.Read, FileShare.Read) == null) { } 
            
            Debug.WriteLine("Set Cal Target Template: " + filename);
            return filename;
        }

        public void TestMMPerPixelAtZ(bool testUpper)
        /*---------------------------------------------------------------------
         * Called by GUI to test Calibration
         * -------------------------------------------------------------------*/
        {
            double roi_factor = 6;
            MachineModel machine = MachineModel.Instance;

            /* Upper Search Area */
            Mat upperTemplate = ImageFile.TryRead(UpperTemplateFileName);
            if (upperTemplate == null)
                return;
            int width = (int)(roi_factor * upperTemplate.Width);
            int height = (int)(roi_factor * upperTemplate.Height);
            int x = (Constants.CAMERA_FRAME_WIDTH / 2) - (width / 2);
            int y = (Constants.CAMERA_FRAME_HEIGHT / 2) - (height / 2);
            Position3D roi_upper = new Position3D(x, y, machine.Cal.MMPerPixUpper.Z, width, height);

            /* Lower Search Area */
            Mat lowerTemplate = ImageFile.TryRead(LowerTemplateFileName);
            if (lowerTemplate == null)
                return;
            width = (int)(roi_factor * lowerTemplate.Width);
            height = (int)(roi_factor * lowerTemplate.Height);
            x = (Constants.CAMERA_FRAME_WIDTH / 2) - (width / 2);
            y = (Constants.CAMERA_FRAME_HEIGHT / 2) - (height / 2);
            Position3D roi_lower = new Position3D(x, y, machine.Cal.MMPerPixLower.Z, width, height);

            if (testUpper)
            {
                machine.Messages.Add(GCommand.G_EnableIlluminator(true));
                machine.Messages.Add(GCommand.SetCamera(upperSettings, machine.downCamera));
                QueueCardinal(upperTemplate, ActualLocUpper, roi_upper, 0, 1);
                QueueCardinal(upperTemplate, ActualLocUpper, roi_upper, 1, 1);
                QueueCardinal(upperTemplate, ActualLocUpper, roi_upper, 1, 0);
                QueueCardinal(upperTemplate, ActualLocUpper, roi_upper, 1, -1);
                QueueCardinal(upperTemplate, ActualLocUpper, roi_upper, 0, -1);
                QueueCardinal(upperTemplate, ActualLocUpper, roi_upper, -1, -1);
                QueueCardinal(upperTemplate, ActualLocUpper, roi_upper, -1, 0);
                QueueCardinal(upperTemplate, ActualLocUpper, roi_upper, -1, 1);
            }
            else
            {
                machine.Messages.Add(GCommand.SetCamera(lowerSettings, machine.downCamera));
                machine.Messages.Add(GCommand.G_SetPosition(ActualLocLower.X, ActualLocLower.Y, 0, 0, 0));
                machine.Messages.Add(GCommand.G_FinishMoves());
                machine.Messages.Add(GCommand.Delay(2000));
                machine.Messages.Add(GCommand.GetTemplatePosition(lowerTemplate, roi_lower, 1, 0));
                machine.Messages.Add(GCommand.G_SetPosition(0, 0, 0, 0, 0));
            }
        }

        public void QueueCardinal(Mat template, Position3D center, Position3D roi, int x, int y)
        {
            MachineModel machine = MachineModel.Instance;
            machine.Messages.Add(GCommand.G_SetPosition(center.X, center.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.Delay(1000));
            machine.Messages.Add(GCommand.GetTemplatePosition(upperTemplate, roi, x, y));
            machine.Messages.Add(GCommand.G_SetPosition(0, 0, 0, 0, 0));
            machine.Messages.Add(GCommand.Delay(1000));
        }


        public void CalibrateMMPerPixelAtZ(bool calibrationUpper)
        /*---------------------------------------------------------------------
         * Called by GUI for calibration
         * 
         * Uses step alignment to determine mm/pix at a specific template. This
         * is a calibration used to enable jump step connections based on cammea
         * to template.  This function is performed at two different template z 
         * elevations.  This should be done after calibrating mm per steps.
         * Requires that Z is calibrated at the calibration pad
         * -------------------------------------------------------------------*/
        {
            MachineModel machine = MachineModel.Instance;

            upperTemplate = ImageFile.TryRead(UpperTemplateFileName);
            lowerTemplate = ImageFile.TryRead(LowerTemplateFileName);
            if ((calibrationUpper && upperTemplate == null) || (!calibrationUpper && lowerTemplate == null))
                return;

            /* Search Area - middle quarter */
            int width = (int)(Constants.CAMERA_FRAME_WIDTH / 3);
            int height = (int)(Constants.CAMERA_FRAME_HEIGHT / 3);
            int x = (Constants.CAMERA_FRAME_WIDTH / 3);
            int y = (Constants.CAMERA_FRAME_HEIGHT / 3);
            OpenCvSharp.Rect center_fifth = new OpenCvSharp.Rect(x, y, width, height);    

            machine.Messages.Add(GCommand.G_EnableIlluminator(true));
            if (calibrationUpper)
            {
                machine.Messages.Add(GCommand.SetCamera(upperSettings, machine.downCamera));
                machine.Messages.Add(GCommand.G_SetPosition(ActualLocUpper.X, ActualLocUpper.Y, 0, 0, 0));
                QueueStepAlignment(5, upperTemplate, center_fifth, ActualLocUpper);
                machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
                machine.Messages.Add(GCommand.G_FinishMoves());
                machine.Messages.Add(GCommand.G_EndstopStates());
                GCommand.QueueCaptureZProbe(machine.Cal.MMPerPixUpper);
                QueueCalTargetSearch(upperTemplateFileName, ActualLocUpper, upperSettings, machine.Cal.MMPerPixUpper, 6.0);
                machine.Messages.Add(GCommand.CalculatePixelsPerMM(ActualLocUpper, machine.Cal.MMPerPixUpper));
            }
            else
            {
                machine.Messages.Add(GCommand.SetCamera(lowerSettings, machine.downCamera));
                machine.Messages.Add(GCommand.G_SetPosition(ActualLocLower.X, ActualLocLower.Y, 0, 0, 0));
                QueueStepAlignment(5, lowerTemplate, center_fifth, ActualLocLower);
                machine.Messages.Add(GCommand.G_ProbeZ(Constants.ZPROBE_LIMIT));
                machine.Messages.Add(GCommand.G_FinishMoves());
                machine.Messages.Add(GCommand.G_EndstopStates());
                GCommand.QueueCaptureZProbe(machine.Cal.MMPerPixLower);
                QueueCalTargetSearch(lowerTemplateFileName, ActualLocLower, lowerSettings, machine.Cal.MMPerPixLower, 5);
                machine.Messages.Add(GCommand.CalculatePixelsPerMM(ActualLocLower, machine.Cal.MMPerPixLower));
            }
        }

        public void QueueCalTargetSearch(string templateFile, Position3D pos, CameraSettings settings, Position3D res, double roi_factor)
        {
            /*--------------------------------------------------------------
             * Called by GUI for calibration or preview.  Establishes a
             * search roi to get 8 templated from template search.  
             * For calibration set preview buttons false. roi_factor is the
             * search area factor based on dimensions of the template.
             * Returns the mm/pix in res.
             * ------------------------------------------------------------*/
            
            MachineModel machine = MachineModel.Instance;
            Mat template = ImageFile.TryRead(templateFile);
            if (template == null)
                return;

            /* Search Area */
            int width = (int)(roi_factor * template.Width);
            int height = (int)(roi_factor * template.Height);
            int x = (Constants.CAMERA_FRAME_WIDTH / 2) - (width / 2);
            int y = (Constants.CAMERA_FRAME_HEIGHT / 2) - (height / 2);

            OpenCvSharp.Rect search_roi = new OpenCvSharp.Rect(x, y, width, height);

            machine.Messages.Add(GCommand.G_SetPosition(pos.X, pos.Y, 0, 0, 0));
            machine.Messages.Add(GCommand.SetCamera(settings, machine.downCamera));
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.Get3x3GridCalibration(template, search_roi, res));

        }
        
        public void CalibrateMMPerStep()
        /*---------------------------------------------------------------------
         * Called by GUI
         * 
         * Uses step alignment to determine mm/step. This
         * is a calibration used to verify or update settings in the stepper 
         * motor controller. This should be the first calibration that's done.
         * 
         * -------------------------------------------------------------------*/
        {
            double roi_factor = 3;
            double y_offset;

            // Load template to use
            MachineModel machine = MachineModel.Instance;
            Mat template = ImageFile.TryRead(GridTemplateFileName);
            if (template == null)
                return;

            // Search Area 
            int width = (int)(roi_factor * template.Width);
            int height = (int)(roi_factor * template.Height);
            int x = (Constants.CAMERA_FRAME_WIDTH / 2) - (width / 2);
            int y = (Constants.CAMERA_FRAME_HEIGHT / 2) - (height / 2);

            OpenCvSharp.Rect search_roi = new OpenCvSharp.Rect(x, y, width, height);
            grid00 = new Position3D(); grid11 = new Position3D();
            grid01 = new Position3D(); grid10 = new Position3D();

            machine.Messages.Add(GCommand.G_EnableIlluminator(true));
            machine.Messages.Add(GCommand.G_GetStepsPerUnit());
            machine.Messages.Add(GCommand.SetCamera(gridSettings, machine.downCamera));
            machine.Messages.Add(GCommand.G_SetAbsolutePositioningMode(true));
            // For the x = 0, y = 0 position
            machine.Messages.Add(GCommand.G_SetPosition(GridOrigin.X, GridOrigin.Y, 0, 0, 0));
            QueueStepAlignment(5, template, search_roi, grid00);
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_QueryPosition());
            machine.Messages.Add(GCommand.CaptureMachineXY(grid00));
            // For the x = 0, y = 1 position
            machine.Messages.Add(GCommand.G_SetPosition(GridOrigin.X, GridOrigin.Y + GridOrigin.Height, 0, 0, 0));
            QueueStepAlignment(5, template, search_roi, grid01);
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_QueryPosition());
            machine.Messages.Add(GCommand.CaptureMachineXY(grid01));
            //For the x = 1, y = 1 position
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_SetPosition(GridOrigin.X + GridOrigin.Width, GridOrigin.Y + GridOrigin.Height, 0, 0, 0));
            QueueStepAlignment(5, template, search_roi, grid11);
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_QueryPosition());
            machine.Messages.Add(GCommand.CaptureMachineXY(grid11));
            //For the x = 1, y = 0 position
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_SetPosition(GridOrigin.X + GridOrigin.Width, GridOrigin.Y, 0, 0, 0));
            QueueStepAlignment(5, template, search_roi, grid10);
            machine.Messages.Add(GCommand.G_FinishMoves());
            machine.Messages.Add(GCommand.G_QueryPosition());
            machine.Messages.Add(GCommand.CaptureMachineXY(grid10));

            machine.Messages.Add(GCommand.CalculateMachineStepsPerMM());
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string propertyName)
        {
           PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private void QueueStepAlignment(int iterations, Mat template, OpenCvSharp.Rect roi, Position3D result) {
            /*------------------------------------------
             * Roll up the step align function
             * 
             * -----------------------------------------*/
            MachineModel machine = MachineModel.Instance;

            for (int i = 0; i < iterations; i++)
            {
                machine.Messages.Add(GCommand.G_FinishMoves());
                machine.Messages.Add(GCommand.Delay(500));
                machine.Messages.Add(GCommand.FindTemplate(machine.downCamera, template, roi, result));
                machine.Messages.Add(GCommand.AbortCalibrationIfMissing(result, "Calibration target not found by the down camera."));
                machine.Messages.Add(GCommand.SetPositionFromPixelOffset(result, 0.85, downCamera: true));
                machine.Messages.Add(GCommand.G_SetPosition(0, 0, 0, 0, 0));
                machine.Messages.Add(GCommand.G_FinishMoves());
            }
        }

        public void CalculatePixelsPerMM(Position3D loc, Position3D result)
        /*-------------------------------------------------------------------------------------
        - Called by Command Queue
        -------------------------------------------------------------------------------------*/
        {
            MachineModel machine = MachineModel.Instance;
            int targetCount = machine.downCamera.GetTemplateMatches().Count();
            string title = "Failed"; string body_message = string.Format("Calibration NOT Updated. Found Targets {0} of 9", targetCount);
            if (machine.downCamera.GetTemplateMatches().Count() == 9)
            {
                title = "Success";
                body_message = string.Format("Location: {0:F4}mm, {1:F4}mm\n\rResolution: \nX: {2:F6} mm/pix\nY: {3:F6} mm/pix", loc.X, loc.Y, result.X, result.Y);
            }

            Application.Current.Dispatcher.Invoke(() =>
            {
                var dialog = new ConfirmationDialog();
                                
                dialog.DataContext = new DialogViewModel
                {
                    Title = title,
                    BodyMessage = body_message,
                    Button1Text = "OK",
                    Button1Command = new RelayCommand(() => dialog.Close())
                };

                dialog.Owner = Application.Current.Windows.OfType<System.Windows.Window>().SingleOrDefault(w => w.IsActive);
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                dialog.Show();
            });
        }
              

        public void CalculateMachineStepsPerMM(){
           /*-------------------------------------------------------------------------------------
            - Called by Command Queue
            - updates, but does not write steps per MM based ActualLoc
            - This is called after Location data is updated
            - Notes:
            -  * fixed distance between monuments - this not changing
            -  * move the steppers to get optically alligned.  If the distance is less than the
            -    fixed distance - too many steps you are over-shooting -> reduce the step rate
            -------------------------------------------------------------------------------------*/
            MachineModel machine = MachineModel.Instance;
                        
            double x_true_dist_mm = GridOrigin.Width > 1 ? GridOrigin.Width : CalTargetModel.GRID_SPACING_X_MM;
            double x_actual_mm = (grid10.X - grid00.X);
            Debug.WriteLine("X Delta - True Distance: " + x_true_dist_mm + " Delta: " + x_actual_mm + " ");
            
            double y_true_dist_mm = GridOrigin.Height > 1 ? GridOrigin.Height : CalTargetModel.GRID_SPACING_Y_MM;
            double y_actual_mm = (grid01.Y - grid00.Y);
            Debug.WriteLine("Y Delta - True Distance: " + y_true_dist_mm + " Delta: " + y_actual_mm + " ");

            // Update grid origing so if we run a test, we started centered.
            GridOrigin.X = grid00.X;
            GridOrigin.Y = grid00.Y;

            double xf = (x_actual_mm / x_true_dist_mm);
            double yf = (y_actual_mm / y_true_dist_mm);
            machine.Cal.CalculatedStepsPerUnitX = machine.Cal.StepsPerUnitX * xf;
            machine.Cal.CalculatedStepsPerUnitY = machine.Cal.StepsPerUnitY * yf;
            
            Debug.WriteLine("Actual ----> " + x_true_dist_mm + "," + y_true_dist_mm);
            Debug.WriteLine("Delta -----> " + x_actual_mm + "," + y_actual_mm);
            Debug.WriteLine("Fraction --> " + xf + " " + machine.Cal.CalculatedStepsPerUnitX + " " + yf + " " + machine.Cal.CalculatedStepsPerUnitY);
            Debug.WriteLine("00 " + grid00.ToString());
            Debug.WriteLine("11 " + grid11.ToString());

            if (Math.Abs(x_actual_mm) < 1 || Math.Abs(y_actual_mm) < 1 || machine.Cal.StepsPerUnitX <= 0 || machine.Cal.StepsPerUnitY <= 0)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    var failed = new ConfirmationDialog();
                    failed.DataContext = new DialogViewModel
                    {
                        Title = "XY Steps Not Updated",
                        BodyMessage = "The grid baseline was not measured. Set the grid origin and template, confirm the down camera sees the marks, and run Calibrate again.",
                        Button1Text = "OK",
                        Button1Command = new RelayCommand(() => failed.Close())
                    };
                    failed.Owner = Application.Current.Windows.OfType<System.Windows.Window>().SingleOrDefault(w => w.IsActive);
                    failed.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                    failed.Show();
                });
                return;
            }

            double proposedX = machine.Cal.CalculatedStepsPerUnitX;
            double proposedY = machine.Cal.CalculatedStepsPerUnitY;
            Application.Current.Dispatcher.Invoke(() =>
            {
                var dialog = new ConfirmationDialog();

                dialog.DataContext = new DialogViewModel
                {
                    Title = "XY Steps Measured",
                    BodyMessage = string.Format(
                        "Measured X {0:F3} mm over {1:F3} mm.\nMeasured Y {2:F3} mm over {3:F3} mm.\n\nProposed M92 X{4:F3} Y{5:F3}\nCurrent EEPROM X{6:F3} Y{7:F3}\n\nApply writes M92 and M500.",
                        x_actual_mm, x_true_dist_mm, y_actual_mm, y_true_dist_mm, proposedX, proposedY, machine.Cal.StepsPerUnitX, machine.Cal.StepsPerUnitY),
                    Button1Text = "Apply",
                    Button1Command = new RelayCommand(() =>
                    {
                        machine.Messages.Add(GCommand.G_SetStepsPerUnit(proposedX, proposedY, machine.Cal.StepsPerUnitZ));
                        machine.Messages.Add(GCommand.G_SaveSettings());
                        machine.Messages.Add(GCommand.G_GetStepsPerUnit());
                        dialog.Close();
                    }),
                    Button2Text = "Cancel",
                    Button2Command = new RelayCommand(() => dialog.Close())
                };

                dialog.Owner = Application.Current.Windows.OfType<System.Windows.Window>().SingleOrDefault(w => w.IsActive);
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                dialog.Show();
            });
        }
    }
}
