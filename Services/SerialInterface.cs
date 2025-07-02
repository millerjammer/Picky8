using System.ComponentModel;
using System.Diagnostics;
using System.IO.Ports;
using System.Text;
using System.Text.RegularExpressions;
using System.Timers;



namespace Picky8
{
    public class SerialInterface : INotifyPropertyChanged
    {
        private static byte[] serial_buffer = new byte[Constants.MAX_BUFFER_SIZE];
        private static int s_in = 0;
        
        MachineModel machine;
        private static MachineMessage.Pos lastPos = new MachineMessage.Pos();

        private string comPortStatus;
        public string ComPortStatus
        {
            get { return comPortStatus; }
            set { comPortStatus = value; OnPropertyChanged(nameof(ComPortStatus)); }
        }

        private string comPortName = Constants.SERIAL_PORT;
        public string ComPortName
        {
            get { return comPortName; }
            set { comPortName = value; OnPropertyChanged(nameof(ComPortName)); }
        }

        private SerialPort serialPort;
        System.Timers.Timer msgTimer;

        public SerialInterface()
        {
            machine = MachineModel.Instance;

            /* Create Serial Port */
            serialPort = new SerialPort();
            serialPort.PortName = ComPortName;
            serialPort.BaudRate = 115200;
            /* The following is critial! Or no RX for you */
            serialPort.RtsEnable = true;
            serialPort.DtrEnable = true;
            serialPort.PinChanged += SerialPort_PinChanged;

            /* Start a Timer to Handle Message Queue */
            msgTimer = new System.Timers.Timer();
            msgTimer.Elapsed += new ElapsedEventHandler(OnTimer);
            msgTimer.Interval = Constants.OPEN_PORT_INTERVAL;
            msgTimer.Enabled = true;
        }
           

        public void Dispose()
        {
            serialPort.Dispose();
            msgTimer.Stop();
            msgTimer.Close();
            msgTimer.Dispose();

        }

        private bool StartSerialPortCommunication()
        {
            try
            {
                serialPort.Open();
            }
            catch (Exception exc)
            {
                ComPortStatus = string.Format("Disconnected: {0}", ComPortName);
                Debug.WriteLine("Couldn't Open Port:" + exc.Message);
                return false;
            }
            if (serialPort.IsOpen)
            {
                serialPort.DiscardInBuffer();
                serialPort.DiscardOutBuffer();
                serialPort.ReadExisting();
                ComPortStatus = string.Format("Connected: {0}", ComPortName);
                Debug.WriteLine("machine Serial Port Opened. " + System.Environment.CurrentDirectory);
            }

            /* Initial Command Queue */
            App.Current.Dispatcher.Invoke(() =>
            {
                machine.RxMessageCount = 0;
                machine.Messages.Clear();
                machine.Messages.Add(GCommand.G_SetAutoPositionReporting(true));
                machine.Messages.Add(GCommand.G_EnableIlluminator(true));
                machine.Messages.Add(GCommand.G_EnablePump(false));
                machine.Messages.Add(GCommand.G_OpenToolStorage(false));
                machine.Messages.Add(GCommand.G_GetStepsPerUnit());
                machine.Messages.Add(GCommand.G_SetAbsolutePositioningMode(true));
                machine.Messages.Add(GCommand.G_SetZPosition(0));
                machine.Messages.Add(GCommand.G_SetPressureSensor(Constants.PRESSURE_DELTA_THRESHOLD));
                machine.Messages.Add(GCommand.G_SetXYBacklashCompensationOff());
            });
            
            return true;
        }

        private void SerialPort_PinChanged(object sender, SerialPinChangedEventArgs e)
        {
            if (e.EventType == System.IO.Ports.SerialPinChange.CDChanged || e.EventType == System.IO.Ports.SerialPinChange.DsrChanged || e.EventType == System.IO.Ports.SerialPinChange.Break)
            {
                // Handle the disconnection if the DCD or DSR pins change state
                Debug.WriteLine("Serial port disconnected.");
                ComPortStatus = string.Format("Disconnected: {0}", ComPortName);
                // Perform cleanup or reconnection logic as necessary
                if (serialPort.IsOpen)
                {
                    serialPort.Close();
                    Debug.WriteLine("Serial port closed.");
                    ComPortStatus = string.Format("Port Closed: {0}", ComPortName);
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }


        public void OnTimer(object source, ElapsedEventArgs e)
        /************************************************************
         * Yes, it's all handled on a timer rather than when data comes
         * in.  This reduces overhead since it's more likely there's a 
         * complete message in the queue to process. 
         * **********************************************************/
        {
            if (serialPort.IsOpen)
            {
                ServiceInboundMessages();
                if (machine.Messages.Count() > 0 && machine.Messages.Count() > machine.RxMessageCount)
                {
                    MachineMessage msg = machine.Messages.ElementAt(machine.RxMessageCount);
                    ServiceOutboundMessage(msg);
                }
            }
            else
            // Port not open try to re-open on slower tapeInterval
            {
                if (StartSerialPortCommunication())
                {
                    msgTimer.Interval = Constants.QUEUE_SERVICE_INTERVAL;
                }
                else
                {
                    msgTimer.Interval = Constants.OPEN_PORT_INTERVAL;
                }
            }
        }

        private void ServiceInboundMessages()
        /********************************************************************
         * Checks and processes serial data from the machine.
         * Returns true if a command was successfully parsed.
         *********************************************************************/
        {

            int length, i, j, k;
            int bytes_read;
            MachineMessage msg;
            byte[] sbuf = new byte[4096]; ;


            /**** Read the port, stick it at end of the main buffer *****/
            bytes_read = serialPort.Read(sbuf, 0, serialPort.BytesToRead);
            for (i = 0; i < bytes_read; i++)
                serial_buffer[s_in++] = sbuf[i];

            //Try to read messages if we got a \n in the buffer
            while (Array.IndexOf(serial_buffer, (byte)'\n') >= 0)
            {
                length = Array.IndexOf(serial_buffer, (byte)'\n') + 1;

                //There are enough bytes to parse a message, first, write what we got
                //for (j = 0; j < length; j++)
                //Debug.Write((char)serial_buffer[j]);

                //Check return message, OK message is always the last to send
                if (machine.Messages.Count > 0 && machine.Messages.Count > machine.RxMessageCount)
                {
                    msg = machine.Messages.ElementAt(machine.RxMessageCount);
                    if (msg.state == MachineMessage.MessageState.PendingOK)
                    {
                        if (serial_buffer[0] == (byte)'o' && serial_buffer[1] == (byte)'k')
                        {
                            for (j = 0; j < length; j++)
                                Debug.Write((char)serial_buffer[j]);
                            // Parse Steps per Unit
                            if (msg.cmdString.StartsWith("M92") || msg.cmdString.StartsWith("M503") || msg.cmdString.StartsWith("M119"))
                            {
                                // The OK comes out AFTER the result - result parsed below
                                msg.state = MachineMessage.MessageState.Complete;
                                machine.RxMessageCount++;
                            }
                            // Parse Down Illuminator Status
                            else if (msg.cmdString.StartsWith("M260"))
                            {
                                string pattern = @"B(\d{1,3})";     // Find first B0 (device) then capture the value
                                Regex regex = new Regex(pattern);
                                MatchCollection matches = regex.Matches(Encoding.UTF8.GetString(msg.cmd));
                                if (matches[1].Value == "B0" && matches[2].Value == "B128")
                                {
                                    Debug.WriteLine("down illuminator off");
                                    machine.backIlluminatorActive(false);
                                }
                                else if (matches[1].Value == "B0" && matches[2].Value == "B178")
                                {
                                    Debug.WriteLine("down illuminator on");
                                    machine.backIlluminatorActive(true);
                                }
                                // Ack all I2C messages
                                msg.state = MachineMessage.MessageState.Complete;
                                machine.RxMessageCount++;
                            }
                            // Parse Up Illuminator Status
                            else if (msg.cmdString.StartsWith("M150"))
                            {
                                string pattern = @"S\d";
                                Regex regex = new Regex(pattern);
                                MatchCollection matches = regex.Matches(Encoding.UTF8.GetString(msg.cmd));
                                if (matches.Count > 0)
                                {
                                    Debug.WriteLine("up/cal illuminator off");
                                    machine.backCalIlluminatorActive(false);
                                }
                                else
                                {
                                    Debug.WriteLine("up/cal illuminator on");
                                    machine.backCalIlluminatorActive(true);
                                }
                                // Ack all I2C messages
                                msg.state = MachineMessage.MessageState.Complete;
                                machine.RxMessageCount++;
                            }
                            // Parse Fan Status
                            else if (msg.cmdString.StartsWith("M106"))
                            {
                                string pattern = @"(?<=[P|S])\d+";     // Find first P[device] then capture S[value]
                                Regex regex = new Regex(pattern);
                                MatchCollection matches = regex.Matches(Encoding.UTF8.GetString(msg.cmd));
                                msg.state = MachineMessage.MessageState.Complete;
                                machine.RxMessageCount++;
                                if (matches[0].Value == "0" && matches[1].Value == "0")
                                {
                                    Debug.WriteLine("vent off");
                                    machine.backValveActive(false);
                                }
                                else if (matches[0].Value == "0" && matches[1].Value == "255")
                                {
                                    Debug.WriteLine("vent on");
                                    machine.backValveActive(true);
                                }
                            }
                            // Parse Servo Status
                            else if (msg.cmdString.StartsWith("M280"))
                            {
                                string pattern = @"(?<=[P|S])\d+";     // Find first P[device] then capture S[value]
                                Regex regex = new Regex(pattern);
                                MatchCollection matches = regex.Matches(Encoding.UTF8.GetString(msg.cmd));
                                msg.state = MachineMessage.MessageState.Complete;
                                machine.RxMessageCount++;
                                if (matches[0].Value == "0" && matches[1].Value == "68")
                                {
                                    Debug.WriteLine("tools open");
                                    machine.backToolStorageOpen(true);
                                }
                                else if (matches[0].Value == "0" && matches[1].Value == "9")
                                {
                                    Debug.WriteLine("tools closed");
                                    machine.backToolStorageOpen(false);
                                }
                            }
                            // Parse Pin Set State Command
                            else if (msg.cmdString.StartsWith("M42 "))
                            {
                                string pattern = @"(?<=[P|S])\d+";
                                Regex regex = new Regex(pattern);
                                MatchCollection matches = regex.Matches(Encoding.UTF8.GetString(msg.cmd));
                                msg.state = MachineMessage.MessageState.Complete;
                                machine.RxMessageCount++;
                                if (matches[0].Value == "203")
                                {
                                    if (matches[1].Value == "0")
                                    {
                                        Debug.WriteLine("valve off");
                                        machine.backValveActive(false);
                                    }
                                    else
                                    {
                                        Debug.WriteLine("valve on");
                                        machine.backValveActive(true);
                                    }
                                }
                                else if (matches[0].Value == "207")
                                {
                                    if (matches[1].Value == "0")
                                    {
                                        Debug.WriteLine("pump off");
                                        machine.backPumpActive(false);
                                    }
                                    else
                                    {
                                        Debug.WriteLine("pump on");
                                        machine.backPumpActive(true);
                                    }
                                }
                            }
                            else if (msg.cmdString.StartsWith("G90"))
                            {

                                msg.state = MachineMessage.MessageState.Complete;
                                machine.RxMessageCount++;
                            }
                            else if (msg.cmdString.StartsWith("G91"))
                            {

                                msg.state = MachineMessage.MessageState.Complete;
                                machine.RxMessageCount++;
                            }
                            else if (msg.cmdString.StartsWith("J102*"))
                            {
                                //Custom G-code - process PostMessage
                                if (msg.messageCommand.PostMessageCommand(msg) == true)
                                {
                                    msg.state = MachineMessage.MessageState.Complete;
                                    machine.RxMessageCount++;
                                }
                            }
                            else
                            {
                                //Some message we don't care about, mark it complete
                                msg.state = MachineMessage.MessageState.Complete;
                                machine.RxMessageCount++;
                            }
                        }
                        // Handle commands do not output an OK to the serial port - these are mostly camera commands
                        else if (msg.cmdString.StartsWith("J102"))
                        {
                            if (msg.messageCommand.PostMessageCommand(msg) == true)
                            {
                                msg.state = MachineMessage.MessageState.Complete;
                                machine.RxMessageCount++;
                            }
                        }
                        //Message ("M503") output comes before OK ends with ok
                        else if (msg.cmdString.StartsWith("M503"))
                        {
                            machine.Settings.Response += Encoding.UTF8.GetString(serial_buffer, 0, Array.IndexOf(serial_buffer, (byte)'\n') + 1);
                        }
                        // Get Parse Endstop Status ("M119") ok comes AFTER DATA
                        else if (msg.cmdString.StartsWith("M119"))
                        {
                            string pattern = @"z_probe:\s*(\w+)";
                            Regex regex = new Regex(pattern);
                            MatchCollection matches = regex.Matches(Encoding.UTF8.GetString(serial_buffer));
                            machine.IsZProbeAtLimit = matches[0].Value == "z_probe: open" ? true : false;
                            msg.cmdString = string.Format("Z_PROBE Endpoint Status") + msg.cmdString.Substring(4);  // Ignore this command
                        }
                    }
                    // Messages waiting for valid position = Target position
                    if (msg.state == MachineMessage.MessageState.PendingPosition && isPositionGood(msg))
                    {
                        msg.state = MachineMessage.MessageState.Complete;
                        machine.RxMessageCount++;
                    }
                    //Get Steps Response from query ("M92") ok comes AFTER DATA
                    else if (serial_buffer[2] == (byte)'M' && serial_buffer[3] == (byte)'9' && serial_buffer[4] == (byte)'2')
                    {
                        string pattern = @"(\d+\.\d+)";     // Define a regular expression pattern for extracting doubles
                        Regex regex = new Regex(pattern);
                        MatchCollection matches = regex.Matches(Encoding.UTF8.GetString(serial_buffer));
                        machine.Cal.StepsPerUnitX = double.Parse(matches[0].Value);
                        machine.Cal.StepsPerUnitY = double.Parse(matches[1].Value);
                        machine.Cal.StepsPerUnitZ = double.Parse(matches[2].Value);
                    }
                }

                //Handle Unsolicited Messages
                if (serial_buffer[0] == (byte)'X' && serial_buffer[1] == (byte)':')
                {
                    getPositionFromMessage();
                }

                //Fixup the byte buffer by moving unread bytes and the pointer
                for (k = 0; k < Constants.MAX_BUFFER_SIZE - length; k++)
                {
                    serial_buffer[k] = serial_buffer[k + length];
                }
                s_in = Array.IndexOf(serial_buffer, (byte)'\n') + 1;
            }
            return;

        }



        private void ServiceOutboundMessage(MachineMessage msg)
        /********************************************************************
        * This is outbound messages to the machine.  If there is still a pending 
        * message, no new message is sent
        * Returns 'true' if a message was sent.
        *********************************************************************/
        {

            if (msg.state == MachineMessage.MessageState.Complete)
                return;
            if (msg.state == MachineMessage.MessageState.ReadyToSend)
            {
                machine.SelectedMachineMessage = machine.Messages.ElementAt(machine.Messages.IndexOf(msg));
                if (machine.isMachinePaused == false || machine.advanceNextMessage == true)
                {
                    msg.delay -= Constants.QUEUE_SERVICE_INTERVAL;
                    if (msg.delay <= 0)
                    {
                        msg.state = MachineMessage.MessageState.PendingDelay;
                    }
                }
            }
            if (msg.state == MachineMessage.MessageState.PendingDelay)
            {
                if (machine.isMachinePaused == false || machine.advanceNextMessage == true)
                    msg.delay -= Constants.QUEUE_SERVICE_INTERVAL;

                if (msg.delay <= 0)
                {
                    // Set message start time
                    DateTimeOffset now = DateTimeOffset.UtcNow;
                    msg.start_time = now.ToUnixTimeMilliseconds();
                    // Send Message, if this is a G-Code
                    if ((msg.cmd[0] == 'G') || (msg.cmd[0] == 'M'))
                    {
                        int len = Array.LastIndexOf(msg.cmd, (byte)'\n');
                        serialPort.Write(msg.cmd, 0, len + 1);
                    }
                    else if (msg.cmdString.StartsWith("J102"))
                    {
                        msg.messageCommand.PreMessageCommand(msg);
                        if (msg.cmd[4] == '*')
                        {
                            int len = Array.LastIndexOf(msg.cmd, (byte)'*');
                            msg.cmd[len] = (byte)'\n';
                            serialPort.Write(msg.cmd, 5, len + 1 - 5);
                        }
                    }
                    // Reset the Next button
                    machine.advanceNextMessage = false;
                    msg.state = MachineMessage.MessageState.PendingOK;
                    msg.delay = 0;
                }
            }
            return;
        }

        private bool getPositionFromMessage()
        /********************************************************************
         * Helper - Updates current position and message
         *********************************************************************/
        {
            // Define a regular expression pattern for extracting doubles

            bool isInMotion = false;
            string pattern = @"(?<=:)([-+]?\d+(?:\.\d+)?)";
            double x, y, z, a, b, p;
            Regex regex = new Regex(pattern);

            // Match the pattern in the input string
            MatchCollection matches = regex.Matches(Encoding.UTF8.GetString(serial_buffer));

            try
            {
                x = double.Parse(matches[0].Value);
                y = double.Parse(matches[1].Value);
                z = double.Parse(matches[2].Value);
                a = double.Parse(matches[3].Value);
                p = (double.Parse(matches[4].Value) / 65535) * Constants.PRESSURE_SENSOR_RANGE_MAX;
            }catch (Exception e)
            {
                Debug.WriteLine("This Buffer: " + Encoding.UTF8.GetString(serial_buffer));
                Debug.WriteLine("Parse Exception: " + e.ToString());
                return true;
            }

            if (machine.Current.X != x)
            {
                isInMotion = true;
                machine.Current.X = x;
            }
            if (machine.Current.Y != y)
            {
                isInMotion = true;
                machine.Current.Y = y;
            }
            if (machine.Current.Z != z)
            {
                isInMotion = true;
                machine.Current.Z = z;
            }
            if (machine.CurrentA != a)
            {
                isInMotion = true;
                machine.CurrentA = a;
            }
            if (machine.CurrentP != p)
            {
                machine.CurrentP = p;
            }
            machine.IsMachineInMotion = isInMotion;


            return true;
        }

        private bool isPositionGood(MachineMessage msg)
        /********************************************************************
        * Helper - Checks if the machine has arrived and location is stable. 
        * Generally used by morph commands that can't use FinishMoves()
        *********************************************************************/
        {
            bool pOK = false;

            // Make sure machine has stopped
            if ((machine.Current.X == lastPos.x) && (machine.Current.Y == lastPos.y) && (machine.Current.Z == lastPos.z) && (machine.CurrentA == lastPos.a) && (machine.CurrentB == lastPos.b))
            {
                if ((Math.Abs(lastPos.x - msg.target.x) < 1))
                {
                    if ((Math.Abs(lastPos.y - msg.target.y) < 1))
                    {
                        if ((Math.Abs(lastPos.z - msg.target.z) < 20))
                        {
                            if ((Math.Abs(lastPos.a - msg.target.a) < 1))
                            {
                                if ((Math.Abs(lastPos.b - msg.target.b) < 1))
                                {
                                    pOK = true;
                                }
                            }
                        }
                    }
                }
            }

            lastPos.x = machine.Current.X; lastPos.y = machine.Current.Y; lastPos.z = machine.Current.Z; lastPos.a = machine.CurrentA; lastPos.b = machine.CurrentB;
            return pOK;
        }
    }
}


