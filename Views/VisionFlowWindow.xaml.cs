using SmartAOI.Core.Mock;
using SmartAOI.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace SmartAOI.Views
{
    public partial class VisionFlowWindow : Window
    {
        private readonly MainViewModel model;
        public VisionFlowWindow(MainViewModel source)
        {
            model = source;
            InitializeComponent();
            DataContext = source;
            preview.IsContextMenuEnabled = false;
            preview.DrawOverlays = context => BoardOverlay.Draw(context, model, stages.SelectedIndex == 3);
            Loaded += (s,e) => { preview.ShowSingleImage(FullImageManager.Board); UpdateStage(); };
            model.Redraw += preview.RefreshOverlay;
            Closed += (s,e) => model.Redraw -= preview.RefreshOverlay;
        }
        private void UpdateStage()
        {
            if (preview == null || !preview.HasImages) return;
            preview.IsOverlayVisible = stages.SelectedIndex > 0;
            if (stages.SelectedIndex == 1 && model.Active != null) BoardOverlay.Focus(preview,model);
            else preview.FitToWindow();
            preview.RefreshOverlay();
        }
        private void StageChanged(object sender, SelectionChangedEventArgs e) => UpdateStage();
        private async void Run_Click(object sender, RoutedEventArgs e) { stages.SelectedIndex = 3; await model.RunAsync(); }
        private void ReloadCurrent_Click(object s, RoutedEventArgs e)
        {
            model.LoadVisionFlowFromCurrentProject();
            flowPanel.Visibility = Visibility.Visible;
            UpdateStage();
            txtStatus.Text = model.CurrentProjectName;
        }
        private void LoadOtherFile_Click(object s, RoutedEventArgs e)
        {
            if (!model.Busy && new ProgramHistoryWindow { Owner = this }.ShowDialog() == true) ReloadCurrent_Click(s,e);
        }
        private void CloseSolution_Click(object s, RoutedEventArgs e)
        {
            model.Stop();
            model.UnloadVisionFlow();
            flowPanel.Visibility = Visibility.Hidden;
            txtStatus.Text = "—";
        }
        private void GetPath_Click(object s, RoutedEventArgs e) => txtStatus.Text = model.CurrentProjectPath;
        private void GetVersion_Click(object s, RoutedEventArgs e) => txtStatus.Text = "SmartAOI 1.0";
        private void CheckLock_Click(object s, RoutedEventArgs e) => txtStatus.Text = flowPanel.IsEnabled ? "Unlocked" : "Locked";
        private void LockWorkArea_Click(object s, RoutedEventArgs e) { flowPanel.IsEnabled = false; CheckLock_Click(s,e); }
        private void UnlockWorkArea_Click(object s, RoutedEventArgs e) { flowPanel.IsEnabled = true; CheckLock_Click(s,e); }
        private void SaveSolution_Click(object s, RoutedEventArgs e)
        {
            model.Project.ModifyTime = System.DateTime.Now;
            txtStatus.Text = $"{model.CurrentProjectName}  ✓  {model.Project.ModifyTime:T}";
        }
    }
}
