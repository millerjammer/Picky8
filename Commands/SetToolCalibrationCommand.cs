using System;
using System.Text;
using System.Diagnostics;

namespace Picky8
{
    public class SetToolCalibrationCommand : MessageRelayCommand
    /*------------------------------------------------------------------------------
     * Thsi command sets the tool's camera settings, captures the tool tip and 
     * calculates it's 3D position.  The tip of the tool must be placed on the
     * calibrated DeckPad or CalPad before issuing this command
     * 
     *-------------------------------------------------------------------------------*/

    {
        public MachineModel machine;
        public MachineMessage msg;

        public PickToolCalPosition CalPosition;
        public CameraSettings CamSettings;
        private long delay = 2000;
        private long start_ms;
       

        public SetToolCalibrationCommand(PickToolCalPosition calPosition, CameraSettings camSettings)
        {
            machine = MachineModel.Instance;
            CalPosition = calPosition;
            CamSettings = camSettings;

            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Set Tool Calibration\n");
 
        }

        public MachineMessage GetMessage()
        {
            return msg;
        }

        public bool PreMessageCommand(MachineMessage msg)
        {
            start_ms = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            machine.downCamera.Settings = CamSettings;
            return true;
        }


        public bool PostMessageCommand(MachineMessage msg)
        {
            // Save Tool Length when calibrating @ the Calibrated Cal Pad 
            double offset_to_head_x = Constants.CAMERA_TO_HEAD_OFFSET_X_MM;
            double offset_to_head_y = Constants.CAMERA_TO_HEAD_OFFSET_Y_MM;
            Position3D calPad = machine.Settings.GetArea(Constants.AREA_UPPER_CAL_NAME).Center;
            if (machine.Current.X == (calPad.X + offset_to_head_x) && machine.Current.Y == (calPad.Y + offset_to_head_y))
            {
                machine.SelectedPickTool.Length = calPad.Z - machine.Current.Z;
                Debug.WriteLine("Captured Length: " + machine.SelectedPickTool.Length);
            }
            // Save Current Z 
            CalPosition.TipPosition.Z = (machine.Current.Z + machine.SelectedPickTool.Length);
            
            // Get 3D Position from Image
            CalPosition.Set3DToolTipFromToolMat(machine.downCamera.DilatedImage, CalPosition.TipPosition.Z);
            // Save The Template Image 
            CalPosition.SaveToolTemplateImage();
            App.Current.Dispatcher.Invoke(() =>
            {
                CalPosition.LoadToolTemplateImage();
            });
            if (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() < (start_ms + delay))
                return false;
            return true;
        }
    }
}

