using SmartAOI.Core.Mock;
using System;
using System.Windows;
using SmartAOI.Core.Localization;

namespace SmartAOI.Core
{

    public static class ThemeManager
    {

        public static event Action ThemeChanged;

        public static bool IsDark
        {
            get { return !string.Equals(SysParam.Instance.CurrentTheme, "Light", StringComparison.OrdinalIgnoreCase); }
        }

        public static void Toggle()
        {
            bool toLight = IsDark;
            var dict = new ResourceDictionary
            {
                Source = new Uri(toLight ? "Styles/LightTheme.xaml" : "Styles/DarkTheme.xaml", UriKind.Relative)
            };

            Loc.ReplaceFromFolder(Application.Current.Resources, "Styles/", dict);
            SysParam.Instance.CurrentTheme = toLight ? "Light" : "Dark";

            var h = ThemeChanged;
            if (h != null) h();
        }
    }
}
