using System;
using System.Windows;

namespace Tesselware.CrashDigest.Themes;

public static class ThemeService
{
    public static void Apply(bool dark)
    {
        var dictionaries = Application.Current.Resources.MergedDictionaries;
        dictionaries.Clear();
        dictionaries.Add(new ResourceDictionary
        {
            Source = new Uri(dark ? "/Tesselware.CrashDigest;component/Themes/DarkTheme.xaml" : "/Tesselware.CrashDigest;component/Themes/LightTheme.xaml", UriKind.Relative)
        });
    }
}
