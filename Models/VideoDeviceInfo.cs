namespace Picky8
{
    public class VideoDeviceInfo
    {
        public int Index { get; set; }
        public string Name { get; set; } = "";
        public string DevicePath { get; set; } = "";

        public string DisplayName
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Name))
                    return string.Format("Camera {0}", Index);
                return string.Format("{0}  [{1}]", Name, Index);
            }
        }
    }
}
