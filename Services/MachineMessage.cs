using System;
using System.ComponentModel;
using System.Linq;

namespace Picky8
{
    public class MachineMessage : INotifyPropertyChanged
    {
        public enum MessageState { ReadyToSend, PendingDelay, PendingOK, PendingPosition, PendingImagery, Complete, Timeout, Aborted, Failed }
        /*  
         *  ReadyToSend - The message has been created, is in the queue but has not been transmitted
         *  PendingDelay - The message is waitig for it's delay to expire
         *  PendingOK   - The message has been sent but no 'ok' has been received, 
         *  PendingPosition - The message has been sent 'ok' has been received, but waiting for position to update (optional)
         *  PendingImagery - For camera messages, after request has been made, message will park here (optional)
         *  Complete - The message has been sent, 'ok' has been recieved and processing is complete, ok to remove
         *  Timeout - A timeout occurred waiting for 'ok'.  Maybe resend
         *  Aborted - Request places head out of bounds.  Command not executed, mostly for manual moves
         *  Failed - An 'err' was recieved.  Maybe restart
         */

        public struct Pos{
            public double x;
            public double y;
            public double z;
            public double a;
            public double b;
        }
        public int index { get; set; }
        public Pos target;
        
        public MessageRelayCommand messageCommand;
                                       
        private byte[] _cmd;
        public byte[] cmd 
        {
            get { return _cmd; }
            set
            {
                _cmd = value;
                cmdString = System.Text.Encoding.ASCII.GetString(_cmd);
                if (cmdString.Length > 0)
                    cmdString = cmdString.Substring(0, cmdString.Length - 1);
                expectedOkCount = CountExpectedOk(cmdString);
                receivedOkCount = 0;
            }
        }

        private static int CountExpectedOk(string command)
        {
            if (string.IsNullOrWhiteSpace(command))
                return 0;
            if (command.StartsWith("J102*"))
            {
                string payload = command.Substring(5);
                if (payload.EndsWith("*"))
                    payload = payload.Substring(0, payload.Length - 1);
                return CountCommandLines(payload);
            }
            if (command.StartsWith("J102"))
                return 0;

            return CountCommandLines(command);
        }

        private static int CountCommandLines(string command)
        {
            int count = 0;
            foreach (string line in command.Split('\n'))
            {
                if (!string.IsNullOrWhiteSpace(line.Trim('\r')))
                    count++;
            }
            return count;
        }

        private string _cmdString;
        public string cmdString
        {
            get { return _cmdString; }
            set { _cmdString = value; OnPropertyChanged(nameof(cmdString)); }
        }
        private MessageState _state;
        public MessageState state
        {
            get { return _state; }
            set 
            { 
                _state = value;
                if (_state == MessageState.Complete)
                {
                    DateTimeOffset now = DateTimeOffset.UtcNow;
                    actual_duration =now.ToUnixTimeMilliseconds() - start_time;
                }
                OnPropertyChanged(nameof(state)); 
            }
        }
        public int timeout { get; set; }
        public int delay { get; set; }
        public long start_time { get; set; }
        public int expectedOkCount { get; set; }
        public int receivedOkCount { get; set; }
        private long _actual_duration;
        public long actual_duration { get { return _actual_duration; } set { _actual_duration = value; OnPropertyChanged(nameof(actual_duration)); } }
        
        public MachineMessage() 
        {
            cmd = new byte[64];
            state = MessageState.ReadyToSend;
            delay = 0;
            timeout = Constants.DEFAULT_COMMAND_TIMEOUT_MS;
                        
            MachineModel mm = MachineModel.Instance;
            index = mm.Messages.Count();
            if(index != 0)
                target = mm.Messages.Last().target;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
