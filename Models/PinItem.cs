using System.Xml.Serialization;
using SmartAOI.Core.Utility;

namespace SmartAOI.Models
{

    public enum PinInspectStatus
    {
        None = 0,
        Ok = 1,
        Ng = 2
    }

    public class PinItem : NotificationObject
    {
        [Newtonsoft.Json.JsonIgnore]
        public PinResult LastMeasurement { get; set; }

        private int _panelIndex = 1;
        private string _componentId = "";
        private string _componentType = "";
        private string _pinType = "A";
        private int _seqNo = 1;
        private int _subBoardIndex = 1;
        private double _angleDeg;
        private double _boardX;
        private double _boardY;
        private double _roiWmm;
        private double _roiHmm;
        private bool _enabled = true;
        private string _ruleText = "—";
        private int _gridIndex = -1;
        private double _machineX;
        private double _machineY;
        private int _roiId;
        private PinInspectStatus _inspectStatus = PinInspectStatus.None;

        public int PanelIndex
        {
            get => _panelIndex;
            set
            {
                if (SetProperty(ref _panelIndex, System.Math.Max(1, value)))
                {
                    RaisePropertyChanged(nameof(DisplayName));
                    RaisePropertyChanged(nameof(SecondaryMetaText));
                }
            }
        }

        public string ComponentId
        {
            get => _componentId;
            set
            {
                if (SetProperty(ref _componentId, value ?? ""))
                {
                    RaisePropertyChanged(nameof(DisplayName));
                    RaisePropertyChanged(nameof(PrimaryIdText));
                }
            }
        }

        public string ComponentType
        {
            get => _componentType;
            set => SetProperty(ref _componentType, value ?? "");
        }

        public string PinType
        {
            get => _pinType;
            set => SetProperty(ref _pinType, value);
        }

        public int SeqNo
        {
            get => _seqNo;
            set
            {
                if (SetProperty(ref _seqNo, value))
                {
                    RaisePropertyChanged(nameof(DisplayName));
                    RaisePropertyChanged(nameof(PrimaryIdText));
                }
            }
        }

        public int SubBoardIndex
        {
            get => _subBoardIndex;
            set
            {
                if (SetProperty(ref _subBoardIndex, value))
                {
                    RaisePropertyChanged(nameof(DisplayName));
                    RaisePropertyChanged(nameof(PrimaryIdText));
                }
            }
        }

        public double AngleDeg
        {
            get => _angleDeg;
            set
            {
                if (SetProperty(ref _angleDeg, value))
                {
                    RaisePropertyChanged(nameof(DisplayName));
                    RaisePropertyChanged(nameof(SecondaryMetaText));
                }
            }
        }

        public double BoardX
        {
            get => _boardX;
            set
            {
                if (SetProperty(ref _boardX, value))
                {
                    RaisePropertyChanged(nameof(HasRoi));
                    RaisePropertyChanged(nameof(CoordText));
                }
            }
        }

        public double BoardY
        {
            get => _boardY;
            set
            {
                if (SetProperty(ref _boardY, value))
                {
                    RaisePropertyChanged(nameof(HasRoi));
                    RaisePropertyChanged(nameof(CoordText));
                }
            }
        }

        public double RoiWmm
        {
            get => _roiWmm;
            set
            {
                if (SetProperty(ref _roiWmm, value))
                {
                    RaisePropertyChanged(nameof(HasRoi));
                    RaisePropertyChanged(nameof(RoiText));
                }
            }
        }

        public double RoiHmm
        {
            get => _roiHmm;
            set
            {
                if (SetProperty(ref _roiHmm, value))
                {
                    RaisePropertyChanged(nameof(HasRoi));
                    RaisePropertyChanged(nameof(RoiText));
                }
            }
        }

        public int GridIndex
        {
            get => _gridIndex;
            set
            {
                if (SetProperty(ref _gridIndex, value)) RaisePropertyChanged(nameof(GridIndexText));
            }
        }

        [XmlIgnore]
        public string GridIndexText => _gridIndex >= 0 ? _gridIndex.ToString() : "—";

        [XmlIgnore]
        public string RuleText
        {
            get => _ruleText;
            set => SetProperty(ref _ruleText, value);
        }

        public double MachineX
        {
            get => _machineX;
            set
            {
                if (SetProperty(ref _machineX, value)) RaisePropertyChanged(nameof(MachineText));
            }
        }

        public double MachineY
        {
            get => _machineY;
            set
            {
                if (SetProperty(ref _machineY, value)) RaisePropertyChanged(nameof(MachineText));
            }
        }

        public int RoiId
        {
            get => _roiId;
            set
            {
                if (_roiId > 0 && value != _roiId)
                    throw new System.InvalidOperationException("已分配的 RoiId 不可更改。");
                SetProperty(ref _roiId, value);
            }
        }

        public bool Enabled
        {
            get => _enabled;
            set => SetProperty(ref _enabled, value);
        }

        [XmlIgnore]
        public PinInspectStatus InspectStatus
        {
            get => _inspectStatus;
            set
            {
                if (SetProperty(ref _inspectStatus, value))
                    RaisePropertyChanged(nameof(StatusBadgeText));
            }
        }

        [XmlIgnore]
        public string StatusBadgeText => _inspectStatus == PinInspectStatus.Ok ? "OK"
            : _inspectStatus == PinInspectStatus.Ng ? "NG" : "";

        [XmlIgnore]
        public string DisplayName => System.FormattableString.Invariant(
            $"{AngleDeg:0.###############}° #{PanelIndex}  {(string.IsNullOrWhiteSpace(ComponentId) ? SeqNo.ToString() : ComponentId)}@{SubBoardIndex}");

        [XmlIgnore]
        public string PrimaryIdText => System.FormattableString.Invariant(
            $"{(string.IsNullOrWhiteSpace(ComponentId) ? SeqNo.ToString() : ComponentId)}@{SubBoardIndex}");

        [XmlIgnore]
        public string SecondaryMetaText => System.FormattableString.Invariant(
            $"{AngleDeg:0.###############}° #{PanelIndex}");

        [XmlIgnore]
        public bool HasRoi => _roiWmm > 0 && _roiHmm > 0;

        [XmlIgnore]
        public string RoiText => HasRoi
            ? string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:F2} × {1:F2}", _roiWmm, _roiHmm)
            : "—";

        [XmlIgnore]
        public string CoordText => HasRoi
            ? string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:F2}, {1:F2}", _boardX, _boardY)
            : "—";

        [XmlIgnore]
        public string MachineText => HasRoi
            ? string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:F2}, {1:F2}", _machineX, _machineY)
            : "—";

        public PinItem Copy(int newRoiId)
        {
            return new PinItem
            {
                PanelIndex = PanelIndex,
                ComponentId = ComponentId,
                ComponentType = ComponentType,
                PinType = PinType,
                SeqNo = SeqNo,
                SubBoardIndex = SubBoardIndex,
                AngleDeg = AngleDeg,
                BoardX = BoardX,
                BoardY = BoardY,
                RoiWmm = RoiWmm,
                RoiHmm = RoiHmm,
                Enabled = Enabled,
                GridIndex = GridIndex,
                MachineX = MachineX,
                MachineY = MachineY,
                RoiId = newRoiId,
            };
        }
    }

    public class PinGroup : NotificationObject
    {
        private string _pinType = "A";
        private string _ruleText = "—";

        public PinGroup()
        {
            Items = new System.Collections.ObjectModel.ObservableCollection<PinItem>();
        }

        public PinGroup(string pinType) : this()
        {
            _pinType = pinType;
        }

        public string PinType
        {
            get => _pinType;
            set
            {
                if (SetProperty(ref _pinType, value)) RaisePropertyChanged(nameof(DisplayName));
            }
        }

        public System.Collections.ObjectModel.ObservableCollection<PinItem> Items { get; private set; }

        [XmlIgnore]
        public string DisplayName
        {
            get { return string.Concat(_pinType, " 料（", Items.Count, " 位）"); }
        }

        [XmlIgnore]
        public string RuleText
        {
            get { return _ruleText; }
            set { SetProperty(ref _ruleText, value); }
        }

        public void RefreshCount()
        {
            RaisePropertyChanged(nameof(DisplayName));
        }
    }
}
