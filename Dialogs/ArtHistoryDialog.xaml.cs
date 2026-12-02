using OpenMRSLite.Helpers;
using OpenMRSLite.Models.Local;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Xml.Linq;
using System.Windows;
using System.Windows.Controls;

namespace OpenMRSLite.Dialogs
{
    public partial class ArtHistoryDialog : Window
    {
        public ArtHistoryModel data = new ArtHistoryModel();
        private readonly List<CheckBox> drugChecks = new List<CheckBox>();
        private bool loading = true;
        private bool updatingType;

        public ArtHistoryDialog() : this(new ArtHistoryModel()) { }

        public ArtHistoryDialog(ArtHistoryModel history)
        {
            data = history ?? throw new ArgumentNullException(nameof(history));
            InitializeComponent();
            DataContext = data;
            InitForm();
            loading = false;
            ApplyHistoryRegimenType();
        }

        private CheckBox[] RegimenChecks()
        {
            return new[] { cbHistoryFirstLine, cbHistorySecondLine, cbHistoryThirdLine, cbHistoryUnknown };
        }

        private void InitForm()
        {
            ARTRegimenHelper.loadRegimenPropertiesFile();
            var saved = new HashSet<string>(SplitDrugs(data.ArtDrug), StringComparer.OrdinalIgnoreCase);
            var properties = XDocument.Load(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "ArtHistoryRegimenProperties.xml"));
            var groups = Enumerable.Range(1, 3)
                .Select(column => properties.Root.Elements("group")
                    .Where(group => (int)group.Attribute("column") == column)
                    .SelectMany(group => group.Elements("drug"))
                    .Select(drug => ((string)drug.Attribute("id") ?? string.Empty).Trim())
                    .Where(drug => drug.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase).ToArray())
                .ToArray();
            var panels = new[] { spHistoryColumn1, spHistoryColumn2, spHistoryColumn3 };
            for (int column = 0; column < groups.Length; column++)
                foreach (var drug in groups[column])
                    AddDrugCheck(panels[column], drug, saved.Contains(drug));

            var primary = new HashSet<string>(groups.SelectMany(group => group), StringComparer.OrdinalIgnoreCase);
            foreach (var drug in ARTRegimenHelper.RegimenDrugs.Select(item => item.Id)
                .Concat(saved).Where(drug => !primary.Contains(drug) && drug != "Unknown")
                .Distinct(StringComparer.OrdinalIgnoreCase))
                comboHistoryOther.Items.Add(drug);

            foreach (var drug in saved.Where(drug => !primary.Contains(drug) && drug != "Unknown"))
                AddDrugCheck(spHistoryColumn4, drug, true);

            var selected = RegimenChecks().FirstOrDefault(check => Convert.ToInt32(check.Tag) == data.ArtLine);
            if (data.ArtLine != 0 || data.ArtDrug == "Unknown" || data.ArtHistoryId.HasValue)
                if (selected != null) selected.IsChecked = true;
            RefreshRegimenSummary();
        }

        private static IEnumerable<string> SplitDrugs(string regimen)
        {
            return (regimen ?? string.Empty).Replace("LPV/r", "LPV_r")
                .Replace("ATV/r", "ATV_r").Replace("DRV/r", "DRV_r")
                .Split(new[] { '+', '/' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(drug => drug.Replace("LPV_r", "LPV/r").Replace("ATV_r", "ATV/r")
                    .Replace("DRV_r", "DRV/r").Trim())
                .Where(drug => drug.Length > 0);
        }

        private void AddDrugCheck(StackPanel panel, string drug, bool selected)
        {
            var check = new CheckBox {
                Content = drug, Tag = drug, IsChecked = selected,
                FontSize = 14, Margin = new Thickness(4, 7, 4, 7),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            check.Checked += HistoryDrug_Changed;
            check.Unchecked += HistoryDrug_Changed;
            drugChecks.Add(check);
            panel.Children.Add(check);
        }

        private void HistoryOther_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (comboHistoryOther.SelectedItem == null) return;
            var drug = comboHistoryOther.SelectedItem.ToString();
            var existing = drugChecks.FirstOrDefault(check => (string)check.Tag == drug);
            if (existing == null) AddDrugCheck(spHistoryColumn4, drug, true);
            else existing.IsChecked = true;
            comboHistoryOther.SelectedIndex = -1;
            RefreshRegimenSummary();
        }

        private void HistoryDrug_Changed(object sender, RoutedEventArgs e)
        {
            if (!loading) RefreshRegimenSummary();
        }

        private void HistoryRegimen_Checked(object sender, RoutedEventArgs e)
        {
            if (loading || updatingType) return;
            updatingType = true;
            foreach (var check in RegimenChecks())
                if (check != sender) check.IsChecked = false;
            updatingType = false;
            ApplyHistoryRegimenType();
        }

        private void HistoryRegimen_Unchecked(object sender, RoutedEventArgs e)
        {
            if (!loading && !updatingType) ApplyHistoryRegimenType();
        }

        private void ApplyHistoryRegimenType()
        {
            bool unknown = cbHistoryUnknown.IsChecked == true;
            if (unknown)
                foreach (var check in drugChecks) check.IsChecked = false;
            historyDrugsGrid.IsEnabled = !unknown;
            historyDrugsGrid.Opacity = unknown ? 0.45 : 1;
            txtUnknownNote.Visibility = unknown ? Visibility.Visible : Visibility.Collapsed;
            RefreshRegimenSummary();
        }

        private void RefreshRegimenSummary()
        {
            var drugs = drugChecks.Where(check => check.IsChecked == true).Select(check => (string)check.Tag);
            txtHistoryRegimen.Text = cbHistoryUnknown.IsChecked == true ? "Unknown"
                : drugs.Any() ? string.Join("+", drugs) : "No drugs selected.";
        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            btnOK.Focus();
            var type = RegimenChecks().FirstOrDefault(check => check.IsChecked == true);
            if (type == null)
            {
                MessageBox.Show(this, "Type of Regimen is required.", "ART History",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                cbHistoryFirstLine.Focus();
                return;
            }
            var selected = drugChecks.Where(check => check.IsChecked == true).Select(check => (string)check.Tag).ToList();
            if (type != cbHistoryUnknown && selected.Count == 0)
            {
                MessageBox.Show(this, "Please select at least one drug, or choose Unknown.", "ART History",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                drugChecks.First().Focus();
                return;
            }
            data.ArtLine = Convert.ToInt32(type.Tag);
            data.ArtDrug = type == cbHistoryUnknown ? "Unknown" : string.Join("+", selected);
            data.ArtDosage = string.Empty;
            DialogResult = true;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
