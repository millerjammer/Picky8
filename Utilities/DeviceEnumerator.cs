using DirectShowLib;
using System.Diagnostics;
using System.IO.Ports;
using System.Management;
using System.Text.RegularExpressions;

namespace Picky8
{
    internal static class DeviceEnumerator
    {
        public static string NormalizePortName(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return Constants.SERIAL_PORT;

            Match match = Regex.Match(raw.Trim().Trim('\0'), @"COM\d+", RegexOptions.IgnoreCase);
            if (match.Success)
                return match.Value.ToUpperInvariant();

            return raw.Trim().Trim('\0');
        }

        public static List<SerialPortInfo> GetSerialPorts(string? preferredPort = null)
        {
            Dictionary<string, SerialPortInfo> ports = new Dictionary<string, SerialPortInfo>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, string> friendlyNames = GetFriendlyPortNames();

            try
            {
                foreach (string name in SerialPort.GetPortNames())
                {
                    string normalized = NormalizePortName(name);
                    if (ports.ContainsKey(normalized))
                        continue;

                    friendlyNames.TryGetValue(normalized, out string? friendly);
                    ports[normalized] = new SerialPortInfo
                    {
                        PortName = normalized,
                        FriendlyName = string.IsNullOrWhiteSpace(friendly) ? normalized : friendly,
                        IsUsb = IsUsbSerialName(friendly)
                    };
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Serial port enumeration failed: " + ex.Message);
            }

            if (!string.IsNullOrWhiteSpace(preferredPort))
            {
                string preferred = NormalizePortName(preferredPort);
                if (!ports.ContainsKey(preferred))
                {
                    ports[preferred] = new SerialPortInfo
                    {
                        PortName = preferred,
                        FriendlyName = preferred + " (not present)",
                        IsUsb = false
                    };
                }
            }

            return ports.Values
                .OrderByDescending(p => p.IsUsb)
                .ThenBy(p => p.PortName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public static string DescribeMissingPort(string? portName)
        {
            string saved = NormalizePortName(portName);
            List<string> available = new List<string>();
            try
            {
                available = SerialPort.GetPortNames()
                    .Select(NormalizePortName)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Serial port list failed: " + ex.Message);
            }

            string listed = available.Count == 0 ? "none" : string.Join(", ", available);
            return string.Format("{0} not found. Available: {1}. Is the Picky board plugged in and powered?", saved, listed);
        }

        public static bool PortIsPresent(string? portName)
        {
            string normalized = NormalizePortName(portName);
            try
            {
                return SerialPort.GetPortNames()
                    .Select(NormalizePortName)
                    .Any(p => string.Equals(p, normalized, StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Serial port presence check failed: " + ex.Message);
                return false;
            }
        }

        private static Dictionary<string, string> GetFriendlyPortNames()
        {
            Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                    "SELECT Name FROM Win32_PnPEntity WHERE Name LIKE '%(COM%'");
                foreach (ManagementObject device in searcher.Get())
                {
                    string? name = device["Name"]?.ToString();
                    if (string.IsNullOrWhiteSpace(name))
                        continue;
                    string port = NormalizePortName(name);
                    if (!names.ContainsKey(port))
                        names[port] = name;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("COM friendly-name lookup failed: " + ex.Message);
            }
            return names;
        }

        private static bool IsUsbSerialName(string? friendlyName)
        {
            if (string.IsNullOrWhiteSpace(friendlyName))
                return false;
            return friendlyName.IndexOf("USB", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   friendlyName.IndexOf("Marlin", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   friendlyName.IndexOf("Arduino", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool ProbeMarlin(string portName, int baudRate, int timeoutMs = 800)
        {
            SerialPort? probe = null;
            try
            {
                probe = new SerialPort(NormalizePortName(portName), baudRate > 0 ? baudRate : Constants.SERIAL_BAUD)
                {
                    DtrEnable = true,
                    RtsEnable = true,
                    ReadTimeout = timeoutMs,
                    WriteTimeout = timeoutMs,
                    NewLine = "\n"
                };
                probe.Open();
                probe.DiscardInBuffer();
                probe.DiscardOutBuffer();
                probe.Write("M115\n");

                DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
                string reply = "";
                while (DateTime.UtcNow < deadline)
                {
                    try
                    {
                        reply += probe.ReadExisting();
                        if (reply.IndexOf("FIRMWARE_NAME:Marlin", StringComparison.OrdinalIgnoreCase) >= 0)
                            return true;
                    }
                    catch (TimeoutException)
                    {
                    }
                    Thread.Sleep(40);
                }
                return reply.IndexOf("FIRMWARE_NAME:Marlin", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(string.Format("Marlin probe failed on {0}: {1}", portName, ex.Message));
                return false;
            }
            finally
            {
                try
                {
                    if (probe != null)
                    {
                        if (probe.IsOpen)
                            probe.Close();
                        probe.Dispose();
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("Marlin probe close failed: " + ex.Message);
                }
                Thread.Sleep(50);
            }
        }

        public static string? FindMarlinPort(string? preferredPort, int baudRate)
        {
            List<SerialPortInfo> ports = GetSerialPorts(null);
            string preferred = string.IsNullOrWhiteSpace(preferredPort) ? "" : NormalizePortName(preferredPort);

            if (!string.IsNullOrWhiteSpace(preferred) &&
                ports.Any(p => string.Equals(p.PortName, preferred, StringComparison.OrdinalIgnoreCase)) &&
                ProbeMarlin(preferred, baudRate))
            {
                return preferred;
            }

            foreach (SerialPortInfo port in ports.Where(p => p.IsUsb))
            {
                if (string.Equals(port.PortName, preferred, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (ProbeMarlin(port.PortName, baudRate))
                    return port.PortName;
            }

            foreach (SerialPortInfo port in ports.Where(p => !p.IsUsb))
            {
                if (string.Equals(port.PortName, preferred, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (ProbeMarlin(port.PortName, baudRate))
                    return port.PortName;
            }

            return null;
        }

        public static List<VideoDeviceInfo> GetVideoDevices()
        {
            List<VideoDeviceInfo> devices = new List<VideoDeviceInfo>();
            try
            {
                DsDevice[] caps = DsDevice.GetDevicesOfCat(FilterCategory.VideoInputDevice);
                for (int i = 0; i < caps.Length; i++)
                {
                    devices.Add(new VideoDeviceInfo
                    {
                        Index = i,
                        Name = caps[i].Name ?? string.Format("Camera {0}", i),
                        DevicePath = caps[i].DevicePath ?? ""
                    });
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Video device enumeration failed: " + ex.Message);
            }

            return devices;
        }

        public static int ResolveCameraIndex(IList<VideoDeviceInfo> devices, string? devicePath, string? deviceName, int fallbackIndex)
        {
            if (devices != null && devices.Count > 0)
            {
                if (!string.IsNullOrWhiteSpace(devicePath))
                {
                    VideoDeviceInfo? byPath = devices.FirstOrDefault(d =>
                        string.Equals(d.DevicePath, devicePath, StringComparison.OrdinalIgnoreCase));
                    if (byPath != null)
                        return byPath.Index;
                }

                if (!string.IsNullOrWhiteSpace(deviceName))
                {
                    VideoDeviceInfo? byName = devices.FirstOrDefault(d =>
                        string.Equals(d.Name, deviceName, StringComparison.OrdinalIgnoreCase));
                    if (byName != null)
                        return byName.Index;
                }

                if (devices.Any(d => d.Index == fallbackIndex))
                    return fallbackIndex;
            }

            return fallbackIndex;
        }

        public static VideoDeviceInfo? FindDevice(IList<VideoDeviceInfo> devices, string? devicePath, string? deviceName, int fallbackIndex)
        {
            int index = ResolveCameraIndex(devices, devicePath, deviceName, fallbackIndex);
            VideoDeviceInfo? match = devices.FirstOrDefault(d => d.Index == index);
            if (match != null)
                return match;

            if (!string.IsNullOrWhiteSpace(deviceName) || fallbackIndex >= 0)
            {
                return new VideoDeviceInfo
                {
                    Index = fallbackIndex,
                    Name = string.IsNullOrWhiteSpace(deviceName) ? string.Format("Camera {0}", fallbackIndex) : deviceName,
                    DevicePath = devicePath ?? ""
                };
            }

            return null;
        }
    }
}
