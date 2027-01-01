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

        private string align1Designator = "";
        public string Align1Designator
        {
            get { return align1Designator; }
            set { align1Designator = value ?? ""; OnPropertyChanged(nameof(Align1Designator)); }
        }

        private string align2Designator = "";
        public string Align2Designator
        {
            get { return align2Designator; }
            set { align2Designator = value ?? ""; OnPropertyChanged(nameof(Align2Designator)); }
        }

        private string align3Designator = "";
        public string Align3Designator
        {
            get { return align3Designator; }
            set { align3Designator = value ?? ""; OnPropertyChanged(nameof(Align3Designator)); }
        }

        private double translationX;
        private double translationY;
        private double boardCenterX;
        private double boardCenterY;
        private double machineCenterX;
        private double machineCenterY;

        public Position3D MapPartToMachine(double partXMils, double partYMils)
        {
            List<BoardAlignmentPoint> marked = MarkedPoints();
            double boardX = partXMils * Constants.MIL_TO_MM;
            double boardY = partYMils * Constants.MIL_TO_MM;

            if (marked.Count >= 2)
            {
                double localX = boardX - boardCenterX;
                double localY = boardY - boardCenterY;
                double radians = RotationDegrees * Math.PI / 180.0;
                double cos = Math.Cos(radians);
                double sin = Math.Sin(radians);
                return new Position3D(
                    machineCenterX + (localX * cos) - (localY * sin),
                    machineCenterY + (localX * sin) + (localY * cos));
            }

            if (marked.Count == 1)
            {
                return new Position3D(
                    boardX + translationX,
                    boardY + translationY);
            }

            return new Position3D(
                Origin.X + boardX,
                Origin.Y + boardY);
        }

        public void CaptureAlignmentPoint(PartModel part, double machineX, double machineY)
        {
            if (part == null)
                return;
            MarkAlignment(part.Designator, part.Placement.X, part.Placement.Y, machineX, machineY);
        }

        public void MarkAlignment(string designator, double partX, double partY, double machineX, double machineY)
        {
            if (AlignmentPoints == null)
                AlignmentPoints = new ObservableCollection<BoardAlignmentPoint>();

            BoardAlignmentPoint? existing = AlignmentPoints.FirstOrDefault(point =>
                string.Equals(point.Designator, designator, StringComparison.OrdinalIgnoreCase));
            if (existing == null)
            {
                existing = new BoardAlignmentPoint { Designator = designator ?? "" };
                AlignmentPoints.Add(existing);
            }

            existing.PartX = partX;
            existing.PartY = partY;
            existing.MachineX = machineX;
            existing.MachineY = machineY;
            existing.IsMarked = true;
            RecomputeAlignment();
        }

        public void ClearAlignment()
        {
            if (AlignmentPoints != null)
            {
                foreach (BoardAlignmentPoint point in AlignmentPoints)
                {
                    point.IsMarked = false;
                    point.ResidualMm = 0;
                }
            }
            RecomputeAlignment();
        }

        public void PreselectAlignmentParts(IEnumerable<PartModel> pickList)
        {
            List<PartModel> parts = pickList?.Where(part => part?.Placement != null).ToList() ?? new List<PartModel>();
            if (parts.Count == 0)
                return;
            if (!string.IsNullOrWhiteSpace(Align1Designator) || !string.IsNullOrWhiteSpace(Align2Designator) || !string.IsNullOrWhiteSpace(Align3Designator))
                return;

            List<PartModel> chosen = ChooseSpreadParts(parts);
            if (chosen.Count > 0) Align1Designator = chosen[0].Designator;
            if (chosen.Count > 1) Align2Designator = chosen[1].Designator;
            if (chosen.Count > 2) Align3Designator = chosen[2].Designator;
        }

        public void MigrateAlignmentPoints()
        {
            if (AlignmentPoints == null)
                return;

            foreach (BoardAlignmentPoint point in AlignmentPoints)
            {
                if (!point.IsMarked && (Math.Abs(point.MachineX) > 0.0001 || Math.Abs(point.MachineY) > 0.0001))
                    point.IsMarked = true;
            }

            List<BoardAlignmentPoint> marked = AlignmentPoints.Where(point => point.IsMarked).ToList();
            if (string.IsNullOrWhiteSpace(Align1Designator) && marked.Count > 0)
                Align1Designator = marked[0].Designator;
            if (string.IsNullOrWhiteSpace(Align2Designator) && marked.Count > 1)
                Align2Designator = marked[1].Designator;
            if (string.IsNullOrWhiteSpace(Align3Designator) && marked.Count > 2)
                Align3Designator = marked[2].Designator;
        }

        public PartModel? FindAlignPart(IEnumerable<PartModel> pickList, string designator)
        {
            if (pickList == null || string.IsNullOrWhiteSpace(designator))
                return null;
            return pickList.FirstOrDefault(part => string.Equals(part.Designator, designator, StringComparison.OrdinalIgnoreCase));
        }

        public void RecomputeAlignment()
        {
            List<BoardAlignmentPoint> marked = MarkedPoints();
            foreach (BoardAlignmentPoint point in AlignmentPoints ?? Enumerable.Empty<BoardAlignmentPoint>())
                point.ResidualMm = 0;

            if (marked.Count == 0)
            {
                RotationDegrees = 0;
                ScaleErrorPercent = 0;
                AlignmentSummary = "Board alignment: translation only";
                Debug.WriteLine(AlignmentSummary);
                return;
            }

            if (marked.Count == 1)
            {
                BoardAlignmentPoint point = marked[0];
                translationX = point.MachineX - (point.PartX * Constants.MIL_TO_MM);
                translationY = point.MachineY - (point.PartY * Constants.MIL_TO_MM);
                Origin = new Position3D(translationX, translationY);
                RotationDegrees = 0;
                ScaleErrorPercent = 0;
                AlignmentSummary = "Board alignment: 1 point, translation only";
                Debug.WriteLine(AlignmentSummary);
                return;
            }

            boardCenterX = marked.Average(point => point.PartX * Constants.MIL_TO_MM);
            boardCenterY = marked.Average(point => point.PartY * Constants.MIL_TO_MM);
            machineCenterX = marked.Average(point => point.MachineX);
            machineCenterY = marked.Average(point => point.MachineY);

            double dot = 0;
            double cross = 0;
            double boardRms = 0;
            double machineRms = 0;
            foreach (BoardAlignmentPoint point in marked)
            {
                double bx = (point.PartX * Constants.MIL_TO_MM) - boardCenterX;
                double by = (point.PartY * Constants.MIL_TO_MM) - boardCenterY;
                double mx = point.MachineX - machineCenterX;
                double my = point.MachineY - machineCenterY;
                dot += (bx * mx) + (by * my);
                cross += (bx * my) - (by * mx);
                boardRms += (bx * bx) + (by * by);
                machineRms += (mx * mx) + (my * my);
            }

            if (boardRms < 0.000001 || machineRms < 0.000001)
            {
                AlignmentSummary = "Board alignment: points are too close together";
                Debug.WriteLine(AlignmentSummary);
                return;
            }

            RotationDegrees = Math.Atan2(cross, dot) * 180.0 / Math.PI;
            ScaleErrorPercent = ((Math.Sqrt(machineRms) / Math.Sqrt(boardRms)) - 1.0) * 100.0;

            double maxResidual = 0;
            foreach (BoardAlignmentPoint point in marked)
            {
                Position3D predicted = MapPartToMachine(point.PartX, point.PartY);
                double dx = predicted.X - point.MachineX;
                double dy = predicted.Y - point.MachineY;
                point.ResidualMm = Math.Sqrt((dx * dx) + (dy * dy));
                if (point.ResidualMm > maxResidual)
                    maxResidual = point.ResidualMm;
            }

            Origin = MapPartToMachine(0, 0);
            AlignmentSummary = string.Format(
                "Board alignment: {0} pts, rotation {1:0.000} deg, scale error {2:0.000}%, max residual {3:0.000} mm (rigid)",
                marked.Count,
                RotationDegrees,
                ScaleErrorPercent,
                maxResidual);
            Debug.WriteLine(AlignmentSummary);
        }

        private List<BoardAlignmentPoint> MarkedPoints()
        {
            if (AlignmentPoints == null)
                return new List<BoardAlignmentPoint>();
            return AlignmentPoints.Where(point => point.IsMarked).ToList();
        }

        private static List<PartModel> ChooseSpreadParts(List<PartModel> parts)
        {
            List<PartModel> fiducials = parts.Where(IsFiducial).ToList();
            List<PartModel> candidates = fiducials.Count >= 3
                ? fiducials
                : parts.Where(part => !IsPcbFeature(part) || IsFiducial(part)).ToList();
            if (candidates.Count < 3)
                candidates = parts;
            if (candidates.Count <= 3)
                return candidates;

            if (candidates.Count > 40)
                candidates = ExtremeParts(candidates);

            PartModel? bestA = null;
            PartModel? bestB = null;
            PartModel? bestC = null;
            double bestArea = -1;
            for (int i = 0; i < candidates.Count; i++)
            {
                for (int j = i + 1; j < candidates.Count; j++)
                {
                    for (int k = j + 1; k < candidates.Count; k++)
                    {
                        double area = TriangleArea(candidates[i], candidates[j], candidates[k]);
                        if (area > bestArea)
                        {
                            bestArea = area;
                            bestA = candidates[i];
                            bestB = candidates[j];
                            bestC = candidates[k];
                        }
                    }
                }
            }

            return new[] { bestA, bestB, bestC }.Where(part => part != null).Cast<PartModel>().ToList();
        }

        private static List<PartModel> ExtremeParts(List<PartModel> parts)
        {
            var extremes = new List<PartModel>();
            void Add(PartModel? part)
            {
                if (part != null && !extremes.Contains(part))
                    extremes.Add(part);
            }

            Add(parts.OrderBy(part => part.Placement.X).First());
            Add(parts.OrderByDescending(part => part.Placement.X).First());
            Add(parts.OrderBy(part => part.Placement.Y).First());
            Add(parts.OrderByDescending(part => part.Placement.Y).First());
            Add(parts.OrderBy(part => part.Placement.X + part.Placement.Y).First());
            Add(parts.OrderByDescending(part => part.Placement.X + part.Placement.Y).First());
            Add(parts.OrderBy(part => part.Placement.X - part.Placement.Y).First());
            Add(parts.OrderByDescending(part => part.Placement.X - part.Placement.Y).First());
            return extremes;
        }

        private static double TriangleArea(PartModel a, PartModel b, PartModel c)
        {
            return Math.Abs(
                ((b.Placement.X - a.Placement.X) * (c.Placement.Y - a.Placement.Y)) -
                ((c.Placement.X - a.Placement.X) * (b.Placement.Y - a.Placement.Y))) / 2.0;
        }

        private static bool IsFiducial(PartModel part)
        {
            string text = ((part.Designator ?? "") + " " + (part.Description ?? "") + " " + (part.Comment ?? "")).ToUpperInvariant();
            return text.Contains("FID") || text.Contains("FIDUCIAL");
        }

        private static bool IsPcbFeature(PartModel part)
        {
            string text = ((part.Description ?? "") + " " + (part.Comment ?? "") + " " + (part.Footprint ?? "")).ToUpperInvariant();
            return text.Contains("PCB FEATURE");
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
