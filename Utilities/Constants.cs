
using DirectShowLib.BDA;

namespace Picky8
{
   
    internal class Constants
    {
        /* Camera SettingsUpper - Select one */
        public static int CAMERA_FRAME_WIDTH = 2592;
        public static int CAMERA_FRAME_HEIGHT = 1944;
        public static int CAMERA_FPS = 15;
        public static int CAMERA_AUTOFOCUS = -1;
        //public static int CAMERA_FRAME_WIDTH = 1920;
        //public static int CAMERA_FRAME_HEIGHT = 1080;
        //public static int CAMERA_FPS = 30;
        //public static int CAMERA_FRAME_WIDTH = 1280;
        //public static int CAMERA_FRAME_HEIGHT = 960;
        //public static int CAMERA_FPS = 45;

        /* Camera settings */
        public static int LOWER_FOCUS = 393;
        public static int LOWER_THRESHOLD = 174;
        public static int UPPER_FOCUS = 432;
        public static int UPPER_THRESHOLD = 144;

        /* The tools */
        public static double TOOL_ORIGIN_X = 0.900;
        public static double TOOL_ORIGIN_Y = 62.80;
        public static double TOOL_ORIGIN_Y_PITCH = 25.4;
        public static double TOOL_ORIGIN_Z = 37.00;
        public static int    TOOL_DETECTOR_P1 = 100;
        public static double TOOL_DETECTOR_P2 = 0.65;
        public static int    TOOL_COUNT = 4;
        public static double TOOL_CENTER_RADIUS_MILS = 80;
        public static double TOOL_LENGTH_MM = 28.575;

        /* Feeder */
        public static double TAPE_DISTANCE_TO_TIME_MULTIPLIER = 50;
        public static int    FEEDER_MAX_PER_CASSETTE = 28;
        public static double PICK_TERMINAL_TRAVEL = 3.0;
        public static double FEEDER_DEFAULT_WIDTH_MM = 12.5;
        public static double FEEDER_DEFAULT_PART_OFFSET = 3.5;
        public static double FEEDER_DEFAULT_INTERVAL_MM = 5;

        /* GUI */
        public static string PAUSE_ICON = "\uF8AE";
        public static string PLAY_ICON = "\uF5B0";
           
        /* Camera Messages */
        public static int FOCUS_FEEDER_QR_CODE = 461;
        public static int FOCUS_FEEDER_PART = 481;
        public static int FOCUS_PCB_062 = 450;

        /* Pressure Sensor */
        public static int PRESSURE_DELTA_THRESHOLD = 8;
        public static double PRESSURE_SENSOR_RANGE_MAX = 40.0;

        /* Nominal Z - This is what we probe to, just enough to cause sensor to trip */
        /* These are movement distances with TOOL_LENGTH_MILS attached */
        /* If you need the optical distance to surface, add TOOL_LENGTH_MILS and CONVERSION */
        public static double PCB_NOMINAL_Z_DRIVE_MM = 22.0;
        public static double PART_NOMINAL_Z_DRIVE_MM = 32.0;
        public static double TOOL_NOMINAL_Z_DRIVE_MM = 40.5;

        /* Areas */
        public static double AREA_TOOL_ORIGIN_Y = 37.8;
        public static double AREA_TOOL_ORIGIN_X = 0;
        public static double AREA_TOOL_EXTENT_Y = 154.8;
        public static double AREA_TOOL_EXTENT_X = 12.0;

        public static double AREA_UPPER_CAL_ORIGIN_Y = 162.8;
        public static double AREA_UPPER_CAL_ORIGIN_X = 0;
        public static double AREA_UPPER_CAL_EXTENT_Y = 173.8;
        public static double AREA_UPPER_CAL_EXTENT_X = 12.0;

        public static double AREA_LOWER_CAL_ORIGIN_Y = 181.8;
        public static double AREA_LOWER_CAL_ORIGIN_X = 0;
        public static double AREA_LOWER_CAL_EXTENT_Y = 192.8;
        public static double AREA_LOWER_CAL_EXTENT_X = 11.0;

        public static double AREA_QR_ORIGIN_Y = 195.8;
        public static double AREA_QR_EXTENT_Y = 210.8;

        public static double AREA_FEEDER_ORIGIN_Y = 211.8;
        public static double AREA_FEEDER_EXTENT_Y = 240.8;

        public static double AREA_DRIVE_ORIGIN_Y = 241.8;
        public static double AREA_DRIVE_EXTENT_Y = 247.0;

        public static string AREA_UPPER_CAL_NAME = "Calibration Pad";
        public static string AREA_DECK_PAD_NAME = "Deck Pad";
        public static string AREA_FEEDER_CHANNEL_NAME = "Feeder Pick Channel";
        public static string AREA_FEEDER_DRIVE_NAME = "Feeder Drive Channel";
        public static string AREA_FEEDER_QR_NAME = "Feeder QRCode Zone";
        public static string AREA_TOOLS_NAME = "Tools";

        public static string AREA_UNKNOWN = "Unknown"; // Default area name for unrecognized areas

        /* Physical Constants */
        public static double ZPROBE_LIMIT = 53.0;
        public static double TRAVEL_LIMIT_X_MM = 284.00;
        public static double TRAVEL_LIMIT_Y_MM = 248.00;
        public static double QR_CODE_SIZE_MM = 12.0;

        public static double HEAD_RADIUS_MM = 5;
        public static double CAMERA_TO_HEAD_OFFSET_Y_MM = 17;
        public static double CAMERA_TO_HEAD_OFFSET_X_MM = 1;

        public static double DEFAULT_SKEW_X = 0;
        public static double DEFAULT_MM_PER_PIXEL = .0206;    //Assumes a FOV
        public static double DEFAULT_BOARD_THICKNESS_MM = 1.6;

        /* Physical constants beyond where we can probe */
        public static double ZOFFSET_CAL_PAD_TO_FEEDER_TAPE = 11.4;  //Temp!!!! TODO replace with measurement and focus and all that
       
        /* Serial Port */
        public static int MAX_BUFFER_SIZE = 4096;
        public static int QUEUE_SERVICE_INTERVAL = 100;     //100mS
        public static int OPEN_PORT_INTERVAL = 3000;        //2 Sec
        public static string SERIAL_PORT = "COM12";  
        
        /* Constants */
        public static double MIL_TO_MM = 0.0254;

        /* Files */
        public static string APPLICATION_FOLDER_NAME = "PickyPicker";
        public static string CALIBRATION_FILE_NAME = "cal.json";
        public static string BOARD_FILE_NAME = "board.json";
        public static string TOOL_FILE_NAME = "tool.json";
        public static string SETTINGS_FILE_NAME = "settings.json";

        public static string FEEDER_TEMPLATE_FILE_EXTENTION = ".png";
        public static string FEEDER_FILE_EXTENTION = ".fdr";
        public static string CASSETTE_FILE_EXTENTION = ".cst";
        public static string PROJECT_EXT = ".prj";

        public static int DOWN_CAMERA_INDEX = 0;

    }

    public class State
    {
        public string Name { get; }
        public string Color { get; }
        public int Id { get; }
               
        protected State(int id, string name, string color)
        {
            Id = id;
            Name = name;
            Color = color ;
        }

        public static readonly State Unknown = new(0, "Unknown", "LightGray");
        public static readonly State NotReady = new(1, "Not Ready", "LightOrange");
        public static readonly State Pending = new(2, "Pending", "LightYellow");
        public static readonly State Ready = new(3, "Ready", "LightGreen");
        public static readonly State Error = new(4, "Error", "IndianRed");
        
        public override string ToString() => Name;
        
        public static IEnumerable<State> List() => new[] { Unknown, NotReady, Pending, Ready, Error };
        public static State FromName(string name) => List().FirstOrDefault(s => s.Name == name);
        public static State FromId(int id) => List().FirstOrDefault(s => s.Id == id);
    }
}
