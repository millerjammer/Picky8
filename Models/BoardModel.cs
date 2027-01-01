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
            set { SetAlignDesignator(ref align1Designator, value, nameof(Align1Designator)); }
        }

        private string align2Designator = "";
        public string Align2Designator
        {
            get { return align2Designator; }
            set { SetAlignDesignator(ref align2Designator, value, nameof(Align2Designator)); }
        }

        private string align3Designator = "";
        public string Align3Designator
        {
            get { return align3Designator; }
            set { SetAlignDesignator(ref align3Designator, value, nameof(Align3Designator)); }
        }

        private string align4Designator = "";
        public string Align4Designator
        {
            get { return align4Designator; }
            set { SetAlignDesignator(ref align4Designator, value, nameof(Align4Designator)); }
        }

        private int alignmentPointCount = 3;
        public int AlignmentPointCount
        {
            get { return alignmentPointCount < 2 || alignmentPointCount > 4 ? 3 : alignmentPointCount; }
            set
            {
                int count = value < 2 || value > 4 ? 3 : value;
                if (alignmentPointCount == count)
                    return;
                alignmentPointCount = count;
                OnPropertyChanged(nameof(AlignmentPointCount));
                OnPropertyChanged(nameof(ShowAlign3));
                OnPropertyChanged(nameof(ShowAlign4));
                RecomputeAlignment();
            }
        }

        public bool ShowAlign3 { get { return AlignmentPointCount >= 3; } }
        public bool ShowAlign4 { get { return AlignmentPointCount >= 4; } }

        private bool suppressAlignDesignatorUpdate;

        private bool align1UserSelected;
        public bool Align1UserSelected
        {
            get { return align1UserSelected; }
            set { align1UserSelected = value; OnPropertyChanged(nameof(Align1UserSelected)); }
        }

        private bool align2UserSelected;
        public bool Align2UserSelected
        {
            get { return align2UserSelected; }
            set { align2UserSelected = value; OnPropertyChanged(nameof(Align2UserSelected)); }
        }

        private bool align3UserSelected;
        public bool Align3UserSelected
        {
            get { return align3UserSelected; }
            set { align3UserSelected = value; OnPropertyChanged(nameof(Align3UserSelected)); }
        }

        private bool align4UserSelected;
        public bool Align4UserSelected
        {
            get { return align4UserSelected; }
            set { align4UserSelected = value; OnPropertyChanged(nameof(Align4UserSelected)); }
        }

        private bool originDefined;
        public bool OriginDefined
        {
            get { return originDefined; }
            set { originDefined = value; OnPropertyChanged(nameof(OriginDefined)); }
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

        public void PreselectAlignmentParts(IEnumerable<PartModel> pickList, bool force = false)
        {
            List<PartModel> parts = pickList?.Where(part => part?.Placement != null).ToList() ?? new List<PartModel>();
            if (parts.Count == 0)
                return;

            bool[] locked = { Align1UserSelected, Align2UserSelected, Align3UserSelected, Align4UserSelected };
            string[] current = { Align1Designator, Align2Designator, Align3Designator, Align4Designator };
            var fixedParts = new List<PartModel>();
            for (int i = 0; i < 4; i++)
            {
                if (!locked[i] || string.IsNullOrWhiteSpace(current[i]))
                    continue;
                PartModel? part = FindAlignPart(parts, current[i]);
                if (part != null && !fixedParts.Contains(part))
                    fixedParts.Add(part);
            }

            int openSlots = locked.Count(flag => !flag);
            List<PartModel> suggested = ChooseSpreadParts(parts, fixedParts, openSlots);
            int suggestionIndex = 0;
            suppressAlignDesignatorUpdate = true;
            for (int slot = 0; slot < 4; slot++)
            {
                if (locked[slot])
                    continue;
                string designator = suggestionIndex < suggested.Count ? suggested[suggestionIndex++].Designator : "";
                SetSlotDesignator(slot, designator);
            }
            suppressAlignDesignatorUpdate = false;
            RecomputeAlignment();
        }

        public void SetAlignmentPointCount(int count, IEnumerable<PartModel> pickList)
        {
            AlignmentPointCount = count;
        }

        public void MarkSlotUserSelected(int slot)
        {
            if (slot == 1) Align1UserSelected = true;
            else if (slot == 2) Align2UserSelected = true;
            else if (slot == 3) Align3UserSelected = true;
            else if (slot == 4) Align4UserSelected = true;
        }

        private void SetSlotDesignator(int slot, string designator)
        {
            if (slot == 0) Align1Designator = designator;
            else if (slot == 1) Align2Designator = designator;
            else if (slot == 2) Align3Designator = designator;
            else Align4Designator = designator;
        }

        private void SetAlignDesignator(ref string field, string value, string propertyName)
        {
            string next = value ?? "";
            if (field == next)
                return;
            string previous = field;
            field = next;
            OnPropertyChanged(propertyName);
            if (suppressAlignDesignatorUpdate)
                return;
            ClearMarkIfUnused(previous);
            RecomputeAlignment();
        }

        private void ClearMarkIfUnused(string designator)
        {
            if (string.IsNullOrWhiteSpace(designator) || AlignmentPoints == null)
                return;
            if (VisibleDesignators().Any(item => string.Equals(item, designator, StringComparison.OrdinalIgnoreCase)))
                return;

            BoardAlignmentPoint? point = AlignmentPoints.FirstOrDefault(item =>
                string.Equals(item.Designator, designator, StringComparison.OrdinalIgnoreCase));
            if (point != null)
            {
                point.IsMarked = false;
                point.ResidualMm = 0;
            }
        }

        private void DropMarksOutsideVisibleRows()
        {
            if (AlignmentPoints == null)
                return;
            foreach (BoardAlignmentPoint point in AlignmentPoints)
            {
                if (!VisibleDesignators().Any(item => string.Equals(item, point.Designator, StringComparison.OrdinalIgnoreCase)))
                {
                    point.IsMarked = false;
                    point.ResidualMm = 0;
                }
            }
        }

        private List<string> VisibleDesignators()
        {
            var designators = new List<string>();
            if (!string.IsNullOrWhiteSpace(Align1Designator)) designators.Add(Align1Designator);
            if (!string.IsNullOrWhiteSpace(Align2Designator)) designators.Add(Align2Designator);
            if (AlignmentPointCount >= 3 && !string.IsNullOrWhiteSpace(Align3Designator)) designators.Add(Align3Designator);
            if (AlignmentPointCount >= 4 && !string.IsNullOrWhiteSpace(Align4Designator)) designators.Add(Align4Designator);
            return designators;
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
            if (string.IsNullOrWhiteSpace(Align4Designator) && marked.Count > 3)
                Align4Designator = marked[3].Designator;
            if (alignmentPointCount < 2 || alignmentPointCount > 4)
                AlignmentPointCount = 3;
            if (!OriginDefined && (Math.Abs(Origin.X) > 0.0001 || Math.Abs(Origin.Y) > 0.0001))
                OriginDefined = true;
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
                AlignmentSummary = string.Format("Board alignment: translation {0:0.000}, {1:0.000} mm, 1 point", translationX, translationY);
                OriginDefined = true;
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
            OriginDefined = true;
            AlignmentSummary = string.Format(
                "Board alignment: translation {0:0.000}, {1:0.000} mm, {2} pts, rotation {3:0.000} deg, scale error {4:0.000}%, max residual {5:0.000} mm (rigid)",
                Origin.X,
                Origin.Y,
                marked.Count,
                RotationDegrees,
                ScaleErrorPercent,
                maxResidual);
            Debug.WriteLine(AlignmentSummary);
            OnPropertyChanged(nameof(AlignmentSummary));
        }

        public bool IsAligned()
        {
            return GetAlignmentMissingReasons().Count == 0;
        }

        public List<string> GetAlignmentMissingReasons()
        {
            var missing = new List<string>();
            if (!OriginDefined && MarkedPoints().Count == 0)
                missing.Add("Origin not set");

            List<string> visible = VisibleDesignators();
            for (int slot = 1; slot <= AlignmentPointCount; slot++)
            {
                string designator = SlotDesignator(slot);
                if (string.IsNullOrWhiteSpace(designator))
                {
                    missing.Add("Alignment point " + slot + " has no component");
                    continue;
                }
                bool marked = AlignmentPoints != null && AlignmentPoints.Any(point =>
                    point.IsMarked && string.Equals(point.Designator, designator, StringComparison.OrdinalIgnoreCase));
                if (!marked)
                    missing.Add("Alignment point " + slot + " not marked");
            }

            if (missing.Count == 0 && MarkedPoints().Count < AlignmentPointCount)
                missing.Add("Alignment fit is not complete");
            return missing;
        }

        public string GetAlignmentStatusTip()
        {
            List<string> missing = GetAlignmentMissingReasons();
            if (missing.Count == 0)
                return string.Format("Board aligned: {0} of {1} points marked, rotation {2:0.00}°", AlignmentPointCount, AlignmentPointCount, RotationDegrees);
            return string.Join(". ", missing) + ".";
        }

        private string SlotDesignator(int slot)
        {
            if (slot == 1) return Align1Designator;
            if (slot == 2) return Align2Designator;
            if (slot == 3) return Align3Designator;
            return Align4Designator;
        }

        private List<BoardAlignmentPoint> MarkedPoints()
        {
            if (AlignmentPoints == null)
                return new List<BoardAlignmentPoint>();
            List<string> visible = VisibleDesignators();
            return AlignmentPoints.Where(point =>
                point.IsMarked &&
                visible.Any(designator => string.Equals(designator, point.Designator, StringComparison.OrdinalIgnoreCase))).ToList();
        }

        private static List<PartModel> ChooseSpreadParts(List<PartModel> parts, List<PartModel> fixedParts, int count)
        {
            if (count <= 0)
                return new List<PartModel>();

            List<PartModel> available = parts.Where(part => !fixedParts.Contains(part)).ToList();
            List<PartModel> fiducials = available.Where(IsFiducial).ToList();
            List<PartModel> candidates = fiducials.Count >= count
                ? fiducials
                : available.Where(part => !IsPcbFeature(part) || IsFiducial(part)).ToList();
            if (candidates.Count < count)
                candidates = available;
            if (candidates.Count <= count)
                return candidates;

            if (candidates.Count > 24)
                candidates = ExtremeParts(candidates);

            List<PartModel> best = candidates.Take(count).ToList();
            double bestScore = -1;
            foreach (List<PartModel> combo in Combinations(candidates, count))
            {
                var combined = new List<PartModel>(fixedParts);
                combined.AddRange(combo);
                double score = SpreadScore(combined);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = combo;
                }
            }
            return best;
        }

        private static List<PartModel> FarthestPair(List<PartModel> parts)
        {
            PartModel? bestA = null;
            PartModel? bestB = null;
            double best = -1;
            for (int i = 0; i < parts.Count; i++)
            {
                for (int j = i + 1; j < parts.Count; j++)
                {
                    double dx = parts[i].Placement.X - parts[j].Placement.X;
                    double dy = parts[i].Placement.Y - parts[j].Placement.Y;
                    double distance = (dx * dx) + (dy * dy);
                    if (distance > best)
                    {
                        best = distance;
                        bestA = parts[i];
                        bestB = parts[j];
                    }
                }
            }
            return new[] { bestA, bestB }.Where(part => part != null).Cast<PartModel>().ToList();
        }

        private static IEnumerable<List<PartModel>> Combinations(List<PartModel> parts, int count)
        {
            int[] index = Enumerable.Range(0, count).ToArray();
            while (true)
            {
                yield return index.Select(i => parts[i]).ToList();
                int slot = count - 1;
                while (slot >= 0 && index[slot] == parts.Count - count + slot)
                    slot--;
                if (slot < 0)
                    yield break;
                index[slot]++;
                for (int next = slot + 1; next < count; next++)
                    index[next] = index[next - 1] + 1;
            }
        }

        private static double SpreadScore(List<PartModel> parts)
        {
            if (parts.Count <= 1)
                return 0;
            if (parts.Count == 2)
            {
                double dx = parts[0].Placement.X - parts[1].Placement.X;
                double dy = parts[0].Placement.Y - parts[1].Placement.Y;
                return (dx * dx) + (dy * dy);
            }
            if (parts.Count == 3)
                return TriangleArea(parts[0], parts[1], parts[2]);

            double score = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                for (int j = i + 1; j < parts.Count; j++)
                {
                    double dx = parts[i].Placement.X - parts[j].Placement.X;
                    double dy = parts[i].Placement.Y - parts[j].Placement.Y;
                    score += Math.Sqrt((dx * dx) + (dy * dy));
                }
            }
            return score;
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

        public string GetBoardPlacementStatusTip(ObservableCollection<PartModel> pickList)
        {
            if (pickList == null || pickList.Count == 0)
                return "No pick list loaded.";

            MachineModel machine = MachineModel.Instance;
            int queued = 0;
            foreach (var part in pickList)
            {
                if (!part.IsQueued)
                    continue;
                queued++;
                if (part.IsAssigned == false)
                    return "Queued part " + part.Designator + " has no feeder assigned.";
                var area = machine.Settings.GetArea(Constants.AREA_FEEDER_QR_NAME);
                Position3D machinePoint = MapPartToMachine(part.Placement.X, part.Placement.Y);
                if (machinePoint.X > Constants.TRAVEL_LIMIT_X_MM || machinePoint.X < 0 || machinePoint.Y > area.Bounds.Y || machinePoint.Y < 0)
                    return "Queued part " + part.Designator + " is outside the placement area.";
            }
            if (queued == 0)
                return "No parts are queued for placement.";
            return "Pick list ready: queued parts are assigned and inside the placement area.";
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
