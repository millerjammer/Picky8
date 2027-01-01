using System.Globalization;
using System.Text;

namespace Picky8
{
    internal static class GCodeFormat
    {
        public static string Format(string format, params object[] args)
        {
            return string.Format(CultureInfo.InvariantCulture, format, args);
        }

        public static byte[] Bytes(string format, params object[] args)
        {
            return Encoding.UTF8.GetBytes(Format(format, args));
        }

        public static bool TryParseDouble(string value, out double result)
        {
            return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out result);
        }
    }
}
