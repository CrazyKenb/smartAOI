using SmartAOI.Core.Utility;
using System.Collections.ObjectModel;
using System.Windows.Media;

namespace SmartAOI.Models
{

    public enum StatusKind
    {
        State,
        Run,
        Warn,
        Fault
    }

    public static class StatusColors
    {
        public static readonly Brush Normal = Freeze(Color.FromRgb(0x55, 0x8B, 0x2F));
        public static readonly Brush Muted = Freeze(Color.FromRgb(0x75, 0x75, 0x75));
        public static readonly Brush Warning = Freeze(Color.FromRgb(0xEF, 0x6C, 0x00));
        public static readonly Brush Alarm = Freeze(Color.FromRgb(0xFF, 0x00, 0x00));

        private static Brush Freeze(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }
    }

    public class StatusSegment : NotificationObject
    {
        private string _text = "";
        public string Text
        {
            get { return _text; }
            set { SetProperty(ref _text, value); }
        }

        private Brush _foreground = StatusColors.Normal;
        public Brush Foreground
        {
            get { return _foreground; }
            set { SetProperty(ref _foreground, value); }
        }

        private bool _visible;
        public bool Visible
        {
            get { return _visible; }
            set { SetProperty(ref _visible, value); }
        }

        private string _toolTip;
        public string ToolTip
        {
            get { return _toolTip; }
            set { SetProperty(ref _toolTip, value); }
        }

        public void Set(string text, Brush foreground, string toolTip = null)
        {
            ToolTip = toolTip;
            Foreground = foreground;
            Text = text ?? "";
            Visible = !string.IsNullOrEmpty(Text);
        }
    }

    public class StatusBarModel
    {

        public StatusSegment DevState { get; } = new StatusSegment();

        public ObservableCollection<StatusSegment> Switches { get; } = new ObservableCollection<StatusSegment>();

        public StatusSegment Run { get; } = new StatusSegment();

        public StatusSegment Warn { get; } = new StatusSegment();

        public StatusSegment Fault { get; } = new StatusSegment();

        public StatusSegment SwitchMark { get; } = new StatusSegment();

        public StatusSegment SwitchFlow { get; } = new StatusSegment();

        public StatusBarModel()
        {
            Switches.Add(SwitchMark);
            Switches.Add(SwitchFlow);
        }
    }
}
