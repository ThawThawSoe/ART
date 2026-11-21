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
            InitForm();
            DataContext = data;
        }

        public FamilyMemeberDialog(FamilyHistoryModel data)
        {
            InitializeComponent();
            Title = "Edit Family Member";
            this.data = data;
            InitForm();
            DataContext = data;
        }

        private void InitForm()
        {
            comboRelationship.ItemsSource = GlobalVars.RelationshipDict;
        }

        private void comboFamilyHIVStatus_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded && !Equals(comboFamilyHIVStatus.SelectedValue, "1"))
                ClearArtNumber();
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
            if (IsLoaded && !Equals(comboFamilyART.SelectedValue, true))
                ClearArtNumber();
        }

        private void ClearArtNumber()
        {
            data.ArtNumber = "";
            txtARTNumber.GetBindingExpression(TextBox.TextProperty).UpdateTarget();
        }
    }
}
