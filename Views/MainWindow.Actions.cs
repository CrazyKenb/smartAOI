using SmartAOI.Core;
using SmartAOI.Core.Localization;
using SmartAOI.Core.Mock;
using SmartAOI.Core.Motion;
using SmartAOI.Core.Utility;
using SmartAOI.Models;
using SmartAOI.ViewModels;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SmartAOI.Views
{
    public partial class MainWindow
    {
        private ProjectManager Projects => ProjectManager.Instance;
        private MockMotion Motion => MockMotion.Instance;

        public MainWindow()
        {
            InitializeComponent();
            _viewModel = new MainViewModel();
            Model.Select(Model.Pins.FirstOrDefault());
            Model.Regroup();
            DataContext = Model;
            SetupCanvas();
            Model.Redraw += MainImageView.RefreshOverlay;
            Projects.Changed += LoadProject;
            Loc.LanguageChanged += RefreshMenus;
            ThemeManager.ThemeChanged += RefreshMenus;
            DeviceMonitor.Instance.Changed += Model.Refresh;
            Motion.ConnectionStateChanged += ConnectionChanged;
            Log.Added += ShowLog;
            SetActiveMenu(btnFile);
            RefreshMenus();
            ToolbarHost.SizeChanged += (s,e) => SyncViewPaddingToToolbar();
        }

        private void ConnectionChanged(bool connected)
        {
            if (!connected) Model.Stop();
            Model.Refresh();
        }

        private void ShowLog(string message)
        {
            if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(new Action(() => ShowLog(message))); return; }
            Model.StatusBar.Warn.Set(message,StatusColors.Muted,string.Join(Environment.NewLine,Log.Entries.Reverse().Take(10)));
        }

        private void Window_ContentRendered(object sender, EventArgs e)
        {
            SyncViewPaddingToToolbar();
            MainImageView.FitToWindow();
            Log.Info(Model.CurrentProjectName);
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            Model.Stop();
            Loc.LanguageChanged -= RefreshMenus;
            ThemeManager.ThemeChanged -= RefreshMenus;
            DeviceMonitor.Instance.Changed -= Model.Refresh;
            Projects.Changed -= LoadProject;
            Motion.ConnectionStateChanged -= ConnectionChanged;
            Log.Added -= ShowLog;
            Motion.Dispose();
        }

        private void LoadProject()
        {
            CancelPick();
            Model.IsFilterNg = false;
            Model.IsIsolateCurrentComponent = false;
            PinsChanged(Model.Pins.FirstOrDefault());
            Model.LoadVisionFlowFromCurrentProject();
            MainImageView.FitToWindow();
            Log.Info(Model.CurrentProjectName);
        }

        private void RefreshMenus()
        {
            SwitchSubMenu(_currentActiveButton.Tag.ToString());
            UpdateQuickToolbar();
            UpdateViewToolbar();
            Model.Refresh();
        }
        private void ToggleEdit()
        {
            if (Model.Busy) return;
            CancelPick();
            MainImageView.EndWindowRoiEdit();
            Model.IsEditMode = !Model.IsEditMode;
            Model.SelectedTabIndex = Model.IsEditMode ? 0 : 1;
            Dispatcher.BeginInvoke(new Action(MainImageView.FitToWindow), System.Windows.Threading.DispatcherPriority.Loaded);
            Model.IsIsolateCurrentComponent = false;
            RefreshMenus();
        }
        private void ToggleOverlay()
        {
            MainImageView.IsOverlayVisible = !MainImageView.IsOverlayVisible;
            RefreshToggleCurrentPinTipButtonVisual();
        }
        private void ToggleIsolate()
        {
            Model.IsIsolateCurrentComponent = !Model.IsIsolateCurrentComponent;
            UpdateQuickToolbarEditButtons();
            Model.Refresh();
        }
        private void UpdateModeButtonHighlight()
        {
            foreach (var button in SubMenuPanel.Children.OfType<Button>())
                button.FontWeight = (string)button.Tag == (Model.Continuous ? "continuous_mode" : "single_mode")
                    ? FontWeights.Bold : FontWeights.Normal;
        }
        private bool ShowModal(Window window)
        {
            window.Owner = this;
            return window.ShowDialog() == true;
        }

        private async void SubMenuButton_Click(object sender, RoutedEventArgs e)
        {
            string tag = (string)((Button)sender).Tag;
            switch (tag)
            {
                case "stop_work":
                    Model.Stop();
                    await Motion.StopAsync();
                    await Motion.StopMotorAsync();
                    return;
                case "reset_machine":
                    Model.Stop();
                    await Motion.StopAsync();
                    await Motion.ClearAllFaultsAsync();
                    await Motion.ResetIO();
                    foreach (var pin in Model.Pins) pin.InspectStatus = PinInspectStatus.None;
                    InspectionDemo.Display(Model.Active,Model.Recipe);
                    Model.Regroup();
                    Model.Refresh();
                    return;
                case "start_resume":
                case "start_check": await Model.RunAsync(repeat:true); return;
                case "pause_check": Model.Pause(); return;
                case "history_result": ShowModal(new HistoryResultWindow()); return;
                case "continuous_mode": Model.Continuous = true; UpdateModeButtonHighlight(); return;
                case "single_mode": Model.Continuous = false; UpdateModeButtonHighlight(); return;
            }
            if (Model.Busy) { Log.Info("PCB • " + DeviceMonitor.Instance.State); return; }
            var project = Model.Project;
            switch (tag)
            {
                case "new_project":
                case "save_as":
                    var create = new CreateProjectDialog();
                    if (!ShowModal(create)) break;
                    if (tag == "new_project") Projects.Create(create.ProjectName,create.BoardWidth,create.BoardHeight);
                    else Projects.SaveCopy(create.ProjectName);
                    break;
                case "program_history":
                case "open_project": ShowModal(new ProgramHistoryWindow()); break;
                case "save":
                    project.ModifyTime = DateTime.Now;
                    Log.Info("✓ " + project.ProjectPath);
                    break;
                case "delete_project":
                    if (MessageBox.Show(this,Loc.T("S.Sub.delete_project")+" "+project.ProjectName+" ?", "SmartAOI",MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                    {
                        Projects.Projects.Remove(project);
                        if (Projects.Projects.Count == 0) Projects.Create("Demo_PCB_Sample",160,100);
                        else Projects.Open(Projects.Projects[0]);
                    }
                    break;
                case "toggle_edit_project": EditProject(); break;
                case "toggle_edit": ToggleEdit(); break;
                case "debug_test":
                case "step_run": await Model.RunAsync(single:true); break;
                case "camera_view":
                case "open_camera": ShowModal(new CameraStreamWindow()); break;
                case "lock_cad": MainImageView.IsBoxSelectEnabled = !MainImageView.IsBoxSelectEnabled; Log.Info("CAD " + (MainImageView.IsBoxSelectEnabled ? "○" : "●")); break;
                case "add_pin": AddPin(); break;
                case "delete_pin": DeletePins(); break;
                case "match_pin": OpenTemplate(); break;
                case "calibrate_mark": EditMark(); break;
                case "custom_origin": EditOrigin(); break;
                case "test_relocate":
                    var point = project.GetRelocateTemplate(MarkTemplate.RoleMark1);
                    if (point == null) EditMark();
                    else
                    {
                        MainImageView.PanToImagePoint(point.MachineY * FullImageManager.Height / Model.BoardHeight,
                            point.MachineX * FullImageManager.Width / Model.BoardWidth);
                        await Motion.MoveToAndWaitOK(point.MachineX,point.MachineY);
                    }
                    break;
                case "open_flow": ShowModal(new VisionFlowWindow(Model)); break;
                case "home_all": await Motion.Home("XYZH"); break;
                case "servo_home": await Motion.Home("XYZ"); break;
                case "orbit_home": await Motion.Home("H"); break;
                case "adjust_width":
                    var adjust = new AdjustBoardHeightWindow(project.BoardWidth,project.BoardHeight);
                    if (ShowModal(adjust)) await Motion.AdjustRailWidthAsync(adjust.BoardHeight);
                    break;
                case "transport_board":
                case "send_exit":
                case "send_entrance":
                    await Motion.SetIO(OutSignal.Motor,true);
                    await Motion.MoveToAndWaitOK(x:tag == "send_exit" ? Model.BoardWidth : tag == "send_entrance" ? 0 : Model.BoardWidth/2);
                    await Motion.StopMotorAsync();
                    break;
                case "grab_full": MainImageView.ShowSingleImage(FullImageManager.Board); break;
                case "grab_fov": BoardOverlay.Focus(MainImageView,Model); break;
                case "precision_check": await Model.RunAsync(material:true); break;
                case "demo_mode": MainImageView.FitToWindow(); Log.Info("SmartAOI • Demo"); break;
                case "system_param": ShowModal(new SysParamWindow()); MainImageView.ShowAxisIndicator = SysParam.Instance.Data.ShowMachineAxes; break;
                case "io_config": ShowModal(new AxisIOControlWindow()); break;
                case "theme_setting": ThemeManager.Toggle(); break;
                case "language_setting": ShowModal(new LanguageSettingWindow()); break;
                case "unit_test1": await Motion.EStopAsync(); break;
                case "unit_test2": await Motion.ClearAllFaultsAsync(); break;
                case "unit_test3": MessageBox.Show(this,string.Join(Environment.NewLine,Log.Entries.Reverse().Take(20)),"SmartAOI"); break;
                case "user_manual": MessageBox.Show(this,Loc.T("S.Demo.Help"),"SmartAOI"); break;
                case "about": MessageBox.Show(this,"SmartAOI 1.0\nOffline PCB inspection demo","SmartAOI"); break;
            }
            Model.Refresh();
        }

        private void EditProject()
        {
            var p = Model.Project;
            var edit = new EditProjectWindow(p.BoardWidth,p.BoardHeight,p.FovWidth,p.FovHeight,p.Overlap,p.SubBoardCount,
                p.Remark,p.BoardFocus,p.CameraExposureTime,p.LightChannel1,p.LightChannel2,p.LightChannel3,p.LightChannel4,
                p.LightOn1,p.LightOn2,p.LightOn3,p.LightOn4);
            if (!ShowModal(edit) || !(edit.BoardWidth>0 && edit.BoardHeight>0 && edit.BoardWidth<=10000 && edit.BoardHeight<=10000)) return;
            foreach (var pin in p.Pins)
            {
                pin.BoardX *= edit.BoardWidth/p.BoardWidth;
                pin.BoardY *= edit.BoardHeight/p.BoardHeight;
                pin.RoiWmm *= edit.BoardWidth/p.BoardWidth;
                pin.RoiHmm *= edit.BoardHeight/p.BoardHeight;
            }
            p.BoardWidth = edit.BoardWidth; p.BoardHeight = edit.BoardHeight;
            p.Overlap = edit.Overlap; p.BoardFocus = edit.BoardFocusValue; p.Remark = edit.Remark;
            p.CameraExposureTime = edit.CameraExposureValue;
            p.LightChannel1 = edit.LightChannel1; p.LightChannel2 = edit.LightChannel2;
            p.LightChannel3 = edit.LightChannel3; p.LightChannel4 = edit.LightChannel4;
            p.LightOn1 = edit.LightOn1; p.LightOn2 = edit.LightOn2; p.LightOn3 = edit.LightOn3; p.LightOn4 = edit.LightOn4;
        }

        private void EditMark()
        {
            var p = Model.Project;
            var window = new EditMarkWindow { Owner = this };
            window.LoadFromProject(p);
            window.PickRequested += request =>
            {
                window.Hide();
                Pick((x,y,w,h) => window.ApplyPicked(request.Target,x,y,w,h,Math.Min(w,h)/2,0,0,0));
            };
            window.ClearRequested += () =>
            {
                p.RemoveRelocateTemplate(MarkTemplate.RoleMark1);
                p.RemoveRelocateTemplate(MarkTemplate.RoleMark2);
                Model.Refresh();
                window.ClearInputs();
            };
            window.OkRequested += () =>
            {
                if (!window.TryReadInput(out var a,out var error)) { MessageBox.Show(window,error); return; }
                if (a.Has1) p.SetRelocateTemplate(Mark(MarkTemplate.RoleMark1,a.X1,a.Y1,a.W1,a.H1,a.R1));
                if (a.Has2) p.SetRelocateTemplate(Mark(MarkTemplate.RoleMark2,a.X2,a.Y2,a.W2,a.H2,a.R2));
                Model.Refresh();
                window.Close();
            };
            window.Show();
        }
        private static MarkTemplate Mark(string role,double x,double y,double w,double h,double radius) =>
            new MarkTemplate { Role = role, MachineX = x, MachineY = y, RoiWMm = w, RoiHMm = h, RadiusMm = radius, GridIndex = 0 };

        private void EditOrigin()
        {
            var p = Model.Project;
            var window = new CustomOriginWindow { Owner = this };
            window.LoadFromProject(p);
            window.PickRequested += request =>
            {
                window.Hide();
                Pick((x,y,w,h) => window.ApplyPicked(request.Target,x,y,w,h,Math.Min(w,h)/2,0,0,0));
            };
            window.EdgeAxisRequested += () => ShowModal(new OriginPickDialog());
            window.ClearRequested += () =>
            {
                p.HasCustomOrigin = false;
                p.OriginMachineX = p.OriginMachineY = 0;
                p.RemoveRelocateTemplate(MarkTemplate.RoleOrigin1); p.RemoveRelocateTemplate(MarkTemplate.RoleOrigin2);
                Model.Refresh();
                window.ClearInputs();
            };
            window.OkRequested += () =>
            {
                if (!window.TryReadInput(out var a,out var error)) { MessageBox.Show(window,error); return; }
                p.HasCustomOrigin = true; p.OriginMachineX = a.X1; p.OriginMachineY = a.Y1;
                p.SetRelocateTemplate(Mark(MarkTemplate.RoleOrigin1,a.X1,a.Y1,a.W1,a.H1,a.R1));
                if (a.Has2) p.SetRelocateTemplate(Mark(MarkTemplate.RoleOrigin2,a.X2,a.Y2,a.W2,a.H2,a.R2));
                Model.Refresh();
                window.Close();
            };
            window.Show();
        }
    }
}
