using SmartAOI.Core.Motion;
using SmartAOI.Core.Utility;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SmartAOI.Core.Mock
{
    public enum DeviceState { Offline, Ready, Running, Alarm }

    public sealed class DeviceMonitor
    {
        public static DeviceMonitor Instance { get; } = new DeviceMonitor();
        public event Action Changed;
        public bool Alarm { get; private set; }
        public bool Running { get; private set; }
        public DeviceState State => !MockMotion.Instance.IsConnected ? DeviceState.Offline :
            Alarm ? DeviceState.Alarm : Running ? DeviceState.Running : DeviceState.Ready;
        public void SetRunning(bool value) { Running = value; Changed?.Invoke(); }
        public void Trip() { Alarm = true; SetRunning(false); }
        public void ResetAlarm() { Alarm = false; Changed?.Invoke(); }
    }

    // All updates run on the WPF dispatcher. A new command supersedes the current move.
    public sealed class MockMotion : IMotionController
    {
        public static MockMotion Instance { get; } = new MockMotion();
        public bool IsConnected { get; private set; } = true;
        public string PortName => "Demo";
        public int SpeedFactor { get; private set; } = 1;
        public event Action<bool> ConnectionStateChanged;
        public event Action<string> ErrorOccurred;
        public event Action<IOState> IOStateUpdated;
        public event Action<PositionInfo> StateSnapshotUpdated;
        public PositionInfo LastStateSnapshot { get; private set; } = new PositionInfo
            { XPosition = 0, YPosition = 0, ZPosition = 0, HPosition = 0 };

        private const string Axes = "XYZH";
        private readonly double[] position = new double[4];
        private readonly double[] speeds = { 80, 80, 80, 80 };
        private readonly HashSet<char> homed = new HashSet<char>();
        private readonly HashSet<OutSignal> outputs = new HashSet<OutSignal>();
        private double jog = 10, scan = 30, conveyor = 50;
        private int generation;
        private string moving = "";
        private bool Ready => IsConnected && !DeviceMonitor.Instance.Alarm;
        public bool IsXyzHomed => homed.IsSupersetOf("XYZ");
        public void ResetHomedStatus() => homed.Clear();

        private void Publish()
        {
            LastStateSnapshot = new PositionInfo
            {
                XPosition = position[0], YPosition = position[1], ZPosition = position[2], HPosition = position[3],
                XBusy = moving.Contains("X"), YBusy = moving.Contains("Y"),
                ZBusy = moving.Contains("Z"), HBusy = moving.Contains("H")
            };
            StateSnapshotUpdated?.Invoke(LastStateSnapshot);
            IOStateUpdated?.Invoke(ReadIO());
        }

        public Task<bool> ConnectAsync(string port = null, int factor = 0, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            SpeedFactor = Math.Max(1, Math.Min(3, factor));
            IsConnected = true;
            ConnectionStateChanged?.Invoke(true);
            Publish();
            return Task.FromResult(true);
        }

        public async Task DisconnectAsync()
        {
            IsConnected = false;
            await StopAsync();
            await ResetIO();
            ResetHomedStatus();
            ConnectionStateChanged?.Invoke(false);
        }

        public async Task<bool> Home(string axis, int timeoutMs = 10000)
        {
            if (axis == "ALL") axis = Axes;
            var target = new double?[4];
            foreach (char key in axis) target[Axes.IndexOf(key)] = 0;
            if (!await Move(target, timeoutMs)) return false;
            homed.UnionWith(axis);
            Log.Info("Home " + axis);
            return true;
        }

        private async Task<bool> Move(double?[] target, int timeout, CancellationToken ct = default, double? speed = null)
        {
            if (!Ready) return false;
            var start = (double[])position.Clone();
            double duration = 120;
            moving = "";
            for (int i = 0; i < 4; i++)
            {
                if (!target[i].HasValue) continue;
                moving += Axes[i];
                duration = Math.Max(duration, Math.Abs(target[i].Value - start[i]) * 1000 / (speed ?? speeds[i]));
            }
            int id = ++generation;
            int steps = (int)Math.Max(2, Math.Min(20, duration / (30 * SpeedFactor)));
            Publish();
            try
            {
                for (int step = 1; step <= steps; step++)
                {
                    await Task.Delay(30, ct);
                    if (id != generation || !Ready || step * 30 > timeout) return false;
                    for (int i = 0; i < 4; i++)
                        position[i] = start[i] + ((target[i] ?? start[i]) - start[i]) * step / steps;
                    Publish();
                }
                Log.Info($"Move X {position[0]:F2} Y {position[1]:F2} Z {position[2]:F2}");
                return true;
            }
            finally { if (id == generation) { moving = ""; Publish(); } }
        }

        public Task<bool> MoveToAndWaitOK(double? x = null, double? y = null, double? z = null, double? h = null, int timeoutMs = 8000)
            => Move(new[] { x, y, z, h }, timeoutMs);

        public Task MoveRelativeAsync(string axis, double mm, CancellationToken ct = default)
        {
            int i = Axes.IndexOf(axis, StringComparison.Ordinal);
            var target = new double?[4];
            target[i] = position[i] + mm;
            return Move(target, 8000, ct);
        }

        public Task JogAsync(string axis, bool positive)
        {
            if (Ready) _ = JogLoop(axis, positive ? 1 : -1);
            return Task.CompletedTask;
        }

        private async Task JogLoop(string axis, int sign)
        {
            int id = ++generation;
            moving = axis;
            Log.Info("Jog " + axis + (sign > 0 ? "+" : "-"));
            while (Ready && id == generation)
            {
                position[Axes.IndexOf(axis, StringComparison.Ordinal)] += sign * jog * SpeedFactor * 0.04;
                Publish();
                await Task.Delay(40);
            }
        }

        public Task StopAsync(string axis = null)
        {
            generation++;
            moving = "";
            Publish();
            Log.Info("Stop " + axis);
            return Task.CompletedTask;
        }

        public async Task EStopAsync()
        {
            DeviceMonitor.Instance.Trip();
            await StopAsync();
            await ResetIO();
            ErrorOccurred?.Invoke("Demo alarm");
        }
        public Task ClearAllFaultsAsync() { DeviceMonitor.Instance.ResetAlarm(); Publish(); return Task.CompletedTask; }
        public Task ResetDriveAlarmAsync(string axis) => ClearAllFaultsAsync();
        public async Task<bool> RestartAsync() { await DisconnectAsync(); await ClearAllFaultsAsync(); return await ConnectAsync(); }
        public Task<bool> RestoreDefaultPtpSpeedAsync() => SetSpeedPtp(80);
        public double GetMaxSpeed(string axis = "X") => 100;
        public Task<bool> SetSpeedPtp(double mmPerSec, string axis = null)
        {
            foreach (char a in axis ?? Axes) speeds[Axes.IndexOf(a)] = Math.Max(0.1, mmPerSec);
            return Task.FromResult(true);
        }
        public Task<bool> SetSpeedJog(double mmPerSec) { jog = Math.Max(0.1, mmPerSec); return Task.FromResult(true); }
        public Task<double> GetJogSpeed() => Task.FromResult(jog);
        public Task<double> GetPtpSpeed(string axis) => Task.FromResult(speeds[Axes.IndexOf(axis, StringComparison.Ordinal)]);
        public Task<bool> SetScan3DSpeed(double mmPerSec) { scan = Math.Max(0.1, mmPerSec); return Task.FromResult(true); }
        public Task<bool> Scan3DToAndWaitOK(double? x = null, double? y = null, int timeoutMs = 10000)
            => Move(new double?[] { x, y, null, null }, timeoutMs, speed: scan);
        public Task<bool> StartMotorForwardAsync(int timeoutMs = 3000) => SetIO(OutSignal.Motor, true);
        public Task<bool> StartMotorReverseAsync(int timeoutMs = 3000) => SetIO(OutSignal.Motor, true);
        public Task<bool> StopMotorAsync(int timeoutMs = 3000) => SetIO(OutSignal.Motor, false);
        public Task<bool> SetConveyorSpeedPercentAsync(double percent, CancellationToken ct = default)
        { conveyor = Math.Max(0, Math.Min(100, percent)); return Task.FromResult(true); }
        public Task<double> GetConveyorSpeedPercentAsync(CancellationToken ct = default) => Task.FromResult(conveyor);
        public Task<bool> AdjustRailWidthAsync(double targetH, int timeoutMs = 10000, CancellationToken ct = default)
            => Move(new double?[] { null, null, null, targetH }, timeoutMs, ct);
        public Task ResetIO() { outputs.Clear(); Publish(); return Task.CompletedTask; }
        public Task<bool> SetIO(OutSignal signal, bool turnOn, int timeoutMs = 500)
        {
            if (!Ready) return Task.FromResult(false);
            if (turnOn) outputs.Add(signal); else outputs.Remove(signal);
            Publish();
            Log.Info($"{signal} = {turnOn}");
            return Task.FromResult(true);
        }
        public bool ReadOutput(OutSignal signal) => outputs.Contains(signal);
        public bool ReadInput(InputSignal signal)
        {
            switch (signal)
            {
                case InputSignal.WorkSensor: return IsConnected && !ReadOutput(OutSignal.Motor);
                case InputSignal.LiftUpSensor: return ReadOutput(OutSignal.Clamp1);
                case InputSignal.LiftDownSensor: return !ReadOutput(OutSignal.Clamp1);
                case InputSignal.Emergency: return DeviceMonitor.Instance.Alarm;
                default: return false;
            }
        }
        public IOState ReadIO() => new IOState
        {
            InputWork = ReadInput(InputSignal.WorkSensor), InputEmergency = ReadInput(InputSignal.Emergency),
            InputLiftUp = ReadInput(InputSignal.LiftUpSensor), InputLiftDown = ReadInput(InputSignal.LiftDownSensor),
            OutputClamp1 = ReadOutput(OutSignal.Clamp1), OutputClamp2 = ReadOutput(OutSignal.Clamp2),
            OutputBlock = ReadOutput(OutSignal.Block), OutputMotor = ReadOutput(OutSignal.Motor),
            OutputRedLight = ReadOutput(OutSignal.RedLight), OutputGreenLight = ReadOutput(OutSignal.GreenLight),
            OutputYellowLight = ReadOutput(OutSignal.YellowLight), OutputBuzzer = ReadOutput(OutSignal.Buzzer),
            OutputCamera3DTrigger = ReadOutput(OutSignal.Camera3DTrigger),
            OrgX = position[0] == 0, OrgY = position[1] == 0, OrgZ = position[2] == 0, OrgH = position[3] == 0,
            AxisXDone = !LastStateSnapshot.XBusy, AxisYDone = !LastStateSnapshot.YBusy,
            AxisZDone = !LastStateSnapshot.ZBusy, AxisHDone = !LastStateSnapshot.HBusy
        };
        public void Dispose() => _ = DisconnectAsync();
    }
}
