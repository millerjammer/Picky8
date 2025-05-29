using System;
using System.Text;
using System.Diagnostics;
using Picky8.Models;

namespace Picky8.Commands
{
    public class SetToolOffsetCalibrationCommand : MessageRelayCommand
    /*------------------------------------------------------------------------------
     * This command sets upCamera settings, captures the tool tip and 
     * calculates it's offset.  The tip of the tool must be placed on the
     * calibrated CalPad before issuing this command
     * 
     *-------------------------------------------------------------------------------*/

    {
        public MachineModel machine;
        public MachineMessage msg;

        public PickToolModel Tool;
        public ToolsTabViewModel? ToolsTabVM;
        bool commitCalibration = true;
        private long delay = 1000;
        private long start_ms;


        public SetToolOffsetCalibrationCommand(PickToolModel tool, ToolsTabViewModel? toolsTabVM = null)
        {
            machine = MachineModel.Instance;
            Tool = tool;
            ToolsTabVM = toolsTabVM;

            if (ToolsTabVM?.IsPreviewToolTarget == true)
                commitCalibration = false;

            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Set Tool Offset Calibration\n");

        }

        public MachineMessage GetMessage()
        {
            return msg;
        }

        public bool PreMessageCommand(MachineMessage msg)
        {
            start_ms = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            machine.upCamera.Settings = Tool.ToolCal.ImageSettings.Clone();
            return true;
        }


        public bool PostMessageCommand(MachineMessage msg)
        {
            // Save Tool Length when calibrating @ the Calibrated Cal Pad 
            Position3D calPad = machine.Settings.GetArea(Constants.AREA_UPPER_CAL_NAME).Center;
            machine.SelectedPickTool.Length = calPad.Z - machine.Current.Z;
            Debug.WriteLine("Calculated Length: " + machine.SelectedPickTool.Length);

            // Wait for delay and Camera to catch-up 
            if (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() < (start_ms + delay))
                return false;

            // Get 3D Position from Image and Z from current position
            Tool.ToolCal.SetTipOffsetForZ(machine.upCamera.DilatedImage, (machine.Current.Z + machine.SelectedPickTool.Length));

            // Is preview mode active
            if (ToolsTabVM?.IsPreviewToolTarget == true)
                return false;

            // Check to see if this started as a preview and, if so, save
            if (commitCalibration)
            {
                // Save The Template Image and the Image Settings
                Tool.ToolCal.ImageSettings = machine.upCamera.Settings;
                Tool.ToolCal.SaveToolOffsetTemplateImage();
                App.Current.Dispatcher.Invoke(() =>
                {
                    Tool.ToolCal.LoadToolOffsetTemplateImage();
                });
            }

            return true;
        }
    }
}

