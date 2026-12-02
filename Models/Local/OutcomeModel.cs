using OpenMRSLite.Helpers;
using OpenMRSLite.Models.V2;
using OpenMRSLite.Models.OpenMRS;
using SQLite;
using System;
using OpenMRSLite.Helpers.PSI;

namespace OpenMRSLite.Models.Local
{
    [Table("Outcomes")]
    public class OutcomeModel : ICloneable
    {
        [PrimaryKey, AutoIncrement]
        public int? OutcomeId { get; set; }

        // Stable identity that survives export/import and re-numbering, and what
        // the hub stores as the outcome's source_ref. New rows get one here; rows
        // predating it are filled in by LocalDb.BackfillUuids. Clone() keeps it,
        // which is right: the white card clones an outcome to edit it in place.
        [Indexed(Name = "IX_Outcomes_Uuid", Order = 1)]
        [Column("uuid")]
        public Guid Uuid { get; set; } = Guid.NewGuid();

        // When this row last changed, for incremental sync. Maintained by database
        // triggers (LocalDb.EnsureChangeStamps), not by the code that saves.
        [Indexed(Name = "IX_Outcomes_LastUpdated", Order = 1)]
        public DateTime? LastUpdated { get; set; }
        public int PatientId { get; set; }
        public int OutcomeType { get; set; }
        public DateTime? OutcomeDt { get; set; }
        public DateTime? OutcomeReportDt { get; set; }
        public string NewClinic { get; set; }
        public string NewClinicType { get; set; }

        public int TransferOutType { get; set; }


        #region creator and changed_by
        public int creator { get; set; }
        public DateTime date_created { get; set; }
        public int? changed_by { get; set; }
        public DateTime? date_changed { get; set; }

        #endregion
        public OutcomeModel()
        {

        }

        public OutcomeModel(V2.PatientModel old)
        {
            PatientId = old.PatientID;
            OutcomeType = old.OutcomeType;

            OutcomeDt = null;
            if (old.OutcomeDt != null)
                OutcomeDt = DateTime.Parse(old.OutcomeDt);

            OutcomeReportDt = null;
            if (old.OutcomeReportDt != null)
                OutcomeReportDt = DateTime.Parse(old.OutcomeReportDt);
            
            NewClinic = old.NewClinic;
        }

        public object Clone()
        {
            return this.MemberwiseClone();
        }

        public OutcomeModel(VisitDetailModel v)
        {
            /*if (p.current_status == "Died")
            {
                OutcomeType = GlobalVars.EOF_Death;
                OutcomeDt = p.status_update_date;
                OutcomeReportDt = p.status_update_date;
            }*/
            if (v.outcome != null && GlobalVars.RevOutcomeTypeDict.ContainsKey(v.outcome))
            {
                OutcomeType = GlobalVars.RevOutcomeTypeDict[v.outcome];
                //if(OutcomeType == GlobalVars.EOF_Death) OutcomeDt = v.actual_outcome_date;
                OutcomeDt = v.actual_outcome_date;
                OutcomeReportDt = v.reporting_outcome_date;
                NewClinic = v.transfer_out_site;
            }
        }

        public OutcomeModel(PsiArtStatusModel outcome)
        {
            if (!string.IsNullOrEmpty(outcome.statusDetail) && GlobalVars.PsiPatientOutcomes.ContainsKey(outcome.statusDetail))
            {
                OutcomeType = GlobalVars.PsiPatientOutcomes[outcome.statusDetail];
                OutcomeDt = outcome.statusDate;
                OutcomeReportDt = outcome.statusDate;
                if (outcome.statusDetail.ToLower().Contains("nap")) NewClinic = "NAP";
                else if (outcome.statusDetail.ToLower().Contains("top")) NewClinic = "INGO";
                else if (outcome.statusDetail.ToLower().Contains("private")) NewClinic = "Private Clinic";
            }
        }
    }
}
