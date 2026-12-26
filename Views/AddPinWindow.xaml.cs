using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SmartAOI.Core.Localization;

namespace SmartAOI.Views
{

    public partial class AddPinWindow : Window
    {
        public string PinType { get; private set; }
        public string ComponentId { get; private set; }
        public string ComponentType { get; private set; }
        public double AngleDeg { get; private set; }
        public int PanelIndex { get; private set; }
        public int SubBoardIndex { get; private set; }
        public bool CopyToSubBoard { get; private set; }
        public bool IsNewMaterial { get; private set; }

        private readonly Func<string, int, int, int> _nextSeqProvider;
        private bool _componentIdEdited;
        private bool _updatingAutoId;

        public AddPinWindow(
            IEnumerable<string> existingTypes = null,
            string suggested = null,
            Func<string, int, int, int> nextSeqProvider = null)
        {
            InitializeComponent();
            _nextSeqProvider = nextSeqProvider;
            PanelIndex = 1;
            SubBoardIndex = 1;

            var items = new List<string>();
            if (existingTypes != null)
            {
                foreach (string t in existingTypes)
                {
                    if (string.IsNullOrEmpty(t)) continue;
                    string u = t.Trim().ToUpperInvariant();
                    if (!items.Contains(u)) items.Add(u);
                }
            }
            items.Sort(StringComparer.Ordinal);
            foreach (string t in items) cbPinType.Items.Add(t);

            string suggest = string.IsNullOrEmpty(suggested) ? null : suggested.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(suggest) || suggest.Length != 1 || suggest[0] < 'A' || suggest[0] > 'Z')
                suggest = items.Count > 0 ? items[0] : "A";

            cbPinType.Text = suggest;
            PinType = suggest;
            IsNewMaterial = !items.Contains(suggest);
            RefreshAutoComponentId();

            txtComponentId.TextChanged += (s, e) => { if (!_updatingAutoId) _componentIdEdited = true; };
            cbPinType.AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent,
                new TextChangedEventHandler((s, e) => RefreshAutoComponentId()));
            txtPanelIndex.TextChanged += (s, e) => RefreshAutoComponentId();
            txtSubBoard.TextChanged += (s, e) => RefreshAutoComponentId();
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            cbPinType.Focus();
            try
            {
                var tb = cbPinType.Template?.FindName("PART_EditableTextBox", cbPinType) as TextBox;
                tb?.SelectAll();
            }
            catch (Exception) { }
        }

        private void RefreshAutoComponentId()
        {
            if (_componentIdEdited) return;
            string t = (cbPinType.Text ?? "").Trim().ToUpperInvariant();
            int panel = TryParsePositiveInt(txtPanelIndex.Text, out int p) ? p : 1;
            int sub = TryParsePositiveInt(txtSubBoard.Text, out int s) ? s : 1;
            int nextSeq = (_nextSeqProvider != null && t.Length == 1) ? _nextSeqProvider(t, panel, sub) : 1;
            _updatingAutoId = true;
            try { txtComponentId.Text = t + Math.Max(1, nextSeq).ToString(CultureInfo.InvariantCulture); }
            finally { _updatingAutoId = false; }
        }

        private static bool TryParsePositiveInt(string text, out int value)
        {
            value = 1;
            string t = (text ?? "").Trim();
            if (t.Length == 0) return true;
            return int.TryParse(t, out value) && value >= 1 && value <= 1000000;
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            string t = (cbPinType.Text ?? "").Trim().ToUpperInvariant();
            if (t.Length != 1 || t[0] < 'A' || t[0] > 'Z')
            {
                ShowError(Loc.T("S.AddPin.ErrType"));
                cbPinType.Focus();
                return;
            }

            double ang = 0;
            string angText = (txtAngle.Text ?? "").Trim();
            if (angText.Length > 0 &&
                (!double.TryParse(angText, NumberStyles.Float, CultureInfo.InvariantCulture, out ang) || double.IsInfinity(ang) || double.IsNaN(ang)))
            {
                ShowError(Loc.T("S.AddPin.ErrAngle"));
                txtAngle.Focus();
                return;
            }

            if (!TryParsePositiveInt(txtPanelIndex.Text, out int panel))
            {
                ShowError(Loc.T("S.AddPin.ErrPanel"));
                txtPanelIndex.Focus();
                return;
            }

            if (!TryParsePositiveInt(txtSubBoard.Text, out int sub))
            {
                ShowError(Loc.T("S.AddPin.ErrSubBoard"));
                txtSubBoard.Focus();
                return;
            }

            bool existed = false;
            for (int i = 0; i < cbPinType.Items.Count; i++)
            {
                if (string.Equals(cbPinType.Items[i] as string, t, StringComparison.Ordinal)) { existed = true; break; }
            }

            IsNewMaterial = !existed;
            PinType = t;
            ComponentId = (txtComponentId.Text ?? "").Trim();
            if (ComponentId.Length == 0) ComponentId = t + (_nextSeqProvider?.Invoke(t, panel, sub) ?? 1);
            ComponentType = (txtComponentType.Text ?? "").Trim();
            AngleDeg = ang;
            PanelIndex = panel;
            SubBoardIndex = sub;
            CopyToSubBoard = chkCopyToSubBoard.IsChecked == true;
            DialogResult = true;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

        private void ShowError(string msg)
        {
            txtError.Text = msg;
            txtError.Visibility = Visibility.Visible;
        }
    }
}
