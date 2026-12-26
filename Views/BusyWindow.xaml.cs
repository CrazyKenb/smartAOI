using System;
using System.Windows;
using System.Windows.Media;

namespace SmartAOI.Views
{

    public partial class BusyWindow : Window
    {
        public BusyWindow()
        {
            InitializeComponent();
        }

        public void SetText(string text)
        {
            try { txtText.Text = text ?? ""; } catch (Exception) { }
        }

        public void ApplyTheme(Color panel, Color border, Color text)
        {
            try
            {
                bdCard.Background = Frozen(panel);
                bdCard.BorderBrush = Frozen(border);
                txtText.Foreground = Frozen(text);
            }
            catch (Exception) { }
        }

        private static SolidColorBrush Frozen(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public void CenterOn(Rect ownerRect)
        {
            try
            {
                UpdateLayout();
                double w = ActualWidth > 0 ? ActualWidth : Width;
                double h = ActualHeight > 0 ? ActualHeight : 120;
                Left = ownerRect.Left + (ownerRect.Width - w) / 2.0;
                Top = ownerRect.Top + (ownerRect.Height - h) / 2.0;
            }
            catch (Exception) { }
        }
    }
}
