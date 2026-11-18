using OpenMRSLite.Helpers;
using OpenMRSLite.Models.Local;
using System.Windows;
using System.Windows.Controls;

namespace OpenMRSLite.Dialogs
{
    /// <summary>
    /// Interaction logic for FamilyMemeberDialog.xaml
    /// </summary>
    public partial class FamilyMemeberDialog : Window
    {
        public FamilyHistoryModel data = new FamilyHistoryModel();
        public FamilyMemeberDialog()
        {
            InitializeComponent();
            this.DataContext = data;
            InitForm();
        }

        public FamilyMemeberDialog(FamilyHistoryModel data)
        {
            InitializeComponent();
            this.DataContext = this.data = data;
            InitForm();
        }

        private void InitForm()
        {
            comboRelationship.ItemsSource = GlobalVars.RelationshipDict;
            txtARTNumber.IsEnabled = false;
        }

        private void comboFamilyHIVStatus_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (data.HIVStatus == 1)    // Only Positive
            {
                comboFamilyART.IsEnabled = true;
                if (data.ARTStatus.HasValue)
                    comboFamilyART.SelectedValue = data.ARTStatus.Value ? "TRUE" : "FALSE";
            }
            else
            {
                comboFamilyART.IsEnabled = false;
                data.ArtNumber = "";
            }
        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            btnOK.Focus();
            DialogResult = true;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            btnOK.Focus();
            DialogResult = false;
        }

        private void comboFamilyART_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (data.ARTStatus.HasValue && data.ARTStatus.Value)
            {
                txtARTNumber.IsEnabled = true;
            }
            else if (txtARTNumber != null)
            {
                txtARTNumber.IsEnabled = false;
                txtARTNumber.Text = "";
                data.ArtNumber = "";
            }
        }
    }
}
