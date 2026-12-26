using System;
using System.Xml.Serialization;

namespace SmartAOI.Models
{
    [Serializable]
    public class SysParamData
    {

        public string SelectedChannel { get; set; } = "Demo";
        public int SelectedSpeedFactor { get; set; } = 1;
        public string LightSourceChannel { get; set; } = "Demo";
        public int LightSourceSpeedFactor { get; set; } = 1;
        public int LightSourceChannelCount { get; set; } = 4;

        public double RightBottomX { get; set; } = 160.0;
        public double RightBottomY { get; set; } = 100.0;

        public double MoveStepMultiplier { get; set; } = 100;
        public double Scan3DSpeed { get; set; } = 30;
        public double HAxisMaxPosition { get; set; } = 300.0;
        public double StandbyX { get; set; } = 0;
        public double StandbyY { get; set; } = 0;
        public double StandbyZ { get; set; } = 0;

        public double IoPollInterval { get; set; } = 20;

        public double CameraExposureTime { get; set; } = 10000;
        public double SetFlowSavePathDelay { get; set; } = 100;
        public double PositionSnapshotDelay { get; set; } = 200;
        public double MaterialDischargeBlockDelay { get; set; } = 500;
        public double MaterialDischargeTimeout { get; set; } = 3000;

        public double CameraPixelEquivalent { get; set; } = 1.0 / 12;
        public double CameraPixelEquivalentY { get; set; } = 0;

        [System.Xml.Serialization.XmlIgnore]
        public double EffectiveCameraPixelEquivalentY =>
            CameraPixelEquivalentY > 0 ? CameraPixelEquivalentY : CameraPixelEquivalent;
        public int CameraResolutionW { get; set; } = 1920;
        public int CameraResolutionH { get; set; } = 1200;

        public double TilePixelsPerMm { get; set; } = 12.0;

        public int BatchDecodeMaxParallelism { get; set; } = 1;

        public const int MinBatchDecodeMaxParallelism = 1;

        public const int MaxBatchDecodeMaxParallelism = 4;

        public static int ClampBatchDecodeMaxParallelism(int value)
        {
            if (value < MinBatchDecodeMaxParallelism) return MinBatchDecodeMaxParallelism;
            if (value > MaxBatchDecodeMaxParallelism) return MaxBatchDecodeMaxParallelism;
            return value;
        }

        public double Camera3DOffsetX { get; set; } = 0;
        public double Camera3DOffsetY { get; set; } = 0;

        public int DepthMapWidthPx { get; set; } = 1920;

        public int DepthMapHeightPx { get; set; } = 1200;

        public double Scan3DStroke { get; set; } = 26.0;

        public double EffAreaLeftShrink { get; set; } = 0;
        public double EffAreaRightShrink { get; set; } = 0;
        public double EffAreaTopShrink { get; set; } = 0;
        public double EffAreaBottomShrink { get; set; } = 0;

        public double PixelEquivalent3DX { get; set; } = 12.0;

        public double PixelEquivalent3DY { get; set; } = 12.0;

        public double Blob3DOffsetX { get; set; } = 0;

        public double Blob3DOffsetY { get; set; } = 0;

        public double DefaultBoardFocus { get; set; } = 0;

        public double DefaultLowerLight { get; set; } = 128;

        public double DefaultUpperLight { get; set; } = 128;

        public double DefaultLightCh3 { get; set; } = 128;

        public double DefaultLightCh4 { get; set; } = 128;

        public double DefaultPinFocus { get; set; } = 0;

        public double MaxOverlap { get; set; } = 0.10;

        public static double ClampLight(double value) =>
            double.IsNaN(value) ? 0 : Math.Max(0, Math.Min(255, value));

        public int BoardRescanMaxRetry { get; set; } = 2;

        public const int MinBoardRescanMaxRetry = 0;

        public const int MaxBoardRescanMaxRetry = 10;

        public static int ClampBoardRescanMaxRetry(int value)
        {
            if (value < MinBoardRescanMaxRetry) return MinBoardRescanMaxRetry;
            if (value > MaxBoardRescanMaxRetry) return MaxBoardRescanMaxRetry;
            return value;
        }

        public bool ShowMachineAxes { get; set; } = true;

        public bool EnableScanner { get; set; } = false;
        public bool EnableMark { get; set; } = true;
        public bool EnableAlarm { get; set; } = true;
        public bool EnableSafetyDoorAlarm { get; set; } = true;
        public bool EnableLightCurtainAlarm { get; set; } = true;

        public int ImageDisplayRows { get; set; } = 4;
        public int ImageDisplayCols { get; set; } = 4;

        [XmlElement("StitchOffsetX")]
        public double GrabOffsetX { get; set; } = 0.05;

        [XmlElement("StitchOffsetY")]
        public double GrabOffsetY { get; set; } = 0.1;

        public string CurrentTheme { get; set; } = "Light";

        public string Language { get; set; } = "zh-CN";

        public int PrecisionRepeatCount { get; set; } = 10;

        public double MoveToCenterTimeout { get; set; } = 2000;
        public double MoveToScanStartTimeout { get; set; } = 3000;
        public double AdjustRailWidthTimeout { get; set; } = 10000;
        public double GrabTimeout { get; set; } = 5000;
        public double Wait3DResultTimeout { get; set; } = 5000;
        public double Scan3DTimeout { get; set; } = 10000;
        public double Scan3DRetryTimeout { get; set; } = 3000;
        public double Camera3DTriggerTimeout { get; set; } = 500;
        public double MoveZTimeout { get; set; } = 2000;
        public double AxisHomeTimeout { get; set; } = 10000;

        public double WaitForFlowSaveTimeout { get; set; } = 5000;

        public double ConveyorToEntryTimeout { get; set; } = 10000;
        public double ConveyorBoardStableMs { get; set; } = 500;
        public double ConveyorToBoardDelayMs { get; set; } = 3000;
        public double ConveyorWaitBoardTimeout { get; set; } = 5000;
        public double ConveyorToExitTimeout { get; set; } = 5000;
        public double ContinuousOutletClearTimeout { get; set; } = 30000;
        public double ContinuousEntryWaitTimeout { get; set; } = 60000;
        public double ConveyorSpeedPercent { get; set; } = 100;
    }
}