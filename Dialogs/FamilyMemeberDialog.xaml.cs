using OpenMRSLite.Helpers;
using OpenMRSLite.Models.Local;
using System;
using System.Collections.Generic;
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
            var error = GetRequiredFamilyFieldError();
            if (error.HasValue)
            {
                MessageBox.Show(this, error.Value.Value, "Family Member Validation",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                error.Value.Key.Focus();
                if (error.Value.Key is TextBox textBox)
                    textBox.SelectAll();
                return;
            }
            DialogResult = true;
        }

        private KeyValuePair<Control, string>? GetRequiredFamilyFieldError()
        {
            if (!string.IsNullOrWhiteSpace(txtName.Text) &&
                (comboRelationship.SelectedItem == null ||
                 !int.TryParse(Convert.ToString(comboRelationship.SelectedValue), out var relationship) || relationship <= 0))
                return new KeyValuePair<Control, string>(comboRelationship, "Relationship is required when Name is entered.");
            if (Convert.ToString(comboFamilyHIVStatus.SelectedValue) == "1" &&
                (comboFamilyART.SelectedItem == null || !(comboFamilyART.SelectedValue is bool)))
                return new KeyValuePair<Control, string>(comboFamilyART,
                    "ART Status is required when HIV Status is Positive.");
            return null;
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
