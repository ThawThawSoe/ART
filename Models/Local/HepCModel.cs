using SQLite;
using System;

namespace OpenMRSLite.Models.Local
{
    [Table("HepCHistories")]
    public class HepCModel : ICloneable
    {
        [PrimaryKey, AutoIncrement]
        public int? Id { get; set; }

        // When this row last changed, for incremental sync. Maintained by database
        // triggers (LocalDb.EnsureChangeStamps), not by the code that saves.
        // No Uuid: the hub links a patient's hepatitis C course to the patient
        // by ART number, one course per patient (see LiteSourceAdapter.ReadHepc).
        [Indexed(Name = "IX_HepCHistories_LastUpdated", Order = 1)]
        public DateTime? LastUpdated { get; set; }
        public int PatientId { get; set; }
        public DateTime? HepCVisitDate { get; set; }

        public string HepCTreatRegNo { get; set; }

        #region Hepc Type
        public bool CoHepC { get; set; }

  
        public bool MonoHepC { get; set; }

        #endregion

        #region risk factor
        public bool BloodTransfusion { get; set; }

     
        public bool Renaldialysis { get; set; }

     
        public bool Sugery { get; set; }

       
        public bool Dentalreatment { get; set; }

    
        public bool Tatooing { get; set; }

      
        public bool PeoplewhoInjectDrugs { get; set; }

        public bool UnsafeSex { get; set; }

     
        public bool FamilyInfection { get; set; }


        public bool Unknown { get; set; }

        #endregion

        #region comobidities
        public bool Nil { get; set; }
        public bool DiabetesMellitus { get; set; }
        public bool HepC_Alcoholism { get; set; }
        public bool MentalHealthDisorders { get; set; }

        
        public bool nash { get; set; }
        public bool Cancer { get; set; }

        public bool AutoimmuneDisorders { get; set; }

   
        public bool Hypertension { get; set; }

        public bool ChronicKidneyDisease { get; set; }

   
        public bool HepC_Como_Other { get; set; }

        #endregion

        #region antihcv 
        public int AntiHcvResult { get; set; }      
        public DateTime? AntiHcvTestDate { get; set; }
        public DateTime? AntiHcvResultDate { get; set; }    
        public string AntiHcvRemark { get; set; }
        #endregion


        #region HcvRna
        public int HcvRnaResult { get; set; }
        public DateTime? HcvRnaTestDate { get; set; }
        public DateTime? HcvRnaResultDate { get; set; }

        public string HcvRnaRemark { get; set; }



        #endregion

        #region hcvgeno
        public string HcvResult { get; set; }
        public DateTime? HcvTestDate { get; set; }
        public DateTime? HcvResultDate { get; set; }
        public string HcvRemark { get; set; }
        #endregion

        #region hbsag
        public int HbsAgResult { get; set; }
        public DateTime? HbsAgTestDate { get; set; }
        public DateTime? HbsAgResultDate { get; set; }
        public string HbsAgRemark { get; set; }
        #endregion

        #region bvaccination
        public bool Bvaccination_Comp { get; set; }
        public bool Bvaccination_ImComp { get; set; }     
        public bool Bvaccination_Never { get; set; }

        #endregion


        #region treatment assessment
        public string AST { get; set; }
        public string Platelets { get; set; }
        public string ApriScore { get; set; }
        public int CirrStatus { get; set; }
        public int HepaStatus { get; set; }
        public int TreatElig { get; set; }
        public int TBStatus { get; set; }

        #endregion

        #region previous treatemnt history
        public int PreTreatmentStatus { get; set; }
        public int PreRegi { get; set; }
        public int PreDosage { get; set; }
        public int PreTreatoutcome { get; set; }

        #endregion


        #region treatment initiatiation
        public DateTime? TreatIniDate { get; set; }
        public int IniTreatRegi { get; set; }
        public int IniDosage { get; set; }

        public int IniTreaDuration { get; set; }
        public string TreatRemark { get; set; }

        #endregion


        #region hcv treatment outcome
        public DateTime? TreatCompDate { get; set; }
        public DateTime? TreatOutDate { get; set; }
        public int HCV_VL_Test { get; set; }
        public int TreatOutcome { get; set; }
        public string TreatOutRemark { get; set; }
        #endregion

        #region creator and changed_by
        public int creator { get; set; }
        public DateTime date_created { get; set; }
        public int? changed_by { get; set; }
        public DateTime? date_changed { get; set; }

        #endregion


        public bool NonAlcoholic { get; set; }     

    
        public string SideEffect { get; set; }
        public string Como_Other { get; set; }
        public bool HepC_Msm { get; set; }
        public bool SexWorker { get; set; }
        public bool HealthCareWorker { get; set; }
        public bool HepCPeoplinjectdrugs { get; set; }
        public bool PLHIV { get; set; }
        public bool Fatigue { get; set; }
        public bool Headache { get; set; }
        public bool Diarrhoea { get; set; }
        public bool Nausea { get; set; }
        public bool Poor_Appetite { get; set; }
        public bool Pruritus { get; set; }
        public bool Rash { get; set; }
        public bool Insomnia { get; set; }
        public bool Muscle_Pain { get; set; }
       
        

        public HepCModel() { }

        public object Clone()
        {
            return this.MemberwiseClone();
        }
    }
}

