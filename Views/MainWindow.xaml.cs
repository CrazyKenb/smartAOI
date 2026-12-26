using SmartAOI.Core.Mock;
using SmartAOI.Core;
using SmartAOI.Core.Localization;
using SmartAOI.Core.Utility;
using SmartAOI.Models;
using SmartAOI.ViewModels;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace SmartAOI.Views
{
    public partial class MainWindow : Window
    {

        private Button _currentActiveButton;
        private MainViewModel _viewModel;

        private Button _btnMeasure;
        private Button _btnQuickEdit;
        private Button _btnQuickIsolate;

        private void SyncViewPaddingToToolbar()
        {
            if (MainImageView == null || ToolbarHost == null) return;

            double h = ToolbarHost.ActualHeight;
            if (h <= 0) return;

            double reserved = ToolbarHost.Margin.Top + h + ToolbarGapPx;
            MainImageView.ViewPadding = new Thickness(0, reserved, 0, 0);
        }

        private const double ToolbarGapPx = 0;
        private void MainMenu_MouseEnter(object sender, MouseEventArgs e)
        {
            Button hoveredButton = sender as Button;
            if (hoveredButton == null || hoveredButton.Tag == null) return;

            if (_currentActiveButton == hoveredButton) return;

            SetActiveMenu(hoveredButton);
            SwitchSubMenu(hoveredButton.Tag.ToString());
        }

        private void MainMenu_Click(object sender, RoutedEventArgs e)
        {
            Button clickedButton = sender as Button;
            if (clickedButton == null) return;

            if (_currentActiveButton == clickedButton) return;

            SetActiveMenu(clickedButton);

            string menuTag = clickedButton.Tag.ToString();
            SwitchSubMenu(menuTag);
        }

        private void SetActiveMenu(Button activeButton)
        {

            if (_currentActiveButton != null)
            {
                _currentActiveButton.Style = (Style)FindResource("NavigationButtonStyle");
            }

            activeButton.Style = (Style)FindResource("NavigationButtonActiveStyle");
            _currentActiveButton = activeButton;
        }

        private void SwitchSubMenu(string menuTag)
        {

            SubMenuPanel.Children.Clear();

            switch (menuTag)
            {
                case "file":
                    AddFileSubMenu();
                    break;
                case "edit":
                    Addtoggle_editSubMenu();
                    break;
                case "function":
                    AddFunctionSubMenu();
                    break;
                case "run":
                    AddRunSubMenu();
                    break;
                case "setting":
                    AddSettingSubMenu();
                    break;
                case "help":
                    AddHelpSubMenu();
                    break;
            }
            RefreshAllButtonIcons();

        }
        private void WbLimitTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            var tb = sender as TextBox;
            if (tb == null) return;
            var be = tb.GetBindingExpression(TextBox.TextProperty);
            if (be != null) be.UpdateSource();
            e.Handled = true;
        }

        private void WbTreeItem_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_viewModel == null) return;
            if (sender is FrameworkElement fe && fe.DataContext is DemoNode clickedNode)
                _viewModel.SelectedWorkbenchNode = clickedNode;
            MainImageView.RefreshOverlay();
        }

        private void WbTreeToggleExpand_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            if (_viewModel == null) return;
            if (sender is FrameworkElement fe && fe.DataContext is WorkbenchTreeNode node)
                _viewModel.ToggleWorkbenchNodeExpand(node);
        }

        private void AddFileSubMenu()
        {

            AddSubButton("program_history");
            AddSubButton("new_project");
            AddSubButton("open_project");
            AddSubButton("toggle_edit_project");
            AddSubButton("save");
            AddSubButton("save_as");
            AddSeparator();
            AddSubButton("history_result");
            AddSeparator();
            AddSubButton("delete_project");
        }

        private void Addtoggle_editSubMenu()
        {

            AddSubButton("toggle_edit", _viewModel.IsEditMode ? "S.Sub.toggle_edit_exit" : "S.Sub.toggle_edit");
            if (_viewModel.IsEditMode)
                AddSubButton("debug_test", "S.WB.BtnDebugTest");
            AddSubButton("camera_view");
            AddSubButton("lock_cad");
            AddSubButton("add_pin");

            AddSubButton("delete_pin");

            AddSubButton("match_pin");
            AddSubButton("calibrate_mark");

            AddSubButton("test_relocate");

            AddSubButton("custom_origin");
            AddSeparator();

            AddSubButton("open_flow");
        }

        private void AddFunctionSubMenu()
        {
            AddSubButton("servo_home");
            AddSubButton("orbit_home");
            AddSubButton("adjust_width");
            AddSubButton("transport_board");
            AddSubButton("send_exit");
            AddSubButton("send_entrance");
            AddSeparator();

            AddSubButton("open_camera");
        }

        private void AddRunSubMenu()
        {

            AddSubButton("single_mode");
            AddSubButton("continuous_mode");
            AddSubButton("demo_mode");
            AddSeparator();
            AddSubButton("grab_full");
            AddSubButton("grab_fov");
            AddSubButton("start_check");
            AddSubButton("step_run");
            AddSubButton("pause_check");

            AddSeparator();
            AddSubButton("precision_check");

            Dispatcher.BeginInvoke(new Action(UpdateModeButtonHighlight), System.Windows.Threading.DispatcherPriority.Background);
        }

        private void AddSettingSubMenu()
        {
            AddSubButton("system_param");
            AddSubButton("io_config");
            AddSubButton("theme_setting");
            AddSubButton("language_setting");
        }

        private void AddHelpSubMenu()
        {
            AddSubButton("user_manual");
            AddSubButton("about");
            AddSeparator();
            AddSubButton("unit_test1");
            AddSubButton("unit_test2");
            AddSubButton("unit_test3");
        }

        private void AddSeparator()
        {
            Rectangle separator = new Rectangle
            {
                Width = 1,
                Height = 70,
                Fill = (System.Windows.Media.Brush)FindResource("ThemeBorder"),
                Margin = new Thickness(4, 4, 4, 4),
                VerticalAlignment = VerticalAlignment.Center
            };
            SubMenuPanel.Children.Add(separator);
        }

        private void AddSubButton(string tag, string textKey = null)
        {
            string key = string.IsNullOrEmpty(textKey) ? ("S.Sub." + tag) : textKey;

            Button btn = new Button
            {
                Content = Loc.T(key),
                Tag = tag,
                Style = (Style)FindResource("ActionButtonStyle"),
                Margin = new Thickness(4, 4, 4, 4),
                IsEnabled = true
            };

            btn.Loaded += (s, e) =>
            {

                var iconText = FindVisualChild<TextBlock>(btn, "IconText");
                if (iconText != null)
                {

                    iconText.Text = GetIconForButton(tag);
                }
            };

            if (tag == "debug_test") btn.SetResourceReference(FrameworkElement.ToolTipProperty, "S.WB.DebugTestTip");
            btn.Click += SubMenuButton_Click;
            SubMenuPanel.Children.Add(btn);
        }

        private void RefreshAllButtonIcons()
        {
            foreach (var child in SubMenuPanel.Children)
            {
                if (child is Button btn)
                {
                    btn.ApplyTemplate();
                    var iconText = btn.Template.FindName("IconText", btn) as TextBlock;
                    if (iconText != null)
                    {

                        iconText.Text = GetIconForButton(btn.Tag as string);
                    }
                }
            }
        }

        private string GetIconForButton(string tag)
        {

            switch (tag)
            {

                case "program_history": return "\uE81C";
                case "new_project": return "\uE710";
                case "open_project": return "\uE8E5";
                case "toggle_edit_project": return "\uE70F";
                case "history_result": return "\uE930";
                case "save": return "\uE74E";
                case "save_as": return "\uE8C8";
                case "delete_project": return "\uE74D";

                case "toggle_edit": return (_viewModel != null && _viewModel.IsEditMode) ? "\uE711" : "\uE70F";
                case "debug_test": return "\uE768";
                case "camera_view": return "\uE722";
                case "lock_cad": return "\uE72E";
                case "add_pin": return "\uE710";
                case "delete_pin": return "\uE711";
                case "match_pin": return "\uE895";
                case "calibrate_mark": return "\uE8B8";
                case "test_relocate": return "\uE895";
                case "custom_origin": return "\uE7C1";
                case "open_flow": return "\uE8F1";

                case "servo_home": return "\uE80F";
                case "orbit_home": return "\uE7E8";
                case "adjust_width": return "\uE8AC";
                case "transport_board": return "\uE7EF";
                case "send_exit": return "\uE8A7";
                case "send_entrance": return "\uE912";
                case "open_camera": return "\uE722";

                case "single_mode": return "\uE7C3";
                case "continuous_mode": return "\uE895";
                case "demo_mode": return "\uE768";
                case "grab_full": return "\uE722";
                case "grab_fov": return "\uE8B8";
                case "start_check": return "\uE768";
                case "step_run": return "\uE893";
                case "theme_setting": return "\uE790";
                case "pause_check": return "\uE769";
                case "precision_check": return "\uE9D2";

                case "system_param": return "\uE713";
                case "io_config": return "\uE950";
                case "language_setting": return "\uE8C1";

                case "user_manual": return "\uE7C3";
                case "about": return "\uE946";
                case "unit_test1":
                case "unit_test2":
                case "unit_test3": return "\uE897";

                default: return "\uE90F";
            }
        }

        private T FindVisualChild<T>(DependencyObject parent, string name) where T : FrameworkElement
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T t && t.Name == name)
                    return t;

                var result = FindVisualChild<T>(child, name);
                if (result != null)
                    return result;
            }
            return null;
        }
        private void UpdateQuickToolbar()
        {

            QuickToolbar.Children.Clear();

            var btnRefresh = new Button
            {
                Content = "",
                ToolTip = Loc.T("S.Tip.RefreshProject"),
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                Width = 28,
                Height = 26,
                Margin = new Thickness(1),
                FontSize = 15,
                Cursor = Cursors.Hand,
                Background = new SolidColorBrush(Color.FromRgb(60, 60, 60)),
                Foreground = Brushes.White,
            };
            btnRefresh.Click += (s, e) => MainImageView.FitToWindow();
            QuickToolbar.Children.Add(btnRefresh);

            _btnMeasure = new Button
            {
                Content = "mm",
                ToolTip = Loc.T("S.Tip.Measure"),
                Width = 28,
                Height = 26,
                Margin = new Thickness(1, 1, 1, 1),
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Cursor = Cursors.Hand,
                Background = new SolidColorBrush(Color.FromRgb(60, 60, 60)),
                Foreground = Brushes.White,
            };
            _btnMeasure.Click += (s, e) =>
            {
                MainImageView.IsInMeasureMode = !MainImageView.IsInMeasureMode;
                UpdateMeasureButtonVisual();
            };
            QuickToolbar.Children.Add(_btnMeasure);
            UpdateMeasureButtonVisual();

            _btnQuickEdit = new Button
            {
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                Width = 28,
                Height = 26,
                Margin = new Thickness(1),
                FontSize = 14,
                Cursor = Cursors.Hand,
                Foreground = Brushes.White,
            };
            _btnQuickEdit.Click += (s, e) => ToggleEdit();
            QuickToolbar.Children.Add(_btnQuickEdit);

            _btnQuickIsolate = new Button
            {
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                Width = 28,
                Height = 26,
                Margin = new Thickness(1),
                FontSize = 14,
                Cursor = Cursors.Hand,
                Foreground = Brushes.White,
            };
            _btnQuickIsolate.Click += (s, e) =>
            {
                ToggleIsolate();
                UpdateQuickToolbarEditButtons();
            };
            QuickToolbar.Children.Add(_btnQuickIsolate);
            UpdateQuickToolbarEditButtons();
        }

        private void UpdateQuickToolbarEditButtons()
        {
            bool editing = _viewModel != null && _viewModel.IsEditMode;
            bool isolated = editing && _viewModel.IsIsolateCurrentComponent;

            if (_btnQuickEdit != null)
            {
                _btnQuickEdit.Content = editing ? "\uE73E" : "\uE70F";
                _btnQuickEdit.ToolTip = editing ? Loc.T("S.Sub.toggle_edit_exit") : Loc.T("S.Sub.toggle_edit");
                _btnQuickEdit.Background = new SolidColorBrush(
                    editing ? Color.FromRgb(217, 119, 6) : Color.FromRgb(60, 60, 60));
            }
            if (_btnQuickIsolate != null)
            {
                _btnQuickIsolate.Visibility = editing ? Visibility.Visible : Visibility.Collapsed;
                _btnQuickIsolate.Content = isolated ? "\uE890" : "\uE7B3";
                _btnQuickIsolate.ToolTip = isolated
                    ? Loc.T("S.WB.IsolateExit")
                    : Loc.T("S.WB.IsolateTip");
                _btnQuickIsolate.Background = new SolidColorBrush(
                    isolated ? Color.FromRgb(0, 122, 204) : Color.FromRgb(60, 60, 60));
            }
        }

        private void UpdateMeasureButtonVisual()
        {
            if (_btnMeasure == null) return;
            bool on = MainImageView != null && MainImageView.IsInMeasureMode;
            _btnMeasure.Background = new SolidColorBrush(
                on ? Color.FromRgb(0, 122, 204) : Color.FromRgb(60, 60, 60));
        }

        private void OnMeasureModeChanged()
        {
            UpdateMeasureButtonVisual();
        }

        private void UpdateViewToolbar()
        {
            ViewToolbar.Children.Clear();

            int count = _viewModel.MaterialCount;

            var boardNormalBg = new SolidColorBrush(Color.FromRgb(60, 60, 60));
            var boardHoverBg = new SolidColorBrush(Color.FromRgb(100, 100, 100));
            var boardContent = new StackPanel { Orientation = Orientation.Horizontal };
            boardContent.Children.Add(new TextBlock
            {
                Text = "",
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                FontSize = 13,
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center,
            });
            boardContent.Children.Add(new Path
            {
                Stroke = Brushes.White,
                StrokeThickness = 1.3,
                Stretch = Stretch.Uniform,
                Width = 16,
                Height = 16,
                Margin = new Thickness(2, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Data = Geometry.Parse(
                    "M2,3 L14,3 L14,13 L2,13 Z " +
                    "M5,6 L8,6 L8,10 L11,10 " +
                    "M3,3 L3,1 M6,13 L6,15 M13,6 L15,6"),
            });
            var btnBoard = new Button
            {
                Content = boardContent,
                ToolTip = Loc.T("S.Tip.BoardView"),
                Width = 40,
                Height = 26,
                Margin = new Thickness(1),
                Cursor = Cursors.Hand,
                Background = boardNormalBg,
                Foreground = Brushes.White,
            };
            btnBoard.MouseEnter += (s, e) => btnBoard.Background = boardHoverBg;
            btnBoard.MouseLeave += (s, e) => btnBoard.Background = boardNormalBg;
            btnBoard.Click += (s, e) => MainImageView.FitToWindow();
            ViewToolbar.Children.Add(btnBoard);

            for (int i = 0; i < count; i++)
            {
                string marker = Model.Pins.Select(pin => pin.PinType).Distinct().ElementAt(i);
                var normalBg = new SolidColorBrush(Color.FromRgb(60, 60, 60));
                var hoverBg = new SolidColorBrush(Color.FromRgb(100, 100, 100));

                var sp = new StackPanel { Orientation = Orientation.Horizontal };
                sp.Children.Add(new TextBlock
                {
                    Text = "",
                    FontFamily = new FontFamily("Segoe MDL2 Assets"),
                    FontSize = 13,
                    Foreground = Brushes.White,
                    VerticalAlignment = VerticalAlignment.Center,
                });
                sp.Children.Add(new TextBlock
                {
                    Text = marker.ToString(),
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(2, 0, 0, 0),
                });
                var btn = new Button
                {
                    Content = sp,
                    ToolTip = Loc.F("S.Tip.PinTypeView", marker),
                    Width = 40,
                    Height = 26,
                    Margin = new Thickness(1),
                    Cursor = Cursors.Hand,
                    Background = normalBg,
                };
                btn.MouseEnter += (s, e) => btn.Background = hoverBg;
                btn.MouseLeave += (s, e) => btn.Background = normalBg;
                int capturedIdx = i;

                btn.Click += (s, e) =>
                {
                    ShowMaterial(capturedIdx);
                };
                ViewToolbar.Children.Add(btn);
            }

            var toggleNormalBg = new SolidColorBrush(Color.FromRgb(60, 60, 60));
            var toggleHoverBg = new SolidColorBrush(Color.FromRgb(100, 100, 100));
            var toggleActiveBg = new SolidColorBrush(Color.FromRgb(47, 129, 247));
            var toggleIcon = new Path
            {
                Stroke = Brushes.White,
                StrokeThickness = 1.5,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Stretch = Stretch.Uniform,
                Width = 15,
                Height = 15,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Data = Geometry.Parse("M 2,5 H 14 M 11,2 L 14,5 L 11,8 M 14,11 H 2 M 5,8 L 2,11 L 5,14"),
            };
            var btnToggleCurrentTip = new Button
            {
                Content = toggleIcon,
                ToolTip = Loc.T("S.Tip.ToggleCurrentPinTip"),
                Width = 34,
                Height = 26,
                Margin = new Thickness(1),
                Cursor = Cursors.Hand,
                Background = toggleNormalBg,
                Foreground = Brushes.White,
            };
            btnToggleCurrentTip.MouseEnter += (s, e) =>
            {
                if (_viewModel == null || !MainImageView.IsOverlayVisible)
                    btnToggleCurrentTip.Background = toggleHoverBg;
            };
            btnToggleCurrentTip.MouseLeave += (s, e) => RefreshToggleCurrentPinTipButtonVisual();
            btnToggleCurrentTip.Click += (s, e) => ToggleOverlay();
            _btnToggleCurrentPinTip = btnToggleCurrentTip;
            ViewToolbar.Children.Add(btnToggleCurrentTip);
            RefreshToggleCurrentPinTipButtonVisual();
        }

        private Button _btnToggleCurrentPinTip;

        private void RefreshToggleCurrentPinTipButtonVisual()
        {
            if (_btnToggleCurrentPinTip == null || _viewModel == null) return;
            _btnToggleCurrentPinTip.Background = MainImageView.IsOverlayVisible
                ? new SolidColorBrush(Color.FromRgb(47, 129, 247))
                : new SolidColorBrush(Color.FromRgb(60, 60, 60));
        }
    }
}
