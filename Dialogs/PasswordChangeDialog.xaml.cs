using OpenMRSLite.Models.Local;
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
    /// Interaction logic for PasswordChangeDialog.xaml
    /// </summary>
    public partial class PasswordChangeDialog : Window
    {
        public PasswordChangeDialog()
        {
            InitializeComponent();
        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            if (txtNewPassword1.Password != txtNewPassword2.Password)
                MessageBox.Show("Please enter the same confirmation new password.", "Password Change Error");
            else
            { 
                var result = UserModel.setUserPassword(txtCurrentPassword.Password, txtNewPassword1.Password);
                if (result == false)
                    MessageBox.Show("Please enter correct current password.", "Password Change Error");
                else
                    DialogResult = true;
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
