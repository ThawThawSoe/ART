using OpenMRSLite.Models.Local;
using System.Windows;
using System.Windows.Controls;

namespace OpenMRSLite.Dialogs
{
    /// <summary>
    /// Interaction logic for EOFDialog.xaml
    /// </summary>
    public partial class EOFDialog : Window
    {
        public OutcomeModel data = new OutcomeModel();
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
            
        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            btnOK.Focus();
            DialogResult = true;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
