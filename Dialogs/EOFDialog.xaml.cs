using OpenMRSLite.Models.Local;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace OpenMRSLite.Dialogs
{
    /// <summary>
    /// Interaction logic for EOFDialog.xaml
    /// </summary>
    public partial class EOFDialog : Window
    {
        public OutcomeModel data = new OutcomeModel();
        private readonly Dictionary<DatePicker, string> outcomeDateInputs = new Dictionary<DatePicker, string>();
        public EOFDialog()
        {
            InitializeComponent();
            this.DataContext = data;
        }

        public EOFDialog(OutcomeModel data): base()
        {
            InitializeComponent();
            this.DataContext = this.data = data;
        }

        private void comboEndType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (newClinicRequiredMark != null)
                newClinicRequiredMark.Text = Convert.ToString((comboEndType.SelectedItem as ComboBoxItem)?.Tag) == "3" ? " *" : string.Empty;
        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            btnOK.Focus();
            var error = GetOutcomeValidationError();
            if (error.HasValue)
            {
                MessageBox.Show(this, error.Value.Value, "Outcome Validation",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                error.Value.Key.Focus();
                if (error.Value.Key is TextBox textBox) textBox.SelectAll();
                return;
            }
            DialogResult = true;
        }

        private KeyValuePair<Control, string>? GetOutcomeValidationError()
        {
            if (comboEndType.SelectedItem == null ||
                !int.TryParse(Convert.ToString(comboEndType.SelectedValue), out var outcomeType) || outcomeType <= 0)
                return new KeyValuePair<Control, string>(comboEndType, "Outcome is required.");

            foreach (var dateField in new[]
            {
                new KeyValuePair<DatePicker, string>(dpEofReportedDt, "Outcome Reported Date"),
                new KeyValuePair<DatePicker, string>(dpEndDate, "Outcome Date")
            })
            {
                var error = GetOutcomeDateValidationError(dateField.Key, dateField.Value);
                if (error != null)
                    return new KeyValuePair<Control, string>(dateField.Key, error);
            }
            if (outcomeType == 3 && string.IsNullOrWhiteSpace(txtNewClinic.Text))
                return new KeyValuePair<Control, string>(txtNewClinic, "Transfer Out Facility Name is required when Outcome is Transferred out.");
            return null;
        }

        private string GetOutcomeDateValidationError(DatePicker picker, string fieldName)
        {
            var text = outcomeDateInputs.TryGetValue(picker, out var input) ? input : picker.Text;
            if (string.IsNullOrWhiteSpace(text))
                return picker == dpEndDate ? null : fieldName + " is required.";
            var culture = picker.Language.GetSpecificCulture();
            if (!DateTime.TryParseExact(text.Trim(), "d", culture, DateTimeStyles.None, out var date))
                return "Enter " + fieldName + " in " + culture.DateTimeFormat.ShortDatePattern + " format.";
            if (!picker.SelectedDate.HasValue || picker.SelectedDate.Value.Date != date.Date)
                return "Choose a valid " + fieldName + " within the allowed date range.";
            return null;
        }

        private void OutcomeDate_PreviewLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            var picker = (DatePicker)sender;
            var editor = picker.Template?.FindName("PART_TextBox", picker) as DatePickerTextBox;
            outcomeDateInputs[picker] = editor?.Text ?? picker.Text;
        }

        private void OutcomeDate_DateValidationError(object sender, DatePickerDateValidationErrorEventArgs e)
        {
            outcomeDateInputs[(DatePicker)sender] = e.Text;
            e.ThrowException = false;
        }

        private void OutcomeDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            var picker = (DatePicker)sender;
            outcomeDateInputs[picker] = picker.SelectedDate?.ToString("d", picker.Language.GetSpecificCulture())
                ?? string.Empty;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
