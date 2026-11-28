using OpenMRSLite.Helpers;
using OpenMRSLite.Models.Local;
using System;
using System.Windows;

namespace OpenMRSLite.Dialogs
{
    /// <summary>
    /// Interaction logic for ArtHistoryDialog.xaml
    /// </summary>
    public partial class ArtHistoryDialog : Window
    {
        public ArtHistoryModel data = new ArtHistoryModel();
        public ArtHistoryDialog()
        {
            InitializeComponent();
            this.DataContext = data;
            InitForm();
        }

        public ArtHistoryDialog(ArtHistoryModel data)
        {
            InitializeComponent();
            this.DataContext = this.data = data;
            InitForm();
        }

        private void InitForm()
        {
            if (data.ArtDrug != null && data.ArtDrug.Length > 0)
            {
                btnArtHistoryRegimen.Content = string.Concat(data.ArtDrug, " ", data.ArtDosage);
            }
        }
        
        private void btnArtHistoryRegimen_Click(object sender, RoutedEventArgs e)
        {
            ARTRegimenHelper.loadRegimenPropertiesFile();
            var v = new VisitModel();
            if (!string.IsNullOrEmpty(data.ArtDrug))
            {
                // Show the previously chosen regimen again.
                v.ArtDrugCombined = data.ArtDrug;
                v.ArtDosageCombined = data.ArtDosage;
                v.ArtLine = data.ArtLine;
            }
            var dialog = new AdultRegimenDialog(v);
            if (dialog.ShowDialog() ==  true)
            {
                data.ArtDrug = v.ArtDrugCombined;
                data.ArtLine = v.ArtLine;
                data.ArtDosage = v.ArtDosageCombined;
                if(data.ArtDrug != "")
                {
                    btnArtHistoryRegimen.Content = string.Concat(data.ArtDrug," ",data.ArtDosage);
                }
                else
                {
                    btnArtHistoryRegimen.Content = "Select Regimen";
                }
            }
        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
