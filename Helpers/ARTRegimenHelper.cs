using OpenMRSLite.Helpers.PSI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace OpenMRSLite.Helpers
{
    public class ArtRegimenModel
    {
        public int Tab { get; set; }
        public string Art1 { get; set; }
        public string Dose1 { get; set; }

        public string Art2 { get; set; }
        public string Dose2 { get; set; }

        public string Art3 { get; set; }
        public string Dose3 { get; set; }
        public string Art4 { get; set; }
        public string Dose4 { get; set; }
        public string Art5 { get; set; }
        public string Dose5 { get; set; }
    }

    public static class ARTRegimenHelper
    {
        public static Dictionary<string, int> ArtConceptDict = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); 
        public static Dictionary<int, string> RevArtConceptDict = new Dictionary<int, string>();
        public static Dictionary<string, string> ArtDosageDict = new Dictionary<string, string>();
        public static Dictionary<string, string> ArtAltDosageDict = new Dictionary<string, string>();
        public static Dictionary<Int32, string> ArtCommentMap = new Dictionary<Int32, string>();
        public static Dictionary<string, Int32> ArtSingleDrugList = new Dictionary<string, Int32>(StringComparer.OrdinalIgnoreCase);
        public static Dictionary<string, string> PsiArtCommentMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public static Dictionary<string, string> PsiRevArtCommentMap = new Dictionary<string, string>();
        public static Dictionary<string, int> PsiArtLineMap = new Dictionary<string, int>();

        public static Dictionary<string, Int32> ArtSingleDrugDic = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public static Dictionary<string, string> ArtSingleDoseDic = new Dictionary<string, string>();

        public static Dictionary<string, Int32> ArtChildSingleDrugDic = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public static Dictionary<string, string> ArtChildSingleDoseDic = new Dictionary<string, string>();

        public static List<string> MultiDoseList = new List<string>();
        public static List<string> ChildMultiDoseList = new List<string>();
        public static void InitData()
        {
            loadArtCommentMap();
            loadArtConcept();
            loadArtDosage();
            loadArtAltDosage();
            loadRevArtConcept();
            loadPsiArtCommentMap();
            loadPsiRevArtCommentMap();
            loadPsiArtLineMap();
            loadAdultRegimenPropertiesFile();
            loadChildRegimenPropertiesFile();
        }

        #region Init Functions

        public static void loadAdultRegimenPropertiesFile()
        {
            ArtSingleDrugDic = new Dictionary<string, int>();
            ArtSingleDoseDic = new Dictionary<string, string>();
            MultiDoseList = new List<string>();
            XmlDocument doc = new XmlDocument();
            doc.Load("AdultRegimenProperties.xml");
            
            if(doc.DocumentElement.Name == "regimens")
            {
                foreach (XmlNode artNode in doc.DocumentElement.ChildNodes)
                {
                    if (artNode.Name == "regimen")
                    {
                        var art = artNode.Attributes["id"].Value;
                        var val = Convert.ToInt32(artNode.Attributes["value"].Value);
                        var flag = Convert.ToInt32(artNode.Attributes["multidose"].Value);
                        if (flag == 1) MultiDoseList.Add(art);

                        foreach (XmlNode doseNode in artNode.ChildNodes)
                        {
                            var name = string.Concat(art, " (", doseNode.InnerText, "mg)");
                            if (val == 1) ArtSingleDrugDic.Add(name, 1);
                            else ArtSingleDrugDic.Add(name, 1 << val);
                            ArtSingleDoseDic.Add(name, doseNode.InnerText);
                        }
                    }

                    #region Default Regimen
                    /*MultiDoseList = new List<string> { "EFV (400mg)", "DRV/r" };
                    ArtSingleDrugDic = new Dictionary<string, Int32>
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
                    ArtSingleDoseDic = new Dictionary<string, string>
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
                }
            }
        }
        public static void loadChildRegimenPropertiesFile()
        {
            ArtChildSingleDrugDic = new Dictionary<string, int>();
            ArtChildSingleDoseDic = new Dictionary<string, string>();
            ChildMultiDoseList = new List<string>();
            XmlDocument doc = new XmlDocument();
            doc.Load("ChildRegimenProperties.xml");

            if (doc.DocumentElement.Name == "regimens")
            {
                foreach (XmlNode artNode in doc.DocumentElement.ChildNodes)
                {
                    if (artNode.Name == "regimen")
                    {
                        var art = artNode.Attributes["id"].Value;
                        var val = Convert.ToInt32(artNode.Attributes["value"].Value);
                        var flag = Convert.ToInt32(artNode.Attributes["multidose"].Value);

                        foreach (XmlNode doseNode in artNode.ChildNodes)
                        {
                            var name = string.Concat(art, " (", doseNode.InnerText, "mg)");
                            if (flag == 1) ChildMultiDoseList.Add(name);

                            if (val == 1) ArtChildSingleDrugDic.Add(name, 1);
                            else ArtChildSingleDrugDic.Add(name, 1 << val);
                            ArtChildSingleDoseDic.Add(name, doseNode.InnerText);
                        }
                    }

                    #region Default Regimen
                    /*ChildMultiDoseList = new List<string> { "EFV", "DRV/r" };
                    ArtChildSingleDrugDic = new Dictionary<string, Int32>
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
                    ArtChildSingleDoseDic = new Dictionary<string, string>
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
                }
            }
        }
        private static void loadPsiArtCommentMap()
        {
            PsiArtCommentMap.Add("1a. AZT/3TC/EFV", "AZT/3TC/EFV");
            PsiArtCommentMap.Add("1b. AZT/3TC/NVP", "AZT/3TC/NVP");
            PsiArtCommentMap.Add("1c. TDF/3TC/EFV", "TDF/3TC/EFV");
            PsiArtCommentMap.Add("1c. TDF/3TC/EFV (400 mg)", "TDF/3TC/EFV");
            PsiArtCommentMap.Add("1c. TDF/3TC/EFV (600 mg)", "TDF/3TC/EFV");
            PsiArtCommentMap.Add("1d. TDF/3TC/NVP", "TDF/3TC/NVP");
            PsiArtCommentMap.Add("2a. AZT/3TC/LPV/r", "AZT/3TC/LPV/r");
            PsiArtCommentMap.Add("2b. AZT/3TC/ATV/r", "AZT/3TC/ATV/r");
            PsiArtCommentMap.Add("2c. TDF/3TC/LPV/r", "TDF/3TC/LPV/r");
            PsiArtCommentMap.Add("2d. TDF/3TC/ATV/r", "TDF/3TC/ATV/r");
            PsiArtCommentMap.Add("ABC/3TC/ATV/r", "ABC/3TC/ATV/r");
            PsiArtCommentMap.Add("ABC/3TC/DTG", "ABC/3TC/DTG");
            PsiArtCommentMap.Add("ABC/3TC/EFV", "ABC/3TC/EFV");
            PsiArtCommentMap.Add("ABC/3TC/LPV/r", "ABC/3TC/LPV/r");
            PsiArtCommentMap.Add("AZT/3TC/DTG", "AZT/3TC+DTG");
            PsiArtCommentMap.Add("AZT/3TC/TDF/ATV", "AZT/3TC+TDF+ATV");
            PsiArtCommentMap.Add("D4T/3TC/EFV", "d4T/3TC/EFV");
            PsiArtCommentMap.Add("D4T/3TC/NVP", "d4T/3TC/NVP");
            PsiArtCommentMap.Add("TDF/3TC/DTG", "TDF/3TC/DTG");
            PsiArtCommentMap.Add("TDF/3TC/EFV", "TDF/3TC/EFV");
            PsiArtCommentMap.Add("TDF/3TC/NVP", "TDF/3TC/NVP");
            PsiArtCommentMap.Add("TDF/ABC/LPV/r", "TDF/ABC/LPV/r");
            PsiArtCommentMap.Add("TDF/AZT/3TC/LPV/r", "TDF+AZT+3TC+LPV/r");
            PsiArtCommentMap.Add("TDF/FTC/EFV", "TDF/FTC/EFV");
            PsiArtCommentMap.Add("TDF/FTC/LPV/r", "TDF/FTC/LPV/r");
            PsiArtCommentMap.Add("TDF/FTC/NVP", "TDF/FTC/NVP");
        }
        private static void loadPsiRevArtCommentMap()
        {
            PsiRevArtCommentMap.Add("ABC/3TC/ATV/r", "ABC/3TC/ATV/r");
            PsiRevArtCommentMap.Add("ABC/3TC/DTG", "ABC/3TC/DTG");
            PsiRevArtCommentMap.Add("ABC/3TC/EFV", "ABC/3TC/EFV");
            PsiRevArtCommentMap.Add("ABC/3TC/LPV/r", "ABC/3TC/LPV/r");

            PsiRevArtCommentMap.Add("AZT/3TC/ATV/r", "2b. AZT/3TC/ATV/r");
            PsiRevArtCommentMap.Add("AZT/3TC/EFV", "1a. AZT/3TC/EFV");
            PsiRevArtCommentMap.Add("AZT/3TC/LPV/r", "2a. AZT/3TC/LPV/r");
            PsiRevArtCommentMap.Add("AZT/3TC/NVP", "1b. AZT/3TC/NVP");
            PsiRevArtCommentMap.Add("AZT/3TC+DTG", "AZT/3TC/DTG");
            PsiRevArtCommentMap.Add("AZT/3TC+TDF+ATV", "AZT/3TC/TDF/ATV");

            PsiRevArtCommentMap.Add("d4T/3TC/EFV", "D4T/3TC/EFV");
            PsiRevArtCommentMap.Add("d4T/3TC/NVP", "D4T/3TC/NVP");

            PsiRevArtCommentMap.Add("TDF/3TC/ATV/r", "2d. TDF/3TC/ATV/r");
            PsiRevArtCommentMap.Add("TDF/3TC/DTG", "TDF/3TC/DTG");
            PsiRevArtCommentMap.Add("TDF/3TC/LPV/r", "2c. TDF/3TC/LPV/r");
            PsiRevArtCommentMap.Add("TDF/3TC/EFV", "1c. TDF/3TC/EFV (600 mg)");

            PsiRevArtCommentMap.Add("TDF/ABC/LPV/r", "TDF/ABC/LPV/r");
            PsiRevArtCommentMap.Add("TDF/FTC/EFV", "TDF/FTC/EFV");
            PsiRevArtCommentMap.Add("TDF/FTC/LPV/r", "TDF/FTC/LPV/r");
            PsiRevArtCommentMap.Add("TDF/FTC/NVP", "TDF/FTC/NVP");
            PsiRevArtCommentMap.Add("TDF+AZT+3TC+LPV/r", "TDF/AZT/3TC/LPV/r");

        }
        private static void loadPsiArtLineMap()
        {
            PsiArtLineMap.Add(GlobalVars.PsiARTStatus_Original, 1);
            PsiArtLineMap.Add(GlobalVars.PsiARTStatus_OriginalSameDt, 1);
            PsiArtLineMap.Add(GlobalVars.PsiARTStatus_Substitute, 1);
            PsiArtLineMap.Add(GlobalVars.PsiARTStatus_Swithch, 2);
            PsiArtLineMap.Add(GlobalVars.PsiARTStatus_RestartOriginal, 1);
            PsiArtLineMap.Add(GlobalVars.PsiARTStatus_RestartSubstitute, 1);
        }
        private static void loadArtCommentMap()
        {
            ArtCommentMap.Add(1 << 17 | 1 << 8 | 1 << 4, "TAF/FTC/DTG");
            ArtCommentMap.Add(1 << 10 | 1 | 1 << 7, "TDF/3TC/EFV");
            ArtCommentMap.Add(1 << 10 | 1 << 8 | 1 << 7, "TDF/FTC/EFV");
            ArtCommentMap.Add(1 << 3 | 1 | 1 << 7, "AZT/3TC/EFV");
            ArtCommentMap.Add(1 << 3 | 1 | 1 << 9, "AZT/3TC/NVP");
            ArtCommentMap.Add(1 << 2 | 1 | 1 << 7, "ABC/3TC/EFV");
            ArtCommentMap.Add(1 << 10 | 1 << 8 | 1 << 4, "TDF/FTC/DTG");
            ArtCommentMap.Add(1 << 10 | 1 | 1 << 4, "TDF/3TC/DTG");
            ArtCommentMap.Add(1 << 2 | 1 << 8 | 1 << 7, "ABC/FTC/EFV");
            ArtCommentMap.Add(1 << 2 | 1 | 1 << 4, "ABC/3TC/DTG");
            ArtCommentMap.Add(1 << 2 | 1 << 8 | 1 << 4, "ABC/FTC/DTG");
            ArtCommentMap.Add(1 << 2 | 1 | 1 << 9, "ABC/3TC/NVP");
            ArtCommentMap.Add(1 << 2 | 1 << 8 | 1 << 9, "ABC/FTC/NVP");
            ArtCommentMap.Add(1 << 10 | 1 | 1 << 9, "TDF/3TC/NVP");
            ArtCommentMap.Add(1 << 10 | 1 << 8 | 1 << 9, "TDF/FTC/NVP");
            ArtCommentMap.Add(1 << 5 | 1 | 1 << 9, "d4T/3TC/NVP");
            ArtCommentMap.Add(1 << 5 | 1 | 1 << 7, "d4T/3TC/EFV");
            ArtCommentMap.Add(1 << 3 | 1 | 1 << 2, "AZT/3TC/ABC");
            ArtCommentMap.Add(1 << 10 | 1 | 1 << 2, "TDF+3TC+ABC");
            ArtCommentMap.Add(1 << 10 | 1 << 3 | 1, "TDF+AZT+3TC");
            ArtCommentMap.Add(1 << 10 | 1 << 3 | 1 << 7, "TDF+AZT+EFV");
            ArtCommentMap.Add(1 << 5 | 1 | 1 << 10, "d4T/3TC+TDF");
            ArtCommentMap.Add(1 << 3 | 1 | 1 << 7 | 1 << 10, "AZT+3TC+EFV+TDF");
            ArtCommentMap.Add(1 << 5 | 1 | 1 << 2, "d4T/3TC/ABC");
            ArtCommentMap.Add(1 << 6 | 1 | 1 << 2, "ddi/3TC/ABC");
            ArtCommentMap.Add(1 << 3 | 1 | 1 << 15, "AZT/3TC/LPV/r");
            ArtCommentMap.Add(1 << 10 | 1 << 8 | 1 << 15, "TDF/FTC/LPV/r");
            ArtCommentMap.Add(1 << 10 | 1 | 1 << 15, "TDF/3TC/LPV/r");
            ArtCommentMap.Add(1 << 10 | 1 << 2 | 1 << 15, "TDF/ABC/LPV/r");
            ArtCommentMap.Add(1 << 2 | 1 | 1 << 15, "ABC/3TC/LPV/r");
            ArtCommentMap.Add(1 << 2 | 1 | 1 << 14, "ABC/3TC/ATV/r");
            ArtCommentMap.Add(1 << 3 | 1 | 1 << 14, "AZT/3TC/ATV/r");
            ArtCommentMap.Add(1 << 10 | 1 | 1 << 14, "TDF/3TC/ATV/r");
            ArtCommentMap.Add(1 << 3 | 1 << 10 | 1 | 1 << 15, "AZT/TDF/3TC/LPV/r");
            ArtCommentMap.Add(1 << 2 | 1 | 1 << 10 | 1 << 7, "ABC+3TC+TDF+EFV");
            ArtCommentMap.Add(1 << 2 | 1 << 3 | 1 | 1 << 15, "ABC+AZT+3TC+LPV/r");
            //ArtCommentMap.Add(1 << 10 | 1 | 1 << 7 | 1 << 2, "TDF+3TC+EFV+ABC"); duplicate
            ArtCommentMap.Add(1 << 10 | 1 << 2 | 1 | 1 << 15, "TDF+ABC+3TC+LPV/r");
            ArtCommentMap.Add(1 << 10 | 1 << 3 | 1 | 1 << 14, "TDF+AZT+3TC+ATV/r");
            ArtCommentMap.Add(1 << 10 | 1 << 5 | 1 | 1 << 15, "TDF+d4T+3TC+LPV/r");
            ArtCommentMap.Add(1 << 10 | 1 << 8 | 1 << 15 | 1 << 7, "TDF+FTC+LPV/r+EFV");
            //ArtCommentMap.Add(1 << 10 | 1 << 3 | 1 | 1 << 15, "TDF+AZT+3TC+LPV/r"); duplicate
            ArtCommentMap.Add(1 << 2 | 1 << 6 | 1 << 15, "ABC+DDI+LPV/r");
            ArtCommentMap.Add(1 << 5 | 1 | 1 << 15, "d4T/3TC/LPV/r");
            ArtCommentMap.Add(1 << 6 | 1 << 10 | 1 << 15, "ddi/TDF/LPV/r");
            ArtCommentMap.Add(1 << 3 | 1 | 1 << 4, "AZT/3TC+DTG");

            // Smaller Tabs
            ArtCommentMap.Add(1 << 2 | 1, "ABC/3TC");
            ArtCommentMap.Add(1 << 3 | 1, "AZT/3TC");
            ArtCommentMap.Add(1 << 5 | 1, "d4T/3TC");
            ArtCommentMap.Add(1 << 10 | 1, "TDF/3TC");
            ArtCommentMap.Add(1 << 10 | 8, "TDF/FTC");

            // Single drug
            ArtCommentMap.Add(1, "3TC");
            ArtCommentMap.Add(1 << 2, "ABC");
            ArtCommentMap.Add(1 << 14, "ATV/r");
            ArtCommentMap.Add(1 << 3, "AZT");
            ArtCommentMap.Add(1 << 5, "d4T");
            ArtCommentMap.Add(1 << 13, "DRV/r");
            ArtCommentMap.Add(1 << 4, "DTG");
            ArtCommentMap.Add(1 << 7, "EFV");
            ArtCommentMap.Add(1 << 8, "FTC");
            ArtCommentMap.Add(1 << 15, "LPV/r");
            ArtCommentMap.Add(1 << 9, "NVP");
            ArtCommentMap.Add(1 << 11, "RAL");
            ArtCommentMap.Add(1 << 10, "TDF");
            ArtCommentMap.Add(1 << 12, "RTV");
            ArtCommentMap.Add(1 << 16, "ETR");
            ArtCommentMap.Add(1 << 17, "TAF");
            ArtCommentMap.Add(1 << 18, "DRV");
            ArtCommentMap.Add(1 << 19, "ETV");
            ArtCommentMap.Add(1 << 20, "DDI");
            ArtCommentMap.Add(1 << 21, "SQV");
        }
        private static void loadArtConcept()
        {
            ArtConceptDict.Add("TAF/FTC/DTG", 163748);
            ArtConceptDict.Add("TDF/3TC/EFV", 163494);
            ArtConceptDict.Add("TDF/FTC/EFV", 163495);
            ArtConceptDict.Add("AZT/3TC/EFV", 160124);
            ArtConceptDict.Add("AZT/3TC/NVP", 1652);
            ArtConceptDict.Add("ABC/3TC/EFV", 162563);
            ArtConceptDict.Add("TDF/FTC/DTG", 163496);
            ArtConceptDict.Add("TDF/3TC/DTG", 163497);
            ArtConceptDict.Add("TDF/3TC+DTG", 163497);
            ArtConceptDict.Add("ABC/FTC/EFV", 163498);
            ArtConceptDict.Add("ABC/3TC/DTG", 163499);
            ArtConceptDict.Add("ABC/FTC/DTG", 163500);
            ArtConceptDict.Add("ABC/3TC/NVP", 162199);
            ArtConceptDict.Add("ABC/FTC/NVP", 163501);
            ArtConceptDict.Add("TDF/3TC/NVP", 162565);
            ArtConceptDict.Add("TDF/FTC/NVP", 162961);
            ArtConceptDict.Add("d4T/3TC/NVP", 792);
            ArtConceptDict.Add("d4T/3TC/EFV", 160104);
            ArtConceptDict.Add("AZT/3TC/ABC", 817);
            ArtConceptDict.Add("TDF+3TC+ABC", 163595);
            ArtConceptDict.Add("TDF+AZT+3TC", 163598);
            ArtConceptDict.Add("TDF+AZT+EFV", 163600);
            ArtConceptDict.Add("d4T/3TC+TDF", 163603);
            ArtConceptDict.Add("AZT+3TC+EFV+TDF", 163604);
            ArtConceptDict.Add("d4T/3TC/ABC", 163609);
            ArtConceptDict.Add("ddi/3TC/ABC", 163610);
            ArtConceptDict.Add("AZT/3TC/LPV/r", 162561);
            ArtConceptDict.Add("AZT/3TC+LPV/r", 162561);
            ArtConceptDict.Add("TDF/FTC/LPV/r", 162959);
            ArtConceptDict.Add("TDF/3TC/LPV/r", 163503);
            ArtConceptDict.Add("TDF/3TC+LPV/r", 163503);
            ArtConceptDict.Add("TDF/ABC/LPV/r", 162562);
            ArtConceptDict.Add("ABC/3TC/LPV/r", 163504);
            ArtConceptDict.Add("ABC/3TC/ATV/r", 163505);
            ArtConceptDict.Add("ABC/3TC+ATV/r", 163505);
            ArtConceptDict.Add("AZT/3TC/ATV/r", 163506);
            ArtConceptDict.Add("AZT/3TC+ATV/r", 163506);
            ArtConceptDict.Add("TDF/3TC/ATV/r", 163507);
            ArtConceptDict.Add("TDF/3TC+ATV/r", 163507);
            ArtConceptDict.Add("LPV/r/RAL", 163508);
            ArtConceptDict.Add("AZT/TDF/3TC/LPV/r", 163510);
            ArtConceptDict.Add("RTV", 163532);
            ArtConceptDict.Add("ABC+3TC+TDF+EFV", 163592);
            ArtConceptDict.Add("ABC+AZT+3TC+LPV/r", 163593);
            ArtConceptDict.Add("RAL+ETR+LPV/r", 163594);
            ArtConceptDict.Add("TDF+3TC+EFV+ABC", 163596);
            ArtConceptDict.Add("TDF+ABC+3TC+LPV/r", 163597);
            ArtConceptDict.Add("TDF+AZT+3TC+ATV/r", 163599);
            ArtConceptDict.Add("TDF+d4T+3TC+LPV/r", 163601);
            ArtConceptDict.Add("TDF+FTC+LPV/r+EFV", 163602);
            ArtConceptDict.Add("TDF+AZT+3TC+LPV/r", 163605);
            ArtConceptDict.Add("AZT/3TC+DDI+ATV/r", 163716);
            ArtConceptDict.Add("ABC+DDI+LPV/r", 163606);
            ArtConceptDict.Add("d4T+3TC+LPV/r", 163607);
            ArtConceptDict.Add("d4T/3TC/LPV/r", 163608);
            ArtConceptDict.Add("ddi/TDF/LPV/r", 163611);
            // Temp
            ArtConceptDict.Add("3TC/AZT/DDI/RTV/SQV", 163815);
            ArtConceptDict.Add("3TC/AZT/DDI/LPV/r", 163816);
            ArtConceptDict.Add("3TC/AZT/DDI/EFV", 163817);
            ArtConceptDict.Add("3TC/AZT/DDI", 163818);
            ArtConceptDict.Add("3TC/AZT/DDI/NVP", 163819);

            ArtConceptDict.Add("TDF/3TC", 161364);
            ArtConceptDict.Add("AZT/3TC+DTG", 163705);
            ArtConceptDict.Add("AZT/3TC/DTG", 163705);
            ArtConceptDict.Add("TDF", 795);
            ArtConceptDict.Add("3TC", 78643);
            ArtConceptDict.Add("EFV", 75523);
            ArtConceptDict.Add("FTC", 75628);
            ArtConceptDict.Add("TDF/FTC", 163518);
            ArtConceptDict.Add("AZT/3TC", 630);
            ArtConceptDict.Add("AZT", 86663);
            ArtConceptDict.Add("ABC/3TC", 103166);
            ArtConceptDict.Add("ABC", 70056);
            ArtConceptDict.Add("DTG", 163519);
            ArtConceptDict.Add("d4T/3TC", 161363);
            ArtConceptDict.Add("NVP", 80586);
            ArtConceptDict.Add("LPV/r", 794);
            ArtConceptDict.Add("ATV", 71647);
            ArtConceptDict.Add("ATV/r", 163520);
            ArtConceptDict.Add("RAL", 83063);
            ArtConceptDict.Add("DRV/r", 162796);
            ArtConceptDict.Add("d4T", 84309);
            ArtConceptDict.Add("ETR", 159810);
            //ArtConceptDict.Add("r", 83412);
            ArtConceptDict.Add("TAF", 163714);
            ArtConceptDict.Add("DRV", 74258);
            ArtConceptDict.Add("DDI", 74807);
            ArtConceptDict.Add("SQV", 163820);

            //new
            ArtConceptDict.Add("AZT/3TC/RAL", 163513);
            ArtConceptDict.Add("TDF+3TC+ETR", 163707);
        }
        private static void loadRevArtConcept()
        {
            RevArtConceptDict.Add(163748, "TAF/FTC/DTG");
            RevArtConceptDict.Add(163494, "TDF/3TC/EFV");
            RevArtConceptDict.Add(163495, "TDF/FTC/EFV");
            RevArtConceptDict.Add(160124, "AZT/3TC/EFV");
            RevArtConceptDict.Add(1652, "AZT/3TC/NVP");
            RevArtConceptDict.Add(162563, "ABC/3TC/EFV");
            RevArtConceptDict.Add(163496, "TDF/FTC/DTG");
            RevArtConceptDict.Add(163497, "TDF/3TC/DTG");
            RevArtConceptDict.Add(163498, "ABC/FTC/EFV");
            RevArtConceptDict.Add(163499, "ABC/3TC/DTG");
            RevArtConceptDict.Add(163500, "ABC/FTC/DTG");
            RevArtConceptDict.Add(162199, "ABC/3TC/NVP");
            RevArtConceptDict.Add(163501, "ABC/FTC/NVP");
            RevArtConceptDict.Add(162565, "TDF/3TC/NVP");
            RevArtConceptDict.Add(162961, "TDF/FTC/NVP");
            RevArtConceptDict.Add(792, "d4T/3TC/NVP");
            RevArtConceptDict.Add(160104, "d4T/3TC/EFV");
            RevArtConceptDict.Add(817, "AZT/3TC/ABC");
            RevArtConceptDict.Add(163595, "TDF+3TC+ABC");
            RevArtConceptDict.Add(163598, "TDF+AZT+3TC");
            RevArtConceptDict.Add(163600, "TDF+AZT+EFV");
            RevArtConceptDict.Add(163603, "d4T/3TC+TDF");
            RevArtConceptDict.Add(163604, "AZT+3TC+EFV+TDF");
            RevArtConceptDict.Add(163609, "d4T/3TC/ABC");
            RevArtConceptDict.Add(163610, "ddi/3TC/ABC");
            RevArtConceptDict.Add(162561, "AZT/3TC/LPV/r");
            RevArtConceptDict.Add(162959, "TDF/FTC/LPV/r");
            RevArtConceptDict.Add(163503, "TDF/3TC/LPV/r");
            RevArtConceptDict.Add(162562, "TDF/ABC/LPV/r");
            RevArtConceptDict.Add(163504, "ABC/3TC/LPV/r");
            RevArtConceptDict.Add(163505, "ABC/3TC/ATV/r");
            RevArtConceptDict.Add(163506, "AZT/3TC/ATV/r");
            RevArtConceptDict.Add(163507, "TDF/3TC/ATV/r");
            RevArtConceptDict.Add(163508, "LPV/r/RAL");
            RevArtConceptDict.Add(163510, "AZT/TDF/3TC/LPV/r");
            RevArtConceptDict.Add(163532, "RTV");
            RevArtConceptDict.Add(163592, "ABC+3TC+TDF+EFV");
            RevArtConceptDict.Add(163593, "ABC+AZT+3TC+LPV/r");
            RevArtConceptDict.Add(163594, "RAL+ETR+LPV/r");
            RevArtConceptDict.Add(163596, "TDF+3TC+EFV+ABC");
            RevArtConceptDict.Add(163597, "TDF+ABC+3TC+LPV/r");
            RevArtConceptDict.Add(163599, "TDF+AZT+3TC+ATV/r");
            RevArtConceptDict.Add(163601, "TDF+d4T+3TC+LPV/r");
            RevArtConceptDict.Add(163602, "TDF+FTC+LPV/r+EFV");
            RevArtConceptDict.Add(163605, "TDF+AZT+3TC+LPV/r");
            RevArtConceptDict.Add(163716, "AZT/3TC+DDI+ATV/r");
            RevArtConceptDict.Add(163606, "ABC+DDI+LPV/r");
            RevArtConceptDict.Add(163607, "d4T+3TC+LPV/r");
            RevArtConceptDict.Add(163608, "d4T/3TC/LPV/r");
            RevArtConceptDict.Add(163611, "ddi/TDF/LPV/r");
            RevArtConceptDict.Add(161364, "TDF/3TC");
            RevArtConceptDict.Add(163705, "AZT/3TC+DTG");

            // MSF Legacy
            RevArtConceptDict.Add(163815, "3TC/AZT/DDI/RTV/SQV");
            RevArtConceptDict.Add(163816, "3TC/AZT/DDI/LPV/r");
            RevArtConceptDict.Add(163817, "3TC/AZT/DDI/EFV");
            RevArtConceptDict.Add(163818, "3TC/AZT/DDI");
            RevArtConceptDict.Add(163819, "3TC/AZT/DDI/NVP");

            RevArtConceptDict.Add(84795, "TDF");
            RevArtConceptDict.Add(78643, "3TC");
            RevArtConceptDict.Add(75523, "EFV");
            RevArtConceptDict.Add(75628, "FTC");
            RevArtConceptDict.Add(163518, "TDF/FTC");
            RevArtConceptDict.Add(630, "AZT/3TC");
            RevArtConceptDict.Add(86663, "AZT");
            RevArtConceptDict.Add(103166, "ABC/3TC");
            RevArtConceptDict.Add(70056, "ABC");
            RevArtConceptDict.Add(163519, "DTG");
            RevArtConceptDict.Add(161363, "d4T/3TC");
            RevArtConceptDict.Add(80586, "NVP");
            RevArtConceptDict.Add(794, "LPV/r");
            RevArtConceptDict.Add(71647, "ATV");
            RevArtConceptDict.Add(163520, "ATV/r");
            RevArtConceptDict.Add(83063, "RAL");
            RevArtConceptDict.Add(162796, "DRV/r");
            RevArtConceptDict.Add(84309, "d4T");
            RevArtConceptDict.Add(159810, "ETR");
            //RevArtConceptDict.Add(83412,"r");
            RevArtConceptDict.Add(163714, "TAF");
            RevArtConceptDict.Add(74258, "DRV");
            RevArtConceptDict.Add(74807, "DDI");
            RevArtConceptDict.Add(163820, "SQV");

            // newsq
            RevArtConceptDict.Add(163513, "AZT/3TC/RAL");
            RevArtConceptDict.Add(163707, "TDF+3TC+ETR");
        }
        private static void loadArtDosage()
        {
            ArtDosageDict.Add("TAF/FTC/DTG", "25/200/50");
            ArtDosageDict.Add("TDF/3TC/EFV", "300/300/600");
            ArtDosageDict.Add("TDF/FTC/EFV", "300/200/600");
            ArtDosageDict.Add("AZT/3TC/EFV", "300/300/600");
            ArtDosageDict.Add("AZT/3TC/NVP", "300/300/200");
            ArtDosageDict.Add("ABC/3TC/EFV", "300/300/400");
            ArtDosageDict.Add("TDF/FTC/DTG", "300/200/50");
            ArtDosageDict.Add("TDF/3TC/DTG", "300/300/50");
            ArtDosageDict.Add("ABC/FTC/EFV", "300/200/600");
            ArtDosageDict.Add("ABC/3TC/DTG", "300/300/50");
            ArtDosageDict.Add("ABC/FTC/DTG", "300/200/50");
            ArtDosageDict.Add("ABC/3TC/NVP", "300/300/200");
            ArtDosageDict.Add("ABC/FTC/NVP", "300/200/200");
            ArtDosageDict.Add("TDF/3TC/NVP", "300/300/200");
            ArtDosageDict.Add("TDF/FTC/NVP", "300/200/200");
            ArtDosageDict.Add("d4T/3TC/NVP", "300/300/200");
            ArtDosageDict.Add("d4T/3TC/EFV", "300/300/600");
            ArtDosageDict.Add("AZT/3TC/ABC", "300/300/300");
            ArtDosageDict.Add("AZT/3TC+DTG", "300/300+50");
            ArtDosageDict.Add("TDF+3TC+ABC", "300/300/300");
            ArtDosageDict.Add("TDF+AZT+3TC", "300/300/300");
            ArtDosageDict.Add("TDF+AZT+EFV", "300/300/600");
            ArtDosageDict.Add("d4T/3TC+TDF", "300/300/300");
            ArtDosageDict.Add("AZT+3TC+EFV+TDF", "300/300/600/300");
            ArtDosageDict.Add("d4T/3TC/ABC", "300/300/300");
            ArtDosageDict.Add("ddi/3TC/ABC", "300/300/300");
            ArtDosageDict.Add("AZT/3TC/LPV/r", "300/300/200/50");
            ArtDosageDict.Add("TDF/FTC/LPV/r", "300/200/200/50");
            ArtDosageDict.Add("TDF/3TC/LPV/r", "300/300/200/50");
            ArtDosageDict.Add("TDF/ABC/LPV/r", "300/300/200/50");
            ArtDosageDict.Add("ABC/3TC/LPV/r", "300/300/200/50");
            ArtDosageDict.Add("ABC/3TC/ATV/r", "300/300/300/50");
            ArtDosageDict.Add("AZT/3TC/ATV/r", "300/300/300/50");
            ArtDosageDict.Add("TDF/3TC/ATV/r", "300/300/300/50");
            ArtDosageDict.Add("LPV/r/RAL", "400/50");
            ArtDosageDict.Add("ABC+3TC+TDF+EFV", "300/300/300/600");
            ArtDosageDict.Add("ABC+AZT+3TC+LPV/r", "300/300/300/200/50");
            ArtDosageDict.Add("RAL+ETR+LPV/r", "50/300/200/50");
            ArtDosageDict.Add("TDF+3TC+EFV+ABC", "300/300/600/300");
            ArtDosageDict.Add("TDF+ABC+3TC+LPV/r", "300/300/300/200/50");
            ArtDosageDict.Add("TDF+AZT+3TC+ATV/r", "300/300/300/300/100");
            ArtDosageDict.Add("TDF+d4T+3TC+LPV/r", "300/300/300/200/50");
            ArtDosageDict.Add("TDF+FTC+LPV/r+EFV", "300/200/400/600");
            ArtDosageDict.Add("TDF+AZT+3TC+LPV/r", "300/300/300/200/50");
            ArtDosageDict.Add("AZT/TDF/3TC/LPV/r", "300/300/300/200/50");
            ArtDosageDict.Add("ABC+DDI+LPV/r", "300/300/200/50");
            ArtDosageDict.Add("d4T+3TC+LPV/r", "300/300/200/50");
            ArtDosageDict.Add("d4T/3TC/LPV/r", "300/300/200/50");
            ArtDosageDict.Add("ddi/TDF/LPV/r", "300/300/200/50");
            ArtDosageDict.Add("AZT/3TC+DDI+ATV/r", "300/300/400/300/50");

            //MSF Legacy
            ArtDosageDict.Add("3TC/AZT/DDI/RTV/SQV", "300/300/400/400/400");
            ArtDosageDict.Add("3TC/AZT/DDI/LPV/r", "300/300/400/200/50");
            ArtDosageDict.Add("3TC/AZT/DDI/EFV", "300/300/250/600");
            ArtDosageDict.Add("3TC/AZT/DDI", "300/300/250");
            ArtDosageDict.Add("3TC/AZT/DDI/NVP", "300/300/250/200");

            ArtDosageDict.Add("TDF/3TC", "300/300");
            ArtDosageDict.Add("TDF", "300");
            ArtDosageDict.Add("3TC", "300");
            ArtDosageDict.Add("EFV", "600");
            ArtDosageDict.Add("FTC", "200");
            ArtDosageDict.Add("TDF/FTC", "300/200");
            ArtDosageDict.Add("AZT/3TC", "300/300");
            ArtDosageDict.Add("AZT", "300");
            ArtDosageDict.Add("ABC/3TC", "300/300");
            ArtDosageDict.Add("ABC", "300");
            ArtDosageDict.Add("DTG", "50");
            ArtDosageDict.Add("d4T/3TC", "300/300");
            ArtDosageDict.Add("NVP", "200");
            ArtDosageDict.Add("LPV/r", "200/50");
            ArtDosageDict.Add("ATV", "ATV");
            ArtDosageDict.Add("ATV/r", "300/100");
            ArtDosageDict.Add("RAL", "300");
            ArtDosageDict.Add("DRV/r", "600/100");
            ArtDosageDict.Add("d4T", "300");
            ArtDosageDict.Add("ETR", "200");
            ArtDosageDict.Add("RTV", "100");
            ArtDosageDict.Add("TAF", "25");
            ArtDosageDict.Add("DRV", "600");
            ArtDosageDict.Add("DDI", "300");
            ArtDosageDict.Add("SQV", "400");
        }
        private static void loadArtAltDosage()
        {
            ArtAltDosageDict.Add("DRV/r", "800/100");
            ArtAltDosageDict.Add("TDF/3TC/EFV", "300/300/400");
            ArtAltDosageDict.Add("TDF/FTC/EFV", "300/200/400");
            ArtAltDosageDict.Add("AZT/3TC/EFV", "300/300/400");
            ArtAltDosageDict.Add("ABC/3TC/EFV", "300/300/400");
            ArtAltDosageDict.Add("ABC/FTC/EFV", "300/200/400");
            ArtAltDosageDict.Add("d4T/3TC/EFV", "300/300/400");
            ArtAltDosageDict.Add("TDF+AZT+EFV", "300/300/400");
            ArtAltDosageDict.Add("AZT+3TC+EFV+TDF", "300/300/400/300");
            ArtAltDosageDict.Add("ABC+3TC+TDF+EFV", "300/300/300/400");
            ArtAltDosageDict.Add("TDF+3TC+EFV+ABC", "300/300/400/300");
            ArtAltDosageDict.Add("TDF+FTC+LPV/r+EFV", "300/200/400/400");
            ArtAltDosageDict.Add("EFV", "400");
        }
        #endregion

        public static ArtRegimenModel checkArtRegimen(Int32 ArtDrug, bool isChildArt, Dictionary<string,string> selectedList)
        {
            Dictionary<string, string> doseDic = new Dictionary<string, string>();
            if (isChildArt)
            {
                doseDic = ArtChildSingleDoseDic;
            }
            else
            {
                doseDic = ArtSingleDoseDic;
            }

            var data = new ArtRegimenModel();
            if (ArtCommentMap.ContainsKey(ArtDrug))
            {
                data.Tab = 1;
                data.Art1 = ArtCommentMap[ArtDrug];
                data.Dose1 = CalculateMultipleDose(data.Art1, selectedList, doseDic);
            }
            // X'ple Combination
            else
            {
                // first drug
                var tab1 = CheckTabs(ArtDrug);
                if (tab1 > 0)
                {
                    data.Tab++;
                    data.Art1 = ArtCommentMap[tab1];
                    data.Dose1 = CalculateMultipleDose(data.Art1, selectedList, doseDic);
                }
                
                // second drug
                if ((tab1 ^ ArtDrug) > 0)
                {
                    ArtDrug = tab1 ^ ArtDrug;
                    var tab2 = CheckTabs(ArtDrug);
                    if (tab2 > 0)
                    {
                        data.Tab++;
                        data.Art2 = ArtCommentMap[tab2];
                        data.Dose2 = CalculateMultipleDose(data.Art2, selectedList, doseDic);
                    }

                    // Third drug
                    if ((tab2 ^ ArtDrug) > 0)
                    {
                        ArtDrug = tab2 ^ ArtDrug;
                        var tab3 = CheckTabs(ArtDrug);
                        if (tab3 > 0)
                        {
                            data.Tab++;
                            data.Art3 = ArtCommentMap[tab3];
                            data.Dose3 = CalculateMultipleDose(data.Art3, selectedList, doseDic);
                        }

                        // Fourth drug
                        if ((tab3 ^ ArtDrug) > 0)
                        {
                            ArtDrug = tab3 ^ ArtDrug;
                            var tab4 = CheckTabs(ArtDrug);
                            if (tab4 > 0)
                            {
                                data.Tab++;
                                data.Art4 = ArtCommentMap[tab4];
                                data.Dose4 = CalculateMultipleDose(data.Art4, selectedList, doseDic);
                            }

                            if ((tab4 ^ ArtDrug) > 0)
                            {
                                ArtDrug = tab4 ^ ArtDrug;
                                var tab5 = CheckTabs(ArtDrug);
                                if (tab5 > 0)
                                {
                                    data.Tab++;
                                    data.Art5 = ArtCommentMap[tab5];
                                    data.Dose5 = CalculateMultipleDose(data.Art5, selectedList, doseDic);
                                }
                            }
                        }                        
                    }
                }
            }
            return data;
        }

        private static string CalculateMultipleDose(string combineArt, Dictionary<string, string> selectedList,Dictionary<string, string> doseDic)
        {
            string combineDose = "";
            var updateArt = combineArt.Replace("LPV/r", "LPV_r").Replace("ATV/r", "ATV_r").Replace("DRV/r", "DRV_r");
            var artArr = updateArt.Split(new Char[] { '+', '/' });

            int count = 0;
            if (artArr.Length > 0)
            {
                foreach (var art in artArr)
                {
                    foreach (var kk in selectedList.Keys)
                    {
                        if (kk.Contains(art.Replace("LPV_r", "LPV/r").Replace("ATV_r", "ATV/r").Replace("DRV_r", "DRV/r")) && doseDic.ContainsKey(kk))
                        {
                            if (count > 0)
                                combineDose = string.Concat(combineDose, "/", doseDic[kk]);
                            else combineDose = doseDic[kk];
                            break;
                        }
                    }
                    count++;
                }
            }
            else
            {
                foreach (var kk in selectedList.Keys)
                {
                    if (kk.Contains(combineArt) && doseDic.ContainsKey(kk))
                    {
                        combineDose = doseDic[kk];
                        break;
                    }
                }
            }
            return combineDose;
        }

        private static Int32 CheckTabs(Int32 ArtDrug)
        {
            foreach(var drug in ArtCommentMap.Keys)
            {
                if ((ArtDrug & drug) == drug)
                    return drug;
            }
            return 0;
        }

        public const int ART_PRE = 1;
        public const int ART_Tx = 2;
        public const int ART_SUB = 3;
        public const int ART_SWITCH = 4;
        public const int ART_STOP = 5;
        public const int ART_RESTART = 6;
        public const int ART_RESTART_SUB = 7;
        public const int ART_RESTART_SWITCH = 8;
        public const int PATIENT_OUTCOMES = 9;

        public static int GetARTType(PsiArtStatusModel art)
        {
            int type = GlobalVars.PsiArtStatus[art.status];

            if (type == ART_Tx || type == ART_SUB || type == ART_SWITCH && (art.note != null && art.note != "" && art.note.Equals("Restart")))
                type = ART_RESTART;
            switch (type)
            {
                case ART_PRE:
                    return type;
                case ART_RESTART:
                    return ART_RESTART;
                case ART_Tx:
                    return type;
                case ART_SUB:
                    return type;
                case ART_SWITCH:
                    return type;
                case PATIENT_OUTCOMES:
                    if (GlobalVars.PsiPatientOutcomes[art.statusDetail] == ART_STOP)
                        return ART_STOP;
                    return 0;
            }
            return 0;
        }
    }
}
