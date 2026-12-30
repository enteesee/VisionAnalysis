using System;
using System.Windows;

namespace VisionDoctor
{
    public partial class App : Application
    {
        /// <summary>Swaps the theme dictionary (index 0) at runtime.</summary>
        public static void SetTheme(string themeFile)
        {
            var dict = new ResourceDictionary
            {
                Source = new Uri("Themes/" + themeFile, UriKind.Relative)
            };
            Application.Current.Resources.MergedDictionaries[0] = dict;
        }

        /// <summary>Swaps the language dictionary (index 1) at runtime.</summary>
        public static void SetLanguage(string languageFile)
        {
            var dict = new ResourceDictionary
            {
                Source = new Uri("Themes/" + languageFile, UriKind.Relative)
            };
            Application.Current.Resources.MergedDictionaries[1] = dict;
        }
    }
}
