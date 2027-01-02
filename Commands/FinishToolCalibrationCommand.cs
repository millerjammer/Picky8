using Picky8.Dialogs;
using Picky8.Models;
using Picky8.ViewModels;
using System;
using System.Linq;
using System.Text;
using System.Windows;

namespace Picky8
{
    public class FinishToolCalibrationCommand : MessageRelayCommand
    {
        public MachineMessage msg;
        private readonly PickToolModel tool;

        public FinishToolCalibrationCommand(PickToolModel tool)
        {
            this.tool = tool;
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Finish Tool Calibration\n");
        }

        public MachineMessage GetMessage() => msg;
        public bool PreMessageCommand(MachineMessage msg) => true;

        public bool PostMessageCommand(MachineMessage msg)
        {
            CalibrationModel cal = MachineModel.Instance.Cal;
            if (!cal.PendingRunoutReady || !cal.PendingCamToolReady)
            {
                tool.InvalidateCalibration(tool.TipChanged);
                DebugWrite("Tool calibration did not finish. Results were not saved.");
                return true;
            }

            string body = (cal.PendingCamToolResult ?? cal.PendingRunoutResult ?? "") + "\n\nSave this tool calibration?";
            Application.Current?.Dispatcher?.Invoke(() =>
            {
                var dialog = new ConfirmationDialog();
                dialog.DataContext = new DialogViewModel
                {
                    Title = "Save tool calibration",
                    BodyMessage = body,
                    Button1Text = "Save",
                    Button1Command = new RelayCommand(() =>
                    {
                        Save();
                        dialog.Close();
                    }),
                    Button2Text = "Cancel",
                    Button2Command = new RelayCommand(() => dialog.Close())
                };
                dialog.Owner = Application.Current.Windows.OfType<Window>().SingleOrDefault(w => w.IsActive);
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                dialog.Show();
            });
            return true;
        }

        private void Save()
        {
            CalibrationModel cal = MachineModel.Instance.Cal;
            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            tool.RunoutCenterX = cal.PendingRunoutCenterX;
            tool.RunoutCenterY = cal.PendingRunoutCenterY;
            tool.RunoutRadiusPx = cal.PendingRunoutRadius;
            tool.RunoutPhaseDeg = cal.PendingRunoutPhase;
            tool.RunoutResult = cal.PendingRunoutResult;
            tool.RunoutSaved = true;
            tool.RunoutSavedAt = now;
            tool.TipOffsetXmm = cal.PendingCamToolX;
            tool.TipOffsetYmm = cal.PendingCamToolY;
            tool.TipOffsetSaved = true;
            tool.CamToToolX = cal.PendingCamToolX;
            tool.CamToToolY = cal.PendingCamToolY;
            tool.CamToToolResult = cal.PendingCamToolResult;
            tool.CamToToolSaved = true;
            tool.CamToToolSavedAt = now;
            tool.MarkCalibrationValid();
        }

        private static void DebugWrite(string text)
        {
            System.Diagnostics.Debug.WriteLine(text);
        }
    }
}
