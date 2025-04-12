using System.ComponentModel;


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

        public State State
        {
            get { return getCurrentBoardState(); }
        }

        public BoardModel()
        {
            
        }

        public State getCurrentBoardState()
        {
            MachineModel machine = MachineModel.Instance;
            ProjectModel project = ProjectModel.Instance;
            
            foreach (var part in project.PickList)
            {
                var area = machine.Settings.GetArea(Constants.AREA_FEEDER_QR_NAME);
                if (part.IsQueued)
                {
                    if ((part.Placement.X * Constants.MIL_TO_MM) + Origin.X > Constants.TRAVEL_LIMIT_X_MM)
                        return State.Error;
                    if ((part.Placement.X * Constants.MIL_TO_MM) + Origin.X < 0)
                        return State.Error;
                    if ((part.Placement.Y * Constants.MIL_TO_MM) + Origin.Y > area.Bounds.Y)
                        return State.Error;
                    if ((part.Placement.Y * Constants.MIL_TO_MM) + Origin.Y < 0)
                        return State.Error;
                }
            }
            return State.Ready;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
