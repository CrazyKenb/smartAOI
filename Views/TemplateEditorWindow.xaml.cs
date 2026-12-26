using SmartAOI.Core.Mock;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SmartAOI.Core.Controls;
using SmartAOI.Core.Localization;
using SmartAOI.Core.Utility;
using SmartAOI.Models;

namespace SmartAOI.Views
{

    public partial class TemplateEditorWindow : Window
    {
        private byte[] _gray;
        private int _gw, _gh;
        private BitmapSource _display;

        private readonly PatternTemplateSpec _spec;

        private readonly PatternSearchConfig _cfg;
        private readonly Func<int, BitmapSource> _tileProvider;
        private readonly double _tileMmPerPx, _sourceMmPerPx;
        private readonly string _materialProjectPath;
        private readonly Func<int, string> _gridImagePath;
        private readonly int[] _materialGrids;
        private string _displayedGridImagePath;

        public bool TrainingImageChanged { get; private set; }

        private bool _loading = true;

        public PatternTemplateSpec Spec { get { return _spec; } }

        public TemplatePreview Artifact { get; private set; }

        public TemplateEditorWindow(string tplName, PatternTemplateSpec spec,
                                    PatternSearchConfig cfg,
                                    Func<int, BitmapSource> tileProvider,
                                    double tileMmPerPx, double sourceMmPerPx,
                                    string materialProjectPath, Func<int, string> gridImagePath, int[] materialGrids,
                                    TemplatePreview pendingArtifact)
        {
            InitializeComponent();

            _spec = spec ?? new PatternTemplateSpec();
            _cfg = cfg;
            _tileProvider = tileProvider;
            _tileMmPerPx = tileMmPerPx;
            _sourceMmPerPx = sourceMmPerPx;
            _materialProjectPath = materialProjectPath;
            _gridImagePath = gridImagePath;
            _materialGrids = materialGrids ?? Array.Empty<int>();

            string title = string.IsNullOrEmpty(tplName)
                ? Loc.T("S.PatTpl.EditorTitle")
                : Loc.F("S.PatTpl.EditorTitleName", tplName);
            titleBar.Title = title;
            Title = title;

            cbScaleMode.Items.Add(Loc.T("S.PatTpl.Auto"));
            cbScaleMode.Items.Add(Loc.T("S.PatTpl.Manual"));
            cbEdgeMode.Items.Add(Loc.T("S.PatTpl.Auto"));
            cbEdgeMode.Items.Add(Loc.T("S.PatTpl.Manual"));
            cbChainMode.Items.Add(Loc.T("S.PatTpl.Auto"));
            cbChainMode.Items.Add(Loc.T("S.PatTpl.Manual"));

            LoadImageFromCfg(pendingArtifact);
            canvas.Image = _display;
            canvas.Regions = _spec.Regions;
            UpdateTileNavigation();

            canvas.Outlines = _spec.GetContours();

            canvas.Selected = _spec.Regions?.LastOrDefault(r => r?.Visible == true);

            canvas.SetMaskStrokes(_spec.GetMaskStrokes());
            canvas.MaskStrokeCompleted += _spec.AppendMaskStroke;
            canvas.RegionsChanged += delegate
            {
                RefreshRegionInfo();
                RefreshRegions();
            };
            canvas.SelectionChanged += SyncRegionSelection;

            canvas.ToolChanged += UpdateToolButtons;
            canvas.ContextMenuRequested += ShowCanvasMenuFromCanvas;
            canvas.Hint += delegate (string s) { if (txtHint != null) txtHint.Text = s; };
            canvas.Tool = TemplateEditTool.Select;

            _loading = false;
            LoadParamsToUi();
            RefreshRegionInfo();
            RefreshRegions();
            UpdateToolButtons();

            Log.Info(string.Format(CultureInfo.InvariantCulture,
                "[模板编辑] 打开「{0}」：图 {1}×{2}，区域 {3} 个（屏蔽 {4}）",
                _spec.Name, _gw, _gh,
                _spec.Regions == null ? 0 : _spec.Regions.Count,
                _spec.Regions == null ? 0 : _spec.Regions.Count(r => r != null && r.IsMask)));
        }

        private BitmapSource LoadModelImage(TemplatePreview pendingArtifact)
        {
            byte[] pixels;
            int width, height;
            if (pendingArtifact?.TrainedGray != null)
            {
                pixels = pendingArtifact.TrainedGray;
                width = pendingArtifact.TrainedW;
                height = pendingArtifact.TrainedH;
            }
            else return null;
            var image = BitmapSource.Create(width, height, 96, 96, PixelFormats.Gray8, null, pixels, width);
            image.Freeze();
            return image;
        }

        private bool LoadImageFromCfg(TemplatePreview pendingArtifact)
        {
            BitmapSource bmp = LoadModelImage(pendingArtifact);
            if (bmp != null) return SetTrainingImage(bmp);

            string localPath = !string.IsNullOrEmpty(_spec.TrainImagePath)
                ? _spec.TrainImagePath
                : _cfg.LocalImagePath;
            int tileGrid = _spec.TrainGridIndex >= 0 ? _spec.TrainGridIndex : _cfg.GridIndex;

            try
            {
                if (!string.IsNullOrEmpty(localPath))
                {
                    bmp = LoadLocalImage(localPath);
                }
                else if (_tileProvider != null && tileGrid >= 0)
                {
                    bmp = LoadGridImage(tileGrid, out _displayedGridImagePath);
                }
            }
            catch (Exception ex)
            {
                Log.Error("[模板编辑] 训练图载入失败：" + ex.Message);

                if (!string.IsNullOrEmpty(_spec.TrainImagePath)
                    && string.Equals(_spec.TrainImagePath, localPath, StringComparison.OrdinalIgnoreCase))
                {
                    Log.Warning("[模板编辑] 模板训练图已失效（抓拍图被清理），清掉该路径并回退到格 "
                                + tileGrid + " 的当前图：" + _spec.TrainImagePath);
                    _spec.TrainImagePath = null;
                }

                if (_tileProvider != null && tileGrid >= 0)
                {
                    try { bmp = LoadGridImage(tileGrid, out _displayedGridImagePath); }
                    catch (Exception ex2) { Log.Warning("[模板编辑] 回退取当前格图失败：" + ex2.Message); }
                }
            }

            if (bmp == null)
            {
                Log.Warning("[模板编辑] 没有可用的训练图（格 " + tileGrid + "）");
                return false;
            }

            if (!SetTrainingImage(bmp)) return false;

            if (string.IsNullOrEmpty(_materialProjectPath) && string.IsNullOrEmpty(_spec.TrainImagePath))
            {
                _cfg.TrainImgW = _gw;
                _cfg.TrainImgH = _gh;
                _cfg.TrainMmPerPx = !string.IsNullOrEmpty(_cfg.LocalImagePath)
                    ? (_sourceMmPerPx > 0 ? _sourceMmPerPx : 0.0048)
                    : (_tileMmPerPx > 0 ? _tileMmPerPx : 0.0096);
            }
            return true;
        }

        private static BitmapSource LoadLocalImage(string path)
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri(path, UriKind.Absolute);
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            image.EndInit();
            image.Freeze();
            return image;
        }

        private BitmapSource LoadGridImage(int grid, out string path)
        {
            path = _gridImagePath?.Invoke(grid);
            return _tileProvider?.Invoke(grid);
        }

        private bool SetTrainingImage(BitmapSource image)
        {
            byte[] gray = ToGray(image, out int width, out int height);
            if (gray == null) return false;
            _gray = gray;
            _gw = width;
            _gh = height;
            _display = image;
            return true;
        }

        private int CurrentTrainingGrid
        {
            get
            {
                if (_spec.TrainGridIndex >= 0) return _spec.TrainGridIndex;
                return _cfg == null ? -1 : _cfg.GridIndex;
            }
        }

        private int AdjacentTilePosition(int direction)
        {
            int grid = CurrentTrainingGrid;
            return direction < 0
                ? Array.FindLastIndex(_materialGrids, candidate => candidate < grid)
                : Array.FindIndex(_materialGrids, candidate => candidate > grid);
        }

        private void UpdateTileNavigation()
        {
            if (_materialGrids.Length == 0) return;
            tileNavigation.Visibility = Visibility.Visible;

            int grid = CurrentTrainingGrid;
            txtTrainingTile.Text = grid >= 0
                ? Loc.F("S.PatTpl.TrainingTile", grid)
                : Loc.T(_display == null ? "S.PatTpl.ImageMissing" : "S.PatTpl.SavedTrainingImage");
            btnPreviousTile.IsEnabled = AdjacentTilePosition(-1) >= 0;
            btnNextTile.IsEnabled = AdjacentTilePosition(1) >= 0;
        }

        private void BtnPreviousTile_Click(object sender, RoutedEventArgs e) => SwitchTrainingTile(-1);
        private void BtnNextTile_Click(object sender, RoutedEventArgs e) => SwitchTrainingTile(1);

        private void SwitchTrainingTile(int direction)
        {
            int index = AdjacentTilePosition(direction);
            if (index < 0) return;

            for (; index >= 0 && index < _materialGrids.Length; index += direction)
            {
                int grid = _materialGrids[index];
                var image = LoadGridImage(grid, out string path);
                if (image == null) continue;
                if (!ConfirmDiscardTemplateContent()) return;
                if (!SetTrainingImage(image)) continue;

                InvalidateTemplateContent();
                _spec.TrainGridIndex = grid;
                _spec.TrainImagePath = null;
                _spec.SeedCx = _gw / 2.0;
                _spec.SeedCy = _gh / 2.0;
                _displayedGridImagePath = path;

                canvas.Image = _display;
                RefreshRegions();
                RefreshRegionInfo();
                UpdateZoomText();
                UpdateTileNavigation();
                Log.Info("[模板编辑] 「" + _spec.Name + "」训练底图切换到格 " + grid);
                return;
            }

            Warn(Loc.T("S.PatTpl.ErrNoCanvasImage"));
        }

        private bool ConfirmDiscardTemplateContent()
        {
            bool hasContent = (_spec.Regions != null && _spec.Regions.Count > 0)
                           || !string.IsNullOrEmpty(_spec.ContoursText)
                           || !string.IsNullOrEmpty(_spec.MaskStrokesText)
                           || !string.IsNullOrEmpty(_spec.ModelFile)
                           || Artifact != null;
            if (!hasContent) return true;

            return MessageBox.Show(this, Loc.T("S.PatTpl.ChangeImageWarn"), Loc.T("S.Msg.Tip"),
                MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
        }

        private void InvalidateTemplateContent()
        {
            TrainingImageChanged = true;
            _spec.ModelFile = null;
            _spec.ModelSize = 0;
            _spec.Regions?.Clear();
            _spec.ContoursText = null;
            _spec.ClearMaskStrokes();
            _spec.OutlineCount = 0;
            _spec.Coverage = 0;
            _spec.ThumbBytes = null;
            Artifact = null;
            _clipRegion = null;
            canvas.Selected = null;
            canvas.Outlines = null;
            canvas.SetMaskStrokes(null);
            txtGenInfo.Text = "";
        }

        private static byte[] ToGray(BitmapSource src, out int w, out int h)
        {
            w = h = 0;
            if (src == null) return null;

            BitmapSource g = src;
            if (g.Format != PixelFormats.Gray8)
                g = new FormatConvertedBitmap(src, PixelFormats.Gray8, null, 0);

            w = g.PixelWidth;
            h = g.PixelHeight;
            if (w <= 0 || h <= 0) return null;

            var buf = new byte[w * h];
            g.CopyPixels(buf, w, 0);
            return buf;
        }

        private TemplateRegion _clipRegion;

        private void ShowCanvasMenuFromCanvas(Point imgPt, TemplateRegion hit)
        {
            var menu = new ContextMenu();
            menu.PlacementTarget = canvas;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;

            if (hit != null)
            {
                var miDel = new MenuItem { Header = Loc.T("S.PinSel.MenuDelete") };
                miDel.Click += delegate { DeleteRegion(hit); };
                menu.Items.Add(miDel);

                var miCopy = new MenuItem { Header = Loc.T("S.Board.MenuCopyRoi") };
                miCopy.Click += delegate
                {
                    _clipRegion = hit.Clone();
                    SetHint(Loc.T("S.PatTpl.RegionCopied"));
                };
                menu.Items.Add(miCopy);
            }
            else
            {
                var miSave = new MenuItem { Header = Loc.T("S.Board.MenuSaveRaw") };
                miSave.Click += delegate { SaveTrainingImage(); };
                menu.Items.Add(miSave);

                var miPaste = new MenuItem
                {
                    Header = Loc.T("S.Board.MenuPasteRoi"),
                    IsEnabled = _clipRegion != null && !canvas.RegionsLocked
                };
                miPaste.Click += delegate { PasteRegion(imgPt); };
                menu.Items.Add(miPaste);

                menu.Items.Add(new Separator());

                var miLock = new MenuItem
                {
                    Header = Loc.T("S.Board.MenuRoiLock"),
                    IsEnabled = !canvas.RegionsLocked,
                    IsChecked = canvas.RegionsLocked
                };
                miLock.Click += delegate { SetRegionsLocked(true); };
                menu.Items.Add(miLock);

                var miUnlock = new MenuItem
                {
                    Header = Loc.T("S.Board.MenuRoiUnlock"),
                    IsEnabled = canvas.RegionsLocked
                };
                miUnlock.Click += delegate { SetRegionsLocked(false); };
                menu.Items.Add(miUnlock);

                var miClear = new MenuItem
                {
                    Header = Loc.T("S.Board.MenuClearRoi"),
                    IsEnabled = !canvas.RegionsLocked
                                && (_spec.Regions.Count > 0 || !string.IsNullOrEmpty(_spec.MaskStrokesText))
                };
                miClear.Click += delegate { BtnClearRegions_Click(null, null); };
                menu.Items.Add(miClear);
            }

            menu.IsOpen = true;
        }

        private void DeleteRegion(TemplateRegion r)
        {
            if (r == null || canvas.RegionsLocked) return;
            _spec.Regions.Remove(r);
            if (ReferenceEquals(canvas.Selected, r)) canvas.Selected = null;
            canvas.InvalidateVisual();
            RefreshRegions();
            RefreshRegionInfo();
            Log.Info("[模板编辑] 右键删除区域");
        }

        private void PasteRegion(Point imgPt)
        {
            if (_clipRegion == null) return;

            TemplateRegion r = _clipRegion.Clone();
            double cx, cy;
            r.GetCenter(out cx, out cy);
            double dx = imgPt.X - cx, dy = imgPt.Y - cy;
            r.Cx += dx; r.Cy += dy;
            if (r.Points != null)
            {
                for (int i = 0; i + 1 < r.Points.Count; i += 2)
                {
                    r.Points[i] += dx;
                    r.Points[i + 1] += dy;
                }
            }

            _spec.Regions.Add(r);
            canvas.Selected = r;
            canvas.InvalidateVisual();
            RefreshRegions();
            RefreshRegionInfo();
            Log.Info("[模板编辑] 右键粘贴区域");
        }

        private void SetRegionsLocked(bool locked)
        {
            canvas.RegionsLocked = locked;
            SetHint(locked ? Loc.T("S.Board.RoiLocked") : Loc.T("S.Board.RoiUnlocked"));
            Log.Info(locked ? "[模板编辑] 区域已锁定" : "[模板编辑] 区域已解锁");
        }

        private void SaveTrainingImage()
        {
            if (_display == null)
            {
                Warn(Loc.T("S.Board.NoRawImage"));
                return;
            }

            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Filter = Loc.T("S.Board.ImageFilter"),
                FileName = "template_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"),
                Title = Loc.T("S.Board.MenuSaveRaw")
            };
            if (dlg.ShowDialog(this) != true) return;

            try
            {
                BitmapEncoder enc = dlg.FileName.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase)
                    ? (BitmapEncoder)new BmpBitmapEncoder()
                    : new PngBitmapEncoder();
                enc.Frames.Add(BitmapFrame.Create(_display));
                using (var fs = System.IO.File.Create(dlg.FileName)) enc.Save(fs);
                SetHint(Loc.T("S.Board.RawSaved"));
                Log.Info("[模板编辑] 已保存原始图：" + dlg.FileName);
            }
            catch (Exception ex)
            {
                Log.Error("[模板编辑] 保存原始图失败：" + ex.Message);
                Warn(ex.Message);
            }
        }

        private void SetHint(string text)
        {
            if (txtHint != null) txtHint.Text = text;
        }

        private void LoadParamsToUi()
        {
            _loading = true;
            try
            {
                cbScaleMode.SelectedIndex = _spec.ScaleAuto ? 0 : 1;
                cbEdgeMode.SelectedIndex = _spec.EdgeAuto ? 0 : 1;
                cbChainMode.SelectedIndex = _spec.ChainAuto ? 0 : 1;

                txtSpeed.Text = PickText(_spec.ScaleAuto, _spec.SpeedScale, _spec.ActualSpeedScale);
                txtFeature.Text = PickText(_spec.ScaleAuto, _spec.FeatureScale, _spec.ActualFeatureScale);
                txtEdge.Text = PickText(_spec.EdgeAuto, _spec.EdgeThreshold, _spec.ActualEdgeThreshold);
                txtChain.Text = PickText(_spec.ChainAuto, _spec.MinChainLen, _spec.ActualMinChainLen);
            }
            finally
            {
                _loading = false;
            }
            ApplyModeEnableState();
        }

        private static string PickText(bool auto, int manual, int actual)
        {
            if (!auto) return manual.ToString(CultureInfo.InvariantCulture);
            return actual > 0 ? actual.ToString(CultureInfo.InvariantCulture) : "—";
        }

        private void ApplyModeEnableState()
        {
            bool scaleAuto = cbScaleMode.SelectedIndex == 0;
            bool edgeAuto = cbEdgeMode.SelectedIndex == 0;
            bool chainAuto = cbChainMode.SelectedIndex == 0;

            SetTunable(txtSpeed, !scaleAuto);
            SetTunable(txtFeature, !scaleAuto);
            SetTunable(txtEdge, !edgeAuto);
            SetTunable(txtChain, !chainAuto);
        }

        private static void SetTunable(TextBox box, bool enabled)
        {
            if (box == null) return;
            box.IsEnabled = enabled;
            box.Opacity = enabled ? 1.0 : 0.55;
            box.IsTabStop = enabled;
        }

        private void CbScaleMode_Changed(object sender, SelectionChangedEventArgs e) { if (!_loading) { ApplyModeEnableState(); } }
        private void CbEdgeMode_Changed(object sender, SelectionChangedEventArgs e) { if (!_loading) { ApplyModeEnableState(); } }
        private void CbChainMode_Changed(object sender, SelectionChangedEventArgs e) { if (!_loading) { ApplyModeEnableState(); } }

        private bool ApplyParamsFromUi(bool strict)
        {
            _spec.ScaleAuto = cbScaleMode.SelectedIndex == 0;
            _spec.EdgeAuto = cbEdgeMode.SelectedIndex == 0;
            _spec.ChainAuto = cbChainMode.SelectedIndex == 0;

            if (!_spec.ScaleAuto)
            {
                int sp, ft;
                if (!TryInt(txtSpeed, 0, 20, out sp) || !TryInt(txtFeature, 0, 20, out ft))
                {
                    if (strict) Warn(Loc.T("S.PatTpl.ErrScaleRange"));
                    return false;
                }
                _spec.SpeedScale = sp;
                _spec.FeatureScale = ft;
            }

            if (!_spec.EdgeAuto)
            {
                int et;
                if (!TryInt(txtEdge, 1, 255, out et))
                {
                    if (strict) Warn(Loc.T("S.PatTpl.ErrEdgeRange"));
                    return false;
                }
                _spec.EdgeThreshold = et;
            }

            if (!_spec.ChainAuto)
            {
                int mc;
                if (!TryInt(txtChain, 0, 100000, out mc))
                {
                    if (strict) Warn(Loc.T("S.PatTpl.ErrChainRange"));
                    return false;
                }
                _spec.MinChainLen = mc;
            }
            return true;
        }

        private static bool TryInt(TextBox box, int min, int max, out int val)
        {
            val = 0;
            if (box == null) return false;
            if (!int.TryParse((box.Text ?? "").Trim(), NumberStyles.Integer,
                              CultureInfo.InvariantCulture, out val)) return false;
            return val >= min && val <= max;
        }

        private void BtnGenerate_Click(object sender, RoutedEventArgs e)
        {
            if (_gray == null)
            {
                Warn(Loc.T("S.PatTpl.ErrNoImage"));
                return;
            }
            if (!_spec.HasUsableRegion())
            {
                Warn(Loc.T("S.PatTpl.ErrNoRegion"));
                return;
            }
            if (!ApplyParamsFromUi(true)) return;

            btnGenerate.IsEnabled = false;
            txtGenInfo.Text = Loc.T("S.PatTpl.Generating");
            Cursor = Cursors.Wait;

            try
            {
                Artifact = TemplatePreview.Generate(_gray, _gw, _gh, _spec);
                ApplyArtifactToSpec(Artifact);

                canvas.Outlines = Artifact.Contours == null
                    ? null
                    : Artifact.Contours.Select(delegate (List<float> c) { return c.ToArray(); }).ToList();
                canvas.InvalidateVisual();

                _spec.SetContours(Artifact.Contours);

                ShowGenerateResult(Artifact);

            }
            catch (Exception ex)
            {
                txtGenInfo.Text = ex.Message;
                Log.Error("[模板编辑] 生成异常：" + ex);
            }
            finally
            {
                btnGenerate.IsEnabled = true;
                Cursor = Cursors.Arrow;
            }

            LoadParamsToUi();
        }

        private void ShowGenerateResult(TemplatePreview art)
        {
            txtGenInfo.Text = Loc.F("S.PatTpl.GenerateOkDetail",
                art.OutlineCount, art.EdgePointCount, art.Coverage * 100.0);

            if (art.IsWeak)
            {
                txtGenInfo.Text += "\n" + Loc.T("S.PatTpl.WeakHint");
                txtGenInfo.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xA5, 0x3D));
            }
            else
            {
                txtGenInfo.Foreground = TryFindResource("ThemeSubText") as Brush ?? Brushes.Gray;
            }
        }

        private void ApplyArtifactToSpec(TemplatePreview art)
        {
            if (art == null) return;

            _spec.OutlineCount = art.OutlineCount;
            _spec.Coverage = art.Coverage;
            _spec.ModelSize = art.ModelSize;
            _spec.ActualSpeedScale = art.ActualSpeedScale;
            _spec.ActualFeatureScale = art.ActualFeatureScale;
            _spec.ActualEdgeThreshold = art.ActualEdgeThreshold;
            _spec.ActualMinChainLen = art.ActualMinChainLen;

            _spec.ThumbBytes = art.ThumbGray;
            _spec.ThumbW = art.Tw;
            _spec.ThumbH = art.Th;
        }

        private bool _loadingRegions;

        private void RefreshRegions()
        {
            if (lbRegions == null) return;

            _loadingRegions = true;
            try
            {
                var rows = new List<RegionRowItem>();
                if (_spec.Regions != null)
                {
                    for (int i = 0; i < _spec.Regions.Count; i++)
                    {
                        TemplateRegion r = _spec.Regions[i];
                        if (r == null) continue;
                        rows.Add(new RegionRowItem
                        {
                            Region = r,
                            Name = DescribeRegion(i + 1, r),
                            IsMask = r.IsMask,
                            IsVisible = r.Visible,
                            EyeTip = r.Visible ? Loc.T("S.PatTpl.RowHide") : Loc.T("S.PatTpl.RowShow"),
                            MaskTip = r.IsMask ? Loc.T("S.PatTpl.SetActive") : Loc.T("S.PatTpl.SetMask"),
                            DelTip = Loc.T("S.PatTpl.RowDelete"),
                        });
                    }
                }

                lbRegions.ItemsSource = rows;

                TemplateRegion sel = canvas.Selected;
                int idx = -1;
                for (int i = 0; i < rows.Count; i++)
                {
                    if (ReferenceEquals(rows[i].Region, sel)) { idx = i; break; }
                }
                lbRegions.SelectedIndex = idx;
            }
            finally
            {
                _loadingRegions = false;
            }
        }

        private string DescribeRegion(int seq, TemplateRegion r)
        {
            string shape = r.Shape == TemplateRegionShape.Circle ? Loc.T("S.PatTpl.RegionCircle")
                         : r.Shape == TemplateRegionShape.Polygon ? Loc.T("S.PatTpl.RegionPoly")
                         : Loc.T("S.PatTpl.RegionRect");

            double x0, y0, x1, y1;
            r.GetBounds(out x0, out y0, out x1, out y1);

            return string.Format(CultureInfo.InvariantCulture,
                "{0}. {1}  {2:F0}×{3:F0}", seq, shape, x1 - x0, y1 - y0);
        }

        private void SyncRegionSelection()
        {
            if (_loadingRegions || lbRegions == null) return;

            _loadingRegions = true;
            try
            {
                var rows = lbRegions.ItemsSource as List<RegionRowItem>;
                int idx = -1;
                if (rows != null)
                {
                    for (int i = 0; i < rows.Count; i++)
                    {
                        if (ReferenceEquals(rows[i].Region, canvas.Selected)) { idx = i; break; }
                    }
                }
                lbRegions.SelectedIndex = idx;
            }
            finally
            {
                _loadingRegions = false;
            }
        }

        private void LbRegions_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_loadingRegions) return;

            var row = lbRegions.SelectedItem as RegionRowItem;
            if (row == null) return;

            canvas.Tool = TemplateEditTool.Select;
            canvas.Selected = row.Region;
        }

        private void RegionRow_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (((ListBoxItem)sender).IsSelected && canvas.Tool != TemplateEditTool.Select)
                canvas.Tool = TemplateEditTool.Select;
        }

        private void RowIcon_Click(object sender, RoutedEventArgs e)
        {
            var fe = sender as FrameworkElement;
            if (fe == null) return;

            var row = fe.DataContext as RegionRowItem;
            if (row == null || row.Region == null) return;

            bool deleted = false;

            switch (fe.Tag as string)
            {
                case "eye":
                    row.Region.Visible = !row.Region.Visible;
                    Log.Info(string.Format("[模板编辑] 区域{0}：{1}",
                        row.Region.Visible ? "显示" : "隐藏", row.Name));
                    break;

                case "mask":
                    row.Region.IsMask = !row.Region.IsMask;
                    Log.Info(string.Format("[模板编辑] 区域切换为{0}", row.Region.IsMask ? "屏蔽" : "参与"));
                    break;

                case "del":
                    if (_spec.Regions != null) _spec.Regions.Remove(row.Region);
                    if (ReferenceEquals(canvas.Selected, row.Region)) canvas.Selected = null;
                    deleted = true;
                    Log.Info("[模板编辑] 已删除区域：" + row.Name);
                    break;
            }

            if (!deleted) canvas.Selected = row.Region;
            canvas.InvalidateVisual();
            RefreshRegions();
            RefreshRegionInfo();
            canvas.Focus();
        }

        private void BtnClearRegions_Click(object sender, RoutedEventArgs e)
        {
            bool hasRegions = _spec.Regions != null && _spec.Regions.Count > 0;
            bool hasMask = !string.IsNullOrEmpty(_spec.MaskStrokesText);
            if (!hasRegions && !hasMask) return;

            if (MessageBox.Show(this, Loc.T("S.PatTpl.ConfirmClearRegions"), Loc.T("S.Msg.Tip"),
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

            _spec.Regions.Clear();
            _spec.SetContours(null);
            _spec.ClearMaskStrokes();
            canvas.SetMaskStrokes(null);
            canvas.Selected = null;
            canvas.Outlines = null;
            canvas.InvalidateVisual();
            RefreshRegions();
            RefreshRegionInfo();

            Log.Info("[模板编辑] 已清空全部区域");
        }

        private void Tool_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn == null) return;

            if (popupBrush != null) popupBrush.IsOpen = false;
            string tag = btn.Tag as string ?? "rect";
            switch (tag)
            {
                case "select": canvas.Tool = TemplateEditTool.Select; break;
                case "circle": canvas.Tool = TemplateEditTool.Circle; break;
                case "poly": canvas.Tool = TemplateEditTool.Polygon; break;
                case "eraser": canvas.Tool = TemplateEditTool.Eraser; break;
                default: canvas.Tool = TemplateEditTool.Rectangle; break;
            }
            UpdateToolButtons();
            canvas.Focus();
        }

        private void BtnToolEraser_Click(object sender, RoutedEventArgs e)
        {
            bool wasEraser = canvas.Tool == TemplateEditTool.Eraser;
            Point pos = Mouse.GetPosition(btnToolEraser);
            bool hitCorner = pos.X >= btnToolEraser.ActualWidth - 10 && pos.Y >= btnToolEraser.ActualHeight - 10;

            canvas.Tool = TemplateEditTool.Eraser;
            UpdateToolButtons();

            if (hitCorner || wasEraser)
                popupBrush.IsOpen = !popupBrush.IsOpen;
            else
                popupBrush.IsOpen = false;

            if (!popupBrush.IsOpen)
                canvas.Focus();
        }

        private void BtnToolEraser_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            canvas.Tool = TemplateEditTool.Eraser;
            UpdateToolButtons();
            popupBrush.IsOpen = true;
            e.Handled = true;
        }

        private void UpdateToolButtons()
        {
            var accent = new SolidColorBrush(Color.FromRgb(0x3B, 0x9E, 0xFF));
            var normal = TryFindResource("ThemeBorder") as Brush ?? Brushes.Gray;

            SetActive(btnToolSelect, canvas.Tool == TemplateEditTool.Select, accent, normal);
            SetActive(btnToolRect, canvas.Tool == TemplateEditTool.Rectangle, accent, normal);
            SetActive(btnToolCircle, canvas.Tool == TemplateEditTool.Circle, accent, normal);
            SetActive(btnToolPoly, canvas.Tool == TemplateEditTool.Polygon, accent, normal);
            SetActive(btnToolEraser, canvas.Tool == TemplateEditTool.Eraser, accent, normal);
        }

        private static void SetActive(Button b, bool on, Brush accent, Brush normal)
        {
            if (b == null) return;
            b.BorderBrush = on ? accent : normal;
            b.BorderThickness = new Thickness(on ? 2 : 1);
        }

        private void RefreshRegionInfo()
        {
            int total = _spec.Regions == null ? 0 : _spec.Regions.Count;
            int mask = _spec.Regions == null ? 0 : _spec.Regions.Count(delegate (TemplateRegion r) { return r != null && r.IsMask; });
            if (txtHint != null)
                txtHint.Text = Loc.F("S.PatTpl.RegionInfo", total, mask);
        }

        private void BtnZoomIn_Click(object sender, RoutedEventArgs e) { canvas.ZoomBy(1.25); UpdateZoomText(); }
        private void BtnZoomOut_Click(object sender, RoutedEventArgs e) { canvas.ZoomBy(1 / 1.25); UpdateZoomText(); }
        private void BtnZoomFit_Click(object sender, RoutedEventArgs e) { canvas.FitToWindow(); UpdateZoomText(); }

        private void SldBrush_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            int v = (int)Math.Round(e.NewValue);
            if (txtBrushValue != null)
                txtBrushValue.Text = v + " px";

            if (canvas == null) return;
            canvas.BrushRadius = v;
        }

        private void UpdateZoomText()
        {
            if (txtZoom != null) txtZoom.Text = canvas.ZoomPercent + "%";
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (!_spec.HasUsableRegion())
            {
                Warn(Loc.T("S.PatTpl.ErrNoRegion"));
                return;
            }
            if (!ApplyParamsFromUi(true)) return;

            if (Artifact == null && string.IsNullOrEmpty(_spec.ModelFile)
                && string.IsNullOrEmpty(_spec.TrainImagePath) && !string.IsNullOrEmpty(_displayedGridImagePath))
                _spec.TrainImagePath = _displayedGridImagePath;

            try
            {
                DialogResult = true;
            }
            catch (InvalidOperationException ex)
            {
                Log.Error("[模板编辑] 设置 DialogResult 失败（模态已结束？）→ 改为 Close：" + ex.Message);
                Close();
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                DialogResult = false;
            }
            catch (InvalidOperationException)
            {
                Close();
            }
        }

        private void Warn(string msg)
        {
            MessageBox.Show(this, msg, Loc.T("S.Msg.Tip"), MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    public class RegionRowItem
    {
        public TemplateRegion Region { get; set; }
        public string Name { get; set; }
        public bool IsMask { get; set; }
        public bool IsVisible { get; set; }
        public string EyeTip { get; set; }
        public string MaskTip { get; set; }
        public string DelTip { get; set; }
    }
}
