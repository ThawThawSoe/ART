using OfficeOpenXml;
using OpenMRSLite.DAL;
using OpenMRSLite.Models.Local;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;

namespace OpenMRSLite.Helpers.NAP
{
    public class HivTbReport
    {
        private string outputFileName;
        private DateTime startDt;
        private DateTime endDt;
        private int qr = 0;
        private string siteName;
        public HivTbReport(string fileName, int quarter, int year, string siteName = "")
        {
            this.outputFileName = fileName;
            this.siteName = siteName;
            this.qr = quarter;
            var month = 1;
            if (quarter == 2)
                month = 4;
            else if (quarter == 3)
                month = 7;
            else if (quarter == 4)
                month = 10;

            this.startDt = new DateTime(year, month, 1);
            this.endDt = new DateTime(startDt.AddMonths(3).Year, startDt.AddMonths(3).Month, 1);
        }

        public void generateReport()
        {
            try
            {
                var table = getPatients();
                saveTable(table);
                MessageBox.Show("TB HIV Quarterly Report is successfully exported.", "OpenMRS Reports");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "TB HIV Quarterly Report Error");
            }
        }

        internal HivTbReportTableModel getPatients()
        {
            var startYear = new DateTime(startDt.Year, 1, 1);
            var db = LocalDb.Instance.db;
            var allPatients = db.Table<PatientModel>().ToList();
            if (GlobalConst.MultipleSite && !string.IsNullOrEmpty(siteName))
                allPatients = allPatients.Where(x => x.SiteName == siteName).ToList();
            var allOutcomes = db.Table<OutcomeModel>().Where(x => x.OutcomeDt < endDt).ToList();
            var allVisits = db.Table<VisitModel>().ToList();
            var enrollVisits = allVisits.OrderBy(x => x.VisitDt).ToList().GroupBy(
                                        x => x.PatientId,
                                        (key, g) => new { patientId = key, enroll = g.FirstOrDefault() }
                                    ).Select(x => x.enroll).ToList();
            var validVisits = allVisits.Where(x => x.VisitDt >= startDt && x.VisitDt < endDt).ToList();
            var yearVisits = allVisits.Where(x => x.VisitDt >= startYear && x.VisitDt < endDt).ToList();
            var activePatients = validVisits.Select(x => x.PatientId).Distinct().ToList();
            
            //var validPatients = allPatients.Where(x => activePatients.Contains(x.PatientId.Value))
                //.ToList();
            var validPatients = from pt in allPatients
                                join visit in enrollVisits on pt.PatientId equals visit.PatientId into visitList
                                from enroll in visitList.DefaultIfEmpty()
                                select new { pt, enroll };

            // This year
            List<HivTbReportDataModel> ptList = new List<HivTbReportDataModel>();
            foreach(var p in validPatients)
            {
                var pt = new HivTbReportDataModel();
                pt.ptName = p.pt.Name;
                pt.ptArtId = p.pt.ArtId;
                pt.ptIngoId = p.pt.IngoId;
                pt.ptGender = p.pt.Gender;
                var age = DateTime.Now.Year - p.pt.DOB.Year;
                if (p.pt.DOB > DateTime.Now.AddYears(-age))
                    age--;
                pt.ptAge = age;

                //if (p.ArtStartDt.HasValue && p.ArtStartDt.Value >= startDt && p.ArtStartDt.Value <=endDt)
                //pt.newInitiate = true;
                pt.ptArtId = p.pt.ArtId;
                if(p.enroll != null)
                    pt.transferOutDt=p.enroll.VisitDt;
                if (p.pt.ArtHistoryType != GlobalVars.EARLIER_LIFE_LONG_ART &&
                    (p.enroll != null && p.enroll.VisitDt >= startDt && p.enroll.VisitDt < endDt))
                    pt.newInitiate = true; // use for new enrollment indicator

                var yv = yearVisits.Where(x => x.PatientId == p.pt.PatientId).OrderBy(x => x.VisitDt).ToList();
                foreach(var v in yv)
                {
                    if (v.VisitDt < startDt)
                        pt.visitBefore = true;
                }

                var visits = validVisits.Where(x => x.PatientId == p.pt.PatientId).OrderBy(x => x.VisitDt).ToList();
                foreach(var v in visits)
                {
                    pt.currentQr = true;
                    pt.attend = true;

                    //if (v.TBStatus == GlobalVars.TB_NoTB || v.TBStatus == GlobalVars.TB_TB)
                    if(v.TbScreening_WtLoss.HasValue || v.TbScreening_NtSweat.HasValue
                        || v.TbScreening_Fever.HasValue || v.TbScreening_Cough.HasValue
                        || v.TbScreening_NoSign.HasValue || v.TBStatus==2)
                        pt.tbScreening = true;

                    if (v.ReferTB.HasValue && v.ReferTB.Value)
                        pt.tbEval = true;

                    if (v.TbStartDt.HasValue && v.TbStartDt >= startDt && v.TbStartDt < endDt)
                        pt.tbTx = true;

                    //if (v.IPT2Years.HasValue && (!v.ReferTB.HasValue || !v.ReferTB.Value))
                    if(pt.tbScreening && (pt.tbTx == false) && (v.IPT2Years.HasValue || v.IPTLiverDisease.HasValue || v.IPTChildTBContact.HasValue) )                     
                        //&& !v.IPT2Years.Value && !v.IPTLiverDisease.Value
                        pt.tptEval = true;

                    if (v.IPTEligible.HasValue && v.IPTEligible.Value)
                   // if (v.IPTEligible.HasValue && v.IPTEligible.Value &&  v.IPTDecision.HasValue && v.IPTDecision.Value == true && ( v.IPTStartDt < endDt && v.IPTStartDt >= startDt))
                        pt.tptEligible = true;

                    if ((v.IPTStartDt <= endDt) && (v.IPTStartDt.Value.Year == startDt.Year) && v.IPTDecision.HasValue && v.IPTDecision.Value && v.TptType == 1)
                        pt.tptINH = true;
                    if ((v.IPTStartDt <= endDt) && (v.IPTStartDt.Value.Year == startDt.Year) && v.IPTDecision.HasValue && v.IPTDecision.Value && v.TptType == 2)
                        pt.tptSR = true;
                }        

                var ipt_visits = allVisits
                .Where(x =>  x.NextVisitDt.Year == startDt.Year)
                .ToList();

               /* foreach (var v in ipt_visits)
                {
                    pt.currentQr = true;
                    pt.attend = true;
                    if ((v.IPTStartDt <= endDt) && (v.IPTStartDt.Value.Year == startDt.Year) && v.IPTDecision.HasValue && v.IPTDecision.Value && v.TptType == 1)
                        pt.tptINH = true;
                    if ((v.IPTStartDt <= endDt) && (v.IPTStartDt.Value.Year == startDt.Year) && v.IPTDecision.HasValue && v.IPTDecision.Value && v.TptType == 2)
                        pt.tptSR = true;

                }*/
                    if (pt.attend)
                    ptList.Add(pt);
            }
            // end
            var table = new HivTbReportTableModel();
            foreach(var p in ptList)
            {
                if (p.attend)
                    table.group(p, HivTbReportTableModel.PLHIV);
                if (p.tbScreening)
                    table.group(p, HivTbReportTableModel.TB_Screening);
                if (p.tbEval)
                    table.group(p, HivTbReportTableModel.TB_Eval);
                if (p.tbTx)
                    table.group(p, HivTbReportTableModel.TB_Tx);
                if (p.tptEval)
                    table.group(p, HivTbReportTableModel.TPT_Eval);
                if (p.tptEligible)
                    table.group(p, HivTbReportTableModel.TPT_Eligible);
                if (p.tptINH)
                    table.group(p, HivTbReportTableModel.TPT_INH);
                if (p.tptSR)
                    table.group(p, HivTbReportTableModel.TPT_SR);
            }

            // Previous year
            var prevStartDt = startDt.AddYears(-1);
            var prevEndDt = endDt.AddYears(-1);
            var prevValidVisits = allVisits.Where(x => x.VisitDt >= prevStartDt && x.VisitDt < prevEndDt).ToList();
            var prevActivePatients = prevValidVisits.Select(x => x.PatientId).Distinct().ToList();
            
            var prevValidPatients = allPatients.Where(x => prevActivePatients.Contains(x.PatientId.Value)).ToList();
            var prevOutcomes = allOutcomes.Where(x => prevActivePatients.Contains(x.PatientId)).ToList();
            var prevAllVisits = allVisits.Where(x => prevActivePatients.Contains(x.PatientId)).ToList();
            List<HivTbReportDataModel> prevPtList = new List<HivTbReportDataModel>();

            foreach(var p in prevValidPatients)
            {
                var pt = new HivTbReportDataModel();
                pt.ptName = p.Name;
                pt.ptArtId = p.ArtId;
                pt.ptIngoId = p.IngoId;
                pt.ptGender = p.Gender;

                var age = DateTime.Now.Year - p.DOB.Year;
                if (p.DOB > DateTime.Now.AddYears(-age))
                    age--;
                pt.ptAge = age;

                var visits = prevAllVisits.Where(x => x.PatientId == p.PatientId).OrderBy(x => x.VisitDt).ToList();
                foreach(var v in visits)
                {
                    if (v.IPTStartDt.HasValue && v.IPTStartDt.Value >= prevStartDt && v.IPTStartDt.Value < prevEndDt && v.TptType==1)
                    {
                        pt.lyTptInitiate_INH = true;
                    }
                    if (v.IPTStartDt.HasValue && v.IPTStartDt.Value >= prevStartDt && v.IPTStartDt.Value < prevEndDt && v.TptType == 2)
                    {
                        pt.lyTptInitiate_SR = true;
                    }
                }

                var outVisit = allVisits.Where(x => x.PatientId == p.PatientId).OrderBy(x => x.VisitDt).ToList();
                foreach (var v in outVisit)
                {
                    // For IPT
                    if (pt.lyTptInitiate_INH)
                    {
                        if (v.IPTOutcome > 0)
                        {
                            pt.lyTptIncomplete_INH = false;

                            if (v.IPTOutcome == 2) // complete
                                pt.lyTptComplete_INH = true;

                            if (v.IPTOutcome == 3 || v.IPTOutcome == 4)
                                pt.lyTptIncomplete_INH = true;

                            if (v.IPTOutcome == 5)
                                pt.lyTptTbTx_INH = true;

                            if (v.IPTOutcome == 6)
                                pt.lyTptTrOut_INH = true;

                            break;
                        }
                        pt.lyTptIncomplete_INH = true;
                    }

                    // For 3HP
                    if (pt.lyTptInitiate_SR)
                    {
                        if (v.IPTOutcome > 0)
                        {
                            pt.lyTptIncomplete_SR = false;                            

                            if (v.IPTOutcome == 1) 
                                pt.lyTptComplete_SR = true;

                            if (v.IPTOutcome == 2 || v.IPTOutcome == 4 || v.IPTOutcome == 6 || v.IPTOutcome == 3)
                                pt.lyTptIncomplete_SR = true;

                            if (v.IPTOutcome == 5)
                                pt.lyTptTbTx_SR = true;

                            if (v.IPTOutcome == 7)
                                pt.lyTptTrOut_SR = true;

                            break;
                        }
                        pt.lyTptIncomplete_SR = true;
                    }
                }
                prevPtList.Add(pt);
            }

            foreach (var p in prevPtList)
            {
                table.group(p, HivTbReportTableModel.LY_TPT);
                table.group(p, HivTbReportTableModel.LY_TPT_TOUT);
                table.group(p, HivTbReportTableModel.LY_TPT_COMPLETE);
                table.group(p, HivTbReportTableModel.LY_TPT_INC);
                table.group(p, HivTbReportTableModel.LY_TPT_TB);
            }

            return table;
        }

        private void saveTable(HivTbReportTableModel table)
        {
            string templatePath = "./ReportForHIVTB.xlsx";
            FileInfo fi = new FileInfo(templatePath);
            if (!File.Exists(templatePath))
                return;

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var p = new ExcelPackage(fi))
            {
                var wb = p.Workbook;
                ExcelWorksheet ws = wb.Worksheets["Report"];

                ws.Cells[2, 1].Value = string.Format("ART Facility : {0}", ConfigurationModel.getCurrentSiteName());
                ws.Cells[3, 1].Value = string.Format("Period : Q{0}", qr);
                ws.Cells[3, 5].Value = string.Format("Year : {0}", startDt.Year);

                // PLHIV
                ws.Cells[8, 6].Value = table.PLHIV_NEW_M_14.Count;
                ws.Cells[8, 7].Value = table.PLHIV_NEW_F_14.Count;
                ws.Cells[8, 8].Value = table.PLHIV_NEW_M_15.Count;
                ws.Cells[8, 9].Value = table.PLHIV_NEW_F_15.Count;
                addDetailSheet(wb, "ART New 0-14", table.PLHIV_NEW_M_14, table.PLHIV_NEW_F_14);
                addDetailSheet(wb, "ART New over 15", table.PLHIV_NEW_M_15, table.PLHIV_NEW_F_15);                

                ws.Cells[8, 10].Value = table.PLHIV_YEAR_M_14.Count;
                ws.Cells[8, 11].Value = table.PLHIV_YEAR_F_14.Count;
                ws.Cells[8, 12].Value = table.PLHIV_YEAR_M_15.Count;
                ws.Cells[8, 13].Value = table.PLHIV_YEAR_F_15.Count;
                addDetailSheet(wb, "ART CY 0-14", table.PLHIV_YEAR_M_14, table.PLHIV_YEAR_F_14);
                addDetailSheet(wb, "ART CY over 15", table.PLHIV_YEAR_M_15, table.PLHIV_YEAR_F_15);

                ws.Cells[8, 14].Value = table.PLHIV_QR_M_14.Count;
                ws.Cells[8, 15].Value = table.PLHIV_QR_F_14.Count;
                ws.Cells[8, 16].Value = table.PLHIV_QR_M_15.Count;
                ws.Cells[8, 17].Value = table.PLHIV_QR_F_15.Count;
                addDetailSheet(wb, "ART Qr 0-14", table.PLHIV_QR_M_14, table.PLHIV_QR_F_14);
                addDetailSheet(wb, "ART Qr over 15", table.PLHIV_QR_M_15, table.PLHIV_QR_F_15);

                // TB Screen
                ws.Cells[9, 6].Value = table.TBScreen_NEW_M_14.Count;
                ws.Cells[9, 7].Value = table.TBScreen_NEW_F_14.Count;
                ws.Cells[9, 8].Value = table.TBScreen_NEW_M_15.Count;
                ws.Cells[9, 9].Value = table.TBScreen_NEW_F_15.Count;
                addDetailSheet(wb, "TB Screening New 0-14", table.TBScreen_NEW_M_14, table.TBScreen_NEW_F_14);
                addDetailSheet(wb, "TB Screening New over 15", table.TBScreen_NEW_M_15, table.TBScreen_NEW_F_15);


                ws.Cells[9, 10].Value = table.TBScreen_YEAR_M_14.Count;
                ws.Cells[9, 11].Value = table.TBScreen_YEAR_F_14.Count;
                ws.Cells[9, 12].Value = table.TBScreen_YEAR_M_15.Count;
                ws.Cells[9, 13].Value = table.TBScreen_YEAR_F_15.Count;
                addDetailSheet(wb, "TB Screening CY 0-14", table.TBScreen_YEAR_M_14, table.TBScreen_YEAR_F_14);
                addDetailSheet(wb, "TB Screening CY over 15", table.TBScreen_YEAR_M_15, table.TBScreen_YEAR_F_15);

                ws.Cells[9, 14].Value = table.TBScreen_QR_M_14.Count;
                ws.Cells[9, 15].Value = table.TBScreen_QR_F_14.Count;
                ws.Cells[9, 16].Value = table.TBScreen_QR_M_15.Count;
                ws.Cells[9, 17].Value = table.TBScreen_QR_F_15.Count;
                addDetailSheet(wb, "TB Screening Qr 0-14", table.TBScreen_QR_M_14, table.TBScreen_QR_F_14);
                addDetailSheet(wb, "TB Screening Qr over 15", table.TBScreen_QR_M_15, table.TBScreen_QR_F_15);

                // TB Evaluation
                ws.Cells[10, 6].Value = table.TBEval_NEW_M_14.Count;
                ws.Cells[10, 7].Value = table.TBEval_NEW_F_14.Count;
                ws.Cells[10, 8].Value = table.TBEval_NEW_M_15.Count;
                ws.Cells[10, 9].Value = table.TBEval_NEW_F_15.Count;
                addDetailSheet(wb, "TB Evaluation New 0-14", table.TBEval_NEW_M_14, table.TBEval_NEW_F_14);
                addDetailSheet(wb, "TB Evaluation New over 15", table.TBEval_NEW_M_15, table.TBEval_NEW_F_15);

                ws.Cells[10, 10].Value = table.TBEval_YEAR_M_14.Count;
                ws.Cells[10, 11].Value = table.TBEval_YEAR_F_14.Count;
                ws.Cells[10, 12].Value = table.TBEval_YEAR_M_15.Count;
                ws.Cells[10, 13].Value = table.TBEval_YEAR_F_15.Count;
                addDetailSheet(wb, "TB Evaluation CY 0-14", table.TBEval_YEAR_M_14, table.TBEval_YEAR_F_14);
                addDetailSheet(wb, "TB Evaluation CY over 15", table.TBEval_YEAR_M_15, table.TBEval_YEAR_F_15);

                ws.Cells[10, 14].Value = table.TBEval_QR_M_14.Count;
                ws.Cells[10, 15].Value = table.TBEval_QR_F_14.Count;
                ws.Cells[10, 16].Value = table.TBEval_QR_M_15.Count;
                ws.Cells[10, 17].Value = table.TBEval_QR_F_15.Count;
                addDetailSheet(wb, "TB Evaluation Qr 0-14", table.TBEval_QR_M_14, table.TBEval_QR_F_14);
                addDetailSheet(wb, "TB Evaluation Qr over 15", table.TBEval_QR_M_15, table.TBEval_QR_F_15);

                // TB Tx
                ws.Cells[11, 6].Value = table.TbTx_NEW_M_14.Count;
                ws.Cells[11, 7].Value = table.TbTx_NEW_F_14.Count;
                ws.Cells[11, 8].Value = table.TbTx_NEW_M_15.Count;
                ws.Cells[11, 9].Value = table.TbTx_NEW_F_15.Count;
                addDetailSheet(wb, "TB Tx New 0-14", table.TbTx_NEW_M_14, table.TbTx_NEW_F_14);
                addDetailSheet(wb, "TB Tx New over 15", table.TbTx_NEW_M_15, table.TbTx_NEW_F_15);

                ws.Cells[11, 10].Value = table.TbTx_YEAR_M_14.Count;
                ws.Cells[11, 11].Value = table.TbTx_YEAR_F_14.Count;
                ws.Cells[11, 12].Value = table.TbTx_YEAR_M_15.Count;
                ws.Cells[11, 13].Value = table.TbTx_YEAR_F_15.Count;
                addDetailSheet(wb, "TB Tx CY 0-14", table.TbTx_YEAR_M_14, table.TbTx_YEAR_F_14);
                addDetailSheet(wb, "TB Tx CY over 15", table.TbTx_YEAR_M_15, table.TbTx_YEAR_F_15);

                // TPT Eval
                ws.Cells[12, 6].Value = table.TptEval_NEW_M_14.Count;
                ws.Cells[12, 7].Value = table.TptEval_NEW_F_14.Count;
                ws.Cells[12, 8].Value = table.TptEval_NEW_M_15.Count;
                ws.Cells[12, 9].Value = table.TptEval_NEW_F_15.Count;
                addDetailSheet(wb, "TPT Eval New 0-14", table.TptEval_NEW_M_14, table.TptEval_NEW_F_14);
                addDetailSheet(wb, "TPT Eval New 15", table.TptEval_NEW_M_15, table.TptEval_NEW_F_15);

         
                ws.Cells[12, 10].Value = table.TptEval_YEAR_M_14.Count;
                ws.Cells[12, 11].Value = table.TptEval_YEAR_F_14.Count;
                ws.Cells[12, 12].Value = table.TptEval_YEAR_M_15.Count;
                ws.Cells[12, 13].Value = table.TptEval_YEAR_F_15.Count;
                addDetailSheet(wb, "TPT Eval CY 0-14", table.TptEval_YEAR_M_14, table.TptEval_YEAR_F_14);
                addDetailSheet(wb, "TPT Eval CY 15", table.TptEval_YEAR_M_15, table.TptEval_YEAR_F_15);    


                ws.Cells[12, 14].Value = table.TptEval_QR_M_14.Count;
                ws.Cells[12, 15].Value = table.TptEval_QR_F_14.Count;
                ws.Cells[12, 16].Value = table.TptEval_QR_M_15.Count;
                ws.Cells[12, 17].Value = table.TptEval_QR_F_15.Count;
                addDetailSheet(wb, "TPT Eval Qr 0-14", table.TptEval_QR_M_14, table.TptEval_QR_F_14);
                addDetailSheet(wb, "TPT Eval Qr 15", table.TptEval_QR_M_15, table.TptEval_QR_F_15);

                // TPT Eligible
                ws.Cells[13, 6].Value = table.TptElig_NEW_M_14.Count;
                ws.Cells[13, 7].Value = table.TptElig_NEW_F_14.Count;
                ws.Cells[13, 8].Value = table.TptElig_NEW_M_15.Count;
                ws.Cells[13, 9].Value = table.TptElig_NEW_F_15.Count;
                addDetailSheet(wb, "TPT Eligible New 0-14", table.TptElig_NEW_M_14, table.TptElig_NEW_F_14);
                addDetailSheet(wb, "TPT Eligible New 15", table.TptElig_NEW_M_15, table.TptElig_NEW_F_15);

                ws.Cells[13, 10].Value = table.TptElig_YEAR_M_14.Count;
                ws.Cells[13, 11].Value = table.TptElig_YEAR_F_14.Count;
                ws.Cells[13, 12].Value = table.TptElig_YEAR_M_15.Count;
                ws.Cells[13, 13].Value = table.TptElig_YEAR_F_15.Count;
                addDetailSheet(wb, "TPT Eligible CY 0-14", table.TptElig_YEAR_M_14, table.TptElig_YEAR_F_14);
                addDetailSheet(wb, "TPT Eligible CY 15", table.TptElig_YEAR_M_15, table.TptElig_YEAR_F_15);

                ws.Cells[13, 14].Value = table.TptElig_QR_M_14.Count;
                ws.Cells[13, 15].Value = table.TptElig_QR_F_14.Count;
                ws.Cells[13, 16].Value = table.TptElig_QR_M_15.Count;
                ws.Cells[13, 17].Value = table.TptElig_QR_F_15.Count;
                addDetailSheet(wb, "TPT Eligible Qr 0-14", table.TptElig_QR_M_14, table.TptElig_QR_F_14);
                addDetailSheet(wb, "TPT Eligible Qr 15", table.TptElig_QR_M_15, table.TptElig_QR_F_15);

                // TPT INH
                ws.Cells[14, 6].Value = table.Tpt_INH_NEW_M_14.Count;
                ws.Cells[14, 7].Value = table.Tpt_INH_NEW_F_14.Count;
                ws.Cells[14, 8].Value = table.Tpt_INH_NEW_M_15.Count;
                ws.Cells[14, 9].Value = table.Tpt_INH_NEW_F_15.Count;
                addDetailSheet(wb, "TPT INH New 0-14", table.Tpt_INH_NEW_M_14, table.Tpt_INH_NEW_F_14);
                addDetailSheet(wb, "TPT INH New 15", table.Tpt_INH_NEW_M_15, table.Tpt_INH_NEW_F_15);

                ws.Cells[14, 10].Value = table.Tpt_INH_YEAR_M_14.Count;
                ws.Cells[14, 11].Value = table.Tpt_INH_YEAR_F_14.Count;
                ws.Cells[14, 12].Value = table.Tpt_INH_YEAR_M_15.Count;
                ws.Cells[14, 13].Value = table.Tpt_INH_YEAR_F_15.Count;
                addDetailSheet(wb, "TPT INH CY 0-14", table.Tpt_INH_YEAR_M_14, table.Tpt_INH_YEAR_F_14);
                addDetailSheet(wb, "TPT INH CY 15", table.Tpt_INH_YEAR_M_15, table.Tpt_INH_YEAR_F_15);

                // TPT SR
                ws.Cells[15, 6].Value = table.Tpt_SR_NEW_M_14.Count;
                ws.Cells[15, 7].Value = table.Tpt_SR_NEW_F_14.Count;
                ws.Cells[15, 8].Value = table.Tpt_SR_NEW_M_15.Count;
                ws.Cells[15, 9].Value = table.Tpt_SR_NEW_F_15.Count;
                addDetailSheet(wb, "TPT SR New 0-14", table.Tpt_SR_NEW_M_14, table.Tpt_SR_NEW_F_14);
                addDetailSheet(wb, "TPT SR New 15", table.Tpt_SR_NEW_M_15, table.Tpt_SR_NEW_F_15);

                ws.Cells[15, 10].Value = table.Tpt_SR_YEAR_M_14.Count;
                ws.Cells[15, 11].Value = table.Tpt_SR_YEAR_F_14.Count;
                ws.Cells[15, 12].Value = table.Tpt_SR_YEAR_M_15.Count;
                ws.Cells[15, 13].Value = table.Tpt_SR_YEAR_F_15.Count;
                addDetailSheet(wb, "TPT SR CY 0-14", table.Tpt_SR_YEAR_M_14, table.Tpt_SR_YEAR_F_14);
                addDetailSheet(wb, "TPT SR CY 15", table.Tpt_SR_YEAR_M_15, table.Tpt_SR_YEAR_F_15);

                // Last Year
                ws.Cells[19, 1].Value = string.Format("Quarter: {0} of Year: {1}", qr, startDt.Year - 1);
                ws.Cells[18, 6].Value = table.Ly_Tpt_INH.Count;
                ws.Cells[18, 9].Value = table.Ly_Tpt_Tout_INH.Count;
                ws.Cells[18, 12].Value = table.Ly_Tpt_Com_INH.Count;
                ws.Cells[18, 15].Value = table.Ly_Tpt_InCom_INH.Count;
                ws.Cells[18, 18].Value = table.Ly_Tpt_Tb_INH.Count;
                addDetailSheet(wb, "LY INH", table.Ly_Tpt_INH);
                addDetailSheet(wb, "LY INH Transfer", table.Ly_Tpt_Tout_INH);
                addDetailSheet(wb, "LY INH Complete", table.Ly_Tpt_Com_INH);
                addDetailSheet(wb, "LY INH Incomplete", table.Ly_Tpt_InCom_INH);
                addDetailSheet(wb, "LY INH TB", table.Ly_Tpt_Tb_INH);

                ws.Cells[19, 6].Value = table.Ly_Tpt_SR.Count;
                ws.Cells[19, 9].Value = table.Ly_Tpt_Tout_SR.Count;
                ws.Cells[19, 12].Value = table.Ly_Tpt_Com_SR.Count;
                ws.Cells[19, 15].Value = table.Ly_Tpt_InCom_SR.Count;
                ws.Cells[19, 18].Value = table.Ly_Tpt_Tb_SR.Count;
                addDetailSheet(wb, "LY SR", table.Ly_Tpt_SR);
                addDetailSheet(wb, "LY SR Transfer", table.Ly_Tpt_Tout_SR);
                addDetailSheet(wb, "LY SR Complete", table.Ly_Tpt_Com_SR);
                addDetailSheet(wb, "LY SR Incomplete", table.Ly_Tpt_InCom_SR);
                addDetailSheet(wb, "LY SR TB", table.Ly_Tpt_Tb_SR);

                FileInfo outfile = new FileInfo(outputFileName);
                p.SaveAs(outfile);
            }
        }

        private void addDetailSheet(ExcelWorkbook wb, string name, List<HivTbReportDataModel> first, List<HivTbReportDataModel> second = null)
        {
            second = second ?? new List<HivTbReportDataModel>();
            int totalCount = first.Count + second.Count;
            if (totalCount == 0)
                return;

            var ws = wb.Worksheets.Add(name);
            ws.Cells[1, 1].Value = "No";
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
                ws.Cells[counter, 5].Value = pt.ptGender == 1 ? "Male" : "Female";
                counter++;
            }

            foreach (var pt in second)
            {
                ws.Cells[counter, 1].Value = counter - 1;
                ws.Cells[counter, 2].Value = pt.ptArtId;
                ws.Cells[counter, 3].Value = pt.ptIngoId;
                ws.Cells[counter, 4].Value = pt.ptName;
                ws.Cells[counter, 5].Value = pt.ptGender == 1 ? "Male" : "Female";
                counter++;
            }
        }
    }
}
