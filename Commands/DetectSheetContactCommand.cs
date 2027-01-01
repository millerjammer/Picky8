using OpenCvSharp;
using Picky8.Utilities;
using System.Diagnostics;
using System.Text;

namespace Picky8
{
    public class DetectSheetContactCommand : MessageRelayCommand
    {
        public MachineMessage msg;
        private readonly CameraModel camera;
        private readonly Position3D contact;
        private readonly Position3D shadow;
        private int waits;

        public DetectSheetContactCommand(CameraModel camera, Position3D contact, Position3D shadow)
        {
            this.camera = camera;
            this.contact = contact;
            this.shadow = shadow;
            msg = new MachineMessage();
            msg.messageCommand = this;
            msg.cmd = Encoding.ASCII.GetBytes("J102 Detect Sheet Contact\n");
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
            if (camera?.ColorImage == null || camera.ColorImage.Empty())
            {
                waits++;
                return waits >= 20;
            }

            using Mat frame = camera.ColorImage.Clone();
            SheetContactResult found = SheetContactDetector.Detect(frame);
            if (!found.Found)
            {
                waits++;
                if (waits < 12)
                    return false;
                contact.Quality = 0;
                Debug.WriteLine("Sheet contact not found.");
                return true;
            }

            contact.X = found.ContactX;
            contact.Y = found.ContactY;
            contact.Quality = 1;
            shadow.X = found.ShadowX;
            shadow.Y = found.ShadowY;
            shadow.Quality = 1;
            Debug.WriteLine(string.Format("Sheet contact {0:F1},{1:F1} shadow {2:F1},{3:F1}", contact.X, contact.Y, shadow.X, shadow.Y));
            return true;
        }
    }
}
