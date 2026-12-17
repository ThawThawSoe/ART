using System;
using System.Collections.Generic;
using System.Globalization;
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
using OpenMRSLite.Models.Local;
using OpenMRSLite.DAL;
using OpenMRSLite.Helpers;
using System.Text.RegularExpressions;
using System.Diagnostics.Eventing.Reader;
using System.Net.NetworkInformation;


namespace OpenMRSLite.Dialogs
{
    /// <summary>
    /// Interaction logic for VisitDialog.xaml
    /// </summary>
    public partial class VisitDialog : Window
    {
        public VisitModel data { get; set; } = new VisitModel();
        public PatientModel CurrentPatient { get; private set; }
        private DateTime? visitDateInput;
        private DateTime? nextAppointmentDateInput;
        private bool showingCd4Warning;
        private List<VisitModel> whoStageHistory;

        private static bool HasArtDrugs(VisitModel visit)
        {
            return visit.ArtDrugCount > 0 ||
                new[] { visit.ArtDrugCombined, visit.ArtDrugName1, visit.ArtDrugName2,
                    visit.ArtDrugName3, visit.ArtDrugName4, visit.ArtDrugName5 }
                    .Any(name => !string.IsNullOrWhiteSpace(name));
        }

        private bool IsAdherenceRequired()
        {
            var visitDate = (dpVisitDt.SelectedDate ?? data.VisitDt).Date;
            return CurrentPatient?.ArtBefore == true ||
                (whoStageHistory != null && whoStageHistory.Any(
                    visit => visit.VisitDt.Date <= visitDate && HasArtDrugs(visit)));
        }

        private void UpdateAdherenceRequiredMark()
        {
            if (adherenceRequiredMark != null)
                adherenceRequiredMark.Text = IsAdherenceRequired() ? " *" : string.Empty;
        }

        private int GetMinimumWhoStage()
        {
            var visitDate = (dpVisitDt.SelectedDate ?? data.VisitDt).Date;
            return (whoStageHistory ?? new List<VisitModel>())
                .Where(v => v.VisitDt.Date <= visitDate && v.WHOStage >= 1 && v.WHOStage <= 4)
                .Select(v => v.WHOStage).DefaultIfEmpty(1).Max();
        }

        public DateTime? VisitDateInput
        {
            get => visitDateInput;
            set
            {
                visitDateInput = value;
                if (value.HasValue) data.VisitDt = value.Value;
            }
        }

        public DateTime? NextAppointmentDateInput
        {
            get => nextAppointmentDateInput;
            set
            {
                nextAppointmentDateInput = value;
                if (value.HasValue) data.NextVisitDt = value.Value;
            }
        }
        
        public VisitDialog() : this(new VisitModel(), true) { }

        public VisitDialog(VisitModel visit) : this(visit, false) { }

        public VisitDialog(VisitModel visit, bool isNewVisit)
        {
            //InitializeComponent();
            //InitForm();
            //this.data = visit;
            //DataContext = this.data;
            //InitData();
            this.data = visit ?? throw new ArgumentNullException(nameof(visit));
            visitDateInput = isNewVisit ? (DateTime?)null : visit.VisitDt;
            // A blank next visit (e.g. an imported visit with an outcome) is stored as the default date.
            nextAppointmentDateInput = isNewVisit || visit.NextVisitDt.Year <= 1900 ? (DateTime?)null : visit.NextVisitDt;
            InitializeComponent();
            InitForm();
            DataContext = this.data;
            InitData();
            UpdatePregnancyControls();
            if (!isNewVisit)
            {
                if (data.CPT) rbCptYes.IsChecked = true;
                else rbCptNo.IsChecked = true;
            }
            whoStageHistory = data.PatientId > 0
                ? LocalDb.Instance.db.Table<VisitModel>().Where(v => v.PatientId == data.PatientId)
                    .ToList().Where(v => v.Uuid != data.Uuid &&
                        (!data.VisitID.HasValue || v.VisitID != data.VisitID)).ToList()
                : new List<VisitModel>();
            UpdateAdherenceRequiredMark();


        }

        private void UpdatePregnancyControls()
        {
            bool enabled = CurrentPatient == null || CurrentPatient.Gender != 1;
            cbPregnancy.IsEnabled = enabled;
            dpEDD.IsEnabled = enabled;
            comboLabPregnancy.IsEnabled = enabled;
            UpdatePregnancyAgeWarning();
        }

        private void Pregnancy_CheckedChanged(object sender, RoutedEventArgs e)
        {
            UpdatePregnancyAgeWarning();
        }

        private void UpdatePregnancyAgeWarning()
        {
            if (txtPregnancyAgeWarning == null) return;
            bool showWarning = false;
            if (cbPregnancy.IsChecked == true && CurrentPatient != null)
            {
                var birthDate = CurrentPatient.DOB.Date;
                var today = DateTime.Today;
                int age = today.Year - birthDate.Year;
                if (birthDate > today.AddYears(-age)) age--;
                showWarning = age < 15 || age > 50;
            }
            txtPregnancyAgeWarning.Visibility = showWarning ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Cpt_Checked(object sender, RoutedEventArgs e)
        {
            data.CPT = sender == rbCptYes;
        }

        private void InitForm()
        {
            CurrentPatient = data.PatientId > 0
                ? LocalDb.Instance.db.Table<PatientModel>()
                    .FirstOrDefault(patient => patient.PatientId == data.PatientId)
                : null;
            Console.WriteLine("Patient Id " + data.PatientId);
            
            
                //if((CurrentPatient.EntryPoint == 12 || CurrentPatient.EntryPoint == 13) && (CurrentPatient.TransferInDt.HasValue))
                //{
                //  dpVisitDt.DisplayDateStart = CurrentPatient.TransferInDt.Value.Date;
                //}
               
            

            comboTbClassification.ItemsSource = GlobalVars.TbClassificationDict;
            comboLabTruenet.ItemsSource = GlobalVars.labTruenetDict;
            foreach (var screening in new[] { comboLabTBLam, comboLabSyphilis, comboLabPregnancy, comboLabCrAg })
                screening.ItemsSource = GlobalVars.labResultDefault;
            comboTbClassification.DisplayMemberPath = "Value";
            comboTbClassification.SelectedValuePath = "Key";

            comboTbDiagnosis.ItemsSource = GlobalVars.TbDiagnosisDict;
            comboTbDiagnosis.DisplayMemberPath = "Value";
            comboTbDiagnosis.SelectedValuePath = "Key";

            comboTbDrugSensitivity.ItemsSource = GlobalVars.TbDrugSensitivityDict;
            comboTbDrugSensitivity.DisplayMemberPath = "Value";
            comboTbDrugSensitivity.SelectedValuePath = "Key";

            comboTbRegimen.ItemsSource = GlobalVars.TbRegimenDict;
            comboTbRegimen.DisplayMemberPath = "Value";
            comboTbRegimen.SelectedValuePath = "Key";

            comboTbOutcome.ItemsSource = GlobalVars.TbOutcomeDict;
            comboTbOutcome.DisplayMemberPath = "Value";
            comboTbOutcome.SelectedValuePath = "Key";

            comboTptType.ItemsSource = GlobalVars.TptTypeDict;
            comboTptType.DisplayMemberPath = "Value";
            comboTptType.SelectedValuePath = "Key";

            comboTptOutcome.DisplayMemberPath = "Value";
            comboTptOutcome.SelectedValuePath = "Key";

            comboIptNo.ItemsSource = GlobalVars.IptNoDict;
            comboIptNo.DisplayMemberPath = "Value";
            comboIptNo.SelectedValuePath = "Key";

            var regions = GlobalVars.Townships;
            List<string> townships = new List<string>();
            foreach (var region in regions.Keys)
            {
                townships.AddRange(regions[region]);
            }
            townships = townships.OrderBy(x => x).ToList();
            comboTbTownship.ItemsSource = townships;
            dpVisitDt.DisplayDateEnd = DateTime.Now;

        }

        // Init According to data
        private void InitData()
        {
            switch (data.TBStatus)
            {
                case 1:
                    IptTab.IsEnabled = true;
                    break;
                case 2:
                    TbTxTab.IsEnabled = true;
                    break;
            }

            UpdateTreatmentSummaries();

            if (data.TbStopDt.HasValue)
            {
                MessageBox.Show("TB treatment is about to complete. Please check to fill up.", "TB Treatment");
                TbTxTab.IsSelected = true;
            }                

            if (data.IPTOutcomeDt.HasValue)
            {
                MessageBox.Show("TPT is about to complete. Please check to fill up.", "TPT");
                IptTab.IsSelected = true;
            }

            checkIptEligibility();
        }

        private void btnVisitDrug_Click(object sender, RoutedEventArgs e)
        {
            var selectedRegimen = (VisitModel)data.Clone();
            var dialog = new AdultRegimenDialog(selectedRegimen);
            if (dialog.ShowDialog() == true)
            {
                data.clearArt();
                data.ArtDrugCount = selectedRegimen.ArtDrugCount;
                data.ArtDrugCombined = selectedRegimen.ArtDrugCombined;
                data.ArtDosageCombined = selectedRegimen.ArtDosageCombined;
                data.ArtDrugName1 = selectedRegimen.ArtDrugName1;
                data.ArtDrugName2 = selectedRegimen.ArtDrugName2;
                data.ArtDrugName3 = selectedRegimen.ArtDrugName3;
                data.ArtDrugName4 = selectedRegimen.ArtDrugName4;
                data.ArtDrugName5 = selectedRegimen.ArtDrugName5;
                data.ArtDrugDose1 = selectedRegimen.ArtDrugDose1;
                data.ArtDrugDose2 = selectedRegimen.ArtDrugDose2;
                data.ArtDrugDose3 = selectedRegimen.ArtDrugDose3;
                data.ArtDrugDose4 = selectedRegimen.ArtDrugDose4;
                data.ArtDrugDose5 = selectedRegimen.ArtDrugDose5;
                data.ArtLine = selectedRegimen.ArtLine;
                UpdateTreatmentSummaries();
            }
        }

        private void btnOI_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OIDialog(data.OI, data.OiOther) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                data.OI = dialog.selectedOIs;
                data.OiOther = dialog.OiOther;
                UpdateTreatmentSummaries();
            }
        }

        private void btnSE_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ARTSideEffectsDialog(data.ARTSideEffects, data.ARTSideEffectsOther) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                data.ARTSideEffects = dialog.sideEffects;
                data.ARTSideEffectsOther = dialog.seOther;
                UpdateTreatmentSummaries();
            }
        }

        private void UpdateTreatmentSummaries()
        {
            UpdateAdherenceRequiredMark();
            var oiSummary = FormatTreatmentSelection(data.OI, GlobalVars.oiDcit);
            oiSummary = string.Join("; ", new[] { oiSummary, data.OiOther }
                .Where(value => !string.IsNullOrWhiteSpace(value)));
            txtOiSummary.Text = string.IsNullOrWhiteSpace(oiSummary)
                ? "No selection recorded"
                : oiSummary;

            var sideEffectNames = GlobalVars.sideEffectsDict.ToDictionary(
                effect => effect.Value, effect => effect.Key, StringComparer.InvariantCultureIgnoreCase);
            var sideEffects = FormatTreatmentSelection(data.ARTSideEffects, sideEffectNames);
            sideEffects = string.Join("; ", new[] { sideEffects, data.ARTSideEffectsOther }
                .Where(value => !string.IsNullOrWhiteSpace(value)));
            txtSideEffectsSummary.Text = string.IsNullOrWhiteSpace(sideEffects)
                ? "No selection recorded"
                : sideEffects;

            txtArtRegimenSummary.Text = string.IsNullOrWhiteSpace(data.ArtDrugCombined)
                ? (data.ArtLine == 4 ? "Stopped ART" : data.ArtLine == 5 ? "Pre ART" : "No selection recorded")
                : string.Join(" ", new[] { data.ArtDrugCombined, data.ArtDosageCombined }
                    .Where(value => !string.IsNullOrWhiteSpace(value)));
        }

        private static string FormatTreatmentSelection(string selection, IDictionary<string, string> names)
        {
            return string.Join(", ", (selection ?? string.Empty)
                .Split(new[] { ',', '|' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(value => value.Trim())
                .Where(value => value.Length > 0)
                .Select(value => names.TryGetValue(value, out var name) ? name : value));
        }

        private void dpVisitDt_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dpVisitDt.SelectedDate != null && dpIptStartDt != null && dpTbStartDate != null)
            {
                if (dpVisitDt.SelectedDate.Value > DateTime.Now)
                    dpVisitDt.SelectedDate = DateTime.Now;

                var vDate = dpVisitDt.SelectedDate.Value;
                dpIptStartDt.DisplayDateEnd = vDate;
                dpTbStartDate.DisplayDateEnd = vDate;
            }
            UpdateAdherenceRequiredMark();
        }

        private void dpIptStartDt_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dpIptStartDt.SelectedDate != null && dpIptStartDt.SelectedDate.Value > data.VisitDt)
                dpIptStartDt.SelectedDate = data.VisitDt;
        } 

        private void dpTbStartDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dpTbStartDate.SelectedDate != null && dpTbStartDate.SelectedDate.Value > data.VisitDt)
                dpTbStartDate.SelectedDate = data.VisitDt;
        }

        #region TB & IPT
        private void comboTBAssessment_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded)
                return;

            if (comboTBAssessment.SelectedValue != null)
            {
                var tbType = int.Parse(comboTBAssessment.SelectedValue.ToString());
                ClearTptAssessment();
                if (tbType == GlobalVars.TB_TB)
                {
                    TbTxTab.IsEnabled = true;
                    TbTxTab.IsSelected = true;
                    IptTab.IsEnabled = false;
                    data.clearIPT(data);
                    data.TBStatus = GlobalVars.TB_TB;
                    comboTbContact.SelectedValue = null;
                    comboIptBefore.SelectedValue = null;
                    comboLiverDiease.SelectedValue = null;
                    comboIptDecision.SelectedValue = null;
                    comboIptNo.SelectedValue = null;
                    comboTptOutcome.SelectedValue = null;
                    dpIptOutcomeDt.SelectedDate = null;
                    data.IPTEligible = false;
                    lblIptEligible.Content = "";
                }                    
                else if (tbType == GlobalVars.TB_NoTB)
                {
                    IptTab.IsEnabled = true;
                    IptTab.IsSelected = true;
                    TbTxTab.IsEnabled = false;
                    data.clearTBTx(data);
                    data.TBStatus = GlobalVars.TB_NoTB;
                    comboTbClassification.SelectedValue = null;
                    comboTbDiagnosis.SelectedValue = null;
                    comboTbDrugSensitivity.SelectedValue = null;
                    comboTbRegimen.SelectedValue = null;
                    dpTbStartDate.SelectedDate = null;
                    cbMdrTb.IsChecked = null;
                    comboTbTownship.SelectedValue = null;
                    txtTbClinic.Text = "";
                    txtTbNumber.Text = "";
                    comboTbOutcome.SelectedValue = null;
                    dpTbOutcomeDate.SelectedDate = null;
                }
                else
                {
                    data.clearIPT(data);
                    data.clearTBTx(data);
                    data.TBStatus = tbType;
                    IptTab.IsEnabled = false;
                    TbTxTab.IsEnabled = false;

                }                   
            }
        }

        private void ClearTptAssessment()
        {
            data.IPT = false;
            data.ReferTB = null;
            data.IPTChildTBContact = null;
            data.IPT2Years = null;
            data.IPTLiverDisease = null;
            data.IPTEligible = false;
            data.IPTDecision = null;
            data.IPTReason = 0;
            data.TptType = 0;
            data.IPTStartDt = null;
            data.IPTOutcome = 0;
            data.IPTOutcomeDt = null;

            cbReferTB.IsChecked = false;
            foreach (var combo in new[] { comboTbContact, comboIptBefore, comboLiverDiease,
                comboIptDecision, comboIptNo, comboTptType, comboTptOutcome })
                combo.SelectedIndex = -1;
            dpIptStartDt.SelectedDate = null;
            dpIptOutcomeDt.SelectedDate = null;
            comboTbContact.IsEnabled = true;
            comboIptBefore.IsEnabled = true;
            comboLiverDiease.IsEnabled = true;
            comboIptDecision.IsEnabled = false;
            comboIptNo.IsEnabled = false;
            comboTptType.IsEnabled = false;
            comboTptOutcome.IsEnabled = false;
            dpIptStartDt.IsEnabled = false;
            dpIptOutcomeDt.IsEnabled = false;
            lblIptEligible.Content = string.Empty;
        }
        
        private void cbNoTbSymptoms_Checked(object sender, RoutedEventArgs e)
        {
            cbWtLoss.IsChecked = false;
            cbNtSweat.IsChecked = false;
            cbFever.IsChecked = false;
            cbCough.IsChecked = false;
        }

        private void cbTbSym_Checked(object sender, RoutedEventArgs e)
        {
            cbNoTbSymptoms.IsChecked = false;
            checkIptEligibility();
        }

        private void comboIptBefore_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (comboIptBefore.SelectedValue != null)
                data.IPT2Years = Boolean.Parse(comboIptBefore.SelectedValue.ToString());
            checkIptEligibility();
        }

        private void comboLiverDiease_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (comboLiverDiease.SelectedValue != null)
                data.IPTLiverDisease = Boolean.Parse(comboLiverDiease.SelectedValue.ToString());
            checkIptEligibility();
        }

        private void comboIptDecision_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            //if (data.IPTDecision.HasValue) comboIptDecision.SelectedValue = data.IPTDecision;
            if (comboIptDecision.SelectedValue != null)
            {
                data.IPTDecision = Boolean.Parse(comboIptDecision.SelectedValue.ToString());
                if (data.IPTDecision.Value == true)
                {
                    comboTptType.IsEnabled = true;
                    comboIptNo.IsEnabled = false;
                }
                else
                {
                    comboTptType.IsEnabled = false;
                    comboIptNo.IsEnabled = true;
                    //data.IPT = false;
                    //data.IPTOutcome = 0;
                    //data.IPTOutcomeDt = null;
                }
            }
            else
            {
                comboTptType.IsEnabled = false;
                comboIptNo.IsEnabled = false;
                //data.IPT = false;
                //data.IPTOutcome = 0;
                //data.IPTOutcomeDt = null;
            }
            checkIptEligibility();
        }

        private void comboTptType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (data.TptType != null) comboTptType.SelectedValue = data.TptType;

            if (comboTptType.SelectedValue != null)
            {
                dpIptStartDt.IsEnabled = true;
                comboTptOutcome.IsEnabled = true;
                dpIptOutcomeDt.IsEnabled = true;

                var tptType = Int32.Parse(comboTptType.SelectedValue.ToString());
                if (tptType == 1) comboTptOutcome.ItemsSource = GlobalVars.IptOutcomeDict;
                else if(tptType == 2) comboTptOutcome.ItemsSource = GlobalVars.ThreeHpOutcomeDict;
            }          
        }

        private void checkIptEligibility()
        {
            if (data.IPT2Years.HasValue && data.IPTLiverDisease.HasValue && !data.IPT2Years.Value && !data.IPTLiverDisease.Value)
            {
               data.IPTEligible = true;
               lblIptEligible.Content = "TPT is eligible";
                lblIptEligible.Foreground = Brushes.Blue;

                comboIptDecision.IsEnabled = true;           
            }
            else
            {
                data.IPTEligible = false;
                lblIptEligible.Content = "TPT is not eligible";
                lblIptEligible.Foreground = Brushes.Red;

                comboIptDecision.IsEnabled = false;
                comboIptDecision.SelectedValue = null;

                comboIptNo.IsEnabled = false;
                comboIptNo.SelectedValue = null;

                comboTptType.IsEnabled = false;
                comboTptType.SelectedValue = null;

                dpIptStartDt.IsEnabled = false;
                dpIptStartDt.SelectedDate = null;

                comboTptOutcome.IsEnabled = false;
                comboTptOutcome.SelectedValue = null;

                dpIptOutcomeDt.IsEnabled = false;
                dpIptOutcomeDt.SelectedDate = null;
            }
        }

        private void cbReferTB_Checked(object sender, RoutedEventArgs e)
        {            
            comboTbContact.IsEnabled = false;
            comboIptBefore.IsEnabled = false;
            comboLiverDiease.IsEnabled = false;

            comboTbContact.SelectedValue = null;
            comboIptBefore.SelectedValue = null;
            comboLiverDiease.SelectedValue = null;

            data.IPTEligible = false;
            lblIptEligible.Content = "";

            comboIptDecision.IsEnabled = false;
            comboIptDecision.SelectedValue = null;

            comboTptOutcome.IsEnabled = false;
            comboTptOutcome.SelectedValue = null;

            comboIptNo.IsEnabled = false;
            comboIptNo.SelectedValue = null;

            dpIptStartDt.IsEnabled = false;
            dpIptStartDt.SelectedDate = null;

            dpIptOutcomeDt.IsEnabled = false;
            dpIptOutcomeDt.SelectedDate = null;

            comboTptType.IsEnabled = false;
            comboTptType.SelectedValue = null;
        }

        private void cbReferTB_Unchecked(object sender, RoutedEventArgs e)
        {
            comboTbContact.IsEnabled = true;
            comboIptBefore.IsEnabled = true;
            comboLiverDiease.IsEnabled = true;           

            data.IPTEligible = false;
            lblIptEligible.Content = "";

            comboIptDecision.IsEnabled = false;
            comboIptDecision.SelectedValue = null;

            comboTptType.IsEnabled = false;
            comboTptType.SelectedValue = null;

            comboTptOutcome.IsEnabled = false;
            comboTptOutcome.SelectedValue = null;

            comboIptNo.IsEnabled = false;
            comboIptNo.SelectedValue = null;

            dpIptStartDt.IsEnabled = false;
            dpIptStartDt.SelectedDate = null;

            dpIptOutcomeDt.IsEnabled = false;
            dpIptOutcomeDt.SelectedDate = null;
        }
        #endregion
        
        private void vlResult_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Preserve a saved result while the dialog's bindings initialize.
            if (vlResult.IsLoaded && vlResult.SelectedValue?.ToString() == "2")
                ClearVlResult();
        }

        private void Detected_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // Selecting the same item again does not raise SelectionChanged.
            if (sender is ComboBoxItem item && item.IsSelected)
                ClearVlResult();
        }

       



        private void ClearVlResult()
        {
            txtVlResult.Clear();
            txtVlResult.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        }

        #region Text Input Validation
        private void txtCd4Result_TextChanged(object sender, TextChangedEventArgs e)
        {
            PreviewTextInput_NumberOnly(sender, e);
            var textBox = (TextBox)sender;
            if (showingCd4Warning || e.Handled || !textBox.IsLoaded || !textBox.IsKeyboardFocusWithin)
                return;
            if (decimal.TryParse(textBox.Text, NumberStyles.None, CultureInfo.InvariantCulture, out var cd4) && cd4 > 1600)
            {
                showingCd4Warning = true;
                try
                {
                    MessageBox.Show(this,
                        "CD4 count is unusually high. Please verify the result before saving.",
                        "CD4 Verification", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                finally { showingCd4Warning = false; }
            }
        }

        private void PreviewTextInput_NumberOnly(object sender, TextChangedEventArgs e)
        {
            var textBox = sender as TextBox;
            if (textBox.Text != "") {
                if(e.Changes.Count > 0)
                {
                    e.Handled = Regex.IsMatch(textBox.Text, "[^0-9]+");
                    if(e.Handled == true) textBox.Text = null;
                }
            }
            else textBox.Text = null;
        }

        private void PreviewTextInput_DecimalOnly(object sender, TextChangedEventArgs e)
        {
            var textBox = sender as TextBox;
            if (textBox.Text != "")
            {
                if (e.Changes.Count > 0)
                {
                    e.Handled = Regex.IsMatch(textBox.Text, "[^0-9.]+");
                    if (e.Handled == true) textBox.Text = null;
                }
            }
            else textBox.Text = null;
        }

        private void txtNAPRTRegNo_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            var textBox = sender as TextBox;
            e.Handled = Regex.IsMatch(e.Text, "[^A-Z0-9/]+");
        }
        #endregion

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            btnOK.Focus();
            if (!ValidateRequiredVisitFields())
                return;

            // CurrentPatient = data.PatientId > 0
            //     ? LocalDb.Instance.db.Table<PatientModel>()
            //       .FirstOrDefault(patient => patient.PatientId == data.PatientId)
            //    : null;

            
                var visitList = LocalDb.Instance.db.Table<VisitModel>()
                            .Where(v => v.PatientId == data.PatientId)
                            .OrderByDescending(v => v.VisitDt)
                            .ToList();             

                if (visitList.Count == 0 && CurrentPatient != null && (CurrentPatient.EntryPoint == 12 || CurrentPatient.EntryPoint == 13) && 
                   (dpVisitDt.SelectedDate.HasValue && CurrentPatient?.TransferInDt != null) )
                {

                    if(dpVisitDt.SelectedDate.Value.Date != CurrentPatient.TransferInDt.Value.Date)
                    {
                        MessageBox.Show("Visit date must be the same as the transfer-in date.");
                        return;
                    }


                }
            Console.WriteLine("Please Select ART Regimen "+ data.ArtLine);
            if (data.ArtLine == 0)
            {
                MessageBox.Show("Please Select ART Regimen");
                return;

            }


            if (data.IPTDecision.HasValue)
            {
                data.IPT = data.IPTDecision.Value;
            }
            btnOK.Focus();
            UpdateVisitAuditFields();
            DialogResult = true;
        }

        private void UpdateVisitAuditFields()
        {
            if (data.VisitID.GetValueOrDefault() <= 0) return;
            data.changed_by = GlobalConst.currentUser?.UserId ?? GlobalVars.UserID;
            data.date_changed = DateTime.Now;
        }

        private bool ValidateRequiredVisitFields()
        {
            var error = GetRequiredVisitFieldError();
            if (!error.HasValue)
                return true;

            MessageBox.Show(this, error.Value.Value, "Visit Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);

            var field = error.Value.Key;
            for (DependencyObject parent = field; parent != null;
                parent = LogicalTreeHelper.GetParent(parent))
            {
                if (parent is TabItem tab)
                    tab.IsSelected = true;
            }
            UpdateLayout();
            field.BringIntoView();
            field.Focus();
            if (field is TextBox textBox)
                textBox.SelectAll();
            return false;
        }

        private KeyValuePair<Control, string>? GetRequiredVisitFieldError()
        {
            if (!dpVisitDt.SelectedDate.HasValue)
                return new KeyValuePair<Control, string>(dpVisitDt, "Visit Date is required.");
            if (!dpNextApptDt.SelectedDate.HasValue)
                return new KeyValuePair<Control, string>(dpNextApptDt, "Next Appointment Date is required.");
            if (dpVisitDt.SelectedDate.Value.Date >= dpNextApptDt.SelectedDate.Value.Date)
                return new KeyValuePair<Control, string>(dpNextApptDt,
                    "Visit Date must be earlier than Next Appointment Date.");
            if (string.IsNullOrWhiteSpace(txtWeight.Text))
                return new KeyValuePair<Control, string>(txtWeight, "Weight (kg) is required.");
            if (!decimal.TryParse(txtWeight.Text.Trim(), NumberStyles.AllowDecimalPoint,
                CultureInfo.CurrentCulture, out var weight) || weight <= 0)
                return new KeyValuePair<Control, string>(txtWeight, "Weight (kg) must be a number greater than 0.");
            if (comboWHOStage.SelectedItem == null ||
                !int.TryParse(Convert.ToString(comboWHOStage.SelectedValue), out var whoStage) || whoStage <= 0)
                return new KeyValuePair<Control, string>(comboWHOStage, "WHO Stage is required.");
            if (whoStage < GetMinimumWhoStage())
                return new KeyValuePair<Control, string>(comboWHOStage,
                    "WHO Stage cannot be lower than the stage recorded in an earlier visit.");
            if (comboTBAssessment.SelectedItem == null ||
                !int.TryParse(Convert.ToString(comboTBAssessment.SelectedValue), out var tbAssessment) || tbAssessment <= 0)
                return new KeyValuePair<Control, string>(comboTBAssessment, "TB Assessment is required.");
            if (IsAdherenceRequired() && (comboAdherence.SelectedItem == null ||
                !int.TryParse(Convert.ToString(comboAdherence.SelectedValue), out var adherence) || adherence <= 0))
                return new KeyValuePair<Control, string>(comboAdherence, "Adherence is required.");

            if (rbCptYes.IsChecked != true && rbCptNo.IsChecked != true)
                return new KeyValuePair<Control, string>(rbCptYes, "CPT is required. Please select Yes or No.");

            if (IptTab.IsEnabled && cbReferTB.IsChecked != true)
            {
                if (comboIptBefore.IsEnabled &&
                    (comboIptBefore.SelectedItem == null ||
                     !bool.TryParse(Convert.ToString(comboIptBefore.SelectedValue), out _)))
                    return new KeyValuePair<Control, string>(comboIptBefore,
                        "Please answer 'Have you received TPT?'.");

                if (comboLiverDiease.IsEnabled &&
                    (comboLiverDiease.SelectedItem == null ||
                     !bool.TryParse(Convert.ToString(comboLiverDiease.SelectedValue), out _)))
                    return new KeyValuePair<Control, string>(comboLiverDiease,
                        "Please answer the chronic liver disease, active hepatitis or alcohol use question.");

                if (comboIptDecision.IsEnabled)
                {
                    if (comboIptDecision.SelectedItem == null ||
                        !bool.TryParse(Convert.ToString(comboIptDecision.SelectedValue), out var tptDecision))
                        return new KeyValuePair<Control, string>(comboIptDecision, "TPT Decision is required.");

                    if (tptDecision)
                    {
                        if (comboTptType.SelectedItem == null ||
                            !int.TryParse(Convert.ToString(comboTptType.SelectedValue), out var tptType) || tptType <= 0)
                            return new KeyValuePair<Control, string>(comboTptType,
                                "TPT Type is required when TPT Decision is Yes.");
                        if (!dpIptStartDt.SelectedDate.HasValue)
                            return new KeyValuePair<Control, string>(dpIptStartDt,
                                "TPT Start Date is required when TPT Decision is Yes.");
                    }
                }
            }

            if (dpIptStartDt.SelectedDate.HasValue && dpIptOutcomeDt.SelectedDate.HasValue &&
                dpIptStartDt.SelectedDate.Value.Date >= dpIptOutcomeDt.SelectedDate.Value.Date)
                return new KeyValuePair<Control, string>(dpIptOutcomeDt,
                    "TPT Start Date must be earlier than TPT Outcome Date (End Date).");

            //if ((vlResult.SelectedItem != null || !string.IsNullOrWhiteSpace(txtVlResult.Text)) &&
            //    (!data.VLReason.HasValue || data.VLReason.Value <= 0))
            //    return new KeyValuePair<Control, string>(btnVL,
            //        "Please select a Reason for Test in the viral-load form.");

            return null;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void btnVL_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new VLDialog(data);
            if (dialog.ShowDialog() == true)
            {
                /*if (data.ArtDrugCombined.Length > 0)
                    btnVisitDrug.Content = string.Concat(data.ArtDrugCombined, " ", data.ArtDosageCombined);
                else
                    btnVisitDrug.Content = "Select ART Drug";*/
            }
        }
    }
}
