using OfficeOpenXml;
using OpenMRSLite.DAL;
using OpenMRSLite.Models.Local;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;

namespace OpenMRSLite.Helpers.NAP
{
    public class NAPMonthlyReport
    {
        private string outputFileName;
        private int month;
        private int year;
        private string siteName;

        const int Male = 1;
        const int Female = 2;

        private DateTime startDt;
        private DateTime endDt;

        public NAPMonthlyReport(string fileName, int month, int year, string siteName = "")
        {
            this.outputFileName = fileName;
            this.month = month;
            this.year = year;
            this.siteName = siteName;
            this.startDt = new DateTime(this.year, this.month, 1);
            this.endDt = new DateTime(startDt.AddMonths(1).Year, startDt.AddMonths(1).Month, 1);
        }
        public void generateReport()
        {
            try
            {
                save(GetReportTable());
                MessageBox.Show("NAP Monthly Report is successfully exported.", "Export Report");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Monthly Report Error");
            }
        }

        internal NAPMonthlyReportTableModel GetReportTable()
        {
            return getReportTableData(getPtList());
        }

        private bool save(NAPMonthlyReportTableModel table)
        {
            string templatePath = "./ReportForMonthly.xlsx";
            FileInfo fi = new FileInfo(templatePath);
            if (!File.Exists(templatePath))
                return false;

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var p = new ExcelPackage(fi))
            {
                var wb = p.Workbook;
                ExcelWorksheet rp = wb.Worksheets["Monthly_Report"];

                if (GlobalConst.MultipleSite)
                    rp.Cells[3, 6].Value = siteName;
                else
                    rp.Cells[3, 6].Value = GlobalConst.SiteName;

                rp.Cells[8, 5].Value = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(this.month);
                rp.Cells[8, 8].Value = this.year;

                rp.Cells[11, 11].Value = table.ptEnroll_M.Count;
                rp.Cells[11, 12].Value = table.ptEnroll_F.Count;
                rp.Cells[11, 13].Value = table.ptEnroll_M.Count + table.ptEnroll_F.Count;
                addDetailSheet(wb, "No.1", table.ptEnroll_M, table.ptEnroll_F);

                //rp.Cells[12, 7].Value = table.ptOI_M.Count;
                //rp.Cells[12, 8].Value = table.ptOI_F.Count;
                //rp.Cells[12, 9].Value = table.ptOI_M.Count + table.ptOI_F.Count;
                //addDetailSheet(wb, "No.2", table.ptOI_M, table.ptOI_F);

                rp.Cells[12, 11].Value = table.ptWaiting_M.Count;
                rp.Cells[12, 12].Value = table.ptWaiting_F.Count;
                rp.Cells[12, 13].Value = table.ptWaiting_M.Count + table.ptWaiting_F.Count;
                addDetailSheet(wb, "No.2", table.ptWaiting_M, table.ptWaiting_F);

                rp.Cells[14, 11].Value = table.ptOnART_StartOfMonth_M.Count;
                rp.Cells[14, 12].Value = table.ptOnART_StartOfMonth_F.Count;
                rp.Cells[14, 13].Value = table.ptOnART_StartOfMonth_M.Count + table.ptOnART_StartOfMonth_F.Count;
                addDetailSheet(wb, "No.3.1", table.ptOnART_StartOfMonth_M, table.ptOnART_StartOfMonth_F);

                rp.Cells[15, 11].Value = table.ptInitiate_ART_M.Count;
                rp.Cells[15, 12].Value = table.ptInitiate_ART_F.Count;
                rp.Cells[15, 13].Value = table.ptInitiate_ART_M.Count + table.ptInitiate_ART_F.Count;
                addDetailSheet(wb, "No.3.2", table.ptInitiate_ART_M, table.ptInitiate_ART_F);

                rp.Cells[16, 11].Value = table.ptTransferIn_M.Count;
                rp.Cells[16, 12].Value = table.ptTransferIn_F.Count;
                rp.Cells[16, 13].Value = table.ptTransferIn_M.Count + table.ptTransferIn_F.Count;
                addDetailSheet(wb, "No.3.3", table.ptTransferIn_M, table.ptTransferIn_F);

                rp.Cells[17, 11].Value = table.ptReEntry_M.Count;
                rp.Cells[17, 12].Value = table.ptReEntry_F.Count;
                rp.Cells[17, 13].Value = table.ptReEntry_M.Count + table.ptReEntry_F.Count;
                addDetailSheet(wb, "No.3.4", table.ptReEntry_M, table.ptReEntry_F);

                rp.Cells[19, 11].Value = table.ptDeath_M.Count;
                rp.Cells[19, 12].Value = table.ptDeath_F.Count;
                rp.Cells[19, 13].Value = table.ptDeath_M.Count + table.ptDeath_F.Count;
                addDetailSheet(wb, "No.4.1", table.ptDeath_M, table.ptDeath_F);

                rp.Cells[20, 11].Value = table.ptTransferOut_M.Count;
                rp.Cells[20, 12].Value = table.ptTransferOut_F.Count;
                rp.Cells[20, 13].Value = table.ptTransferOut_M.Count + table.ptTransferOut_F.Count;
                addDetailSheet(wb, "No.4.2", table.ptTransferOut_M, table.ptTransferOut_F);

                rp.Cells[21, 11].Value = table.ptLFU_M.Count;
                rp.Cells[21, 12].Value = table.ptLFU_F.Count;
                rp.Cells[21, 13].Value = table.ptLFU_M.Count + table.ptLFU_F.Count;
                addDetailSheet(wb, "No.4.3", table.ptLFU_M, table.ptLFU_F);

                rp.Cells[22, 11].Value = table.ptStop_M.Count;
                rp.Cells[22, 12].Value = table.ptStop_F.Count;
                rp.Cells[22, 13].Value = table.ptStop_M.Count + table.ptStop_F.Count;
                addDetailSheet(wb, "No.4.4", table.ptStop_M, table.ptStop_F);

                rp.Cells[23, 11].Value = table.ptOnART_EndOfMonth_M.Count;
                rp.Cells[23, 12].Value = table.ptOnART_EndOfMonth_F.Count;
                rp.Cells[23, 13].Value = table.ptOnART_EndOfMonth_M.Count + table.ptOnART_EndOfMonth_F.Count;
                addDetailSheet(wb, "No.4.5", table.ptOnART_EndOfMonth_M, table.ptOnART_EndOfMonth_F);

                rp.Cells[24, 11].Value = table.ptFirstLine_M.Count;
                rp.Cells[24, 12].Value = table.ptFirstLine_F.Count;
                rp.Cells[24, 13].Value = table.ptFirstLine_M.Count + table.ptFirstLine_F.Count;
                addDetailSheet(wb, "No.4.5.1", table.ptFirstLine_M, table.ptFirstLine_F);

                rp.Cells[25, 11].Value = table.ptSwitchSecondLine_M.Count;
                rp.Cells[25, 12].Value = table.ptSwitchSecondLine_F.Count;
                rp.Cells[25, 13].Value = table.ptSwitchSecondLine_M.Count + table.ptSwitchSecondLine_F.Count;
                addDetailSheet(wb, "No.4.5.2", table.ptSwitchSecondLine_M, table.ptSwitchSecondLine_F);

                rp.Cells[26, 11].Value = table.ptSwitchThirdLine_M.Count;
                rp.Cells[26, 12].Value = table.ptSwitchThirdLine_F.Count;
                rp.Cells[26, 13].Value = table.ptSwitchThirdLine_M.Count + table.ptSwitchThirdLine_F.Count;
                addDetailSheet(wb, "No.4.5.3", table.ptSwitchThirdLine_M, table.ptSwitchThirdLine_F);

                List<NAPReportDataModel> adPts = new List<NAPReportDataModel>();
                rp.Cells[29, 13].Value = table.ptTotalAdherence_M.Count + table.ptTotalAdherence_F.Count;

                //rp.Cells[38, 7].Value = table.ptAdherence_95_M.Count;
                //rp.Cells[38, 8].Value = table.ptAdherence_95_F.Count;
                rp.Cells[31, 13].Value = table.ptAdherence_95_M.Count + table.ptAdherence_95_F.Count;
                adPts.AddRange(table.ptAdherence_95_M);
                adPts.AddRange(table.ptAdherence_95_F);

                //rp.Cells[39, 7].Value = table.ptAdherence_80_95_M.Count;
                //rp.Cells[39, 8].Value = table.ptAdherence_80_95_F.Count;
                rp.Cells[32, 13].Value = table.ptAdherence_80_95_M.Count + table.ptAdherence_80_95_F.Count;
                adPts.AddRange(table.ptAdherence_80_95_M);
                adPts.AddRange(table.ptAdherence_80_95_F);

                //rp.Cells[40, 7].Value = table.ptAdherence_80_M.Count;
                //rp.Cells[40, 8].Value = table.ptAdherence_80_F.Count;
                rp.Cells[33, 13].Value = table.ptAdherence_80_M.Count + table.ptAdherence_80_F.Count;
                adPts.AddRange(table.ptAdherence_80_M);
                adPts.AddRange(table.ptAdherence_80_F);
                addDetailSheet(wb, "No.5", adPts, new List<NAPReportDataModel>());

                // Risk Factors
                List<NAPReportDataModel> riskPts = new List<NAPReportDataModel>();
                riskPts.AddRange(table.ptRiskFx_M);
                riskPts.AddRange(table.ptRiskFx_F);

                var risk1_M = table.ptRiskFx_M.Where(x => x.riskFx == 1).ToList();
                var risk1_F = table.ptRiskFx_F.Where(x => x.riskFx == 1).ToList();
                rp.Cells[36, 6].Value = risk1_M.Count;
                rp.Cells[37, 6].Value = risk1_F.Count;
                addDetailSheet(wb, "No.6.1", risk1_M, risk1_F);

                var risk2_M = table.ptRiskFx_M.Where(x => x.riskFx == 2).ToList();
                var risk2_F = table.ptRiskFx_F.Where(x => x.riskFx == 2).ToList();
                rp.Cells[36, 7].Value = risk2_M.Count;
                rp.Cells[37, 7].Value = risk2_F.Count;
                addDetailSheet(wb, "No.6.2", risk2_M, risk2_F);

                var risk3_M = table.ptRiskFx_M.Where(x => x.riskFx == 4).ToList();
                var risk3_F = table.ptRiskFx_F.Where(x => x.riskFx == 4).ToList();
                rp.Cells[36, 8].Value = risk3_M.Count;
                rp.Cells[37, 8].Value = risk3_F.Count;
                addDetailSheet(wb, "No.6.3", risk3_M, risk3_F);

                var risk4_M = table.ptRiskFx_M.Where(x => x.riskFx == 8).ToList();
                var risk4_F = table.ptRiskFx_F.Where(x => x.riskFx == 8).ToList();
                rp.Cells[36, 9].Value = risk4_M.Count;
                rp.Cells[37, 9].Value = risk4_F.Count;
                addDetailSheet(wb, "No.6.4", risk4_M, risk4_F);

                var risk5_M = table.ptRiskFx_M.Where(x => x.riskFx == 16).ToList();
                var risk5_F = table.ptRiskFx_F.Where(x => x.riskFx == 16).ToList();
                rp.Cells[36, 10].Value = risk5_M.Count;
                rp.Cells[37, 10].Value = risk5_F.Count;
                addDetailSheet(wb, "No.6.5", risk5_M, risk5_F);

                riskPts.AddRange(table.ptRiskFx_M);
                riskPts.AddRange(table.ptRiskFx_F);

                var risk6_M = table.ptRiskFx_M.Where(x => x.riskFx2 > 0).ToList();
                var risk6_F = table.ptRiskFx_F.Where(x => x.riskFx2 > 0).ToList();
                rp.Cells[36, 11].Value = risk6_M.Count;
                rp.Cells[37, 11].Value = risk6_F.Count;
                addDetailSheet(wb, "No.6.6", risk6_M, risk6_F);


                rp.Cells[40, 11].Value = table.ptPrison_M.Count;
                rp.Cells[40, 12].Value = table.ptPrison_F.Count;
                rp.Cells[40, 13].Value = table.ptPrison_M.Count + table.ptPrison_F.Count;
                addDetailSheet(wb, "No.7", table.ptPrison_M, table.ptPrison_F);

                // Lab
                rp.Cells[43, 11].Value = table.ptHBV_test_M.Count;
                rp.Cells[43, 12].Value = table.ptHBV_test_F.Count;
                rp.Cells[43, 13].Value = table.ptHBV_test_M.Count + table.ptHBV_test_F.Count;
                addDetailSheet(wb, "No.8.1", table.ptHBV_test_M, table.ptHBV_test_F);

                rp.Cells[44, 11].Value = table.ptHBV_pos_M.Count;
                rp.Cells[44, 12].Value = table.ptHBV_pos_F.Count;
                rp.Cells[44, 13].Value = table.ptHBV_pos_M.Count + table.ptHBV_pos_F.Count;
                addDetailSheet(wb, "No.8.1.1", table.ptHBV_pos_M, table.ptHBV_pos_F);

                rp.Cells[45, 11].Value = table.ptHCV_test_M.Count;
                rp.Cells[45, 12].Value = table.ptHCV_test_F.Count;
                rp.Cells[45, 13].Value = table.ptHCV_test_M.Count + table.ptHCV_test_F.Count;
                addDetailSheet(wb, "No.8.2", table.ptHCV_test_M, table.ptHCV_test_F);

                rp.Cells[46, 11].Value = table.ptHCV_pos_M.Count;
                rp.Cells[46, 12].Value = table.ptHCV_pos_F.Count;
                rp.Cells[46, 13].Value = table.ptHCV_pos_M.Count + table.ptHCV_pos_F.Count;
                addDetailSheet(wb, "No.8.2.1", table.ptHCV_pos_M, table.ptHCV_pos_F);

                rp.Cells[47, 11].Value = table.ptVL_result_M.Count;
                rp.Cells[47, 12].Value = table.ptVL_result_F.Count;
                rp.Cells[47, 13].Value = table.ptVL_result_M.Count + table.ptVL_result_F.Count;
                addDetailSheet(wb, "No.8.3", table.ptVL_result_M, table.ptVL_result_F);

                rp.Cells[48, 11].Value = table.ptVL_1000_M.Count;
                rp.Cells[48, 12].Value = table.ptVL_1000_F.Count;
                rp.Cells[48, 13].Value = table.ptVL_1000_M.Count + table.ptVL_1000_F.Count;
                addDetailSheet(wb, "No.8.3.1", table.ptVL_1000_M, table.ptVL_1000_F);

                rp.Cells[49, 11].Value = table.ptVL_no_detect_M.Count;
                rp.Cells[49, 12].Value = table.ptVL_no_detect_F.Count;
                rp.Cells[49, 13].Value = table.ptVL_no_detect_M.Count + table.ptVL_no_detect_F.Count;
                addDetailSheet(wb, "No.8.3.2", table.ptVL_no_detect_M, table.ptVL_no_detect_F);

                // OIs
                List<NAPReportDataModel> OiPts = new List<NAPReportDataModel>();
                rp.Cells[53, 6].Value = table.ptOI_1_M.Count;
                rp.Cells[54, 6].Value = table.ptOI_1_F.Count;
                OiPts.AddRange(table.ptOI_1_M);
                OiPts.AddRange(table.ptOI_1_F);

                rp.Cells[53, 7].Value = table.ptOI_2_M.Count;
                rp.Cells[54, 7].Value = table.ptOI_2_F.Count;
                OiPts.AddRange(table.ptOI_2_M);
                OiPts.AddRange(table.ptOI_2_F);

                rp.Cells[53, 8].Value = table.ptOI_3_M.Count;
                rp.Cells[54, 8].Value = table.ptOI_3_F.Count;
                OiPts.AddRange(table.ptOI_3_M);
                OiPts.AddRange(table.ptOI_3_F);

                rp.Cells[53, 9].Value = table.ptOI_4_M.Count;
                rp.Cells[54, 9].Value = table.ptOI_4_F.Count;
                OiPts.AddRange(table.ptOI_4_M);
                OiPts.AddRange(table.ptOI_4_F);

                rp.Cells[53, 10].Value = table.ptOI_5_M.Count;
                rp.Cells[54, 10].Value = table.ptOI_5_F.Count;
                OiPts.AddRange(table.ptOI_5_M);
                OiPts.AddRange(table.ptOI_5_F);

                rp.Cells[53, 11].Value = table.ptOI_6_M.Count;
                rp.Cells[54, 11].Value = table.ptOI_6_F.Count;
                OiPts.AddRange(table.ptOI_6_M);
                OiPts.AddRange(table.ptOI_6_F);

                rp.Cells[53, 12].Value = table.ptOI_7_M.Count;
                rp.Cells[54, 12].Value = table.ptOI_7_F.Count;
                OiPts.AddRange(table.ptOI_7_M);
                OiPts.AddRange(table.ptOI_7_F);
                addDetailSheet(wb, "No.9.1", OiPts, new List<NAPReportDataModel>());

                rp.Cells[57, 11].Value = table.ptTotalTBTx_M.Count;
                rp.Cells[57, 12].Value = table.ptTotalTBTx_F.Count;
                rp.Cells[57, 13].Value = table.ptTotalTBTx_M.Count + table.ptTotalTBTx_F.Count;
                addDetailSheet(wb, "No.9.2", table.ptTotalTBTx_M, table.ptTotalTBTx_F);

                // Drugs
                rp.Cells[63, 9].Value = table.drugGroup["TDF+3TC+EFV"];
                rp.Cells[64, 9].Value = table.drugGroup["TDF+3TC+DTG"];
                rp.Cells[65, 9].Value = table.drugGroup["TAF+3TC+DTG"];
                rp.Cells[66, 9].Value = table.drugGroup["ABC+3TC+EFV"];
                rp.Cells[67, 9].Value = table.drugGroup["ABC+3TC+DTG"];
                rp.Cells[68, 9].Value = table.drugGroup["AZT+3TC+EFV"];
                rp.Cells[69, 9].Value = table.drugGroup["ABC+3TC+EFV+TDF"];
                rp.Cells[70, 9].Value = table.drugGroup["AZT+3TC+EFV+TDF"];
                rp.Cells[71, 9].Value = table.drugGroup["AZT+3TC+ABC"];
                rp.Cells[72, 9].Value = table.drugGroup["AZT+3TC+TDF"];
                rp.Cells[73, 9].Value = table.drugGroup["Others_1"] + table.drugGroup["AZT+3TC+DTG"];

                rp.Cells[74, 9].Value = table.drugGroup["TDF+3TC+LPV/r"];
                rp.Cells[75, 9].Value = table.drugGroup["AZT+3TC+LPV/r"];
                rp.Cells[76, 9].Value = table.drugGroup["ABC+3TC+LPV/r"];
                rp.Cells[77, 9].Value = table.drugGroup["TDF+3TC+ATV/r"];
                rp.Cells[78, 9].Value = table.drugGroup["AZT+3TC+ATV/r"];
                rp.Cells[79, 9].Value = table.drugGroup["ABC+3TC+ATV/r"];
                rp.Cells[80, 9].Value = table.drugGroup["AZT+3TC+LPV/r+TDF"];
                rp.Cells[81, 9].Value = table.drugGroup["AZT+3TC+LPV/r+ABC"];
                rp.Cells[82, 9].Value = table.drugGroup["AZT+3TC+ATV/r+TDF"];
                rp.Cells[83, 9].Value = table.drugGroup["AZT+3TC+ATV/r+ABC"];
                rp.Cells[84, 9].Value = table.drugGroup["ABC+3TC+LPV/r+TDF"];
                rp.Cells[85, 9].Value = table.drugGroup["ABC+3TC+ATV/r+TDF"];
                rp.Cells[86, 9].Value = table.drugGroup["AZT+3TC+DTG_2"];
                rp.Cells[87, 9].Value = table.drugGroup["ABC+3TC+DTG_2"];
                rp.Cells[88, 9].Value = table.drugGroup["TDF+3TC+DTG_2"];
                rp.Cells[89, 9].Value = table.drugGroup["Others_2"];

                rp.Cells[90, 9].Value = table.drugGroup["DTG+3TC+DRV+RTV"];
                rp.Cells[91, 9].Value = table.drugGroup["DTG+TDF+3TC+DRV+RTV"];
                rp.Cells[92, 9].Value = table.drugGroup["DTG+3TC+DRV+RTV+EFV"];
                rp.Cells[93, 9].Value = table.drugGroup["Others_3"];
                rp.Cells[94, 9].Value = table.ptDrugs.Count;
                addDetailSheet(wb, "No.10", table.ptDrugs, new List<NAPReportDataModel>());

                FileInfo outFile = new FileInfo(outputFileName);
                p.SaveAs(outFile);
            }

            return true;
        }

        private void addDrugs(ExcelWorksheet ws, Dictionary<string, List<NAPReportDataModel>> drugs)
        {
            int row = 56;
            int total = 0;
            foreach (var reg in drugs.Values)
                total += reg.Count;

            foreach (var pair in drugs)
            {
                ws.Cells[row, 1].Value = pair.Key;
                int value = pair.Value.Count();
                ws.Cells[row, 6].Value = value;
                ws.Cells[row, 8].Value = ((decimal)value / (decimal)total).ToString("P");
                row++;
            }
        }
        private ExcelWorkbook addDetailSheet(ExcelWorkbook wb, string name, List<NAPReportDataModel> first, List<NAPReportDataModel> second)
        {
            var ws = wb.Worksheets.Add(name);
            ws.Cells[1, 1].Value = "No";
            ws.Cells[1, 2].Value = "ART ID";
            ws.Cells[1, 3].Value = "INGO ID";
            ws.Cells[1, 4].Value = "Site Name";
            ws.Cells[1, 5].Value = "Name";
            ws.Cells[1, 6].Value = "Gender";
            ws.Cells[1, 7].Value = "Current Regimen"; 
            ws.Cells[1, 8].Value = "Dosage";
            ws.Cells[1, 9].Value = "OI";
            ws.Cells[1, 10].Value = "Adherence";
            ws.Cells[1, 11].Value = "Art Line";

            int counter = 2;
            foreach (var pt in first)
            {
                ws.Cells[counter, 1].Value = counter - 1;
                ws.Cells[counter, 2].Value = pt.ptArtId;
                ws.Cells[counter, 3].Value = pt.ptIngoId;
                ws.Cells[counter, 4].Value = pt.ptSiteName;
                ws.Cells[counter, 5].Value = pt.ptName;
                ws.Cells[counter, 6].Value = pt.ptGender == Male ? "Male" : "Female";
                ws.Cells[counter, 7].Value = pt.currentRegimen; 
                ws.Cells[counter, 8].Value = pt.currentRegimenDosage;
                ws.Cells[counter, 9].Value = pt.OIs;
                ws.Cells[counter, 10].Value = $"5.2.{pt.adherenceLevel}";
                ws.Cells[counter, 11].Value = pt.artLine;
                counter++;
            }

            foreach (var pt in second)
            {
                ws.Cells[counter, 1].Value = counter - 1;
                ws.Cells[counter, 2].Value = pt.ptArtId;
                ws.Cells[counter, 3].Value = pt.ptIngoId;
                ws.Cells[counter, 4].Value = pt.ptSiteName;
                ws.Cells[counter, 5].Value = pt.ptName;
                ws.Cells[counter, 6].Value = pt.ptGender == Male ? "Male" : "Female";
                ws.Cells[counter, 7].Value = pt.currentRegimen; 
                ws.Cells[counter, 8].Value = pt.currentRegimenDosage;
                ws.Cells[counter, 9].Value = pt.OIs;
                ws.Cells[counter, 10].Value = $"5.2.{pt.adherenceLevel}";
                ws.Cells[counter, 11].Value = pt.artLine;
                counter++;
            }
            return wb;
        }

        private NAPMonthlyReportTableModel getReportTableData(List<NAPReportDataModel> data)
        {
            var table = new NAPMonthlyReportTableModel();
            foreach (var pt in data)
            {
                // No.1
                if (checkDateSameMonth(pt.enrollDt) && pt.ArtHistoryType != GlobalVars.EARLIER_LIFE_LONG_ART)
                    table.groupGender(pt, NAPMonthlyReportTableModel.LINE_1);

                // Not use
                if (checkDateSameMonth(pt.OIDt))
                    table.groupGender(pt, NAPMonthlyReportTableModel.LINE_1000);

                // No.2
                if (//checkDateSameMonth(pt.WaitingDt) || 
                    pt.ArtHistoryType != GlobalVars.EARLIER_LIFE_LONG_ART
                    && pt.WaitingDt.HasValue && pt.WaitingDt.Value < endDt 
                    && pt.WaitingDt.Value >= startDt.AddDays(GlobalVars.WAITING_COUNT)
                    && (pt.initiateDt == null || (pt.initiateDt >= endDt && !checkDateSameMonth(pt.initiateDt))))
                {
                    if (
                        (pt.transferOutDt == null || (pt.transferOutDt.HasValue && pt.transferOutDt.Value.Date > endDt.Date))
                        &&
                        (pt.deathReportDt == null || (pt.deathReportDt.HasValue && pt.deathReportDt.Value.Date > endDt.Date))
                    )
                    {
                        table.groupGender(pt, NAPMonthlyReportTableModel.LINE_2);
                    }
                }

                bool? isOnART = null;
                bool? isTout = null;
                bool? isDeath = null;
                // No.3.3
                if (checkDateSameMonth(pt.transferInDt))
                {
                    table.groupGender(pt, NAPMonthlyReportTableModel.LINE_3_3);
                    isOnART = true;
                    table.groupGender(pt, NAPMonthlyReportTableModel.LINE_3_5);
                }
                // NO.3.2 // already filter for endDt
                else if (pt.initiateDt.HasValue && pt.initiateDt >= startDt && pt.initiateDt < endDt)
                {
                    table.groupGender(pt, NAPMonthlyReportTableModel.LINE_3_2);
                    isOnART = true;
                    table.groupGender(pt, NAPMonthlyReportTableModel.LINE_3_5);
                }
                // No.3.1
                else if (checkIsActiveOnARTBeginningOfMonth(pt))
                {
                    table.groupGender(pt, NAPMonthlyReportTableModel.LINE_3_1);
                    isOnART = true;
                    table.groupGender(pt, NAPMonthlyReportTableModel.LINE_3_5);
                }

                // No.3.4
                // Need to reset onART for stop & restart in same month
                if (checkDateSameMonth(pt.reentryDt))
                {

                    if (pt.reentryDt.HasValue && pt.lfuDt.HasValue
                        && (pt.stopDt == null || (pt.stopDt != null && pt.reentryDt.Value >= pt.stopDt.Value)) &&
                        pt.reentryDt.Value.Date >= pt.lfuDt.Value.Date)
                    {
                        table.groupGender(pt, NAPMonthlyReportTableModel.LINE_3_4);
                        isOnART = true;
                        table.groupGender(pt, NAPMonthlyReportTableModel.LINE_3_5);
                    }
                    //else isOnART = false;
                }

                if (checkDateSameMonth(pt.restartDt))
                {
                    if (!pt.stopDt.HasValue || (pt.restartDt.HasValue && pt.restartDt.Value.Date >= pt.stopDt.Value.Date))
                    {
                        table.groupGender(pt, NAPMonthlyReportTableModel.LINE_3_4);
                        isOnART = true;
                        table.groupGender(pt, NAPMonthlyReportTableModel.LINE_3_5);
                    }
                }
                int id = 0;
                // No.4.1
                if (pt.initiateDt.HasValue && pt.currentRegimen.Length > 0 && checkDateSameMonth(pt.deathReportDt)
                    && (!pt.lfuDt.HasValue ||
                       (pt.lfuDt.HasValue && pt.deathReportDt.HasValue
                        && (pt.lfuDt.Value.Date > pt.deathReportDt.Value.Date 
                        || checkDateSameMonth(pt.lfuDt)
                        || (pt.reentryDt.HasValue && checkDateSameMonth(pt.reentryDt)))))
                    )
                {
                    isOnART = false;
                    isDeath = true;
                    table.groupGender(pt, NAPMonthlyReportTableModel.LINE_4_1);
                }
                // No.4.2
                else if (checkDateSameMonth(pt.transferOutDt)
                    && (!pt.lfuDt.HasValue ||
                       (pt.lfuDt.HasValue && pt.transferInDt.HasValue && (pt.lfuDt.Value.Date > pt.transferInDt.Value.Date || checkDateSameMonth(pt.lfuDt))) ||
                       (pt.reentryDt.HasValue && pt.transferOutDt.Value.Date >= pt.reentryDt.Value.Date))
                    )
                {
                    table.groupGender(pt, NAPMonthlyReportTableModel.LINE_4_2);
                    isTout = true;
                }
                // No.4.4
                else if (checkDateSameMonth(pt.stopDt))
                {
                    if(pt.ptGender == 1)
                    {
                        id = table.ptTotalOnART_M.Where(x => x.PatientId == pt.PatientId).Select(x=>x.PatientId).ToList().Count;
                    }
                    else
                    {
                        id = table.ptTotalOnART_F.Where(x => x.PatientId == pt.PatientId).Select(x => x.PatientId).ToList().Count;
                    }
                    if (id > 0)
                    {
                        table.groupGender(pt, NAPMonthlyReportTableModel.LINE_4_4);
                        if(id > 1) isOnART = true;
                        else isOnART = false;
                    }
                }

                // No.4.3
                else if (
                    pt.lastAppointmentDt.AddDays(GlobalVars.LFU_COUNT) < endDt
                    && pt.lastAppointmentDt.AddDays(GlobalVars.LFU_COUNT) >= startDt
                    && (!pt.transferOutDt.HasValue || pt.transferOutDt.Value.Date >= startDt.Date)
                    && (!pt.deathReportDt.HasValue || pt.deathReportDt.Value.Date >= startDt.Date)
                    && isOnART == true)
                {
                    if (pt.lastVisitDt.Date < startDt)
                    {
                        table.groupGender(pt, NAPMonthlyReportTableModel.LINE_4_3);
                        isOnART = false;
                    }
                }

                // No.4.5.x
                if(isTout.HasValue && isTout == true)
                    isOnART = false;
                if (isDeath.HasValue && isDeath == true)
                    isOnART = false;

                if (isOnART.HasValue && isOnART.Value == true)
                {
                    table.groupGender(pt, NAPMonthlyReportTableModel.LINE_4_5);
                    // No.10
                    table.groupDrugs(pt);
                    if (pt.artLine == 3)
                        table.groupGender(pt, NAPMonthlyReportTableModel.LINE_4_5_4);
                    else if (pt.artLine == 2)
                        table.groupGender(pt, NAPMonthlyReportTableModel.LINE_4_5_3);
                    else
                        table.groupGender(pt, NAPMonthlyReportTableModel.LINE_4_5_1);
                }

                // No.9.2 - TB Tx
                if (pt.tbTx.HasValue && pt.tbTx.Value && pt.initiateDt.HasValue && pt.initiateDt.Value < endDt && ((pt.tbTxStartDt.HasValue && pt.tbTxStartDt.Value.Month == startDt.Month && pt.tbTxStartDt.Value.Year == startDt.Year) ||
                    (pt.initiateDt.HasValue && pt.initiateDt.Value.Month == startDt.Month && pt.initiateDt.Value.Year == startDt.Year)))
                    table.groupGender(pt, NAPMonthlyReportTableModel.LINE_9_2);

                // NO.5.1
                if (checkDateSameMonth(pt.adherenceDt))
                {
                    table.groupGender(pt, NAPMonthlyReportTableModel.LINE_5_1);

                    // No.5.2.x
                    if (pt.adherenceLevel == 1)
                        table.groupGender(pt, NAPMonthlyReportTableModel.LINE_5_2_1);
                    else if (pt.adherenceLevel == 2)
                        table.groupGender(pt, NAPMonthlyReportTableModel.LINE_5_2_2);
                    else if (pt.adherenceLevel == 3)
                        table.groupGender(pt, NAPMonthlyReportTableModel.LINE_5_2_3);
                }

                // No.6.x
                if (pt.riskFx > 0 && checkDateSameMonth(pt.initiateDt))
                    table.groupGender(pt, NAPMonthlyReportTableModel.LINE_8);

                // Prison
                if (table.ptOnART_EndOfMonth_M.Contains(pt) || table.ptOnART_EndOfMonth_F.Contains(pt))
                    if (pt.Prison)
                    table.groupGender(pt, NAPMonthlyReportTableModel.LINE_PRISON);

                // Lab
                if (pt.HBV.HasValue)
                {
                    table.groupGender(pt, NAPMonthlyReportTableModel.LINE_HBV_TEST);
                    if (pt.HBV.Value)
                        table.groupGender(pt, NAPMonthlyReportTableModel.LINE_HBV_POS);
                }

                if (pt.HCV.HasValue)
                {
                    table.groupGender(pt, NAPMonthlyReportTableModel.LINE_HCV_TEST);
                    if (pt.HCV.Value)
                        table.groupGender(pt, NAPMonthlyReportTableModel.LINE_HCV_POS);
                }

                if (pt.VL.HasValue)
                {
                    table.groupGender(pt, NAPMonthlyReportTableModel.LINE_VL_RESULT);
                    if (pt.VL.Value < 1000)
                    {
                        table.groupGender(pt, NAPMonthlyReportTableModel.LINE_VL_1000);
                        if (pt.VL.Value < 250)
                            table.groupGender(pt, NAPMonthlyReportTableModel.LINE_VL_NO_DETECT);
                    }
                }

                // OIs
                if (pt.OIs != null && pt.OIs.Length > 0)
                {
                    var OiSegs = pt.OIs.Split(',');
                    foreach (var oi in OiSegs)
                    {
                        switch (oi)
                        {
                            case "M":
                                table.groupGender(pt, NAPMonthlyReportTableModel.LINE_OI_1);
                                break;
                            case "T":
                                table.groupGender(pt, NAPMonthlyReportTableModel.LINE_OI_2);
                                break;
                            case "CMV":
                                table.groupGender(pt, NAPMonthlyReportTableModel.LINE_OI_3);
                                break;
                            case "OesC":
                                table.groupGender(pt, NAPMonthlyReportTableModel.LINE_OI_4);
                                break;
                            case "OC":
                                table.groupGender(pt, NAPMonthlyReportTableModel.LINE_OI_4);
                                break;
                            case "PCP":
                                table.groupGender(pt, NAPMonthlyReportTableModel.LINE_OI_5);
                                break;
                            case "P":
                                table.groupGender(pt, NAPMonthlyReportTableModel.LINE_OI_6);
                                break;
                            case "Other":
                                table.groupGender(pt, NAPMonthlyReportTableModel.LINE_OI_7);
                                break;
                        }
                    }
                }
            }
            return table;
        }

        private bool checkIsActiveOnARTBeginningOfMonth(NAPReportDataModel pt)
        {
            if (!pt.deathReportDtBefore.HasValue && !pt.lfuDt.HasValue && !pt.transferOutDtBefore.HasValue &&
                pt.initiateDt.HasValue && pt.initiateDt < startDt && pt.lastAppointmentDt.AddDays(GlobalVars.LFU_COUNT) >= startDt &&
                pt.initialStatus != GlobalVars.ART_PRE && pt.initialStatus != GlobalVars.ART_STOP && pt.initialStatus > 0 &&
                pt.lastStatus != GlobalVars.ART_PRE && pt.lastStatus > 0 && pt.currentRegimen.Length > 0)
            {
                return true;
            }
            else if (pt.outcomeStatus == GlobalVars.STATUS_LFU && pt.lfuDt.HasValue && pt.lfuDt.Value.Date < startDt.Date)
                return false;
            else if (((pt.reentryDt.HasValue && pt.reentryDt < startDt)
                    || (pt.restartDt.HasValue && pt.restartDt < startDt)) 
                )
                return true;
            else if (pt.deathReportDtBefore.HasValue && pt.deathReportDtBefore >= startDt)
                return true;
            else if (pt.transferOutDtBefore.HasValue && (pt.transferOutDtBefore >= startDt || (pt.transferOutDtBefore < pt.lastVisitDt && pt.currentRegimen != null)))
                return true;
            else if (pt.lfuDt >= startDt)
                return true;
            else if (pt.sameMthLfuStop)
                return true;
            else if (pt.stopDtBefore.HasValue && pt.stopDtBefore >= startDt)
                return true;
            return false;
        }
        private bool checkDateSameMonth(DateTime? dt)
        {
            if (dt.HasValue && dt.Value.Year == this.year && dt.Value.Month == this.month)
                return true;
            return false;
        }

        private List<NAPReportDataModel> getPtList()
        {
            List<NAPReportDataModel> ptData = new List<NAPReportDataModel>();

            var db = LocalDb.Instance.db;
            var allPatients = db.Table<PatientModel>().ToList();
            var allArtHistories = db.Table<ArtHistoryModel>().ToList();
            if (GlobalConst.MultipleSite && !string.IsNullOrEmpty(siteName))
                allPatients = allPatients.Where(x => x.SiteName == siteName).ToList();
            var allOutcomes = db.Table<OutcomeModel>().Where(x => x.OutcomeDt < endDt).ToList();
            var validVisits = db.Table<VisitModel>().Where(x => x.VisitDt < endDt).ToList();
            var oldPatients = validVisits.Select(x => x.PatientId).Distinct().ToList();
            var validPatients = allPatients.Where(x => oldPatients.Contains(x.PatientId.Value)).ToList();
            //var validPatients = allPatients.Where(x => x.IngoId == "2104625").ToList();


            foreach (var p in validPatients)
            {
                List<string> oi_list = new List<string>();
                var pt = new NAPReportDataModel();
                pt.PatientId = p.PatientId;
                pt.ArtHistoryType = p.ArtHistoryType;
                // For first visit
                pt.enrollDt = validVisits.Where(x => x.PatientId == p.PatientId && x.VisitDt.Date < endDt).OrderBy(x => x.VisitDt).FirstOrDefault().VisitDt;
                DateTime? histroryARTDt = null;
                var artHistory = allArtHistories.Where(x => x.PatientId == p.PatientId).OrderBy(x => x.ArtStartDt).FirstOrDefault();
                if (artHistory != null) histroryARTDt = artHistory.ArtStartDt;
                if (pt.enrollDt.HasValue)
                {
                    var OnARTVt = validVisits.Where(x => x.PatientId == p.PatientId && x.ArtDrugCount != 0
                                    && x.VisitDt.Date >= pt.enrollDt.Value.Date && x.VisitDt.Date < endDt).OrderBy(x => x.VisitDt).FirstOrDefault();
                    if (OnARTVt != null)
                    {
                        if (p.ArtBefore && p.ArtHistoryType == GlobalVars.EARLIER_LIFE_LONG_ART)
                        {
                            pt.initiateDt = histroryARTDt ?? OnARTVt.VisitDt;
                            pt.transferInDt = OnARTVt.VisitDt;
                            pt.enrollTransferInDt = OnARTVt.VisitDt;
                        }                            
                        else pt.initiateDt = OnARTVt.VisitDt;
                    }
                }
                //if (!pt.transferInDt.HasValue && !pt.initiateDt.HasValue)
                    //continue;
                pt.ptName = p.Name;
                pt.ptSiteName = p.SiteName;
                pt.ptArtId = p.ArtId;
                pt.ptIngoId = p.IngoId;
                pt.ptGender = p.Gender;
                pt.artLine = p.CurrentArtLine;
                if(p.ArtHistoryType != GlobalVars.EARLIER_LIFE_LONG_ART)
                {
                    pt.riskFx = p.RiskFactor;
                    pt.riskFx2 = p.RiskFactor2;
                }
                pt.currentRegimen = "";
                //pt.enrollDt = p.ArtStartDt;
                //pt.initiateDt = p.ArtStartDt;
                pt.outcomeStatus = p.CurrentStatus;

                bool isLfu = false;
                // for 3.1
                var visitBeforeRpt = validVisits.Where(x => x.PatientId == p.PatientId.Value && x.VisitDt.Date < startDt.Date).OrderByDescending(x => x.VisitDt).FirstOrDefault();
                var outcomeBeforeRpt = allOutcomes.Where(x => x.PatientId == p.PatientId.Value && x.OutcomeDt.HasValue && x.OutcomeDt.Value.Date < startDt.Date).OrderByDescending(x => x.OutcomeDt).FirstOrDefault();

                var currentRpt = allOutcomes.Where(x => x.PatientId == p.PatientId.Value 
                && x.OutcomeReportDt.HasValue 
                && x.OutcomeReportDt.Value.Date.Year == startDt.Date.Year && x.OutcomeReportDt.Value.Date.Year == startDt.Date.Year
                && x.OutcomeType == GlobalVars.EOF_Death).OrderByDescending(x => x.OutcomeReportDt).FirstOrDefault();
                
                if (outcomeBeforeRpt != null)
                    if (outcomeBeforeRpt.OutcomeType == GlobalVars.EOF_Death)
                        pt.deathReportDtBefore = outcomeBeforeRpt.OutcomeReportDt.HasValue ? outcomeBeforeRpt.OutcomeReportDt : outcomeBeforeRpt.OutcomeDt;
                    else if (outcomeBeforeRpt.OutcomeType == GlobalVars.EOF_TransferOut)
                        pt.transferOutDtBefore = outcomeBeforeRpt.OutcomeReportDt.HasValue ? outcomeBeforeRpt.OutcomeReportDt : outcomeBeforeRpt.OutcomeDt;

                if (visitBeforeRpt != null)
                {
                    pt.initialStatus = visitBeforeRpt.ArtChangeType;
                    pt.lastAppointmentDt = visitBeforeRpt.NextVisitDt;
                    if (visitBeforeRpt.NextVisitDt != null
                        && (pt.transferOutDtBefore == null || (pt.transferOutDtBefore != visitBeforeRpt.VisitDt && pt.transferOutDtBefore < visitBeforeRpt.NextVisitDt.AddDays(GlobalVars.LFU_COUNT)))
                        && visitBeforeRpt.NextVisitDt.AddDays(GlobalVars.LFU_COUNT) < startDt.Date)
                    {
                        pt.lfuDt = visitBeforeRpt.NextVisitDt.AddDays(GlobalVars.LFU_COUNT);
                        isLfu = true;
                    }
                }
                if (visitBeforeRpt != null && (visitBeforeRpt.ArtChangeType == GlobalVars.ART_STOP || visitBeforeRpt.ArtDrugCombined == null || visitBeforeRpt.ArtDrugCombined.Trim().Length == 0 && pt.currentRegimen.Length > 0))
                    pt.stopDtBefore = visitBeforeRpt.VisitDt;

                // for reporting month
                var outcome = allOutcomes.Where(x => x.PatientId == p.PatientId.Value && x.OutcomeReportDt.HasValue && x.OutcomeReportDt.Value.Year == startDt.Year && x.OutcomeReportDt.Value.Month == startDt.Month).OrderByDescending(x => x.OutcomeReportDt).FirstOrDefault();
                if (outcome == null)
                {
                    outcome = allOutcomes.Where(x => x.PatientId == p.PatientId.Value && x.OutcomeDt.HasValue && x.OutcomeDt.Value.Year == startDt.Year && x.OutcomeDt.Value.Month == startDt.Month).OrderByDescending(x => x.OutcomeDt).FirstOrDefault();
                }

                if (outcome != null)
                    if (outcome.OutcomeType == GlobalVars.EOF_Death)
                        pt.deathReportDt = outcome.OutcomeReportDt.HasValue ? outcome.OutcomeReportDt : outcome.OutcomeDt;
                    else if (outcome.OutcomeType == GlobalVars.EOF_TransferOut)
                        pt.transferOutDt = outcome.OutcomeReportDt.HasValue ? outcome.OutcomeReportDt : outcome.OutcomeDt;
                
                // last visit
                var filterDt = visitBeforeRpt != null ? visitBeforeRpt.VisitDt.Date : startDt.Date;
                var visits = validVisits.Where(x => x.PatientId == p.PatientId && x.VisitDt.Date >= filterDt && x.VisitDt.Date < endDt).OrderBy(x => x.VisitDt).ToList();
                foreach (var visit in visits)
                {
                    pt.lastVisitDt = visit.VisitDt;
                    if (pt.transferOutDtBefore.HasValue && pt.transferOutDtBefore.Value < visit.VisitDt &&
                            (!pt.transferInDt.HasValue || (pt.transferInDt.HasValue && pt.transferInDt.Value < pt.transferOutDtBefore.Value)))
                        pt.transferInDt = visit.VisitDt;
                    else if (pt.transferOutDt.HasValue && pt.transferOutDt.Value < visit.VisitDt &&
                            (!pt.transferInDt.HasValue || (pt.transferInDt.HasValue && pt.transferInDt.Value < pt.transferOutDt.Value)))
                        pt.transferInDt = visit.VisitDt;

                    if (((pt.transferOutDtBefore.HasValue && pt.transferOutDtBefore.Value < visit.VisitDt) || (pt.stopDt.HasValue && pt.stopDt.Value <= visit.VisitDt)) && 
                        (visit.ArtChangeType == GlobalVars.ART_RESTART_SUB
                        || visit.ArtChangeType == GlobalVars.ART_RESTART_SWITCH
                        || visit.ArtChangeType == GlobalVars.ART_RESTART))
                        pt.restartDt = visit.VisitDt;
                    
                    if (visit.ArtChangeType == GlobalVars.ART_RESTART_SUB || visit.ArtChangeType == GlobalVars.ART_SUB)
                        pt.subDt = visit.VisitDt;
                    else if (visit.ArtChangeType == GlobalVars.ART_RESTART_SWITCH || visit.ArtChangeType == GlobalVars.ART_SWITCH)
                        pt.switchDt = visit.VisitDt;
                    else if (visit.ArtChangeType == GlobalVars.ART_STOP)
                        /*(visit.ArtChangeType == GlobalVars.ART_STOP
                        || visit.ArtDrugCombined == null
                        || visit.ArtDrugCombined.Trim().Length == 0))*/
                    {
                        // for earliest art stop visit
                        if(!pt.stopDt.HasValue)
                            pt.stopDt = visit.VisitDt;

                        if(pt.stopDt.HasValue && pt.restartDt.HasValue && pt.restartDt.Value.Date > pt.stopDt.Value)
                            pt.stopDt = null;
                        
                        var checkLfu = allOutcomes.Where(x => x.PatientId == p.PatientId.Value && x.OutcomeType == GlobalVars.EOF_LFU
                        && x.OutcomeDt.HasValue && x.OutcomeDt.Value.Month == startDt.Month && x.OutcomeDt.Value.Year == startDt.Year).OrderByDescending(x => x.OutcomeDt).FirstOrDefault();
                        var checkVt = validVisits.Where(x => x.PatientId == p.PatientId.Value && x.VisitDt.Month == startDt.Month && x.VisitDt.Year == startDt.Year).OrderByDescending(x => x.VisitDt).FirstOrDefault();
                        if (checkLfu != null && checkVt !=null) pt.sameMthLfuStop = true;
                        else pt.sameMthLfuStop = false;
                        //if (pt.ptIngoId == "9204725") Console.WriteLine($"stopDt : {pt.stopDt} && restartDt : {pt.restartDt} && sameMthLfuStop : {pt.sameMthLfuStop}");
                    }                   
                    
                    if (visit.VisitDt.Year == this.year && visit.VisitDt.Month == this.month)
                    {
                        if (!string.IsNullOrEmpty(visit.OI))
                        {
                            pt.OIDt = visit.VisitDt;
                            if (visit.OI.Contains(","))
                            {
                                var OiSegs = visit.OI.Split(',');
                                foreach (var i in OiSegs)
                                {
                                    if (!oi_list.Contains(i))
                                        oi_list.Add(i);
                                }
                            }
                            else
                            {
                                oi_list.Add(visit.OI);
                            }
                        }

                        if (!string.IsNullOrEmpty(visit.OiOther))
                        {
                            pt.OIDt = visit.VisitDt;
                            if (!oi_list.Contains(visit.OiOther))
                                oi_list.Add(visit.OiOther);
                        }
                    }

                    if (visit.ArtChangeType == GlobalVars.ART_PRE)
                        pt.WaitingDt = visit.VisitDt;

                    if (isLfu && visitBeforeRpt.VisitDt.Date != visit.VisitDt.Date && !string.IsNullOrEmpty(visitBeforeRpt.ArtDrugCombined) 
                        && (!string.IsNullOrEmpty(visit.ArtDrugCombined) || (pt.stopDt.HasValue && !pt.sameMthLfuStop && pt.stopDt.Value.Date == visit.VisitDt.Date)))
                    {
                        if ((pt.lfuDt.Value.Date.Year == visit.VisitDt.Year 
                            && pt.lfuDt.Value.Date.Month == visit.VisitDt.Month)
                            && pt.transferOutDt.HasValue && pt.transferOutDt.Value.Date == visit.VisitDt)
                        {
                            pt.reentryDt = null;
                            pt.transferOutDt = null;
                        }                            
                        else
                        {
                            pt.reentryDt = visit.VisitDt;
                            isLfu = false;
                        }
                    }

                    if (visit.ARTAdherence > 0)
                    {
                        pt.adherenceDt = visit.VisitDt;
                        pt.adherenceLevel = visit.ARTAdherence;
                    }

                    if (visit.VisitDt.Date <= endDt.Date
                        || (pt.enrollTransferInDt.HasValue && visit.VisitDt.Date.Year == pt.enrollTransferInDt.Value.Date.Year && visit.VisitDt.Date.Month == pt.enrollTransferInDt.Value.Date.Month)
                        || (pt.initiateDt.HasValue && visit.VisitDt.Date.Year == pt.initiateDt.Value.Date.Year && visit.VisitDt.Date.Month == pt.initiateDt.Value.Date.Month))
                    {
                        if (pt.initiateDt.HasValue && pt.initiateDt.Value.Date < visit.VisitDt.Date 
                            && (visit.ArtChangeType == GlobalVars.ART_PRE || visit.ArtChangeType == 0))
                            pt.lastStatus = GlobalVars.ART_STOP;
                        else
                        {
                            pt.lastStatus = visit.ArtChangeType;
                        }
                            

                        if (visit.ArtLine > 0)
                            pt.artLine = visit.ArtLine;
                        else
                            pt.artLine = 0;

                        if (visit.ArtDrugCombined != null && visit.ArtDrugCombined.Length > 0)
                        {
                            List<string> regimenArr = new List<string>();
                            List<string> dosageArr = new List<string>();
                            if (!string.IsNullOrEmpty(visit.ArtDrugName1))
                            {
                                regimenArr.Add(visit.ArtDrugName1);
                                dosageArr.Add(visit.ArtDrugDose1);
                            }

                            if (!string.IsNullOrEmpty(visit.ArtDrugName2))
                            {
                                regimenArr.Add(visit.ArtDrugName2);
                                dosageArr.Add(visit.ArtDrugDose2);
                            }

                            if (!string.IsNullOrEmpty(visit.ArtDrugName3))
                            {
                                regimenArr.Add(visit.ArtDrugName3);
                                dosageArr.Add(visit.ArtDrugDose3);
                            }

                            if (!string.IsNullOrEmpty(visit.ArtDrugName4))
                            {
                                regimenArr.Add(visit.ArtDrugName4);
                                dosageArr.Add(visit.ArtDrugDose4);
                            }

                            if (!string.IsNullOrEmpty(visit.ArtDrugName5))
                            {
                                regimenArr.Add(visit.ArtDrugName5);
                                dosageArr.Add(visit.ArtDrugDose5);
                            }

                            pt.currentRegimen = string.Join("+", regimenArr);
                            pt.currentRegimenDosage = string.Join("+", dosageArr);
                        }
                        else
                        {
                            //pt.currentRegimen = "";
                            //pt.currentRegimenDosage = "";
                        }
                    }
                    

                    if (visit.TBStatus == GlobalVars.TB_TB || visit.TBStatus == GlobalVars.TB_NoTB)
                        pt.tbAssessmentDt = visit.VisitDt;

                    if (visit.TBStatus == GlobalVars.TB_TB)
                        pt.tbTx = true;
                    else
                        pt.tbTx = false;

                    pt.tbTxStartDt = visit.TbStartDt;
                    pt.tbTxStopDt = visit.TbStopDt;
                    pt.Prison = visit.Prison ? true : false;
                }

                pt.OIs = string.Join(",", oi_list);

                var firstArtGivenDt = validVisits.Where(x => x.PatientId == p.PatientId
                && x.ArtChangeType != GlobalVars.ART_PRE && x.ArtChangeType != GlobalVars.ART_STOP
                && x.ArtDrugCombined != null && x.ArtDrugCombined.Length > 0).OrderBy(x => x.VisitDt).FirstOrDefault();
                if (firstArtGivenDt != null) pt.initiateDt = firstArtGivenDt.VisitDt;

                var labVisit = validVisits.Where(x => x.PatientId == p.PatientId && x.VL.HasValue && x.VLResultDt.HasValue && x.VLResultDt.Value.Month == startDt.Month && x.VLResultDt.Value.Year == startDt.Year).OrderByDescending(x => x.VisitDt).FirstOrDefault();
                if (labVisit != null)
                    pt.VL = labVisit.VL;

                // for B,C => exclude transfer in
                if (p.ArtHistoryType != GlobalVars.EARLIER_LIFE_LONG_ART)
                {
                    labVisit = validVisits.Where(x => x.PatientId == p.PatientId && x.HBV.HasValue && x.HBVResultDt.HasValue
                    && x.HBVResultDt.Value <= endDt).OrderBy(x => x.VisitDt).FirstOrDefault();
                    if (labVisit != null && labVisit.HBVResultDt.Value.Year == startDt.Year && labVisit.HBVResultDt.Value.Month == startDt.Month)
                        pt.HBV = labVisit.HBV;

                    labVisit = validVisits.Where(x => x.PatientId == p.PatientId && x.HCV.HasValue && x.HCVResultDt.HasValue
                    && x.HCVResultDt.Value <= endDt).OrderBy(x => x.VisitDt).FirstOrDefault();
                    if (labVisit != null && labVisit.HCVResultDt.Value.Year == startDt.Year && labVisit.HCVResultDt.Value.Month == startDt.Month)
                        pt.HCV = labVisit.HCV;
                }
                ptData.Add(pt);
            }
            return ptData;
        }
    }
}
