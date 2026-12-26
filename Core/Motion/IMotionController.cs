using System;
using System.Threading;
using System.Threading.Tasks;

namespace SmartAOI.Core.Motion
{
    public interface IMotionController : IDisposable
    {
        bool IsConnected { get; }
        string PortName { get; }
        int SpeedFactor { get; }
        event Action<bool> ConnectionStateChanged;
        event Action<string> ErrorOccurred;
        event Action<IOState> IOStateUpdated;
        event Action<PositionInfo> StateSnapshotUpdated;

        Task<bool> ConnectAsync(string port = null, int factor = 0, CancellationToken ct = default);
        Task DisconnectAsync();
        void ResetHomedStatus();
        bool IsXyzHomed { get; }

        Task<bool> Home(string axis, int timeoutMs = 10000);
        Task<bool> MoveToAndWaitOK(double? x = null, double? y = null, double? z = null, double? h = null, int timeoutMs = 8000);
        Task MoveRelativeAsync(string axis, double mm, CancellationToken ct = default);
        Task JogAsync(string axis, bool positive);
        Task StopAsync(string axis = null);
        Task EStopAsync();
        Task ClearAllFaultsAsync();
        Task ResetDriveAlarmAsync(string axis);
        Task<bool> RestartAsync();

        Task<bool> RestoreDefaultPtpSpeedAsync();
        double GetMaxSpeed(string axis = "X");
        Task<bool> SetSpeedPtp(double mmPerSec, string axis = null);
        Task<bool> SetSpeedJog(double mmPerSec);
        Task<double> GetJogSpeed();
        Task<double> GetPtpSpeed(string axis);
        Task<bool> SetScan3DSpeed(double mmPerSec);
        Task<bool> Scan3DToAndWaitOK(double? x = null, double? y = null, int timeoutMs = 10000);

        Task<bool> StartMotorForwardAsync(int timeoutMs = 3000);
        Task<bool> StartMotorReverseAsync(int timeoutMs = 3000);
        Task<bool> StopMotorAsync(int timeoutMs = 3000);
        Task<bool> SetConveyorSpeedPercentAsync(double percent, CancellationToken ct = default);
        Task<double> GetConveyorSpeedPercentAsync(CancellationToken ct = default);

        Task<bool> AdjustRailWidthAsync(double targetH, int timeoutMs = 10000, CancellationToken ct = default);

        Task ResetIO();
        Task<bool> SetIO(OutSignal signal, bool turnOn, int timeoutMs = 500);
        bool ReadInput(InputSignal signal);
        bool ReadOutput(OutSignal signal);
        IOState ReadIO();
        PositionInfo LastStateSnapshot { get; }
    }

    public sealed class PositionInfo
    {
        public bool XBusy { get; internal set; }
        public double? XPosition { get; internal set; }
        public double Xmm => XPosition ?? throw new InvalidOperationException("X position unavailable");
        public bool YBusy { get; internal set; }
        public double? YPosition { get; internal set; }
        public double Ymm => YPosition ?? throw new InvalidOperationException("Y position unavailable");
        public bool ZBusy { get; internal set; }
        public double? ZPosition { get; internal set; }
        public double Zmm => ZPosition ?? throw new InvalidOperationException("Z position unavailable");
        public bool HBusy { get; internal set; }
        public double? HPosition { get; internal set; }
        public double Hmm => HPosition ?? throw new InvalidOperationException("H position unavailable");
    }
}
