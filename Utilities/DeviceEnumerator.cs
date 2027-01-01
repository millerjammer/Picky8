using DirectShowLib;
using System.Diagnostics;
using System.IO.Ports;

namespace Picky8
{
    internal static class DeviceEnumerator
    {
        public static List<string> GetSerialPorts(string? preferredPort = null)
        {
            List<string> ports = new List<string>();
            try
            {
                ports.AddRange(SerialPort.GetPortNames().OrderBy(p => p, StringComparer.OrdinalIgnoreCase));
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Serial port enumeration failed: " + ex.Message);
            }

            if (!string.IsNullOrWhiteSpace(preferredPort) &&
                !ports.Any(p => string.Equals(p, preferredPort, StringComparison.OrdinalIgnoreCase)))
            {
                ports.Insert(0, preferredPort);
            }

            if (ports.Count == 0)
                ports.Add(Constants.SERIAL_PORT);

            return ports;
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
