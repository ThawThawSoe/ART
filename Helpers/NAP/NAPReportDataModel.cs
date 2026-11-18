using System;

namespace OpenMRSLite.Helpers.NAP
{
    public class NAPReportDataModel
    {
        public int? PatientId { get; set; }
        public string ptName { get; set; }
        public string ptSiteName { get; set; }
        public string ptArtId { get; set; }
        public string ptIngoId { get; set; }
        public int ptGender { get; set; }
        public DateTime? eofDt { get; set; }
        public DateTime? eofReprotDt { get; set; }
        public int eofType { get; set; }
        public int ArtHistoryType { get; set; }

        public DateTime? enrollDt { get; set; }
        public DateTime? OIDt { get; set; }
        public DateTime? WaitingDt { get; set; }
        public DateTime? initiateDt { get; set; }
        public DateTime? enrollTransferInDt { get; set; }
        public DateTime? transferInDt { get; set; }
        public DateTime? reentryDt { get; set; }
        public DateTime? restartDt { get; set; }
        public DateTime? deathReportDt { get; set; }
        public DateTime? transferOutDt { get; set; }
        public DateTime? lfuDt { get; set; }
        public int artLine { get; set; }
        public DateTime? stopDt { get; set; }
        public DateTime? subDt { get; set; }
        public DateTime? switchDt { get; set; }

        public DateTime? tbAssessmentDt { get; set; }
        public DateTime? tbTxStartDt { get; set; }
        public bool? tbTx { get; set; }
        public DateTime? tbTxStopDt { get; set; }
        public DateTime? adherenceDt { get; set; }
        public int adherenceLevel { get; set; }
        public int riskFx { get; set; }
        public int riskFx2 { get; set; }
        public string currentRegimen { get; set; }
        public string currentRegimenDosage { get; set; }

        // Lab
        public bool? HBV { get; set; }
        public DateTime? HBVDt { get; set; }
        public bool? HCV { get; set; }
        public DateTime? HCVDt { get; set; }
        public int? VL { get; set; }
        public string OIs { get; set; } = "";

        public DateTime lastVisitDt { get; set; }
        public DateTime lastAppointmentDt { get; set; }
        public int initialStatus { get; set; }
        public int lastStatus { get; set; }
        public int outcomeStatus { get; set; }
        public DateTime potentialLfuDt { get; set; }
        public bool Prison { get; set; }
        public string ReportLine { get; set; }

        //for 3.1 , filter before reporting date
        public DateTime? deathReportDtBefore { get; set; }        
        public DateTime? transferOutDtBefore { get; set; }
        public DateTime? stopDtBefore { get; set; }
        public bool sameMthLfuStop { get; set; } = false;

    }
}
