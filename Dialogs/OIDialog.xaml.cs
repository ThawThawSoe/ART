using OpenMRSLite.Helpers;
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

namespace OpenMRSLite.Dialogs
{
    /// <summary>
    /// Interaction logic for OIDialog.xaml
    /// </summary>
    public partial class OIDialog : Window
    {
        public string selectedOIs = "";
        public string OiOther { get; set; } = "";
        private List<string> selectedList = new List<string>();
        

        public OIDialog() : this(null, null)
        {
        }

        public OIDialog(string existingOIs, string existingOther)
        {
            selectedList = (existingOIs ?? string.Empty)
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(code => code.Trim())
                .Where(code => code.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            OiOther = existingOther ?? string.Empty;
            InitializeComponent();
            loadOIs();
            cbOIOther.IsChecked = selectedList.Contains("Other", StringComparer.OrdinalIgnoreCase);
        }

        private void loadOIs()
        {
            wpOI.Children.Clear();
            foreach (var effect in GlobalVars.oiDcit)
            {
                if (effect.Key == "Other")
                    continue;

                var cb = new CheckBox
                {
                    Content = effect.Value,
                    Tag = effect.Key
                };
                cb.Checked += new RoutedEventHandler(checkboxChecked);
                cb.Unchecked += new RoutedEventHandler(checkboxUnChecked);
                cb.IsChecked = selectedList.Contains(effect.Key, StringComparer.OrdinalIgnoreCase);
                wpOI.Children.Add(cb);
            }
        }

        private void checkboxChecked(object sender, RoutedEventArgs e)
        {
            var cb = (CheckBox)sender;
            if (!selectedList.Contains(cb.Tag.ToString(), StringComparer.OrdinalIgnoreCase))
                selectedList.Add(cb.Tag.ToString());
        }

        private void checkboxUnChecked(object sender, RoutedEventArgs e)
        {
            var cb = (CheckBox)sender;
            selectedList.RemoveAll(code => string.Equals(code, cb.Tag.ToString(), StringComparison.OrdinalIgnoreCase));
        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            OiOther = cbOIOther.IsChecked == true ? txtOiOther.Text : string.Empty;
            selectedOIs = String.Join(",", selectedList);
            DialogResult = true;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
