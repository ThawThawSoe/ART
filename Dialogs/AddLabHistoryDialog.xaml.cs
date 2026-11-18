using OpenMRSLite.Helpers;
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
    /// Interaction logic for AddLabHistoryDialog.xaml
    /// </summary>
    public partial class AddLabHistoryDialog : Window
    {
        public LabHistoryModel data = new LabHistoryModel();
        public List<string> testCategories = new List<string>();
        public List<string> testNames = new List<string>();

        public AddLabHistoryDialog(LabHistoryModel data)
        {
            InitializeComponent();
            this.DataContext = this.data = data;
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
            if (string.IsNullOrEmpty(data.TestCategory) || string.IsNullOrEmpty(data.TestName) || data.ResultDt == null)
            {
                MessageBox.Show("You need to fill up required data for lab history");
                return;
            }

            DialogResult = true;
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
