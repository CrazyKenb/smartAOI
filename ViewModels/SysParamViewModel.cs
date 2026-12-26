using SmartAOI.Core.Mock;
using SmartAOI.Core;
using SmartAOI.Core.Controls;
using SmartAOI.Core.Utility;
using SmartAOI.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;

using System.Linq;
using System.Reflection;
using System.Windows.Media;

using SmartAOI.Core.Localization;
namespace SmartAOI.ViewModels
{
    public class SysParamViewModel : NotificationObject
    {
        private SysParam _sysParam;
        private Dictionary<string, object> _originalValues;

        private string _linkStatusText = Loc.T("S.SysParam.Disconnected");
        private Brush _linkStatusColor = Brushes.Gray;
        private string _linkButtonText = Loc.T("S.IO.Connect");
        private Brush _linkButtonColor = (Brush)new BrushConverter().ConvertFrom("#FF2D6A4F");

        private string _lightStatusText = Loc.T("S.SysParam.Disconnected");
        private Brush _lightStatusColor = Brushes.Gray;
        private string _lightButtonText = Loc.T("S.IO.Connect");
        private Brush _lightButtonColor = (Brush)new BrushConverter().ConvertFrom("#FF2D6A4F");

        private bool _isLinkControlsEnabled = true;

        private bool _isLightControlsEnabled = true;

        private ObservableCollection<string> _channels;
        private ObservableCollection<int> _factors;

        private ObservableCollection<int> _batchDecodeParallelismOptions;
        public ObservableCollection<int> BatchDecodeParallelismOptions
        {
            get => _batchDecodeParallelismOptions;
            set => SetProperty(ref _batchDecodeParallelismOptions, value);
        }

        public sealed class TileQualityOption
        {
            public int Divisor { get; set; }
            public double PixelsPerMm { get; set; }
            public string DisplayText { get; set; }
            public override string ToString() => DisplayText;
        }

        private ObservableCollection<TileQualityOption> _tileQualityOptions;
        public ObservableCollection<TileQualityOption> TileQualityOptions
        {
            get => _tileQualityOptions;
            set => SetProperty(ref _tileQualityOptions, value);
        }

        private TileQualityOption _selectedTileQuality;
        public TileQualityOption SelectedTileQuality
        {
            get => _selectedTileQuality;
            set
            {
                if (SetProperty(ref _selectedTileQuality, value) && value != null && value.PixelsPerMm > 0)
                {
                    if (Math.Abs(_tilePixelsPerMm - value.PixelsPerMm) > 1e-6)
                    {
                        _tilePixelsPerMm = value.PixelsPerMm;
                        RaisePropertyChanged(nameof(TilePixelsPerMm));
                    }
                }
            }
        }

        private readonly VisionParam _visionParam = VisionParam.Instance;

        public bool CircleOverrideEnable
        {
            get => _visionParam.Data.CircleOverrideEnable;
            set
            {
                if (_visionParam.Data.CircleOverrideEnable == value) return;
                _visionParam.Data.CircleOverrideEnable = value;
                RaisePropertyChanged();
            }
        }

        public int CircleEdgeThresh
        {
            get => _visionParam.Data.CircleEdgeThresh;
            set
            {
                int v = Clamp(value, 0, 255);
                if (_visionParam.Data.CircleEdgeThresh == v) return;
                _visionParam.Data.CircleEdgeThresh = v;
                RaisePropertyChanged();
            }
        }

        public int CircleEdgePolarityIndex
        {
            get => Clamp(_visionParam.Data.CircleEdgePolarity - 1, 0, 2);
            set
            {
                int v = Clamp(value, 0, 2) + 1;
                if (_visionParam.Data.CircleEdgePolarity == v) return;
                _visionParam.Data.CircleEdgePolarity = v;
                RaisePropertyChanged();
            }
        }

        public int CircleEdgeWidth
        {
            get => _visionParam.Data.CircleEdgeWidth;
            set
            {
                int v = Clamp(value, 1, 50);
                if (_visionParam.Data.CircleEdgeWidth == v) return;
                _visionParam.Data.CircleEdgeWidth = v;
                RaisePropertyChanged();
            }
        }

        public int CircleProLength
        {
            get => _visionParam.Data.CircleProLength;
            set
            {
                int v = Clamp(value, 1, 500);
                if (_visionParam.Data.CircleProLength == v) return;
                _visionParam.Data.CircleProLength = v;
                RaisePropertyChanged();
            }
        }

        public int CircleRadNum
        {
            get => _visionParam.Data.CircleRadNum;
            set
            {
                int v = Clamp(value, 1, 1000);
                if (_visionParam.Data.CircleRadNum == v) return;
                _visionParam.Data.CircleRadNum = v;
                RaisePropertyChanged();
            }
        }

        public int CircleFitFunIndex
        {
            get => Clamp(_visionParam.Data.CircleFitFun - 1, 0, 2);
            set
            {
                int v = Clamp(value, 0, 2) + 1;
                if (_visionParam.Data.CircleFitFun == v) return;
                _visionParam.Data.CircleFitFun = v;
                RaisePropertyChanged();
            }
        }

        public int CircleRejectDist
        {
            get => _visionParam.Data.CircleRejectDist;
            set
            {
                int v = Clamp(value, 1, 1000);
                if (_visionParam.Data.CircleRejectDist == v) return;
                _visionParam.Data.CircleRejectDist = v;
                RaisePropertyChanged();
            }
        }

        public int CircleRejectNum
        {
            get => _visionParam.Data.CircleRejectNum;
            set
            {
                int v = Clamp(value, 0, 997);
                if (_visionParam.Data.CircleRejectNum == v) return;
                _visionParam.Data.CircleRejectNum = v;
                RaisePropertyChanged();
            }
        }

        private static int Clamp(int v, int min, int max) => v < min ? min : (v > max ? max : v);

        public ObservableCollection<string> LanguageOptions { get; } =
            new ObservableCollection<string> { Loc.T("S.Lang.zh-CN"), Loc.T("S.Lang.en-US") };

        public string SelectedLanguage
        {

            get => Loc.Current == Loc.EnUS ? Loc.T("S.Lang.en-US") : Loc.T("S.Lang.zh-CN");
            set
            {
                string code = string.Equals(value, Loc.T("S.Lang.en-US"), StringComparison.OrdinalIgnoreCase)
                    ? Loc.EnUS
                    : Loc.ZhCN;
                if (string.Equals(code, Loc.Current, StringComparison.OrdinalIgnoreCase)) return;
                if (Loc.Apply(code))
                    SysParam.Instance.Language = code;
                RaisePropertyChanged();
            }
        }

        public ObservableCollection<string> Themes { get; set; } = new ObservableCollection<string> { "深色", "亮色" };

        public SysParamViewModel()
        {
            _sysParam = SysParam.Instance;
            LoadChannels();
            LoadSpeedFactors();
            LoadBatchDecodeParallelismOptions();
            LoadTileQualityOptions();
            LoadData();
            SyncSelectedTileQualityFromPixelsPerMm();
            SaveOriginalValues();
        }

        public string LinkStatusText { get => _linkStatusText; set => SetProperty(ref _linkStatusText, value); }
        public Brush LinkTextColor { get => _linkStatusColor; set => SetProperty(ref _linkStatusColor, value); }
        public string LinkButtonText { get => _linkButtonText; set => SetProperty(ref _linkButtonText, value); }
        public Brush LinkButtonColor { get => _linkButtonColor; set => SetProperty(ref _linkButtonColor, value); }

        public string LightStatusText { get => _lightStatusText; set => SetProperty(ref _lightStatusText, value); }
        public Brush LightTextColor { get => _lightStatusColor; set => SetProperty(ref _lightStatusColor, value); }
        public string LightButtonText { get => _lightButtonText; set => SetProperty(ref _lightButtonText, value); }
        public Brush LightButtonColor { get => _lightButtonColor; set => SetProperty(ref _lightButtonColor, value); }

        public bool IsLinkControlsEnabled { get => _isLinkControlsEnabled; set => SetProperty(ref _isLinkControlsEnabled, value); }
        public bool IsLightControlsEnabled { get => _isLightControlsEnabled; set => SetProperty(ref _isLightControlsEnabled, value); }

        public ObservableCollection<string> Channels { get => _channels; set => SetProperty(ref _channels, value); }
        public ObservableCollection<int> SpeedFactors { get => _factors; set => SetProperty(ref _factors, value); }

        [SysParam] public double RightBottomX { get; set; }
        [SysParam] public double RightBottomY { get; set; }

        [SysParam] public string SelectedChannel { get; set; }
        [SysParam] public int SelectedSpeedFactor { get; set; }
        [SysParam] public string LightSourceChannel { get; set; }
        [SysParam] public int LightSourceSpeedFactor { get; set; }
        [SysParam] public int LightSourceChannelCount { get; set; }

        [SysParam] public double Scan3DSpeed { get; set; }
        [SysParam] public double HAxisMaxPosition { get; set; }

        [SysParam] public double Camera3DOffsetX { get; set; }
        [SysParam] public double Camera3DOffsetY { get; set; }

        [SysParam] public int DepthMapWidthPx { get; set; }

        [SysParam] public int DepthMapHeightPx { get; set; }

        [SysParam] public double Scan3DStroke { get; set; }
        [SysParam] public double EffAreaLeftShrink { get; set; }
        [SysParam] public double EffAreaRightShrink { get; set; }
        [SysParam] public double EffAreaTopShrink { get; set; }
        [SysParam] public double EffAreaBottomShrink { get; set; }

        [SysParam] public double CameraExposureTime { get; set; }
        [SysParam] public double SetFlowSavePathDelay { get; set; }
        [SysParam] public double PositionSnapshotDelay { get; set; }
        [SysParam] public double MaterialDischargeBlockDelay { get; set; }
        [SysParam] public double MaterialDischargeTimeout { get; set; }
        [SysParam] public int CameraResolutionW { get; set; }
        [SysParam] public int CameraResolutionH { get; set; }

        private int _batchDecodeMaxParallelism = SysParamData.MinBatchDecodeMaxParallelism;
        [SysParam]
        public int BatchDecodeMaxParallelism
        {
            get => _batchDecodeMaxParallelism;
            set => SetProperty(ref _batchDecodeMaxParallelism,
                               SysParamData.ClampBatchDecodeMaxParallelism(value));
        }
        private double _tilePixelsPerMm;

        [SysParam]
        public double TilePixelsPerMm
        {
            get => _tilePixelsPerMm;
            set
            {
                if (SetProperty(ref _tilePixelsPerMm, value))
                    SyncSelectedTileQualityFromPixelsPerMm();
            }
        }
        private double _cameraPixelEquivalent;
        [SysParam]
        public double CameraPixelEquivalent
        {
            get => _cameraPixelEquivalent;
            set
            {
                if (SetProperty(ref _cameraPixelEquivalent, value))
                    RaisePropertyChanged(nameof(CameraPixelEquivalentUm));
            }
        }

        public double CameraPixelEquivalentUm
        {
            get => CameraPixelEquivalent > 0 ? Math.Round(CameraPixelEquivalent * 1000.0, 4) : 0;
            set
            {
                if (value > 0)
                    CameraPixelEquivalent = Math.Round(value / 1000.0, 12);
                RaisePropertyChanged();
            }
        }

        private double _cameraPixelEquivalentY;
        [SysParam]
        public double CameraPixelEquivalentY
        {
            get => _cameraPixelEquivalentY;
            set
            {
                if (SetProperty(ref _cameraPixelEquivalentY, value))
                    RaisePropertyChanged(nameof(CameraPixelEquivalentYUm));
            }
        }

        public double CameraPixelEquivalentYUm
        {
            get
            {
                double v = CameraPixelEquivalentY > 0 ? CameraPixelEquivalentY : CameraPixelEquivalent;
                return v > 0 ? Math.Round(v * 1000.0, 4) : 0;
            }
            set
            {
                if (value > 0)
                    CameraPixelEquivalentY = Math.Round(value / 1000.0, 12);
                RaisePropertyChanged();
            }
        }

        [SysParam] public double PixelEquivalent3DX { get; set; }
        [SysParam] public double PixelEquivalent3DY { get; set; }
        [SysParam] public double Blob3DOffsetX { get; set; }
        [SysParam] public double Blob3DOffsetY { get; set; }

        [SysParam] public double DefaultBoardFocus { get; set; }
        [SysParam] public double DefaultLowerLight { get; set; }
        [SysParam] public double DefaultUpperLight { get; set; }
        [SysParam] public double DefaultLightCh3 { get; set; }
        [SysParam] public double DefaultLightCh4 { get; set; }
        [SysParam] public double DefaultPinFocus { get; set; }

        [SysParam] public double MaxOverlap { get; set; }

        private int _boardRescanMaxRetry = 2;
        [SysParam]
        public int BoardRescanMaxRetry
        {
            get => _boardRescanMaxRetry;
            set => SetProperty(ref _boardRescanMaxRetry,
                               SysParamData.ClampBoardRescanMaxRetry(value));
        }
        [SysParam] public double GrabOffsetX { get; set; }
        [SysParam] public double GrabOffsetY { get; set; }
        [SysParam] public bool ShowMachineAxes { get; set; }
        [SysParam] public bool EnableScanner { get; set; }
        [SysParam] public bool EnableMark { get; set; }
        [SysParam] public bool EnableAlarm { get; set; }
        [SysParam] public bool EnableSafetyDoorAlarm { get; set; }
        [SysParam] public bool EnableLightCurtainAlarm { get; set; }
        [SysParam] public double StandbyX { get; set; }
        [SysParam] public double StandbyY { get; set; }
        [SysParam] public double StandbyZ { get; set; }
        [SysParam] public double IoPollInterval { get; set; }
        [SysParam] public int PrecisionRepeatCount { get; set; }
        [SysParam] public double MoveToCenterTimeout { get; set; }
        [SysParam] public double MoveToScanStartTimeout { get; set; }
        [SysParam] public double AdjustRailWidthTimeout { get; set; }
        [SysParam] public double GrabTimeout { get; set; }
        [SysParam] public double Wait3DResultTimeout { get; set; }
        [SysParam] public double Scan3DTimeout { get; set; }
        [SysParam] public double Scan3DRetryTimeout { get; set; }

        [SysParam] public double Camera3DTriggerTimeout { get; set; }
        [SysParam] public double MoveZTimeout { get; set; }
        [SysParam] public double AxisHomeTimeout { get; set; }
        [SysParam] public double WaitForFlowSaveTimeout { get; set; }
        [SysParam] public double ConveyorToEntryTimeout { get; set; }
        [SysParam] public double ConveyorBoardStableMs { get; set; }
        [SysParam] public double ConveyorToBoardDelayMs { get; set; }
        [SysParam] public double ConveyorWaitBoardTimeout { get; set; }
        [SysParam] public double ConveyorToExitTimeout { get; set; }
        [SysParam] public double ContinuousOutletClearTimeout { get; set; }
        [SysParam] public double ContinuousEntryWaitTimeout { get; set; }

        private double _conveyorSpeedPercent = 100;
        [SysParam]
        public double ConveyorSpeedPercent
        {
            get => _conveyorSpeedPercent;
            set
            {
                double clamped = double.IsNaN(value) ? 100 : Math.Max(1, Math.Min(100, Math.Round(value)));
                if (Math.Abs(_conveyorSpeedPercent - clamped) < 1e-6) return;
                _conveyorSpeedPercent = clamped;
                RaisePropertyChanged(nameof(ConveyorSpeedPercent));
            }
        }

        public void UpdateLinkTextAndButton(bool isConnected)
        {
            LinkStatusText = isConnected ? Loc.T("S.SysParam.Connected") : Loc.T("S.SysParam.Disconnected");
            LinkTextColor = isConnected ? Brushes.Green : Brushes.Red;
            LinkButtonText = isConnected ? Loc.T("S.Common.DisconnectAction") : Loc.T("S.IO.Connect");
            LinkButtonColor = isConnected
                ? (Brush)new BrushConverter().ConvertFrom("#FFE74C3C")
                : (Brush)new BrushConverter().ConvertFrom("#FF2D6A4F");
            IsLinkControlsEnabled = !isConnected;
        }

        public void UpdateLightTextAndButton(bool isConnected)
        {
            LightStatusText = isConnected ? Loc.T("S.SysParam.Connected") : Loc.T("S.SysParam.Disconnected");
            LightTextColor = isConnected ? Brushes.Green : Brushes.Red;
            LightButtonText = isConnected ? Loc.T("S.Common.DisconnectAction") : Loc.T("S.IO.Connect");
            LightButtonColor = isConnected
                ? (Brush)new BrushConverter().ConvertFrom("#FFE74C3C")
                : (Brush)new BrushConverter().ConvertFrom("#FF2D6A4F");
            IsLightControlsEnabled = !isConnected;
        }

        private void LoadChannels()
        {
            var ports = new[] { "Demo" };
            Channels = new ObservableCollection<string>(ports);
            if (Channels.Count == 0)
                Channels.Add(Loc.T("S.IO.NoLink"));
        }

        private void LoadSpeedFactors()
        {
            SpeedFactors = new ObservableCollection<int> { 1, 2, 3 };
        }

        private void LoadBatchDecodeParallelismOptions()
        {
            var items = new ObservableCollection<int>();
            for (int v = SysParamData.MinBatchDecodeMaxParallelism;
                     v <= SysParamData.MaxBatchDecodeMaxParallelism; v++)
            {
                items.Add(v);
            }
            BatchDecodeParallelismOptions = items;
        }

        private void LoadTileQualityOptions()
        {
            double src = FullImageManager.SourcePixelsPerMm;
            var items = new ObservableCollection<TileQualityOption>();
            foreach (int d in TileViewerOptions.TileSampleDivisors)
            {
                double p = TileViewerOptions.PixelsPerMmFor(src, d);
                items.Add(new TileQualityOption
                {
                    Divisor = d,
                    PixelsPerMm = p,
                    DisplayText = FormatTileQualityLabel(d, p)
                });
            }
            TileQualityOptions = items;
        }

        private void SyncSelectedTileQualityFromPixelsPerMm()
        {
            if (TileQualityOptions == null || TileQualityOptions.Count == 0) return;
            double src = FullImageManager.SourcePixelsPerMm;
            double curN = TileViewerOptions.DivisorFor(src, _tilePixelsPerMm);

            TileQualityOption matched = null;
            foreach (var opt in TileQualityOptions)
            {
                if (opt.Divisor > 0 && Math.Abs(curN - opt.Divisor) < 0.02)
                {
                    matched = opt;
                    break;
                }
            }

            if (matched == null && _tilePixelsPerMm > 0)
            {

                matched = TileQualityOptions.FirstOrDefault(o => o.Divisor == 0);
                if (matched == null)
                {
                    matched = new TileQualityOption
                    {
                        Divisor = 0,
                        PixelsPerMm = _tilePixelsPerMm,
                        DisplayText = FormatTileQualityLabel(0, _tilePixelsPerMm)
                    };
                    TileQualityOptions.Add(matched);
                }
                else
                {
                    matched.PixelsPerMm = _tilePixelsPerMm;
                    matched.DisplayText = FormatTileQualityLabel(0, _tilePixelsPerMm);
                }
            }

            if (matched != null && !ReferenceEquals(_selectedTileQuality, matched))
            {
                _selectedTileQuality = matched;
                RaisePropertyChanged(nameof(SelectedTileQuality));
            }
        }

        private static string FormatTileQualityLabel(int divisor, double pixelsPerMm)
        {
            if (divisor > 0) return "1/" + divisor;
            double src = FullImageManager.SourcePixelsPerMm;
            return Loc.F("S.View.CustomQuality", TileViewerOptions.DivisorFor(src, pixelsPerMm), pixelsPerMm);
        }

        public void LoadData()
        {
            var data = _sysParam.Data;
            if (data == null) return;

            foreach (var prop in GetType().GetProperties())
            {
                if (prop.GetCustomAttribute<SysParamAttribute>() == null) continue;
                if (!prop.CanWrite) continue;

                var srcProp = typeof(SysParamData).GetProperty(prop.Name);
                if (srcProp != null && srcProp.CanRead)
                {
                    var value = srcProp.GetValue(data);
                    prop.SetValue(this, value);
                }
            }

        }

        public void Save()
        {
            var data = _sysParam.Data;
            if (data == null) return;

            foreach (var prop in GetType().GetProperties())
            {
                if (prop.GetCustomAttribute<SysParamAttribute>() == null) continue;
                if (!prop.CanRead) continue;

                var dstProp = typeof(SysParamData).GetProperty(prop.Name);
                if (dstProp != null && dstProp.CanWrite)
                {
                    var value = prop.GetValue(this);
                    dstProp.SetValue(data, value);
                }
            }

            SaveOriginalValues();
        }

        private void SaveOriginalValues()
        {
            _originalValues = new Dictionary<string, object>();
            foreach (var prop in GetType().GetProperties())
            {
                if (prop.GetCustomAttribute<SysParamAttribute>() != null && prop.CanRead)
                    _originalValues[prop.Name] = prop.GetValue(this);
            }
        }

        public bool HasChanges()
        {
            foreach (var prop in GetType().GetProperties())
            {
                if (prop.GetCustomAttribute<SysParamAttribute>() == null) continue;
                if (!prop.CanRead) continue;

                var current = prop.GetValue(this);
                _originalValues.TryGetValue(prop.Name, out object original);
                if (!Equals(current, original)) return true;
            }
            return false;
        }

        public void Revert()
        {
            foreach (var prop in GetType().GetProperties())
            {
                if (prop.GetCustomAttribute<SysParamAttribute>() == null) continue;
                if (!prop.CanWrite) continue;

                if (_originalValues.TryGetValue(prop.Name, out object original))
                    prop.SetValue(this, original);
            }
        }

        public void Dispose()
        {
            _originalValues?.Clear();
            _originalValues = null;
        }
    }

    [AttributeUsage(AttributeTargets.Property)]
    public class SysParamAttribute : Attribute { }
}