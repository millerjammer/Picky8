
using DirectShowLib.BDA;
using System.Diagnostics;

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
        public static int TOOL_DETECTOR_P1 = 100;
        public static double TOOL_DETECTOR_P2 = 0.65;
        public static int TOOL_COUNT = 4;
        public static double TOOL_CENTER_RADIUS_MILS = 80;
        public static double TOOL_LENGTH_MM = 28.575;

        /* Feeder */
        public static int FEEDER_MAX_PER_CASSETTE = 28;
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
        // Camera-to-tip includes this fixed machine offset.
        // Sign: head position to put the tip over point Q =
        //   head position that centers the down camera on Q + cameraToTip.
        // cameraToTip = this constant + tool tip offset + runout at rotation R.
        // Jim measured X = 0.000 in, Y = 0.915 in = 23.241 mm. Add this constant at pick/place.
        public static double UPCAM_CENTER_TO_SURFACE_TARGET_X_MM = 0.0;
        public static double UPCAM_CENTER_TO_SURFACE_TARGET_Y_MM = 23.241;
        public static double ZPROBE_LIMIT = 52.0;
        public static double TRAVEL_LIMIT_X_MM = 284.00;
        public static double TRAVEL_LIMIT_Y_MM = 248.00;
        public static double QR_CODE_SIZE_MM = 12.0;

        public static double HEAD_RADIUS_MM = 5;
        // This offset was done manuall by aligning camera and tip at calibration pad and calculating delta
        public static double CAMERA_TO_HEAD_OFFSET_Y_MM = 16.00;
        public static double CAMERA_TO_HEAD_OFFSET_X_MM = 1.10;

        public static double DEFAULT_SKEW_X = 0;
        public static double DEFAULT_MM_PER_PIXEL = .0206;    //Assumes a FOV
        public static double DEFAULT_BOARD_THICKNESS_MM = 1.6;

        public static double DEFAULT_UPCAM_ORIGIN_X = 3.90;
        public static double DEFAULT_UPCAM_ORIGIN_Y = 6.40;
        public static double DEFAULT_UPCAM_MM_PER_PIXEL = 0.011;
        public static double UPCAM_CAL_SQUARE_MM = 10.0;        // this is the x, y of the up cam cal box.

        /* Physical constants beyond where we can probe */
        public static double ZOFFSET_LOWER_CAL_PAD_TO_FEEDER_TAPE_MM = 4;  //Temp!!!! TODO replace with measurement and focus and all that

        /* Serial Port */
        public static int MAX_BUFFER_SIZE = 4096;
        public static int QUEUE_SERVICE_INTERVAL = 100;     //100mS
        public static int OPEN_PORT_INTERVAL = 3000;        //2 Sec
        public static string SERIAL_PORT = "COM3";
        public static int SERIAL_BAUD = 115200;
        public static int DEFAULT_COMMAND_TIMEOUT_MS = 8000;
        public static int MOTION_COMMAND_TIMEOUT_MS = 15000;
        public static int BLOCKING_COMMAND_TIMEOUT_MS = 30000;
        public static int HOMING_COMMAND_TIMEOUT_MS = 60000;
        public static int STEPPER_KEEPALIVE_MS = 20000;

        /* Constants */
        public static double MIL_TO_MM = 0.0254;

        /* Files */
        public static string APPLICATION_FOLDER_NAME = "PickyPicker";
        public static string CALIBRATION_FILE_NAME = "cal.json";
        public static string BOARD_FILE_NAME = "board.json";
        public static string TOOL_FILE_NAME = "tool.json";
        public static string TOOL_FILE_EXT = ".tool";
        public static string SETTINGS_FILE_NAME = "settings.json";
        public static string LAST_PROJECT_FILE_NAME = "last-project.txt";
        public static string PROJECT_LOG_FOLDER_NAME = "Logs";

        public static string FEEDER_TEMPLATE_FILE_EXTENTION = ".png";
        public static string FEEDER_FILE_EXTENTION = ".fdr";
        public static string CASSETTE_FILE_EXTENTION = ".cst";
        public static string PROJECT_EXT = ".prj";

        public static int DOWN_CAMERA_INDEX = 0;
        public static int UP_CAMERA_INDEX = 2;

    }
}
