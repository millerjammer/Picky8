
using Newtonsoft.Json;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows.Input;
using Picky8;
using System.Diagnostics;
using Picky8.Models;    


namespace Picky8
{
    public class CassetteViewModel(CassetteModel cassette)
    {
        public MachineModel Machine = MachineModel.Instance;
        public CassetteModel Cassette { get; } = cassette;
  
        public ICommand GoToCassetteOriginCommand => new RelayCommand(GoToCassetteOrigin);
        private void GoToCassetteOrigin()
        {
            //double y = Machine.Cal.QRRegion.Y + (Machine.Cal.QRRegion.Height / 2);
            //Machine.Messages.Add(GCommand.G_SetPosition(Constants.TRAVEL_LIMIT_X_MM, y, 0, 0, 0));
            Machine.Messages.Add(GCommand.G_SetPosition(Cassette.Origin.X, Cassette.Origin.Y, 0, 0, 0));

        }
    }
}
