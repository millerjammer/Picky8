using System.Text;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.ComponentModel;
using System.IO;
using System.Windows.Input;
using Picky8.Dialogs;
using Picky8.ViewModels;
using System.Windows;
using Picky8.Models;
using System.Reflection.PortableExecutable;

namespace Picky8
{
    public class CalculateZStepsPerMMCommand : MessageRelayCommand
    /*------------------------------------------------------------------------------
    * UPDATES Steps Per MM for Z
    *-------------------------------------------------------------------------------*/
    {
        public MachineMessage msg;

        public CalculateZStepsPerMMCommand()
        {
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Calculate Z Steps Per MM\n");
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
            MachineModel machine = MachineModel.Instance;
            double measuredDistance = machine.Cal.Target.LowerPad.Z - machine.Cal.Target.UpperPad.Z;
            if (measuredDistance <= 0)
                throw new ArgumentException("Measured distance is zero or negative; z1 and z2 must be different.");
            double correctionFactor = measuredDistance / CalTargetModel.UPPER_LOWER_PAD_Z_MM;
            machine.Cal.CalculatedStepsPerUnitZ = machine.Cal.StepsPerUnitZ * correctionFactor;

            Debug.WriteLine("Z Cal: Measured: " + measuredDistance + "mm Correction: " + correctionFactor);
            // Alert User to next steps 
            Application.Current.Dispatcher.Invoke(() =>
            {
                var dialog = new ConfirmationDialog();

                dialog.DataContext = new DialogViewModel
                {
                    Title = "Z Calibration Complete",
                    BodyMessage = "Updated Steps/mm.  Review results, if acceptable, click 'Write to EEPROM'.",
                    Button1Text = "OK",
                    Button1Command = new RelayCommand(() => dialog.Close())
                };

                dialog.Owner = Application.Current.Windows.OfType<System.Windows.Window>().SingleOrDefault(w => w.IsActive);
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                dialog.Show();
            });

            return true;
        }
    }
}
