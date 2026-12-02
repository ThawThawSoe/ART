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
    /// Interaction logic for ARTSideEffectsDialog.xaml
    /// </summary>
    public partial class ARTSideEffectsDialog : Window
    {
        #region Variables
        public string sideEffects = "";
        public string seOther { get; set; } = "";
        private List<string> selectedList = new List<string>();
        
        #endregion
        public ARTSideEffectsDialog() : this(null, null)
        {
        }

        public ARTSideEffectsDialog(string existingSideEffects, string existingOther)
        {
            selectedList = (existingSideEffects ?? string.Empty)
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(code => code.Trim())
                .Where(code => code.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            seOther = existingOther ?? string.Empty;
            InitializeComponent();
            loadSideEffects();
            cbSEOther.IsChecked = selectedList.Contains("Other", StringComparer.OrdinalIgnoreCase);
            txtOther.Text = seOther;
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            selectedList.RemoveAll(code => string.Equals(code, "Other", StringComparison.OrdinalIgnoreCase));
            if (cbSEOther.IsChecked == true)
                selectedList.Add("Other");
            seOther = cbSEOther.IsChecked == true ? txtOther.Text : string.Empty;
            var sb = new StringBuilder();
            foreach (var effect in selectedList)
            {
                sb.Append(effect + ",");
            }
            sideEffects = sb.ToString().TrimEnd(',');
            DialogResult = true;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void loadSideEffects()
        {
            wpSideEffects.Children.Clear();
            foreach (var effect in GlobalVars.sideEffectsDict)
            {
                var cb = new CheckBox
                {
                    Content = effect.Key,
                    Tag = effect.Value
                };
                cb.Checked += new RoutedEventHandler(checkboxChecked);
                cb.Unchecked += new RoutedEventHandler(checkboxUnChecked);
                cb.IsChecked = selectedList.Contains(effect.Value, StringComparer.OrdinalIgnoreCase);
                wpSideEffects.Children.Add(cb);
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

    }
}
