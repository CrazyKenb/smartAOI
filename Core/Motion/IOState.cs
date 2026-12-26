using System;

namespace SmartAOI.Core.Motion
{

    public enum OutSignal
    {
        Clamp1,
        Clamp2,
        Block,
        Motor,
        RedLight,
        GreenLight,
        YellowLight,
        Buzzer,
        Camera3DTrigger,
    }

    public enum InputSignal
    {
        WaitSensor,
        WorkSensor,
        LiftUpSensor,
        LiftDownSensor,
        OutputSensor,
        StartBtn,
        PauseBtn,
        AirPressure,
        Emergency,
        RequestMaterial,
        SafetyLight,
        DoorSwitch,
    }

    public class IOState
    {

        public bool InputWait { get; set; }
        public bool InputWork { get; set; }
        public bool InputLiftUp { get; set; }
        public bool InputLiftDown { get; set; }
        public bool InputOutput { get; set; }
        public bool InputStart { get; set; }
        public bool InputPause { get; set; }
        public bool InputAirPressure { get; set; }
        public bool InputEmergency { get; set; }
        public bool InputRequestMaterial { get; set; }
        public bool InputSafetyLight { get; set; }
        public bool InputDoorSwitch { get; set; }
        public bool InputReserve12 { get; set; }
        public bool InputReserve13 { get; set; }
        public bool InputReserve14 { get; set; }
        public bool InputReserve15 { get; set; }

        public bool OutputClamp1 { get; set; }
        public bool OutputClamp2 { get; set; }
        public bool OutputBlock { get; set; }
        public bool OutputMotor { get; set; }
        public bool OutputRedLight { get; set; }
        public bool OutputGreenLight { get; set; }
        public bool OutputYellowLight { get; set; }
        public bool OutputBuzzer { get; set; }
        public bool OutputCamera3DTrigger { get; set; }
        public bool OutputReserve25 { get; set; }
        public bool OutputReserve26 { get; set; }
        public bool OutputReserve27 { get; set; }
        public bool OutputReserve28 { get; set; }
        public bool OutputReserve29 { get; set; }
        public bool OutputReserve30 { get; set; }
        public bool OutputReserve31 { get; set; }

        public bool LimitXPos { get; set; }
        public bool LimitXNeg { get; set; }
        public bool OrgX { get; set; }
        public bool AlarmX { get; set; }
        public bool AxisXDone { get; set; }
        public bool AlarmClearX { get; set; }

        public bool LimitYPos { get; set; }
        public bool LimitYNeg { get; set; }
        public bool OrgY { get; set; }
        public bool AlarmY { get; set; }
        public bool AxisYDone { get; set; }
        public bool AlarmClearY { get; set; }

        public bool LimitZPos { get; set; }
        public bool LimitZNeg { get; set; }
        public bool OrgZ { get; set; }
        public bool AlarmZ { get; set; }
        public bool AxisZDone { get; set; }
        public bool AlarmClearZ { get; set; }

        public bool LimitHPos { get; set; }
        public bool LimitHNeg { get; set; }
        public bool OrgH { get; set; }
        public bool AlarmH { get; set; }
        public bool AxisHDone { get; set; }
        public bool AlarmClearH { get; set; }

        public bool HasLimitTrigger => LimitXPos || LimitXNeg || LimitYPos || LimitYNeg || LimitZPos || LimitZNeg || LimitHPos || LimitHNeg;

        public bool IsEmergencyStop => InputEmergency;

        public bool IsSafe => !InputSafetyLight && !InputDoorSwitch && !InputAirPressure;

        public bool HasAlarm => AlarmX || AlarmY || AlarmZ || AlarmH;

        public bool AllAxesDone => AxisXDone && AxisYDone && AxisZDone && AxisHDone;

    }
}
