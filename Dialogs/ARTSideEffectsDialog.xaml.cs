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
        public ARTSideEffectsDialog()
        {
            InitializeComponent();
            loadSideEffects();
            txtOther.IsEnabled = false;
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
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
                    Tag = effect.Value,
                    Width = 140,
                    Height = 50
                };
                cb.Checked += new RoutedEventHandler(checkboxChecked);
                cb.Unchecked += new RoutedEventHandler(checkboxUnChecked);
                wpSideEffects.Children.Add(cb);
            }
        }

        private void checkboxChecked(object sender, RoutedEventArgs e)
        {
            var cb = (CheckBox)sender;
            selectedList.Add(cb.Tag.ToString());
        }

        private void checkboxUnChecked(object sender, RoutedEventArgs e)
        {
            var cb = (CheckBox)sender;
            selectedList.Remove(cb.Tag.ToString());
        }

        private void cbSEOther_Checked(object sender, RoutedEventArgs e)
        {
            txtOther.IsEnabled = true;
        }
    }
}
