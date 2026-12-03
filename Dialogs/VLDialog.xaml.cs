using OpenMRSLite.DAL;
using OpenMRSLite.Helpers;
using OpenMRSLite.Models.Local;
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using Path = System.IO.Path;

namespace OpenMRSLite.Dialogs
{
    /// <summary>
    /// Interaction logic for VLDialog.xaml
    /// </summary>
    public partial class VLDialog : Window
    {
        public VisitModel data { get; set; } = new VisitModel();


        public VLDialog()
        {
            DataContext = data;
            InitializeComponent();
        }
        public VLDialog(VisitModel visit)
        {
            InitializeComponent();
            this.data = visit;
            DataContext = this.data;
            if(data.VLReason == 163631 || data.VLReason == 163632)
            {
                cbClFailure.IsEnabled = true;
                cbImFailure.IsEnabled = true;               
            }
            else if (data.VLReason == 163634)
            {
                txtResonOthers.IsEnabled = true;
            }
            //if (!data.VLSampleCollectDt.HasValue)
                //data.VLSampleCollectDt = DateTime.Now;
        }
        private bool _isUpdating;

        private void Specimen_Checked(object sender, RoutedEventArgs e)
        {
            if (_isUpdating) return;

            try
            {
                _isUpdating = true;

                cbPlasma.IsChecked = sender == cbPlasma;
                cbWholeBd.IsChecked = sender == cbWholeBd;
                cbDbs.IsChecked = sender == cbDbs;

                if (sender == cbPlasma) data.Specimentype = 163636;
                if (sender == cbWholeBd) data.Specimentype = 163637;
                if (sender == cbDbs) data.Specimentype = 163638;
            }
            finally
            {
                _isUpdating = false;
            }
        }

        private void Reason_Checked(object sender, RoutedEventArgs e)
        {
            if (_isUpdating) return;

            try
            {
                _isUpdating = true;                
                cbRoutine.IsChecked = sender == cbRoutine;
                cbRepeated.IsChecked = sender == cbRepeated;
                cbOther.IsChecked = sender == cbOther;
                cbTargeted.IsChecked = sender == cbTargeted;

                if (sender == cbTargeted) data.VLReason = 163630;
                if (sender == cbRoutine) data.VLReason = 163629;
                if (sender == cbRepeated) data.VLReason = 163633;
                if (sender == cbOther) data.VLReason = 163634;

                if(data.VLReason == 163630)
                {
                    cbClFailure.IsEnabled = true;
                    cbImFailure.IsEnabled = true;
                }
                else
                {
                    cbClFailure.IsEnabled = false;
                    cbImFailure.IsEnabled = false;
                    cbClFailure.IsChecked = sender == cbClFailure;
                    cbImFailure.IsChecked = sender == cbImFailure;
                }

                if(data.VLReason == 163634)
                {
                    txtResonOthers.IsEnabled = true;
                }
                else
                {
                    txtResonOthers.IsEnabled = false;
                    data.VLReasonOther = null;
                }
            }
            finally
            {
                _isUpdating = false;
            }
        }

        private void Targeted_Checked(object sender, RoutedEventArgs e)
        {
            if (_isUpdating) return;

            try
            {
                _isUpdating = true;
                cbClFailure.IsChecked = sender == cbClFailure;
                cbImFailure.IsChecked = sender == cbImFailure;

                if (sender == cbClFailure) data.VLReason = 163631;
                if (sender == cbImFailure) data.VLReason = 163632;
            }
            finally
            {
                _isUpdating = false;
            }
        }

        private void DPSpecimenDt_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dpSpecimenDt.SelectedDate.HasValue)
            {
                var selectedDate = dpSpecimenDt.SelectedDate.Value;
                var currentTime = DateTime.Now;
                if (data.VLSampleCollectDt.HasValue) currentTime = data.VLSampleCollectDt.Value;

                data.VLSampleCollectDt = new DateTime(
                    selectedDate.Year,
                    selectedDate.Month,
                    selectedDate.Day,
                    currentTime.Hour,
                    currentTime.Minute,
                    currentTime.Second
                );
                tpSpecimenTime.Value = data.VLSampleCollectDt;
            }
        }
        
        private void TPSpecimenTime_ValueChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (dpSpecimenDt.SelectedDate.HasValue)
            {
                var date = dpSpecimenDt.SelectedDate.Value;
                var time = tpSpecimenTime.Value.Value;

                data.VLSampleCollectDt = new DateTime(
                    date.Year,
                    date.Month,
                    date.Day,
                    time.Hour,
                    time.Minute,
                    time.Second
                );
                tpSpecimenTime.Value = data.VLSampleCollectDt;
            }
        }
        private void BtnPrint_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (SaveViralLoadData())
                {
                    var printView = new VLPrintTemplate(data);
                    var modern = new ModernPrintWindow(printView);
                    modern.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Printing Error: " + ex.Message);
            }
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            (sender as Button)?.Focus();
            if (!ValidateRequiredViralLoadFields())
                return;

            SaveViralLoadData();
            DialogResult = false;
        }

        private bool ValidateRequiredViralLoadFields()
        {
            var error = GetRequiredViralLoadFieldError();
            if (!error.HasValue)
                return true;

            MessageBox.Show(this, error.Value.Value, "Viral Load Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            var field = error.Value.Key;
            field.BringIntoView();
            field.Focus();
            if (field is TextBox textBox)
                textBox.SelectAll();
            return false;
        }

        private KeyValuePair<Control, string>? GetRequiredViralLoadFieldError()
        {
            if (cbRoutine.IsChecked != true && cbRepeated.IsChecked != true &&
                cbTargeted.IsChecked != true && cbOther.IsChecked != true)
                return new KeyValuePair<Control, string>(cbRoutine, "Reason for Test is required.");

            if (cbTargeted.IsChecked == true &&
                cbClFailure.IsChecked != true && cbImFailure.IsChecked != true)
                return new KeyValuePair<Control, string>(cbClFailure,
                    "Please select Clinical Failure or Immunological Failure for Targeted testing.");

            if (cbOther.IsChecked == true && string.IsNullOrWhiteSpace(txtResonOthers.Text))
                return new KeyValuePair<Control, string>(txtResonOthers, "Please specify the other reason for testing.");

            if (!dpSpecimenDt.SelectedDate.HasValue)
                return new KeyValuePair<Control, string>(dpSpecimenDt, "Specimen Date is required.");

            return null;
        }

        private void BtnCancle_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        public bool SaveViralLoadData()
        {
            var db = LocalDb.Instance.db;
            db.RunInTransaction(() =>
            {
                db.InsertOrReplace(data);
            });
            return true;
        }

        public string EncryptInfo(string plainText)
        {
            string appDataDir = AppDomain.CurrentDomain.BaseDirectory; // Adjust to your data path
            string publicKeyPath = Path.Combine(appDataDir, "public_key.der");
            string privateKeyPath = Path.Combine(appDataDir, "private_key.der");

            string encryptedText = "";

            if (File.Exists(publicKeyPath) && File.Exists(privateKeyPath))
            {
                try
                {
                    using (RSA publicKey = EncryptionHelper.LoadPublicKey(publicKeyPath))
                    using (RSA privateKey = EncryptionHelper.LoadPrivateKey(privateKeyPath))
                    {
                        // 1. Encrypt the password with Public Key
                        string encryptedPass = EncryptionHelper.EncryptPassword(EncryptionHelper.qr_pass, publicKey);

                        // 2. Decrypt it back with Private Key
                        string decryptedPass = EncryptionHelper.DecryptPassword(encryptedPass, privateKey);
                        
                        // 3. Encrypt the actual data using AES
                        encryptedText = EncryptionHelper.EncryptData(plainText, decryptedPass);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Encryption error: {ex.Message}");
                }
            }
            return encryptedText;
        }
    }
}
