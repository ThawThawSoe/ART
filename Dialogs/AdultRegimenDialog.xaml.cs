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
        private Int32 ArtDrug = 0;
        private bool IsChildArt = false;
        private Dictionary<string, string> selectedList = new Dictionary<string, string>();
        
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
        }

        public AdultRegimenDialog(VisitModel v) : this()
        {
            v.clearArt();
            this.visit = v;
            DataContext = this.visit;
        }

        private void loadAdultDrugs()
        {
            wpDrugs.Children.Clear();
            foreach (var effect in ARTRegimenHelper.ArtSingleDrugDic)
            {
                var cb = new CheckBox
                {
                    Content = effect.Key,
                    Tag = effect.Key,
                    Width = 160,
                    Height = 50
                };
                cb.Checked += new RoutedEventHandler(checkboxChecked);
                cb.Unchecked += new RoutedEventHandler(checkboxUnChecked);
                wpDrugs.Children.Add(cb);
            }
        }

        private void loadChildDrugs()
        {
            wpChildDrugs.Children.Clear();
            //foreach(var effect in drugsDict)
            foreach (var effect in ARTRegimenHelper.ArtChildSingleDrugDic)
            {
                var cb = new CheckBox
                {
                    Content = effect.Key,
                    Tag = effect.Key,
                    Width = 160,
                    Height = 50
                };
                cb.Checked += new RoutedEventHandler(checkboxCheckedForChildArt);
                cb.Unchecked += new RoutedEventHandler(checkboxCheckedForChildArt);
                wpChildDrugs.Children.Add(cb);
            }
        }

        private void checkboxChecked(object sender, RoutedEventArgs e)
        {
            var cb = (CheckBox)sender;
            var name = cb.Tag.ToString();
            //var drugCode = drugsDict[name];
            var drugCode = ARTRegimenHelper.ArtSingleDrugDic[name];
            if ((ArtDrug ^ drugCode) > 0)   // XOR 
            {
                ArtDrug = ArtDrug ^ drugCode;
                //selectedList.Add(name, dosageDict[name]);
                selectedList.Add(name, ARTRegimenHelper.ArtSingleDoseDic[name]);
            }
            else
            {
                cb.Unchecked -= checkboxUnChecked;
                cb.IsChecked = false;
                cb.Unchecked += checkboxUnChecked;
            }                        
        }

        private void checkboxUnChecked(object sender, RoutedEventArgs e)
        {
            var cb = (CheckBox)sender;
            var name = cb.Tag.ToString();
            //var drugCode = drugsDict[name];
            var drugCode = ARTRegimenHelper.ArtSingleDrugDic[name];
            ArtDrug = ArtDrug ^ drugCode;
            if (selectedList.ContainsKey(name))
                selectedList.Remove(name);
        }

        private void checkboxCheckedForChildArt(object sender, RoutedEventArgs e)
        {
            var cb = (CheckBox)sender;
            var name = cb.Tag.ToString();
            //var drugCode = drugsDict[name];
            var drugCode = ARTRegimenHelper.ArtChildSingleDrugDic[name];
            if ((ArtDrug ^ drugCode) > 0)   // XOR 
            {
                ArtDrug = ArtDrug ^ drugCode;
                //selectedList.Add(name, dosageDict[name]);
                selectedList.Add(name, ARTRegimenHelper.ArtChildSingleDoseDic[name]);
            }
            else
            {
                cb.Unchecked -= checkboxUnCheckedForChildArt;
                cb.IsChecked = false;
                cb.Unchecked += checkboxUnCheckedForChildArt;
            }
        }

        private void checkboxUnCheckedForChildArt(object sender, RoutedEventArgs e)
        {
            var cb = (CheckBox)sender;
            var name = cb.Tag.ToString();
            //var drugCode = drugsDict[name];
            var drugCode = ARTRegimenHelper.ArtChildSingleDrugDic[name];
            ArtDrug = ArtDrug ^ drugCode;
            if (selectedList.ContainsKey(name))
                selectedList.Remove(name);
        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            var data = new ArtRegimenModel();
            data = ARTRegimenHelper.checkArtRegimen(ArtDrug, IsChildArt, selectedList);

            visit.ArtDrugCount = data.Tab;
            if (data.Tab > 0)
            {
                StringBuilder combinedDrug = new StringBuilder();
                StringBuilder combinedDose = new StringBuilder();

                visit.ArtDrugName1 = data.Art1;
                visit.ArtDrugDose1 = data.Dose1;

                combinedDrug.Append(data.Art1);
                combinedDose.Append(data.Dose1);

                if (data.Tab > 1)
                {
                    visit.ArtDrugName2 = data.Art2;
                    visit.ArtDrugDose2 = data.Dose2;

                    combinedDrug.Append('+');
                    combinedDose.Append('+');

                    combinedDrug.Append(data.Art2);
                    combinedDose.Append(data.Dose2);
                }

                if (data.Tab > 2)
                {
                    visit.ArtDrugName3 = data.Art3;
                    visit.ArtDrugDose3 = data.Dose3;

                    combinedDrug.Append('+');
                    combinedDose.Append('+');

                    combinedDrug.Append(data.Art3);
                    combinedDose.Append(data.Dose3);
                }

                if (data.Tab > 3)
                {
                    visit.ArtDrugName4 = data.Art4;
                    visit.ArtDrugDose4 = data.Dose4;

                    combinedDrug.Append('+');
                    combinedDose.Append('+');

                    combinedDrug.Append(data.Art4);
                    combinedDose.Append(data.Dose4);
                }

                if (data.Tab > 4)
                {
                    visit.ArtDrugName5 = data.Art5;
                    visit.ArtDrugDose5 = data.Dose5;

                    combinedDrug.Append('+');
                    combinedDose.Append('+');

                    combinedDrug.Append(data.Art5);
                    combinedDose.Append(data.Dose5);
                }

                visit.ArtDrugCombined = combinedDrug.ToString();
                visit.ArtDosageCombined = combinedDose.ToString();
            }
            DialogResult = true;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void TabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            string tabItem = ((sender as TabControl).SelectedItem as TabItem).Header as string;
            switch (tabItem)
            {
                case "Adult Art":
                    IsChildArt = false;
                    loadAdultDrugs();
                    break;

                case "Child Art":
                    IsChildArt = true;
                    loadChildDrugs();
                    break;

                default:
                    return;
            }
        }
    }
}
