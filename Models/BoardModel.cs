using System.Collections.ObjectModel;
using System.ComponentModel;
using Picky8.Utilities;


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
                
        public BoardModel()
        {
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
                    if ((part.Placement.X * Constants.MIL_TO_MM) + Origin.X > Constants.TRAVEL_LIMIT_X_MM)
                        return StateFactory.CreateError();
                    if ((part.Placement.X * Constants.MIL_TO_MM) + Origin.X < 0)
                        return StateFactory.CreateError();
                    if ((part.Placement.Y * Constants.MIL_TO_MM) + Origin.Y > area.Bounds.Y)
                        return  StateFactory.CreateError();
                    if ((part.Placement.Y * Constants.MIL_TO_MM) + Origin.Y < 0)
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
