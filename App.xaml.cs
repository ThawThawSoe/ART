using OpenMRSLite.DAL;
using OpenMRSLite.Helpers;
using OpenMRSLite.Helpers.Sync;
using OpenMRSLite.Models.Local;
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Globalization;
using System.Threading;
using System.Windows.Markup;

namespace OpenMRSLite
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public App()
        {
            
        }

        private void Application_Startup(object sender, StartupEventArgs e)
        {
            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler(ApplyTitleBarTheme));

            // "--hubsync <command>" runs the sync with no window, for Task
            // Scheduler. Anything else in the first argument is, as before, a
            // database path.
            var headless = SyncCommandLine.IsRequested(e.Args);

            // Must precede loadInitData: that call reaches ConfigModel.getCurrentDB(),
            // which materialises the LocalDb singleton and locks the connection path.
            var requestedDb = headless
                ? SyncCommandLine.DatabaseArgument(e.Args)
                : e.Args.Length > 0 ? e.Args[0].Trim() : null;
            var migratedDb = DbMigrator.EnsureV5Database(requestedDb);

            if (requestedDb != null)
                GlobalConst.loadInitData(migratedDb);
            else
                GlobalConst.loadInitData(null);

            Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense("MzgyNjIzQDMxMzgyZTM0MmUzMG5JOXRIN1hrK2JLV2x4c0llWWdQd3hDUGZyMG95Z3F0SVRCenpqWGFrckE9");
            GlobalVars.loadInitData();
            ARTRegimenHelper.InitData();

            var culture = (CultureInfo)new CultureInfo("en-GB").Clone();
            culture.DateTimeFormat.ShortDatePattern = "dd/MM/yyyy";

            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;

            FrameworkElement.LanguageProperty.OverrideMetadata(
                typeof(FrameworkElement),
                new FrameworkPropertyMetadata(
                    XmlLanguage.GetLanguage(culture.IetfLanguageTag)));


            var db = LocalDb.Instance;
            db.InitData();
            UserModel.createDefaultUser();

            if (headless)
            {
                // Everything above has run - migration, dictionaries, the daily
                // status update - so the database is exactly as the dialog would
                // see it. Then no window, no login: the exit code is the answer.
                Shutdown(SyncCommandLine.Run(e.Args));
                return;
            }

            var main = new MainWindow();
        }

        // Runs for every window as it loads: shows the current site name in the
        // title bar and paints the native title bar CHAI navy. Never throws.
        private static void ApplyTitleBarTheme(object sender, RoutedEventArgs e)
        {
            var window = sender as Window;
            if (window == null) return;

            // Append the current site name to the title (once) - but never on the login dialog.
            if (!(window is OpenMRSLite.Dialogs.LoginDialog))
            {
                try
                {
                    string site = ConfigurationModel.getCurrentSiteName();
                    if (!string.IsNullOrWhiteSpace(site))
                    {
                        string suffix = " - " + site;
                        string title = window.Title ?? string.Empty;
                        if (title.Length == 0)
                            window.Title = site;
                        else if (!title.EndsWith(suffix))
                            window.Title = title + suffix;
                    }
                }
                catch
                {
                    // Site name unavailable - leave the title unchanged.
                }
            }

            // Paint the native title bar navy (Windows 11 build 22000+).
            try
            {
                var hwnd = new WindowInteropHelper(window).Handle;
                if (hwnd == IntPtr.Zero) return;
                int caption = (0x78 << 16) | (0x5B << 8) | 0x28; // COLORREF 0x00BBGGRR for #003E78
                DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref caption, sizeof(int));
                int text = (0xFF << 16) | (0xFF << 8) | 0xFF;    // white caption text
                DwmSetWindowAttribute(hwnd, DWMWA_TEXT_COLOR, ref text, sizeof(int));
            }
            catch {}// Unsupported OS build - keep the default title bar.
        }

        private const int DWMWA_CAPTION_COLOR = 35;
        private const int DWMWA_TEXT_COLOR = 36;

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int pvAttribute, int cbAttribute);
    }
}
