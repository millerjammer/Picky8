using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO.Ports;
using System.Text;
using System.Text.RegularExpressions;
using System.Timers;
using System.Windows;
using Picky8.Utilities;



namespace Picky8
{
    public class SerialInterface : INotifyPropertyChanged
    {
        private static byte[] serial_buffer = new byte[Constants.MAX_BUFFER_SIZE];
        private static int s_in = 0;
        
        MachineModel machine;
        private static MachineMessage.Pos lastPos = new MachineMessage.Pos();
        private long lastStepperEnableMs = 0;
        private bool awaitingKeepaliveOk = false;

        private string comPortStatus;
        public string ComPortStatus
        {
            get { return comPortStatus; }
            set
            {
                RunOnUi(() =>
                {
                    comPortStatus = value;
                    OnPropertyChanged(nameof(ComPortStatus));
                });
            }
        }

        private string comPortName = Constants.SERIAL_PORT;
        public string ComPortName
        {
            get { return comPortName; }
            set
            {
                RunOnUi(() =>
                {
                    comPortName = value;
                    OnPropertyChanged(nameof(ComPortName));
                });
            }
        }

        private static void RunOnUi(Action action)
        {
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null || dispatcher.CheckAccess())
                action();
            else
                dispatcher.Invoke(action);
        }

        private SerialPort serialPort;
        System.Timers.Timer msgTimer;
        private volatile bool reconnectRequested;
        private int timerBusy;

        public SerialInterface()
        {
            machine = MachineModel.Instance;

            /* Create Serial Port */
            serialPort = new SerialPort();
            ComPortName = GetConfiguredPortName();
            serialPort.PortName = ComPortName;
            serialPort.BaudRate = GetConfiguredBaudRate();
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

        private int GetConfiguredBaudRate()
        {
            int baud = machine?.Settings?.SerialBaudRate ?? 0;
            return baud > 0 ? baud : Constants.SERIAL_BAUD;
        }

        private string GetConfiguredPortName()
        {
            return DeviceEnumerator.NormalizePortName(machine?.Settings?.SerialPortName);
        }

        private bool TryOpenPort(string portName, int baudRate, out string error)
        {
            error = "";
            try
            {
                if (serialPort.IsOpen)
                    serialPort.Close();

                serialPort.PortName = portName;
                serialPort.BaudRate = baudRate;
                Debug.WriteLine(string.Format("Opening serial port {0} at {1} baud.", portName, baudRate));
                serialPort.Open();

                /* DTR/RTS must be enabled after open or the board sends no RX. */
                serialPort.DtrEnable = true;
                serialPort.RtsEnable = true;
                return serialPort.IsOpen;
            }
            catch (Exception exc)
            {
                error = exc.Message;
                Debug.WriteLine(string.Format("Couldn't open {0} at {1} baud: {2}", portName, baudRate, exc.Message));
                try
                {
                    if (serialPort.IsOpen)
                        serialPort.Close();
                }
                catch (Exception closeExc)
                {
                    Debug.WriteLine("Serial close after failed open: " + closeExc.Message);
                }
                return false;
            }
        }

        private static bool IsDriverParameterError(string error)
        {
            return !string.IsNullOrWhiteSpace(error) &&
                   error.IndexOf("parameter is incorrect", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public void RequestReconnect()
        {
            reconnectRequested = true;
        }

        private void ApplyReconnect()
        {
            reconnectRequested = false;
            try
            {
                if (serialPort.IsOpen)
                    serialPort.Close();
            }
            catch (Exception exc)
            {
                Debug.WriteLine("Serial close during reconnect failed: " + exc.Message);
            }

            ComPortName = GetConfiguredPortName();
            machine.IsHomed = false;
            ComPortStatus = string.Format("Reconnecting: {0} @ {1}", ComPortName, GetConfiguredBaudRate());

            if (StartSerialPortCommunication())
                msgTimer.Interval = Constants.QUEUE_SERVICE_INTERVAL;
            else
                msgTimer.Interval = Constants.OPEN_PORT_INTERVAL;
        }

        private bool StartSerialPortCommunication()
        {
            if (serialPort.IsOpen)
                return true;

            string portName = GetConfiguredPortName();
            int requestedBaud = GetConfiguredBaudRate();
            if (!TryResolveMarlinPort(portName, requestedBaud, out portName))
                return false;
            ComPortName = portName;

            string error;
            int openedBaud = requestedBaud;
            if (!TryOpenPort(portName, requestedBaud, out error))
            {
                if (requestedBaud != 115200 && IsDriverParameterError(error) &&
                    TryOpenPort(portName, 115200, out error))
                {
                    openedBaud = 115200;
                    RunOnUi(() =>
                    {
                        if (machine.Settings != null)
                            machine.Settings.SerialBaudRate = 115200;
                    });
                    Debug.WriteLine(string.Format("{0} did not open at {1} baud. Opened at 115200 instead.", portName, requestedBaud));
                }
                else
                {
                    ComPortStatus = string.Format("Couldn't open {0} at {1} baud: {2}", portName, requestedBaud, error);
                    Debug.WriteLine(ComPortStatus);
                    return false;
                }
            }

            if (serialPort.IsOpen)
            {
                serialPort.DiscardInBuffer();
                serialPort.DiscardOutBuffer();
                serialPort.ReadExisting();
                RunOnUi(ResetQueueAfterConnect);
                if (openedBaud != requestedBaud)
                    ComPortStatus = string.Format("Connected: {0} @ {1} after {2} did not open", portName, openedBaud, requestedBaud);
                else
                    ComPortStatus = string.Format("Connected: {0} @ {1}", portName, openedBaud);
                Debug.WriteLine(ComPortStatus + " " + System.Environment.CurrentDirectory);
            }

            /* Initial Command Queue */
            RunOnUi(() =>
            {
                machine.RxMessageCount = 0;
                machine.Messages.Clear();
                machine.Messages.Add(GCommand.G_EnableSteppers(0, true));
                machine.Messages.Add(GCommand.G_SetStepperIdleTimeout(0));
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
                RunOnUi(() =>
                {
                    // Handle the disconnection if the DCD or DSR pins change state
                    Debug.WriteLine("Serial port disconnected.");
                    ComPortStatus = string.Format("Disconnected: {0}", ComPortName);
                    machine.IsHomed = false;
                    // Perform cleanup or reconnection logic as necessary
                    if (serialPort.IsOpen)
                    {
                        serialPort.Close();
                        Debug.WriteLine("Serial port closed.");
                        ComPortStatus = string.Format("Port Closed: {0}", ComPortName);
                    }
                });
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
            if (Interlocked.Exchange(ref timerBusy, 1) == 1)
                return;

            try
            {
                if (reconnectRequested)
                {
                    ApplyReconnect();
                    return;
                }

                if (serialPort.IsOpen)
                {
                    // Queue, bindings, and machine state are UI-owned. Serial I/O for an
                    // already open port stays with this service pass on the UI thread.
                    RunOnUi(ServiceOpenPort);
                }
                else
                // Port not open try to re-open on slower tapeInterval
                {
                    // M115 probing stays off the UI thread so the window does not freeze.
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
            finally
            {
                Interlocked.Exchange(ref timerBusy, 0);
            }
        }

        private void ServiceOpenPort()
        {
            ServiceInboundMessages();
            CompleteReadyCustomCommands();
            CheckPendingTimeout();
            if (machine.Messages.Count() > 0 && machine.Messages.Count() > machine.RxMessageCount)
            {
                MachineMessage msg = machine.Messages.ElementAt(machine.RxMessageCount);
                ServiceOutboundMessage(msg);
            }
            MaybeSendStepperKeepalive();
        }

        private static bool IsMotionCommand(string command)
        {
            if (string.IsNullOrWhiteSpace(command))
                return false;
            string text = command.TrimStart();
            if (text.StartsWith("J102*"))
                text = text.Substring(5);
            return text.StartsWith("G0") || text.StartsWith("G1") || text.StartsWith("G2") ||
                   text.StartsWith("G3") || text.StartsWith("G28") || text.StartsWith("G38") ||
                   text.StartsWith("M400");
        }

        private void CompleteReadyCustomCommands()
        {
            if (machine.Messages.Count == 0 || machine.Messages.Count <= machine.RxMessageCount)
                return;

            MachineMessage msg = machine.Messages.ElementAt(machine.RxMessageCount);
            if (msg.state != MachineMessage.MessageState.PendingOK)
                return;
            // Host-only J102 steps do not receive a firmware ok. Poll them here so a
            // quiet serial port cannot leave the rest of the queue in ReadyToSend.
            if (!msg.cmdString.StartsWith("J102"))
                return;
            if (msg.cmdString.StartsWith("J102*") && msg.expectedOkCount > 0 && msg.receivedOkCount < msg.expectedOkCount)
                return;
            if (msg.messageCommand != null && msg.messageCommand.PostMessageCommand(msg))
                CompleteCurrentMessage(msg);
        }

        private void CheckPendingTimeout()
        {
            if (machine.Messages.Count == 0 || machine.Messages.Count <= machine.RxMessageCount)
                return;

            MachineMessage msg = machine.Messages.ElementAt(machine.RxMessageCount);
            if (msg.state != MachineMessage.MessageState.PendingOK)
                return;
            if (msg.expectedOkCount <= 0)
                return;
            if (msg.timeout <= 0 || msg.start_time <= 0)
                return;

            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (now - msg.start_time <= msg.timeout)
                return;

            if (machine.RxMessageCount == 0)
                Debug.WriteLine(string.Format("No response from {0} - is this the Picky board? Timeout waiting for ok: {1}", ComPortName, msg.cmdString));
            else
                Debug.WriteLine("Timeout waiting for ok: " + msg.cmdString);
            if (machine.RxMessageCount == 0)
                ComPortStatus = string.Format("No response from {0} - is this the Picky board?", ComPortName);
            msg.state = MachineMessage.MessageState.Timeout;
            bool startupTimeout = machine.RxMessageCount == 0;

            if (IsMotionCommand(msg.cmdString))
            {
                machine.isMachinePaused = true;
                machine.IsHomed = false;
            }
            else
            {
                // A settings command that already timed out should not unhome or freeze the queue.
                machine.RxMessageCount++;
            }

            if (startupTimeout)
            {
                try
                {
                    if (serialPort.IsOpen)
                        serialPort.Close();
                }
                catch (Exception exc)
                {
                    Debug.WriteLine("Serial close after startup timeout failed: " + exc.Message);
                }
                msgTimer.Interval = Constants.OPEN_PORT_INTERVAL;
            }
        }

        private void ResetQueueAfterConnect()
        {
            s_in = 0;
            Array.Clear(serial_buffer, 0, serial_buffer.Length);
            awaitingKeepaliveOk = false;
            machine.IsHomed = false;
            machine.isMachinePaused = false;
            machine.advanceNextMessage = false;
        }

        private bool TryResolveMarlinPort(string savedPort, int baudRate, out string portName)
        {
            portName = savedPort;
            bool savedPresent = DeviceEnumerator.PortIsPresent(savedPort);
            string? marlinPort = DeviceEnumerator.FindMarlinPort(savedPresent ? savedPort : null, baudRate);

            if (!string.IsNullOrWhiteSpace(marlinPort))
            {
                if (!string.Equals(marlinPort, savedPort, StringComparison.OrdinalIgnoreCase))
                {
                    string message = string.Format("Saved port {0} did not identify as Marlin. Using {1}, which answered M115.", savedPort, marlinPort);
                    Debug.WriteLine(message);
                    ComPortStatus = message;
                    RunOnUi(() => PersistSerialPort(marlinPort));
                }
                portName = marlinPort;
                return true;
            }

            if (!savedPresent)
            {
                string missing = DeviceEnumerator.DescribeMissingPort(savedPort);
                Debug.WriteLine(missing);
                ComPortStatus = missing;
                return false;
            }

            Debug.WriteLine(string.Format("No Marlin reply on {0}. Opening the saved port anyway.", savedPort));
            return true;
        }

        private void PersistSerialPort(string portName)
        {
            if (machine.Settings == null)
                return;

            RunOnUi(() => machine.Settings.SerialPortName = portName);
            try
            {
                SettingsFile.Save(machine.Settings);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Could not save detected Marlin port: " + ex.Message);
            }
        }

        private void MaybeSendStepperKeepalive()
        {
            if (!serialPort.IsOpen || awaitingKeepaliveOk)
                return;
            if (machine.Messages.Count > machine.RxMessageCount)
                return;

            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (lastStepperEnableMs > 0 && now - lastStepperEnableMs < Constants.STEPPER_KEEPALIVE_MS)
                return;

            try
            {
                serialPort.Write("M17\n");
                awaitingKeepaliveOk = true;
                lastStepperEnableMs = now;
            }
            catch (Exception exc)
            {
                Debug.WriteLine("Stepper keepalive failed: " + exc.Message);
            }
        }

        private int FindNewlineIndex()
        {
            int limit = Math.Min(s_in, serial_buffer.Length);
            for (int i = 0; i < limit; i++)
            {
                if (serial_buffer[i] == (byte)'\n')
                    return i;
            }
            return -1;
        }

        private void ConsumeLine(int length)
        {
            int remaining = s_in - length;
            if (remaining < 0)
                remaining = 0;
            if (remaining > 0)
                Buffer.BlockCopy(serial_buffer, length, serial_buffer, 0, remaining);
            if (remaining < serial_buffer.Length)
                Array.Clear(serial_buffer, remaining, serial_buffer.Length - remaining);
            s_in = remaining;
        }

        private string CurrentLineText(int length)
        {
            return Encoding.UTF8.GetString(serial_buffer, 0, length);
        }

        private bool LineStartsWithOk(int length)
        {
            if (length < 2)
                return false;
            return serial_buffer[0] == (byte)'o' && serial_buffer[1] == (byte)'k';
        }

        private void ParseStepsPerUnit(string line)
        {
            Match x = Regex.Match(line, @"X([-+]?\d+(?:\.\d+)?)", RegexOptions.IgnoreCase);
            Match y = Regex.Match(line, @"Y([-+]?\d+(?:\.\d+)?)", RegexOptions.IgnoreCase);
            Match z = Regex.Match(line, @"Z([-+]?\d+(?:\.\d+)?)", RegexOptions.IgnoreCase);
            Match a = Regex.Match(line, @"A([-+]?\d+(?:\.\d+)?)", RegexOptions.IgnoreCase);

            if (x.Success && GCodeFormat.TryParseDouble(x.Groups[1].Value, out double sx))
                machine.Cal.StepsPerUnitX = sx;
            if (y.Success && GCodeFormat.TryParseDouble(y.Groups[1].Value, out double sy))
                machine.Cal.StepsPerUnitY = sy;
            if (z.Success && GCodeFormat.TryParseDouble(z.Groups[1].Value, out double sz))
                machine.Cal.StepsPerUnitZ = sz;
            if (a.Success && GCodeFormat.TryParseDouble(a.Groups[1].Value, out double sa))
                machine.Cal.StepsPerUnitA = sa;
        }

        private void CompleteCurrentMessage(MachineMessage msg)
        {
            msg.state = MachineMessage.MessageState.Complete;
            machine.RxMessageCount++;
        }

        private bool HandleOkForMessage(MachineMessage msg)
        {
            msg.receivedOkCount++;
            if (msg.expectedOkCount > 0 && msg.receivedOkCount < msg.expectedOkCount)
                return false;

            // Parse Steps per Unit
            if (msg.cmdString.StartsWith("M92") || msg.cmdString.StartsWith("M503") || msg.cmdString.StartsWith("M119"))
            {
                // The OK comes out AFTER the result - result parsed below
                CompleteCurrentMessage(msg);
            }
            // Parse Down Illuminator Status
            else if (msg.cmdString.StartsWith("M260"))
            {
                string pattern = @"B(\d{1,3})";     // Find first B0 (device) then capture the value
                Regex regex = new Regex(pattern);
                MatchCollection matches = regex.Matches(Encoding.UTF8.GetString(msg.cmd));
                if (matches.Count > 2 && matches[1].Value == "B0" && matches[2].Value == "B128")
                {
                    Debug.WriteLine("down illuminator off");
                    machine.backIlluminatorActive(false);
                }
                else if (matches.Count > 2 && matches[1].Value == "B0" && matches[2].Value == "B178")
                {
                    Debug.WriteLine("down illuminator on");
                    machine.backIlluminatorActive(true);
                }
                // Ack all I2C messages
                CompleteCurrentMessage(msg);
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
                CompleteCurrentMessage(msg);
            }
            // Parse Fan Status
            else if (msg.cmdString.StartsWith("M106"))
            {
                string pattern = @"(?<=[P|S])\d+";     // Find first P[device] then capture S[value]
                Regex regex = new Regex(pattern);
                MatchCollection matches = regex.Matches(Encoding.UTF8.GetString(msg.cmd));
                CompleteCurrentMessage(msg);
                if (matches.Count > 1 && matches[0].Value == "0" && matches[1].Value == "0")
                {
                    Debug.WriteLine("vent off");
                    machine.backValveActive(false);
                }
                else if (matches.Count > 1 && matches[0].Value == "0" && matches[1].Value == "255")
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
                CompleteCurrentMessage(msg);
                if (matches.Count > 1 && matches[0].Value == "0" && matches[1].Value == "68")
                {
                    Debug.WriteLine("tools open");
                    machine.backToolStorageOpen(true);
                }
                else if (matches.Count > 1 && matches[0].Value == "0" && matches[1].Value == "9")
                {
                    machine.backToolStorageOpen(false);
                }
            }
            // Parse Pin Set State Command
            else if (msg.cmdString.StartsWith("M42 "))
            {
                string pattern = @"(?<=[P|S])\d+";
                Regex regex = new Regex(pattern);
                MatchCollection matches = regex.Matches(Encoding.UTF8.GetString(msg.cmd));
                CompleteCurrentMessage(msg);
                if (matches.Count > 1 && matches[0].Value == "203")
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
                else if (matches.Count > 1 && matches[0].Value == "207")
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
            else if (msg.cmdString.StartsWith("G90") || msg.cmdString.StartsWith("G91"))
            {
                CompleteCurrentMessage(msg);
            }
            else if (msg.cmdString.StartsWith("J102*"))
            {
                //Custom G-code - process PostMessage
                if (msg.messageCommand.PostMessageCommand(msg) == true)
                    CompleteCurrentMessage(msg);
            }
            else
            {
                if (msg.cmdString.StartsWith("M17"))
                    lastStepperEnableMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                if (msg.cmdString.StartsWith("M18") || msg.cmdString.StartsWith("M84"))
                {
                    if (!msg.cmdString.Contains("S0"))
                        machine.IsHomed = false;
                }
                //Some message we don't care about, mark it complete
                CompleteCurrentMessage(msg);
            }
            return true;
        }

        private void ServiceInboundMessages()
        /********************************************************************
         * Checks and processes serial data from the machine.
         * Returns true if a command was successfully parsed.
         *********************************************************************/
        {

            int length, j;
            int bytes_read;
            MachineMessage msg;
            byte[] sbuf = new byte[Constants.MAX_BUFFER_SIZE];

            int available = serialPort.BytesToRead;
            if (available <= 0)
                return;
            if (available > sbuf.Length)
                available = sbuf.Length;

            /**** Read the port, stick it at end of the main buffer *****/
            bytes_read = serialPort.Read(sbuf, 0, available);
            for (int i = 0; i < bytes_read; i++)
            {
                if (s_in >= Constants.MAX_BUFFER_SIZE)
                {
                    Debug.WriteLine("Serial buffer overflow; dropping unread bytes.");
                    s_in = 0;
                    Array.Clear(serial_buffer, 0, serial_buffer.Length);
                    break;
                }
                serial_buffer[s_in++] = sbuf[i];
            }

            //Try to read messages if we got a \n in the buffer
            while (FindNewlineIndex() >= 0)
            {
                length = FindNewlineIndex() + 1;
                string line = CurrentLineText(length);

                if (awaitingKeepaliveOk && LineStartsWithOk(length))
                {
                    awaitingKeepaliveOk = false;
                    ConsumeLine(length);
                    continue;
                }

                //Check return message, OK message is always the last to send
                if (machine.Messages.Count > 0 && machine.Messages.Count > machine.RxMessageCount)
                {
                    msg = machine.Messages.ElementAt(machine.RxMessageCount);
                    if (msg.state == MachineMessage.MessageState.PendingOK)
                    {
                        if (LineStartsWithOk(length))
                        {
                            for (j = 0; j < length; j++)
                                Debug.Write((char)serial_buffer[j]);
                            HandleOkForMessage(msg);
                        }
                        // Handle commands do not output an OK to the serial port - these are mostly camera commands
                        else if (msg.cmdString.StartsWith("J102") && !msg.cmdString.StartsWith("J102*"))
                        {
                            if (msg.messageCommand.PostMessageCommand(msg) == true)
                                CompleteCurrentMessage(msg);
                        }
                        //Message ("M503") output comes before OK ends with ok
                        else if (msg.cmdString.StartsWith("M503"))
                        {
                            machine.Settings.Response += line;
                        }
                        // Get Parse Endstop Status ("M119") ok comes AFTER DATA
                        else if (msg.cmdString.StartsWith("M119"))
                        {
                            string pattern = @"z_probe:\s*(\w+)";
                            Regex regex = new Regex(pattern);
                            MatchCollection matches = regex.Matches(line);
                            if (matches.Count > 0)
                            {
                                machine.IsZProbeAtLimit = matches[0].Value == "z_probe: open" ? true : false;
                                msg.cmdString = string.Format("Z_PROBE Endpoint Status") + msg.cmdString.Substring(4);  // Ignore this command
                            }
                        }
                        else if (msg.cmdString.StartsWith("G38") && line.IndexOf("Failed to reach target", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            // G38.4 probe travelled its full distance without the pressure sensor
                            // triggering. That is a normal "no contact" result (e.g. a Z jog in
                            // free air), not a fault: don't pause or un-home the machine.
                            Debug.WriteLine("Probe: no contact before target (" + msg.cmdString.Trim() + ")");
                        }
                        else if (line.StartsWith("Error:", StringComparison.OrdinalIgnoreCase) || line.StartsWith("!!"))
                        {
                            Debug.WriteLine("Firmware error: " + line);
                            msg.state = MachineMessage.MessageState.Failed;
                            machine.isMachinePaused = true;
                            machine.IsHomed = false;
                        }
                    }
                    // Messages waiting for valid position = Target position
                    if (msg.state == MachineMessage.MessageState.PendingPosition && isPositionGood(msg))
                    {
                        CompleteCurrentMessage(msg);
                    }
                    //Get Steps Response from query ("M92") ok comes AFTER DATA
                    else if (msg.cmdString.StartsWith("M92") && line.IndexOf("M92", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ParseStepsPerUnit(line);
                    }
                }

                //Handle Unsolicited Messages
                if ((serial_buffer[0] == (byte)'X' && serial_buffer[1] == (byte)':') ||
                    (line.IndexOf("X:", StringComparison.Ordinal) >= 0 && line.IndexOf("Z:", StringComparison.Ordinal) >= 0))
                {
                    getPositionFromMessage(line);
                }

                ConsumeLine(length);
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
            if (msg.state == MachineMessage.MessageState.Timeout || msg.state == MachineMessage.MessageState.Failed)
                return;
            if (awaitingKeepaliveOk)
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
                    msg.receivedOkCount = 0;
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

        private bool getPositionFromMessage(string line)
        /********************************************************************
         * Helper - Updates current position and message
         *********************************************************************/
        {
            // Define a regular expression pattern for extracting doubles

            bool isInMotion = false;
            double x, y, z, a = machine.CurrentA, p = machine.CurrentP;

            try
            {
                if (!TryParseAxis(line, "X", out x) ||
                    !TryParseAxis(line, "Y", out y) ||
                    !TryParseAxis(line, "Z", out z))
                    return true;
                if (TryParseAxis(line, "A", out double parsedA))
                    a = parsedA;
                if (TryParseAxis(line, "P", out double rawP))
                    p = (rawP / 65535) * Constants.PRESSURE_SENSOR_RANGE_MAX;
            }catch (Exception e)
            {
                Debug.WriteLine("This Buffer: " + line);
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

        private static bool TryParseAxis(string line, string axis, out double value)
        {
            value = 0;
            Match match = Regex.Match(line, axis + @":([-+]?\d+(?:\.\d+)?)");
            if (!match.Success)
                return false;
            return GCodeFormat.TryParseDouble(match.Groups[1].Value, out value);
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
