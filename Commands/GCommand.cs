using OpenCvSharp;
using System;
using System.Diagnostics;
using System.Text;
using Picky8.Models;
using Picky8.Commands;
using Picky8.ViewModels;
using static Picky8.Constants;
using System.Reflection.PortableExecutable;
using System.Windows.Documents;

namespace Picky8
{
    public class GCommand
    {

        /***********************************************************
         * 
         *  CAMERA, CALIBRATION AND IMAGING COMMANDS
         *  
         ***********************************************************/

        
        public static MachineMessage SendCustomGCode(string command, int msDelay)
        {
            SendCustomGCodeCommand cmd = new SendCustomGCodeCommand(command, msDelay);
            return cmd.GetMessage();
        }

        public static MachineMessage Delay(int msDelay)
        {
            DelayCommand cmd = new DelayCommand(msDelay);
            return cmd.GetMessage();
        }

        public static MachineMessage SetCameraManualFocus(CameraModel camera, bool enableMF, int value)
        {
            SetCameraManualFocusCommand cmd = new SetCameraManualFocusCommand(camera, enableMF, value);
            return cmd.GetMessage();
        }
       
        public static MachineMessage FinishToolCalibration(PickToolModel tool)
        {
            return new FinishToolCalibrationCommand(tool).GetMessage();
        }

        public static MachineMessage AbortCalibrationIfMissing(Position3D result, string message)
        {
            return new AbortCalibrationIfMissingCommand(result, message).GetMessage();
        }

        public static MachineMessage ShowSurfaceTargetOverlay(Position3D hit)
        {
            return new ShowSurfaceTargetOverlayCommand(hit).GetMessage();
        }

        public static MachineMessage RecordUpCamCenter()
        {
            return new RecordUpCamCenterCommand().GetMessage();
        }

        public static MachineMessage BeginCamToToolAngle(double angle)
        {
            return new BeginCamToToolAngleCommand(angle).GetMessage();
        }

        public static MachineMessage PrepareCamToToolTouch()
        {
            return new PrepareCamToToolTouchCommand().GetMessage();
        }

        public static MachineMessage PrepareCamToolHeadTouch()
        {
            return new PrepareCamToolHeadTouchCommand().GetMessage();
        }

        public static MachineMessage AbortIfCamToolNotReady()
        {
            return new AbortIfCamToolNotReadyCommand().GetMessage();
        }

        public static MachineMessage RefineCamToTool(Position3D contact, double angle, bool lastIteration)
        {
            return new RefineCamToToolCommand(contact, angle, lastIteration).GetMessage();
        }

        public static MachineMessage ShowTipMatchOverlay(Position3D hit, OpenCvSharp.Rect roi, string stepName)
        {
            return new ShowTipMatchOverlayCommand(hit, roi, stepName).GetMessage();
        }

        public static MachineMessage AppendZSample()
        {
            return new AppendZSampleCommand().GetMessage();
        }

        public static MachineMessage RecordScaleSample(Position3D contact)
        {
            return new RecordScaleSampleCommand(contact).GetMessage();
        }

        public static MachineMessage RecordRunoutSample(double angle, Position3D contact, Position3D shadow)
        {
            return new RecordRunoutSampleCommand(angle, contact, shadow).GetMessage();
        }

        public static MachineMessage RecordCamToolSample(string which, Position3D contact)
        {
            return new RecordCamToolSampleCommand(which, contact).GetMessage();
        }

        public static MachineMessage FinishCalibrationStep(string step)
        {
            return new FinishCalibrationStepCommand(step).GetMessage();
        }

        public static MachineMessage FindTemplate(CameraModel _cam, Mat _template, OpenCvSharp.Rect _roi, Position3D _result, ToolsTabViewModel? _toolsTabVM = null)
        {
            FindTemplateCommand cmd = new FindTemplateCommand(_cam, _template, _roi, _result, _toolsTabVM);
            return cmd.GetMessage();
        }

        public static MachineMessage GetTemplatePosition(Mat _template, Position3D _roi, int xoff, int yoff)
        {
            GetTemplatePositionCommand cmd = new GetTemplatePositionCommand(_template, _roi, xoff, yoff);
            return cmd.GetMessage();
        }

        public static MachineMessage Get3x3GridCalibration(Mat _template, OpenCvSharp.Rect _roi, Position3D _result)            
        {
            Get3x3GridCalibrationCommand cmd = new Get3x3GridCalibrationCommand(_template, _roi, _result);
            return cmd.GetMessage();
        }
        
        public static MachineMessage AssignFeeders(CassetteModel cassette)
        {
            AssignFeedersCommand cmd = new AssignFeedersCommand(cassette);
            return cmd.GetMessage();
        }

        public static MachineMessage SetCamera(CameraSettings settings, CameraModel camera)
        {
            SetCameraCommand cmd = new SetCameraCommand(settings, camera);
            return cmd.GetMessage();
        }
        
        public static MachineMessage SetPositionFromPixelOffset(Position3D position, double scale = 1.0, bool downCamera = false)
        {
            SetPositionFromPixelOffsetCommand cmd = new SetPositionFromPixelOffsetCommand(position, scale, downCamera);
            return cmd.GetMessage();
        }

        public static MachineMessage CaptureMachineXY(Position3D destination)
        {
            CaptureMachineXYCommand cmd = new CaptureMachineXYCommand(destination);
            return cmd.GetMessage();
        }

        public static MachineMessage SetPosition(Position3D position)
        {
            SetPositionCommand cmd = new SetPositionCommand(position);
            return cmd.GetMessage();
        }

        public static MachineMessage SetToolState(PickToolModel _tool, PickToolModel.TipStates _state)
        {
            SetToolStateCommand cmd = new SetToolStateCommand(_tool, _state);
            return cmd.GetMessage();
        }

        public static MachineMessage CalculateMachineStepsPerMM()
        {
            CalculateMachineStepsPerMMCommand cmd = new CalculateMachineStepsPerMMCommand();
            return cmd.GetMessage();
        }

        public static MachineMessage CalculateZStepsPerMM()
        {
            CalculateZStepsPerMMCommand cmd = new CalculateZStepsPerMMCommand();
            return cmd.GetMessage();
        }

        public static MachineMessage CalculatePixelsPerMM(Position3D location, Position3D result)
        {
            CalculatePixelsPerMMCommand cmd = new CalculatePixelsPerMMCommand(location, result);
            return cmd.GetMessage();
        }

        public static MachineMessage CalculateMMPerPix(Position3D center, double x_mm, Position3D x_pix, double y_mm, Position3D y_pix, Position3D dest)
        {
            CalculateMMPerPixCommand cmd = new CalculateMMPerPixCommand(center, x_mm, x_pix, y_mm, y_pix, dest);
            return cmd.GetMessage();
        }

        public static MachineMessage GetZProbe(Position3D z_pos_to_update, double z_offset = 0)            
        {
            GetZProbeCommand cmd = new GetZProbeCommand(z_pos_to_update, z_offset);
            return cmd.GetMessage();
        }

        public static MachineMessage CalculateToolLength(PickToolModel tool, Position3D refLoc)
        {
            CalculateToolLengthCommand cmd = new CalculateToolLengthCommand(tool, refLoc);
            return cmd.GetMessage();
        }

        public static MachineMessage SnapshotToolCalibration(PickToolModel tool)
        {
            SnapshotToolCalibrationCommand cmd = new SnapshotToolCalibrationCommand(tool);
            return cmd.GetMessage();
        }

        public static MachineMessage DriveTapeAdvance(FeederModel feeder)
        {
            DriveTapeAdvanceCommand cmd = new DriveTapeAdvanceCommand(feeder);
            return cmd.GetMessage();
        }

        public static MachineMessage SetNextPickPosition(FeederModel feeder)
        {
            SetNextPickPositionCommand cmd = new SetNextPickPositionCommand(feeder);
            return cmd.GetMessage();
        }

        public static MachineMessage SetNextPlacePosition(PartModel part)
        {
            SetNextPlacePositionCommand cmd = new SetNextPlacePositionCommand(part);
            return cmd.GetMessage();
        }

        public static MachineMessage SelectPickListPart(PartModel part)
        {
            SelectPickListPartCommand cmd = new SelectPickListPartCommand(part);
            return cmd.GetMessage();
        }

        public static MachineMessage LogSnapshot(string des, CameraModel cam)
        {
            LogSnapshotCommand cmd = new LogSnapshotCommand(des, cam);
            return cmd.GetMessage();
        }



        /***********************************************************
        * 
        *  MOTION CONTROL COMMANDS
        *  
        ***********************************************************/

        public static MachineMessage G_ProbeZ(double z)
        {
            /******************************************************************
            * Units are mm, z is absolute
            * See https://marlinfw.org/docs/gcode/G038.html
            * 
            * When we probe, we may not reach the target z, so we need to probe,
            * then wait to see if we reached the target, if not at target, we add
            */
            SettingsModel settings = MachineModel.Instance.Settings;
            MachineMessage msg = new MachineMessage();
            msg.target.z = z;
            msg.timeout = Constants.BLOCKING_COMMAND_TIMEOUT_MS;
            msg.cmd = GCodeFormat.Bytes("G38.4 F{0} Z{1}\n", settings.ProbeRate, z);
            return msg;

        }

        public static MachineMessage G_ProbeZ(double z, double feed_rate)
        {
            MachineMessage msg = new MachineMessage();
            msg.target.z = z;
            msg.timeout = Constants.BLOCKING_COMMAND_TIMEOUT_MS;
            msg.cmd = GCodeFormat.Bytes("G38.4 F{0} Z{1}\n", feed_rate, z);
            return msg;

        }

        public static MachineMessage G_SetXYBacklashCompensationOff()
        {
            /******************************************************************
            * Units are mm, see https://marlinfw.org/docs/gcode/M425.html
            * THIS IS CURRENTLY DISABLED 0---->
            */

            MachineMessage msg = new MachineMessage();
            msg.cmd = GCodeFormat.Bytes("M425 F0.00\n");
            Debug.WriteLine("Backlash command: " + Encoding.UTF8.GetString(msg.cmd));
            return msg;
        }

        public static MachineMessage G_SetZPosition(double z)
        {
            /* Units are mm */

            MachineModel machine = MachineModel.Instance;
            MachineMessage msg = new MachineMessage();
            msg.target.z = z;
            msg.timeout = Constants.MOTION_COMMAND_TIMEOUT_MS;
            msg.cmd = GCodeFormat.Bytes("G0 Z{0} F{1}\n", z, machine.Settings.ProbeRate);
            return msg;
        }


        public static MachineMessage G_SetRotation(double a)
        {
            /* Units are deg - Feedrate in mm/min*/

            MachineModel machine = MachineModel.Instance;
            MachineMessage msg = new MachineMessage();
            msg.target.a = a; 
            msg.timeout = Constants.MOTION_COMMAND_TIMEOUT_MS;
            msg.cmd = GCodeFormat.Bytes("G0 A{0} F{1}\n", a, machine.Settings.RotationRate);
            return msg;
        }

        public static MachineMessage G_SetXYPosition(double x, double y)
        {
            /* Units are mm */

            MachineModel machine = MachineModel.Instance;
            MachineMessage msg = new MachineMessage();
            msg.target.x = x; msg.target.y = y;
            msg.timeout = Constants.MOTION_COMMAND_TIMEOUT_MS;
            msg.cmd = GCodeFormat.Bytes("G0 X{0} Y{1} F{2}\n", x, y, machine.Settings.RateXY);
            return msg;
        }

        public static MachineMessage G_SetXYPosition(double x, double y, int feed_rate)
        {
            /* Units are mm */

            MachineModel machine = MachineModel.Instance;
            MachineMessage msg = new MachineMessage();
            msg.target.x = x; msg.target.y = y;
            msg.timeout = Constants.MOTION_COMMAND_TIMEOUT_MS;
            msg.cmd = GCodeFormat.Bytes("G0 X{0} Y{1} F{2}\n", x, y, feed_rate);
            return msg;
        }

        public static MachineMessage G_SetXYPosition(Position3D pos)
        {
            /* Units are mm */

            MachineModel machine = MachineModel.Instance;
            MachineMessage msg = new MachineMessage();
            msg.target.x = pos.X; msg.target.y = pos.Y;
            msg.timeout = Constants.MOTION_COMMAND_TIMEOUT_MS;
            msg.cmd = GCodeFormat.Bytes("G0 X{0} Y{1} F{2}\n", pos.X, pos.Y, machine.Settings.RateXY);
            return msg;
        }

        public static MachineMessage G_SetPosition(double x, double y, double z, double a, double b)
        {
            /* Units are mm */
            MachineModel machine = MachineModel.Instance;
            MachineMessage msg = new MachineMessage();
            msg.target.x = x; msg.target.y = y;
            msg.target.z = z; msg.target.a = a;
            msg.target.b = b;
            msg.timeout = Constants.MOTION_COMMAND_TIMEOUT_MS;
            msg.cmd = GCodeFormat.Bytes("G0 X{0} Y{1} Z{2} A{3} F{4}\n", x, y, z, a, machine.Settings.RateXY);
            return msg;
        }
               
        public static MachineMessage G_ReportSettings()
        {
            MachineMessage msg = new MachineMessage();
            msg.cmd = GCodeFormat.Bytes("M503\n");
            return msg;
        }

        public static MachineMessage G_EndstopStates()
        {
            MachineMessage msg = new MachineMessage();
            msg.cmd = GCodeFormat.Bytes("M119\n");
            return msg;
        }

        public static MachineMessage G_SaveSettings()
        {
            MachineMessage msg = new MachineMessage();
            msg.cmd = GCodeFormat.Bytes("M500\n");
            return msg;
        }

        public static MachineMessage G_EnableSteppers(byte axis, bool enable)
        {
            MachineMessage msg = new MachineMessage();
            
            if (enable == true)
                msg.cmd = GCodeFormat.Bytes("M17\n");
            else
                msg.cmd = GCodeFormat.Bytes("M18\n");
            return msg;
        }

        public static MachineMessage G_SetStepperIdleTimeout(int seconds)
        {
            MachineMessage msg = new MachineMessage();
            msg.cmd = GCodeFormat.Bytes("M84 S{0}\n", seconds);
            return msg;
        }

        public static MachineMessage G_EnableIlluminator(bool enable)
        {
            /*--------------------------------------------------------------
             * I2C to Arduino where protocol is simple. Address is 8
             * byte index 0 is sync byte and must be '!' (33d/0x21)
             * byte index 1 is device: 0 = LED, 1 = Upper Motor
             * byte index 2 is PWM value for LED, motor on time in ms > 0 CCW
             * Important! Marlin is 0-255, the RPi is character -128 -> 127 we
             * we gotta at 128.
             * -------------------------------------------------------------*/

            MachineMessage msg = new MachineMessage();
            
            if (enable == true)
                msg.cmd = GCodeFormat.Bytes("M260 A8 B33\nM260 B0\nM260 B178 S1\n");
            else
                msg.cmd = GCodeFormat.Bytes("M260 A8 B33\nM260 B0\nM260 B128 S1\n");
            return msg;
        }

        public static MachineMessage G_EnableCalIlluminator(bool enable)
        {
            /*--------------------------------------------------------------
             * See Marlin commands for WRGB LED Control M150
             * -------------------------------------------------------------*/

            MachineMessage msg = new MachineMessage();
            MachineModel machine = MachineModel.Instance;

            if (enable == true)
                msg.cmd = GCodeFormat.Bytes("M150 W{0} I0\nM150 W{1} I1\nM150 W{2} I2\n", machine.Settings.LED0, machine.Settings.LED1, machine.Settings.LED2);
            else
                msg.cmd = GCodeFormat.Bytes("M150 W0 S0\n");
            return msg;
        }

        public static MachineMessage G_DriveTapeAdvance(int duration)
        {
            /*---------------------------------------------------------------
             * We send a single character with range -128 - +127.  
             * Call with duration -128 to +127.  This routine will ADD 128 so
             * the range is 0-255 which the Marlin firmware will accept this 
             * 128 will be subtracted on the other side
             * --------------------------------------------------------------*/
            
            MachineMessage msg = new MachineMessage();
            msg.cmd = GCodeFormat.Bytes("M260 A8 B33\nM260 B1\nM260 B{0} S1\n", (duration + 128));
            return msg;
        }              

        public static MachineMessage G_EnablePump(bool enable)
        {
            MachineMessage msg = new MachineMessage();

            // Pump is on Pin 2.7 which is a PWM channel 0 - off, 255 - on
            if (enable == true)
                msg.cmd = GCodeFormat.Bytes("M42 I1 P207 S255 T1\n");
            else
                msg.cmd = GCodeFormat.Bytes("M42 I1 P207 S0 T1\n");
            MachineModel machine = MachineModel.Instance;
            machine.IsPumpActive = enable;
            return msg;
        }

        public static MachineMessage G_EnableValve(bool enable)
        {
            /*---------------------------------------
             * This function is used to enable or 
             * diable the solenoids that set Vacuum
             * or Vent. Uses F0 and HE1 pin 2.4 and 2.7
             * Uses Fan GCode and Set Pin GCode. Uses
             * PWM.  Enabled mode depends on switch state
             *---------------------------------------*/

            MachineMessage msg = new MachineMessage();
            MachineModel machine = MachineModel.Instance;
            if (enable == true)
                if (machine.IsValveVacuumActive == true)
                    // Suck Config
                    msg.cmd = GCodeFormat.Bytes("M106 P0 S255\nM42 I1 P204 S255 T1\n");
                else
                    // Blow Config
                    msg.cmd = GCodeFormat.Bytes("M106 P0 S0\nM42 I1 P204 S0 T1\n");
            else
                msg.cmd = GCodeFormat.Bytes("M106 P0 S0\nM42 I1 P204 S0 T1\n");
            return msg;
        }

        public static MachineMessage G_EnableVacuum(bool enable)
        {
            MachineMessage msg = new MachineMessage();
            MachineModel machine = MachineModel.Instance;           
            if (enable == true)
                // Suck
                msg.cmd = GCodeFormat.Bytes("M106 P0 S255\nM42 I1 P204 S255 T1\n");
            else
                // Blow
                msg.cmd = GCodeFormat.Bytes("M106 P0 S0\nM42 I1 P204 S0 T1\n");
            machine.IsValveVacuumActive = enable;
            return msg;
        }

        public static MachineMessage G_OpenToolStorage(bool open)
        {
            MachineMessage msg = new MachineMessage();

            if (open == true)
                msg.cmd = GCodeFormat.Bytes("M280 P0 S68\n");
            else
                msg.cmd = GCodeFormat.Bytes("M280 P0 S9\n");
            MachineModel machine = MachineModel.Instance;
            machine.IsToolStorageOpen = open;
            return msg;
        }

        public static MachineMessage G_GetStepsPerUnit()
        {
            MachineMessage msg = new MachineMessage();
            msg.delay = 1000;
            msg.cmd = GCodeFormat.Bytes("M92\n");
            return msg;
        }

        public static MachineMessage G_SetPressureSensor(int threshold_delta)
        {
            MachineMessage msg = new MachineMessage();
            msg.delay = 1000;
            msg.cmd = GCodeFormat.Bytes("M700 S1 T{0}\n", threshold_delta);
            return msg;
        }

        public static MachineMessage G_SetStepsPerUnit(double x_steps_per_unit, double y_steps_per_unit, double z_steps_per_unit)
        {
            MachineMessage msg = new MachineMessage();
            msg.delay = 1000;
            msg.cmd = GCodeFormat.Bytes("M92 X{0} Y{1} Z{2}\n", x_steps_per_unit, y_steps_per_unit, z_steps_per_unit);
            return msg;
        }
               

        public static MachineMessage G_SetAutoPositionReporting(bool enabled)
        {

            MachineMessage msg = new MachineMessage();
            if(enabled == true)
                msg.cmd = GCodeFormat.Bytes("M154 S1\n");
            else
                msg.cmd = GCodeFormat.Bytes("M154 S0\n");
            return msg;
        }

        public static MachineMessage G_HomeAxis(char axis)
        {
            MachineMessage msg = new MachineMessage();
            msg.timeout = Constants.HOMING_COMMAND_TIMEOUT_MS;
            msg.cmd = GCodeFormat.Bytes("G28 {0}\n", axis);
            if (axis == 'X') msg.target.x = 0;
            if (axis == 'Y') msg.target.y = 0;
            if (axis == 'Z') msg.target.z = 0;
            if (axis == 'A') msg.target.a = 0;
            return msg;
        }

        public static void QueueFindMachineHome()
        {
            /*--------------------------------------------------------------
             * Home one axis per queued command so each G28 waits for its
             * own 'ok'. A single multi-line G28 message would complete on
             * the first axis and let later oks finish unrelated commands.
             * ------------------------------------------------------------*/
            MachineModel machine = MachineModel.Instance;
            machine.IsHomed = false;
            machine.Messages.Add(G_EnableSteppers(0, true));
            machine.Messages.Add(G_HomeAxis('Z'));
            machine.Messages.Add(G_HomeAxis('A'));
            machine.Messages.Add(G_HomeAxis('Y'));
            machine.Messages.Add(G_HomeAxis('X'));
            machine.Messages.Add(G_FinishMoves());
            MarkHomedCommand homed = new MarkHomedCommand();
            machine.Messages.Add(homed.GetMessage());
        }
        
       
        public static MachineMessage G_SetRPosition(double angle)
        {
        /*---------------------------------------------------------------------------
         * Servo Position
         * -------------------------------------------------------------------------*/

            MachineMessage msg = new MachineMessage();
            if (angle < 0)
                angle = 0;
            if (angle > 360)
                angle = (angle % 360) * 360;
            if (angle > 180)
                angle -= 180;
            msg.cmd = GCodeFormat.Bytes("M280 P2 S{0}\n", angle);
            return msg;
        }

        public static MachineMessage G_SetAbsolutePositioningMode(bool enabled)
        {
            MachineMessage msg = new MachineMessage();
            msg.delay = 0;
            if (enabled == true)
                msg.cmd = GCodeFormat.Bytes("G90\n");
            else
                msg.cmd = GCodeFormat.Bytes("G91\n");
            return msg;

        }

        public static MachineMessage G_FinishMoves()
        {
            MachineMessage msg = new MachineMessage();
            msg.timeout = Constants.BLOCKING_COMMAND_TIMEOUT_MS;
            msg.cmd = GCodeFormat.Bytes("M400\n");
            return msg;
        }

        public static MachineMessage G_GetPosition()
        {

            MachineMessage msg = new MachineMessage();
            msg.cmd = GCodeFormat.Bytes("M114_DETAIL D\n");
            msg.delay = 1000;
            msg.timeout = 5000;
            return msg;
        }

        public static MachineMessage G_QueryPosition()
        {
            MachineMessage msg = new MachineMessage();
            msg.cmd = GCodeFormat.Bytes("M114\n");
            msg.timeout = Constants.DEFAULT_COMMAND_TIMEOUT_MS;
            return msg;
        }

        public static void QueueCaptureZProbe(Position3D z_pos_to_update, double z_offset = 0)
        {
            MachineModel machine = MachineModel.Instance;
            machine.Messages.Add(G_FinishMoves());
            machine.Messages.Add(G_QueryPosition());
            machine.Messages.Add(GetZProbe(z_pos_to_update, z_offset));
        }
   }
}
