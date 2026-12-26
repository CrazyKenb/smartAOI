using SmartAOI.Core.Mock;
using SmartAOI.Core.Localization;
using SmartAOI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace SmartAOI.Views
{

    public partial class HistoryResultWindow : Window
    {

        private class SessionItem
        {
            public HistorySession Session { get; set; }
            public string Display { get; set; }
        }

        private List<HistoryRow> _rows = new List<HistoryRow>();

        public HistoryResultWindow(string preferSessionId = null)
        {
            InitializeComponent();
            BuildColumns(0);
            LoadSessions(preferSessionId);
        }

        private static string ProjectPath => ProjectManager.Instance.CurrentProjectPath;

        private void LoadSessions(string preferSessionId)
        {
            var sessions = ProjectManager.Instance.History;

            var items = sessions.Select(s => new SessionItem
            {
                Session = s,
                Display = Loc.F("S.Hist.SessionItem", s.CreatedAt, s.Runs.Count),
            }).ToList();

            cbSessions.ItemsSource = items;

            if (items.Count == 0)
            {
                txtRunInfo.Text = "";
                txtLegend.Text = Loc.T("S.Hist.Empty");
                txtSummary.Text = "";
                return;
            }

            var pick = items.FirstOrDefault(i => i.Session.SessionId == preferSessionId) ?? items[0];
            cbSessions.SelectedItem = pick;
        }

        private void CbSessions_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            BuildTable((cbSessions.SelectedItem as SessionItem)?.Session);
        }

        private void BuildTable(HistorySession session)
        {
            int runCount = session?.Runs.Count ?? 0;

            dgHistory.ItemsSource = null;
            _rows = HistoryTable.BuildRows(session);
            BuildColumns(runCount);
            dgHistory.ItemsSource = _rows;

            if (session == null)
            {
                txtRunInfo.Text = "";
                txtLegend.Text = "";
                txtSummary.Text = "";
                return;
            }

            txtRunInfo.Text = Loc.F("S.Hist.RunInfo", runCount);
            txtLegend.Text = Loc.T("S.Hist.Rounds") + "　" +
                string.Join("　", session.Runs.Select(r => $"{r.RunIndex}:{r.Time:HH:mm:ss}"));
            txtSummary.Text = Loc.F("S.Hist.Summary", _rows.Count, runCount);
        }

        private void BuildColumns(int runCount)
        {
            dgHistory.FrozenColumnCount = 0;
            dgHistory.Columns.Clear();

            AddColumn("#", "Seq", 46, false);
            AddColumn("componentId", "ComponentId", 90, false);
            AddColumn("roiId", "RoiId", 62, false);
            AddColumn("kind", "Kind", 52, false);
            AddColumn("Pos", "Pos", 66, false);
            AddColumn("X", "X", 76, true);
            AddColumn("Y", "Y", 76, true);
            AddColumn("padX", "PadX", 76, true);
            AddColumn("padY", "PadY", 76, true);

            if (runCount > 0)
            {
                int mid = runCount / 2;
                foreach (var def in HistoryTable.RoundColumns)
                {
                    for (int i = 0; i < runCount; i++)
                    {
                        AddColumn(i == mid ? def.Header : "",
                                  $"{def.Path}[{i}]",
                                  def.Numeric ? 66 : def.Path == "Result" ? 60 : 160,
                                  def.Numeric,
                                  $"{def.Header}({i + 1})",
                                  groupStart: i == 0);
                    }
                }
            }

            dgHistory.FrozenColumnCount = 9;
        }

        private void AddColumn(string header, string path, double width, bool numeric,
                               string tooltip = null, bool groupStart = false)
        {
            var col = new DataGridTextColumn
            {
                Binding = new System.Windows.Data.Binding(path),
                Width = new DataGridLength(width),
                ElementStyle = (Style)FindResource(numeric ? "HistValueCellStyle" : "HistCellStyle"),

                Header = new TextBlock
                {
                    Text = header,
                    ToolTip = tooltip,
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Center,
                    Background = Brushes.Transparent,
                },
            };
            if (groupStart) col.HeaderStyle = GroupStartHeaderStyle();
            dgHistory.Columns.Add(col);
        }

        private Style _groupStartHeaderStyle;

        private Style GroupStartHeaderStyle()
        {
            if (_groupStartHeaderStyle != null) return _groupStartHeaderStyle;
            var style = new Style(typeof(DataGridColumnHeader), (Style)FindResource("HistHeaderStyle"));
            style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1, 0, 0, 1)));
            _groupStartHeaderStyle = style;
            return style;
        }

        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            var item = cbSessions.SelectedItem as SessionItem;
            if (item == null || _rows.Count == 0) return;

            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Title = Loc.T("S.Hist.ExportTitle"),
                Filter = Loc.T("S.Export.CsvFilter"),
                FileName = $"历史结果_{item.Session.CreatedAt:yyyyMMdd_HHmmss}.csv",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                string projectName = ProjectManager.Instance.CurrentProject?.ProjectName ?? "";
                HistoryTable.ExportCsv(item.Session, _rows, dlg.FileName, projectName, item.Display);
                MessageBox.Show(Loc.F("S.M.ExportSuccessDetail", dlg.FileName), Loc.T("S.Msg.ExportDone"),
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(Loc.F("S.M.ExportFailed", ex.Message), Loc.T("S.Msg.Error"),
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
