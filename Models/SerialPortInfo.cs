namespace Picky8
{
    public class SerialPortInfo
    {
        public string PortName { get; set; } = "";
        public string FriendlyName { get; set; } = "";
        public bool IsUsb { get; set; }

        public string DisplayName
        {
            get
            {
                if (string.IsNullOrWhiteSpace(FriendlyName) ||
                    string.Equals(FriendlyName, PortName, StringComparison.OrdinalIgnoreCase))
                    return PortName;
                return string.Format("{0}  ({1})", FriendlyName, PortName);
            }
        }
    }
}
