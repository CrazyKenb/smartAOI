using System;
using System.Globalization;
using System.Windows;
using SmartAOI.Core.Localization;
using SmartAOI.Models;

namespace SmartAOI.Views
{

    public partial class EditMarkWindow : Window
    {

        public class PickRequest
        {

            public int Target;
        }

        public class Input
        {
            public bool Has1;
            public double X1, Y1, W1, H1;

            public double R1;

            public double OffX1, OffY1;
            public int Grid1 = -1;

            public bool Has2;
            public double X2, Y2, W2, H2, R2, OffX2, OffY2;
            public int Grid2 = -1;
        }

        public event Action<PickRequest> PickRequested;

        public event Action OkRequested;

        public event Action ClearRequested;

        private double _r1, _offX1, _offY1;
        private int _grid1 = -1;
        private double _r2, _offX2, _offY2;
        private int _grid2 = -1;

        public EditMarkWindow()
        {
            InitializeComponent();
        }

        public void LoadFromProject(ProjectData project)
        {
            if (project == null) return;

            var t1 = project.GetRelocateTemplate(MarkTemplate.RoleMark1);
            if (t1 != null)
            {
                SetText(txtX1, t1.MachineX);
                SetText(txtY1, t1.MachineY);
                SetText(txtW1, t1.RoiWMm);
                SetText(txtH1, t1.RoiHMm);
                _r1 = t1.RadiusMm;
                _grid1 = t1.GridIndex;
                _offX1 = t1.RoiOffsetXMm;
                _offY1 = t1.RoiOffsetYMm;
            }

            var t2 = project.GetRelocateTemplate(MarkTemplate.RoleMark2);
            if (t2 != null)
            {
                SetText(txtX2, t2.MachineX);
                SetText(txtY2, t2.MachineY);
                SetText(txtW2, t2.RoiWMm);
                SetText(txtH2, t2.RoiHMm);
                _r2 = t2.RadiusMm;
                _grid2 = t2.GridIndex;
                _offX2 = t2.RoiOffsetXMm;
                _offY2 = t2.RoiOffsetYMm;
            }

        }

        public void ApplyPicked(int target, double mmX, double mmY, double wMm, double hMm,
            double radiusMm, int gridIndex, double offXMm, double offYMm)
        {
            if (target == 1)
            {
                SetText(txtX1, mmX); SetText(txtY1, mmY);
                SetText(txtW1, wMm); SetText(txtH1, hMm);
                _r1 = radiusMm; _grid1 = gridIndex; _offX1 = offXMm; _offY1 = offYMm;
            }
            else if (target == 2)
            {
                SetText(txtX2, mmX); SetText(txtY2, mmY);
                SetText(txtW2, wMm); SetText(txtH2, hMm);
                _r2 = radiusMm; _grid2 = gridIndex; _offX2 = offXMm; _offY2 = offYMm;
            }

            ShowAfterPick();
        }

        public void ShowAfterPick()
        {
            if (!IsVisible) Show();
            Activate();
        }

        public void ClearInputs()
        {
            foreach (var tb in new[] { txtX1, txtY1, txtW1, txtH1, txtX2, txtY2, txtW2, txtH2 })
                if (tb != null) tb.Text = "";
            _r1 = _r2 = 0;
            _offX1 = _offY1 = _offX2 = _offY2 = 0;
            _grid1 = _grid2 = -1;
        }

        public bool TryReadInput(out Input input, out string error)
        {
            input = new Input();
            error = null;

            string label1 = Loc.T("S.MarkWin.Card1");
            string label2 = Loc.T("S.MarkWin.Card2");

            if (!TryReadColumn(txtX1, txtY1, txtW1, txtH1, label1, 1, out input.X1, out input.Y1,
                    out input.W1, out input.H1, out error))
                return false;

            input.Has1 = true;
            input.R1 = _r1; input.Grid1 = _grid1;
            input.OffX1 = _offX1; input.OffY1 = _offY1;

            bool any2 = !IsBlank(txtX2) || !IsBlank(txtY2) || !IsBlank(txtW2) || !IsBlank(txtH2);
            if (any2)
            {
                if (!TryReadColumn(txtX2, txtY2, txtW2, txtH2, label2, 2, out input.X2, out input.Y2,
                        out input.W2, out input.H2, out error))
                    return false;

                input.Has2 = true;
                input.R2 = _r2; input.Grid2 = _grid2;
                input.OffX2 = _offX2; input.OffY2 = _offY2;
            }

            return true;
        }

        private bool TryReadColumn(SmartAOI.Core.Controls.LabeledTextBox tx, SmartAOI.Core.Controls.LabeledTextBox ty,
            SmartAOI.Core.Controls.LabeledTextBox tw, SmartAOI.Core.Controls.LabeledTextBox th,
            string label, int index,
            out double x, out double y, out double w, out double h, out string error)
        {
            x = 0; y = 0; w = 0; h = 0; error = null;

            bool any = !IsBlank(tx) || !IsBlank(ty) || !IsBlank(tw) || !IsBlank(th);
            if (!any)
            {
                error = index == 1 ? Loc.T("S.MarkWin.NeedFirst") : null;
                return index != 1;
            }

            if (!TryReadNumber(tx, out x) || !TryReadNumber(ty, out y))
            {
                error = Loc.F("S.OriginWin.BadNumber", label);
                return false;
            }

            if (!TryReadNumber(tw, out w) || !TryReadNumber(th, out h) || w <= 0 || h <= 0)
            {
                error = Loc.F("S.OriginWin.BadNumber", label);
                return false;
            }

            if ((index == 1 ? _r1 : _r2) <= 0)
            {
                error = Loc.F("S.MarkWin.NeedRadius", label, index);
                return false;
            }

            return true;
        }

        private void BtnPick1_Click(object sender, RoutedEventArgs e)
        {
            if (PickRequested != null) PickRequested(new PickRequest { Target = 1 });
        }

        private void BtnPick2_Click(object sender, RoutedEventArgs e)
        {
            if (PickRequested != null) PickRequested(new PickRequest { Target = 2 });
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {

            btnOk.Focus();
            if (OkRequested != null) OkRequested();
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            if (ClearRequested != null) ClearRequested();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private static bool IsBlank(System.Windows.Controls.Control c)
        {
            var tb = c as SmartAOI.Core.Controls.LabeledTextBox;
            return tb == null || string.IsNullOrWhiteSpace(tb.Text);
        }

        private static void SetText(SmartAOI.Core.Controls.LabeledTextBox tb, double v)
        {
            if (tb == null) return;
            tb.Text = v.ToString("F3", CultureInfo.InvariantCulture);
        }

        private static bool TryReadNumber(SmartAOI.Core.Controls.LabeledTextBox tb, out double v)
        {
            v = 0;
            if (tb == null || string.IsNullOrWhiteSpace(tb.Text)) return false;
            string s = tb.Text.Trim();
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return true;
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out v)) return true;
            return false;
        }
    }
}
