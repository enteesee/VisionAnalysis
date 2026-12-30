using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace VisionDoctor
{
    public partial class App : Application
    {
        private static readonly object TraceLock = new object();
        private static readonly List<string> ScreenshotTrace = new List<string>();
        private static readonly Stopwatch StartupClock = Stopwatch.StartNew();
        private static Timer _screenshotWatchdog;
        private static int _screenshotExited;

        public static string CliRootOverride { get; private set; }
        public static string CliScreenshotDir { get; private set; }
        public static bool IsScreenshotMode { get { return !string.IsNullOrEmpty(CliScreenshotDir); } }

        protected override void OnStartup(StartupEventArgs e)
        {
            ParseCliArgs(Environment.GetCommandLineArgs());

            if (IsScreenshotMode)
            {
                RecordScreenshotTrace("OnStartup begin (root=" + (CliRootOverride ?? "") + ", out=" + CliScreenshotDir + ")");
                RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
                ShutdownMode = ShutdownMode.OnExplicitShutdown;

                DispatcherUnhandledException += OnScreenshotDispatcherUnhandledException;
                AppDomain.CurrentDomain.UnhandledException += OnScreenshotDomainUnhandledException;
                TaskScheduler.UnobservedTaskException += OnScreenshotUnobservedTaskException;

                // Hard watchdog well under CI 90s runner limit so process never hangs silently
                _screenshotWatchdog = new Timer(OnScreenshotWatchdogTimeout, null, TimeSpan.FromSeconds(70), Timeout.InfiniteTimeSpan);
            }

            try
            {
                base.OnStartup(e);

                if (IsScreenshotMode && Resources != null && Resources.MergedDictionaries.Count > 0)
                {
                    StripPanelEffects(Resources.MergedDictionaries[0]);
                }

                RecordScreenshotTrace("Creating MainWindow");
                var win = new MainWindow();
                MainWindow = win;
                RecordScreenshotTrace("Showing MainWindow");
                win.Show();
            }
            catch (Exception ex)
            {
                if (IsScreenshotMode)
                {
                    WriteScreenshotError("Startup failed before screenshot capture completed", ex);
                    ExitScreenshot(1);
                    return;
                }
                throw;
            }
        }

        private static void ParseCliArgs(string[] args)
        {
            if (args == null) return;
            for (int i = 1; i < args.Length; i++)
            {
                string a = (args[i] ?? "").Trim();
                if (string.Equals(a, "--root", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    CliRootOverride = CleanCliPath(args[++i]);
                }
                else if (a.StartsWith("--root=", StringComparison.OrdinalIgnoreCase))
                {
                    CliRootOverride = CleanCliPath(a.Substring("--root=".Length));
                }
                else if (string.Equals(a, "--screenshot", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    CliScreenshotDir = CleanCliPath(args[++i]);
                }
                else if (a.StartsWith("--screenshot=", StringComparison.OrdinalIgnoreCase))
                {
                    CliScreenshotDir = CleanCliPath(a.Substring("--screenshot=".Length));
                }
            }
        }

        private static string CleanCliPath(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            return raw.Trim().Trim('"');
        }

        public static void RecordScreenshotTrace(string message)
        {
            if (!IsScreenshotMode) return;
            lock (TraceLock)
            {
                ScreenshotTrace.Add(string.Format("[+{0,6}ms] {1}", StartupClock.ElapsedMilliseconds, message));
            }
        }

        public static void WriteScreenshotError(string summary, Exception ex)
        {
            if (!IsScreenshotMode) return;
            try
            {
                Directory.CreateDirectory(CliScreenshotDir);
                var sb = new StringBuilder();
                sb.AppendLine("VisionDoctor Screenshot Mode Error");
                sb.AppendLine("TimestampUtc: " + DateTime.UtcNow.ToString("o"));
                sb.AppendLine("ElapsedMs   : " + StartupClock.ElapsedMilliseconds);
                sb.AppendLine("Root        : " + (CliRootOverride ?? "(none)"));
                sb.AppendLine("OutDir      : " + CliScreenshotDir);
                sb.AppendLine("Summary     : " + (summary ?? "(none)"));
                sb.AppendLine();
                if (ex != null)
                {
                    sb.AppendLine("Exception:");
                    sb.AppendLine(ex.ToString());
                    sb.AppendLine();
                }
                sb.AppendLine("Trace:");
                lock (TraceLock)
                {
                    foreach (string line in ScreenshotTrace)
                        sb.AppendLine("  " + line);
                }
                File.WriteAllText(Path.Combine(CliScreenshotDir, "screenshot_error.txt"),
                    sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }

        public static void ExitScreenshot(int exitCode)
        {
            if (Interlocked.Exchange(ref _screenshotExited, 1) != 0) return;
            try
            {
                Timer wd = Interlocked.Exchange(ref _screenshotWatchdog, null);
                if (wd != null) wd.Dispose();
            }
            catch { }
            Environment.Exit(exitCode);
        }

        private static void OnScreenshotWatchdogTimeout(object state)
        {
            RecordScreenshotTrace("Watchdog fired at 70s");
            WriteScreenshotError("Screenshot capture timed out internally after 70 seconds.", null);
            ExitScreenshot(2);
        }

        private static void OnScreenshotDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            e.Handled = true;
            RecordScreenshotTrace("DispatcherUnhandledException");
            WriteScreenshotError("Unhandled UI thread exception", e.Exception);
            ExitScreenshot(1);
        }

        private static void OnScreenshotDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            RecordScreenshotTrace("AppDomain.UnhandledException");
            WriteScreenshotError("Unhandled AppDomain exception", e.ExceptionObject as Exception);
            ExitScreenshot(1);
        }

        private static void OnScreenshotUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            e.SetObserved();
            RecordScreenshotTrace("UnobservedTaskException: " + (e.Exception != null ? e.Exception.Message : "unknown"));
        }

        private static void StripPanelEffects(ResourceDictionary dict)
        {
            try
            {
                if (dict == null || !dict.Contains("PanelBorder")) return;
                var orig = dict["PanelBorder"] as Style;
                if (orig == null) return;
                var flat = new Style(orig.TargetType);
                foreach (SetterBase sb in orig.Setters)
                {
                    var setter = sb as Setter;
                    if (setter == null || setter.Property == UIElement.EffectProperty) continue;
                    flat.Setters.Add(new Setter(setter.Property, setter.Value));
                }
                dict["PanelBorder"] = flat;
            }
            catch { }
        }

        /// <summary>Swaps the theme dictionary (index 0) at runtime.</summary>
        public static void SetTheme(string themeFile)
        {
            var dict = new ResourceDictionary
            {
                Source = new Uri("Themes/" + themeFile, UriKind.Relative)
            };
            if (IsScreenshotMode) StripPanelEffects(dict);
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
