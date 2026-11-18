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
    /// Interaction logic for ArtReasonDialog.xaml
    /// </summary>
    public partial class ArtReasonDialog : Window
    {
        public int ArtChangeType = 0;
        public int ArtChangeReason = 0;
        public string ArtOther;
        private bool _isEmpty = false;
        public ArtReasonDialog()
        {
            InitializeComponent();
        }

        public ArtReasonDialog(bool isEmpty)
        {
            InitializeComponent();
            _isEmpty = isEmpty;
            if (_isEmpty)
            {
                lblDescription.Content = "ART drug is given in previous visit. Do you want to STOP ART now?";
                lblArtChange.Visibility = Visibility.Hidden;
                comboArtChangeType.Visibility = Visibility.Hidden;
            }
            loadComboBox();
        }

        private void comboArtChangeType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Sub
            if (comboArtChangeType.SelectedIndex == 0)
            {
                comboArtChangeReason.ItemsSource = GlobalVars.ArtSubReasonDict;
                lblArtReason.Visibility = Visibility.Visible;
                comboArtChangeReason.Visibility = Visibility.Visible;
            }
            // Switch
            else if(comboArtChangeType.SelectedIndex == 1)
            {
                comboArtChangeReason.ItemsSource = GlobalVars.ArtSwitchReasonDict;
                lblArtReason.Visibility = Visibility.Visible;
                comboArtChangeReason.Visibility = Visibility.Visible;
            }
            else
            {
                lblArtReason.Visibility = Visibility.Hidden;
                comboArtChangeReason.Visibility = Visibility.Hidden;
            }
            comboArtChangeReason.DisplayMemberPath = "Value";
            comboArtChangeReason.SelectedValuePath = "Key";
        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            if ((comboArtChangeType.SelectedIndex == 0 || comboArtChangeType.SelectedIndex == 1) 
                && (comboArtChangeReason.SelectedValue == null))
            {
                MessageBox.Show("Please choose Reason!");
                return;
            }
            if (_isEmpty)
                ArtChangeType = GlobalVars.ART_STOP;
            else
                ArtChangeType = comboArtChangeType.SelectedIndex == 0 ? GlobalVars.ART_SUB : comboArtChangeType.SelectedIndex == 1 ?GlobalVars.ART_SWITCH : GlobalVars.ART_RESTART;               
            if(comboArtChangeType.SelectedIndex != 2) 
                ArtChangeReason = int.Parse(comboArtChangeReason.SelectedValue.ToString());

            DialogResult = true;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void loadComboBox()
        {
            if (_isEmpty)
            {
                comboArtChangeReason.ItemsSource = GlobalVars.ArtStopReasonDict;
                comboArtChangeReason.DisplayMemberPath = "Value";
                comboArtChangeReason.SelectedValuePath = "Key";
            }
            else
            {
                comboArtChangeType.Items.Add("Substitute");
                comboArtChangeType.Items.Add("Switch");
                comboArtChangeType.Items.Add("Restart");
            }
        }
    }
}
