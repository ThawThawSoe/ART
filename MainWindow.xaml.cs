using OpenMRSLite.Dialogs;
using OpenMRSLite.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using OpenMRSLite.Helpers;
using System.Globalization;
using NLog;

using FireSharp.Config;
using FireSharp.Interfaces;
using FireSharp.Response;
using System.Threading;
using OpenMRSLite.Helpers.Firebase;

namespace OpenMRSLite
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        IFirebaseConfig config = new FirebaseConfig
        {
            AuthSecret = "naSuPszSoxRr912UECv6RrxafEg5N0U8vq4JiMZv",
            BasePath = "https://openmrs-4d4bf-default-rtdb.firebaseio.com/"
        };

        IFirebaseClient client;

        public const int NUMEXECUTIONS = 3;
        public const int INTERVALMINUTES = 5;

        public MainWindow()
        {
            InitializeComponent();
            checkLogin();            
        }

        public MainWindow(bool isRedirect)
        {
            InitializeComponent();
            InitForm();
            loadDashboard();
        }

        private void InitForm()
        {
            comboYear.Items.Clear();
            comboMonth.Items.Clear();
            var now = DateTime.Now;
            
            for (int i = 2000; i <= now.Year; i++)
            {
                var item = new ComboBoxItem();
                item.Content = i;
                item.Tag = i;
                comboYear.Items.Add(item);
            }
            var months = new DateTimeFormatInfo().MonthNames;
            for(int i = 0; i < months.Length; i++)
            {
                var item = new ComboBoxItem();
                item.Content = months[i];
                item.Tag = i + 1;
                comboMonth.Items.Add(item);
            }

            // Create a new thread
            var thread = new Thread(RunTask);
            thread.IsBackground = true; // Set as a background thread
            thread.Start();

            // Keep the main thread alive
            Console.WriteLine("Main thread is running. Press Enter to exit.");
            Console.ReadLine();
        }

        public static void RunTask()
        {
            SiteInformationImporter importer = new SiteInformationImporter();
            for (int i = 0; i < NUMEXECUTIONS; i++)
            {
                // Your logic here (replace with your actual task)
                Console.WriteLine($"Executing task {i + 1}...");
                if (importer.IsInternetAvailable())
                {
                    importer.AddInformation();
                }
                // Sleep for the specified interval
                //Thread.Sleep(TimeSpan.FromSeconds(INTERVALMINUTES));
                Thread.Sleep(TimeSpan.FromMinutes(INTERVALMINUTES));
            }
        }

        private void checkLogin()
        {
            this.Hide();
            var dialog = new LoginDialog();
            if (dialog.ShowDialog() == true)
            {
                this.Show();
                InitForm();
                loadDashboard();
            }
        }

        private void loadDashboard()
        {
            var vm = new MainWindowViewModel();
            vm.LoadDashboard();
            this.DataContext = vm;
        }

        private void btnPatientList_Click(object sender, RoutedEventArgs e)
        {
            var wc = new PatientListWindow();
            wc.Show();
            this.Close();
        }

        private void btnImportData_Click(object sender, RoutedEventArgs e)
        {
            var import = new ImportDialog();
            if (import.ShowDialog() == true)
                loadDashboard();
        }

        private void btnExportData_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ExportDialog();
            dialog.ShowDialog();
            // Patients imported on the Data Import tab: show them on the dashboard.
            if (dialog.DataImported)
                loadDashboard();
        }

        private void btnConfiguration_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ConfigDialog();
            dialog.ShowDialog();
        }

        private void btnSyncData_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SyncDataDialog();
            dialog.ShowDialog();
        }

        private void btnLogOff_Click(object sender, RoutedEventArgs e)
        {
            checkLogin();
        }

        private void btnHelp_Click(object sender, RoutedEventArgs e)
        {
            Logger logger = LogManager.GetCurrentClassLogger();
            //logger.Info("OpenMRS Lite is developed by Dr. Than Htike Aung");
        }

        private void btnDashboard_Click(object sender, RoutedEventArgs e)
        {
            MainWindowViewModel vm = DataContext as MainWindowViewModel;

            if (vm != null)
            {
                vm.LoadDashboard();
            }
        }

        private void btnReports_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "Report & Analysis module is not connected yet.",
                "Report & Analysis",
                MessageBoxButton.OK,
                MessageBoxImage.Information
            );
        }
    }
}
