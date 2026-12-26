using SmartAOI.Core.Mock;
using SmartAOI.Core;
using SmartAOI.Core.Motion;
using SmartAOI.Core.Utility;
using SmartAOI.ViewModels;
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

using SmartAOI.Core.Localization;
namespace SmartAOI.Views
{
    public partial class AxisIOControlWindow : Window
    {
        private IMotionController _motionIO;

        public AxisIOControlWindow()
        {
            InitializeComponent();
            InitializeMotion();
            LoadPortList();
            EnableControls(_motionIO.IsConnected);

            this.Loaded += (s, e) =>
            {
                _isSyncingConveyorSpeed = true;
                ConveyorSpeedSD.Value = Math.Max(1, Math.Min(100, Math.Round(SysParam.Instance?.Data?.ConveyorSpeedPercent ?? 100)));
                _isSyncingConveyorSpeed = false;
                UpdateUIByConnectionState();
                if (_motionIO.IsConnected)
                {
                    var io = _motionIO.ReadIO();
                    if (io != null) UpdateIOIndicators(io);
                    GetPosAndDisplay();
                }
            };

            this.Closed += (s, e) =>
            {
                _ = _motionIO.StopAsync();
                _conveyorSpeedCts?.Cancel();
                _conveyorSpeedCts?.Dispose();
                _conveyorSpeedCts = null;
                _motionIO.ConnectionStateChanged -= OnConnectionStateChanged;
                _motionIO.ErrorOccurred -= OnErrorOccurred;
                _motionIO.IOStateUpdated -= OnIOStateUpdated;
                _motionIO.StateSnapshotUpdated -= OnStateSnapshotUpdated;
            };
        }

        private void UpdateHButtonsState()
        {
            if (!_motionIO.IsConnected)
            {
                btnLineAdd.IsEnabled = false;
                btnLineDel.IsEnabled = false;
                return;
            }

            bool hasBoard = _lastState?.InputWork ?? false;
            btnLineAdd.IsEnabled = !hasBoard;
            btnLineDel.IsEnabled = !hasBoard;
        }

        private void UpdateUIByConnectionState()
        {
            if (Dispatcher.HasShutdownStarted) return;

            Dispatcher.InvokeAsync(() =>
            {
                if (!this.IsLoaded) return;
                bool connected = _motionIO.IsConnected;
                if (connected)
                {
                    btnConnect.Content = Loc.T("S.IO.Disconnect");
                    btnConnect.Background = new SolidColorBrush(Color.FromRgb(231, 76, 60));
                    EnableControls(true);
                    UpdateHButtonsState();

                    if (!string.IsNullOrEmpty(_motionIO.PortName))
                    {
                        cmbPort.Text = _motionIO.PortName;
                        cmbFactor.Text = _motionIO.SpeedFactor.ToString();
                    }

                    double initPct = Math.Round(AxisSpeedSD.Value);
                    double initMmPerSec = initPct / 100.0 * _motionIO.GetMaxSpeed("X");
                    _ = _motionIO.SetSpeedJog(initMmPerSec);
                    _ = SyncConveyorSpeedFromController(silent: true);
                    GetPosAndDisplay();
                }
                else
                {
                    btnConnect.Content = Loc.T("S.IO.Connect");
                    btnConnect.Background = new SolidColorBrush(Color.FromRgb(39, 174, 96));
                    EnableControls(false);
                    txtRefreshRate.Text = "--";
                    txtRefreshRate.Foreground = (Brush)FindResource("StatusRunning");
                    txtRtt.Text = "--";
                    txtXPos.Text = "--";
                    txtYPos.Text = "--";
                    txtZPos.Text = "--";
                    txtHPos.Text = "--";
                    txt3DCamX.Text = "--";
                    txt3DCamY.Text = "--";
                    ResetAllIndicatorsToIdle();
                }
            });
        }

        private void InitializeMotion()
        {
            _motionIO = MockMotion.Instance;
            _motionIO.ConnectionStateChanged += OnConnectionStateChanged;
            _motionIO.ErrorOccurred += OnErrorOccurred;
            _motionIO.IOStateUpdated += OnIOStateUpdated;
            _motionIO.StateSnapshotUpdated += OnStateSnapshotUpdated;
        }

        private Brush _brushAlarm;
        private Brush _brushOk;
        private Brush _brushIdle;

        private Brush AlarmBrush
        {
            get { return _brushAlarm ?? (_brushAlarm = (Brush)FindResource("StatusAlarm")); }
        }

        private Brush OkBrush
        {
            get { return _brushOk ?? (_brushOk = (Brush)FindResource("StatusSuccess")); }
        }

        private Brush IdleBrush
        {
            get { return _brushIdle ?? (_brushIdle = (Brush)FindResource("StatusIdle")); }
        }

        private void InvalidateIndicatorBrushes()
        {
            _brushAlarm = null;
            _brushOk = null;
            _brushIdle = null;
        }

        private void ResetAllIndicatorsToIdle()
        {
            _lastState = null;
            System.Threading.Volatile.Write(ref _pendingIo, null);
            System.Threading.Volatile.Write(ref _pendingPos, null);

            var idle = IdleBrush;
            rectTestMovingX.Fill = idle;
            rectTestMovingY.Fill = idle;
            rectTestMovingZ.Fill = idle;
            rectTestMovingH.Fill = idle;

            rectClamp1State.Fill = idle;
            rectClamp2State.Fill = idle;
            rectBlockState.Fill = idle;
            rectMotorState.Fill = idle;
            rectRedLightState.Fill = idle;
            rectGreenLightState.Fill = idle;
            rectYellowLightState.Fill = idle;
            rectBuzzerState.Fill = idle;
            rectCamera3DTriggerState.Fill = idle;

            rectWaitSensor.Fill = idle;
            rectWorkSensor.Fill = idle;
            rectOutputSensor.Fill = idle;
            rectLiftUpSensor.Fill = idle;
            rectLiftDownSensor.Fill = idle;
            rectAirPressureSensor.Fill = idle;
            rectEmergencySensor.Fill = idle;
            rectSafetyLightSensor.Fill = idle;
            rectDoorSwitchSensor.Fill = idle;

            rectOrgX.Fill = idle;
            rectOrgY.Fill = idle;
            rectOrgZ.Fill = idle;
            rectOrgH.Fill = idle;

            rectLimitXPos.Fill = idle;
            rectLimitXNeg.Fill = idle;
            rectLimitYPos.Fill = idle;
            rectLimitYNeg.Fill = idle;
            rectLimitZPos.Fill = idle;
            rectLimitZNeg.Fill = idle;
            rectLimitHPos.Fill = idle;
            rectLimitHNeg.Fill = idle;

            rectAlarmX.Fill = idle;
            rectAlarmY.Fill = idle;
            rectAlarmZ.Fill = idle;
            rectAlarmH.Fill = idle;

            rectAxisXDone.Fill = idle;
            rectAxisYDone.Fill = idle;
            rectAxisZDone.Fill = idle;
            rectAxisHDone.Fill = idle;
        }

        private IOState _pendingIo;
        private int _ioUiPending;
        private PositionInfo _pendingPos;
        private int _posUiPending;

        private void OnIOStateUpdated(IOState state)
        {
            if (Dispatcher.HasShutdownStarted) return;
            System.Threading.Volatile.Write(ref _pendingIo, state);
            if (System.Threading.Interlocked.Exchange(ref _ioUiPending, 1) != 0) return;
            Dispatcher.InvokeAsync(() =>
            {
                System.Threading.Volatile.Write(ref _ioUiPending, 0);
                if (!_motionIO.IsConnected) return;
                var latest = System.Threading.Volatile.Read(ref _pendingIo);
                if (latest != null) UpdateIOIndicators(latest);
            });
        }

        private void OnStateSnapshotUpdated(PositionInfo snapshot)
        {
            if (Dispatcher.HasShutdownStarted) return;
            System.Threading.Volatile.Write(ref _pendingPos, snapshot);
            if (System.Threading.Interlocked.Exchange(ref _posUiPending, 1) != 0) return;
            Dispatcher.InvokeAsync(() =>
            {
                System.Threading.Volatile.Write(ref _posUiPending, 0);
                if (!_motionIO.IsConnected) return;
                var latest = System.Threading.Volatile.Read(ref _pendingPos);
                if (latest != null) UpdatePositionAndMotion(latest);
            });
        }

        private void UpdatePositionAndMotion(PositionInfo snapshot)
        {
            if (snapshot == null) return;
            txtRefreshRate.Text = "--";
            txtRtt.Text = "--";
            txtXPos.Text = snapshot.XPosition?.ToString("F3") ?? "--";
            txtYPos.Text = snapshot.YPosition?.ToString("F3") ?? "--";
            txtZPos.Text = snapshot.ZPosition?.ToString("F3") ?? "--";
            txtHPos.Text = snapshot.HPosition?.ToString("F3") ?? "--";
            txt3DCamX.Text = (snapshot.XPosition + SysParam.Instance.Data.Camera3DOffsetX)?.ToString("F3") ?? "--";
            txt3DCamY.Text = (snapshot.YPosition + SysParam.Instance.Data.Camera3DOffsetY)?.ToString("F3") ?? "--";

            rectTestMovingX.Fill = snapshot.XBusy ? AlarmBrush : OkBrush;
            rectTestMovingY.Fill = snapshot.YBusy ? AlarmBrush : OkBrush;
            rectTestMovingZ.Fill = snapshot.ZBusy ? AlarmBrush : OkBrush;
            rectTestMovingH.Fill = snapshot.HBusy ? AlarmBrush : OkBrush;
        }

        private IOState _lastState;
        private void UpdateIOIndicators(IOState state)
        {

            if (_lastState == null)
            {
                _lastState = state;
                UpdateAllIO(state);
                UpdateConveyorSpeedControlsState();
                return;
            }

            UpdateIfChanged(rectClamp1State, _lastState.OutputClamp1, state.OutputClamp1, Loc.T("S.IO.OutTopPlate1"));
            UpdateIfChanged(rectClamp2State, _lastState.OutputClamp2, state.OutputClamp2, Loc.T("S.IO.OutTopPlate2"));
            UpdateIfChanged(rectBlockState, _lastState.OutputBlock, state.OutputBlock, Loc.T("S.IO.OutStopCylinder"));
            bool motorChanged = _lastState.OutputMotor != state.OutputMotor;
            UpdateIfChanged(rectMotorState, _lastState.OutputMotor, state.OutputMotor, Loc.T("S.IO.OutMotorShort"));
            if (motorChanged) UpdateConveyorSpeedControlsState(state.OutputMotor);
            UpdateIfChanged(rectRedLightState, _lastState.OutputRedLight, state.OutputRedLight, Loc.T("S.IO.OutRedLight"));
            UpdateIfChanged(rectGreenLightState, _lastState.OutputGreenLight, state.OutputGreenLight, Loc.T("S.IO.OutGreenLight"));
            UpdateIfChanged(rectYellowLightState, _lastState.OutputYellowLight, state.OutputYellowLight, Loc.T("S.IO.OutYellowLight"));
            UpdateIfChanged(rectBuzzerState, _lastState.OutputBuzzer, state.OutputBuzzer, Loc.T("S.IO.OutBuzzer"));
            UpdateIfChanged(rectCamera3DTriggerState, _lastState.OutputCamera3DTrigger, state.OutputCamera3DTrigger, Loc.T("S.IO.OutTrigger3D"));

            UpdateIfChanged(rectWaitSensor, _lastState.InputWait, state.InputWait, Loc.T("S.IO.InLoadWait"));
            UpdateIfChanged(rectWorkSensor, _lastState.InputWork, state.InputWork, Loc.T("S.IO.InWorkPos"));
            UpdateIfChanged(rectOutputSensor, _lastState.InputOutput, state.InputOutput, Loc.T("S.IO.InUnloadPos"));
            UpdateIfChanged(rectLiftUpSensor, _lastState.InputLiftUp, state.InputLiftUp, Loc.T("S.IO.InLiftUpper"));
            UpdateIfChanged(rectLiftDownSensor, _lastState.InputLiftDown, state.InputLiftDown, Loc.T("S.IO.InLiftLower"));
            UpdateIfChanged(rectAirPressureSensor, _lastState.InputAirPressure, state.InputAirPressure, Loc.T("S.IO.InAirPressure"));
            UpdateIfChanged(rectEmergencySensor, _lastState.InputEmergency, state.InputEmergency, Loc.T("S.IO.InEStop"));
            UpdateIfChanged(rectSafetyLightSensor, _lastState.InputSafetyLight, state.InputSafetyLight, Loc.T("S.IO.InLightCurtain"));
            UpdateIfChanged(rectDoorSwitchSensor, _lastState.InputDoorSwitch, state.InputDoorSwitch, Loc.T("S.IO.InDoorSwitch"));

            UpdateIfChanged(rectOrgX, _lastState.OrgX, state.OrgX, Loc.T("S.IO.XOriginSignal"));
            UpdateIfChanged(rectOrgY, _lastState.OrgY, state.OrgY, Loc.T("S.IO.YOriginSignal"));
            UpdateIfChanged(rectOrgZ, _lastState.OrgZ, state.OrgZ, Loc.T("S.IO.CamOriginSignal"));
            UpdateIfChanged(rectOrgH, _lastState.OrgH, state.OrgH, Loc.T("S.IO.HOriginSignal"));

            UpdateIfChanged(rectLimitXPos, _lastState.LimitXPos, state.LimitXPos, Loc.T("S.IO.XPosLimit"));
            UpdateIfChanged(rectLimitXNeg, _lastState.LimitXNeg, state.LimitXNeg, Loc.T("S.IO.XNegLimit"));
            UpdateIfChanged(rectLimitYPos, _lastState.LimitYPos, state.LimitYPos, Loc.T("S.IO.YPosLimit"));
            UpdateIfChanged(rectLimitYNeg, _lastState.LimitYNeg, state.LimitYNeg, Loc.T("S.IO.YNegLimit"));
            UpdateIfChanged(rectLimitZPos, _lastState.LimitZPos, state.LimitZPos, Loc.T("S.IO.ZPosLimit"));
            UpdateIfChanged(rectLimitZNeg, _lastState.LimitZNeg, state.LimitZNeg, Loc.T("S.IO.ZNegLimit"));
            UpdateIfChanged(rectLimitHPos, _lastState.LimitHPos, state.LimitHPos, Loc.T("S.IO.HPosLimit"));
            UpdateIfChanged(rectLimitHNeg, _lastState.LimitHNeg, state.LimitHNeg, Loc.T("S.IO.HNegLimit"));

            UpdateIfChanged(rectAlarmX, _lastState.AlarmX, state.AlarmX, Loc.T("S.IO.XAlarm"));
            UpdateIfChanged(rectAlarmY, _lastState.AlarmY, state.AlarmY, Loc.T("S.IO.YAlarm"));
            UpdateIfChanged(rectAlarmZ, _lastState.AlarmZ, state.AlarmZ, Loc.T("S.IO.ZAlarm"));
            UpdateIfChanged(rectAlarmH, _lastState.AlarmH, state.AlarmH, Loc.T("S.IO.HAlarm"));

            UpdateIfChanged(rectAxisXDone, _lastState.AxisXDone, state.AxisXDone, Loc.T("S.IO.XInPos"));
            UpdateIfChanged(rectAxisYDone, _lastState.AxisYDone, state.AxisYDone, Loc.T("S.IO.YInPos"));
            UpdateIfChanged(rectAxisZDone, _lastState.AxisZDone, state.AxisZDone, Loc.T("S.IO.ZInPos"));
            UpdateIfChanged(rectAxisHDone, _lastState.AxisHDone, state.AxisHDone, Loc.T("S.IO.HInPos"));

            _lastState = state;

            UpdateHButtonsState();
        }

        private void UpdateIfChanged(Rectangle rect, bool oldValue, bool newValue, string name)
        {
            if (oldValue != newValue)
            {
                rect.Fill = newValue ? AlarmBrush : OkBrush;
                rect.ToolTip = newValue ? $"{name}: ON" : $"{name}: OFF";
            }
        }

        private void UpdateAllIO(IOState state)
        {
            rectClamp1State.Fill = state.OutputClamp1 ? AlarmBrush : OkBrush;
            rectClamp2State.Fill = state.OutputClamp2 ? AlarmBrush : OkBrush;
            rectBlockState.Fill = state.OutputBlock ? AlarmBrush : OkBrush;
            rectMotorState.Fill = state.OutputMotor ? AlarmBrush : OkBrush;
            rectRedLightState.Fill = state.OutputRedLight ? AlarmBrush : OkBrush;
            rectGreenLightState.Fill = state.OutputGreenLight ? AlarmBrush : OkBrush;
            rectYellowLightState.Fill = state.OutputYellowLight ? AlarmBrush : OkBrush;
            rectBuzzerState.Fill = state.OutputBuzzer ? AlarmBrush : OkBrush;
            rectCamera3DTriggerState.Fill = state.OutputCamera3DTrigger ? AlarmBrush : OkBrush;

            rectWaitSensor.Fill = state.InputWait ? AlarmBrush : OkBrush;
            rectWorkSensor.Fill = state.InputWork ? AlarmBrush : OkBrush;
            rectOutputSensor.Fill = state.InputOutput ? AlarmBrush : OkBrush;
            rectLiftUpSensor.Fill = state.InputLiftUp ? AlarmBrush : OkBrush;
            rectLiftDownSensor.Fill = state.InputLiftDown ? AlarmBrush : OkBrush;
            rectAirPressureSensor.Fill = state.InputAirPressure ? AlarmBrush : OkBrush;
            rectEmergencySensor.Fill = state.InputEmergency ? AlarmBrush : OkBrush;
            rectSafetyLightSensor.Fill = state.InputSafetyLight ? AlarmBrush : OkBrush;
            rectDoorSwitchSensor.Fill = state.InputDoorSwitch ? AlarmBrush : OkBrush;

            rectOrgX.Fill = state.OrgX ? AlarmBrush : OkBrush;
            rectOrgY.Fill = state.OrgY ? AlarmBrush : OkBrush;
            rectOrgZ.Fill = state.OrgZ ? AlarmBrush : OkBrush;
            rectOrgH.Fill = state.OrgH ? AlarmBrush : OkBrush;

            rectLimitXPos.Fill = state.LimitXPos ? AlarmBrush : OkBrush;
            rectLimitXNeg.Fill = state.LimitXNeg ? AlarmBrush : OkBrush;
            rectLimitYPos.Fill = state.LimitYPos ? AlarmBrush : OkBrush;
            rectLimitYNeg.Fill = state.LimitYNeg ? AlarmBrush : OkBrush;
            rectLimitZPos.Fill = state.LimitZPos ? AlarmBrush : OkBrush;
            rectLimitZNeg.Fill = state.LimitZNeg ? AlarmBrush : OkBrush;
            rectLimitHPos.Fill = state.LimitHPos ? AlarmBrush : OkBrush;
            rectLimitHNeg.Fill = state.LimitHNeg ? AlarmBrush : OkBrush;

            rectAlarmX.Fill = state.AlarmX ? AlarmBrush : OkBrush;
            rectAlarmY.Fill = state.AlarmY ? AlarmBrush : OkBrush;
            rectAlarmZ.Fill = state.AlarmZ ? AlarmBrush : OkBrush;
            rectAlarmH.Fill = state.AlarmH ? AlarmBrush : OkBrush;

            rectAxisXDone.Fill = state.AxisXDone ? AlarmBrush : OkBrush;
            rectAxisYDone.Fill = state.AxisYDone ? AlarmBrush : OkBrush;
            rectAxisZDone.Fill = state.AxisZDone ? AlarmBrush : OkBrush;
            rectAxisHDone.Fill = state.AxisHDone ? AlarmBrush : OkBrush;
        }
        private void LoadPortList()
        {
            var ports = new[] { "Demo" };
            cmbPort.Items.Clear();
            foreach (var port in ports)
                cmbPort.Items.Add(port);

            if (cmbPort.Items.Count > 0)
            {

                string preferred = SysParam.Instance.Data.SelectedChannel;
                if (!string.IsNullOrEmpty(preferred) && cmbPort.Items.Contains(preferred))
                {
                    cmbPort.SelectedItem = preferred;
                }
                else
                {
                    cmbPort.SelectedIndex = 0;
                }

                if (_motionIO.IsConnected && !string.IsNullOrEmpty(_motionIO.PortName))
                {
                    cmbPort.Text = _motionIO.PortName;
                }
            }
            else
            {
                cmbPort.Items.Add(Loc.T("S.IO.NoLink"));
            }

            if (_motionIO.IsConnected && _motionIO.SpeedFactor > 0)
            {
                cmbFactor.Text = _motionIO.SpeedFactor.ToString();
            }
        }

        private void OnConnectionStateChanged(bool connected)
        {

            if (Dispatcher.HasShutdownStarted) return;
            UpdateUIByConnectionState();
        }

        private void OnErrorOccurred(string error)
        {
            if (Dispatcher.HasShutdownStarted) return;
            Dispatcher.InvokeAsync(() =>
            {
                txtStatus.Text = Loc.F("S.IO.ErrorLabel", error);
            });
        }

        private void EnableControls(bool e)
        {
            btnXAdd.IsEnabled = e; btnXDel.IsEnabled = e; btnYAdd.IsEnabled = e; btnYDel.IsEnabled = e;
            btnCamAdd.IsEnabled = e; btnCamDel.IsEnabled = e; btnLineAdd.IsEnabled = e; btnLineDel.IsEnabled = e;
            btnHome.IsEnabled = e; btnStop.IsEnabled = e; btnReset.IsEnabled = e; btnRestart.IsEnabled = e;
            btnHomeX.IsEnabled = e; btnHomeY.IsEnabled = e; btnHomeZ.IsEnabled = e; btnHomeH.IsEnabled = e;
            btnClamp1.IsEnabled = e; btnClamp2.IsEnabled = e; btnBlock.IsEnabled = e;
            btnMotor.IsEnabled = e; btnBuzzer.IsEnabled = e;
            btnRedLight.IsEnabled = e; btnGreenLight.IsEnabled = e; btnYellowLight.IsEnabled = e;
            btnCamera3DTrigger.IsEnabled = e;
            AxisSpeedSD.IsEnabled = e; txAxisSpeed.IsEnabled = e;
            UpdateConveyorSpeedControlsState();

            if (e) UpdateHButtonsState();
        }

        private async void BtnConnect_Click(object sender, RoutedEventArgs e)
        {
            if (!btnConnect.IsEnabled) return;
            btnConnect.IsEnabled = false;
            try
            {
                if (_motionIO.IsConnected)
                {
                    await _motionIO.DisconnectAsync();
                    txtStatus.Text = Loc.T("S.IO.LinkClosed");
                }
                else
                {
                    if (cmbPort.SelectedItem == null || cmbPort.SelectedItem.ToString() == Loc.T("S.IO.NoLink"))
                    {
                        MessageBox.Show(Loc.T("S.M.InvalidLink"), Loc.T("S.Msg.Tip"), MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    int factor = int.TryParse(cmbFactor.Text, out int parsedFactor) ? parsedFactor : SysParam.Instance.Data.SelectedSpeedFactor;
                    bool success = await _motionIO.ConnectAsync(cmbPort.SelectedItem.ToString(), factor);
                    if (!success)
                    {
                        MessageBox.Show(Loc.T("S.M.LinkConnectFailed"), Loc.T("S.Msg.Error"), MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                    else
                    {
                        string selectedPort = cmbPort.SelectedItem.ToString();
                        txtStatus.Text = Loc.F("S.IO.Connected", selectedPort);
                        if (SysParam.Instance.Data.SelectedChannel != selectedPort ||
                            SysParam.Instance.Data.SelectedSpeedFactor != factor)
                        {
                            SysParam.Instance.Data.SelectedChannel = selectedPort;
                            SysParam.Instance.Data.SelectedSpeedFactor = factor;
                            
                        }
                    }
                }
            }
            finally
            {
                btnConnect.IsEnabled = true;
                UpdateUIByConnectionState();
            }
        }
        private async Task ToggleAsync(OutSignal signal)
        {
            if (!_motionIO.IsConnected) return;
            try
            {
                bool target = !_motionIO.ReadOutput(signal);
                await _motionIO.SetIO(signal, target);
            }
            catch (Exception ex)
            {
                Log.Error($"[IO] {signal} 切换失败: {ex.Message}");
                txtStatus.Text = ex.Message;
            }
        }

        private async void BtnClamp1_Click(object sender, RoutedEventArgs e) => await ToggleAsync(OutSignal.Clamp1);
        private async void BtnClamp2_Click(object sender, RoutedEventArgs e) => await ToggleAsync(OutSignal.Clamp2);
        private async void BtnBlock_Click(object sender, RoutedEventArgs e) => await ToggleAsync(OutSignal.Block);
        private async void BtnMotor_Click(object sender, RoutedEventArgs e) => await ToggleAsync(OutSignal.Motor);
        private async void BtnBuzzer_Click(object sender, RoutedEventArgs e) => await ToggleAsync(OutSignal.Buzzer);
        private async void BtnRedLight_Click(object sender, RoutedEventArgs e) => await ToggleAsync(OutSignal.RedLight);
        private async void BtnGreenLight_Click(object sender, RoutedEventArgs e) => await ToggleAsync(OutSignal.GreenLight);
        private async void BtnYellowLight_Click(object sender, RoutedEventArgs e) => await ToggleAsync(OutSignal.YellowLight);
        private async void BtnCamera3DTrigger_Click(object sender, RoutedEventArgs e) => await ToggleAsync(OutSignal.Camera3DTrigger);

        private bool _isSyncingSpeed = false;

        private async void AxisSpeedSD_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isSyncingSpeed) return;
            if (_motionIO == null || !_motionIO.IsConnected) return;

            double pct = Math.Round(e.NewValue);
            double mmPerSec = pct / 100.0 * _motionIO.GetMaxSpeed("X");
            try { await _motionIO.SetSpeedJog(mmPerSec); }
            catch (Exception ex) { txtStatus.Text = ex.Message; }
        }

        private bool _isSyncingConveyorSpeed = false;
        private CancellationTokenSource _conveyorSpeedCts;

        private void UpdateConveyorSpeedControlsState(bool? motorRunningOverride = null)
        {
            bool connected = _motionIO != null && _motionIO.IsConnected;
            bool motorRunning = motorRunningOverride ?? (_lastState?.OutputMotor ?? false);
            bool canEdit = connected && !motorRunning;
            ConveyorSpeedSD.IsEnabled = canEdit;
            txConveyorSpeed.IsEnabled = canEdit;
        }

        private async void ConveyorSpeedSD_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isSyncingConveyorSpeed || !IsLoaded) return;
            if (_motionIO == null || !_motionIO.IsConnected) return;

            double pct = Math.Max(1, Math.Min(100, Math.Round(e.NewValue)));
            _conveyorSpeedCts?.Cancel();
            _conveyorSpeedCts?.Dispose();
            var cts = new CancellationTokenSource();
            _conveyorSpeedCts = cts;

            try
            {

                await Task.Delay(250, cts.Token);
                if (cts.IsCancellationRequested || _motionIO == null || !_motionIO.IsConnected) return;
                if (_motionIO.ReadOutput(OutSignal.Motor))
                {
                    txtStatus.Text = Loc.T("S.IO.ConveyorSpeedMotorRunning");
                    UpdateConveyorSpeedControlsState(true);
                    return;
                }
                await _motionIO.SetConveyorSpeedPercentAsync(pct, cts.Token);
                if (SysParam.Instance?.Data != null)
                {
                    SysParam.Instance.Data.ConveyorSpeedPercent = pct;
                    
                }
                txtStatus.Text = Loc.F("S.IO.ConveyorSpeedApplied", pct);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                txtStatus.Text = ex.Message;
            }
        }

        private async Task SyncConveyorSpeedFromController(bool silent)
        {
            if (_motionIO == null || !_motionIO.IsConnected) return;
            try
            {
                double pct = await _motionIO.GetConveyorSpeedPercentAsync();
                _isSyncingConveyorSpeed = true;
                ConveyorSpeedSD.Value = Math.Max(1, Math.Min(100, Math.Round(pct)));
                _isSyncingConveyorSpeed = false;
                if (!silent) txtStatus.Text = Loc.F("S.IO.ConveyorSpeedRead", ConveyorSpeedSD.Value);
            }
            catch (Exception ex)
            {
                _isSyncingConveyorSpeed = false;
                if (!silent) txtStatus.Text = ex.Message;
            }
        }

        private string activeJog;

        private async Task StartJogAsync(string axis, bool positive)
        {
            if (ManualMoveBlocked() || activeJog != null) return;
            activeJog = axis;
            try { await _motionIO.JogAsync(axis, positive); }
            catch (Exception ex) { activeJog = null; txtStatus.Text = ex.Message; }
        }

        private async Task StopJogAsync(string axis)
        {
            if (activeJog != axis) return;
            activeJog = null;
            try { await _motionIO.StopAsync(axis); GetPosAndDisplay(); }
            catch (Exception ex) { txtStatus.Text = ex.Message; }
        }

        private bool ManualMoveBlocked()
        {
            if (DeviceMonitor.Instance.State == DeviceState.Alarm)
            {
                txtStatus.Text = Loc.T("S.IO.AlarmNoMove");
                return true;
            }
            return false;
        }

        private async void BtnXAdd_PreviewMouseDown(object s, MouseButtonEventArgs e) { await StartJogAsync("X", false); }
        private async void BtnXAdd_PreviewMouseUp(object s, MouseButtonEventArgs e) { await StopJogAsync("X"); }
        private async void BtnXDel_PreviewMouseDown(object s, MouseButtonEventArgs e) { await StartJogAsync("X", true); }
        private async void BtnXDel_PreviewMouseUp(object s, MouseButtonEventArgs e) { await StopJogAsync("X"); }

        private async void BtnYAdd_PreviewMouseDown(object s, MouseButtonEventArgs e) { await StartJogAsync("Y", true); }
        private async void BtnYAdd_PreviewMouseUp(object s, MouseButtonEventArgs e) { await StopJogAsync("Y"); }
        private async void BtnYDel_PreviewMouseDown(object s, MouseButtonEventArgs e) { await StartJogAsync("Y", false); }
        private async void BtnYDel_PreviewMouseUp(object s, MouseButtonEventArgs e) { await StopJogAsync("Y"); }

        private async void BtnCamAdd_PreviewMouseDown(object s, MouseButtonEventArgs e) { await StartJogAsync("Z", false); }
        private async void BtnCamAdd_PreviewMouseUp(object s, MouseButtonEventArgs e) { await StopJogAsync("Z"); }
        private async void BtnCamDel_PreviewMouseDown(object s, MouseButtonEventArgs e) { await StartJogAsync("Z", true); }
        private async void BtnCamDel_PreviewMouseUp(object s, MouseButtonEventArgs e) { await StopJogAsync("Z"); }

        private async void BtnLineAdd_PreviewMouseDown(object s, MouseButtonEventArgs e) { await StartJogAsync("H", false); }
        private async void BtnLineAdd_PreviewMouseUp(object s, MouseButtonEventArgs e) { await StopJogAsync("H"); }
        private async void BtnLineDel_PreviewMouseDown(object s, MouseButtonEventArgs e) { await StartJogAsync("H", true); }
        private async void BtnLineDel_PreviewMouseUp(object s, MouseButtonEventArgs e) { await StopJogAsync("H"); }

        private void GetPosAndDisplay() => UpdatePositionAndMotion(_motionIO.LastStateSnapshot);

        private async void BtnHome_Click(object s, RoutedEventArgs e)
        {
            if (!_motionIO.IsConnected) return;

            if (_motionIO.ReadInput(InputSignal.WaitSensor) ||
                _motionIO.ReadInput(InputSignal.OutputSensor))
            {
                MessageBox.Show(Loc.T("S.M.ConveyorHasBoard"), Loc.T("S.Msg.Tip"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            btnHome.IsEnabled = false;

            try { await _motionIO.Home("XYZH"); }
            catch (Exception ex) { txtStatus.Text = ex.Message; }
            finally { btnHome.IsEnabled = true; }
            GetPosAndDisplay();
        }

        private async void BtnRestart_Click(object s, RoutedEventArgs e)
        {
            if (!btnRestart.IsEnabled) return;
            btnRestart.IsEnabled = false;
            txtStatus.Text = Loc.T("S.IO.Rebooting");
            try
            {
                bool ok = await _motionIO.RestartAsync();
                txtStatus.Text = ok ? Loc.T("S.IO.RebootOk") : Loc.T("S.IO.RebootFail");
            }
            catch (Exception ex)
            {
                txtStatus.Text = Loc.F("S.IO.RebootError", ex.Message);
            }
            finally
            {
                btnRestart.IsEnabled = true;
            }
        }
        private async void BtnReset_Click(object s, RoutedEventArgs e)
        {
            if (!_motionIO.IsConnected) return;
            btnReset.IsEnabled = false;
            txtStatus.Text = Loc.T("S.IO.Resetting");

            try
            {
                await _motionIO.EStopAsync();
                var io = _motionIO.ReadIO() ?? throw new InvalidOperationException(Loc.T("S.IO.Expired"));
                if (io.AlarmX) await _motionIO.ResetDriveAlarmAsync("X");
                if (io.AlarmY) await _motionIO.ResetDriveAlarmAsync("Y");
                if (io.AlarmZ) await _motionIO.ResetDriveAlarmAsync("Z");
                if (io.AlarmH) await _motionIO.ResetDriveAlarmAsync("H");
                await _motionIO.ClearAllFaultsAsync();
                DeviceMonitor.Instance.ResetAlarm();
                await _motionIO.ResetIO();

                var mainModel = Application.Current.MainWindow?.DataContext as MainViewModel;
                mainModel?.Stop();

                double standbyX = SysParam.Instance.Data.StandbyX;
                double standbyY = SysParam.Instance.Data.StandbyY;
                await _motionIO.MoveToAndWaitOK(standbyX, standbyY);

                txtStatus.Text = Loc.T("S.IO.ResetDone");
                GetPosAndDisplay();
            }
            catch (Exception ex)
            {
                txtStatus.Text = Loc.F("S.IO.ResetError", ex.Message);
            }
            finally
            {
                btnReset.IsEnabled = true;
            }
        }

        private async void BtnHomeX_Click(object sender, RoutedEventArgs e)
        {
            if (!_motionIO.IsConnected) return;
            btnHomeX.IsEnabled = false;
            txtStatus.Text = Loc.T("S.IO.XHoming");
            try
            {
                await _motionIO.Home("X", 5000);
                txtStatus.Text = Loc.T("S.IO.XHomed");
            }
            catch (Exception ex) { txtStatus.Text = ex.Message; }
            finally { btnHomeX.IsEnabled = true; }
            GetPosAndDisplay();
        }

        private async void BtnHomeY_Click(object sender, RoutedEventArgs e)
        {
            if (!_motionIO.IsConnected) return;
            btnHomeY.IsEnabled = false;
            txtStatus.Text = Loc.T("S.IO.YHoming");
            try
            {
                await _motionIO.Home("Y", 5000);
                txtStatus.Text = Loc.T("S.IO.YHomed");
            }
            catch (Exception ex) { txtStatus.Text = ex.Message; }
            finally { btnHomeY.IsEnabled = true; }
            GetPosAndDisplay();
        }

        private async void BtnHomeZ_Click(object sender, RoutedEventArgs e)
        {
            if (!_motionIO.IsConnected) return;
            btnHomeZ.IsEnabled = false;
            txtStatus.Text = Loc.T("S.IO.ZHoming");
            try
            {
                await _motionIO.Home("Z", 5000);
                txtStatus.Text = Loc.T("S.IO.ZHomed");
            }
            catch (Exception ex) { txtStatus.Text = ex.Message; }
            finally { btnHomeZ.IsEnabled = true; }
            GetPosAndDisplay();
        }

        private async void BtnHomeH_Click(object sender, RoutedEventArgs e)
        {
            if (!_motionIO.IsConnected) return;

            if (_motionIO.ReadInput(InputSignal.WaitSensor) ||
                _motionIO.ReadInput(InputSignal.OutputSensor))
            {
                MessageBox.Show(Loc.T("S.M.ConveyorHasBoard"), Loc.T("S.Msg.Tip"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            btnHomeH.IsEnabled = false;
            try
            {
                txtStatus.Text = Loc.T("S.IO.HHoming");
                bool ok = await _motionIO.Home("H", (int)SysParam.Instance.Data.AxisHomeTimeout);
                txtStatus.Text = ok ? Loc.T("S.IO.HHomed") : Loc.T("S.IO.HHomeTimeout");
            }
            catch (Exception ex)
            {
                txtStatus.Text = Loc.F("S.IO.HHomeError", ex.Message);
            }
            finally
            {
                btnHomeH.IsEnabled = true;
                GetPosAndDisplay();
            }
        }

        private async void BtnStop_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await _motionIO.EStopAsync();
            }
            catch (Exception ex)
            {
                Log.Error($"[IO] 停止失败: {ex.Message}");
                txtStatus.Text = ex.Message;
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            if (activeJog != null) _ = StopJogAsync(activeJog);
            base.OnClosed(e);
        }

    }
}