using System;
using System.Text;
using System.Diagnostics;

namespace Picky8
{
    public class GetZProbeCommand : MessageRelayCommand
    /*----------------------------------------------------------------------
     * This command writes the current Z location the Z Probe Calibration 
     * field.
     * --------------------------------------------------------------------*/
    {
        public MachineMessage msg;
        public Position3D pos_to_update;
        private int delay;
        private double z_offset;
        
        public GetZProbeCommand(Position3D z_pos_to_update, double _z_offset = 0)
        {
            pos_to_update = z_pos_to_update;
            z_offset = _z_offset;
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Set Tool Calibration\n");
            delay = (200 / Constants.QUEUE_SERVICE_INTERVAL);
        }

        public MachineMessage GetMessage()
        {
            return msg;
        }

        public bool PreMessageCommand(MachineMessage msg)
        {
            return true;
        }

        public bool PostMessageCommand(MachineMessage msg)
        {
            if (delay-- > 0)
                return false;
            MachineModel machine = MachineModel.Instance;
            pos_to_update.Z = machine.Current.Z + z_offset;
            Debug.WriteLine("Last Z Result: " + machine.Current.Z + "mm. Using " + z_offset);
            return true;
        }
    }
}
