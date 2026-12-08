using Microsoft.Win32;
using OpenMRSLite.Helpers;
using OpenMRSLite.Models.Lite;
using OpenMRSLite.Models.Local;
using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;


namespace OpenMRSLite.Dialogs
{
    /// <summary>
    /// Interaction logic for LoginDialog.xaml
    /// </summary>
	///////xfdrerr
    public partial class LoginDialog : Window
    {
        public string Site { get; set; }
        public LoginDialog()
        {
            InitializeComponent();
            this.DataContext = this;
            var version = Version.Parse(GlobalConst.AppVersion);
            int versionFields = version.Revision > 0 ? 4 : version.Build > 0 ? 3 : 2;
            Title = $"Beta Version v3.0";
            //string tomorrow = DateTime.Today.AddDays(1).ToString("dd/MMM/yyyy");
            tomorrowText.Text =  "11/Dec/2026";
            //Title = $"System Version v{version.ToString(versionFields)}";            
            //Title = $"System Version v1.0";
            Site = ConfigurationModel.getCurrentSiteName();
#if DEBUG
            txtUserName.Text = "user";
            txtPassword.Password = "user@123";
#endif
        }

        private void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            if (UserModel.checkCurrentUser(txtUserName.Text.Trim(), txtPassword.Password))
                DialogResult = true;
            else
                MessageBox.Show("Invalid Username or Password. Please Try Again.!", "Login Error");
        }

        private void btnChangeDb_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog();
            dialog.InitialDirectory = Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
            dialog.DefaultExt = ".db3";
            dialog.Filter = "OpenMRS Lite Files|*.db3|All Files|*.*";
            dialog.Multiselect = false;

            if (dialog.ShowDialog() == true)
            {
                ConfigModel.setWorkingPath(dialog.FileName);
                GlobalConst.LocalDbPath = ConfigModel.getCurrentDB();
                Site = ConfigurationModel.getCurrentSiteName();

                // Say which file will really open. Choosing local_v3.db3 opens the
                // upgraded local_v5.db3 beside it, and that should not be a surprise.
                var opens = DbMigrator.Preview(dialog.FileName);
                var patients = DbMigrator.PatientCount(opens);
                var detail = string.Equals(Path.GetFullPath(opens), Path.GetFullPath(dialog.FileName),
                                           StringComparison.OrdinalIgnoreCase)
                    ? ""
                    : "\n\nThis database will be opened as:\n" + opens;
                if (patients >= 0) detail += "\n\nPatients in it: " + patients;
                else if (!File.Exists(opens)) detail += "\n\nIt will be upgraded from the file you chose.";

                MessageBox.Show("You need to restart App to take effect for database changes." + detail, "REACH Care");
            }
        }

        private void btnExit_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Are you sure you want to exit REACHCare?", "Exit REACHCare", MessageBoxButton.OKCancel);
            if (result == MessageBoxResult.OK)
                Application.Current.Shutdown();
        }

        private void txtPassword_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
                btnLogin_Click(sender, null);
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        private void txtVisiblePassword_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (sender is TextBox textBox && textBox.IsVisible)
                txtPassword.Password = textBox.Text;
        }

        private void btnShowPassword_Click(object sender, RoutedEventArgs e)
        {
            if (txtVisiblePassword.IsVisible)
            {
                txtPassword.Password = txtVisiblePassword.Text;

                txtVisiblePassword.Visibility = Visibility.Collapsed;
                txtVisiblePassword.Clear();
                txtPassword.Visibility = Visibility.Visible;

                btnShowPassword.Content = "Show";
                AutomationProperties.SetName(btnShowPassword, "Show password");

                txtPassword.Focus();
            }
            else
            {
                txtVisiblePassword.Text = txtPassword.Password;

                txtPassword.Visibility = Visibility.Collapsed;
                txtVisiblePassword.Visibility = Visibility.Visible;

                btnShowPassword.Content = "Hide";
                AutomationProperties.SetName(btnShowPassword, "Hide password");

                txtVisiblePassword.Focus();
                txtVisiblePassword.CaretIndex = txtVisiblePassword.Text.Length;
            }
        }
    }
}
