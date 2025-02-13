

namespace Picky8
{
    internal class FeederViewModel 
    {
        public MachineModel machine { get; set; }
        private FeederModel feeder 
        {
            get { return machine?.SelectedCassette?.SelectedFeeder; }
        }
        
        public FeederViewModel()
        {
            machine = MachineModel.Instance;
        }
    }
}

