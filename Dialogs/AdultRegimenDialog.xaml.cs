using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using OpenMRSLite.Helpers;
using OpenMRSLite.Models.Local;

namespace OpenMRSLite.Dialogs
{
    /// <summary>
    /// Interaction logic for AdultRegimenDialog.xaml
    /// </summary>
    public partial class AdultRegimenDialog : Window
    {
        #region Variables
        public VisitModel visit { get; set; }
        public int ArtLine { get; set; }
        
        /*private Dictionary<string, Int32> drugsDict = new Dictionary<string, Int32>
        {

            { "TDF", 1 << 10 },
            { "3TC", 1 },
            { "EFV (400mg)", 1 << 7 },
            { "DTG", 1 << 4 },

            { "ABC", 1 << 2 },
            { "TAF", 1 << 17 },
            { "EFV (600mg)", 1 << 7 },
            { "AZT", 1 << 3 },

            { "LPV/r", 1 << 15 },
            { "ATV/r", 1 << 14 },
            { "DRV/r (600mg)", 1 << 13 },
            { "RTV", 1 << 12 },

            { "d4T", 1 << 5 },
            { "ddi", 1 << 6 },
            { "DRV/r (800mg)", 1 << 13 },
            { "NVP", 1 << 9 },

            { "ETR", 1 << 16 }, // new
            { "ETV", 1 << 16 }, // new
            { "FTC", 1 << 8 },
            { "RAL", 1 << 11 }            
        };

        private Dictionary<string, string> dosageDict = new Dictionary<string, string>
        {
            { "3TC", "300" },
            { "ABC", "600" },
            { "ATV/r", "300/50" },
            { "AZT", "300" },
            { "d4T", "300" },
            { "ddi", "300" },
            { "DRV/r (600mg)", "600/50" },
            { "DRV/r (800mg)", "800/50" },
            { "DTG", "50" },
            { "EFV (400mg)", "400" },
            { "EFV (600mg)", "600" },
            { "ETR", "300" },
            { "ETV", "200" },
            { "FTC", "200" },
            { "LPV/r", "400/50" },
            { "NVP", "200" },
            { "RAL", "400" },
            { "TDF", "300" },
            { "TAF", "25" },
            { "RTV", "100" }            
        };*/
        #endregion
        private AdultRegimenDialog()
        {
            InitializeComponent();
            loadDrugColumns();
        }

        public AdultRegimenDialog(VisitModel v) : this()
        {
            // Remember what was saved before clearArt() wipes it, so it can be shown again.
            var savedDrugs = v.ArtDrugCombined;
            var savedDoses = v.ArtDosageCombined;
            var savedLine = v.ArtLine;
            bool hasSavedDrugs = !string.IsNullOrWhiteSpace(savedDrugs) || v.ArtDrugCount > 0;

            v.clearArt();
            this.visit = v;
            DataContext = this.visit;

            RestoreSavedDrugs(savedDrugs, savedDoses);
            cbPreArt.Visibility = hasSavedDrugs ? Visibility.Collapsed : Visibility.Visible;
           

            if (!hasSavedDrugs && savedLine == Convert.ToInt32(cbStoppedArt.Tag))
                cbStoppedArt.IsChecked = true;
            else if (!hasSavedDrugs && savedLine == Convert.ToInt32(cbPreArt.Tag))
                cbPreArt.IsChecked = true;
            else if (savedLine >= 1 && savedLine <= 3)
                RegimenTypeChecks().First(cb => (string)cb.Tag == savedLine.ToString()).IsChecked = true;
        }

        #region Restore saved selection
        /// <summary>
        /// Re-selects the strengths of a saved regimen, e.g. drugs "TDF/3TC+LPV/r" with
        /// doses "300/300+200/50": '+' separates tablets, '/' separates drugs in a tablet.
        /// </summary>
        private void RestoreSavedDrugs(string drugCombined, string doseCombined)
        {
            if (string.IsNullOrWhiteSpace(drugCombined)) return;

            var tablets = drugCombined.Split('+');
            // The unit is written once at the end ("300+300+400 mg"); drop it before matching strengths.
            var doses = (doseCombined ?? "").Trim();
            if (doses.EndsWith("mg", StringComparison.OrdinalIgnoreCase))
                doses = doses.Substring(0, doses.Length - 2).TrimEnd();
            var tabletDoses = doses.Split('+');
            for (int t = 0; t < tablets.Length; t++)
            {
                var remainingDose = t < tabletDoses.Length ? tabletDoses[t].Trim() : "";
                foreach (var drug in SplitTabletDrugs(tablets[t]))
                {
                    var item = FindSavedStrength(drug, ref remainingDose);
                    var combo = item == null ? null : ItemsControl.ItemsControlFromItemContainer(item) as ComboBox;
                    if (combo != null) combo.SelectedItem = item;
                }
            }
        }

        // "TDF/3TC/EFV" -> TDF, 3TC, EFV; keeps boosted drugs such as "LPV/r" whole.
        private static IEnumerable<string> SplitTabletDrugs(string tablet)
        {
            return tablet.Replace("LPV/r", "LPV_r").Replace("ATV/r", "ATV_r").Replace("DRV/r", "DRV_r")
                         .Split('/')
                         .Select(d => d.Replace("LPV_r", "LPV/r").Replace("ATV_r", "ATV/r").Replace("DRV_r", "DRV/r").Trim())
                         .Where(d => d.Length > 0);
        }

        /// <summary>
        /// Finds the dropdown item for <paramref name="drug"/> whose strength starts the
        /// remaining tablet dose (e.g. "200/50/300" -> LPV/r 200/50), and consumes it.
        /// </summary>
        private ComboBoxItem FindSavedStrength(string drug, ref string remainingDose)
        {
            var items = AllDrugCombos()
                .Where(c => c.SelectedIndex < 0) // only free dropdowns (a group may already hold another drug)
                .SelectMany(c => c.Items.OfType<ComboBoxItem>())
                .Where(i => i.Tag is DrugStrength && ((DrugStrength)i.Tag).Drug.Equals(drug, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (items.Count == 0) return null;

            var dose = remainingDose;
            var match = items
                .Where(i =>
                {
                    var d = ((DrugStrength)i.Tag).Dose;
                    return d.Length > 0 && (dose == d || dose.StartsWith(d + "/", StringComparison.Ordinal));
                })
                .OrderByDescending(i => ((DrugStrength)i.Tag).Dose.Length)
                .FirstOrDefault();

            if (match != null)
            {
                var used = ((DrugStrength)match.Tag).Dose.Length;
                remainingDose = remainingDose.Length > used ? remainingDose.Substring(used + 1) : "";
                return match;
            }

            // No dose was saved: only safe to pick when the drug has a single strength.
            return remainingDose.Length == 0 && items.Count == 1 ? items[0] : null;
        }
        #endregion

        #region Type of regimen
        private bool updatingRegimenType;

        private CheckBox[] RegimenTypeChecks()
        {
            return new[] { cbFirstLine, cbSecondLine, cbThirdLine, cbStoppedArt, cbPreArt };
        }

        private void RegimenType_Checked(object sender, RoutedEventArgs e)
        {
            if (updatingRegimenType) return;

            // Only one regimen type may be ticked at a time.
            updatingRegimenType = true;
            foreach (var other in RegimenTypeChecks())
            {
                if (other != sender) other.IsChecked = false;
            }
            updatingRegimenType = false;

            ApplyRegimenType();
        }

        private void RegimenType_Unchecked(object sender, RoutedEventArgs e)
        {
            if (updatingRegimenType) return;
            ApplyRegimenType();
        }

        /// <summary>
        /// Writes the ticked line to visit.ArtLine: 1-3 = 1st-3rd line,
        /// 4 = Stopped ART, 5 = Pre ART, 0 = nothing ticked,
        /// and, for Stopped ART or Pre ART, clears and locks the drug section.
        /// </summary>
        private void ApplyRegimenType()
        {
            var ticked = RegimenTypeChecks().FirstOrDefault(cb => cb.IsChecked == true);
            bool stopped = ticked == cbStoppedArt;
            bool preArt = ticked == cbPreArt;
            bool noDrugs = stopped || preArt;

            if (visit != null)
            {
                visit.ArtLine = ticked == null ? 0 : Convert.ToInt32(ticked.Tag);
            }

            if (noDrugs)
            {
                foreach (var combo in AllDrugCombos().ToList()) combo.SelectedIndex = -1;
            }

            svDrugs.IsEnabled = !noDrugs;
            svDrugs.Opacity = noDrugs ? 0.45 : 1.0;
            spSelectedArt.Opacity = noDrugs ? 0.45 : 1.0;
            txtStoppedNote.Text = preArt
                ? "Pre ART is selected, so no drugs can be selected."
                : "ART is stopped, so no drugs can be selected.";
            txtStoppedNote.Visibility = noDrugs ? Visibility.Visible : Visibility.Collapsed;
        }
        #endregion

        #region Drug columns
        // Column placement comes from RegimenProperties.xml (column / group attributes).

        /// <summary>One strength of one drug, keyed like ARTRegimenHelper's dictionaries, e.g. "ABC (300mg)".</summary>
        private class DrugStrength
        {
            public string Drug;
            public string Dose;
            public string Key;
            public override string ToString() => $"{Drug} ({Dose} mg)";
        }

        private void loadDrugColumns()
        {
            var panels = new[] { spColumn1, spColumn2, spColumn3, spColumn4 };

            // A drug with no valid column goes to the last column, in the "Other" dropdown.
            var placed = ARTRegimenHelper.RegimenDrugs.Select(d => new
            {
                Drug = d,
                Column = d.Column >= 1 && d.Column <= panels.Length ? d.Column : panels.Length,
                Group = d.Column >= 1 && d.Column <= panels.Length ? d.Group : (string.IsNullOrWhiteSpace(d.Group) ? "Other" : d.Group)
            });

            foreach (var column in placed.GroupBy(x => x.Column))
            {
                var panel = panels[column.Key - 1];

                // Keep XML order. Drugs sharing a group become one dropdown, placed where the first of them is listed.
                foreach (var dropdown in column.GroupBy(x => string.IsNullOrWhiteSpace(x.Group) ? "drug:" + x.Drug.Id : "group:" + x.Group))
                {
                    var first = dropdown.First();
                    var placeholder = string.IsNullOrWhiteSpace(first.Group) ? first.Drug.Id : first.Group;
                    var items = dropdown.SelectMany(x => x.Drug.Doses.Select(dose => new DrugStrength
                    {
                        Drug = x.Drug.Id,
                        Dose = dose,
                        Key = string.Concat(x.Drug.Id, " (", dose, "mg)")
                    })).ToList();

                    if (items.Count == 0) continue;

                    var combo = CreateDrugCombo(placeholder, items);
                    if (!string.IsNullOrWhiteSpace(first.Group))
                        groupSources[combo] = new GroupSource { Name = placeholder, Items = items };
                    panel.Children.Add(combo);
                }
            }
        }

        private ComboBox CreateDrugCombo(string placeholder, IEnumerable<DrugStrength> items)
        {
            var combo = new ComboBox
            {
                Tag = placeholder,
                Style = (Style)FindResource("DrugCombo")
            };
            // "None" entry to deselect; only shown while a strength is selected (see RefreshSelectedArt).
            combo.Items.Add(new ComboBoxItem
            {
                Content = "None",
                Tag = NoneTag,
                FontStyle = FontStyles.Italic,
                Foreground = (Brush)FindResource("MutedInkBrush"),
                Visibility = Visibility.Collapsed
            });

            foreach (var item in items)
            {
                var comboItem = new ComboBoxItem { Content = item.ToString(), Tag = item };
                comboItem.PreviewMouseLeftButtonUp += DrugItem_PreviewMouseLeftButtonUp;
                combo.Items.Add(comboItem);
            }
            combo.SelectionChanged += DrugCombo_SelectionChanged;
            return combo;
        }

        // Marks the "None" entry at the top of each drug dropdown.
        private static readonly object NoneTag = new object();

        private static bool IsNoneItem(object item) => (item as ComboBoxItem)?.Tag == NoneTag;

        // Clicking the strength that is already selected deselects it.
        private void DrugItem_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var item = (ComboBoxItem)sender;
            if (!item.IsSelected) return;

            var combo = ItemsControl.ItemsControlFromItemContainer(item) as ComboBox;
            if (combo == null) return;

            combo.SelectedIndex = -1;
            combo.IsDropDownOpen = false;
            e.Handled = true;
        }

        private IEnumerable<ComboBox> AllDrugCombos()
        {
            return new[] { spColumn1, spColumn2, spColumn3, spColumn4 }
                .SelectMany(col => col.Children.OfType<ComboBox>());
        }

        private List<DrugStrength> SelectedStrengths()
        {
            return AllDrugCombos()
                .Select(c => (c.SelectedItem as ComboBoxItem)?.Tag as DrugStrength)
                .Where(s => s != null)
                .ToList();
        }

        private void DrugCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var combo = (ComboBox)sender;

            // Picking "None" deselects the dropdown (this re-raises SelectionChanged with index -1).
            if (IsNoneItem(combo.SelectedItem))
            {
                combo.SelectedIndex = -1;
                return;
            }

            // Several drugs per column are allowed, but not the same drug twice:
            // picking a drug replaces it wherever else it is selected (possible in shared group dropdowns).
            var picked = (combo.SelectedItem as ComboBoxItem)?.Tag as DrugStrength;
            if (picked != null)
            {
                foreach (var other in AllDrugCombos().ToList())
                {
                    var otherPick = (other.SelectedItem as ComboBoxItem)?.Tag as DrugStrength;
                    if (other != combo && otherPick != null && otherPick.Drug.Equals(picked.Drug, StringComparison.OrdinalIgnoreCase))
                        other.SelectedIndex = -1;
                }
            }

            UpdateGroupDropdowns();
            RefreshSelectedArt();
        }

        #region Shared group dropdowns
        /// <summary>Drugs that share one dropdown (XML group attribute), e.g. "Other".</summary>
        private class GroupSource
        {
            public string Name;
            public List<DrugStrength> Items;
        }

        private readonly Dictionary<ComboBox, GroupSource> groupSources = new Dictionary<ComboBox, GroupSource>();
        private bool updatingGroups;

        /// <summary>
        /// Keeps exactly one empty dropdown per group in each column, so more than one drug can be
        /// picked from a group: adds a new empty one when all are used, removes spare empty ones.
        /// </summary>
        private void UpdateGroupDropdowns()
        {
            if (updatingGroups) return;
            updatingGroups = true;
            try
            {
                foreach (var panel in new[] { spColumn1, spColumn2, spColumn3, spColumn4 })
                {
                    var sources = panel.Children.OfType<ComboBox>()
                        .Where(c => groupSources.ContainsKey(c))
                        .Select(c => groupSources[c])
                        .Distinct()
                        .ToList();

                    foreach (var source in sources)
                    {
                        GroupSource s;
                        var combos = panel.Children.OfType<ComboBox>()
                            .Where(c => groupSources.TryGetValue(c, out s) && s == source)
                            .ToList();
                        // The one empty dropdown always sits last; other empty ones are removed.
                        var last = combos.Last();
                        var keep = last.SelectedIndex < 0 ? last : null;
                        foreach (var extra in combos.Where(c => c.SelectedIndex < 0 && c != keep))
                        {
                            panel.Children.Remove(extra);
                            groupSources.Remove(extra);
                        }

                        if (keep == null)
                        {
                            var added = CreateDrugCombo(source.Name, source.Items);
                            groupSources[added] = source;
                            panel.Children.Insert(panel.Children.IndexOf(last) + 1, added);
                        }
                    }
                }
            }
            finally
            {
                updatingGroups = false;
            }
        }
        #endregion

        private void RefreshSelectedArt()
        {
            if (wpSelected == null) return; // during InitializeComponent

            // Show each dropdown's "None" entry only while it has a strength selected.
            foreach (var combo in AllDrugCombos())
            {
                var none = combo.Items.OfType<ComboBoxItem>().FirstOrDefault(i => i.Tag == NoneTag);
                if (none != null)
                    none.Visibility = combo.SelectedIndex >= 0 ? Visibility.Visible : Visibility.Collapsed;
            }

            wpSelected.Children.Clear();
            foreach (var combo in AllDrugCombos().Where(c => c.SelectedItem is ComboBoxItem && !IsNoneItem(c.SelectedItem)))
            {
                var chip = new Button
                {
                    Content = ((ComboBoxItem)combo.SelectedItem).Content,
                    Tag = combo,
                    Style = (Style)FindResource("SelectedChip")
                };
                chip.Click += (s, args) => ((ComboBox)((Button)s).Tag).SelectedIndex = -1;
                wpSelected.Children.Add(chip);
            }

            txtNoSelection.Visibility = wpSelected.Children.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void btnClear_Click(object sender, RoutedEventArgs e)
        {
            // Clears the regimen type too; unticking also unlocks the drugs if Stopped ART was ticked.
            foreach (var cb in RegimenTypeChecks()) cb.IsChecked = false;
            foreach (var combo in AllDrugCombos().ToList()) combo.SelectedIndex = -1;
        }

        #endregion

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            btnOK.Focus();
            var error = GetRequiredRegimenFieldError();
            if (error.HasValue)
            {
                MessageBox.Show(this, error.Value.Value, "ART Regimen Validation",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                error.Value.Key.BringIntoView();
                error.Value.Key.Focus();
                return;
            }

            // One drug per column, in column order, joined with '+':
            // e.g. drugs "TDF+3TC+DTG" and doses "300+300+50".
            var picks = SelectedStrengths();
            string DrugAt(int i) => i < picks.Count ? picks[i].Drug : null;
            string DoseAt(int i) => i < picks.Count ? picks[i].Dose : null;

            visit.ArtDrugCount = picks.Count;
            visit.ArtDrugCombined = string.Join("+", picks.Select(p => p.Drug));
            // e.g. "300+300+400 mg" (unit once, at the end); empty when no drug is chosen.
            visit.ArtDosageCombined = picks.Count == 0 ? "" : string.Join("+", picks.Select(p => p.Dose)) + " mg";

            visit.ArtDrugName1 = DrugAt(0); visit.ArtDrugDose1 = DoseAt(0);
            visit.ArtDrugName2 = DrugAt(1); visit.ArtDrugDose2 = DoseAt(1);
            visit.ArtDrugName3 = DrugAt(2); visit.ArtDrugDose3 = DoseAt(2);
            visit.ArtDrugName4 = DrugAt(3); visit.ArtDrugDose4 = DoseAt(3);
            visit.ArtDrugName5 = DrugAt(4); visit.ArtDrugDose5 = DoseAt(4);

            DialogResult = true;
        }

        private KeyValuePair<Control, string>? GetRequiredRegimenFieldError()
        {
            var regimenType = RegimenTypeChecks().FirstOrDefault(check => check.IsChecked == true);
            if (regimenType == null)
                return new KeyValuePair<Control, string>(cbFirstLine, "Type of Regimen is required.");

            if ((regimenType == cbFirstLine || regimenType == cbSecondLine || regimenType == cbThirdLine) &&
                SelectedStrengths().Count == 0)
                return new KeyValuePair<Control, string>(AllDrugCombos().FirstOrDefault() ?? (Control)regimenType,
                    "Please select drug and strength for the selected ART line.");

            return null;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

    }
}
