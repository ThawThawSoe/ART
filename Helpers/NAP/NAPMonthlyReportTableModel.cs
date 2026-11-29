using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenMRSLite.Helpers.NAP
{
    public class NAPMonthlyReportTableModel
    {
        // No.1
        public List<NAPReportDataModel> ptEnroll_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptEnroll_F { get; set; } = new List<NAPReportDataModel>();

        // No.2
        public List<NAPReportDataModel> ptOI_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptOI_F { get; set; } = new List<NAPReportDataModel>();

        // No.3
        public List<NAPReportDataModel> ptWaiting_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptWaiting_F { get; set; } = new List<NAPReportDataModel>();

        // No.4.1
        public List<NAPReportDataModel> ptOnART_StartOfMonth_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptOnART_StartOfMonth_F { get; set; } = new List<NAPReportDataModel>();

        // No.4.2
        public List<NAPReportDataModel> ptInitiate_ART_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptInitiate_ART_F { get; set; } = new List<NAPReportDataModel>();

        // No.4.3
        public List<NAPReportDataModel> ptTransferIn_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptTransferIn_F { get; set; } = new List<NAPReportDataModel>();

        // No.4.4
        public List<NAPReportDataModel> ptReEntry_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptReEntry_F { get; set; } = new List<NAPReportDataModel>();

        // No.4.5 = 4.1+4.2+4.3+4.4
        public List<NAPReportDataModel> ptTotalOnART_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptTotalOnART_F { get; set; } = new List<NAPReportDataModel>();

        // No.5.1
        public List<NAPReportDataModel> ptDeath_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptDeath_F { get; set; } = new List<NAPReportDataModel>();

        // No.5.2
        public List<NAPReportDataModel> ptTransferOut_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptTransferOut_F { get; set; } = new List<NAPReportDataModel>();

        // No.5.3
        public List<NAPReportDataModel> ptLFU_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptLFU_F { get; set; } = new List<NAPReportDataModel>();

        // No.5.4
        public List<NAPReportDataModel> ptStop_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptStop_F { get; set; } = new List<NAPReportDataModel>();

        // No.5.5
        public List<NAPReportDataModel> ptOnART_EndOfMonth_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptOnART_EndOfMonth_F { get; set; } = new List<NAPReportDataModel>();

        // No.5.5.1
        public List<NAPReportDataModel> ptFirstLine_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptFirstLine_F { get; set; } = new List<NAPReportDataModel>();

        // No.5.5.2
        public List<NAPReportDataModel> ptSubFirstLine_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptSubFirstLine_F { get; set; } = new List<NAPReportDataModel>();

        // No.5.5.3
        public List<NAPReportDataModel> ptSwitchSecondLine_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptSwitchSecondLine_F { get; set; } = new List<NAPReportDataModel>();

        // No.5.5.4
        public List<NAPReportDataModel> ptSwitchThirdLine_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptSwitchThirdLine_F { get; set; } = new List<NAPReportDataModel>();

        // No.6.2
        public List<NAPReportDataModel> ptTotalTBTx_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptTotalTBTx_F { get; set; } = new List<NAPReportDataModel>();

        // No.7.1
        public List<NAPReportDataModel> ptTotalAdherence_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptTotalAdherence_F { get; set; } = new List<NAPReportDataModel>();

        // No.7.2.1
        public List<NAPReportDataModel> ptAdherence_95_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptAdherence_95_F { get; set; } = new List<NAPReportDataModel>();

        // No.7.2.2
        public List<NAPReportDataModel> ptAdherence_80_95_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptAdherence_80_95_F { get; set; } = new List<NAPReportDataModel>();

        // No.7.2.3
        public List<NAPReportDataModel> ptAdherence_80_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptAdherence_80_F { get; set; } = new List<NAPReportDataModel>();

        // No.8
        public List<NAPReportDataModel> ptRiskFx_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptRiskFx_F { get; set; } = new List<NAPReportDataModel>();

        // No.9.1
        public List<NAPReportDataModel> ptCD4Tested_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptCD4Tested_F { get; set; } = new List<NAPReportDataModel>();

        // New Reports
        // Prison
        public List<NAPReportDataModel> ptPrison_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptPrison_F { get; set; } = new List<NAPReportDataModel>();

        public List<NAPReportDataModel> ptHBV_test_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptHBV_test_F { get; set; } = new List<NAPReportDataModel>();

        public List<NAPReportDataModel> ptHBV_pos_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptHBV_pos_F { get; set; } = new List<NAPReportDataModel>();

        public List<NAPReportDataModel> ptHCV_test_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptHCV_test_F { get; set; } = new List<NAPReportDataModel>();

        public List<NAPReportDataModel> ptHCV_pos_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptHCV_pos_F { get; set; } = new List<NAPReportDataModel>();

        public List<NAPReportDataModel> ptVL_result_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptVL_result_F { get; set; } = new List<NAPReportDataModel>();

        public List<NAPReportDataModel> ptVL_1000_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptVL_1000_F { get; set; } = new List<NAPReportDataModel>();

        public List<NAPReportDataModel> ptVL_no_detect_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptVL_no_detect_F { get; set; } = new List<NAPReportDataModel>();

        // OIs
        public List<NAPReportDataModel> ptOI_1_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptOI_1_F { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptOI_2_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptOI_2_F { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptOI_3_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptOI_3_F { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptOI_4_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptOI_4_F { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptOI_5_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptOI_5_F { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptOI_6_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptOI_6_F { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptOI_7_M { get; set; } = new List<NAPReportDataModel>();
        public List<NAPReportDataModel> ptOI_7_F { get; set; } = new List<NAPReportDataModel>();

        #region Drugs Dictionary
        // No.10
        public List<NAPReportDataModel> ptDrugs { get; set; } = new List<NAPReportDataModel>();
        public Dictionary<string, int> drugGroup { get; set; } = new Dictionary<string, int>
        {
            // First Line
            { "TDF+3TC+EFV", 0 },
            { "TDF+3TC+DTG", 0 }, //duplicate
            { "TAF+3TC+DTG", 0 },
            { "ABC+3TC+EFV", 0 },
            { "ABC+3TC+DTG", 0 }, //duplicate
            { "AZT+3TC+EFV", 0 },
            { "ABC+3TC+EFV+TDF", 0 },
            { "AZT+3TC+EFV+TDF", 0 },
            { "AZT+3TC+ABC", 0 },
            { "AZT+3TC+TDF", 0 },
            { "AZT+3TC+DTG", 0 },
            { "Others_1", 0 },
            
            // Second Line
            { "TDF+3TC+LPV/r", 0 },
            { "AZT+3TC+LPV/r", 0 },
            { "ABC+3TC+LPV/r", 0 },
            { "TDF+3TC+ATV/r", 0 },
            { "AZT+3TC+ATV/r", 0 },
            { "ABC+3TC+ATV/r", 0 },
            
            { "AZT+3TC+LPV/r+TDF", 0 },
            { "AZT+3TC+LPV/r+ABC", 0 },
            { "AZT+3TC+ATV/r+TDF", 0 },
            { "AZT+3TC+ATV/r+ABC", 0 },
            { "ABC+3TC+LPV/r+TDF", 0 },
            { "ABC+3TC+ATV/r+TDF", 0 },
            { "AZT+3TC+DTG_2", 0 },
            { "ABC+3TC+DTG_2", 0 },
            { "TDF+3TC+DTG_2", 0 },
            { "Others_2", 0 },

            // Third Line
            { "DTG+3TC+DRV+RTV", 0 },
            { "DTG+TDF+3TC+DRV+RTV", 0 },
            { "DTG+3TC+DRV+RTV+EFV", 0 },
            { "Others_3", 0 },
        };
        #endregion

        #region CONST VARs
        const int MALE = 1;
        const int FEMALE = 2;

        public const int LINE_1 = 1;
        public const int LINE_1000 = 1000;
        public const int LINE_2 = 2;
        public const int LINE_3_1 = 4;
        public const int LINE_3_2 = 5;
        public const int LINE_3_3 = 6;
        public const int LINE_3_4 = 7;
        public const int LINE_3_5 = 88;
        public const int LINE_4_1 = 8;
        public const int LINE_4_2 = 9;
        public const int LINE_4_3 = 10;
        public const int LINE_4_4 = 11;
        public const int LINE_4_5 = 99;
        public const int LINE_4_5_1 = 12;
        public const int LINE_4_5_2 = 13;
        public const int LINE_4_5_3 = 14;
        public const int LINE_4_5_4 = 15;
        public const int LINE_6_1 = 16;
        public const int LINE_6_2 = 17;
        public const int LINE_5_1 = 18;
        public const int LINE_5_2_1 = 19;
        public const int LINE_5_2_2 = 20;
        public const int LINE_5_2_3 = 21;
        public const int LINE_8 = 22;
        public const int LINE_9_1 = 23;
        public const int LINE_9_2 = 24;
        public const int LINE_9_3 = 25;
        public const int LINE_9_4 = 26;
        public const int LINE_CD4 = 27;
        public const int LINE_PRISON = 28;
        public const int LINE_HBV_TEST = 29;
        public const int LINE_HBV_POS = 30;
        public const int LINE_HCV_TEST = 31;
        public const int LINE_HCV_POS = 32;
        public const int LINE_VL_RESULT = 33;
        public const int LINE_VL_1000 = 34;
        public const int LINE_VL_NO_DETECT = 35;
        public const int LINE_OI_1 = 36;
        public const int LINE_OI_2 = 37;
        public const int LINE_OI_3 = 38;
        public const int LINE_OI_4 = 39;
        public const int LINE_OI_5 = 40;
        public const int LINE_OI_6 = 41;
        public const int LINE_OI_7 = 42;

        #endregion

        // Group By Report Line
        public void groupGender(NAPReportDataModel pt, int Line)
        {
            switch(Line)
            {
                case LINE_1:
                    if (pt.ptGender == MALE)
                        ptEnroll_M.Add(pt);
                    else
                        ptEnroll_F.Add(pt);
                    break;

                case LINE_1000:
                    if (pt.ptGender == MALE)
                        ptOI_M.Add(pt);
                    else
                        ptOI_F.Add(pt);
                    break;
                case LINE_2:
                    if (pt.ptGender == MALE)
                        ptWaiting_M.Add(pt);
                    else
                        ptWaiting_F.Add(pt);
                    break;
                case LINE_3_1:
                    if (pt.ptGender == MALE)
                        ptOnART_StartOfMonth_M.Add(pt);
                    else
                        ptOnART_StartOfMonth_F.Add(pt);
                    break;
                case LINE_3_2:
                    if (pt.ptGender == MALE)
                        ptInitiate_ART_M.Add(pt);
                    else
                        ptInitiate_ART_F.Add(pt);
                    break;
                case LINE_3_3:
                    if (pt.ptGender == MALE)
                        ptTransferIn_M.Add(pt);
                    else
                        ptTransferIn_F.Add(pt);
                    break;
                case LINE_3_4:
                    if (pt.ptGender == MALE)
                        ptReEntry_M.Add(pt);
                    else
                        ptReEntry_F.Add(pt);
                    break;
                case LINE_3_5:
                    if (pt.ptGender == MALE)
                        ptTotalOnART_M.Add(pt);
                    else
                        ptTotalOnART_F.Add(pt);
                    break;
                case LINE_4_1:
                    if (pt.ptGender == MALE)
                        ptDeath_M.Add(pt);
                    else
                        ptDeath_F.Add(pt);
                    break;
                case LINE_4_2:
                    if (pt.ptGender == MALE)
                        ptTransferOut_M.Add(pt);
                    else
                        ptTransferOut_F.Add(pt);
                    break;
                case LINE_4_3:
                    if (pt.ptGender == MALE)
                        ptLFU_M.Add(pt);
                    else
                        ptLFU_F.Add(pt);
                    break;
                case LINE_4_4:
                    if (pt.ptGender == MALE)
                        ptStop_M.Add(pt);
                    else
                        ptStop_F.Add(pt);
                    break;
                case LINE_4_5:
                    if (pt.ptGender == MALE)
                        ptOnART_EndOfMonth_M.Add(pt);
                    else
                        ptOnART_EndOfMonth_F.Add(pt);
                    break;
                case LINE_4_5_1:
                    if (pt.ptGender == MALE)
                        ptFirstLine_M.Add(pt);
                    else
                        ptFirstLine_F.Add(pt);
                    break;
                case LINE_4_5_2:
                    if (pt.ptGender == MALE)
                        ptSubFirstLine_M.Add(pt);
                    else
                        ptSubFirstLine_F.Add(pt);
                    break;
                case LINE_4_5_3:
                    if (pt.ptGender == MALE)
                        ptSwitchSecondLine_M.Add(pt);
                    else
                        ptSwitchSecondLine_F.Add(pt);
                    break;
                case LINE_4_5_4:
                    if (pt.ptGender == MALE)
                        ptSwitchThirdLine_M.Add(pt);
                    else
                        ptSwitchThirdLine_F.Add(pt);
                    break;
                case LINE_9_2:
                    if (pt.ptGender == MALE)
                        ptTotalTBTx_M.Add(pt);
                    else
                        ptTotalTBTx_F.Add(pt);
                    break;
                case LINE_5_1:
                    if (pt.ptGender == MALE)
                        ptTotalAdherence_M.Add(pt);
                    else
                        ptTotalAdherence_F.Add(pt);
                    break;
                case LINE_5_2_1:
                    if (pt.ptGender == MALE)
                        ptAdherence_95_M.Add(pt);
                    else
                        ptAdherence_95_F.Add(pt);
                    break;
                case LINE_5_2_2:
                    if (pt.ptGender == MALE)
                        ptAdherence_80_95_M.Add(pt);
                    else
                        ptAdherence_80_95_F.Add(pt);
                    break;
                case LINE_5_2_3:
                    if (pt.ptGender == MALE)
                        ptAdherence_80_M.Add(pt);
                    else
                        ptAdherence_80_F.Add(pt);
                    break;
                case LINE_8:
                    if (pt.ptGender == MALE)
                        ptRiskFx_M.Add(pt);
                    else
                        ptRiskFx_F.Add(pt);
                    break;
                case LINE_CD4:
                    if (pt.ptGender == MALE)
                        ptCD4Tested_M.Add(pt);
                    else
                        ptCD4Tested_F.Add(pt);
                    break;

                case LINE_PRISON:
                    if (pt.ptGender == MALE)
                        ptPrison_M.Add(pt);
                    else
                        ptPrison_F.Add(pt);
                    break;

                case LINE_HBV_TEST:
                    if (pt.ptGender == MALE)
                        ptHBV_test_M.Add(pt);
                    else
                        ptHBV_test_F.Add(pt);
                    break;

                case LINE_HBV_POS:
                    if (pt.ptGender == MALE)
                        ptHBV_pos_M.Add(pt);
                    else
                        ptHBV_pos_F.Add(pt);
                    break;

                case LINE_HCV_TEST:
                    if (pt.ptGender == MALE)
                        ptHCV_test_M.Add(pt);
                    else
                        ptHCV_test_F.Add(pt);
                    break;

                case LINE_HCV_POS:
                    if (pt.ptGender == MALE)
                        ptHCV_pos_M.Add(pt);
                    else
                        ptHCV_pos_F.Add(pt);
                    break;

                case LINE_VL_RESULT:
                    if (pt.ptGender == MALE)
                        ptVL_result_M.Add(pt);
                    else
                        ptVL_result_F.Add(pt);
                    break;

                case LINE_VL_1000:
                    if (pt.ptGender == MALE)
                        ptVL_1000_M.Add(pt);
                    else
                        ptVL_1000_F.Add(pt);
                    break;

                case LINE_VL_NO_DETECT:
                    if (pt.ptGender == MALE)
                        ptVL_no_detect_M.Add(pt);
                    else
                        ptVL_no_detect_F.Add(pt);
                    break;

                case LINE_OI_1:
                    if (pt.ptGender == MALE)
                        ptOI_1_M.Add(pt);
                    else
                        ptOI_1_F.Add(pt);
                    break;
                case LINE_OI_2:
                    if (pt.ptGender == MALE)
                        ptOI_2_M.Add(pt);
                    else
                        ptOI_2_F.Add(pt);
                    break;
                case LINE_OI_3:
                    if (pt.ptGender == MALE)
                        ptOI_3_M.Add(pt);
                    else
                        ptOI_3_F.Add(pt);
                    break;
                case LINE_OI_4:
                    if (pt.ptGender == MALE)
                        ptOI_4_M.Add(pt);
                    else
                        ptOI_4_F.Add(pt);
                    break;
                case LINE_OI_5:
                    if (pt.ptGender == MALE)
                        ptOI_5_M.Add(pt);
                    else
                        ptOI_5_F.Add(pt);
                    break;
                case LINE_OI_6:
                    if (pt.ptGender == MALE)
                        ptOI_6_M.Add(pt);
                    else
                        ptOI_6_F.Add(pt);
                    break;
                case LINE_OI_7:
                    if (pt.ptGender == MALE)
                        ptOI_7_M.Add(pt);
                    else
                        ptOI_7_F.Add(pt);
                    break;
            }
        }

        // Regimen names the switch in groupDrugs recognises (keep in sync with its cases).
        private static readonly string[] KnownRegimens =
        {
            "TDF/3TC/EFV", "TDF/3TC+EFV", "TDF/3TC/DTG", "TDF/3TC+DTG", "3TC+DTG+TAF",
            "ABC/3TC/EFV", "ABC/3TC+EFV", "ABC/3TC/DTG", "ABC/3TC+DTG", "AZT/3TC/EFV", "AZT/3TC+EFV",
            "ABC+3TC+TDF+EFV", "AZT+3TC+EFV+TDF", "AZT/3TC/ABC", "AZT/3TC+ABC", "TDF+AZT+3TC",
            "AZT/3TC/DTG", "AZT/3TC+DTG",
            "TDF/3TC/LPV/r", "AZT/3TC/LPV/r", "ABC/3TC/LPV/r", "TDF/3TC/ATV/r", "AZT/3TC/ATV/r", "ABC/3TC/ATV/r",
            "TDF/3TC+LPV/r", "AZT/3TC+LPV/r", "ABC/3TC+LPV/r", "TDF/3TC+ATV/r", "AZT/3TC+ATV/r", "ABC/3TC+ATV/r",
            "TDF+AZT+3TC+LPV/r", "ABC+AZT+3TC+LPV/r", "TDF+AZT+3TC+ATV/r", "TDF+ABC+3TC+LPV/r",
        };

        // Drug-set key -> first known name with those drugs, e.g. "3TC+DTG+TDF" -> "TDF/3TC/DTG".
        private static readonly Dictionary<string, string> KnownRegimenByDrugs =
            KnownRegimens.GroupBy(RegimenDrugKey).ToDictionary(g => g.Key, g => g.First());

        // Order-independent key for a regimen; '/' and '+' both separate drugs, boosted drugs like "LPV/r" stay whole.
        private static string RegimenDrugKey(string regimen)
        {
            var drugs = regimen.Replace("LPV/r", "LPV_r").Replace("ATV/r", "ATV_r").Replace("DRV/r", "DRV_r")
                               .Split('+', '/')
                               .Select(d => d.Trim().ToUpperInvariant())
                               .Where(d => d.Length > 0)
                               .OrderBy(d => d, StringComparer.Ordinal);
            return string.Join("+", drugs);
        }

        /// <summary>
        /// Maps a regimen saved one drug per column (e.g. "TDF+3TC+DTG") to the name
        /// groupDrugs recognises (e.g. "TDF/3TC/DTG"). Unknown regimens are returned unchanged.
        /// </summary>
        private static string NormalizeRegimen(string regimen)
        {
            if (KnownRegimens.Contains(regimen)) return regimen;
            string known;
            return KnownRegimenByDrugs.TryGetValue(RegimenDrugKey(regimen), out known) ? known : regimen;
        }

        // Group By Drugs
        public void groupDrugs(NAPReportDataModel pt)
        {
            if (pt.currentRegimen.Length == 0)
                return;

            var regimen = NormalizeRegimen(pt.currentRegimen);
            switch(regimen)
            {
                // First Line
                case "TDF/3TC/EFV":
                    drugGroup["TDF+3TC+EFV"]++;
                    break;
                case "TDF/3TC+EFV":
                    drugGroup["TDF+3TC+EFV"]++;
                    break;
                case "TDF/3TC/DTG":
                    if (pt.artLine == 1)
                        drugGroup["TDF+3TC+DTG"]++;
                    else
                        drugGroup["TDF+3TC+DTG_2"]++;
                    break;
                case "TDF/3TC+DTG":
                    if (pt.artLine == 1)
                        drugGroup["TDF+3TC+DTG"]++;
                    else
                        drugGroup["TDF+3TC+DTG_2"]++;
                    break;
                case "3TC+DTG+TAF":
                    if (pt.artLine == 1)
                        drugGroup["TAF+3TC+DTG"]++;
                    else if (pt.artLine == 2)
                        drugGroup["Others_2"]++;
                    break;
                case "ABC/3TC/EFV":
                    if (pt.artLine == 1)
                        drugGroup["ABC+3TC+EFV"]++;
                    else if(pt.artLine == 2)
                        drugGroup["Others_2"]++;
                    break;
                case "ABC/3TC+EFV":
                    if (pt.artLine == 1)
                        drugGroup["ABC+3TC+EFV"]++;
                    else if (pt.artLine == 2)
                        drugGroup["Others_2"]++;
                    break;
                case "ABC/3TC/DTG":
                    if (pt.artLine == 1)
                        drugGroup["ABC+3TC+DTG"]++;
                    else
                        drugGroup["ABC+3TC+DTG_2"]++;
                    break;
                case "ABC/3TC+DTG":
                    if (pt.artLine == 1)
                        drugGroup["ABC+3TC+DTG"]++;
                    else
                        drugGroup["ABC+3TC+DTG_2"]++;
                    break;
                case "AZT/3TC/EFV":
                    drugGroup["AZT+3TC+EFV"]++;
                    break;
                case "AZT/3TC+EFV":
                    drugGroup["AZT+3TC+EFV"]++;
                    break;
                case "ABC+3TC+TDF+EFV":
                    drugGroup["ABC+3TC+EFV+TDF"]++;
                    break;
                case "AZT+3TC+EFV+TDF":
                    drugGroup["AZT+3TC+EFV+TDF"]++;
                    break;
                case "AZT/3TC/ABC":
                    drugGroup["AZT+3TC+ABC"]++;
                    break;
                case "AZT/3TC+ABC":
                    drugGroup["AZT+3TC+ABC"]++;
                    break;
                case "TDF+AZT+3TC":
                    drugGroup["AZT+3TC+TDF"]++;
                    break;
                case "AZT/3TC/DTG":
                    if (pt.artLine == 1)
                        drugGroup["AZT+3TC+DTG"]++;
                    else
                        drugGroup["AZT+3TC+DTG_2"]++;
                    break;
                case "AZT/3TC+DTG":
                    if (pt.artLine == 1)
                        drugGroup["AZT+3TC+DTG"]++;
                    else
                        drugGroup["AZT+3TC+DTG_2"]++;
                    break;
                // Second Line 
                case "TDF/3TC/LPV/r":
                    drugGroup["TDF+3TC+LPV/r"]++;
                    break;
                case "AZT/3TC/LPV/r":
                    drugGroup["AZT+3TC+LPV/r"]++;
                    break;
                case "ABC/3TC/LPV/r":
                    drugGroup["ABC+3TC+LPV/r"]++;
                    break;
                case "TDF/3TC/ATV/r":
                    drugGroup["TDF+3TC+ATV/r"]++;
                    break;
                case "AZT/3TC/ATV/r":
                    drugGroup["AZT+3TC+ATV/r"]++;
                    break;
                case "ABC/3TC/ATV/r":
                    drugGroup["ABC+3TC+ATV/r"]++;
                    break;

                case "TDF/3TC+LPV/r":
                    drugGroup["TDF+3TC+LPV/r"]++;
                    break;
                case "AZT/3TC+LPV/r":
                    drugGroup["AZT+3TC+LPV/r"]++;
                    break;
                case "ABC/3TC+LPV/r":
                    drugGroup["ABC+3TC+LPV/r"]++;
                    break;
                case "TDF/3TC+ATV/r":
                    drugGroup["TDF+3TC+ATV/r"]++;
                    break;
                case "AZT/3TC+ATV/r":
                    drugGroup["AZT+3TC+ATV/r"]++;
                    break;
                case "ABC/3TC+ATV/r":
                    drugGroup["ABC+3TC+ATV/r"]++;
                    break;
                case "TDF+AZT+3TC+LPV/r":
                    drugGroup["AZT+3TC+LPV/r+TDF"]++;
                    break;
                case "ABC+AZT+3TC+LPV/r":
                    drugGroup["AZT+3TC+LPV/r+ABC"]++;
                    break;
                case "TDF+AZT+3TC+ATV/r":
                    drugGroup["AZT+3TC+ATV/r+TDF"]++;
                    break;
                //AZT+3TC+ATV/r+ABC
                case "TDF+ABC+3TC+LPV/r":
                    drugGroup["ABC+3TC+LPV/r+TDF"]++;
                    break;
                //ABC+3TC+ATV/r+TDF
                //AZT+3TC+DTG
                // duplicate with first line
                /*case "ABC/3TC/DTG":
                    drugGroup["ABC+3TC+DTG"]++;
                    break;
                case "TDF/3TC/DTG":
                    drugGroup["TDF+3TC+DTG"] = drugGroup["TDF+3TC+DTG"] + 1;
                    break;*/
                // Others

                // Third Line
                //DTG+3TC+DRV+RTV
                //DTG+TDF+3TC+DRV+RTV
                //DTG+3TC+DRV+RTV+EFV
                //Other(3rd line regimen)
                default:
                    if (pt.artLine == 1)
                        drugGroup["Others_1"]++;
                    else if (pt.artLine == 2)
                        drugGroup["Others_2"]++;
                    else
                        drugGroup["Others_3"]++;
                    break;
            }
            ptDrugs.Add(pt);
        }
    }
}
