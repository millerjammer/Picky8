using OpenCvSharp;
using System.IO;

namespace Picky8.Utilities
{
    public static class ImageFile
    {
        public static Mat TryRead(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) || !File.Exists(fileName))
                return null;

            Mat image = Cv2.ImRead(fileName, ImreadModes.Color);
            if (image == null || image.Empty())
            {
                image?.Dispose();
                return null;
            }
            return image;
        }
    }
}
