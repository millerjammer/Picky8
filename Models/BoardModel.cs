using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using Picky8.Dialogs;
using Picky8.Utilities;
using Picky8.ViewModels;


namespace Picky8.Models
{
    public class BoardModel : INotifyPropertyChanged
    {
        
        private Position3D origin = new Position3D();
        public Position3D Origin
        {
            get { return origin; }
            set { origin = value; OnPropertyChanged(nameof(Origin)); } 
        }

        private string name = "Unnamed";
        public string Name
        {
            get { return name; }
            set { name = value; OnPropertyChanged(nameof(Name)); }
        }

        private double thickness = Constants.DEFAULT_BOARD_THICKNESS_MM;
        public double Thickness
        {
            get { return thickness; }
            set { thickness = value; OnPropertyChanged(nameof(Thickness)); }
        }

        private ObservableCollection<BoardAlignmentPoint> alignmentPoints = new ObservableCollection<BoardAlignmentPoint>();
        public ObservableCollection<BoardAlignmentPoint> AlignmentPoints
        {
            get { return alignmentPoints; }
            set { alignmentPoints = value ?? new ObservableCollection<BoardAlignmentPoint>(); RecomputeAlignment(); OnPropertyChanged(nameof(AlignmentPoints)); }
        }

        private double rotationDegrees;
        public double RotationDegrees
        {
            get { return rotationDegrees; }
            set { rotationDegrees = value; OnPropertyChanged(nameof(RotationDegrees)); }
        }

        private double scaleErrorPercent;
        public double ScaleErrorPercent
        {
            get { return scaleErrorPercent; }
            set { scaleErrorPercent = value; OnPropertyChanged(nameof(ScaleErrorPercent)); }
        }

        private string alignmentSummary = "Board alignment: translation only";
        public string AlignmentSummary
        {
            get { return alignmentSummary; }
            set { alignmentSummary = value; OnPropertyChanged(nameof(AlignmentSummary)); }
        }
                
        public BoardModel()
        {
        }

        public Position3D MapPartToMachine(double partXMils, double partYMils)
        {
            if (AlignmentPoints != null && AlignmentPoints.Count >= 2)
            {
                BoardAlignmentPoint first = AlignmentPoints[0];
                double localX = (partXMils - first.PartX) * Constants.MIL_TO_MM;
                double localY = (partYMils - first.PartY) * Constants.MIL_TO_MM;
                double radians = RotationDegrees * Math.PI / 180.0;
                double cos = Math.Cos(radians);
                double sin = Math.Sin(radians);
                return new Position3D(
                    first.MachineX + (localX * cos) - (localY * sin),
                    first.MachineY + (localX * sin) + (localY * cos));
            }

            if (AlignmentPoints != null && AlignmentPoints.Count == 1)
            {
                BoardAlignmentPoint point = AlignmentPoints[0];
                double originX = point.MachineX - (point.PartX * Constants.MIL_TO_MM);
                double originY = point.MachineY - (point.PartY * Constants.MIL_TO_MM);
                return new Position3D(
                    originX + (partXMils * Constants.MIL_TO_MM),
                    originY + (partYMils * Constants.MIL_TO_MM));
            }

            return new Position3D(
                Origin.X + (partXMils * Constants.MIL_TO_MM),
                Origin.Y + (partYMils * Constants.MIL_TO_MM));
        }

        public void CaptureAlignmentPoint(PartModel part, double machineX, double machineY)
        {
            if (part == null)
                return;
            if (AlignmentPoints == null)
                AlignmentPoints = new ObservableCollection<BoardAlignmentPoint>();

            BoardAlignmentPoint? existing = AlignmentPoints.FirstOrDefault(point =>
                string.Equals(point.Designator, part.Designator, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
                AlignmentPoints.Remove(existing);
            else if (AlignmentPoints.Count >= 2)
                AlignmentPoints.RemoveAt(0);

            AlignmentPoints.Add(new BoardAlignmentPoint
            {
                Designator = part.Designator ?? "",
                PartX = part.Placement.X,
                PartY = part.Placement.Y,
                MachineX = machineX,
                MachineY = machineY
            });
            RecomputeAlignment();
        }

        public void ClearAlignment()
        {
            AlignmentPoints?.Clear();
            RecomputeAlignment();
        }

        public void RecomputeAlignment()
        {
            if (AlignmentPoints == null || AlignmentPoints.Count == 0)
            {
                RotationDegrees = 0;
                ScaleErrorPercent = 0;
                AlignmentSummary = "Board alignment: translation only";
                Debug.WriteLine(AlignmentSummary);
                return;
            }

            if (AlignmentPoints.Count == 1)
            {
                BoardAlignmentPoint point = AlignmentPoints[0];
                Origin = new Position3D(
                    point.MachineX - (point.PartX * Constants.MIL_TO_MM),
                    point.MachineY - (point.PartY * Constants.MIL_TO_MM));
                RotationDegrees = 0;
                ScaleErrorPercent = 0;
                AlignmentSummary = "Board alignment: 1 point, translation only";
                Debug.WriteLine(AlignmentSummary + " origin " + Origin.X.ToString("0.000") + ", " + Origin.Y.ToString("0.000"));
                return;
            }

            BoardAlignmentPoint first = AlignmentPoints[0];
            BoardAlignmentPoint second = AlignmentPoints[1];
            double boardDx = (second.PartX - first.PartX) * Constants.MIL_TO_MM;
            double boardDy = (second.PartY - first.PartY) * Constants.MIL_TO_MM;
            double machineDx = second.MachineX - first.MachineX;
            double machineDy = second.MachineY - first.MachineY;
            double boardLength = Math.Sqrt((boardDx * boardDx) + (boardDy * boardDy));
            double machineLength = Math.Sqrt((machineDx * machineDx) + (machineDy * machineDy));
            if (boardLength < 0.001 || machineLength < 0.001)
            {
                AlignmentSummary = "Board alignment: points are too close together";
                Debug.WriteLine(AlignmentSummary);
                return;
            }

            double rotation = (Math.Atan2(machineDy, machineDx) - Math.Atan2(boardDy, boardDx)) * 180.0 / Math.PI;
            RotationDegrees = rotation;
            ScaleErrorPercent = ((machineLength / boardLength) - 1.0) * 100.0;
            Position3D mappedOrigin = MapPartToMachine(0, 0);
            Origin = mappedOrigin;
            AlignmentSummary = string.Format(
                "Board alignment: rotation {0:0.000} deg, scale error {1:0.000}% (scale not applied)",
                RotationDegrees,
                ScaleErrorPercent);
            Debug.WriteLine(AlignmentSummary);
        }

        public void Rename()
        {
            var dialog = new EditDialog();
            dialog.DataContext = new DialogViewModel
            {
                Title = "Rename Board",
                BodyMessage = "Enter a new name for the board:",
                InputText = Name,
                Button1Text = "OK",
                Button2Text = "Cancel",
                Button1Command = new RelayCommand(() => dialog.DialogResult = true),
                Button2Command = new RelayCommand(() => dialog.DialogResult = false),
            };
            dialog.Owner = Application.Current.Windows.OfType<Window>().SingleOrDefault(w => w.IsActive);
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;

            if (dialog.ShowDialog() == true && dialog.DataContext is DialogViewModel vm && !string.IsNullOrWhiteSpace(vm.InputText))
                Name = vm.InputText.Trim();
        }

        public StateFactory GetBoardPlacementStatus(ObservableCollection<PartModel> pickList)
        {            
            MachineModel machine = MachineModel.Instance;

            int count = 0;           
            foreach (var part in pickList)
            {
                var area = machine.Settings.GetArea(Constants.AREA_FEEDER_QR_NAME);
                if (part.IsQueued)
                {
                    // You can't place a part that doesn't have a feeder
                    if(part.IsAssigned == false)
                        return StateFactory.CreateError();
                    count++;
                    // Check that component can be placed
                    Position3D machinePoint = MapPartToMachine(part.Placement.X, part.Placement.Y);
                    if (machinePoint.X > Constants.TRAVEL_LIMIT_X_MM)
                        return StateFactory.CreateError();
                    if (machinePoint.X < 0)
                        return StateFactory.CreateError();
                    if (machinePoint.Y > area.Bounds.Y)
                        return  StateFactory.CreateError();
                    if (machinePoint.Y < 0)
                        return StateFactory.CreateError();
                }
            }
            if (count == 0 || pickList.Count == 0)
                return StateFactory.CreateNotReady();
            return StateFactory.CreateReady();
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
