using OpenMRSLite.Helpers;
using OpenMRSLite.Models.Local;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace OpenMRSLite.Dialogs
{
    /// <summary>
    /// Interaction logic for AddLabHistoryDialog.xaml
    /// </summary>
    public partial class AddLabHistoryDialog : Window
    {
        public LabHistoryModel data = new LabHistoryModel();
        public List<string> testCategories = new List<string>();
        public List<string> testNames = new List<string>();
        private string resultDateInput;

        public AddLabHistoryDialog(LabHistoryModel data)
        {
            InitializeComponent();
            this.DataContext = this.data = data;
            dpResultDt.SelectedDate = data.ResultDt == DateTime.MinValue ? (DateTime?)null : data.ResultDt;
            comboTestCategory.ItemsSource = GlobalVars.LabHistoryDict.Keys.ToList();
            updateBinding();
        }

        public AddLabHistoryDialog()
        {
            InitializeComponent();
            this.DataContext = data;
            comboTestCategory.ItemsSource = GlobalVars.LabHistoryDict.Keys.ToList();
        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            btnOK.Focus();
            var dateError = GetResultDateValidationError();
            if (dateError != null)
            {
                MessageBox.Show(this, dateError, "Lab History Validation",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                dpResultDt.Focus();
                return;
            }

            if (string.IsNullOrEmpty(data.TestCategory) || string.IsNullOrEmpty(data.TestName))
            {
                MessageBox.Show("You need to fill up required data for lab history");
                return;
            }

            data.ResultDt = dpResultDt.SelectedDate.Value;
            DialogResult = true;
        }

        private string GetResultDateValidationError()
        {
            var text = resultDateInput ?? dpResultDt.Text;
            if (string.IsNullOrWhiteSpace(text))
                return "Result Date is required.";

            var culture = dpResultDt.Language.GetSpecificCulture();
            if (!DateTime.TryParseExact(text.Trim(), "d", culture, DateTimeStyles.None, out var date))
                return "Enter Result Date in " + culture.DateTimeFormat.ShortDatePattern + " format.";
            if (!dpResultDt.SelectedDate.HasValue || dpResultDt.SelectedDate.Value.Date != date.Date)
                return "Choose a valid Result Date within the allowed date range.";
            return null;
        }

        private void dpResultDt_PreviewLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            var editor = dpResultDt.Template?.FindName("PART_TextBox", dpResultDt) as DatePickerTextBox;
            resultDateInput = editor?.Text ?? dpResultDt.Text;
        }

        private void dpResultDt_DateValidationError(object sender, DatePickerDateValidationErrorEventArgs e)
        {
            resultDateInput = e.Text;
            e.ThrowException = false;
        }

        private void dpResultDt_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            resultDateInput = dpResultDt.SelectedDate?.ToString("d", dpResultDt.Language.GetSpecificCulture())
                ?? string.Empty;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void comboTestCategory_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            comboTestName.ItemsSource = GlobalVars.LabHistoryDict[data.TestCategory];
        }

        private void comboTestName_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            updateBinding();
        }
        private void updateBinding()
        {
            // Choose combo box for HIV lab test
            if (data.TestName != null)
            {
                if (data.TestName.Contains("HIV"))
                {
                    txtResult.Visibility = Visibility.Hidden; 
                    comboUnit.Visibility = Visibility.Hidden;
                    lblUnit.Visibility = Visibility.Hidden;
                    comboResultPN.SelectedItem = data.Result;
                    comboResultPN.SetBinding(ComboBox.SelectedValueProperty, new Binding("Result"));
                }
                else
                {
                    txtResult.Visibility = Visibility.Visible;
                    txtResult.Text = data.Result;
                    txtResult.SetBinding(TextBox.TextProperty, new Binding("Result"));
                    comboUnit.Visibility = Visibility.Visible;
                    lblUnit.Visibility = Visibility.Visible;
                }
            }
        }
    }
}
