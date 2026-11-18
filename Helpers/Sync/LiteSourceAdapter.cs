using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OpenMRSLite.DAL;
using OpenMRSLite.Models.Local;
using SQLite;

namespace OpenMRSLite.Helpers.Sync
{
    /// <summary>
    /// Reads this installation's SQLite database and maps it to the hub's
    /// canonical records.
    ///
    /// The counterpart of HubSync's OpenMrsAdapter, which reads the OpenMRS
    /// admintool database over MySQL. The procedure is the same - page each
    /// entity from its own watermark, skip what the hub cannot key, report what
    /// cannot be translated - but the source differs in three ways that matter:
    ///
    ///  * There is no server. The data is the SQLite file this application
    ///    already has open, read through sqlite-net, so there is no connection
    ///    string, no credentials and no network on the read side.
    ///  * There are no date_changed columns. The change time is LastUpdated,
    ///    which database triggers maintain on every insert and update
    ///    (LocalDb.EnsureChangeStamps), because this schema is written from more
    ///    than thirty places and no single save path would catch them all.
    ///  * Coded values are integers resolved through GlobalVars' dictionaries,
    ///    where OpenMRS holds free text. A code with no entry is reported, not
    ///    guessed.
    ///
    /// Keys: a patient is keyed on the ART number - the programme's own
    /// identifier, the same wherever they attend. Visits and outcomes are keyed
    /// on their own Uuid, because they belong to the facility that recorded them.
    /// A patient with no usable ART number is not sent, and neither is anything
    /// hanging off them: the hub would have no patient to attach it to.
    /// </summary>
    public sealed class LiteSourceAdapter : ISourceAdapter
    {
        private readonly string _facilityCode;

        public LiteSourceAdapter(string facilityCode)
        {
            _facilityCode = facilityCode;
        }

        /// <summary>
        /// The database's own id, not a fixed name. Change database can point one
        /// installation at several databases, and a shared watermark would make
        /// whichever synced second resume from the first one's position and
        /// silently skip everything before it.
        /// </summary>
        public string StateKey
        {
            get
            {
                return string.IsNullOrWhiteSpace(GlobalConst.DbId)
                    ? "openmrs-lite"
                    : "openmrs-lite-" + GlobalConst.DbId;
            }
        }

        private static readonly string[] EntityList =
        {
            SyncEntities.Patient, SyncEntities.Visit, SyncEntities.Outcome, SyncEntities.Hepc,
        };

        public IReadOnlyList<string> Entities { get { return EntityList; } }

        public string ValidateSource()
        {
            var path = GlobalConst.LocalDbPath;
            if (string.IsNullOrWhiteSpace(path))
                return "No local database is configured.";

            try
            {
                var db = LocalDb.Instance.db;
                foreach (var table in new[] { "Patients", "Visits", "Outcomes", "HepCHistories" })
                {
                    var hasStamp = db.GetTableInfo(table).Any(c => c.Name == "LastUpdated");
                    if (!hasStamp)
                        return "The " + table + " table has no LastUpdated column, so changes cannot be tracked. " +
                               "Restart the application to upgrade the database, then try again.";
                }

                // Rows the triggers never reached cannot be selected by change
                // time, so they would never travel. Say so rather than sync
                // around them.
                var unstamped =
                    db.ExecuteScalar<int>("SELECT COUNT(*) FROM Patients WHERE LastUpdated IS NULL") +
                    db.ExecuteScalar<int>("SELECT COUNT(*) FROM Visits WHERE LastUpdated IS NULL") +
                    db.ExecuteScalar<int>("SELECT COUNT(*) FROM Outcomes WHERE LastUpdated IS NULL") +
                    db.ExecuteScalar<int>("SELECT COUNT(*) FROM HepCHistories WHERE LastUpdated IS NULL");
                if (unstamped > 0)
                    return unstamped + " record(s) have no change time and would never be sent. " +
                           "Restart the application so the database upgrade can finish, then try again.";
            }
            catch (Exception ex)
            {
                return "Cannot read the local database (" + path + "): " + ex.Message;
            }

            return null;
        }

        public Task<SourceBatch> ReadAsync(IReadOnlyDictionary<string, SyncPosition> since, int max, CancellationToken ct)
        {
            return Task.Run(() => Read(since, max, ct), ct);
        }

        private SourceBatch Read(IReadOnlyDictionary<string, SyncPosition> since, int max, CancellationToken ct)
        {
            var batch = new SourceBatch();
            var db = LocalDb.Instance.db;

            // PatientId -> raw ART number, for the visit and outcome reads: the hub
            // resolves both to their patient by ART number.
            var artIdByPatient = new Dictionary<int, string>();
            var artHistoryByPatient = new Dictionary<int, int>();
            foreach (var row in db.Query<PatientModel>("SELECT PatientId, ArtId, ArtHistoryType FROM Patients"))
            {
                if (!row.PatientId.HasValue) continue;
                artIdByPatient[row.PatientId.Value] = row.ArtId;
                artHistoryByPatient[row.PatientId.Value] = row.ArtHistoryType;
            }

            // ART numbers used by more than one patient in this database. The hub
            // keys patients on the number, so sending either patient would merge
            // the two - both sets of visits on one record, one patient's details
            // lost. Neither is sent, nor anything of theirs, until the number is
            // unique; UsableArtId refuses them and the engine logs the numbers.
            // Compared trimmed and case-insensitively, the way a person reads them.
            _duplicateArtIds = new HashSet<string>(
                db.Query<PatientModel>(
                    "SELECT UPPER(TRIM(ArtId)) AS ArtId FROM Patients WHERE ArtId IS NOT NULL AND TRIM(ArtId) <> '' " +
                    "GROUP BY UPPER(TRIM(ArtId)) HAVING COUNT(*) > 1").Select(p => p.ArtId),
                StringComparer.OrdinalIgnoreCase);

            ReleaseHeldPatients(db, artIdByPatient);
            SendCreatinineOnce(db, batch);

            ct.ThrowIfCancellationRequested();
            ReadPatients(db, batch, Since(since, SyncEntities.Patient), max);

            // Every changed patient goes before any visit, outcome or HepC
            // history. The hub writes each record as it arrives (hub migration
            // 20260929140000) and has nowhere to hold a visit whose patient it has
            // not got yet. So while there are more patients to read, this read
            // is patients only; the other entities keep their position (no
            // progress, so their watermarks stay) and are read once the patients
            // run dry.
            EntityProgress patients;
            if (batch.Progress.TryGetValue(SyncEntities.Patient, out patients) && patients.Saturated)
                return batch;

            ct.ThrowIfCancellationRequested();
            ReadVisits(db, batch, Since(since, SyncEntities.Visit), max, artIdByPatient, artHistoryByPatient);

            ct.ThrowIfCancellationRequested();
            ReadOutcomes(db, batch, Since(since, SyncEntities.Outcome), max, artIdByPatient);

            ct.ThrowIfCancellationRequested();
            ReadHepc(db, batch, Since(since, SyncEntities.Hepc), max, artIdByPatient);

            // Said once per run. A silent zero looks the same as "nothing changed".
            var heldBack = db.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM Patients WHERE ArtId IS NULL OR TRIM(ArtId) = ''");
            if (heldBack > 0)
                batch.Notes.Add(heldBack + " patient(s) have no ART number and were not sent, with their visits " +
                                "and outcomes. The ART number is the patient's identity in the hub. Enter the " +
                                "numbers and they will go on the next sync.");

            // Said once per run, whether or not this read reached their records:
            // the numbers are the backlog someone has to correct.
            foreach (var dup in _duplicateArtIds)
                if (!batch.DuplicateArtIds.ContainsKey(dup)) batch.DuplicateArtIds[dup] = 0;

            // Outcomes held back for having no date (ReadOutcomes), by patient.
            var dated = new DateTime(1901, 1, 1).Ticks; // Sane's cut-off
            batch.UndatedOutcomePatients.AddRange(db.Query<OutcomeModel>(
                "SELECT DISTINCT PatientId FROM Outcomes WHERE OutcomeType IN (?, ?) " +
                "AND (OutcomeDt IS NULL OR OutcomeDt < ?) AND (OutcomeReportDt IS NULL OR OutcomeReportDt < ?)",
                GlobalVars.EOF_Death, GlobalVars.EOF_TransferOut, dated, dated).Select(o => o.PatientId));

            // The same backlog by patient, the same tests UsableArtId applies.
            foreach (var kv in artIdByPatient)
            {
                if (string.IsNullOrWhiteSpace(kv.Value)) batch.NoArtPatients.Add(kv.Key);
                else if (_duplicateArtIds.Contains(kv.Value.Trim())) batch.DuplicateArtPatients.Add(kv.Key);
                else if (!ArtNumber.IsValid(kv.Value.Trim())) batch.BadArtPatients.Add(kv.Key);
            }

            return batch;
        }

        // ------------------------------------------------------------ patients

        private void ReadPatients(SQLiteConnection db, SourceBatch batch, SyncPosition since, int max)
        {
            var progress = new EntityProgress();
            batch.Progress[SyncEntities.Patient] = progress;

            var rows = db.Query<PatientModel>(
                "SELECT * FROM Patients WHERE " + After("PatientId") + " ORDER BY LastUpdated, PatientId LIMIT ?",
                since.At, since.At, since.Key, max);

            // Visit and outcome facts the patient row needs, for this page only.
            //  - enroll_date: the first visit here - the rule NAPMonthlyReport uses
            //    for rows 1 and 2, and what OpenMRSImporter writes.
            //  - art_continue_date: the first visit here with ARV drugs, for
            //    'Earlier life-long ART' patients, as OpenMRSImporter writes it.
            //  - status_update_date: when the current status was reached.
            var enrolled = new Dictionary<int, DateTime>();
            var firstArt = new Dictionary<int, DateTime>();
            var lastVisit = new Dictionary<int, DateTime>();
            var latestOutcome = new Dictionary<int, OutcomeModel>();
            if (rows.Count > 0)
            {
                var ids = string.Join(",", rows.Where(r => r.PatientId.HasValue).Select(r => r.PatientId.Value));
                foreach (var v in db.Query<VisitModel>(
                    "SELECT PatientId, MIN(VisitDt) AS VisitDt FROM Visits WHERE PatientId IN (" + ids + ") " +
                    "GROUP BY PatientId"))
                    enrolled[v.PatientId] = v.VisitDt;
                foreach (var v in db.Query<VisitModel>(
                    "SELECT PatientId, MIN(VisitDt) AS VisitDt FROM Visits WHERE PatientId IN (" + ids + ") " +
                    "AND ArtDrugCombined IS NOT NULL AND TRIM(ArtDrugCombined) <> '' GROUP BY PatientId"))
                    firstArt[v.PatientId] = v.VisitDt;
                foreach (var v in db.Query<VisitModel>(
                    "SELECT PatientId, MAX(VisitDt) AS VisitDt FROM Visits WHERE PatientId IN (" + ids + ") " +
                    "GROUP BY PatientId"))
                    lastVisit[v.PatientId] = v.VisitDt;
                foreach (var o in db.Query<OutcomeModel>(
                    "SELECT PatientId, OutcomeType, OutcomeDt, OutcomeReportDt FROM Outcomes " +
                    "WHERE PatientId IN (" + ids + ") ORDER BY OutcomeDt"))
                    latestOutcome[o.PatientId] = o;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);

            foreach (var pt in rows)
            {
                // The high-water mark moves for every row read, including skipped
                // ones: holding it back for an unsendable row re-reads it forever.
                progress.Saw(pt.LastUpdated, pt.PatientId);
                progress.Scanned++;

                var artId = UsableArtId(pt.ArtId, batch);
                if (artId == null) continue;
                if (!seen.Add(artId)) { progress.Duplicates++; continue; }

                var pid = pt.PatientId ?? -1;
                DateTime enrollDt, firstArtDt;
                var record = new PatientRecord
                {
                    SourceRef = artId,
                    ArtId = artId,
                    LocalUpdateAt = pt.LastUpdated,
                    Gender = MapGender(pt.Gender, batch),
                    Dob = Sane(pt.DOB),
                    PreArtId = pt.BlackBookId,
                    // Stored as the INGO's number; the name is what OpenMRS holds.
                    IngoName = IngoName(pt.IngoName, batch),
                    HcvId = pt.HepCTreatRegNo,
                    Region = pt.Region,
                    Township = pt.Township,
                    CityVillage = pt.Address,
                    HivTestDate = Sane(pt.HIVTestDt),
                    HivTestPlace = pt.HIVTestPlace,
                    ArtStartDate = Sane(pt.ArtStartDt),
                    EnrollDate = enrolled.TryGetValue(pid, out enrollDt) ? Sane(enrollDt) : null,
                    // The NAP procedures compare this against the exact text
                    // 'Earlier life-long ART', which is what the dictionary holds.
                    // Sent whenever it is recorded, as PatientDetailModel does.
                    ArtReceivedType = Lookup(GlobalVars.PrevArtTypeDict, pt.ArtHistoryType, "previous ART type", batch),
                    ArtContinueDate = pt.ArtHistoryType == GlobalVars.EARLIER_LIFE_LONG_ART &&
                                      firstArt.TryGetValue(pid, out firstArtDt)
                        ? Sane(firstArtDt) : null,
                    CurrentStatus = CurrentStatus(pt.CurrentStatus, batch),
                    StatusUpdateDate = StatusDate(pt.CurrentStatus, pid, latestOutcome, lastVisit),
                    InitialRegimen = pt.ArtStartRegimen,
                    EntryPoint = Lookup(GlobalVars.EntryPointsDict, pt.EntryPoint, "entry point", batch),
                    // Both fields use the one map (RiskLabels).
                    RiskFactor = RiskLabels(pt.RiskFactor, "risk factor", batch),
                    SecondaryRisk = RiskLabels(pt.RiskFactor2, "secondary risk", batch),
                    SubTherapy = pt.SubTherapy,
                    SubType = pt.TypeOfSub,
                    SubStartDt = Sane(pt.SubStartDt),
                    SubEndDt = Sane(pt.SubStopDt),
                    Literacy = pt.Literate,
                    Employment = pt.Employed,
                    Alcoholism = Lookup(GlobalVars.Alcoholism, pt.Alcoholism, "alcoholism", batch),
                    Income = pt.MonthlyIncome > 0 ? (int?)pt.MonthlyIncome : null,
                    MaritalStatus = Lookup(GlobalVars.MaritalDict, pt.MaritalStatus, "marital status", batch),
                    FacilityCode = _facilityCode,
                };

                batch.Records.Add(new IngestRecord { entity = SyncEntities.Patient, payload = record.ToPayload() });
                progress.Count++;
            }

            progress.Saturated = progress.Scanned >= max;
        }

        // -------------------------------------------------------------- visits

        private void ReadVisits(SQLiteConnection db, SourceBatch batch, SyncPosition since, int max,
            Dictionary<int, string> artIdByPatient, Dictionary<int, int> artHistoryByPatient)
        {
            var progress = new EntityProgress();
            batch.Progress[SyncEntities.Visit] = progress;

            var rows = db.Query<VisitModel>(
                "SELECT * FROM Visits WHERE " + After("VisitID") + " ORDER BY LastUpdated, VisitID LIMIT ?",
                since.At, since.At, since.Key, max);

            var entry = EnrollmentFor(db, rows, artHistoryByPatient);

            var seen = new HashSet<string>(StringComparer.Ordinal);

            foreach (var v in rows)
            {
                progress.Saw(v.LastUpdated, v.VisitID);
                progress.Scanned++;

                VisitEntry how;
                entry.TryGetValue(v.VisitID ?? -1, out how);

                string rawArtId;
                artIdByPatient.TryGetValue(v.PatientId, out rawArtId);
                var artId = UsableArtId(rawArtId, batch);
                if (artId == null || v.Uuid == Guid.Empty || Sane(v.VisitDt) == null) continue;

                var sourceRef = v.Uuid.ToString();
                if (!seen.Add(sourceRef)) { progress.Duplicates++; continue; }

                var record = new VisitRecord
                {
                    SourceRef = sourceRef,
                    ArtId = artId,
                    LocalUpdateAt = v.LastUpdated,
                    VisitDt = v.VisitDt,
                    NextDt = Sane(v.NextVisitDt),

                    Enrollment = how != null ? how.Enrollment : null,
                    ReenrollDt = how != null && how.ReEntry ? (DateTime?)v.VisitDt : null,

                    RegimenChangeType = RegimenChange(v.ArtChangeType, how != null && how.IsArtStart),
                    ArtRestartDt = IsRestart(v.ArtChangeType) ? (DateTime?)v.VisitDt : null,
                    ArtStopDt = v.ArtChangeType == GlobalVars.ART_STOP ? (DateTime?)v.VisitDt : null,

                    Weight = v.Weight > 0 ? (double?)v.Weight : null,
                    Height = v.Height > 0 ? (double?)v.Height : null,
                    // The spelling VisitDetailModel writes to OpenMRS, so both feeds agree.
                    Who = v.WHOStage > 0 ? "WHO stage " + v.WHOStage : null,
                    Adherence = Lookup(AdherenceByCode, v.ARTAdherence, "adherence", batch),
                    Prison = v.Prison ? "Yes" : null,
                    Cpt = v.CPT,
                    Pregnancy = v.Pregnancy,
                    Oi = OiLabels(v.OI, batch),

                    TbStatus = TbStatus(v.TBStatus, batch),
                    TbType = Lookup(GlobalVars.TbClassificationDict, v.TbClassification, "TB classification", batch),
                    TbStartDt = Sane(v.TbStartDt),
                    TbOutcome = Lookup(GlobalVars.TbOutcomeDict, v.TbOutcome, "TB outcome", batch),
                    TbScreeningWl = v.TbScreening_WtLoss,
                    TbScreeningNs = v.TbScreening_NtSweat,
                    TbScreeningFvr = v.TbScreening_Fever,
                    TbScreeningCgh = v.TbScreening_Cough,
                    TbScreeningNos = v.TbScreening_NoSign,
                    TbReferral = v.ReferTB,

                    TptType = TptType(v.TptType, batch),
                    TptChTbContact = v.IPTChildTBContact,
                    Tpt2Year = v.IPT2Years,
                    TptLiverDisease = v.IPTLiverDisease,
                    TptEligibility = v.IPTEligible,
                    TptDecision = v.IPTDecision,
                    TptStartDt = Sane(v.IPTStartDt),
                    // The outcome vocabulary depends on which regimen it was.
                    TptOutcome = v.TptType == 2
                        ? Lookup(GlobalVars.ThreeHpOutcomeDict, v.IPTOutcome, "3HP outcome", batch)
                        : Lookup(GlobalVars.IptOutcomeDict, v.IPTOutcome, "TPT outcome", batch),
                    TptOutcomeDt = Sane(v.IPTOutcomeDt),

                    RegimenName = v.ArtDrugCombined,
                    RegimenLine = v.ArtLine > 0 ? (int?)v.ArtLine : null,
                    // With the unit, as VisitDetailModel writes it: "300/300/50 mg".
                    Dosage = string.IsNullOrWhiteSpace(v.ArtDosageCombined) ? null
                           : v.ArtDosageCombined.Contains("mg") ? v.ArtDosageCombined
                           : v.ArtDosageCombined.Trim() + " mg",
                    SideEffect = SplitCodes(v.ARTSideEffects),

                    HbsagResult = Serology(v.HBV),
                    HbsagDt = Sane(v.HBVResultDt),
                    HcvAbResult = Serology(v.HCV),
                    HcvAbResultDt = Sane(v.HCVResultDt),

                    // Undetectable is a VL of 40 copies/mL or below - the agreed
                    // rule. It covers Lite's "Not detected" / "TND" code, which is
                    // GlobalVars.UNDETECTED (40), and the zeros entered for the
                    // same thing. The number goes as recorded as well, so a result
                    // such as 21 is kept; the hub counts a test and a suppression
                    // off either field.
                    VlResult = v.VL.HasValue ? (double?)v.VL.Value : null,
                    VlUndetectable = v.VL.HasValue && v.VL.Value <= GlobalVars.UNDETECTED ? (bool?)true : null,
                    VlTestDt = Sane(v.VLSampleCollectDt),
                    VlResultDt = Sane(v.VLResultDt),
                    Cd4Result = v.CD4.HasValue ? (double?)v.CD4.Value : null,
                    Cd4TestDt = Sane(v.CD4SampleCollectDt),
                    Cd4ResultDt = Sane(v.CD4ResultDt),
                    // Lite keeps the creatinine number only; the test and the
                    // result are taken as on the visit date.
                    CrResult = v.Cr.HasValue ? (double?)v.Cr.Value : null,
                    CrTestDt = v.Cr.HasValue ? Sane(v.VisitDt) : null,
                    CrResultDt = v.Cr.HasValue ? Sane(v.VisitDt) : null,

                    FacilityCode = _facilityCode,
                };

                batch.Records.Add(new IngestRecord { entity = SyncEntities.Visit, payload = record.ToPayload() });
                progress.Count++;
            }

            progress.Saturated = progress.Scanned >= max;
        }

        // ------------------------------------------------------------ outcomes

        /// <summary>
        /// Outcomes are their own table here, unlike OpenMRS where they sit on the
        /// visit row - so this is a straight read with its own watermark.
        ///
        /// Deaths and transfers out only. Loss to follow-up outcomes stay local:
        /// Lite writes them itself, on start-up, for every patient 85 days past an
        /// appointment, and the OpenMRS export (VisitDetailModel) leaves them out
        /// for the same reason. The patient's current status still says "Loss to
        /// follow-up", and a return is still sent as the visit's "LFU Restart".
        /// Filtered in the query, so a page is not filled with rows that are then
        /// thrown away.
        /// </summary>
        private void ReadOutcomes(SQLiteConnection db, SourceBatch batch, SyncPosition since, int max,
            Dictionary<int, string> artIdByPatient)
        {
            var progress = new EntityProgress();
            batch.Progress[SyncEntities.Outcome] = progress;

            var rows = db.Query<OutcomeModel>(
                "SELECT * FROM Outcomes WHERE " + After("OutcomeId") + " AND OutcomeType IN (?, ?) " +
                "ORDER BY LastUpdated, OutcomeId LIMIT ?",
                since.At, since.At, since.Key, GlobalVars.EOF_Death, GlobalVars.EOF_TransferOut, max);

            var seen = new HashSet<string>(StringComparer.Ordinal);

            foreach (var o in rows)
            {
                progress.Saw(o.LastUpdated, o.OutcomeId);
                progress.Scanned++;

                string rawArtId;
                artIdByPatient.TryGetValue(o.PatientId, out rawArtId);
                var artId = UsableArtId(rawArtId, batch);
                var outcome = MapOutcome(o.OutcomeType, batch);

                // The hub's outcome column is NOT NULL, so a record without one
                // could never be applied. The code is already on the unmapped list.
                if (artId == null || outcome == null || o.Uuid == Guid.Empty) continue;

                // Nor one with no date at all: the hub requires an outcome or a
                // report date (outcome_has_a_date), and refused these on every
                // sync. Held back instead, and listed by patient - see ReadAsync.
                if (Sane(o.OutcomeDt) == null && Sane(o.OutcomeReportDt) == null) continue;

                var sourceRef = o.Uuid.ToString();
                if (!seen.Add(sourceRef)) { progress.Duplicates++; continue; }

                var record = new OutcomeRecord
                {
                    SourceRef = sourceRef,
                    ArtId = artId,
                    Outcome = outcome,
                    ActualOutcomeDt = Sane(o.OutcomeDt),
                    // As VisitDetailModel does: the reporting date, or the actual one when none was recorded.
                    ReportingOutcomeDt = Sane(o.OutcomeReportDt) ?? Sane(o.OutcomeDt),
                    TransferOutSite = o.OutcomeType == GlobalVars.EOF_TransferOut ? o.NewClinic : null,
                    FacilityCode = _facilityCode,
                    LocalUpdateAt = o.LastUpdated,
                };

                batch.Records.Add(new IngestRecord { entity = SyncEntities.Outcome, payload = record.ToPayload() });
                progress.Count++;
            }

            progress.Saturated = progress.Scanned >= max;
        }

        // ----------------------------------------------------------- hepatitis C

        /// <summary>
        /// HepCHistories to the hub's hepc_history.
        ///
        /// Linked by the patient's ART number and nothing else. The hub finds the
        /// patient by art_id and stores the course against patient.patient_id -
        /// one course per patient (hub migration 20260929090000). Lite holds one
        /// hepatitis C record per patient and has no stable id of its own for it,
        /// so the ART number is also the source_ref: it is what makes a re-sent
        /// course replace its staged copy.
        ///
        /// The white card creates a HepC row for every patient it saves, filled or
        /// not. A row with nothing recorded is not sent: it would arrive as an
        /// empty treatment course and count towards the NHCP register.
        /// </summary>
        private void ReadHepc(SQLiteConnection db, SourceBatch batch, SyncPosition since, int max,
            Dictionary<int, string> artIdByPatient)
        {
            var progress = new EntityProgress();
            batch.Progress[SyncEntities.Hepc] = progress;

            var rows = db.Query<HepCModel>(
                "SELECT * FROM HepCHistories WHERE " + After("Id") + " ORDER BY LastUpdated, Id LIMIT ?",
                since.At, since.At, since.Key, max);

            // The patient-level hepatitis number, for rows that did not record one.
            var patientHcvId = new Dictionary<int, string>();
            foreach (var p in db.Query<PatientModel>(
                "SELECT PatientId, HepCTreatRegNo FROM Patients WHERE HepCTreatRegNo IS NOT NULL AND HepCTreatRegNo <> ''"))
                if (p.PatientId.HasValue) patientHcvId[p.PatientId.Value] = p.HepCTreatRegNo;

            // Later rows for the same patient replace earlier ones: one course per
            // ART number is what the key can hold.
            var byKey = new Dictionary<string, IngestRecord>(StringComparer.Ordinal);

            foreach (var h in rows)
            {
                progress.Saw(h.LastUpdated, h.Id);
                progress.Scanned++;

                if (!HasHepcData(h)) continue;

                string rawArtId;
                artIdByPatient.TryGetValue(h.PatientId, out rawArtId);
                var artId = UsableArtId(rawArtId, batch);
                if (artId == null) continue;

                string fallbackHcvId;
                patientHcvId.TryGetValue(h.PatientId, out fallbackHcvId);

                var initiation = Sane(h.TreatIniDate);
                var completion = Sane(h.TreatCompDate);
                var outcomeDt = Sane(h.TreatOutDate);
                // The hub refuses a course whose completion or outcome date is
                // before its start (constraint hepc_dates_ordered), which would
                // lose the whole record. Only the out-of-order date is left off,
                // and it is reported.
                if (initiation.HasValue && completion.HasValue && completion < initiation)
                {
                    Report(batch, "hepatitis C completion date before start date (ART " + artId + ")");
                    completion = null;
                }
                if (initiation.HasValue && outcomeDt.HasValue && outcomeDt < initiation)
                {
                    Report(batch, "hepatitis C outcome date before start date (ART " + artId + ")");
                    outcomeDt = null;
                }

                var record = new HepcRecord
                {
                    SourceRef = artId,
                    ArtId = artId,
                    LocalUpdateAt = h.LastUpdated,
                    HcvId = !string.IsNullOrWhiteSpace(h.HepCTreatRegNo) ? h.HepCTreatRegNo : fallbackHcvId,
                    EnrollDate = Sane(h.HepCVisitDate),
                    Type = h.CoHepC ? "Co" : h.MonoHepC ? "Mono" : null,
                    RiskFactor = HepcRiskFactors(h),
                    Comorbidities = HepcComorbidities(h),
                    // The white card's three radio buttons, in its own wording.
                    HbvVaccineStatus = h.Bvaccination_Comp ? "Completed"
                                     : h.Bvaccination_ImComp ? "Incompleted"
                                     : h.Bvaccination_Never ? "Never been vaccinated"
                                     : null,
                    HbsagResult = h.HbsAgResult == 1 ? "reactive" : h.HbsAgResult == 2 ? "non_reactive" : null,
                    HbsagResultDt = Sane(h.HbsAgResultDate),
                    HcvAbResult = PosNeg(h.AntiHcvResult),
                    HcvAbResultDt = Sane(h.AntiHcvResultDate),
                    // Detected / Not Detected on the form, positive / negative on the hub.
                    HcvRnaResult = PosNeg(h.HcvRnaResult),
                    HcvRnaResultDt = Sane(h.HcvRnaResultDate),
                    ApriScore = Apri(h.ApriScore, batch),
                    CirrhosisStatus = Pick(h.CirrStatus, "hepatitis C cirrhosis status", batch,
                        "No Cirrhosis", "Compensated Cirrhosis", "Decompensated Cirrhosis", "Unknown"),
                    // The HepC form's TB flag uses the TB assessment codes:
                    // 1 No TB, 2 TB, 3 Not done.
                    TbCoinfection = h.TBStatus == 2 ? (bool?)true : h.TBStatus == 1 ? (bool?)false : null,
                    Eligibility = Pick(h.TreatElig, "hepatitis C eligibility", batch,
                        "Eligible for treatment", "Not eligible for treatment", "On waiting list", "Refer to specialist"),
                    InitiationDt = initiation,
                    Regimen = Pick(h.IniTreatRegi, "hepatitis C regimen", batch,
                        "DCV/SOF", "LDV/SOF", "DCV/SOF+RBV", "LDV/SOF+RBV", "VEL/SOF", "Others"),
                    Duration = h.IniTreaDuration == 1 ? (int?)12 : h.IniTreaDuration == 2 ? (int?)24 : null,
                    CompletionDt = completion,
                    SvrResult = Pick(h.HCV_VL_Test, "hepatitis C SVR result", batch,
                        "Detected", "Not Detected", "Unknown"),
                    // The hub's spelling, which differs from the form's in two
                    // places: "Did not achieved SVR" and "...other cause".
                    Outcome = Pick(h.TreatOutcome, "hepatitis C outcome", batch,
                        "SVR Achieved", "Did not achieved SVR", "Treatment Defaulter", "Treatment Discontinued",
                        "Treatment Completed and SVR Not Done", "Death Attributable to HCV",
                        "Death Attributable to other cause"),
                    OutcomeDt = outcomeDt,
                    FacilityCode = _facilityCode,
                };

                if (byKey.ContainsKey(record.SourceRef)) progress.Duplicates++;
                byKey[record.SourceRef] = new IngestRecord { entity = SyncEntities.Hepc, payload = record.ToPayload() };
            }

            foreach (var r in byKey.Values)
            {
                batch.Records.Add(r);
                progress.Count++;
            }

            progress.Saturated = progress.Scanned >= max;
        }

        /// <summary>Anything recorded at all. See ReadHepc for why empty rows stay home.</summary>
        private static bool HasHepcData(HepCModel h)
        {
            return h.CoHepC || h.MonoHepC
                || h.AntiHcvResult == 1 || h.AntiHcvResult == 2
                || h.HcvRnaResult == 1 || h.HcvRnaResult == 2
                || h.HbsAgResult == 1 || h.HbsAgResult == 2
                || Sane(h.HepCVisitDate).HasValue || Sane(h.TreatIniDate).HasValue
                || (h.TreatElig >= 1 && h.TreatElig <= 4)
                || (h.IniTreatRegi >= 1 && h.IniTreatRegi <= 6)
                || (h.TreatOutcome >= 1 && h.TreatOutcome <= 7)
                || !string.IsNullOrWhiteSpace(h.HepCTreatRegNo);
        }

        /// <summary>1 Positive / Detected, 2 Negative / Not Detected; the blank third option is absence.</summary>
        private static string PosNeg(int code)
        {
            return code == 1 ? "positive" : code == 2 ? "negative" : null;
        }

        /// <summary>
        /// The n-th label of a HepC drop-down, whose options are numbered from 1
        /// in the order the white card lists them - which is also the hub's list.
        /// The trailing blank option and 0 are absence; anything else is reported.
        /// </summary>
        private static string Pick(int code, string what, SourceBatch batch, params string[] labels)
        {
            if (code >= 1 && code <= labels.Length) return labels[code - 1];
            if (code != 0 && code != labels.Length + 1) Report(batch, what + " code " + code);
            return null;
        }

        private static double? Apri(string value, SourceBatch batch)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            double d;
            if (double.TryParse(value.Trim(), System.Globalization.NumberStyles.Float,
                                System.Globalization.CultureInfo.InvariantCulture, out d)) return d;
            Report(batch, "APRI score \"" + value.Trim() + "\"");
            return null;
        }

        /// <summary>
        /// Risk factor ticks as the pipe-separated list NHCP rows 7.1 to 7.9 are
        /// counted from, in the wording of the facility hepc_history spec. The
        /// key-population ticks (MSM, sex worker, health care worker, people who
        /// inject drugs, PLHIV) have no hub column and are not sent.
        /// </summary>
        private static string HepcRiskFactors(HepCModel h)
        {
            var list = new List<string>();
            if (h.BloodTransfusion) list.Add("Blood transfusion");
            if (h.Renaldialysis) list.Add("Renal dialysis");
            if (h.PeoplewhoInjectDrugs) list.Add("Injection drug use");
            if (h.Sugery) list.Add("Surgery");
            if (h.Dentalreatment) list.Add("Dental treatment");
            if (h.Tatooing) list.Add("Tattoo");
            if (h.UnsafeSex) list.Add("Sexual");
            if (h.FamilyInfection) list.Add("Family member with chronic HCV");
            if (h.Unknown) list.Add("Unknown");
            return list.Count == 0 ? null : string.Join("|", list);
        }

        /// <summary>
        /// Every ticked comorbidity, pipe-separated, in the white card's own
        /// wording and order - the agreed map:
        ///
        ///   Nil                 -> "Nil"
        ///   DiabetesMellitus    -> "Diabetes Mellitus"
        ///   HepC_Alcoholism     -> "Alcoholism"
        ///   MentalHealthDisorders -> "Mental Health Disorders"
        ///   nash                -> "Non-alcoholic steatohepatits(NASH)"
        ///   Cancer              -> "Cancer"
        ///   AutoimmuneDisorders -> "Autoimmune Disorders"
        ///   Hypertension        -> "Hypertension"
        ///   ChronicKidneyDisease -> "Chronic Kidney Disease"
        ///   HepC_Como_Other     -> "Other"
        ///
        /// All true values are stored, "Nil" included, so the hub can tell a
        /// patient recorded as having none from one where nothing was recorded.
        /// The hub splits the list into hepc_history.comorbidities (text[]).
        /// </summary>
        private static string HepcComorbidities(HepCModel h)
        {
            var list = new List<string>();
            if (h.Nil) list.Add("Nil");
            if (h.DiabetesMellitus) list.Add("Diabetes Mellitus");
            if (h.HepC_Alcoholism) list.Add("Alcoholism");
            if (h.MentalHealthDisorders) list.Add("Mental Health Disorders");
            if (h.nash) list.Add("Non-alcoholic steatohepatits(NASH)");
            if (h.Cancer) list.Add("Cancer");
            if (h.AutoimmuneDisorders) list.Add("Autoimmune Disorders");
            if (h.Hypertension) list.Add("Hypertension");
            if (h.ChronicKidneyDisease) list.Add("Chronic Kidney Disease");
            if (h.HepC_Como_Other) list.Add("Other");
            return list.Count == 0 ? null : string.Join("|", list);
        }

        // ------------------------------------------------------------- mapping

        /// <summary>
        /// Makes sure a patient held back for their ART number is sent once the
        /// number is usable.
        ///
        /// Skipped rows still move the sync position on, so correcting a number
        /// has to mark the patient's records as changed again. Editing a patient
        /// on the white card does that already - it rewrites the patient and all
        /// their visits and outcomes. What it cannot reach is the other half of a
        /// duplicate: when one of two patients sharing a number is given a new
        /// one, the patient who keeps the number is not edited at all, and would
        /// never be sent.
        ///
        /// So the patients held back are kept in SyncHeldPatients, and any that are
        /// no longer held have every row of theirs touched, which the change-stamp
        /// triggers turn into a fresh LastUpdated - they go on this run or the next.
        /// Harmless on a dry run: it only marks records to be sent.
        /// </summary>
        /// <summary>
        /// Visits synced before creatinine was sent reached the hub without it, and
        /// nothing would send them again until they were edited. So, once per
        /// database, every visit with a creatinine result is touched, which the
        /// change-stamp trigger turns into a fresh LastUpdated: they go again with
        /// cr_result, cr_test_dt and cr_result_dt, and the hub updates the visit it
        /// already has. Recorded in SyncDoneOnce so it is not repeated. Harmless on
        /// a dry run: it only marks records to be sent.
        /// </summary>
        private static void SendCreatinineOnce(SQLiteConnection db, SourceBatch batch)
        {
            const string step = "creatinine-backfill";
            db.Execute("CREATE TABLE IF NOT EXISTS SyncDoneOnce (Step TEXT PRIMARY KEY, DoneAt TEXT)");
            if (db.ExecuteScalar<int>("SELECT COUNT(*) FROM SyncDoneOnce WHERE Step = ?", step) > 0) return;

            var marked = 0;
            db.RunInTransaction(() =>
            {
                marked = db.Execute("UPDATE Visits SET PatientId = PatientId WHERE Cr IS NOT NULL");
                db.Execute("INSERT INTO SyncDoneOnce (Step, DoneAt) VALUES (?, ?)",
                    step, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            });

            if (marked > 0)
                batch.Notes.Add(marked + " visit(s) with a creatinine result were marked to send again, " +
                                "so the server gets the creatinine for visits it already has.");
        }

        private void ReleaseHeldPatients(SQLiteConnection db, Dictionary<int, string> artIdByPatient)
        {
            db.Execute("CREATE TABLE IF NOT EXISTS SyncHeldPatients (PatientId INTEGER PRIMARY KEY)");

            var heldNow = new HashSet<int>(artIdByPatient
                .Where(kv => string.IsNullOrWhiteSpace(kv.Value)
                          || _duplicateArtIds.Contains(kv.Value.Trim())
                          || !ArtNumber.IsValid(kv.Value.Trim()))
                .Select(kv => kv.Key));

            var heldBefore = new HashSet<int>(
                db.Query<PatientModel>("SELECT PatientId FROM SyncHeldPatients")
                  .Where(p => p.PatientId.HasValue).Select(p => p.PatientId.Value));

            var released = heldBefore.Where(id => !heldNow.Contains(id) && artIdByPatient.ContainsKey(id)).ToList();
            var added = heldNow.Where(id => !heldBefore.Contains(id)).ToList();
            var gone = heldBefore.Where(id => !heldNow.Contains(id)).ToList();
            if (released.Count == 0 && added.Count == 0 && gone.Count == 0) return;

            db.RunInTransaction(() =>
            {
                foreach (var id in released)
                {
                    // Any UPDATE fires the stamp trigger; setting a column to itself
                    // changes nothing else.
                    db.Execute("UPDATE Patients SET ArtId = ArtId WHERE PatientId = ?", id);
                    db.Execute("UPDATE Visits SET PatientId = PatientId WHERE PatientId = ?", id);
                    db.Execute("UPDATE Outcomes SET PatientId = PatientId WHERE PatientId = ?", id);
                    db.Execute("UPDATE HepCHistories SET PatientId = PatientId WHERE PatientId = ?", id);
                }
                foreach (var id in gone) db.Execute("DELETE FROM SyncHeldPatients WHERE PatientId = ?", id);
                foreach (var id in added) db.Execute("INSERT OR IGNORE INTO SyncHeldPatients (PatientId) VALUES (?)", id);
            });
        }

        /// <summary>
        /// Marks records the hub did not write as changed, so the next sync sends
        /// them again. Called once, after the run: marking them during it would
        /// put them back ahead of the watermark and the same run would read them
        /// again.
        ///
        /// A visit, outcome or HepC history refused because its patient is not on
        /// the hub also marks the patient, so the next sync sends the patient
        /// first and the rest can follow.
        /// </summary>
        public int Requeue(IReadOnlyList<NotWrittenRecord> notWritten)
        {
            if (notWritten == null || notWritten.Count == 0) return 0;
            var db = LocalDb.Instance.db;
            var marked = 0;

            db.RunInTransaction(() =>
            {
                var patients = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var n in notWritten)
                {
                    Guid id;
                    // Any UPDATE fires the stamp trigger; setting a column to itself
                    // changes nothing else.
                    if (n.Entity == SyncEntities.Visit && Guid.TryParse(n.SourceRef, out id))
                        marked += db.Execute("UPDATE Visits SET PatientId = PatientId WHERE Uuid = ?", id);
                    else if (n.Entity == SyncEntities.Outcome && Guid.TryParse(n.SourceRef, out id))
                        marked += db.Execute("UPDATE Outcomes SET PatientId = PatientId WHERE Uuid = ?", id);
                    else if (n.Entity == SyncEntities.Hepc && !string.IsNullOrWhiteSpace(n.ArtId))
                        marked += db.Execute(
                            "UPDATE HepCHistories SET PatientId = PatientId WHERE PatientId IN " +
                            "(SELECT PatientId FROM Patients WHERE UPPER(TRIM(ArtId)) = UPPER(?))", n.ArtId.Trim());

                    if (!string.IsNullOrWhiteSpace(n.ArtId)) patients.Add(n.ArtId.Trim());
                }

                foreach (var art in patients)
                    marked += db.Execute("UPDATE Patients SET ArtId = ArtId WHERE UPPER(TRIM(ArtId)) = UPPER(?)", art);
            });

            return marked;
        }

        /// <summary>ART numbers shared by more than one patient; set at the start of each read.</summary>
        private HashSet<string> _duplicateArtIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// The ART number a record will be keyed on, or null if it cannot be used:
        /// blank, malformed, or used by more than one patient. Every record hangs
        /// off its patient's number, so a refused number holds back the patient
        /// and all their visits, outcomes and hepatitis C course alike.
        ///
        /// A malformed number is recorded against the raw value - spaces and all -
        /// because that is the string someone has to find in the register.
        /// </summary>
        private string UsableArtId(string artId, SourceBatch batch)
        {
            if (string.IsNullOrWhiteSpace(artId)) return null;

            var value = artId.Trim();
            int held;

            if (_duplicateArtIds.Contains(value))
            {
                var key = value.ToUpperInvariant();
                batch.DuplicateArtIds.TryGetValue(key, out held);
                batch.DuplicateArtIds[key] = held + 1;
                return null;
            }

            if (ArtNumber.IsValid(value)) return value;

            batch.RejectedArtIds.TryGetValue(artId, out held);
            batch.RejectedArtIds[artId] = held + 1;
            return null;
        }

        private static string MapOutcome(int code, SourceBatch batch)
        {
            // Only these two are read (see ReadOutcomes).
            if (code == GlobalVars.EOF_Death) return "died";
            if (code == GlobalVars.EOF_TransferOut) return "transferred_out";
            Report(batch, "outcome type code " + code);
            return null;
        }

        private static string MapGender(int code, SourceBatch batch)
        {
            if (code == 1) return "male";
            if (code == 2) return "female";
            if (code == 0) return null;
            Report(batch, "gender code " + code);
            return null;
        }

        /// <summary>TbAssessmentDict: 1 No TB, 2 TB, 3 Not Done. Not done is absence, not "no".</summary>
        private static bool? TbStatus(int code, SourceBatch batch)
        {
            if (code == 0 || code == 3) return null;
            if (code == 1) return false;
            if (code == 2) return true;
            Report(batch, "TB status code " + code);
            return null;
        }

        /// <summary>
        /// Spelled the way the hub's procedures match it: 'IPT' or '3HP Regimen'.
        /// The dictionary says '3HP', which would count as neither.
        /// </summary>
        private static string TptType(int code, SourceBatch batch)
        {
            if (code == 0) return null;
            if (code == GlobalVars.TPT_IPT) return "IPT";
            if (code == 2) return "3HP Regimen";
            Report(batch, "TPT type code " + code);
            return null;
        }

        /// <summary>
        /// visit_detail.regimen_change_type exactly as VisitDetailModel writes it
        /// to OpenMRS - which is the column HubSync reads - so both feeds carry one
        /// vocabulary: "Start" on the first ART visit when it was entered as a
        /// continuation, otherwise GlobalVars.ArtTypeDict (Continue, Substitute,
        /// Switch, Stop, Restart, Restart_Substitute, Restart_Switch).
        ///
        /// Not the drug-order strings ("Restart_Continue") this used before: those
        /// are OpenMRS's drug_order_processed, a different table HubSync never reads.
        /// </summary>
        private static string RegimenChange(int code, bool isArtStart)
        {
            if (isArtStart && code == GlobalVars.ART_Tx) return "Start";
            string text;
            return code > 0 && GlobalVars.ArtTypeDict.TryGetValue(code, out text) && !string.IsNullOrWhiteSpace(text)
                ? text : null;
        }

        /// <summary>How a visit entered the patient into care, for visits in a page.</summary>
        private sealed class VisitEntry
        {
            public string Enrollment;
            public bool ReEntry;
            public bool IsArtStart;
        }

        /// <summary>
        /// visit.enrollment - New, Transfer in, Re-entry, LFU Restart - worked out
        /// the way OpenMRSImporter works it out when it writes a Lite patient to
        /// OpenMRS, so a Lite facility reports the entry side of the cascade on the
        /// same rule an OpenMRS one does:
        ///
        ///  * the first visit with ARV drugs is "Transfer in" for an 'Earlier
        ///    life-long ART' patient and "New" otherwise;
        ///  * a later visit after a transfer out recorded since the previous visit
        ///    is "Re-entry" (and reenroll_dt);
        ///  * a later visit more than LFU_COUNT (85) days past the previous
        ///    appointment is "LFU Restart";
        ///
        /// the last two only when the previous visit dispensed ARVs, as there.
        ///
        /// It needs each patient's whole visit history, not just the visits in the
        /// page, so the history of the page's patients is read here.
        /// </summary>
        private static Dictionary<int, VisitEntry> EnrollmentFor(SQLiteConnection db, List<VisitModel> page,
            Dictionary<int, int> artHistoryByPatient)
        {
            var result = new Dictionary<int, VisitEntry>();
            if (page.Count == 0) return result;

            var ids = string.Join(",", page.Select(v => v.PatientId).Distinct());
            var history = db.Query<VisitModel>(
                "SELECT VisitID, PatientId, VisitDt, NextVisitDt, ArtDrugCombined FROM Visits " +
                "WHERE PatientId IN (" + ids + ") ORDER BY PatientId, VisitDt, VisitID");
            var transfersOut = db.Query<OutcomeModel>(
                    "SELECT PatientId, OutcomeDt, OutcomeReportDt FROM Outcomes " +
                    "WHERE OutcomeType = ? AND PatientId IN (" + ids + ")", GlobalVars.EOF_TransferOut)
                .GroupBy(o => o.PatientId)
                .ToDictionary(g => g.Key, g => g.Select(o => (o.OutcomeReportDt ?? o.OutcomeDt)).Where(d => d.HasValue)
                                                  .Select(d => d.Value.Date).ToList());

            foreach (var patient in history.GroupBy(v => v.PatientId))
            {
                int artHistory;
                artHistoryByPatient.TryGetValue(patient.Key, out artHistory);
                List<DateTime> touts;
                transfersOut.TryGetValue(patient.Key, out touts);

                VisitModel prev = null;
                var artStarted = false;
                foreach (var v in patient)
                {
                    var hasArv = !string.IsNullOrWhiteSpace(v.ArtDrugCombined);
                    var e = new VisitEntry();

                    if (!artStarted && hasArv)
                    {
                        e.IsArtStart = true;
                        e.Enrollment = artHistory == GlobalVars.EARLIER_LIFE_LONG_ART ? "Transfer in" : "New";
                        artStarted = true;
                    }
                    else if (prev != null && !string.IsNullOrWhiteSpace(prev.ArtDrugCombined))
                    {
                        var from = prev.VisitDt.Date;
                        var to = v.VisitDt.Date;
                        if (touts != null && touts.Any(d => d >= from && d < to))
                        {
                            e.Enrollment = "Re-entry";
                            e.ReEntry = true;
                        }
                        else if (Sane(prev.NextVisitDt).HasValue &&
                                 to > prev.NextVisitDt.Date.AddDays(GlobalVars.LFU_COUNT))
                        {
                            e.Enrollment = "LFU Restart";
                        }
                    }

                    if (v.VisitID.HasValue) result[v.VisitID.Value] = e;
                    prev = v;
                }
            }
            return result;
        }

        /// <summary>
        /// OI code -> the label sent to the hub. The reverse of the agreed
        /// label -> code list (GlobalVars.loadRevOiDict):
        ///
        ///   Tubercluosis / Pulmonary Tuberculosis  PTB    Diarrhoea                    D
        ///   Extrapulmonary Tuberculosis            ETB    Cryptococcal meningitis      M
        ///   Multidrugs resistant TB                MDRTB  Pneumocystis jerovici pn.    PCP
        ///   Candidiasis / Orophyrangeal Cand. /    OC     Cytomegalovirus              CMV
        ///     Recurrent vaginal candidiasis               Penicilliosis                P
        ///   Oesophageal Candidiasis                OesC   Herpes Zoster                Z
        ///   Histoplasmosis                         HIS    Genital herpes               H
        ///   Progressive Generalized Lymphaden.     PGL    Toxoplasmosis                T
        ///   Pruritic papular eruptions             PPE    Scabies                      S
        ///   Seborrhoeic Pruritic                   SD     Wasting syndrome             W
        ///   Other                                  Other
        ///
        /// Where the list gives a code more than one label, the specific one is
        /// sent: PTB as "Pulmonary Tuberculosis" rather than the misspelt
        /// "Tubercluosis", OC as "Orophyrangeal Candidiasis" rather than the
        /// general "Candidiasis" or "Recurrent vaginal candidiasis" - the same
        /// labels the OpenMRS export writes.
        ///
        /// Kept here rather than read from GlobalVars.RevOiDcit: that is filled
        /// only when an importer runs, so in a normal session it is empty.
        /// </summary>
        private static readonly Dictionary<string, string> OiLabelByCode =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "PTB", "Pulmonary Tuberculosis" },
                { "ETB", "Extrapulmonary Tuberculosis" },
                { "MDRTB", "Multidrugs resistant TB" },
                { "OC", "Orophyrangeal Candidiasis" },
                { "D", "Diarrhoea" },
                { "M", "Cryptococcal meningitis" },
                { "PCP", "Pneumocystis jerovici pneumonia" },
                { "CMV", "Cytomegalovirus" },
                { "P", "Penicilliosis" },
                { "Z", "Herpes Zoster" },
                { "H", "Genital herpes" },
                { "HIS", "Histoplasmosis" },
                { "PGL", "Progressive Generalized Lymphadenopathy" },
                { "T", "Toxoplasmosis" },
                { "OesC", "Oesophageal Candidiasis" },
                { "PPE", "Pruritic papular eruptions" },
                { "S", "Scabies" },
                { "SD", "Seborrhoeic Pruritic" },
                { "W", "Wasting syndrome" },
                { "Other", "Other" },
            };

        /// <summary>
        /// Risk factor code -> the label sent to the hub, for risk_factor and
        /// secondary_risk alike. The agreed list:
        ///
        ///   1       Men sex with men (MSM)
        ///   1 &lt;&lt; 1  Transgender women (TGW)
        ///   1 &lt;&lt; 2  Sex Worker (SW)
        ///   1 &lt;&lt; 3  People who inject drugs (PWID)
        ///   1 &lt;&lt; 4  Others
        ///
        /// Not GlobalVars.RiskFactorDict, which feeds the white card and the
        /// OpenMRS export with older wording ("Sex work (SW)", "Injection drug
        /// use (IDU)"). That wording matters on the hub: NAP row 6 recognises a
        /// sex worker by "sex worker", so "Sex work (SW)" was counted as "other".
        /// Every label here lands in its intended column.
        /// </summary>
        private static readonly KeyValuePair<int, string>[] RiskLabelByCode =
        {
            new KeyValuePair<int, string>(1, "Men sex with men (MSM)"),
            new KeyValuePair<int, string>(1 << 1, "Transgender women (TGW)"),
            new KeyValuePair<int, string>(1 << 2, "Sex Worker (SW)"),
            new KeyValuePair<int, string>(1 << 3, "People who inject drugs (PWID)"),
            new KeyValuePair<int, string>(1 << 4, "Others"),
        };

        /// <summary>
        /// The codes are bit flags, so one value can hold more than one risk. Each
        /// set bit becomes its label, joined by "|" - the separator the hub splits
        /// risk lists on, and more than one risk is what NAP row 6.6 counts as
        /// multiple. 0 is "not recorded"; a bit with no label is reported.
        /// </summary>
        private static string RiskLabels(int code, string what, SourceBatch batch)
        {
            if (code <= 0) return null;

            var labels = new List<string>();
            var known = 0;
            foreach (var pair in RiskLabelByCode)
            {
                if ((code & pair.Key) != 0) labels.Add(pair.Value);
                known |= pair.Key;
            }
            if ((code & ~known) != 0) Report(batch, what + " code " + code);
            return labels.Count == 0 ? null : string.Join("|", labels);
        }

        /// <summary>
        /// Opportunistic infections, stored as comma-separated codes ("OC,Z"),
        /// sent as labels (OiLabelByCode) - the hub classifies them into the NAP
        /// form's columns by label.
        ///
        /// Token by token. VisitDetailModel replaces codes as substrings of the
        /// whole string, which rewrites "SD" as "SDiarrhoea"; that is not copied.
        /// "TB" is kept in Lite but never sent: it is not an OI code in the agreed
        /// list, and tuberculosis reaches the hub as PTB / ETB / MDRTB and through
        /// the visit's TB fields instead. Any other code the list does not have
        /// goes as written, and is reported so the list can be extended.
        /// </summary>
        private static string[] OiLabels(string value, SourceBatch batch)
        {
            var codes = SplitCodes(value);
            if (codes == null) return null;
            var labels = codes
                .Where(c => !string.Equals(c, OiCodeNotSent, StringComparison.OrdinalIgnoreCase))
                .Select(c =>
                {
                    string label;
                    if (OiLabelByCode.TryGetValue(c, out label)) return label;
                    Report(batch, "OI code \"" + c + "\" (sent as written)");
                    return c;
                })
                .Distinct().ToArray();
            // "TB" on its own leaves nothing to send, which is absence, not an empty list.
            return labels.Length == 0 ? null : labels;
        }

        /// <summary>The OI code that stays in Lite and is not sent. See OiLabels.</summary>
        private const string OiCodeNotSent = "TB";

        /// <summary>
        /// Lite stores the INGO as its number in the INGO list; OpenMRS and the hub
        /// hold the name. PatientDetailModel resolves it the same way.
        /// </summary>
        private static string IngoName(string stored, SourceBatch batch)
        {
            if (string.IsNullOrWhiteSpace(stored)) return null;
            int code;
            if (!int.TryParse(stored.Trim(), out code)) return stored.Trim();   // already a name
            string name;
            if (GlobalVars.RevIngoDict.TryGetValue(code, out name) && !string.IsNullOrWhiteSpace(name)) return name;
            Report(batch, "INGO code " + code);
            return null;
        }

        /// <summary>patient_detail.current_status as PatientDetailModel writes it.</summary>
        private static string CurrentStatus(int code, SourceBatch batch)
        {
            switch (code)
            {
                case GlobalVars.STATUS_REGULAR: return "Ongoing";
                case GlobalVars.STATUS_MISSING: return "Missing";
                case GlobalVars.STATUS_LFU: return "Loss to follow-up";
                case GlobalVars.STATUS_TOUT: return "Transferred out";
                case GlobalVars.STATUS_DEATH: return "Died";
                case GlobalVars.STATUS_UNKNOWN: return null;   // "Unknown" says nothing the absence does not
                default:
                    Report(batch, "current status code " + code);
                    return null;
            }
        }

        /// <summary>
        /// When the current status was reached, which is what places a death or a
        /// loss in the right reporting month: the latest outcome's date for an exit
        /// status, the latest visit for an active one. PatientDetailModel writes
        /// "now" here, which would put every exit in the month the sync ran.
        /// </summary>
        private static DateTime? StatusDate(int status, int patientId,
            Dictionary<int, OutcomeModel> latestOutcome, Dictionary<int, DateTime> lastVisit)
        {
            if (status == GlobalVars.STATUS_DEATH || status == GlobalVars.STATUS_LFU || status == GlobalVars.STATUS_TOUT)
            {
                OutcomeModel o;
                return latestOutcome.TryGetValue(patientId, out o) ? Sane(o.OutcomeDt) ?? Sane(o.OutcomeReportDt) : null;
            }
            if (status == GlobalVars.STATUS_REGULAR || status == GlobalVars.STATUS_MISSING)
            {
                DateTime d;
                return lastVisit.TryGetValue(patientId, out d) ? Sane(d) : null;
            }
            return null;
        }

        private static bool IsRestart(int code)
        {
            return code == GlobalVars.ART_RESTART || code == GlobalVars.ART_RESTART_SUB ||
                   code == GlobalVars.ART_RESTART_SWITCH;
        }

        /// <summary>The hub's reactivity enum. Null means not tested, which is not non-reactive.</summary>
        private static string Serology(bool? value)
        {
            if (!value.HasValue) return null;
            return value.Value ? "reactive" : "non_reactive";
        }

        /// <summary>
        /// The adherence scale, code to text. Not GlobalVars.RevAdherenceDict: that
        /// is filled only by loadRevDicts(), which the importers call, so in a
        /// normal session it is empty - and calling it here would throw on a
        /// second run, since it uses Dictionary.Add throughout.
        /// </summary>
        private static readonly Dictionary<int, string> AdherenceByCode =
            new Dictionary<int, string>
            {
                { 1, ">95%" },
                { 2, "80-95%" },
                { 3, "<80%" },
            };

        /// <summary>
        /// Resolves a coded value, reporting anything it cannot rather than
        /// guessing. Zero means "not recorded" throughout this schema.
        /// </summary>
        private static string Lookup(Dictionary<int, string> dictionary, int code, string what, SourceBatch batch)
        {
            if (code == 0) return null;

            string text;
            if (dictionary != null && dictionary.TryGetValue(code, out text) && !string.IsNullOrWhiteSpace(text))
                return text.Trim();

            Report(batch, what + " code " + code);
            return null;
        }

        private static void Report(SourceBatch batch, string note)
        {
            if (!batch.Unmapped.Contains(note)) batch.Unmapped.Add(note);
        }

        /// <summary>OI and side effects are stored comma-separated in this schema.</summary>
        private static string[] SplitCodes(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            var parts = value.Split(',')
                             .Select(s => s.Trim())
                             .Where(s => s.Length > 0)
                             .ToArray();
            return parts.Length == 0 ? null : parts;
        }

        /// <summary>
        /// Unset dates in this schema are default(DateTime) or 1900-ish rather
        /// than null, and sending one as a real date would invent a fact.
        /// </summary>
        private static DateTime? Sane(DateTime value)
        {
            return value.Year > 1900 ? (DateTime?)value : null;
        }

        private static DateTime? Sane(DateTime? value)
        {
            return value.HasValue ? Sane(value.Value) : null;
        }

        private static SyncPosition Since(IReadOnlyDictionary<string, SyncPosition> map, string entity)
        {
            SyncPosition v;
            return map != null && map.TryGetValue(entity, out v)
                ? v : new SyncPosition(Watermark.Beginning, SyncPosition.NoKey);
        }

        /// <summary>
        /// Rows after a position, in the order the reads page them: a later change
        /// time, or the same time and a higher key. Takes three parameters - the
        /// time twice, then the key. Exclusive, so the last row read is not read
        /// again; the key is what lets a page end part-way through rows that share
        /// a change time, as a bulk update stamps them, and resume after the row
        /// it ended on.
        /// </summary>
        private static string After(string keyColumn)
        {
            return "(LastUpdated > ? OR (LastUpdated = ? AND " + keyColumn + " > ?))";
        }
    }
}
