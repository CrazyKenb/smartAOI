using SmartAOI.Core.Mock;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SmartAOI.Core.Localization;
using SmartAOI.Core.Utility;
using SmartAOI.Models;

namespace SmartAOI.Views
{

    public partial class PatternTemplateDialog : Window
    {
        private readonly PatternSearchConfig _cfg;
        private readonly Func<int, BitmapSource> _tileProvider;
        private readonly double _tileMmPerPx;
        private readonly double _sourceMmPerPx;
        private readonly string _materialProjectPath;
        private readonly Func<int, string> _gridImagePath;
        private readonly int[] _materialGrids;

        private readonly List<PatternTemplateSpec> _templates = new List<PatternTemplateSpec>();

        private readonly Dictionary<int, TemplatePreview> _artifacts
            = new Dictionary<int, TemplatePreview>();

        private readonly bool _hideRunParams;

        private int _curIndex = -1;
        private bool _loadingUi = true;

        private byte[] _gray;
        private int _gw, _gh;

        private double _seedCx, _seedCy;

        public PatternSearchConfig Config { get { return _cfg; } }

        public Dictionary<int, TemplatePreview> Artifacts { get { return _artifacts; } }

        public List<PatternTemplateSpec> AbsoluteTemplates { get { return _templates; } }

        public bool UsingLocalImage { get { return !string.IsNullOrEmpty(_cfg.LocalImagePath); } }

        public PatternTemplateDialog(PatternSearchConfig cfg,
                                     Func<int, BitmapSource> tileProvider,
                                     double tileMmPerPx, double sourceMmPerPx,
                                     string titleKey = null,
                                     string materialProjectPath = null,
                                     Func<int, string> gridImagePath = null,
                                     int[] materialGrids = null)
        {
            InitializeComponent();

            _cfg = cfg == null ? new PatternSearchConfig() : cfg.Clone();
            _tileProvider = tileProvider;
            _tileMmPerPx = tileMmPerPx;
            _sourceMmPerPx = sourceMmPerPx;
            _materialProjectPath = materialProjectPath;
            _gridImagePath = gridImagePath;
            _materialGrids = materialGrids;

            titleBar.Title = Loc.T(string.IsNullOrEmpty(titleKey) ? "S.PatTpl.Title" : titleKey);
            Title = titleBar.Title;

            _hideRunParams = string.Equals(titleKey, "S.PatTpl.TitleMat", StringComparison.Ordinal);

            _seedCx = _cfg.SeedCx;
            _seedCy = _cfg.SeedCy;

            if (_hideRunParams)
            {
                try { tabControl.Items.Remove(tabRunParams); } catch (Exception) { }
            }
            else
            {
                LoadRunParamsToUi();
            }

            if (!LoadImage())
            {

                txtImageSource.Text = Loc.T("S.PatTpl.ImageMissing");
            }

            LoadTemplatesFromConfig();
            RefreshTemplateList(0);
            _loadingUi = false;

            Log.Info(string.Format(CultureInfo.InvariantCulture,
                "[轮廓匹配] 打开配置：图 {0}×{1}，来源 {2}，种子中心 ({3:F1},{4:F1})，{5} 个模板",
                _gw, _gh,
                UsingLocalImage ? ("本地图像 " + System.IO.Path.GetFileName(_cfg.LocalImagePath ?? ""))
                                : ("格 " + _cfg.GridIndex),
                _seedCx, _seedCy, _templates.Count));
        }

        private bool LoadImage()
        {
            BitmapSource bmp = null;

            try
            {
                if (UsingLocalImage)
                {
                    var bi = new BitmapImage();
                    bi.BeginInit();
                    bi.UriSource = new Uri(_cfg.LocalImagePath, UriKind.Absolute);
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                    bi.EndInit();
                    bi.Freeze();
                    bmp = bi;
                    txtImageSource.Text = System.IO.Path.GetFileName(_cfg.LocalImagePath);
                }
                else if (_tileProvider != null && _cfg.GridIndex >= 0)
                {

                    bmp = _tileProvider(_cfg.GridIndex);
                    txtImageSource.Text = Loc.F("S.PatTpl.ImageFromGrid", _cfg.GridIndex);
                }
            }
            catch (Exception ex)
            {
                Log.Error("[轮廓匹配] 图像载入失败：" + ex.Message);
            }

            if (bmp == null)
            {
                txtImageSize.Text = "";
                return false;
            }

            _gray = ToGray(bmp, out _gw, out _gh);
            if (_gray == null)
            {
                txtImageSize.Text = "";
                return false;
            }

            _cfg.TrainImgW = _gw;
            _cfg.TrainImgH = _gh;

            bool isOriginTier = _hideRunParams || UsingLocalImage || _gw >= 3000;
            _cfg.TrainMmPerPx = isOriginTier
                ? (_sourceMmPerPx > 0 ? _sourceMmPerPx : 0.0048)
                : (_tileMmPerPx > 0 ? _tileMmPerPx : 0.0096);

            txtImageSize.Text = string.Format(CultureInfo.InvariantCulture,
                "{0}×{1}  ·  {2:F4} mm/px",
                _gw, _gh, _cfg.TrainMmPerPx);

            if (_seedCx <= 0 || _seedCy <= 0)
            {
                _seedCx = _gw / 2.0;
                _seedCy = _gh / 2.0;
            }
            return true;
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

        private void LoadRunParamsToUi()
        {
            if (_hideRunParams) return;
            _loadingUi = true;
            try
            {
                txtMinScore.Text = _cfg.MinScore.ToString("0.###", CultureInfo.InvariantCulture);
                txtMaxMatch.Text = _cfg.MaxMatchNum.ToString(CultureInfo.InvariantCulture);
                txtAngleStart.Text = _cfg.AngleStart.ToString("0.###", CultureInfo.InvariantCulture);
                txtAngleEnd.Text = _cfg.AngleEnd.ToString("0.###", CultureInfo.InvariantCulture);
                txtMaxOverlap.Text = _cfg.MultiPatternOverlap.ToString(CultureInfo.InvariantCulture);
            }
            finally
            {
                _loadingUi = false;
            }
        }

        private bool SaveRunParamsFromUi()
        {

            if (_hideRunParams) return true;

            float minScore;
            if (!float.TryParse((txtMinScore.Text ?? "").Trim(), NumberStyles.Float,
                                CultureInfo.InvariantCulture, out minScore) || minScore < 0.01f || minScore > 1f)
            {
                Warn(Loc.T("S.PatTpl.ErrMinScore"));
                return false;
            }

            int maxMatch;
            if (!int.TryParse((txtMaxMatch.Text ?? "").Trim(), out maxMatch) || maxMatch < 1 || maxMatch > 100000)
            {
                Warn(Loc.T("S.PatTpl.ErrMaxMatch"));
                return false;
            }

            float a1, a2;
            if (!float.TryParse((txtAngleStart.Text ?? "").Trim(), NumberStyles.Float,
                                CultureInfo.InvariantCulture, out a1) || a1 < -180f || a1 > 180f ||
                !float.TryParse((txtAngleEnd.Text ?? "").Trim(), NumberStyles.Float,
                                CultureInfo.InvariantCulture, out a2) || a2 < -180f || a2 > 180f)
            {
                Warn(Loc.T("S.PatTpl.ErrAngleRange"));
                return false;
            }

            int maxOverlap;
            if (!int.TryParse((txtMaxOverlap.Text ?? "").Trim(), out maxOverlap) || maxOverlap < 0 || maxOverlap > 100)
            {
                Warn(Loc.T("S.PatTpl.ErrMaxOverlap"));
                return false;
            }

            _cfg.MinScore = minScore;
            _cfg.MaxMatchNum = maxMatch;
            _cfg.AngleStart = a1;
            _cfg.AngleEnd = a2;
            _cfg.MultiPatternOverlap = maxOverlap;
            return true;
        }

        private void ResolveSeed(PatternTemplateSpec t, out double sx, out double sy)
        {
            if (t != null && t.HasOwnSeed())
            {
                sx = t.SeedCx;
                sy = t.SeedCy;
                return;
            }
            sx = _seedCx;
            sy = _seedCy;
        }

        private void LoadTemplatesFromConfig()
        {
            _templates.Clear();
            if (_cfg.Templates == null) return;

            for (int i = 0; i < _cfg.Templates.Count; i++)
            {
                PatternTemplateSpec t = _cfg.Templates[i];
                if (t == null) continue;
                PatternTemplateSpec c = t.Clone();
                double sx, sy;
                if (_hideRunParams && !c.HasOwnSeed())
                {

                    sx = _cfg.SeedCx;
                    sy = _cfg.SeedCy;
                }
                else
                {
                    ResolveSeed(c, out sx, out sy);
                }
                c.Translate(sx, sy);
                _templates.Add(c);
            }
        }

        private void RefreshTemplateList(int selectIndex)
        {
            _loadingUi = true;
            try
            {

                var rows = new List<TemplateRowItem>(_templates.Count);
                for (int i = 0; i < _templates.Count; i++)
                {
                    PatternTemplateSpec t = _templates[i];
                    rows.Add(new TemplateRowItem
                    {
                        TemplateIndex = i,
                        Index = i.ToString(CultureInfo.InvariantCulture),
                        Name = string.IsNullOrEmpty(t.Name) ? Loc.T("S.PatTpl.NewTemplate") : t.Name,
                        Enabled = t.Enabled,
                        CanUp = i > 0,
                        CanDown = i < _templates.Count - 1,
                        Status = t.ModelSize > 0 ? "" : Loc.T("S.PatTpl.NotGeneratedShort"),
                        ToggleTip = t.Enabled ? Loc.T("S.PatTpl.DisableTemplate") : Loc.T("S.PatTpl.EnableTemplate"),
                    });
                }
                lbTemplates.ItemsSource = rows;

                if (_templates.Count == 0)
                {
                    _curIndex = -1;
                    lbTemplates.SelectedIndex = -1;
                    imgThumb.Source = null;
                    txtTplInfo.Text = Loc.T("S.PatTpl.NoTemplate");
                    btnEditTemplate.IsEnabled = false;
                    btnDelAll.IsEnabled = false;
                }
                else
                {
                    _curIndex = Math.Max(0, Math.Min(selectIndex, _templates.Count - 1));
                    lbTemplates.SelectedIndex = _curIndex;
                    btnEditTemplate.IsEnabled = true;
                    btnDelAll.IsEnabled = true;
                }
            }
            finally
            {
                _loadingUi = false;
            }
            ShowCurrentTemplate();
        }

        private void ShowCurrentTemplate()
        {
            bool prevLoading = _loadingUi;
            _loadingUi = true;
            try
            {
                ShowCurrentTemplateCore();
            }
            finally
            {
                _loadingUi = prevLoading;
            }
        }

        private void ShowCurrentTemplateCore()
        {
            if (_curIndex < 0 || _curIndex >= _templates.Count)
            {
                imgThumb.Source = null;
                txtTplInfo.Text = Loc.T("S.PatTpl.NoTemplate");
                return;
            }

            PatternTemplateSpec t = _templates[_curIndex];
            imgThumb.Source = MakeThumb(t);

            int regions = t.Regions == null ? 0 : t.Regions.Count;
            int masks = t.Regions == null ? 0 : t.Regions.Count(delegate (TemplateRegion r) { return r != null && r.IsMask; });

            string info = Loc.F("S.PatTpl.TemplateSummary", regions, masks, t.OutlineCount);
            if (t.ModelSize > 0)
                info += "  ·  " + Loc.F("S.PatTpl.ModelSize", t.ModelSize);
            else
                info += "  ·  " + Loc.T("S.PatTpl.NotGenerated");

            if (t.OutlineCount > 0 && (t.OutlineCount < 2 || t.Coverage < 0.005))
                info += "\n" + Loc.T("S.PatTpl.WeakShort");

            txtTplInfo.Text = info;
        }

        private static BitmapSource MakeThumb(PatternTemplateSpec t)
        {
            if (t == null || t.ThumbBytes == null || t.ThumbW <= 0 || t.ThumbH <= 0) return null;
            if (t.ThumbBytes.Length < t.ThumbW * t.ThumbH) return null;

            var bmp = BitmapSource.Create(t.ThumbW, t.ThumbH, 96, 96,
                PixelFormats.Gray8, null, t.ThumbBytes, t.ThumbW);
            bmp.Freeze();
            return bmp;
        }

        private void LbTemplates_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_loadingUi) return;
            _curIndex = lbTemplates.SelectedIndex;
            ShowCurrentTemplate();
        }

        private void LbTemplates_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (_curIndex >= 0) OpenEditor();
        }

        private void BtnEditTemplate_Click(object sender, RoutedEventArgs e)
        {
            OpenEditor();
        }

        private void TemplateRowButton_Click(object sender, RoutedEventArgs e)
        {
            var fe = sender as FrameworkElement;
            if (fe == null) return;

            var row = fe.DataContext as TemplateRowItem;
            if (row == null) return;

            int i = row.TemplateIndex;
            if (i < 0 || i >= _templates.Count) return;

            switch (fe.Tag as string)
            {
                case "up":
                    if (i <= 0) return;
                    {
                        var t = _templates[i];
                        _templates.RemoveAt(i);
                        _templates.Insert(i - 1, t);
                        SwapArtifacts(i, i - 1);
                        RefreshTemplateList(i - 1);
                    }
                    break;

                case "down":
                    if (i >= _templates.Count - 1) return;
                    {
                        var t = _templates[i];
                        _templates.RemoveAt(i);
                        _templates.Insert(i + 1, t);
                        SwapArtifacts(i, i + 1);
                        RefreshTemplateList(i + 1);
                    }
                    break;

                case "del":
                    {
                        string name = _templates[i].Name;
                        _templates.RemoveAt(i);
                        RemoveArtifactAt(i);
                        Log.Info(string.Format(CultureInfo.InvariantCulture, "[轮廓匹配] 已删除模板「{0}」", name));
                        RefreshTemplateList(Math.Max(0, Math.Min(i, _templates.Count - 1)));
                    }
                    break;

                case "toggle":
                    {
                        PatternTemplateSpec t = _templates[i];
                        t.Enabled = !t.Enabled;
                        Log.Info(string.Format(CultureInfo.InvariantCulture,
                            "[轮廓匹配] 模板「{0}」{1}", t.Name, t.Enabled ? "已启用" : "已停用"));
                        RefreshTemplateList(i);
                    }
                    break;
            }

            e.Handled = true;
        }

        private void RemoveArtifactAt(int index)
        {
            var next = new Dictionary<int, TemplatePreview>();
            foreach (KeyValuePair<int, TemplatePreview> kv in _artifacts)
            {
                if (kv.Key == index) continue;
                int k = kv.Key > index ? kv.Key - 1 : kv.Key;
                next[k] = kv.Value;
            }
            _artifacts.Clear();
            foreach (KeyValuePair<int, TemplatePreview> kv in next)
                _artifacts[kv.Key] = kv.Value;
        }

        private void SwapArtifacts(int a, int b)
        {
            TemplatePreview ta, tb;
            bool hasA = _artifacts.TryGetValue(a, out ta);
            bool hasB = _artifacts.TryGetValue(b, out tb);
            _artifacts.Remove(a);
            _artifacts.Remove(b);
            if (hasB) _artifacts[a] = tb;
            if (hasA) _artifacts[b] = ta;
        }

        private void BtnNewTemplate_Click(object sender, RoutedEventArgs e)
        {

            int trainGrid = _cfg.TileGridIndex;
            if (!_hideRunParams)
            {
                PatternTemplateSpec first = _templates.FirstOrDefault(t => t != null && t.TrainGridIndex >= 0);
                if (first != null) trainGrid = first.TrainGridIndex;
            }

            var spec = new PatternTemplateSpec
            {
                Name = string.Format(CultureInfo.InvariantCulture,
                    "{0}{1}", Loc.T("S.PatTpl.NewTemplate"), _templates.Count + 1),
                Enabled = true,
                SeedCx = _hideRunParams ? _gw / 2.0 : _seedCx,
                SeedCy = _hideRunParams ? _gh / 2.0 : _seedCy,
                TrainGridIndex = trainGrid,
            };

            if (!_hideRunParams)
            {
                bool hasImage = _gray != null && _gw > 0 && _gh > 0;
                spec.Regions.Add(new TemplateRegion
                {
                    Shape = TemplateRegionShape.Rectangle,
                    Cx = hasImage ? _seedCx : 32,
                    Cy = hasImage ? _seedCy : 32,
                    W = hasImage ? Math.Max(32.0, _gw * 0.30) : 64,
                    H = hasImage ? Math.Max(32.0, _gh * 0.30) : 64,
                });
            }

            _templates.Add(spec);
            RefreshTemplateList(_templates.Count - 1);
            Log.Info("[轮廓匹配] 新建模板：" + spec.Name);
        }

        private void BtnDelAllTemplates_Click(object sender, RoutedEventArgs e)
        {
            if (_templates.Count == 0) return;
            if (MessageBox.Show(this, Loc.T("S.PatTpl.ConfirmDelAll"), Loc.T("S.Msg.Tip"),
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

            _templates.Clear();
            _artifacts.Clear();
            RefreshTemplateList(0);
        }

        private void OpenEditor()
        {
            if (_curIndex < 0 || _curIndex >= _templates.Count) return;

            PatternTemplateSpec cur = _templates[_curIndex];

            Log.Info(string.Format(CultureInfo.InvariantCulture,
                "[模板编辑] 模板「{0}」按种子 ({1:F1},{2:F1}) 打开（配置级 {3:F1},{4:F1}）",
                cur.Name, cur.HasOwnSeed() ? cur.SeedCx : _seedCx, cur.HasOwnSeed() ? cur.SeedCy : _seedCy,
                _seedCx, _seedCy));

            _artifacts.TryGetValue(_curIndex, out var pendingArtifact);
            var dlg = new TemplateEditorWindow(cur.Name, cur.Clone(), _cfg, _tileProvider,
                                               _tileMmPerPx, _sourceMmPerPx,
                                               _materialProjectPath, _gridImagePath,
                                               _materialGrids, pendingArtifact)
            {
                Owner = this,
            };

            if (dlg.ShowDialog() != true) return;

            _templates[_curIndex] = dlg.Spec;

            if (dlg.Artifact != null) _artifacts[_curIndex] = dlg.Artifact;
            else if (dlg.TrainingImageChanged) _artifacts.Remove(_curIndex);
            RefreshTemplateList(_curIndex);

            Log.Info(string.Format(CultureInfo.InvariantCulture,
                "[轮廓匹配] 模板「{0}」已编辑：区域 {1} 个，轮廓 {2} 条{3}",
                dlg.Spec.Name, dlg.Spec.Regions == null ? 0 : dlg.Spec.Regions.Count,
                dlg.Spec.OutlineCount, ""));
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (_templates.Count == 0)
            {
                Warn(Loc.T("S.PatTpl.ErrNoTemplate"));
                return;
            }
            if (!SaveRunParamsFromUi()) return;

            _cfg.Templates = new List<PatternTemplateSpec>();
            for (int i = 0; i < _templates.Count; i++)
            {
                PatternTemplateSpec c = _templates[i].Clone();
                double sx, sy;
                ResolveSeed(c, out sx, out sy);
                c.Translate(-sx, -sy);

                c.SeedCx = sx;
                c.SeedCy = sy;
                _cfg.Templates.Add(c);
            }

            _cfg.SeedCx = _seedCx;
            _cfg.SeedCy = _seedCy;
            _cfg.TrainImgW = _gw;
            _cfg.TrainImgH = _gh;

            try
            {
                DialogResult = true;
            }
            catch (InvalidOperationException ex)
            {
                Log.Error("[轮廓匹配] 设置 DialogResult 失败（模态已结束？）→ 改为 Close：" + ex.Message);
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

    public class TemplateRowItem
    {
        public int TemplateIndex { get; set; }
        public string Index { get; set; }
        public string Name { get; set; }
        public string Status { get; set; }
        public bool Enabled { get; set; }
        public bool CanUp { get; set; }
        public bool CanDown { get; set; }
        public string ToggleTip { get; set; }
    }
}
