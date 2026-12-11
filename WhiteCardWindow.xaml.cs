using Microsoft.Win32;
using OfficeOpenXml.FormulaParsing.ExpressionGraph;
using OpenMRSLite.Dialogs;
using OpenMRSLite.Helpers;
using OpenMRSLite.Helpers.Reports;
using OpenMRSLite.Models.Local;
using OpenMRSLite.ViewModels;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using RestSharp.Extensions;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace OpenMRSLite
{
    /// <summary>
    /// Interaction logic for WhiteCardWindow.xaml
    /// </summary>
    public partial class WhiteCardWindow : Window
    {
        #region Data Models
        public WhiteCardViewModel data { get; set; } = new WhiteCardViewModel();
        private readonly Dictionary<DatePicker, string> patientDateInputTexts = new Dictionary<DatePicker, string>();
        private bool loadingPatientAge;
        private bool patientActionsAvailable;
        private bool patientActionRefreshPending;
        public Func<Window> ReturnWindowFactory { get; set; }
        #endregion

        public WhiteCardWindow() : this(false)
        {
        }

        public WhiteCardWindow(bool isShortTerm)
        {
            InitializeComponent();
            data.CurrentPatient.is_shorterm_patient = isShortTerm;
            SetupForm();
            //ConfigurePatientActionValidation();
        }
        public WhiteCardWindow(PatientModel patient) 
        {
            InitializeComponent();
            data = new WhiteCardViewModel(patient);
            SetupForm();
            //ConfigurePatientActionValidation();
        }
        private void btnSavePatient_Click(object sender, RoutedEventArgs e)
        {
            btnSavePatient.Focus();
            if (!ValidateRequiredPatientFields())
                return;
            if (data.SavePatient())
            {

                MessageBox.Show("Patient record saved successfully.", "Patient Saved");
                btnAddVisit.IsEnabled = true;
                btnAddOutcome.IsEnabled = true;
                UpdatePatientActionAvailability();

            }
            else
                MessageBox.Show("Duplication in ART Registration Number", "Duplicate Number");
        }

        /// <summary>
        /// Validates and saves the patient with everything on the white card (visits included).
        /// Shows the validation / duplicate message itself and returns false if it could not save.
        /// </summary>
        private bool SavePatientRecord()
        {
            if (!ValidateRequiredPatientFields())
                return false;

            if (data.SavePatient())
                return true;
            else
            {
                MessageBox.Show("Duplication in ART Number or INGO ID.", "REACH Care");
                return false;
            }
        }

        // Called after a visit is added or changed from the visit dialog, so it is stored straight away.
        private void SaveAfterVisitChange()
        {
            if (data.SaveVisits())
                MessageBox.Show("Visit saved.", "Visit Saved");
            else
                MessageBox.Show("Save the patient record before saving visits.", "Visit");
        }

        private void SaveAfterOutcomeChange()
        {
            if (data.SaveOutcomes())
                MessageBox.Show("Outcome saved.", "Outcome Saved");
            else
                MessageBox.Show("Save the patient record before saving outcomes.", "Outcome");
        }

        private bool ValidateRequiredPatientFields()
        {
            var validationError = GetPatientValidationError();
            if (!validationError.HasValue)
                return true;

            var invalidField = validationError.Value;
            MessageBox.Show(this, invalidField.Value,
                "Patient Validation", MessageBoxButton.OK, MessageBoxImage.Warning);

            var firstField = invalidField.Key;
            for (DependencyObject parent = firstField; parent != null;
                parent = LogicalTreeHelper.GetParent(parent))
            {
                if (parent is TabItem tab)
                    tab.IsSelected = true;
            }

            UpdateLayout();
            firstField.BringIntoView();
            firstField.Focus();
            if (firstField is TextBox textBox)
                textBox.SelectAll();

            return false;
        }

        private KeyValuePair<Control, string>? GetPatientValidationError()
        {
            return GetPatientValidationErrorForSections(false);
        }

        private KeyValuePair<Control, string>? GetPatientValidationErrorForSections(bool validateAll)
        {

            
            var dateError1 =
     GetPatientDateValidationError(dpDOB, "Date of Birth", true);

            bool isPatientSuccess =
                !string.IsNullOrWhiteSpace(txtNAPRTRegNo.Text) &&
                !string.IsNullOrWhiteSpace(txtPatientName.Text) &&
                int.TryParse(txtAge.Text.Trim(), out var age1) &&
                age1 > 1 &&
                dateError1 == null &&
                comboGender.SelectedItem != null &&
                comboEntryPoint.SelectedItem != null;

            if (validateAll || IsOnSelectedPatientPage(txtNAPRTRegNo))
            {
                if (string.IsNullOrWhiteSpace(txtNAPRTRegNo.Text))
                    return new KeyValuePair<Control, string>(txtNAPRTRegNo, "Registration Number is required.");
                if (string.IsNullOrWhiteSpace(txtPatientName.Text))
                    return new KeyValuePair<Control, string>(txtPatientName, "Patient Name is required.");
                if (string.IsNullOrWhiteSpace(txtAge.Text))
                    return new KeyValuePair<Control, string>(txtAge, "Age is required.");
                if (!int.TryParse(txtAge.Text.Trim(), out var age) || age <= 1)
                    return new KeyValuePair<Control, string>(txtAge, "Age must be a whole number greater than 1.");
    
                var dateError = GetPatientDateValidationError(dpDOB, "Date of Birth", true);
                if (dateError != null)
                    return new KeyValuePair<Control, string>(dpDOB, dateError);
                if (comboGender.SelectedItem == null || comboGender.SelectedValue == null)
                    return new KeyValuePair<Control, string>(comboGender, "Sex is required.");
                //if (comboPtRegion.SelectedItem == null ||
                //    string.IsNullOrWhiteSpace(Convert.ToString(comboPtRegion.SelectedValue)))
                //    return new KeyValuePair<Control, string>(comboPtRegion, "State Or Region is required.");
                //if (comboPtTownship.SelectedItem == null ||
                //    string.IsNullOrWhiteSpace(Convert.ToString(comboPtTownship.SelectedValue)))
                //    return new KeyValuePair<Control, string>(comboPtTownship, "Township is required.");
    
                //dateError = GetPatientDateValidationError(dpHivPosDt, "HIV Test Date");
                //if (dateError != null)
                    //return new KeyValuePair<Control, string>(dpHivPosDt, dateError);
                if (comboEntryPoint.SelectedItem == null ||
                    !int.TryParse(Convert.ToString(comboEntryPoint.SelectedValue), out var entryPoint) ||
                    entryPoint <= 0)
                    return new KeyValuePair<Control, string>(comboEntryPoint, "Entry Point is required.");

                if (entryPoint == 11 && string.IsNullOrWhiteSpace(txtEntryOther.Text))
                    return new KeyValuePair<Control, string>(txtEntryOther, "Entry Point Other is required when Entry Point is Others.");
    
                if (entryPoint == GlobalVars.PRE_ART_TIN || entryPoint == GlobalVars.ART_TIN)
                {
                    dateError = GetPatientDateValidationError(dpTransferIn, "Transfer-In Date");
                    if (dateError != null)
                        return new KeyValuePair<Control, string>(dpTransferIn, dateError);
                    
                    var dphivDTError = GetPatientDateValidationError(dpHivPosDt, "HIV Test Date");
                    if (dphivDTError == null  && dpHivPosDt.SelectedDate.Value.Date >= dpTransferIn.SelectedDate.Value.Date)
                        return new KeyValuePair<Control, string>(dpHivPosDt,
                            "HIV Test Date must be earlier than Transfer-In Date.");
                }
                isPatientSuccess = true;
            }
            
            if (validateAll || IsOnSelectedPatientPage(comboRiskFactor))
            {
                if (!isPatientSuccess)
                    return new KeyValuePair<Control, string>(comboRiskFactor, "Please complete Identification");

                if (comboRiskFactor.SelectedItem == null ||
                    !int.TryParse(Convert.ToString(comboRiskFactor.SelectedValue), out var riskFactor) ||
                    riskFactor <= 0)
                    return new KeyValuePair<Control, string>(comboRiskFactor, "Risk Factor for HIV is required.");
                if (riskFactor == 16 && string.IsNullOrWhiteSpace(txtRiskFactorOther.Text))
                    return new KeyValuePair<Control, string>(txtRiskFactorOther,
                        "Risk Factor Detail is required when Risk Factor for HIV is Others.");
                if (cbIDUTherapy.IsChecked == true &&
                    (comboIDUType.SelectedItem == null ||
                     string.IsNullOrWhiteSpace(Convert.ToString(comboIDUType.SelectedValue))))
                    return new KeyValuePair<Control, string>(comboIDUType,
                        "Type of Opioid Substitution Therapy (OST) is required.");
                if (cbIDUTherapy.IsChecked == true &&
                    string.Equals(Convert.ToString(comboIDUType.SelectedValue), "Other", StringComparison.Ordinal) &&
                    string.IsNullOrWhiteSpace(txtOSTOther.Text))
                    return new KeyValuePair<Control, string>(txtOSTOther,
                        "OST Detail is required when Type of OST is Other.");
            }

            if (validateAll || IsOnSelectedPatientPage(comboMaritalStatus))
            {
                if (!isPatientSuccess)
                    return new KeyValuePair<Control, string>(comboMaritalStatus, "Please complete Identification");

                //if (comboMaritalStatus.SelectedItem == null ||
                //    !int.TryParse(Convert.ToString(comboMaritalStatus.SelectedValue), out var maritalStatus) ||
                //    !GlobalVars.MaritalDict.ContainsKey(maritalStatus))
                //    return new KeyValuePair<Control, string>(comboMaritalStatus, "Marital Status is required.");
            }

            if (validateAll || IsOnSelectedPatientPage(comboArtType))
            {
                if (!isPatientSuccess)
                    return new KeyValuePair<Control, string>(comboArtType, "Please complete Identification");

                if (Convert.ToString(comboEntryPoint.SelectedValue) == Convert.ToString(GlobalVars.ART_TIN) &&
                    cbArtHistory.IsChecked != true)
                    return new KeyValuePair<Control, string>(cbArtHistory,
                        "Please check 'Was ART received before?' when Entry Point is Transfer in ART from another clinic.");

                if (cbArtHistory.IsChecked == true &&
                    (comboArtType.SelectedItem == null ||
                     !int.TryParse(Convert.ToString(comboArtType.SelectedValue), out var artType) ||
                     artType <= 0))
                    return new KeyValuePair<Control, string>(comboArtType, "ART Type is required.");
    
                if (cbArtHistory.IsChecked == true && !data.ArtHistories.Any())
                    return new KeyValuePair<Control, string>(btnAddARTHistoryTab,
                        "Please add ART history record ");
            }

            return null;
        }

        private void ConfigurePatientActionValidation()
        {
            AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler(PatientRequiredInputChanged), true);
            AddHandler(Selector.SelectionChangedEvent, new SelectionChangedEventHandler(PatientRequiredInputChanged), true);
            AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(PatientRequiredInputChanged), true);
            AddHandler(ToggleButton.UncheckedEvent, new RoutedEventHandler(PatientRequiredInputChanged), true);
            AddHandler(Keyboard.LostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(PatientRequiredInputChanged), true);
            data.ArtHistories.CollectionChanged += (sender, args) => QueuePatientActionRefresh();
            Loaded += (sender, args) => QueuePatientActionRefresh();
            UpdatePatientActionAvailability();
        }

        private void PatientRequiredInputChanged(object sender, RoutedEventArgs e)
        {
            QueuePatientActionRefresh();
        }

        private void QueuePatientActionRefresh()
        {
            if (patientActionRefreshPending) return;
            patientActionRefreshPending = true;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                patientActionRefreshPending = false;
                UpdatePatientActionAvailability();
            }), System.Windows.Threading.DispatcherPriority.Background);
        }

        private void UpdatePatientActionAvailability()
        {
            patientActionsAvailable = data.CurrentPatient.PatientId.GetValueOrDefault() > 0;
             //   && !GetPatientValidationErrorForSections(true).HasValue;
            btnAddVisit.IsEnabled = patientActionsAvailable;
            btnAddOutcome.IsEnabled = patientActionsAvailable;
            CommandManager.InvalidateRequerySuggested();
        }

        private void AddVisit_CanExecute(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute = patientActionsAvailable;
            e.Handled = true;
        }

        private static bool IsOnSelectedPatientPage(Control field)
        {
            for (DependencyObject parent = field; parent != null;
                parent = LogicalTreeHelper.GetParent(parent))
            {
                if (parent is TabItem tab && !tab.IsSelected)
                    return false;
            }
            return true;
        }
        private string GetPatientDateValidationError(DatePicker picker, string fieldName,
            bool mustBeBeforeToday = false)
        {
            var dateText = patientDateInputTexts.TryGetValue(picker, out var inputText)
                ? inputText
                : picker.Text;
            if (string.IsNullOrWhiteSpace(dateText))
                return fieldName + " is required.";

            var culture = picker.Language.GetSpecificCulture();
            if (!DateTime.TryParseExact(dateText.Trim(), "d", culture, DateTimeStyles.None, out var date))
                return "Enter " + fieldName + " in " + culture.DateTimeFormat.ShortDatePattern + " format.";
            if (mustBeBeforeToday && date.Date >= DateTime.Today)
                return fieldName + " must be earlier than today.";
            if (!picker.SelectedDate.HasValue || picker.SelectedDate.Value.Date != date.Date)
                return "Choose a " + fieldName + " within the allowed date range.";

            return null;
        }

        private void btnWhiteCardPDF_Click(object sender, RoutedEventArgs e)
        {
            //
            var dialog = new SaveFileDialog();
            dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            dialog.FileName = string.Format(@"{0}_{1}",data.CurrentPatient.Name, DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            Console.WriteLine("File Name "+ dialog.FileName); 
            dialog.DefaultExt = ".pdf";
            dialog.Filter = "PDF Document|*.pdf";
            if (dialog.ShowDialog() == true)
            {
                PDFWriter.FILE_NAME = dialog.FileName;
                if (PDFWriter.Write_WhiteCardPDF(data))
                {
                    MessageBox.Show("Treatment Card is successfully saved!", "PDF Download");
                }
                else
                {
                    MessageBox.Show("There are some problem in exporting PDF!", "PDF Download");
                }
            }

        }

        #region InitData
        private void SetupForm()
        {
            if (data.CurrentPatient.is_shorterm_patient)
                Title = "Short Term Patient Registration";

            Console.WriteLine("data.CurrentPatient.PatientId " + data.CurrentPatient.PatientId);
            if (!data.CurrentPatient.PatientId.HasValue)
            {
                btnAddVisit.IsEnabled = false;
                btnAddOutcome.IsEnabled = false;
            }



            comboINGOName.ItemsSource = GlobalVars.IngoDict;
            comboINGOName.DisplayMemberPath = "Key";
            comboINGOName.SelectedValuePath = "Value";

            comboEnrollment.ItemsSource = GlobalVars.EnrollmentDict;
            comboEnrollment.DisplayMemberPath = "Value";
            comboEnrollment.SelectedValuePath = "Key";

            comboEntryPoint.ItemsSource = GlobalVars.EntryPointsDict;
            comboEntryPoint.DisplayMemberPath = "Value";
            comboEntryPoint.SelectedValuePath = "Key";

            comboPtRegion.ItemsSource = GlobalVars.Townships;
            comboPtRegion.DisplayMemberPath = "Key";
            comboPtRegion.SelectedValuePath = "Key";

            comboRiskFactor.ItemsSource = GlobalVars.RiskFactorDict;
            comboRiskFactor.DisplayMemberPath = "Value";
            comboRiskFactor.SelectedValuePath = "Key";

            comboRiskFactor2.ItemsSource = GlobalVars.RiskFactorDict;
            comboRiskFactor2.DisplayMemberPath = "Value";
            comboRiskFactor2.SelectedValuePath = "Key";

            comboMaritalStatus.ItemsSource = GlobalVars.MaritalDict;
            comboMaritalStatus.DisplayMemberPath = "Value";
            comboMaritalStatus.SelectedValuePath = "Key";

            dpDOB.DisplayDateEnd = DateTime.Now;
            dpDOB.DisplayDateStart = new DateTime(1900, 1, 1);
            txtHivPosPlace.IsEnabled = true;
            txtPrevClinic.IsEnabled = true;
            //txtEntryOther.IsEnabled = false;

            comboIDUType.IsEnabled = false;
            dpIDUTxStart.IsEnabled = false;
            dpIDUTxStop.IsEnabled = false;
            comboRiskFactor2.IsEnabled = data.CurrentPatient.RiskFactor2 > 0 ? true : false;
            //txtEntryOther.IsEnabled = data.CurrentPatient.EntryPoint == 11 ? true : false;

            this.DataContext = data;

            //txtComo_Other.Visibility = Visibility.Hidden;
                   


            if (!GlobalConst.MultipleSite)
            {
                lblMultiSite.Visibility = Visibility.Hidden;
                comboSiteNames.Visibility = Visibility.Hidden;
                btnAddSite.Visibility = Visibility.Hidden;
            }

            if (data.CurrentPatient != null)
                UpdatePatientAgeFromBirthDate();

        }
        #endregion

        #region GUI Events
        private void close_Window(object sender, RoutedEventArgs e)
        {
            Close();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);
            if (e.Cancel) return;

            try
            {
                var returnWindow = ReturnWindowFactory != null
                    ? ReturnWindowFactory() : new PatientListWindow();
                returnWindow.Show();
            }
            catch (Exception ex)
            {
                e.Cancel = true;
                MessageBox.Show(this, "Unable to return to the previous page. " + ex.Message,
                    "Patient Record", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        private void txtINGOARTRegNo_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (txtINGOARTRegNo.Text.Trim().Length > 0)
            {
                comboINGOName.IsEnabled = true;
            }
            else
            {
                comboINGOName.IsEnabled = false;
                comboINGOName.SelectedValue = null;
            }
        }
        private void comboSiteNames_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
        private void btnAddSite_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SiteListDialog();
            if (dialog.ShowDialog() == true)
                data.Sites = new ObservableCollection<LocationModel>(LocationModel.getSites());
            comboSiteNames.ItemsSource = data.Sites;
        }
        #endregion

        #region Patient Identification Events
        private void comboEnrollment_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded && comboEnrollment.SelectedValue is int enrollmentStatus && enrollmentStatus != 5)
            {
                data.CurrentPatient.EnrollmentOther = null;
                txtEnrollmentOther.GetBindingExpression(TextBox.TextProperty).UpdateTarget();
            }
        }

        private void comboEntryPoint_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            
            if (IsLoaded && !(comboEntryPoint.SelectedValue is int entryPoint && entryPoint == 11))
            {
                txtEntryOther.Text = "";
            }

            //if (IsLoaded && comboEntryPoint.SelectedValue is int selectedEntryPoint &&
            //    selectedEntryPoint != GlobalVars.PRE_ART_TIN && selectedEntryPoint != GlobalVars.ART_TIN)
            //{
            //    data.CurrentPatient.TransferInDt = null;
            //    data.CurrentPatient.NameOfPrevClinic = null;
            //    data.CurrentPatient.PrevClinicType = 0;
            //    dpTransferIn.GetBindingExpression(DatePicker.SelectedDateProperty).UpdateTarget();
            //    txtPrevClinic.GetBindingExpression(TextBox.TextProperty).UpdateTarget();
            //    txtPrevClinic.ClearValue(TextBox.BorderBrushProperty);
            //}

            if (IsLoaded && !(comboEntryPoint.SelectedValue is int selectedEntryPoint &&
                (selectedEntryPoint == GlobalVars.PRE_ART_TIN || selectedEntryPoint == GlobalVars.ART_TIN)))
                        {
                            data.CurrentPatient.TransferInDt = null;
                            data.CurrentPatient.NameOfPrevClinic = null;
                            data.CurrentPatient.TransferInType = 0;
                            dpTransferIn.GetBindingExpression(DatePicker.SelectedDateProperty).UpdateTarget();
                            txtPrevClinic.GetBindingExpression(TextBox.TextProperty).UpdateTarget();
                            comboPrevClinicType.GetBindingExpression(ComboBox.SelectedValueProperty).UpdateTarget();
                            txtPrevClinic.ClearValue(TextBox.BorderBrushProperty);
                        }
        }
        private void txtAge_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (loadingPatientAge || !int.TryParse(txtAge.Text.Trim(), out var age) ||
                age <= 1 || age >= DateTime.Today.Year)
                return;

            var birthDate = DateTime.Today.AddYears(-age);
            if (dpDOB.DisplayDateStart.HasValue && birthDate < dpDOB.DisplayDateStart.Value.Date)
                return;

            dpDOB.SelectedDate = birthDate;
            patientDateInputTexts[dpDOB] = birthDate.ToString("d", dpDOB.Language.GetSpecificCulture());
        }

        private void PatientDate_PreviewLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            var picker = (DatePicker)sender;
            var editor = picker.Template?.FindName("PART_TextBox", picker) as DatePickerTextBox;
            patientDateInputTexts[picker] = editor?.Text ?? picker.Text;
        }

        private void PatientDate_DateValidationError(object sender, DatePickerDateValidationErrorEventArgs e)
        {
            patientDateInputTexts[(DatePicker)sender] = e.Text;
            e.ThrowException = false;
        }

        private void dpDOB_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            patientDateInputTexts[dpDOB] = dpDOB.SelectedDate?.ToString("d", dpDOB.Language.GetSpecificCulture())
                ?? string.Empty;
            UpdatePatientAgeFromBirthDate();
        }

        private void UpdatePatientAgeFromBirthDate()
        {
            loadingPatientAge = true;
            try
            {
                if (!dpDOB.SelectedDate.HasValue || dpDOB.SelectedDate.Value.Date > DateTime.Today)
                {
                    txtAge.Clear();
                    return;
                }

                var birthDate = dpDOB.SelectedDate.Value.Date;
                var age = DateTime.Today.Year - birthDate.Year;
                if (birthDate > DateTime.Today.AddYears(-age))
                    age--;

                txtAge.Text = age.ToString();
            }
            finally
            {
                loadingPatientAge = false;
            }
        }
        private void txtAST_TextChanged(object sender, TextChangedEventArgs e)
        { 
            if (txtAst.Text.Trim().Length > 0 && txtPlatelets.Text.Trim().Length > 0)
            {
                double ast = double.Parse(txtAst.Text);
                double platelets = double.Parse(txtPlatelets.Text);
                double astRatio = (ast / 40) * 100 / platelets;
                txtApriScore.Text = astRatio.ToString();
                data.HepCPatient.ApriScore= astRatio.ToString();
            }
        }

        private void txtPlatelets_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (txtAst.Text.Trim().Length > 0 && txtPlatelets.Text.Trim().Length > 0)
            {   
                double ast = double.Parse(txtAst.Text);
                double platelets = double.Parse(txtPlatelets.Text);             
                double astRatio = (ast / 40) * 100 / platelets;
                txtApriScore.Text = astRatio.ToString();
                data.HepCPatient.ApriScore = astRatio.ToString();
            }
        }

        private void txtApriScore_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (txtAst.Text == "" || txtPlatelets.Text == ""  || txtAst.Text == null|| txtPlatelets.Text == null)
            {              
                data.HepCPatient.ApriScore = txtApriScore.Text;
            }
        }       
        private void comboGender_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
        private void comboPtRegion_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (comboPtRegion.SelectedItem is KeyValuePair<string, List<string>> region)
                comboPtTownship.ItemsSource = region.Value.OrderBy(town => town).ToList();
            else
                comboPtTownship.ItemsSource = null;
        }
        private void dpHivPosDt_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            patientDateInputTexts[dpHivPosDt] = dpHivPosDt.SelectedDate?.ToString(
                "d", dpHivPosDt.Language.GetSpecificCulture()) ?? string.Empty;
            if (dpHivPosDt.SelectedDate != null)
            {
                //txtHivPosPlace.BorderBrush = System.Windows.Media.Brushes.Red;
                txtHivPosPlace.IsEnabled = true;
            }
        }
        private void dpTransferIn_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            patientDateInputTexts[dpTransferIn] = dpTransferIn.SelectedDate?.ToString(
                "d", dpTransferIn.Language.GetSpecificCulture()) ?? string.Empty;
            if (dpTransferIn.SelectedDate != null)
            {
                //txtPrevClinic.BorderBrush = System.Windows.Media.Brushes.Red;
                txtPrevClinic.IsEnabled = true;
            }
        }
        private void txtHivPosPlace_IsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
        {

        }
        #endregion

        private void cbArtHistory_Unchecked(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded || comboArtType == null)
                return;

            data.CurrentPatient.ArtHistoryType = 0;
            comboArtType.SetCurrentValue(ComboBox.SelectedValueProperty, "0");
        }

        #region Personal History Events
        private void cbIDUTherapy_Checked(object sender, RoutedEventArgs e)
        {
            comboIDUType.IsEnabled = true;
            dpIDUTxStart.IsEnabled = true;
            dpIDUTxStop.IsEnabled = true;
        }

        private void cbIDUTherapy_Unchecked(object sender, RoutedEventArgs e)
        {
            comboIDUType.IsEnabled = false;
            dpIDUTxStart.IsEnabled = false;
            dpIDUTxStop.IsEnabled = false;
            comboIDUType.SelectedValue = null;
            dpIDUTxStart.SelectedDate = null;
            dpIDUTxStop.SelectedDate = null;
            if (IsLoaded)
                ClearOSTOther();
        }

        private void comboIDUType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded && !string.Equals(Convert.ToString(comboIDUType.SelectedValue), "Other", StringComparison.Ordinal))
                ClearOSTOther();
        }

        private void ClearOSTOther()
        {
            data.CurrentPatient.OSTOther = string.Empty;
            txtOSTOther.SetCurrentValue(TextBox.TextProperty, string.Empty);
        }

        private void comboRiskFactor_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            
                // not empty and not others
                if (comboRiskFactor.SelectedItem != null && ((KeyValuePair<int,string>) comboRiskFactor.SelectedItem).Key != 16)
                {
                comboRiskFactor2.IsEnabled = true;
                if (comboRiskFactor2.SelectedValue != null && comboRiskFactor2.SelectedValue.ToString() == comboRiskFactor.SelectedValue.ToString())
                {
                    MessageBox.Show("You cannot choose same risk factor twice. Please try again.", "Risk Factor");
                    comboRiskFactor.SelectedItem = null;
                    data.CurrentPatient.RiskFactor = 0;
                }
            }
            else
            {
                comboRiskFactor2.IsEnabled = false;
                comboRiskFactor2.SelectedItem = null;
                data.CurrentPatient.RiskFactor2 = 0;
            }

            if (IsLoaded && !(comboRiskFactor.SelectedValue is int riskFactor && riskFactor == 16))
            {
                data.CurrentPatient.RiskFactorOther = string.Empty;
                txtRiskFactorOther.GetBindingExpression(TextBox.TextProperty)?.UpdateTarget();
            }
        }

        private void comboRiskFactor2_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (comboRiskFactor2.SelectedValue != null && comboRiskFactor2.SelectedValue.ToString() == comboRiskFactor.SelectedValue.ToString())
            {
                MessageBox.Show("You cannot choose same risk factor twice. Please try again.", "Risk Factor");
                comboRiskFactor2.SelectedItem = null;
                data.CurrentPatient.RiskFactor2 = 0;
            }
        }
        #endregion

        #region Text Input Validation
        private void PreviewTextInput_NumberOnly(object sender, TextCompositionEventArgs e)
        {
            var textBox = sender as TextBox;
            e.Handled = Regex.IsMatch(e.Text, "[^0-9]+");
        }

        private void PreviewTextInput_DecimalOnly(object sender, TextCompositionEventArgs e)
        {
            var textBox = sender as TextBox;
            e.Handled = Regex.IsMatch(e.Text, "[^0-9.]+");
        }

        private void txtNAPRTRegNo_TextChanged(object sender, TextChangedEventArgs e)
        {
            if ((new Regex(@"^\d{3}/\d{2}/(([A-Z]{1}\d{4})|([A-Z]{2}\d{3})|([A-Z]{3}\d{2})|(\d{5}))/\d{2}$")).IsMatch(txtNAPRTRegNo.Text))
                txtNAPRTRegNo.Foreground = new SolidColorBrush(Colors.Black);
            else if ((new Regex(@"^\d{3}/\d{3}/\d{2}/(([A-Z]{1}\d{4})|([A-Z]{2}\d{3})|([A-Z]{3}\d{2})|(\d{5}))/\d{2}$")).IsMatch(txtNAPRTRegNo.Text))
                txtNAPRTRegNo.Foreground = new SolidColorBrush(Colors.Black);
            else
                txtNAPRTRegNo.Foreground = new SolidColorBrush(Colors.Red);
        }
        #endregion



        #region Family History Events
        private void btnAddFamilyHistoryTab_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new FamilyMemeberDialog { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                data.FamilyMembers.Add(dialog.data);
                dgFamilyGrid.View.Refresh();
            }                
        }
        private void dgFamilyGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgFamilyGrid.SelectedItem is FamilyHistoryModel item)
            {
                EditFamilyMember(item);
            }
        }

        private void btnEditFamilyMember_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            if (sender is Button button && button.DataContext is FamilyHistoryModel item)
                EditFamilyMember(item);
        }

        private void EditFamilyMember(FamilyHistoryModel item)
        {
            var newItem = (FamilyHistoryModel)item.Clone();
            var dialog = new FamilyMemeberDialog(newItem) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                data.FamilyMembers.Remove(item);
                data.FamilyMembers.Add(dialog.data);
                dgFamilyGrid.View.Refresh();
            }
        }
        private void dgFamilyGrid_RecordDeleted(object sender, Syncfusion.UI.Xaml.Grid.RecordDeletedEventArgs e) => data.DelFamilyMembers.Add(e.Items.First() as FamilyHistoryModel);
        #endregion

        #region ART History
        private void btnAddARTHistoryTab_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ArtHistoryDialog { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                data.ArtHistories.Add(dialog.data);
                refreshArtHistory();
                if (data.CurrentPatient.ArtHistoryType == 2) // Earlier ART
                    checkArtInitDateFromHistory(dialog.data);
            }                
        }

        private void dgArtHistory_RecordDeleted(object sender, Syncfusion.UI.Xaml.Grid.RecordDeletedEventArgs e)
        {
            var itm = e.Items.First() as ArtHistoryModel;
            if(data.CurrentPatient.ArtStartDt == itm.ArtStartDt) data.CurrentPatient.ArtStartDt = null;
            data.DelArtHistories.Add(itm);
            refreshArtHistory();
            if (data.CurrentPatient.ArtHistoryType == 2)
            {
                foreach (var dd in data.ArtHistories)
                {
                    checkArtInitDateFromHistory(dd);
                }
            }
        }

        private void dgArtHistory_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgArtHistory.SelectedItem != null)
            {
                var item = dgArtHistory.SelectedItem as ArtHistoryModel;
                var newItem = (ArtHistoryModel)item.Clone();
                var dialog = new ArtHistoryDialog(newItem) { Owner = this };
                if (dialog.ShowDialog() == true)
                {
                    data.ArtHistories.Remove(item);
                    data.ArtHistories.Add(dialog.data);
                    refreshArtHistory();
                    if (data.CurrentPatient.ArtHistoryType == 2) // Earlier ART
                        checkArtInitDateFromHistory(dialog.data);
                }
            }
        }

        private void refreshArtHistory()
        {
            // work around to fix datagrid date sorting bug
            var sortColumnDescription = dgArtHistory.SortColumnDescriptions.FirstOrDefault(col => col.ColumnName == "ArtStartDt");
            if (sortColumnDescription != null)
                dgArtHistory.SortColumnDescriptions.Remove(sortColumnDescription);

            dgArtHistory.SortColumnDescriptions.Add(new Syncfusion.UI.Xaml.Grid.SortColumnDescription() { ColumnName = "ArtStartDt", SortDirection = ListSortDirection.Ascending });

            dgArtHistory.View.Refresh();
        }
        #endregion

        #region Lab History
        private void btnAddLabHistory_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new AddLabHistoryDialog();
            if (dialog.ShowDialog() == true)
            {
                data.LabHistories.Add(dialog.data);
                refreshLabHistory();
            }
        }
        private void dgLabHistory_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgLabHistory.SelectedItem != null)
            {
                var item = dgLabHistory.SelectedItem as LabHistoryModel;
                var newItem = (LabHistoryModel)item.Clone();
                var dialog = new AddLabHistoryDialog(newItem);
                if (dialog.ShowDialog() == true)
                {
                    data.LabHistories.Remove(item);
                    data.LabHistories.Add(dialog.data);
                    refreshLabHistory();
                }
            }
        }
        private void refreshLabHistory()
        {
            // work around to fix datagrid date sorting bug
            var sortColumnDescription = dgLabHistory.SortColumnDescriptions.FirstOrDefault(col => col.ColumnName == "ResultDt");
            if (sortColumnDescription != null)
                dgLabHistory.SortColumnDescriptions.Remove(sortColumnDescription);

            dgLabHistory.SortColumnDescriptions.Add(new Syncfusion.UI.Xaml.Grid.SortColumnDescription() { ColumnName = "ResultDt", SortDirection = ListSortDirection.Ascending });

            dgLabHistory.View.Refresh();
        }
        private void dgLabHistory_RecordDeleted(object sender, Syncfusion.UI.Xaml.Grid.RecordDeletedEventArgs e) => data.DelLabHistories.Add(e.Items.First() as LabHistoryModel);        
        #endregion

        #region Outcome
        private void btnAddOutcome_Click(object sender, RoutedEventArgs e)
        {
            UpdatePatientActionAvailability();
            //if (!patientActionsAvailable) return;
            if (!data.CurrentPatient.PatientId.HasValue)
            {
                MessageBox.Show("Save the patient record before adding an outcome.", "Outcome");
                return;
            }
            var dialog = new EOFDialog();
            if (dialog.ShowDialog() == true)
            {
                data.Outcomes.Add(dialog.data);
                dgEOF.View.Refresh();
                SaveAfterOutcomeChange();
                    
            }
        }
        private void dgEof_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgEOF.SelectedItem != null)
            {
                var item = dgEOF.SelectedItem as OutcomeModel;
                var newItem = (OutcomeModel)item.Clone();
                var dialog = new EOFDialog(newItem);
                if (dialog.ShowDialog() == true)
                {
                    data.Outcomes.Remove(item);
                    data.Outcomes.Add(dialog.data);
                    dgEOF.View.Refresh();
                    SaveAfterOutcomeChange();
                }
            }
        }
        private void refreshOutcome()
        {
            // work around to fix datagrid date sorting bug
            var sortColumnDescription = dgEOF.SortColumnDescriptions.FirstOrDefault(col => col.ColumnName == "OutcomeDt");
            if (sortColumnDescription != null)
                dgArtHistory.SortColumnDescriptions.Remove(sortColumnDescription);

            dgEOF.SortColumnDescriptions.Add(new Syncfusion.UI.Xaml.Grid.SortColumnDescription() { ColumnName = "OutcomeDt", SortDirection = ListSortDirection.Ascending });

            dgEOF.View.Refresh();
        }
        private void dgEOF_RecordDeleted(object sender, Syncfusion.UI.Xaml.Grid.RecordDeletedEventArgs e)
        {
            foreach (var outcome in e.Items.OfType<OutcomeModel>())
            {
                data.Outcomes.Remove(outcome);
                data.DelOutcomes.Add(outcome);
            }
            SaveAfterOutcomeChange();
        }
        #endregion

        #region Visits
        private void btnAddVisit_Click(object sender, RoutedEventArgs e)
        {
            UpdatePatientActionAvailability();
            //if (!patientActionsAvailable) return;
            //if (!data.CurrentPatient.PatientId.HasValue)
            //{
            //    MessageBox.Show("Save the patient record before adding a visit.", "Visit");
            //    return;
            //}
            Console.WriteLine("visit or add visit");

            var visit = new VisitModel();
            if (data.Visits.Count > 0)
            {
                var lastVisit = data.Visits.OrderBy(x => x.VisitDt).Last();
                visit = lastVisit.guessNextVisit();
            }
            visit.PatientId = data.CurrentPatient.PatientId.Value; 

            
            var dialog = new VisitDialog(visit, true);

            if (dialog.ShowDialog() == true)
            {    
                if (dialog.data.VisitDt > DateTime.Now)
                    MessageBox.Show("Visit date cannot be future date.", "Visit Error");
                else if (data.Visits.Any(x => x.VisitDt.Date == dialog.data.VisitDt.Date))
                    MessageBox.Show("Visit date cannot be duplicated.", "Visit Error");
                else
                {
                    if (checkArtType(dialog.data))
                    {
                        data.Visits.Add(dialog.data);
                        refreshVisits();
                        checkArtInitDateFromVisit(dialog.data);
                        SaveAfterVisitChange();
                    }
                    else
                        MessageBox.Show("You need to fill up the reason!", "ART Check");
                }
            }
        }
        private void dgVisits_RecordDeleted(object sender, Syncfusion.UI.Xaml.Grid.RecordDeletedEventArgs e)
        {
            foreach (var visit in e.Items.OfType<VisitModel>())
            {
                data.Visits.Remove(visit);
                data.DelVisits.Add(visit);
            }
            refreshVisits();
            SaveAfterVisitChange();
        }
        private void dgVisits_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgVisits.SelectedItem != null)
            {
                var item = dgVisits.SelectedItem as VisitModel;
                var newItem = (VisitModel)item.Clone();
                if (data.CurrentPatient.PatientId.HasValue)
                    newItem.PatientId = data.CurrentPatient.PatientId.Value;
                var dialog = new VisitDialog(newItem);
                if (dialog.ShowDialog() == true)
                {
                    if (dialog.data.VisitDt > DateTime.Now)
                        MessageBox.Show("Visit date cannot be future date.", "Visit Error");
                    else
                    {
                        data.Visits.Remove(item);
                        if (checkArtType(dialog.data))
                        {
                            data.Visits.Add(dialog.data);
                            refreshVisits();
                            checkArtInitDateFromVisit(dialog.data);
                            SaveAfterVisitChange();
                        }
                        else
                        {
                            MessageBox.Show("You need to fill up the reason!", "ART Check");
                            data.Visits.Add(item);
                            refreshVisits();
                        }
                    }                    
                }
            }
        }
        private void refreshVisits()
        {
            // work around to fix datagrid date sorting bug
            var sortColumnDescription = dgVisits.SortColumnDescriptions.FirstOrDefault(col => col.ColumnName == "VisitDt");
            if (sortColumnDescription != null)
                dgVisits.SortColumnDescriptions.Remove(sortColumnDescription);

            dgVisits.SortColumnDescriptions.Add(new Syncfusion.UI.Xaml.Grid.SortColumnDescription() { ColumnName = "VisitDt", SortDirection = ListSortDirection.Ascending });

            dgVisits.View.Refresh();

            var allVisits = data.Visits.OrderBy(x => x.VisitDt);
            foreach(var v in allVisits)
            {
                data.CurrentPatient.CurrentArtLine = v.ArtLine;
                data.CurrentPatient.CurrentArtRegimen = v.ArtDrugCombined;

                if (v.ArtChangeType == GlobalVars.ART_SUB || v.ArtChangeType == GlobalVars.ART_SWITCH || v.ArtChangeType == GlobalVars.ART_RESTART_SUB || v.ArtChangeType == GlobalVars.ART_RESTART_SWITCH)
                {
                    data.CurrentPatient.LastChangedArtDt = v.VisitDt;
                    data.CurrentPatient.LastChangedType = v.ArtChangeType;
                    data.CurrentPatient.LastChangedReason = v.ArtReason;
                }
            }
        }
        #endregion

        #region ART Check Functions
        private void checkArtInitDateFromVisit(VisitModel v)
        {
            if (((!data.CurrentPatient.ArtStartDt.HasValue) || (data.CurrentPatient.ArtStartDt.HasValue && data.CurrentPatient.ArtStartDt > v.VisitDt)) 
                && !string.IsNullOrEmpty(v.ArtDrugCombined))
                data.CurrentPatient.ArtStartDt = v.VisitDt;
        }
        private void checkArtInitDateFromHistory(ArtHistoryModel h)
        {
            if ((!data.CurrentPatient.ArtStartDt.HasValue) || (data.CurrentPatient.ArtStartDt.HasValue && data.CurrentPatient.ArtStartDt > h.ArtStartDt))
                data.CurrentPatient.ArtStartDt = h.ArtStartDt;
        }
        private bool checkArtType(VisitModel v)
        {
            var prevART = "";            

            // Check whether it is first visit or not
            if (data.Visits.Any(x => x.VisitDt < v.VisitDt))
            {
                bool isLFU = false;

                var prevVisits = data.Visits.Where(x => x.VisitDt < v.VisitDt).OrderBy(x => x.VisitDt);
                var prevVisit = prevVisits.Last();
                if (prevVisit.NextVisitDt.AddDays(GlobalVars.LFU_COUNT) <= v.VisitDt)
                    isLFU = true;

                foreach(var visit in prevVisits)
                {
                    if (!string.IsNullOrEmpty(v.ArtDrugCombined))
                        prevART = visit.ArtDrugCombined;
                }

                if (!checkVisitOrder(prevVisit, v, prevART, isLFU))
                    return false;
            }
            // if it is first visit
            else
            {
                // Check for Transfer In
                if (data.CurrentPatient.EntryPoint == 13)
                    data.CurrentPatient.TransferInDt = v.VisitDt;

                if (!string.IsNullOrEmpty(v.ArtDrugCombined))
                    v.ArtChangeType = GlobalVars.ART_Tx;
                else
                    v.ArtChangeType = GlobalVars.ART_PRE;
            }

            // Newer Visit
            if (data.Visits.Any(x => x.VisitDt > v.VisitDt))
            {
                bool isLFU = false;

                var nextVisit = data.Visits.Where(x => x.VisitDt > v.VisitDt).OrderBy(x => x.VisitDt).First();
                if (v.NextVisitDt.AddDays(GlobalVars.LFU_COUNT) <= nextVisit.VisitDt)
                    isLFU = true;

                if (!string.IsNullOrEmpty(v.ArtDrugCombined) && v.ArtDrugCombined != prevART)
                    prevART = v.ArtDrugCombined;

                return checkVisitOrder(v, nextVisit, prevART, isLFU);
            }
            return true;
        }
        private bool checkVisitOrder(VisitModel first, VisitModel second, string prevART, bool isLFU)
        {
            // Same as previous visit
            if (first.ArtDrugCombined == second.ArtDrugCombined)
            {
                if (!string.IsNullOrEmpty(second.ArtDrugCombined))
                {
                    second.ArtChangeType = GlobalVars.ART_Tx;
                    second.ArtReason = 0;   // reset reason after same ART
                }                    
                else
                {
                    second.ArtChangeType = first.ArtChangeType;
                    second.ArtReason = first.ArtReason;
                }
            }
            // not the same as previous visit
            else
            {
                // sure STOP
                if (string.IsNullOrEmpty(second.ArtDrugCombined))
                {
                    second.ArtChangeType = GlobalVars.ART_STOP;

                    var dialog = new ArtReasonDialog(true);
                    if (dialog.ShowDialog() == true)
                    {
                        second.ArtReason = dialog.ArtChangeReason;
                        second.ArtOther = dialog.ArtOther;
                    }
                    else
                        return false;
                }
                // if previous is STOP
                else if (first.ArtChangeType == GlobalVars.ART_STOP)
                {
                    if (prevART == second.ArtDrugCombined)
                    {
                        second.ArtChangeType = GlobalVars.ART_RESTART;
                    }
                    else
                    {
                        var dialog = new ArtReasonDialog(false);
                        if (dialog.ShowDialog() == true)
                        {
                            second.ArtReason = dialog.ArtChangeReason;
                            second.ArtOther = dialog.ArtOther;
                            if (dialog.ArtChangeType == GlobalVars.ART_SUB)
                                second.ArtChangeType = GlobalVars.ART_RESTART_SUB;
                            else if (dialog.ArtChangeType == GlobalVars.ART_SWITCH)
                                second.ArtChangeType = GlobalVars.ART_RESTART_SWITCH;
                            else second.ArtChangeType = GlobalVars.ART_RESTART;
                        }
                        else
                            return false;

                    }
                }
                // if previous is PRE
                else if (first.ArtChangeType == GlobalVars.ART_PRE)
                {
                    second.ArtChangeType = GlobalVars.ART_Tx;
                }
                // Sub or Switch
                else
                {
                    var dialog = new ArtReasonDialog(false);
                    if (dialog.ShowDialog() == true)
                    {
                        second.ArtReason = dialog.ArtChangeReason;
                        second.ArtOther = dialog.ArtOther;
                        second.ArtChangeType = dialog.ArtChangeType;
                    }
                    else
                        return false;
                }
            }
            return true;
        }
        #endregion

        #region Hep C 
        private void cbOther_Unchecked(object sender, RoutedEventArgs e)
        {
            txtComo_Other.IsEnabled = false;
            txtComo_Other.Visibility = Visibility.Hidden;
        }
        private void cbOther_Checked(object sender, RoutedEventArgs e)
        {
            txtComo_Other.IsEnabled = true;
            txtComo_Other.Text = "";
            txtComo_Other.Visibility = Visibility.Visible;
        }
        private void comboPreRegi_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }

        private void txtHepCRegNo_TextChanged(object sender, TextChangedEventArgs e)
        {
            if ((new Regex(@"^\d{3,3}/[A-Za-z]{1,2}/\d{4,4}/\d{2,2}$")).IsMatch(txtTreatRegNo.Text))
                txtTreatRegNo.Foreground = new SolidColorBrush(Colors.Black);
            else
                txtTreatRegNo.Foreground = new SolidColorBrush(Colors.Red);
        }

        #endregion
    }
}
