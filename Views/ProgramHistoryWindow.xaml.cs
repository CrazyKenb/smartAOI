using SmartAOI.Core.Mock;
using SmartAOI.Models;
using System.Windows;
using System.Windows.Input;

namespace SmartAOI.Views
{
    public partial class ProgramHistoryWindow : Window
    {
        private ProjectManager Manager => ProjectManager.Instance;
        private ProjectData Selected => lvProjects.SelectedItem as ProjectData;
        public ProgramHistoryWindow()
        {
            InitializeComponent();
            lvProjects.ItemsSource = Manager.Projects;
            lvProjects.SelectedItem = Manager.CurrentProject;
        }
        private void LvProjects_MouseDoubleClick(object s, MouseButtonEventArgs e)
        {
            if (Selected == null) return;
            Manager.Open(Selected);
            DialogResult = true;
        }
        private void DeleteMenuItem_Click(object s, RoutedEventArgs e)
        {
            if (Selected == null || Manager.Projects.Count == 1) return;
            if (MessageBox.Show(this, Selected.ProjectName + " ?", "SmartAOI", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            var item = Selected;
            Manager.Projects.Remove(item);
            if (item == Manager.CurrentProject) Manager.Open(Manager.Projects[0]);
        }
        private void OpenInExplorerMenuItem_Click(object s, RoutedEventArgs e)
        {
            if (Selected != null) MessageBox.Show(this, Selected.ProjectPath, "SmartAOI");
        }
        private void RenameMenuItem_Click(object s, RoutedEventArgs e)
        {
            if (Selected == null) return;
            var dialog = new CreateProjectDialog { Owner = this };
            if (dialog.ShowDialog() != true) return;
            Selected.ProjectName = dialog.ProjectName;
            Selected.ProjectPath = "memory/" + dialog.ProjectName;
            lvProjects.Items.Refresh();
            if (Selected == Manager.CurrentProject) Manager.Open(Selected);
        }
    }
}
