using OfficeOpenXml;
using OfficeOpenXml.FormulaParsing.Excel.Functions.DateTime.Workdays;
using OpenMRSLite.DAL;
using OpenMRSLite.Models.Local;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;

namespace OpenMRSLite.Helpers.NAP
{
    public class HepCMonthlyReport
    {
        private string outputFileName;
        private string siteName;
        private DateTime dpRawHepCFromDate;
        private DateTime dpRawHepCToDate;
        private string filter;

        const int Male = 1;
        const int Female = 2;


        public HepCMonthlyReport(string fileName, DateTime df, DateTime dt, string siteName = "", string filter = "")
        {
            this.outputFileName = fileName;
            this.siteName = siteName;
            this.dpRawHepCFromDate = df;
            this.dpRawHepCToDate = dt;
            this.filter = filter;
        }
        public void generateReport()
        {
            try
            {
                var ptList = getPtList();
                var tableData = getReportTableData(ptList);
                //Close TTS
                //save(tableData);
                MessageBox.Show("NHCP Report is successfully exported.", "NHCP Reports");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "NHCP Report Error");
            }
        }
        private bool save(HepCMonthlyReportTableModel table)
        {
            string templatePath = "./MonthlyHepC.xlsx";
            FileInfo fi = new FileInfo(templatePath);
            if (!File.Exists(templatePath))
                return false;

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var p = new ExcelPackage(fi))
            {
                var wb = p.Workbook;
                ExcelWorksheet rp = wb.Worksheets["NHCPReport"];

                if (GlobalConst.MultipleSite)
                    rp.Cells[3, 5].Value = siteName;
                else
                    rp.Cells[3, 5].Value = GlobalConst.SiteName;

                rp.Cells[7, 6].Value = this.dpRawHepCFromDate;
                rp.Cells[7, 8].Value = this.dpRawHepCToDate;

                rp.Cells[10, 11].Value = table.ptB_Vacci_M.Count;
                rp.Cells[10, 12].Value = table.ptB_Vacci_F.Count;
                rp.Cells[10, 13].Value = table.ptB_Vacci_M.Count + table.ptB_Vacci_F.Count;
                addDetailSheet(wb, "No.1.1", table.ptB_Vacci_M, table.ptB_Vacci_F);

                rp.Cells[12, 11].Value = table.ptHbsAgResult_M.Count;
                rp.Cells[12, 12].Value = table.ptHbsAgResult_F.Count;
                rp.Cells[12, 13].Value = table.ptHbsAgResult_M.Count + table.ptHbsAgResult_F.Count;
                addDetailSheet(wb, "No.2.1", table.ptHbsAgResult_M, table.ptHbsAgResult_F);

                rp.Cells[13, 11].Value = table.ptHbsAgResult_P_M.Count;
                rp.Cells[13, 12].Value = table.ptHbsAgResult_P_F.Count;
                rp.Cells[13, 13].Value = table.ptHbsAgResult_P_M.Count + table.ptHbsAgResult_P_F.Count;
                addDetailSheet(wb, "No.2.2", table.ptHbsAgResult_P_M, table.ptHbsAgResult_P_F);

                rp.Cells[14, 11].Value = table.ptAntiHcvResult_M.Count;
                rp.Cells[14, 12].Value = table.ptAntiHcvResult_F.Count;
                rp.Cells[14, 13].Value = table.ptAntiHcvResult_M.Count + table.ptAntiHcvResult_F.Count;
                addDetailSheet(wb, "No.2.3", table.ptAntiHcvResult_M, table.ptAntiHcvResult_F);

                rp.Cells[15, 11].Value = table.ptAntiHcvResult_P_M.Count;
                rp.Cells[15, 12].Value = table.ptAntiHcvResult_P_F.Count;
                rp.Cells[15, 13].Value = table.ptAntiHcvResult_P_M.Count + table.ptAntiHcvResult_P_F.Count;
                addDetailSheet(wb, "No.2.4", table.ptAntiHcvResult_P_M, table.ptAntiHcvResult_P_F);

                rp.Cells[17, 11].Value = table.ptHcvRnaResult_M.Count;
                rp.Cells[17, 12].Value = table.ptHcvRnaResult_F.Count;
                rp.Cells[17, 13].Value = table.ptHcvRnaResult_M.Count + table.ptHcvRnaResult_F.Count;
                addDetailSheet(wb, "No.3.1", table.ptHcvRnaResult_M, table.ptHcvRnaResult_F);

                rp.Cells[18, 11].Value = table.ptHcvRnaResult_P_M.Count;
                rp.Cells[18, 12].Value = table.ptHcvRnaResult_P_F.Count;
                rp.Cells[18, 13].Value = table.ptHcvRnaResult_P_M.Count + table.ptHcvRnaResult_P_F.Count;
                addDetailSheet(wb, "No.3.2", table.ptHcvRnaResult_P_M, table.ptHcvRnaResult_P_F);

                rp.Cells[19, 11].Value = table.ptCirrStatus_M.Count;
                rp.Cells[19, 12].Value = table.ptCirrStatus_F.Count;
                rp.Cells[19, 13].Value = table.ptCirrStatus_M.Count + table.ptCirrStatus_F.Count;
                addDetailSheet(wb, "No.3.3", table.ptCirrStatus_M, table.ptCirrStatus_F);

                rp.Cells[20, 11].Value = table.ptCirrStatus_C_M.Count;
                rp.Cells[20, 12].Value = table.ptCirrStatus_C_F.Count;
                rp.Cells[20, 13].Value = table.ptCirrStatus_C_M.Count + table.ptCirrStatus_C_F.Count;
                addDetailSheet(wb, "No.3.3.1", table.ptCirrStatus_C_M, table.ptCirrStatus_C_F);

                rp.Cells[21, 11].Value = table.ptCirrStatus_D_M.Count;
                rp.Cells[21, 12].Value = table.ptCirrStatus_D_F.Count;
                rp.Cells[21, 13].Value = table.ptCirrStatus_D_M.Count + table.ptCirrStatus_D_F.Count;
                addDetailSheet(wb, "No.3.3.2", table.ptCirrStatus_D_M, table.ptCirrStatus_D_F);

                rp.Cells[22, 11].Value = table.ptHCVPostiv_M.Count;
                rp.Cells[22, 12].Value = table.ptHCVPostiv_F.Count;
                rp.Cells[22, 13].Value = table.ptHCVPostiv_M.Count + table.ptHCVPostiv_F.Count;
                addDetailSheet(wb, "No.3.4", table.ptHCVPostiv_M, table.ptHCVPostiv_F);

                rp.Cells[23, 11].Value = table.ptHIVPostiv_M.Count;
                rp.Cells[23, 12].Value = table.ptHIVPostiv_F.Count;
                rp.Cells[23, 13].Value = table.ptHIVPostiv_M.Count + table.ptHIVPostiv_F.Count;
                addDetailSheet(wb, "No.3.5", table.ptHIVPostiv_M, table.ptHIVPostiv_F);

                rp.Cells[24, 11].Value = table.ptHHHPostiv_M.Count;
                rp.Cells[24, 12].Value = table.ptHHHPostiv_F.Count;
                rp.Cells[24, 13].Value = table.ptHHHPostiv_M.Count + table.ptHHHPostiv_F.Count;
                addDetailSheet(wb, "No.3.6", table.ptHHHPostiv_M, table.ptHHHPostiv_F);

                rp.Cells[25, 11].Value = table.ptTB_M.Count;
                rp.Cells[25, 12].Value = table.ptTB_F.Count;
                rp.Cells[25, 13].Value = table.ptTB_M.Count + table.ptTB_F.Count;
                addDetailSheet(wb, "No.3.7", table.ptTB_M, table.ptTB_F);

                rp.Cells[27, 11].Value = table.ptIniCounselling_M.Count;
                rp.Cells[27, 12].Value = table.ptIniCounselling_F.Count;
                rp.Cells[27, 13].Value = table.ptIniCounselling_M.Count + table.ptIniCounselling_F.Count;
                addDetailSheet(wb, "No.4.1", table.ptIniCounselling_M, table.ptIniCounselling_F);

                rp.Cells[28, 11].Value = table.ptTreatElig_M.Count;
                rp.Cells[28, 12].Value = table.ptTreatElig_F.Count;
                rp.Cells[28, 13].Value = table.ptTreatElig_M.Count + table.ptTreatElig_F.Count;
                addDetailSheet(wb, "No.4.2", table.ptTreatElig_M, table.ptTreatElig_F);

                rp.Cells[29, 11].Value = table.ptTreatElig_Wait_M.Count;
                rp.Cells[29, 12].Value = table.ptTreatElig_Wait_F.Count;
                rp.Cells[29, 13].Value = table.ptTreatElig_Wait_M.Count + table.ptTreatElig_Wait_F.Count;
                addDetailSheet(wb, "No.4.3", table.ptTreatElig_Wait_M, table.ptTreatElig_Wait_F);

                rp.Cells[30, 11].Value = table.ptTreatIniDate_M.Count;
                rp.Cells[30, 12].Value = table.ptTreatIniDate_F.Count;
                rp.Cells[30, 13].Value = table.ptTreatIniDate_M.Count + table.ptTreatIniDate_F.Count;
                addDetailSheet(wb, "No.4.4", table.ptTreatIniDate_M, table.ptTreatIniDate_F);

                rp.Cells[31, 11].Value = table.ptIniTreatRegi_M.Count;
                rp.Cells[31, 12].Value = table.ptIniTreatRegi_F.Count;
                rp.Cells[31, 13].Value = table.ptIniTreatRegi_M.Count + table.ptIniTreatRegi_F.Count;
                addDetailSheet(wb, "No.4.5", table.ptIniTreatRegi_M, table.ptIniTreatRegi_F);

                rp.Cells[32, 11].Value = table.ptIniTreatRegi_1_M.Count;
                rp.Cells[32, 12].Value = table.ptIniTreatRegi_1_F.Count;
                rp.Cells[32, 13].Value = table.ptIniTreatRegi_1_M.Count + table.ptIniTreatRegi_1_F.Count;
                addDetailSheet(wb, "No.4.5.1", table.ptIniTreatRegi_1_M, table.ptIniTreatRegi_1_F);

                rp.Cells[33, 11].Value = table.ptIniTreatRegi_2_M.Count;
                rp.Cells[33, 12].Value = table.ptIniTreatRegi_2_F.Count;
                rp.Cells[33, 13].Value = table.ptIniTreatRegi_2_M.Count + table.ptIniTreatRegi_2_F.Count;
                addDetailSheet(wb, "No.4.5.2", table.ptIniTreatRegi_2_M, table.ptIniTreatRegi_2_F);

                rp.Cells[34, 11].Value = table.ptIniTreatRegi_3_M.Count;
                rp.Cells[34, 12].Value = table.ptIniTreatRegi_3_F.Count;
                rp.Cells[34, 13].Value = table.ptIniTreatRegi_3_M.Count + table.ptIniTreatRegi_3_F.Count;
                addDetailSheet(wb, "No.4.5.3", table.ptIniTreatRegi_3_M, table.ptIniTreatRegi_3_F);

                rp.Cells[35, 11].Value = table.ptIniTreatRegi_4_M.Count;
                rp.Cells[35, 12].Value = table.ptIniTreatRegi_4_F.Count;
                rp.Cells[35, 13].Value = table.ptIniTreatRegi_4_M.Count + table.ptIniTreatRegi_4_F.Count;
                addDetailSheet(wb, "No.4.5.4", table.ptIniTreatRegi_4_M, table.ptIniTreatRegi_4_F);

                rp.Cells[36, 11].Value = table.ptIniTreatRegi_5_M.Count;
                rp.Cells[36, 12].Value = table.ptIniTreatRegi_5_F.Count;
                rp.Cells[36, 13].Value = table.ptIniTreatRegi_5_M.Count + table.ptIniTreatRegi_5_F.Count;
                addDetailSheet(wb, "No.4.5.5", table.ptIniTreatRegi_5_M, table.ptIniTreatRegi_5_F);

                rp.Cells[37, 11].Value = table.ptTreatOutcome_M.Count;
                rp.Cells[37, 12].Value = table.ptTreatOutcome_F.Count;
                rp.Cells[37, 13].Value = table.ptTreatOutcome_M.Count + table.ptTreatOutcome_F.Count;
                addDetailSheet(wb, "No.4.6", table.ptTreatOutcome_M, table.ptTreatOutcome_F);

                rp.Cells[38, 11].Value = table.ptTreatOutcome_def_M.Count;
                rp.Cells[38, 12].Value = table.ptTreatOutcome_def_F.Count;
                rp.Cells[38, 13].Value = table.ptTreatOutcome_def_M.Count + table.ptTreatOutcome_def_F.Count;
                addDetailSheet(wb, "No.4.7", table.ptTreatOutcome_def_M, table.ptTreatOutcome_def_F);

                rp.Cells[39, 11].Value = table.ptTreatOutcome_dis_M.Count;
                rp.Cells[39, 12].Value = table.ptTreatOutcome_dis_F.Count;
                rp.Cells[39, 13].Value = table.ptTreatOutcome_dis_M.Count + table.ptTreatOutcome_dis_F.Count;
                addDetailSheet(wb, "No.4.8", table.ptTreatOutcome_dis_M, table.ptTreatOutcome_dis_F);

                rp.Cells[41, 11].Value = table.ptCirrhosis_M.Count;
                rp.Cells[41, 12].Value = table.ptCirrhosis_F.Count;
                rp.Cells[41, 13].Value = table.ptCirrhosis_M.Count + table.ptCirrhosis_F.Count;
                addDetailSheet(wb, "No.5.1", table.ptCirrhosis_M, table.ptCirrhosis_F);

                rp.Cells[42, 11].Value = table.ptCirrhosis_SVR_M.Count;
                rp.Cells[42, 12].Value = table.ptCirrhosis_SVR_F.Count;
                rp.Cells[42, 13].Value = table.ptCirrhosis_SVR_M.Count + table.ptCirrhosis_SVR_F.Count;
                addDetailSheet(wb, "No.5.1.1", table.ptCirrhosis_SVR_M, table.ptCirrhosis_SVR_F);

                rp.Cells[43, 11].Value = table.ptCirrhosis_NoC_M.Count;
                rp.Cells[43, 12].Value = table.ptCirrhosis_NoC_F.Count;
                rp.Cells[43, 13].Value = table.ptCirrhosis_NoC_M.Count + table.ptCirrhosis_NoC_F.Count;
                addDetailSheet(wb, "No.5.1.2", table.ptCirrhosis_NoC_M, table.ptCirrhosis_NoC_F);

                rp.Cells[44, 11].Value = table.ptCirrhosis_No_M.Count;
                rp.Cells[44, 12].Value = table.ptCirrhosis_No_F.Count;
                rp.Cells[44, 13].Value = table.ptCirrhosis_No_M.Count + table.ptCirrhosis_No_F.Count;
                addDetailSheet(wb, "No.5.2", table.ptCirrhosis_No_M, table.ptCirrhosis_No_F);

                rp.Cells[45, 11].Value = table.ptCirrhosis_SVR_No_M.Count;
                rp.Cells[45, 12].Value = table.ptCirrhosis_SVR_No_F.Count;
                rp.Cells[45, 13].Value = table.ptCirrhosis_SVR_No_M.Count + table.ptCirrhosis_SVR_No_F.Count;
                addDetailSheet(wb, "No.5.2.1", table.ptCirrhosis_SVR_No_M, table.ptCirrhosis_SVR_No_F);

                rp.Cells[46, 11].Value = table.ptCirrhosis_NoC_No_M.Count;
                rp.Cells[46, 12].Value = table.ptCirrhosis_NoC_No_F.Count;
                rp.Cells[46, 13].Value = table.ptCirrhosis_NoC_No_M.Count + table.ptCirrhosis_NoC_No_F.Count;
                addDetailSheet(wb, "No.5.2.2", table.ptCirrhosis_NoC_No_M, table.ptCirrhosis_NoC_No_F);

                rp.Cells[47, 11].Value = table.ptCirrhosis_death_M.Count;
                rp.Cells[47, 12].Value = table.ptCirrhosis_death_F.Count;
                rp.Cells[47, 13].Value = table.ptCirrhosis_death_M.Count + table.ptCirrhosis_death_F.Count;
                addDetailSheet(wb, "No.5.3", table.ptCirrhosis_death_M, table.ptCirrhosis_death_F);

                rp.Cells[52, 5].Value = table.ptBlood_M.Count;
                addDetailSheet_RiskFactor(wb, "No.7.1.M", table.ptBlood_M);

                rp.Cells[53, 5].Value = table.ptBlood_F.Count;
                addDetailSheet_RiskFactor(wb, "No.7.1.F", table.ptBlood_F);

                rp.Cells[52, 6].Value = table.ptRenaldialysis_M.Count;
                addDetailSheet_RiskFactor(wb, "No.7.2.M", table.ptRenaldialysis_M);

                rp.Cells[53, 6].Value = table.ptRenaldialysis_F.Count;
                addDetailSheet_RiskFactor(wb, "No.7.2.F", table.ptRenaldialysis_F);

                rp.Cells[52, 7].Value = table.ptPeoplewhoInjectDrugs_M.Count;
                addDetailSheet_RiskFactor(wb, "No.7.3.M", table.ptPeoplewhoInjectDrugs_M);

                rp.Cells[53, 7].Value = table.ptPeoplewhoInjectDrugs_F.Count;
                addDetailSheet_RiskFactor(wb, "No.7.3.F", table.ptPeoplewhoInjectDrugs_F);

                rp.Cells[52, 8].Value = table.ptSugery_M.Count;
                addDetailSheet_RiskFactor(wb, "No.7.4.M", table.ptSugery_M);

                rp.Cells[53, 8].Value = table.ptSugery_F.Count;
                addDetailSheet_RiskFactor(wb, "No.7.4.F", table.ptSugery_F);

                rp.Cells[52, 9].Value = table.ptDentalreatment_M.Count;
                addDetailSheet_RiskFactor(wb, "No.7.5.M", table.ptDentalreatment_M);

                rp.Cells[53, 9].Value = table.ptDentalreatment_F.Count;
                addDetailSheet_RiskFactor(wb, "No.7.5.F", table.ptDentalreatment_F);

                rp.Cells[52, 10].Value = table.ptTatooing_M.Count;
                addDetailSheet_RiskFactor(wb, "No.7.6.M", table.ptTatooing_M);

                rp.Cells[53, 10].Value = table.ptTatooing_F.Count;
                addDetailSheet_RiskFactor(wb, "No.7.6.F", table.ptTatooing_F);

                rp.Cells[52, 11].Value = table.ptSexWorker_M.Count;
                addDetailSheet_RiskFactor(wb, "No.7.7.M", table.ptSexWorker_M);

                rp.Cells[53, 11].Value = table.ptSexWorker_F.Count;
                addDetailSheet_RiskFactor(wb, "No.7.7.F", table.ptSexWorker_F);

                rp.Cells[52, 12].Value = table.ptFamilyInfection_M.Count;
                addDetailSheet_RiskFactor(wb, "No.7.8.M", table.ptFamilyInfection_M);

                rp.Cells[53, 12].Value = table.ptFamilyInfection_F.Count;
                addDetailSheet_RiskFactor(wb, "No.7.8.F", table.ptFamilyInfection_F);

                rp.Cells[52, 13].Value = table.ptUnknown_M.Count;
                addDetailSheet_RiskFactor(wb, "No.7.9.M", table.ptUnknown_M);

                rp.Cells[53, 13].Value = table.ptUnknown_F.Count;
                addDetailSheet_RiskFactor(wb, "No.7.9.F", table.ptUnknown_F);

                FileInfo outFile = new FileInfo(outputFileName);
                p.SaveAs(outFile);
            }
            return true;
        }
        private ExcelWorkbook addDetailSheet(ExcelWorkbook wb, string name, List<HepCReportDataModel> first, List<HepCReportDataModel> second)
        {
            var ws = wb.Worksheets.Add(name);
            ws.Cells[1, 1].Value = "No.";
            ws.Cells[1, 2].Value = "ART ID";
            ws.Cells[1, 3].Value = "INGO ID";
            ws.Cells[1, 4].Value = "Name";
            ws.Cells[1, 5].Value = "Gender";

            int counter = 2;
            foreach (var pt in first)
            {
                ws.Cells[counter, 1].Value = counter - 1;
                ws.Cells[counter, 2].Value = pt.ptArtId;
                ws.Cells[counter, 3].Value = pt.ptIngoId;
                ws.Cells[counter, 4].Value = pt.ptName;
                ws.Cells[counter, 5].Value = pt.ptGender == Male ? "Male" : "Female";

                counter++;
            }

            foreach (var pt in second)
            {
                ws.Cells[counter, 1].Value = counter - 1;
                ws.Cells[counter, 2].Value = pt.ptArtId;
                ws.Cells[counter, 3].Value = pt.ptIngoId;
                ws.Cells[counter, 4].Value = pt.ptName;
                ws.Cells[counter, 5].Value = pt.ptGender == Male ? "Male" : "Female";

                counter++;
            }
            return wb;
        }
        //for riskfactor
        private ExcelWorkbook addDetailSheet_RiskFactor(ExcelWorkbook wb, string name, List<HepCReportDataModel> first)
        {
            var ws = wb.Worksheets.Add(name);
            ws.Cells[1, 1].Value = "No.";
            ws.Cells[1, 2].Value = "ART ID";
            ws.Cells[1, 3].Value = "INGO ID";
            ws.Cells[1, 4].Value = "Name";
            ws.Cells[1, 5].Value = "Gender";

            int counter = 2;
            foreach (var pt in first)
            {
                ws.Cells[counter, 1].Value = counter - 1;
                ws.Cells[counter, 2].Value = pt.ptArtId;
                ws.Cells[counter, 3].Value = pt.ptIngoId;
                ws.Cells[counter, 4].Value = pt.ptName;
                ws.Cells[counter, 5].Value = pt.ptGender == Male ? "Male" : "Female";

                counter++;
            }
            return wb;
        }
        private HepCMonthlyReportTableModel getReportTableData(List<HepCReportDataModel> data)
        {
            var table = new HepCMonthlyReportTableModel();

            foreach (var pt in data)
            {
                
                // 1.1
                if (pt.Bvaccination_Comp == true)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_1);
                }
                // 2.1
                if (pt.HbsAgResult == 1 || pt.HbsAgResult == 2)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_2_1);
                }
                // 2.2
                if (pt.HbsAgResult == 1)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_2_2);
                }
                // 2.3
                if (pt.AntiHcvResult == 1 || pt.AntiHcvResult == 2)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_2_3);
                }
                // 2.4
                if (pt.AntiHcvResult == 1)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_2_4);
                }
                // 3.1  
                if (pt.HcvRnaResult == 1 || pt.HcvRnaResult == 2)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_3_1);
                }
                // 3.2
                if (pt.HcvRnaResult == 1)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_3_2);
                }
                // 3.3  
                if (pt.CirrStatus == 2 || pt.CirrStatus == 3)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_3_3);
                }
                //3.3.1 
                if (pt.CirrStatus == 2)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_3_3_1);
                }
                // 3.3.2  
                if (pt.CirrStatus == 3)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_3_3_2);
                }
                // 3.4 
                if (pt.hcv_hbv == 1)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_3_4);
                }
                // 3.5
                if (pt.hcv_hiv != null)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_3_5);
                }
                // 3.6
                if (pt.hcv_hbv_hiv != 0)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_3_6);
                }
                // 3.7
                if (pt.TBStatus == 1)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_3_7);
                }
                // 4.1
                if (pt.ini_counselling == 1)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_4_1);
                }
                // 4.2
                if (pt.TreatElig == 1)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_4_2);
                }
                // 4.3
                if (pt.Waiting_List == 3)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_4_3);
                }
                // 4.4               
                if (pt.TreatIniDate != null)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_4_4);
                }
                // 4.5                
                if (pt.IniTreatRegi != 0)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_4_5);
                }
                // 4.5.1                
                if (pt.IniTreatRegi == 1)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_4_5_1);
                }
                // 4.5.2                
                if (pt.IniTreatRegi == 2)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_4_5_2);
                }
                // 4.5.3                
                if (pt.IniTreatRegi == 3)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_4_5_3);
                }
                // 4.5.4                
                if (pt.IniTreatRegi == 4)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_4_5_4);
                }
                // 4.5.5                
                if (pt.IniTreatRegi == 5)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_4_5_5);
                }
                // 4.6                
                if (pt.TreatCompDate != null)  //Treatment Completed and SVR Not Done
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_4_6);
                }
                // 4.7                
                if (pt.TreatOutcome == 3)  // Treatment Defaulter
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_4_7);
                }
                // 4.8                
                if (pt.TreatOutcome == 4)  //Treatment Discontinued
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_4_8);
                }
                // 5.1               
                if (pt.TreatOutcome == 1)  //SVR Achieved
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_5_1);
                }
                // 5.1.1               
                if (pt.CirrStatus_5 == 2 && pt.TreatOutcome == 1)  //Compensated Cirrhosis  -- SVR Achieved
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_5_1_1);
                }
                // 5.1.2               
                if (pt.CirrStatus_5 == 1 && pt.TreatOutcome == 1)  //No Cirrhosis  -- SVR Achieved
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_5_1_2);
                }
                // 5.2               
                if (pt.TreatOutcome == 2)  //Did Not Achieve SVR
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_5_2);
                }
                // 5.2.1               
                if (pt.CirrStatus_5 == 2 && pt.TreatOutcome == 2)  //Compensated Cirrhosis  -- Did Not Achieve SVR
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_5_2_1);
                }
                // 5.2.2               
                if (pt.CirrStatus_5 == 1 && pt.TreatOutcome == 2)   //No Cirrhosis  -- Did Not Achieve SVR
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_5_2_2);
                }
                // 5.3             
                if (pt.TreatOutcome == 6)  //Death Attributable to HCV
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_5_3);
                }
                // 6.1
                if (pt.BloodTransfusion == true)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_6_1);
                }
                // 6.2
                if (pt.Renaldialysis == true)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_6_2);
                }
                // 6.3
                if (pt.PeoplewhoInjectDrugs == true)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_6_3);
                }
                // 6.4
                if (pt.Sugery == true)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_6_4);
                }
                // 6.5
                if (pt.Dentalreatment == true)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_6_5);
                }
                // 6.6
                if (pt.Tatooing == true)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_6_6);
                }
                // 6.7
                if (pt.UnsafeSex == true)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_6_7);
                }
                // 6.8
                if (pt.FamilyInfection == true)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_6_8);
                }
                // 6.9
                if (pt.Unknown == true)
                {
                    table.groupGender(pt, HepCMonthlyReportTableModel.LINE_6_9);
                }
            }
            return table;
        }

        private List<HepCReportDataModel> getPtList()
        {
            List<HepCReportDataModel> ptData = new List<HepCReportDataModel>();

            var db = LocalDb.Instance.db;
            var allPatients = db.Table<PatientModel>().ToList();
            if (GlobalConst.MultipleSite && !string.IsNullOrEmpty(siteName))
                allPatients = allPatients.Where(x => x.SiteName == siteName).ToList();
            var allVisit = db.Table<VisitModel>().ToList();
            

            foreach (var p in allPatients)
            {
               // var visit_Data = allVisit.Where(x => x.PatientId == p.PatientId && x.TbStartDt >= dpRawHepCFromDate && x.TbStartDt <= dpRawHepCToDate).OrderByDescending(x => x.VisitDt).FirstOrDefault();

                var pt = new HepCReportDataModel();

                var hepC_Data = db.Table<HepCModel>().Where(x => x.PatientId == p.PatientId).ToList();

                if (filter.Equals("co"))
                {
                    hepC_Data = db.Table<HepCModel>().Where(x => x.PatientId == p.PatientId && x.CoHepC == true).ToList();
                }
                else if (filter.Equals("mono"))
                {
                    hepC_Data = db.Table<HepCModel>().Where(x => x.PatientId == p.PatientId && x.MonoHepC == true).ToList();
                }
                else
                {
                    hepC_Data = db.Table<HepCModel>().Where(x => x.PatientId == p.PatientId && x.MonoHepC == true || x.CoHepC == true).ToList();
                }

                var hepCtemp = hepC_Data.Where(x => x.PatientId == p.PatientId).FirstOrDefault();


                // hep C enroll date
                var hepC = hepC_Data.Where(x => x.HepCVisitDate >= dpRawHepCFromDate && x.HepCVisitDate <= dpRawHepCToDate).FirstOrDefault();

                // initi date
                var hepC_init = hepC_Data.Where(x => x.TreatIniDate >= dpRawHepCFromDate && x.TreatIniDate <= dpRawHepCToDate).FirstOrDefault();

                // HbsAg test date
                var hepC_hbsAg = hepC_Data.Where(x => x.HbsAgTestDate >= dpRawHepCFromDate && x.HbsAgTestDate <= dpRawHepCToDate).FirstOrDefault();

                // Anti HCV test date
                var hepC_AntiHcv = hepC_Data.Where(x => x.AntiHcvTestDate >= dpRawHepCFromDate && x.AntiHcvTestDate <= dpRawHepCToDate).FirstOrDefault();

                // Anti HCV Rna test date
                var hepC_HcvRna = hepC_Data.Where(x => x.HcvRnaTestDate >= dpRawHepCFromDate && x.HcvRnaTestDate <= dpRawHepCToDate).FirstOrDefault();

                // Treatment outcome Date 
                var hepC_Outcome = hepC_Data.Where(x => x.TreatOutDate >= dpRawHepCFromDate && x.TreatOutDate <= dpRawHepCToDate).FirstOrDefault();

                // Treatment complement Date 
                var hepC_Compt = hepC_Data.Where(x => x.TreatCompDate >= dpRawHepCFromDate && x.TreatCompDate <= dpRawHepCToDate).FirstOrDefault();

                pt.ptName = p.Name;
                pt.ptSiteName = p.SiteName;
                pt.ptArtId = p.ArtId;
                pt.ptIngoId = p.IngoId;
                pt.ptGender = p.Gender;
                pt.currentRegimen = "";
                pt.initiateDt = p.ArtStartDt;

                if (hepC != null)
                {
                    // 1.1 HepB Vaaaccination 
                    pt.Bvaccination_Comp = hepC.Bvaccination_Comp;

                    // 3.3 - 3.3.2 Cirrhosis
                    pt.CirrStatus = hepC.CirrStatus;
                    // 3.4 HCV/HBV  
                    if (hepC.HcvRnaResult == 1 && hepC.HbsAgResult == 1)
                    {
                        pt.hcv_hbv = hepC.HbsAgResult;
                    }
                    // 3.5 HCV/HIV
                    if (p.ArtId != null && hepC.HcvRnaResult == 1)
                    {
                        pt.hcv_hiv = p.ArtId.ToString();
                    }
                    //3.6 HIV/HBV/HCV
                    if (hepC.HcvRnaResult == 1 && hepC.HbsAgResult == 1 && p.ArtId != null)
                    {
                        pt.hcv_hbv_hiv = hepC.HcvRnaResult;
                    }
                    //3.7 HCV /TB
                    if (hepC.HcvRnaResult == 1 && hepC.TBStatus == 1)
                    {
                        pt.TBStatus = hepC.HcvRnaResult;
                    }

                    // 4.3 on waiting list
                    if (hepC.TreatIniDate == null && hepC.TreatElig == 3)
                    {
                        pt.Waiting_List = hepC.TreatElig;
                    }


                    pt.BloodTransfusion = hepC.BloodTransfusion;
                    pt.Renaldialysis = hepC.Renaldialysis;

                    if (p.RiskFactor == 8 || p.RiskFactor2 == 8)
                    {
                        pt.PeoplewhoInjectDrugs = true;
                    }
                    else
                    {
                        pt.PeoplewhoInjectDrugs = hepC.PeoplewhoInjectDrugs;
                    }

                    pt.Sugery = hepC.Sugery;
                    pt.Dentalreatment = hepC.Dentalreatment;
                    pt.Tatooing = hepC.Tatooing;
                    pt.UnsafeSex = hepC.UnsafeSex;
                    pt.FamilyInfection = hepC.FamilyInfection;
                    pt.Unknown = hepC.Unknown;

                    // 4.5 currently on treatment
                    if (hepC.TreatCompDate == null && hepC.TreatIniDate != null && hepC.TreatIniDate < DateTime.Now)
                    {
                        pt.IniTreatRegi = hepC.IniTreatRegi;
                    }
                }

                if (hepC != null)
                {
                    if (hepCtemp.TreatCompDate == null && hepCtemp.TreatIniDate != null)
                    {
                        DateTime newDate = hepCtemp.TreatIniDate.Value.AddMonths(3);
                        if (newDate > dpRawHepCToDate)
                        {
                            pt.IniTreatRegi = hepCtemp.IniTreatRegi;
                        }
                        else
                        {
                            pt.IniTreatRegi = 0;
                        }
                    }
                    else if (hepCtemp.TreatCompDate != null && hepCtemp.TreatIniDate != null)
                    {
                        if (hepCtemp.TreatIniDate >= dpRawHepCFromDate && hepCtemp.TreatIniDate <= dpRawHepCToDate && hepCtemp.TreatCompDate >= dpRawHepCToDate)  // count
                        {
                            pt.IniTreatRegi = hepCtemp.IniTreatRegi;
                        }
                        else
                        {
                            pt.IniTreatRegi = 0;
                        }
                    }
                }

                // 2.1- 2.2  HBs Ag
                if (hepC_hbsAg != null)
                {
                    pt.HbsAgResult = hepC_hbsAg.HbsAgResult;
                }
                // 2.3 -2.4  Anti Hcv
                if (hepC_AntiHcv != null)
                {
                    pt.AntiHcvResult = hepC_AntiHcv.AntiHcvResult;
                }
                // 3.1 - 3.2 HcvRna
                if (hepC_HcvRna != null)
                {
                    pt.HcvRnaResult = hepC_HcvRna.HcvRnaResult;
                }

                if (hepC_init != null)
                {
                    // 4.1 ini counselling
                    pt.ini_counselling = 1;

                    // 4.2 Eligible for treatment                   
                    pt.TreatElig = hepC_init.TreatElig;

                    // 4.4 initiate 
                    pt.TreatIniDate = hepC_init.TreatIniDate;

                    // 4.5 currently on treatment
                    if (hepC_init.TreatCompDate == null && hepC_init.TreatIniDate != null && hepC_init.TreatIniDate < DateTime.Now)
                    {
                        pt.IniTreatRegi = hepC_init.IniTreatRegi;
                    }
                }

                // 4.6 hepC_Compt
                if (hepC_Compt != null)
                {
                    pt.TreatCompDate = hepC_Compt.TreatCompDate;
                }
                // 4.7 - 4.8 outcome date
                if (hepC_Outcome != null)
                {
                    pt.TreatOutcome = hepC_Outcome.TreatOutcome;
                    pt.CirrStatus_5 = hepC_Outcome.CirrStatus;
                }

                ptData.Add(pt);

            }
            return ptData;
        }
    }
}

