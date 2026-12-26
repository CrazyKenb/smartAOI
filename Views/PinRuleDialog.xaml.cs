using SmartAOI.Core.Mock;
using SmartAOI.Models;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace SmartAOI.Views
{
    public partial class PinRuleDialog : Window
    {
        public class RuleRow
        {
            public object KeyOptions { get; } = new[] { "X","Y","H" }.Select(k => new { Key = k, Display = k + " (mm)" });
            public string Key { get; set; } = "X";
            public string LowerText { get; set; } = "-0.10";
            public string UpperText { get; set; } = "0.10";
        }
        private readonly ObservableCollection<RuleRow> rows = new ObservableCollection<RuleRow>();
        private readonly DemoRecipe recipe;

        public PinRuleDialog(DemoRecipe source)
        {
            recipe = source;
            InitializeComponent();
            foreach (var limit in recipe.Nodes[0].Limits)
                rows.Add(new RuleRow { Key = limit.Key, LowerText = limit.LowerText, UpperText = limit.UpperText });
            dgRules.ItemsSource = rows;
            chkInvert.IsChecked = recipe.Invert;
            chkExpectEmpty.IsChecked = recipe.ExpectEmpty;
            UpdateHint();
        }

        private void UpdateHint() => txtEmptyHint.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        private void BtnAddRule_Click(object s, RoutedEventArgs e) { rows.Add(new RuleRow()); UpdateHint(); }
        private void BtnDelRule_Click(object s, RoutedEventArgs e) { rows.Remove((RuleRow)((Button)s).DataContext); UpdateHint(); }
        private void BtnOk_Click(object s, RoutedEventArgs e)
        {
            foreach (var row in rows)
                if (!double.TryParse(row.LowerText,out var min) || !double.TryParse(row.UpperText,out var max) || min > max)
                {
                    MessageBox.Show(this,"Min ≤ Max","SmartAOI");
                    return;
                }
            recipe.Nodes[0].Limits = rows.Select(r => new WorkbenchMetricRow
            {
                Key = r.Key, DisplayName = r.Key, IsEnabled = true, LowerText = r.LowerText, UpperText = r.UpperText
            }).ToList();
            recipe.Invert = chkInvert.IsChecked == true;
            recipe.ExpectEmpty = chkExpectEmpty.IsChecked == true;
            DialogResult = true;
        }
        private void BtnCancel_Click(object s, RoutedEventArgs e) => DialogResult = false;
        private void CbAlgo2D_SelectionChanged(object s, SelectionChangedEventArgs e) => UpdateHint();
        private void BtnCfg_Click(object s, RoutedEventArgs e) => dgRules.Focus();
    }
}
