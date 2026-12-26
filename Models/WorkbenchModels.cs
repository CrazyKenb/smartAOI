using System;
using System.Collections.ObjectModel;
using System.Windows;
using SmartAOI.Core.Utility;

namespace SmartAOI.Models
{

    public enum ComponentFilterMode
    {
        All = 0,
        NgOnly = 1
    }

    public enum WorkbenchNodeKind
    {
        Root = 0,
        Suite2D = 1,
        Suite3D = 2,
        AtomicWindow = 3,

        Suite2DCircleFind = 4,

        Suite3DPlaneRoi = 5,
        Suite2DBlob = 6
    }

    public class FilteredPinGroup : NotificationObject
    {
        private string _displayName = "";
        private string _ruleText = "—";
        private int _totalCount;
        private int _ngCount;

        public FilteredPinGroup(PinGroup source)
        {
            SourceGroup = source;
            Items = new ObservableCollection<PinItem>();
        }

        public PinGroup SourceGroup { get; }

        public string PinType => SourceGroup?.PinType ?? "";

        public ObservableCollection<PinItem> Items { get; }

        public string DisplayName
        {
            get => _displayName;
            set => SetProperty(ref _displayName, value);
        }

        public string RuleText
        {
            get => _ruleText;
            set => SetProperty(ref _ruleText, value);
        }

        public int TotalCount
        {
            get => _totalCount;
            set => SetProperty(ref _totalCount, value);
        }

        public int NgCount
        {
            get => _ngCount;
            set => SetProperty(ref _ngCount, value);
        }
    }

    public class WorkbenchTreeNode : NotificationObject
    {
        private string _title = "";
        private string _subTitle = "";
        private string _tagText = "";
        private PinInspectStatus _status = PinInspectStatus.None;
        private bool _isSelected;
        private bool _hasChildren;
        private bool _isExpanded = true;
        private bool _isFixedLeaf;

        public string Id { get; set; } = "";
        public string ParentId { get; set; } = "";
        public WorkbenchNodeKind Kind { get; set; }
        public int Depth { get; set; }
        public bool IsEnabledItem { get; set; } = true;
        public Thickness IndentMargin { get; set; } = new Thickness(0);

        public bool ShowExpander => !_isFixedLeaf;

        public bool HasChildren
        {
            get => _hasChildren;
            set
            {
                if (SetProperty(ref _hasChildren, value)) RaisePropertyChanged(nameof(ShowExpander));
            }
        }

        public bool IsExpanded
        {
            get => _isExpanded;
            set => SetProperty(ref _isExpanded, value);
        }

        public bool IsFixedLeaf
        {
            get => _isFixedLeaf;
            set
            {
                if (SetProperty(ref _isFixedLeaf, value)) RaisePropertyChanged(nameof(ShowExpander));
            }
        }

        public bool HasTagText => !string.IsNullOrEmpty(_tagText);

        public string Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }

        public string SubTitle
        {
            get => _subTitle;
            set => SetProperty(ref _subTitle, value);
        }

        public string TagText
        {
            get => _tagText;
            set
            {
                if (SetProperty(ref _tagText, value)) RaisePropertyChanged(nameof(HasTagText));
            }
        }

        public PinInspectStatus Status
        {
            get => _status;
            set => SetProperty(ref _status, value);
        }

        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }
    }

    public class WorkbenchMetricRow : NotificationObject
    {
        private bool _isEnabled;
        private string _lowerText = "";
        private string _upperText = "";
        private string _measuredText = "--";
        private PinInspectStatus _measuredStatus = PinInspectStatus.None;
        private string _displayName = "";

        public string Key { get; set; } = "";
        public WorkbenchNodeKind Group { get; set; }
        public string Unit { get; set; } = "mm";

        public string DisplayName
        {
            get => _displayName;
            set => SetProperty(ref _displayName, value);
        }

        public bool IsEnabled
        {
            get => _isEnabled;
            set => SetProperty(ref _isEnabled, value);
        }

        public string LowerText
        {
            get => _lowerText;
            set => SetProperty(ref _lowerText, value);
        }

        public string UpperText
        {
            get => _upperText;
            set => SetProperty(ref _upperText, value);
        }

        public string MeasuredText
        {
            get => _measuredText;
            set => SetProperty(ref _measuredText, value);
        }

        public PinInspectStatus MeasuredStatus
        {
            get => _measuredStatus;
            set => SetProperty(ref _measuredStatus, value);
        }
    }

    public class WorkbenchChoiceItem
    {
        public string Value { get; set; } = "";
        public string Display { get; set; } = "";
        public override string ToString() => Display;
    }
}
