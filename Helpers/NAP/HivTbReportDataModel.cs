using System;
using System.Collections.Generic;

namespace OpenMRSLite.Helpers.NAP
{
    public class HivTbReportDataModel
    {
        public string ptName { get; set; }
        public string ptArtId { get; set; }
        public string ptIngoId { get; set; }
        public int ptGender { get; set; }
        public int ptAge { get; set; }
        public DateTime initiateDt { get; set; }
        public DateTime? transferOutDt { get; set; }
        public bool attend { get; set; }
        public bool newInitiate { get; set; }
        public bool currentQr { get; set; }
        public bool visitBefore { get; set; }
        public bool tbScreening { get; set; }
        public bool tbEval { get; set; }
        public bool tbTx { get; set; }
        public bool tptEval { get; set; }
        public bool tptEligible { get; set; }
        public bool tptINH { get; set; }
        public bool tptSR { get; set; }
        
        // last year
        public bool lyTptInitiate_INH { get; set; }
        public bool lyTptInitiate_SR { get; set; }

        public bool lyTptTrOut_INH { get; set; }    // T-Out
        public bool lyTptTrOut_SR { get; set; }

        public bool lyTptComplete_INH { get; set; }  // Complete
        public bool lyTptComplete_SR { get; set; }

        public bool lyTptIncomplete_INH { get; set; }   // Incomplete
        public bool lyTptIncomplete_SR { get; set; }

        public bool lyTptTbTx_INH { get; set; }  // TB
        public bool lyTptTbTx_SR { get; set; }

        //public int Tpt_Type { get; set; } 
        public HivTbReportDataModel()
        {

        }
    }

    public class HivTbReportTableModel
    {
        // PLHIV
        public List<HivTbReportDataModel> PLHIV_NEW_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> PLHIV_NEW_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> PLHIV_NEW_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> PLHIV_NEW_F_15 { get; set; } = new List<HivTbReportDataModel>();

        public List<HivTbReportDataModel> PLHIV_YEAR_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> PLHIV_YEAR_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> PLHIV_YEAR_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> PLHIV_YEAR_F_15 { get; set; } = new List<HivTbReportDataModel>();

        public List<HivTbReportDataModel> PLHIV_QR_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> PLHIV_QR_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> PLHIV_QR_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> PLHIV_QR_F_15 { get; set; } = new List<HivTbReportDataModel>();

        // TB Screen
        public List<HivTbReportDataModel> TBScreen_NEW_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TBScreen_NEW_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TBScreen_NEW_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TBScreen_NEW_F_15 { get; set; } = new List<HivTbReportDataModel>();

        public List<HivTbReportDataModel> TBScreen_YEAR_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TBScreen_YEAR_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TBScreen_YEAR_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TBScreen_YEAR_F_15 { get; set; } = new List<HivTbReportDataModel>();

        public List<HivTbReportDataModel> TBScreen_QR_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TBScreen_QR_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TBScreen_QR_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TBScreen_QR_F_15 { get; set; } = new List<HivTbReportDataModel>();

        // TB Evaluation
        public List<HivTbReportDataModel> TBEval_NEW_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TBEval_NEW_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TBEval_NEW_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TBEval_NEW_F_15 { get; set; } = new List<HivTbReportDataModel>();

        public List<HivTbReportDataModel> TBEval_YEAR_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TBEval_YEAR_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TBEval_YEAR_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TBEval_YEAR_F_15 { get; set; } = new List<HivTbReportDataModel>();

        public List<HivTbReportDataModel> TBEval_QR_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TBEval_QR_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TBEval_QR_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TBEval_QR_F_15 { get; set; } = new List<HivTbReportDataModel>();

        // TB Tx
        public List<HivTbReportDataModel> TbTx_NEW_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TbTx_NEW_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TbTx_NEW_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TbTx_NEW_F_15 { get; set; } = new List<HivTbReportDataModel>();

        public List<HivTbReportDataModel> TbTx_YEAR_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TbTx_YEAR_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TbTx_YEAR_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TbTx_YEAR_F_15 { get; set; } = new List<HivTbReportDataModel>();

        
        // TPT Evaluation
        public List<HivTbReportDataModel> TptEval_NEW_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TptEval_NEW_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TptEval_NEW_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TptEval_NEW_F_15 { get; set; } = new List<HivTbReportDataModel>();

        public List<HivTbReportDataModel> TptEval_YEAR_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TptEval_YEAR_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TptEval_YEAR_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TptEval_YEAR_F_15 { get; set; } = new List<HivTbReportDataModel>();

        public List<HivTbReportDataModel> TptEval_QR_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TptEval_QR_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TptEval_QR_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TptEval_QR_F_15 { get; set; } = new List<HivTbReportDataModel>();

        // TPT Eligible
        public List<HivTbReportDataModel> TptElig_NEW_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TptElig_NEW_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TptElig_NEW_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TptElig_NEW_F_15 { get; set; } = new List<HivTbReportDataModel>();

        public List<HivTbReportDataModel> TptElig_YEAR_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TptElig_YEAR_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TptElig_YEAR_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TptElig_YEAR_F_15 { get; set; } = new List<HivTbReportDataModel>();

        public List<HivTbReportDataModel> TptElig_QR_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TptElig_QR_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TptElig_QR_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> TptElig_QR_F_15 { get; set; } = new List<HivTbReportDataModel>();

        // TPT INH
        public List<HivTbReportDataModel> Tpt_INH_NEW_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Tpt_INH_NEW_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Tpt_INH_NEW_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Tpt_INH_NEW_F_15 { get; set; } = new List<HivTbReportDataModel>();

        public List<HivTbReportDataModel> Tpt_INH_YEAR_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Tpt_INH_YEAR_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Tpt_INH_YEAR_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Tpt_INH_YEAR_F_15 { get; set; } = new List<HivTbReportDataModel>();

        // TPT SR
        public List<HivTbReportDataModel> Tpt_SR_NEW_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Tpt_SR_NEW_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Tpt_SR_NEW_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Tpt_SR_NEW_F_15 { get; set; } = new List<HivTbReportDataModel>();

        public List<HivTbReportDataModel> Tpt_SR_YEAR_M_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Tpt_SR_YEAR_F_14 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Tpt_SR_YEAR_M_15 { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Tpt_SR_YEAR_F_15 { get; set; } = new List<HivTbReportDataModel>();

        // Last year
        public List<HivTbReportDataModel> Ly_Tpt_INH { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Ly_Tpt_SR { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Ly_Tpt_Tout_INH { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Ly_Tpt_Tout_SR { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Ly_Tpt_Com_INH { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Ly_Tpt_Com_SR { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Ly_Tpt_InCom_INH { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Ly_Tpt_InCom_SR { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Ly_Tpt_Tb_INH { get; set; } = new List<HivTbReportDataModel>();
        public List<HivTbReportDataModel> Ly_Tpt_Tb_SR { get; set; } = new List<HivTbReportDataModel>();

        #region CONST VARs
        const int MALE = 1;
        const int FEMALE = 2;

        public const int PLHIV = 1;
        public const int TB_Screening = 2;
        public const int TB_Eval = 3;
        public const int TB_Tx = 4;
        public const int TPT_Eval = 5;
        public const int TPT_Eligible = 6;
        public const int TPT_INH = 7;
        public const int TPT_SR = 8;

        public const int LY_TPT = 10;
        public const int LY_TPT_TOUT = 11;
        public const int LY_TPT_COMPLETE = 12;
        public const int LY_TPT_INC = 13;
        public const int LY_TPT_TB = 14;

        #endregion

        public void group(HivTbReportDataModel pt, int Line)
        {
            switch(Line)
            {
                case PLHIV:
                    {
                        if (pt.ptGender == MALE && pt.ptAge <= 14)
                        {
                            if (pt.newInitiate)
                                PLHIV_NEW_M_14.Add(pt);
                            if (pt.currentQr)
                                PLHIV_QR_M_14.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                PLHIV_YEAR_M_14.Add(pt);
                        }
                        else if (pt.ptGender == FEMALE && pt.ptAge <= 14)
                        {
                            if (pt.newInitiate)
                                PLHIV_NEW_F_14.Add(pt);
                            if (pt.currentQr)
                                PLHIV_QR_F_14.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                PLHIV_YEAR_F_14.Add(pt);
                        }
                        else if (pt.ptGender == MALE && pt.ptAge > 14)
                        {
                            if (pt.newInitiate)
                                PLHIV_NEW_M_15.Add(pt);
                            if (pt.currentQr)
                                PLHIV_QR_M_15.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                PLHIV_YEAR_M_15.Add(pt);
                        }
                        else if (pt.ptGender == FEMALE && pt.ptAge > 14)
                        {
                            if (pt.newInitiate)
                                PLHIV_NEW_F_15.Add(pt);
                            if (pt.currentQr)
                                PLHIV_QR_F_15.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                PLHIV_YEAR_F_15.Add(pt);
                        }
                    }
                    break;

                case TB_Screening:
                    {
                        if (pt.ptGender == MALE && pt.ptAge <= 14)
                        {
                            if (pt.newInitiate)
                                TBScreen_NEW_M_14.Add(pt);
                            if (pt.currentQr)
                                TBScreen_QR_M_14.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                TBScreen_YEAR_M_14.Add(pt);
                        }
                        else if (pt.ptGender == FEMALE && pt.ptAge <= 14)
                        {
                            if (pt.newInitiate)
                                TBScreen_NEW_F_14.Add(pt);
                            if (pt.currentQr)
                                TBScreen_QR_F_14.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                TBScreen_YEAR_F_14.Add(pt);
                        }
                        else if (pt.ptGender == MALE && pt.ptAge > 14)
                        {
                            if (pt.newInitiate)
                                TBScreen_NEW_M_15.Add(pt);
                            if (pt.currentQr)
                                TBScreen_QR_M_15.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                TBScreen_YEAR_M_15.Add(pt);
                        }
                        else if (pt.ptGender == FEMALE && pt.ptAge > 14)
                        {
                            if (pt.newInitiate)
                                TBScreen_NEW_F_15.Add(pt);
                            if (pt.currentQr)
                                TBScreen_QR_F_15.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                TBScreen_YEAR_F_15.Add(pt);
                        }
                    }
                    break;

                case TB_Eval:
                    {
                        if (pt.ptGender == MALE && pt.ptAge <= 14)
                        {
                            if (pt.newInitiate)
                                TBEval_NEW_M_14.Add(pt);
                            if (pt.currentQr)
                                TBEval_QR_M_14.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                TBEval_YEAR_M_14.Add(pt);
                        }
                        else if (pt.ptGender == FEMALE && pt.ptAge <= 14)
                        {
                            if (pt.newInitiate)
                                TBEval_NEW_F_14.Add(pt);
                            if (pt.currentQr)
                                TBEval_QR_F_14.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                TBEval_YEAR_F_14.Add(pt);
                        }
                        else if (pt.ptGender == MALE && pt.ptAge > 14)
                        {
                            if (pt.newInitiate)
                                TBEval_NEW_M_15.Add(pt);
                            if (pt.currentQr)
                                TBEval_QR_M_15.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                TBEval_YEAR_M_15.Add(pt);
                        }
                        else if (pt.ptGender == FEMALE && pt.ptAge > 14)
                        {
                            if (pt.newInitiate)
                                TBEval_NEW_F_15.Add(pt);
                            if (pt.currentQr)
                                TBEval_QR_F_15.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                TBEval_YEAR_F_15.Add(pt);
                        }
                    }
                    break;

                case TB_Tx:
                    {
                        if (pt.ptGender == MALE && pt.ptAge <= 14)
                        {
                            if (pt.newInitiate)
                                TbTx_NEW_M_14.Add(pt);
                            if (!pt.visitBefore)
                                TbTx_YEAR_M_14.Add(pt);
                        }
                        else if (pt.ptGender == FEMALE && pt.ptAge <= 14)
                        {
                            if (pt.newInitiate)
                                TbTx_NEW_F_14.Add(pt);
                            if (!pt.visitBefore)
                                TbTx_YEAR_F_14.Add(pt);
                        }
                        else if (pt.ptGender == MALE && pt.ptAge > 14)
                        {
                            if (pt.newInitiate)
                                TbTx_NEW_M_15.Add(pt);
                            if (!pt.visitBefore)
                                TbTx_YEAR_M_15.Add(pt);
                        }
                        else if (pt.ptGender == FEMALE && pt.ptAge > 14)
                        {
                            if (pt.newInitiate)
                                TbTx_NEW_F_15.Add(pt);
                            if (!pt.visitBefore)
                                TbTx_YEAR_F_15.Add(pt);
                        }
                    }
                    break;

                case TPT_Eval:
                    {
                        if (pt.ptGender == MALE && pt.ptAge <= 14)
                        {
                            if (pt.newInitiate)
                                TptEval_NEW_M_14.Add(pt);
                            if (pt.currentQr)
                                TptEval_QR_M_14.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                TptEval_YEAR_M_14.Add(pt);
                        }
                        else if (pt.ptGender == FEMALE && pt.ptAge <= 14)
                        {
                            if (pt.newInitiate)
                                TptEval_NEW_F_14.Add(pt);
                            if (pt.currentQr)
                                TptEval_QR_F_14.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                TptEval_YEAR_F_14.Add(pt);
                        }
                        else if (pt.ptGender == MALE && pt.ptAge > 14)
                        {
                            if (pt.newInitiate)
                                TptEval_NEW_M_15.Add(pt);
                            if (pt.currentQr)
                                TptEval_QR_M_15.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                TptEval_YEAR_M_15.Add(pt);
                        }
                        else if (pt.ptGender == FEMALE && pt.ptAge > 14)
                        {
                            if (pt.newInitiate)
                                TptEval_NEW_F_15.Add(pt);
                            if (pt.currentQr)
                                TptEval_QR_F_15.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                TptEval_YEAR_F_15.Add(pt);
                        }
                    }
                    break;

                case TPT_Eligible:
                    {
                        if (pt.ptGender == MALE && pt.ptAge <= 14)
                        {
                            if (pt.newInitiate)
                                TptElig_NEW_M_14.Add(pt);
                            if (pt.currentQr)
                                TptElig_QR_M_14.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                TptElig_YEAR_M_14.Add(pt);
                        }
                        else if (pt.ptGender == FEMALE && pt.ptAge <= 14)
                        {
                            if (pt.newInitiate)
                                TptElig_NEW_F_14.Add(pt);
                            if (pt.currentQr)
                                TptElig_QR_F_14.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                TptElig_YEAR_F_14.Add(pt);
                        }
                        else if (pt.ptGender == MALE && pt.ptAge > 14)
                        {
                            if (pt.newInitiate)
                                TptElig_NEW_M_15.Add(pt);
                            if (pt.currentQr)
                                TptElig_QR_M_15.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                TptElig_YEAR_M_15.Add(pt);
                        }
                        else if (pt.ptGender == FEMALE && pt.ptAge > 14)
                        {
                            if (pt.newInitiate)
                                TptElig_NEW_F_15.Add(pt);
                            if (pt.currentQr)
                                TptElig_QR_F_15.Add(pt);
                            if (pt.currentQr && !pt.visitBefore)
                                TptElig_YEAR_F_15.Add(pt);
                        }
                    }
                    break;

                case TPT_INH:
                    {
                        if (pt.ptGender == MALE && pt.ptAge <= 14)
                        {
                            if (pt.newInitiate)
                                Tpt_INH_NEW_M_14.Add(pt);
                            if (pt.currentQr)                               
                                Tpt_INH_YEAR_M_14.Add(pt);
                        }
                        else if (pt.ptGender == FEMALE && pt.ptAge <= 14)
                        {
                            if (pt.newInitiate)
                                Tpt_INH_NEW_F_14.Add(pt);
                            if (pt.currentQr)                                
                                Tpt_INH_YEAR_F_14.Add(pt);
                        }
                        else if (pt.ptGender == MALE && pt.ptAge > 14)
                        {
                            if (pt.newInitiate)
                                Tpt_INH_NEW_M_15.Add(pt);
                            if (pt.currentQr )
                                Tpt_INH_YEAR_M_15.Add(pt);
                        }
                        else if (pt.ptGender == FEMALE && pt.ptAge > 14)
                        {
                            if (pt.newInitiate)
                                Tpt_INH_NEW_F_15.Add(pt);
                            if (pt.currentQr)                          
                                Tpt_INH_YEAR_F_15.Add(pt);
                        }
                    }
                    break;

                case TPT_SR:
                    {
                        if (pt.ptGender == MALE && pt.ptAge <= 14)
                        {
                            if (pt.newInitiate)
                                Tpt_SR_NEW_M_14.Add(pt);
                            if (!pt.visitBefore)
                                Tpt_SR_YEAR_M_14.Add(pt);
                        }
                        else if (pt.ptGender == FEMALE && pt.ptAge <= 14)
                        {
                            if (pt.newInitiate)
                                Tpt_SR_NEW_F_14.Add(pt);
                            if (!pt.visitBefore)
                                Tpt_SR_YEAR_F_14.Add(pt);
                        }
                        else if (pt.ptGender == MALE && pt.ptAge > 14)
                        {
                            if (pt.newInitiate)
                                Tpt_SR_NEW_M_15.Add(pt);
                            if (!pt.visitBefore)
                                Tpt_SR_YEAR_M_15.Add(pt);
                        }
                        else if (pt.ptGender == FEMALE && pt.ptAge > 14)
                        {
                            if (pt.newInitiate)
                                Tpt_SR_NEW_F_15.Add(pt);
                            if (!pt.visitBefore)
                                Tpt_SR_YEAR_F_15.Add(pt);
                        }
                    }
                    break;

                case LY_TPT:
                    {
                        if (pt.lyTptInitiate_INH)
                            Ly_Tpt_INH.Add(pt);
                        else if (pt.lyTptInitiate_SR)
                            Ly_Tpt_SR.Add(pt);                            
                    }
                    break;
                case LY_TPT_TOUT:
                    {
                        if (pt.lyTptInitiate_INH && pt.lyTptTrOut_INH)
                            Ly_Tpt_Tout_INH.Add(pt);
                        else if (pt.lyTptInitiate_SR && pt.lyTptTrOut_SR)
                            Ly_Tpt_Tout_SR.Add(pt);
                    }
                    break;
                case LY_TPT_COMPLETE:
                    {
                        if (pt.lyTptInitiate_INH && pt.lyTptComplete_INH)
                            Ly_Tpt_Com_INH.Add(pt);
                        else if (pt.lyTptInitiate_SR && pt.lyTptComplete_SR)
                            Ly_Tpt_Com_SR.Add(pt);
                    }
                    break;
                case LY_TPT_INC:
                    {
                        if (pt.lyTptInitiate_INH && pt.lyTptIncomplete_INH)
                            Ly_Tpt_InCom_INH.Add(pt);
                        else if (pt.lyTptInitiate_SR && pt.lyTptIncomplete_SR)
                            Ly_Tpt_InCom_SR.Add(pt);
                    }
                    break;
                case LY_TPT_TB:
                    {
                        if (pt.lyTptInitiate_INH && pt.lyTptTbTx_INH)
                            Ly_Tpt_Tb_INH.Add(pt);
                        else if (pt.lyTptInitiate_SR && pt.lyTptTbTx_SR)
                            Ly_Tpt_Tb_SR.Add(pt);
                    }
                    break;
            }
        }
    }
}
