using System;
using System.Collections.Generic;

namespace OpenMRSLite.Helpers.Sync
{
    /// <summary>
    /// The batch shape the hub's ingest route accepts. Field names are lowercase
    /// to match the JSON contract exactly - the route validates with a strict
    /// schema and rejects unknown shapes with 422.
    ///
    /// Ported from HubSync.Core (sync/src/HubSync.Core/CanonicalRecords.cs) rather
    /// than referenced: that library is netstandard2.0 and this application is
    /// .NET Framework 4.7, which has no netstandard.dll of its own. The contract
    /// is the hub's, not the library's, so the two copies must agree field for
    /// field - change one, change both.
    /// </summary>
    public sealed class IngestBatch
    {
        /// <summary>One of emr, lite, lis, dhis2, migration. OpenMRS Lite sends "lite".</summary>
        public string source { get; set; }

        /// <summary>Free text the hub stores against the import batch, for tracing.</summary>
        public string sourceRef { get; set; }

        /// <summary>The Windows account that ran this sync. Provenance, not a credential.</summary>
        public string submittedBy { get; set; }

        public List<IngestRecord> records { get; set; } = new List<IngestRecord>();
    }

    public sealed class IngestRecord
    {
        /// <summary>patient, visit, outcome or hepc.</summary>
        public string entity { get; set; }

        public Dictionary<string, object> payload { get; set; } = new Dictionary<string, object>();
    }

    /// <summary>The entity names the ingest route accepts.</summary>
    public static class SyncEntities
    {
        public const string Patient = "patient";
        public const string Visit = "visit";
        public const string Outcome = "outcome";
        public const string Hepc = "hepc";
    }

    /// <summary>
    /// Payload helpers shared by every record.
    ///
    /// A key is written only when there is something to say. An absent key means
    /// "the source did not record this"; an explicit null would mean "the source
    /// says there is no value". A steward resolving a staged record acts on those
    /// two differently, so the distinction is kept.
    /// </summary>
    internal static class Payload
    {
        public static void Text(Dictionary<string, object> p, string key, string value)
        {
            if (!string.IsNullOrWhiteSpace(value)) p[key] = value.Trim();
        }

        public static void Flag(Dictionary<string, object> p, string key, bool? value)
        {
            if (value.HasValue) p[key] = value.Value;
        }

        public static void Num(Dictionary<string, object> p, string key, double? value)
        {
            if (value.HasValue) p[key] = value.Value;
        }

        public static void Int(Dictionary<string, object> p, string key, int? value)
        {
            if (value.HasValue) p[key] = value.Value;
        }

        /// <summary>Date only, for the hub's `date` columns.</summary>
        public static void Date(Dictionary<string, object> p, string key, DateTime? value)
        {
            if (value.HasValue) p[key] = value.Value.ToString("yyyy-MM-dd");
        }

        /// <summary>
        /// For the hub's timestamptz columns. The database stores the clinic's
        /// wall clock with no zone, and this client runs at that clinic, so the
        /// machine's own offset is the correct reading of it. A bare local time
        /// would be read as UTC and move every visit by six and a half hours.
        /// </summary>
        public static void Stamp(Dictionary<string, object> p, string key, DateTime? value)
        {
            if (!value.HasValue) return;
            var local = DateTime.SpecifyKind(value.Value, DateTimeKind.Local);
            // Milliseconds included: the hub updates a patient or visit only when
            // this is strictly newer than its stored copy, so a change made in
            // the same second as the last one sent must still compare as newer.
            p[key] = new DateTimeOffset(local).ToString("yyyy-MM-ddTHH:mm:ss.fffzzz");
        }

        /// <summary>For the hub's text[] columns. An empty array is not sent.</summary>
        public static void List(Dictionary<string, object> p, string key, string[] value)
        {
            if (value != null && value.Length > 0) p[key] = value;
        }
    }

    /// <summary>
    /// A patient as the hub models one. Every property here has a hub column of
    /// the same name; name, address line, phone and the treatment supporter are
    /// identifying and deliberately have no home there, so they are not sent.
    /// </summary>
    public sealed class PatientRecord
    {
        /// <summary>The ART number - the patient's identity on both sides.</summary>
        public string SourceRef { get; set; }
        public DateTime? LocalUpdateAt { get; set; }
        public string Gender { get; set; }
        public DateTime? Dob { get; set; }
        public string ArtId { get; set; }
        public string PreArtId { get; set; }
        public string IngoName { get; set; }
        public string HcvId { get; set; }
        public string Region { get; set; }
        public string Township { get; set; }
        public string CityVillage { get; set; }
        public DateTime? HivTestDate { get; set; }
        public string HivTestPlace { get; set; }
        public DateTime? ArtStartDate { get; set; }
        public DateTime? EnrollDate { get; set; }
        public string ArtReceivedType { get; set; }
        /// <summary>For 'Earlier life-long ART': the first ART visit here, which the
        /// NAP procedures use instead of art_start_date.</summary>
        public DateTime? ArtContinueDate { get; set; }
        /// <summary>Ongoing, Missing, Loss to follow-up, Transferred out, Died, Unknown.</summary>
        public string CurrentStatus { get; set; }
        public DateTime? StatusUpdateDate { get; set; }
        public string InitialRegimen { get; set; }
        public string EntryPoint { get; set; }
        public string RiskFactor { get; set; }
        public string SecondaryRisk { get; set; }
        public bool? SubTherapy { get; set; }
        public string SubType { get; set; }
        public DateTime? SubStartDt { get; set; }
        public DateTime? SubEndDt { get; set; }
        public bool? Literacy { get; set; }
        public bool? Employment { get; set; }
        public string Alcoholism { get; set; }
        public int? Income { get; set; }
        public string MaritalStatus { get; set; }
        public string FacilityCode { get; set; }

        public Dictionary<string, object> ToPayload()
        {
            var p = new Dictionary<string, object> { { "source_ref", SourceRef } };

            Payload.Stamp(p, "local_update_at", LocalUpdateAt);
            Payload.Text(p, "gender", Gender);
            Payload.Date(p, "dob", Dob);
            Payload.Text(p, "art_id", ArtId);
            Payload.Text(p, "pre_art_id", PreArtId);
            Payload.Text(p, "ingo_name", IngoName);
            Payload.Text(p, "hcv_id", HcvId);
            Payload.Text(p, "region", Region);
            Payload.Text(p, "township", Township);
            Payload.Text(p, "city_village", CityVillage);
            Payload.Date(p, "hiv_test_date", HivTestDate);
            Payload.Text(p, "hiv_test_place", HivTestPlace);
            Payload.Date(p, "art_start_date", ArtStartDate);
            Payload.Date(p, "enroll_date", EnrollDate);
            Payload.Text(p, "art_received_type", ArtReceivedType);
            Payload.Date(p, "art_continue_date", ArtContinueDate);
            Payload.Text(p, "current_status", CurrentStatus);
            Payload.Date(p, "status_update_date", StatusUpdateDate);
            Payload.Text(p, "initial_regimen", InitialRegimen);
            Payload.Text(p, "entry_point", EntryPoint);
            Payload.Text(p, "risk_factor", RiskFactor);
            Payload.Text(p, "secondary_risk", SecondaryRisk);
            Payload.Flag(p, "sub_therapy", SubTherapy);
            Payload.Text(p, "sub_type", SubType);
            Payload.Date(p, "sub_start_dt", SubStartDt);
            Payload.Date(p, "sub_end_dt", SubEndDt);
            Payload.Flag(p, "literacy", Literacy);
            Payload.Flag(p, "employment", Employment);
            Payload.Text(p, "alcoholism", Alcoholism);
            Payload.Int(p, "income", Income);
            Payload.Text(p, "marital_status", MaritalStatus);
            Payload.Text(p, "facility_code", FacilityCode);

            return p;
        }
    }

    /// <summary>One flat visit row: observations, TB screening, TPT, regimen and labs.</summary>
    public sealed class VisitRecord
    {
        /// <summary>Visits.Uuid - the idempotency key, landing on visit.source_ref.</summary>
        public string SourceRef { get; set; }
        /// <summary>The patient's ART number, which the hub resolves the patient by.</summary>
        public string ArtId { get; set; }
        public DateTime? LocalUpdateAt { get; set; }
        public DateTime VisitDt { get; set; }
        public DateTime? NextDt { get; set; }
        /// <summary>New, Transfer in, Re-entry or LFU Restart - the entry side of the cascade.</summary>
        public string Enrollment { get; set; }
        public DateTime? ReenrollDt { get; set; }
        public DateTime? ArtRestartDt { get; set; }
        public string RegimenChangeType { get; set; }
        public string TptType { get; set; }
        public double? Weight { get; set; }
        public double? Height { get; set; }
        public string Who { get; set; }
        public string Adherence { get; set; }
        public string Prison { get; set; }
        public bool? Cpt { get; set; }
        public bool? Pregnancy { get; set; }
        public string[] Oi { get; set; }
        public bool? TbStatus { get; set; }
        public string TbType { get; set; }
        public DateTime? TbStartDt { get; set; }
        public string TbOutcome { get; set; }
        public bool? TbScreeningWl { get; set; }
        public bool? TbScreeningNs { get; set; }
        public bool? TbScreeningFvr { get; set; }
        public bool? TbScreeningCgh { get; set; }
        public bool? TbScreeningNos { get; set; }
        public bool? TbReferral { get; set; }
        public bool? TptChTbContact { get; set; }
        public bool? Tpt2Year { get; set; }
        public bool? TptLiverDisease { get; set; }
        public bool? TptEligibility { get; set; }
        public bool? TptDecision { get; set; }
        public DateTime? TptStartDt { get; set; }
        public string TptOutcome { get; set; }
        public DateTime? TptOutcomeDt { get; set; }
        public string RegimenName { get; set; }
        public int? RegimenLine { get; set; }
        public string Dosage { get; set; }
        public string[] SideEffect { get; set; }
        public DateTime? ArtStopDt { get; set; }
        public string HbsagResult { get; set; }
        public DateTime? HbsagDt { get; set; }
        public string HcvAbResult { get; set; }
        public DateTime? HcvAbResultDt { get; set; }
        public double? VlResult { get; set; }
        /// <summary>A suppressed load has no number: "undetectable" and "not tested"
        /// are different facts and one nullable number cannot hold both.</summary>
        public bool? VlUndetectable { get; set; }
        public DateTime? VlTestDt { get; set; }
        public DateTime? VlResultDt { get; set; }
        public double? Cd4Result { get; set; }
        public DateTime? Cd4TestDt { get; set; }
        public DateTime? Cd4ResultDt { get; set; }
        /// <summary>Serum creatinine as entered; Lite records no test or result date
        /// of its own, so both carry the visit date (hub migration 20261030090000).</summary>
        public double? CrResult { get; set; }
        public DateTime? CrTestDt { get; set; }
        public DateTime? CrResultDt { get; set; }
        public string FacilityCode { get; set; }

        public Dictionary<string, object> ToPayload()
        {
            var p = new Dictionary<string, object>
            {
                { "source_ref", SourceRef },
                { "art_id", ArtId },
            };

            Payload.Stamp(p, "local_update_at", LocalUpdateAt);
            Payload.Stamp(p, "visit_dt", VisitDt);
            Payload.Stamp(p, "next_dt", NextDt);
            Payload.Text(p, "enrollment", Enrollment);
            Payload.Date(p, "reenroll_dt", ReenrollDt);
            Payload.Date(p, "art_restart_dt", ArtRestartDt);
            Payload.Text(p, "regimen_change_type", RegimenChangeType);
            Payload.Text(p, "tpt_type", TptType);
            Payload.Num(p, "weight", Weight);
            Payload.Num(p, "height", Height);
            Payload.Text(p, "who", Who);
            Payload.Text(p, "adherence", Adherence);
            Payload.Text(p, "prison", Prison);
            Payload.Flag(p, "cpt", Cpt);
            Payload.Flag(p, "pregnancy", Pregnancy);
            Payload.List(p, "oi", Oi);

            Payload.Flag(p, "tb_status", TbStatus);
            Payload.Text(p, "tb_type", TbType);
            Payload.Date(p, "tb_start_dt", TbStartDt);
            Payload.Text(p, "tb_outcome", TbOutcome);
            Payload.Flag(p, "tb_screening_wl", TbScreeningWl);
            Payload.Flag(p, "tb_screening_ns", TbScreeningNs);
            Payload.Flag(p, "tb_screening_fvr", TbScreeningFvr);
            Payload.Flag(p, "tb_screening_cgh", TbScreeningCgh);
            Payload.Flag(p, "tb_screening_nos", TbScreeningNos);
            Payload.Flag(p, "tb_referral", TbReferral);

            Payload.Flag(p, "tpt_ch_tb_contact", TptChTbContact);
            Payload.Flag(p, "tpt_2_year", Tpt2Year);
            Payload.Flag(p, "tpt_liver_disease", TptLiverDisease);
            Payload.Flag(p, "tpt_eligibility", TptEligibility);
            Payload.Flag(p, "tpt_decision", TptDecision);
            Payload.Date(p, "tpt_start_dt", TptStartDt);
            Payload.Text(p, "tpt_outcome", TptOutcome);
            Payload.Date(p, "tpt_outcome_dt", TptOutcomeDt);

            Payload.Text(p, "regimen_name", RegimenName);
            Payload.Int(p, "regimen_line", RegimenLine);
            Payload.Text(p, "dosage", Dosage);
            Payload.List(p, "side_effect", SideEffect);
            Payload.Date(p, "art_stop_dt", ArtStopDt);

            Payload.Text(p, "hbsag_result", HbsagResult);
            Payload.Date(p, "hbsag_dt", HbsagDt);
            Payload.Text(p, "hcv_ab_result", HcvAbResult);
            Payload.Date(p, "hcv_ab_result_dt", HcvAbResultDt);

            Payload.Num(p, "vl_result", VlResult);
            Payload.Flag(p, "vl_undetectable", VlUndetectable);
            Payload.Date(p, "vl_test_dt", VlTestDt);
            Payload.Date(p, "vl_result_dt", VlResultDt);

            Payload.Num(p, "cd4_result", Cd4Result);
            Payload.Date(p, "cd4_test_dt", Cd4TestDt);
            Payload.Date(p, "cd4_result_dt", Cd4ResultDt);

            Payload.Num(p, "cr_result", CrResult);
            Payload.Date(p, "cr_test_dt", CrTestDt);
            Payload.Date(p, "cr_result_dt", CrResultDt);

            Payload.Text(p, "facility_code", FacilityCode);

            return p;
        }
    }

    /// <summary>
    /// A hepatitis C treatment course, landing on the hub's hepc_history - the
    /// whole NHCP monthly form is about this course.
    ///
    /// Several columns are CHECK-constrained on the hub (type, results,
    /// cirrhosis, eligibility, regimen, duration, SVR, outcome), and a value
    /// outside the list fails the whole record, so the adapter only ever puts
    /// values from those lists here.
    /// </summary>
    public sealed class HepcRecord
    {
        /// <summary>The patient's ART number: the staging key for the course. The hub links the course to the patient by art_id.</summary>
        public string SourceRef { get; set; }
        public string ArtId { get; set; }
        public DateTime? LocalUpdateAt { get; set; }
        public string HcvId { get; set; }
        public DateTime? EnrollDate { get; set; }
        /// <summary>'Co' or 'Mono'.</summary>
        public string Type { get; set; }
        /// <summary>Pipe-separated; the hub splits it into text[].</summary>
        public string RiskFactor { get; set; }
        public string Comorbidities { get; set; }
        /// <summary>Completed, Incompleted or Never been vaccinated - hepc_history.hbv_vaccine_status.</summary>
        public string HbvVaccineStatus { get; set; }
        public string HbsagResult { get; set; }
        public DateTime? HbsagResultDt { get; set; }
        public string HcvAbResult { get; set; }
        public DateTime? HcvAbResultDt { get; set; }
        public string HcvRnaResult { get; set; }
        public DateTime? HcvRnaResultDt { get; set; }
        public double? ApriScore { get; set; }
        public string CirrhosisStatus { get; set; }
        public bool? TbCoinfection { get; set; }
        public string Eligibility { get; set; }
        public DateTime? InitiationDt { get; set; }
        public string Regimen { get; set; }
        public int? Duration { get; set; }
        public DateTime? CompletionDt { get; set; }
        public string SvrResult { get; set; }
        public string Outcome { get; set; }
        public DateTime? OutcomeDt { get; set; }
        public string FacilityCode { get; set; }

        public Dictionary<string, object> ToPayload()
        {
            var p = new Dictionary<string, object>
            {
                { "source_ref", SourceRef },
                { "art_id", ArtId },
            };

            Payload.Stamp(p, "local_update_at", LocalUpdateAt);
            Payload.Text(p, "hcv_id", HcvId);
            Payload.Date(p, "enroll_date", EnrollDate);
            Payload.Text(p, "type", Type);
            Payload.Text(p, "risk_factor", RiskFactor);
            Payload.Text(p, "comorbidities", Comorbidities);
            Payload.Text(p, "hbv_vaccine_status", HbvVaccineStatus);
            Payload.Text(p, "hbsag_result", HbsagResult);
            Payload.Date(p, "hbsag_result_dt", HbsagResultDt);
            Payload.Text(p, "hcv_ab_result", HcvAbResult);
            Payload.Date(p, "hcv_ab_result_dt", HcvAbResultDt);
            Payload.Text(p, "hcv_rna_result", HcvRnaResult);
            Payload.Date(p, "hcv_rna_result_dt", HcvRnaResultDt);
            Payload.Num(p, "apri_score", ApriScore);
            Payload.Text(p, "cirrhosis_status", CirrhosisStatus);
            Payload.Flag(p, "tb_coinfection", TbCoinfection);
            Payload.Text(p, "eligibility", Eligibility);
            Payload.Date(p, "initiation_dt", InitiationDt);
            Payload.Text(p, "regimen", Regimen);
            Payload.Int(p, "duration", Duration);
            Payload.Date(p, "completion_dt", CompletionDt);
            Payload.Text(p, "svr_result", SvrResult);
            Payload.Text(p, "outcome", Outcome);
            Payload.Date(p, "outcome_dt", OutcomeDt);
            Payload.Text(p, "facility_code", FacilityCode);

            return p;
        }
    }

    /// <summary>
    /// A patient leaving care. Its own table here and on the hub, and the only
    /// place the hub learns a patient's status - without it a transferred-out or
    /// deceased patient would sync as though still in care.
    /// </summary>
    public sealed class OutcomeRecord
    {
        /// <summary>Outcomes.Uuid - the staging idempotency key.</summary>
        public string SourceRef { get; set; }
        public string ArtId { get; set; }
        /// <summary>transferred_out, died, lost_to_followup or stopped.</summary>
        public string Outcome { get; set; }
        public DateTime? ActualOutcomeDt { get; set; }
        public DateTime? ReportingOutcomeDt { get; set; }
        /// <summary>Where the patient went, as typed; the hub matches it to its facility list.</summary>
        public string TransferOutSite { get; set; }
        public string FacilityCode { get; set; }
        /// <summary>Outcomes.LastUpdated - the hub updates its copy only when this is newer.</summary>
        public DateTime? LocalUpdateAt { get; set; }

        public Dictionary<string, object> ToPayload()
        {
            var p = new Dictionary<string, object>
            {
                { "source_ref", SourceRef },
                { "art_id", ArtId },
            };

            Payload.Stamp(p, "local_update_at", LocalUpdateAt);
            Payload.Text(p, "outcome", Outcome);
            Payload.Date(p, "actual_outcome_dt", ActualOutcomeDt);
            Payload.Date(p, "reporting_outcome_dt", ReportingOutcomeDt);
            Payload.Text(p, "transfer_out_site", TransferOutSite);
            Payload.Text(p, "facility_code", FacilityCode);

            return p;
        }
    }
}
