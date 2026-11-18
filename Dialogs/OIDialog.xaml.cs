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
        

        public OIDialog()
        {
            InitializeComponent();
            loadOIs();
        }

        private void loadOIs()
        {
            wpOI.Children.Clear();
            foreach (var effect in GlobalVars.oiDcit)
            {
                var cb = new CheckBox
                {
                    Content = effect.Value,
                    Tag = effect.Key,
                    Width = 300,
                    Height = 50
                };
                cb.Checked += new RoutedEventHandler(checkboxChecked);
                cb.Unchecked += new RoutedEventHandler(checkboxUnChecked);
                wpOI.Children.Add(cb);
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

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            selectedOIs = String.Join(",", selectedList);
            DialogResult = true;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
