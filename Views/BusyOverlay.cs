using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace SmartAOI.Views
{

    public static class BusyOverlay
    {
        private static readonly object _gate = new object();
        private static Thread _thread;
        private static BusyWindow _window;
        private static Dispatcher _dispatcher;

        private static readonly List<Window> _disabled = new List<Window>();

        public static bool IsShowing
        {
            get { lock (_gate) return _thread != null; }
        }

        public static void Show(string text, Window owner)
        {
            lock (_gate)
            {
                if (_dispatcher != null)
                {
                    SetTextCore(text);
                    return;
                }

                Rect rect = Rect.Empty;
                if (owner != null)
                {
                    try { rect = new Rect(owner.Left, owner.Top, owner.ActualWidth, owner.ActualHeight); }
                    catch (Exception) { rect = Rect.Empty; }
                }

                Color panelColor = ThemeColor("ThemePanelBg", Color.FromRgb(0x2A, 0x2A, 0x2A));
                Color borderColor = ThemeColor("ThemeBorder", Color.FromRgb(0x4A, 0x4A, 0x4A));
                Color textColor = ThemeColor("ThemeText", Color.FromRgb(0xF0, 0xF0, 0xF0));

                var ready = new ManualResetEventSlim(false);
                _thread = new Thread(delegate()
                {
                    try
                    {
                        _dispatcher = Dispatcher.CurrentDispatcher;
                        var win = new BusyWindow();
                        win.ApplyTheme(panelColor, borderColor, textColor);
                        win.SetText(text);
                        _window = win;
                        win.Show();
                        if (rect != Rect.Empty && rect.Width > 1 && rect.Height > 1) win.CenterOn(rect);
                        ready.Set();
                        Dispatcher.Run();
                    }
                    catch (Exception)
                    {
                        ready.Set();
                    }
                });
                _thread.SetApartmentState(ApartmentState.STA);
                _thread.IsBackground = true;
                _thread.Start();

                bool shown = ready.Wait(2000);
                if (shown && _dispatcher != null) BlockInput(owner);
            }
        }

        private static void BlockInput(Window owner)
        {
            var wins = new List<Window>();
            try
            {
                if (owner != null) wins.Add(owner);

                Window main = Application.Current != null ? Application.Current.MainWindow : null;
                if (main != null && !wins.Contains(main)) wins.Add(main);

                Window p = owner != null ? owner.Owner : null;
                while (p != null && !wins.Contains(p)) { wins.Add(p); p = p.Owner; }
            }
            catch (Exception) { }

            foreach (Window w in wins)
            {
                try
                {

                    if (w != null && w.IsEnabled)
                    {
                        w.IsEnabled = false;
                        _disabled.Add(w);
                    }
                }
                catch (Exception) { }
            }
        }

        private static void UnblockInput()
        {
            for (int i = _disabled.Count - 1; i >= 0; i--)
            {
                try { if (_disabled[i] != null) _disabled[i].IsEnabled = true; }
                catch (Exception) { }
            }
            _disabled.Clear();
        }

        public static void SetText(string text)
        {
            lock (_gate) { SetTextCore(text); }
        }

        private static void SetTextCore(string text)
        {
            Dispatcher d = _dispatcher;
            BusyWindow w = _window;
            if (d == null || w == null) return;
            try
            {
                d.BeginInvoke(new Action(delegate()
                {
                    try { if (w != null) w.SetText(text); } catch (Exception) { }
                }));
            }
            catch (Exception) { }
        }

        private static Color ThemeColor(string key, Color fallback)
        {
            try
            {
                Application app = Application.Current;
                if (app == null) return fallback;
                object o = app.TryFindResource(key);
                var b = o as SolidColorBrush;
                if (b != null) return b.Color;
                if (o is Color) return (Color)o;
            }
            catch (Exception) { }
            return fallback;
        }

        public static void Close()
        {
            lock (_gate)
            {
                Thread t = _thread;
                Dispatcher d = _dispatcher;
                BusyWindow w = _window;
                _thread = null;
                _dispatcher = null;
                _window = null;

                try
                {
                    if (t == null) return;

                    try
                    {
                        if (d != null)
                        {
                            d.BeginInvoke(new Action(delegate()
                            {
                                try { if (w != null) w.Close(); } catch (Exception) { }
                                try { Dispatcher.CurrentDispatcher.InvokeShutdown(); } catch (Exception) { }
                            }));
                        }
                    }
                    catch (Exception) { }

                    try { t.Join(1500); } catch (Exception) { }
                }
                finally
                {

                    UnblockInput();
                }
            }
        }
    }
}
