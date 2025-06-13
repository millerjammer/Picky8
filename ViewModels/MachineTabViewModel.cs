using Newtonsoft.Json.Linq;
using System.Linq;
using System.Windows.Input;

namespace Picky8
{


    public class MachineTabViewModel 
    {
        /* Listen for changes on the machine properties and propagate to UI */
        private MachineModel machine = MachineModel.Instance;
        public MachineModel Machine { get { return machine; }}
                 
        public double distanceToAdvance;

        public MachineTabViewModel()
        {
        }

        

        /*** Home ***********************************************************/

        public ICommand ButtonXZYHomeCommand { get { return new RelayCommand(ButtonXYZHome); } }
        private void ButtonXYZHome()
        {
           // machine.downCamera.StartVideoCaptureStream();
            machine.Messages.Add(GCommand.G_SetZPosition(0));
            machine.Messages.Add(GCommand.G_FindMachineHome());
        }

        /**** X, Y, Z *******************************************************/

        public ICommand ButtonXLeftCommand { get { return new RelayCommand(ButtonXLeft); } }
        private void ButtonXLeft()
        {
            MachineMessage.Pos dest = machine.Messages.Last().target;
            double dest_z = machine.Current.Z;   // Needed if following a triggered probe command
            machine.Messages.Add(GCommand.G_SetPosition(dest.x + distanceToAdvance, dest.y, dest_z, dest.a, dest.b));
        }

        public ICommand ButtonXRightCommand { get { return new RelayCommand(ButtonXRight); } }
        private void ButtonXRight()
        {
            MachineMessage.Pos dest = machine.Messages.Last().target;
            double dest_z = machine.Current.Z;   // Needed if following a triggered probe command
            machine.Messages.Add(GCommand.G_SetPosition(dest.x - distanceToAdvance, dest.y, dest_z, dest.a, dest.b));
        }

        public ICommand ButtonYUpCommand { get { return new RelayCommand(ButtonYUp); } }
        private void ButtonYUp()
        {
            MachineMessage.Pos dest = machine.Messages.Last().target;
            double dest_z = machine.Current.Z;   // Needed if following a triggered probe command
            machine.Messages.Add(GCommand.G_SetPosition(dest.x, dest.y - distanceToAdvance, dest_z, dest.a, dest.b));
        }

        public ICommand ButtonYDownCommand { get { return new RelayCommand(ButtonYDown); } }
        private void ButtonYDown()
        {
            MachineMessage.Pos dest = machine.Messages.Last().target;
            double dest_z = machine.Current.Z;   // Needed if following a triggered probe command
            machine.Messages.Add(GCommand.G_SetPosition(dest.x, dest.y + distanceToAdvance, dest_z, dest.a, dest.b));
        }

        /****  Z-Axis *******************************/

        public ICommand ButtonZUpCommand { get { return new RelayCommand(ButtonZUp); } }
        private void ButtonZUp()
        {
            double dest_z = machine.Current.Z;   // Needed if following a triggered probe command
            machine.Messages.Add(GCommand.G_SetZPosition(dest_z - distanceToAdvance));
            machine.Messages.Add(GCommand.G_EndstopStates());
        }

        public ICommand ButtonZDownCommand { get { return new RelayCommand(ButtonZDown); } }
        private void ButtonZDown()
        {
            double dest_z = machine.Current.Z;   // Needed if following a triggered probe command
            machine.Messages.Add(GCommand.G_ProbeZ(dest_z + distanceToAdvance));
            machine.Messages.Add(GCommand.G_EndstopStates());
        }
        public ICommand ButtonZHomeCommand { get { return new RelayCommand(ButtonZHome); } }
        private void ButtonZHome()
        {
            double dest_z = machine.Current.Z;   // Needed if following a triggered probe command
            machine.Messages.Add(GCommand.G_SetZPosition(0));
        }

        /**  R-Axis *******************************/
        public ICommand ButtonRLeftCommand { get { return new RelayCommand(ButtonRLeft); } }
        private void ButtonRLeft()
        {
            double value = (machine.CurrentA - distanceToAdvance) > 0 ? machine.CurrentA - distanceToAdvance : 0;
            machine.Messages.Add(GCommand.G_SetRotation(value));  
        }

        public ICommand ButtonRRightCommand { get { return new RelayCommand(ButtonRRight); } }
        private void ButtonRRight()
        {
            double value = (machine.CurrentA + distanceToAdvance) < 360 ? machine.CurrentA + distanceToAdvance : 360;
            machine.Messages.Add(GCommand.G_SetRotation(value));  
        }

        /** Advance *********************************/
        public ICommand ButtonBLeftCommand { get { return new RelayCommand(ButtonBLeft); } }
        private void ButtonBLeft()
        {
            machine.CurrentB -= distanceToAdvance;
            machine.Messages.Add(GCommand.G_DriveTapeAdvance((int)distanceToAdvance));
        }

        public ICommand ButtonBRightCommand { get { return new RelayCommand(ButtonBRight); } }
        private void ButtonBRight()
        {
            machine.CurrentB += distanceToAdvance;
            machine.Messages.Add(GCommand.G_DriveTapeAdvance((int)(-distanceToAdvance)));
        }

        /**  Toggle Switches *******************************/
        public ICommand ButtonLightCommand { get { return new RelayCommand(ButtonLight); } }
        private void ButtonLight()
        {
            if (machine.IsIlluminatorActive == true)
                machine.Messages.Add(GCommand.G_EnableIlluminator(false));
            else
                machine.Messages.Add(GCommand.G_EnableIlluminator(true));
        }

        public ICommand ButtonUpLightCommand { get { return new RelayCommand(ButtonUpLight); } }
        private void ButtonUpLight()
        {
            if (machine.IsCalIlluminatorActive == true)
                machine.Messages.Add(GCommand.G_EnableCalIlluminator(false));
            else
                machine.Messages.Add(GCommand.G_EnableCalIlluminator(true));
        }

        public ICommand ButtonPumpCommand { get { return new RelayCommand(ButtonPump); } }
        private void ButtonPump()
        {
            if (machine.IsPumpActive == true)
                machine.Messages.Add(GCommand.G_EnablePump(false));
            else
                machine.Messages.Add(GCommand.G_EnablePump(true));
        }

        public ICommand ButtonValveCommand { get { return new RelayCommand(ButtonValve); } }
        private void ButtonValve()
        {
            if (machine.IsValveActive == true)
                machine.Messages.Add(GCommand.G_EnableValve(false));
            else
                machine.Messages.Add(GCommand.G_EnableValve(true));
        }

        public ICommand ButtonOpenToolCommand { get { return new RelayCommand(ButtonTool); } }
        private void ButtonTool()
        {
            if (machine.IsToolStorageOpen == true)
                machine.Messages.Add(GCommand.G_OpenToolStorage(false));
            else
                machine.Messages.Add(GCommand.G_OpenToolStorage(true));
        }
    }
}
