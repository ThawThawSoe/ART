using System;
using System.Collections.Generic;

namespace OpenMRSLite.Helpers.NAP
{
    public class HepCMonthlyReportTableModel    {
        public List<HepCReportDataModel> ptB_Vacci_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptB_Vacci_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptHbsAgResult_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptHbsAgResult_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptHbsAgResult_P_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptHbsAgResult_P_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptAntiHcvResult_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptAntiHcvResult_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptAntiHcvResult_P_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptAntiHcvResult_P_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptHcvRnaResult_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptHcvRnaResult_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptHcvRnaResult_P_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptHcvRnaResult_P_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptCirrStatus_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptCirrStatus_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptCirrStatus_C_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptCirrStatus_C_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptCirrStatus_D_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptCirrStatus_D_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptHCVPostiv_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptHCVPostiv_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptHIVPostiv_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptHIVPostiv_F { get; set; } = new List<HepCReportDataModel>();

        public List<HepCReportDataModel> ptHHHPostiv_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptHHHPostiv_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptTB_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptTB_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptTreatElig_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptTreatElig_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptTreatElig_Wait_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptTreatElig_Wait_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptTreatIniDate_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptTreatIniDate_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptIniTreatRegi_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptIniTreatRegi_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptIniTreatRegi_1_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptIniTreatRegi_1_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptIniTreatRegi_2_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptIniTreatRegi_2_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptIniTreatRegi_3_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptIniTreatRegi_3_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptIniTreatRegi_4_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptIniTreatRegi_4_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptIniTreatRegi_5_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptIniTreatRegi_5_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptTreatOutcome_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptTreatOutcome_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptTreatOutcome_def_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptTreatOutcome_def_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptTreatOutcome_dis_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptTreatOutcome_dis_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptCirrhosis_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptCirrhosis_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptCirrhosis_SVR_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptCirrhosis_SVR_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptCirrhosis_NoC_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptCirrhosis_NoC_F { get; set; } = new List<HepCReportDataModel>(); 
        public List<HepCReportDataModel> ptCirrhosis_No_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptCirrhosis_No_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptCirrhosis_SVR_No_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptCirrhosis_SVR_No_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptCirrhosis_NoC_No_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptCirrhosis_NoC_No_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptCirrhosis_death_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptCirrhosis_death_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptRiskFx_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptRiskFx_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptBlood_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptBlood_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptRenaldialysis_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptRenaldialysis_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptPeoplewhoInjectDrugs_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptPeoplewhoInjectDrugs_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptSugery_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptSugery_F{ get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptDentalreatment_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptDentalreatment_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptTatooing_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptTatooing_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptSexWorker_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptSexWorker_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptFamilyInfection_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptFamilyInfection_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptUnknown_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptUnknown_F { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptIniCounselling_M { get; set; } = new List<HepCReportDataModel>();
        public List<HepCReportDataModel> ptIniCounselling_F { get; set; } = new List<HepCReportDataModel>();

        #region CONST VARs
        const int MALE = 1;
        const int FEMALE = 2;              
        public const int LINE_1 = 1;
        public const int LINE_2_1 = 2;
        public const int LINE_2_2 = 3;
        public const int LINE_2_3 = 4;
        public const int LINE_2_4 = 5;
        public const int LINE_3_1 = 6;
        public const int LINE_3_2 = 7;
        public const int LINE_3_3 = 8;
        public const int LINE_3_3_1 = 9;
        public const int LINE_3_3_2 = 10;
        public const int LINE_3_4 = 11;
        public const int LINE_3_5 = 12;
        public const int LINE_3_6 = 13;
        public const int LINE_3_7 = 14;
        public const int LINE_4_1 = 15;
        public const int LINE_4_2 = 16;
        public const int LINE_4_3 = 17;
        public const int LINE_4_4 = 18;
        public const int LINE_4_5 = 19;
        public const int LINE_4_5_1 = 20;
        public const int LINE_4_5_2 = 21;
        public const int LINE_4_5_3 = 22;
        public const int LINE_4_5_4 = 23;
        public const int LINE_4_5_5 = 24;
        public const int LINE_4_6 = 25;
        public const int LINE_4_7 = 26;
        public const int LINE_4_8 = 27;
        public const int LINE_5_1 = 29;
        public const int LINE_5_1_1 = 30;
        public const int LINE_5_1_2 = 31;
        public const int LINE_5_2 = 32;
        public const int LINE_5_2_1 = 33;
        public const int LINE_5_2_2 = 34;        
        public const int LINE_5_3 = 35;
        public const int LINE_6_1 = 36;
        public const int LINE_6_2 = 37;
        public const int LINE_6_3 = 38;
        public const int LINE_6_4 = 39;
        public const int LINE_6_5 = 40;
        public const int LINE_6_6 = 41;
        public const int LINE_6_7 = 42;
        public const int LINE_6_8 = 43;
        public const int LINE_6_9 = 44;
        #endregion

        // Group By Report Line
        public void groupGender(HepCReportDataModel pt, int Line)
        {  
            switch (Line)
            {  //1.1
                case LINE_1:
                    if (pt.ptGender == MALE)
                        ptB_Vacci_M.Add(pt);
                    else
                        ptB_Vacci_F.Add(pt);
                    break;
                // 2.1
                case LINE_2_1:
                    if (pt.ptGender == MALE)
                        ptHbsAgResult_M.Add(pt);
                    else
                        ptHbsAgResult_F.Add(pt);
                    break;
                // 2.2
                case LINE_2_2:
                    if (pt.ptGender == MALE)
                        ptHbsAgResult_P_M.Add(pt);
                    else
                        ptHbsAgResult_P_F.Add(pt);
                    break;
                // 2.3
                case LINE_2_3:
                    if (pt.ptGender == MALE)
                        ptAntiHcvResult_M.Add(pt);
                    else
                        ptAntiHcvResult_F.Add(pt);
                    break;
                //2.4
                case LINE_2_4:
                    if (pt.ptGender == MALE)
                        ptAntiHcvResult_P_M.Add(pt);
                    else
                        ptAntiHcvResult_P_F.Add(pt);
                    break;
                // 3.1
                case LINE_3_1:
                    if (pt.ptGender == MALE)
                        ptHcvRnaResult_M.Add(pt);
                    else
                        ptHcvRnaResult_F.Add(pt);
                    break;
                // 3.2
                case LINE_3_2:
                    if (pt.ptGender == MALE)
                        ptHcvRnaResult_P_M.Add(pt);
                    else
                        ptHcvRnaResult_P_F.Add(pt);
                    break;
                // 3.3
                case LINE_3_3:
                    if (pt.ptGender == MALE)
                        ptCirrStatus_M.Add(pt);
                    else
                        ptCirrStatus_F.Add(pt);
                    break;
                // 3.3.1
                case LINE_3_3_1:
                    if (pt.ptGender == MALE)
                        ptCirrStatus_C_M.Add(pt);
                    else
                        ptCirrStatus_C_F.Add(pt);
                    break;
                // 3.3.2
                case LINE_3_3_2:
                    if (pt.ptGender == MALE)
                        ptCirrStatus_D_M.Add(pt);
                    else
                        ptCirrStatus_D_F.Add(pt);
                    break;
                // 3.4  
                case LINE_3_4:
                    if (pt.ptGender == MALE)
                        ptHCVPostiv_M.Add(pt);  
                    else
                        ptHCVPostiv_F.Add(pt);
                    break;
                // 3.5
                case LINE_3_5:
                    if (pt.ptGender == MALE)
                        ptHIVPostiv_M.Add(pt);
                    else
                        ptHIVPostiv_F.Add(pt);
                    break;
                //3.6
                case LINE_3_6:
                    if (pt.ptGender == MALE)
                        ptHHHPostiv_M.Add(pt);
                    else
                        ptHHHPostiv_F.Add(pt);
                    break;
                // 3.7
                case LINE_3_7:
                    if (pt.ptGender == MALE)
                        ptTB_M.Add(pt);
                    else
                        ptTB_F.Add(pt);
                    break;
                // 4.1
                case LINE_4_1:
                    if (pt.ptGender == MALE)
                        ptIniCounselling_M.Add(pt);
                    else
                        ptIniCounselling_F.Add(pt);
                    break;
                // 4.2
                case LINE_4_2:
                    if (pt.ptGender == MALE)
                        ptTreatElig_M.Add(pt);
                    else
                        ptTreatElig_F.Add(pt);
                    break;
                // 4.3
                case LINE_4_3:
                    if (pt.ptGender == MALE)
                        ptTreatElig_Wait_M.Add(pt);
                    else
                        ptTreatElig_Wait_F.Add(pt);
                    break;
                // 4.4
                case LINE_4_4:
                    if (pt.ptGender == MALE)
                        ptTreatIniDate_M.Add(pt);
                    else
                        ptTreatIniDate_F.Add(pt);
                    break;
                // 4.5
                case LINE_4_5:
                    if (pt.ptGender == MALE)
                        ptIniTreatRegi_M.Add(pt);
                    else
                        ptIniTreatRegi_F.Add(pt);
                    break;
                // 4.5.1
                case LINE_4_5_1:
                    if (pt.ptGender == MALE)
                        ptIniTreatRegi_1_M.Add(pt);
                    else
                        ptIniTreatRegi_1_F.Add(pt);
                    break;
                // 4.5.2
                case LINE_4_5_2:
                    if (pt.ptGender == MALE)
                        ptIniTreatRegi_2_M.Add(pt);
                    else
                        ptIniTreatRegi_2_F.Add(pt);
                    break;
                // 4.5.3
                case LINE_4_5_3:
                    if (pt.ptGender == MALE)
                        ptIniTreatRegi_3_M.Add(pt);
                    else
                        ptIniTreatRegi_3_F.Add(pt);
                    break;
                // 4.5.4
                case LINE_4_5_4:
                    if (pt.ptGender == MALE)
                        ptIniTreatRegi_4_M.Add(pt);
                    else
                        ptIniTreatRegi_4_F.Add(pt);
                    break;
                // 4.5.5
                case LINE_4_5_5:
                    if (pt.ptGender == MALE)
                        ptIniTreatRegi_5_M.Add(pt);
                    else
                        ptIniTreatRegi_5_F.Add(pt);
                    break;
                // 4.6
                case LINE_4_6:
                    if (pt.ptGender == MALE)
                        ptTreatOutcome_M.Add(pt);
                    else
                        ptTreatOutcome_F.Add(pt);
                    break;
                // 4.7
                case LINE_4_7:
                    if (pt.ptGender == MALE)
                        ptTreatOutcome_def_M.Add(pt);
                    else
                        ptTreatOutcome_def_F.Add(pt);
                    break;
                // 4.8
                case LINE_4_8:
                    if (pt.ptGender == MALE)
                        ptTreatOutcome_dis_M.Add(pt);
                    else
                        ptTreatOutcome_dis_F.Add(pt);
                    break;
                // 5.1
                case LINE_5_1:
                    if (pt.ptGender == MALE)
                        ptCirrhosis_M.Add(pt);
                    else
                        ptCirrhosis_F.Add(pt);
                    break;
                // 5.1.1
                case LINE_5_1_1:
                    if (pt.ptGender == MALE)
                        ptCirrhosis_SVR_M.Add(pt);
                    else
                        ptCirrhosis_SVR_F.Add(pt);
                    break;
                // 5.1.2
                case LINE_5_1_2:
                    if (pt.ptGender == MALE)
                        ptCirrhosis_NoC_M.Add(pt);
                    else
                        ptCirrhosis_NoC_F.Add(pt);
                    break;
                // 5.2
                case LINE_5_2:
                    if (pt.ptGender == MALE)
                        ptCirrhosis_No_M.Add(pt);
                    else
                        ptCirrhosis_No_F.Add(pt);
                    break;
                // 5.2.1
                case LINE_5_2_1:
                    if (pt.ptGender == MALE)
                        ptCirrhosis_SVR_No_M.Add(pt);
                    else
                        ptCirrhosis_SVR_No_F.Add(pt);
                    break;
                // 5.2.2
                case LINE_5_2_2:
                    if (pt.ptGender == MALE)
                        ptCirrhosis_NoC_No_M.Add(pt);
                    else
                        ptCirrhosis_NoC_No_F.Add(pt);
                    break; 
                 // 5.3
                case LINE_5_3:
                    if (pt.ptGender == MALE)
                        ptCirrhosis_death_M.Add(pt);
                    else
                        ptCirrhosis_death_F.Add(pt);
                    break;
                // 6_1
                case LINE_6_1:
                    if (pt.ptGender == MALE)
                        ptBlood_M.Add(pt);
                    else
                        ptBlood_F.Add(pt);
                    break;
                // 6_2
                case LINE_6_2:
                    if (pt.ptGender == MALE)
                        ptRenaldialysis_M.Add(pt);
                    else
                        ptRenaldialysis_F.Add(pt);
                    break;
                // 6_3
                case LINE_6_3:
                    if (pt.ptGender == MALE)
                        ptPeoplewhoInjectDrugs_M.Add(pt);
                    else
                        ptPeoplewhoInjectDrugs_F.Add(pt);
                    break;
                // 6_4
                case LINE_6_4:
                    if (pt.ptGender == MALE)
                        ptSugery_M.Add(pt);
                    else
                        ptSugery_F.Add(pt);
                    break;
                // 6_5
                case LINE_6_5:
                    if (pt.ptGender == MALE)
                        ptDentalreatment_M.Add(pt);
                    else
                        ptDentalreatment_F.Add(pt);
                    break;
                // 6_6
                case LINE_6_6:
                    if (pt.ptGender == MALE)
                        ptTatooing_M.Add(pt);
                    else
                        ptTatooing_F.Add(pt);
                    break;
                // 6_7
                case LINE_6_7:
                    if (pt.ptGender == MALE)
                        ptSexWorker_M.Add(pt);
                    else
                        ptSexWorker_F.Add(pt);
                    break;
                // 6_8
                case LINE_6_8:
                    if (pt.ptGender == MALE)
                        ptFamilyInfection_M.Add(pt);
                    else
                        ptFamilyInfection_F.Add(pt);
                    break;

                // 6_9
                case LINE_6_9:
                    if (pt.ptGender == MALE)
                        ptUnknown_M.Add(pt);
                    else
                        ptUnknown_F.Add(pt);
                    break;
            }
        }
    }
}

