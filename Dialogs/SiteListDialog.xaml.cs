using OpenMRSLite.DAL;
using OpenMRSLite.Models.Local;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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

namespace OpenMRSLite.Dialogs
{
    /// <summary>
    /// Interaction logic for SiteListDialog.xaml
    /// </summary>
    public partial class SiteListDialog : Window
    {
        public ObservableCollection<LocationModel> SiteList { get; set; } = new ObservableCollection<LocationModel>(LocationModel.getSites());
        public ObservableCollection<LocationModel> DelSiteList { get; set; } = new ObservableCollection<LocationModel>();

        public SiteListDialog()
        {
            this.DataContext = this;
            InitializeComponent();
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            LocationModel.saveSites(SiteList.ToList());
            LocationModel.deleteSites(DelSiteList.ToList());
            DialogResult = true;
        }

        private void btnExit_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void dgSites_RecordDeleted(object sender, Syncfusion.UI.Xaml.Grid.RecordDeletedEventArgs e)
        {
            DelSiteList.Add(e.Items.First() as LocationModel);
        }
    }
}
