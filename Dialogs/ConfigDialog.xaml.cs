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
using System.Windows.Shapes;
using OpenMRSLite.Models.Local;

namespace OpenMRSLite.Dialogs
{
    /// <summary>
    /// Interaction logic for ConfigDialog.xaml
    /// </summary>
    public partial class ConfigDialog : Window
    {
        public ConfigDialog()
        {
            InitializeComponent();
            loadExistingData();
        }

        private void loadExistingData()
        {
            txtSiteName.Text = ConfigurationModel.getCurrentSiteName();
            txtSiteCode.Text = ConfigurationModel.getCurrentSiteCode();
            cbMultipleSite.IsChecked = ConfigurationModel.getMultipleSite();
            if (ConfigurationModel.getMultipleSite())
                btnAddSite.Visibility = Visibility.Visible;
            else
                btnAddSite.Visibility = Visibility.Hidden;
        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            ConfigurationModel.setWorkingSiteName(txtSiteName.Text.Trim());
            ConfigurationModel.setWorkingSiteCode(txtSiteCode.Text.Trim());
            ConfigurationModel.setMultipleSite(cbMultipleSite.IsChecked.Value);
            DialogResult = true;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void btnChangePassword_Click(object sender, RoutedEventArgs e)
        {
            var passDialog = new PasswordChangeDialog();
            passDialog.ShowDialog();
        }

        private void btnAddSite_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SiteListDialog();
            dialog.ShowDialog();
        }

        private void cbMultipleSite_Click(object sender, RoutedEventArgs e)
        {
            if (cbMultipleSite.IsChecked.Value)
                btnAddSite.Visibility = Visibility.Visible;
            else
                btnAddSite.Visibility = Visibility.Hidden;
        }
    }
}
