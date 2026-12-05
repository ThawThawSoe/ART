using OpenMRSLite.DAL;
using OpenMRSLite.Helpers;
using OpenMRSLite.Models.Local;
using Syncfusion.Data;
using Syncfusion.Data.Extensions;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;

namespace OpenMRSLite.ViewModels
{
    public class WhiteCardViewModel : INotifyPropertyChanged
    {        
        public PatientModel CurrentPatient { get; set; } = new PatientModel();
        public HepCModel HepCPatient { get; set; } = new HepCModel();     
        public ObservableCollection<FamilyHistoryModel> FamilyMembers { get; set; } = new ObservableCollection<FamilyHistoryModel>();

        public ObservableCollection<ArtHistoryModel> ArtHistories { get; set; } = new ObservableCollection<ArtHistoryModel>();
        public ObservableCollection<LabHistoryModel> LabHistories { get; set; } = new ObservableCollection<LabHistoryModel>();

        public ObservableCollection<OutcomeModel> Outcomes { get; set; } = new ObservableCollection<OutcomeModel>();
        public ObservableCollection<VisitModel> Visits { get; set; } = new ObservableCollection<VisitModel>();
        public ObservableCollection<LocationModel> Sites { get; set; } = new ObservableCollection<LocationModel>();
        public ObservableCollection<FamilyHistoryModel> DelFamilyMembers { get; set; } = new ObservableCollection<FamilyHistoryModel>();
        public ObservableCollection<ArtHistoryModel> DelArtHistories { get; set; } = new ObservableCollection<ArtHistoryModel>();
        public ObservableCollection<LabHistoryModel> DelLabHistories { get; set; } = new ObservableCollection<LabHistoryModel>();
        public ObservableCollection<OutcomeModel> DelOutcomes { get; set; } = new ObservableCollection<OutcomeModel>();
        public ObservableCollection<VisitModel> DelVisits { get; set; } = new ObservableCollection<VisitModel>();        

        public WhiteCardViewModel()
        {
            Sites = new ObservableCollection<LocationModel>(LocationModel.getSites());
        }
        public WhiteCardViewModel(PatientModel pt) : this()
        {
            var db = LocalDb.Instance.db;
            CurrentPatient = pt;           
            
            try
            {
                FamilyMembers = new ObservableCollection<FamilyHistoryModel>(db.Table<FamilyHistoryModel>().Where(x => x.PatientId == pt.PatientId));
            }
            catch { }   
            
            ArtHistories = new ObservableCollection<ArtHistoryModel>(db.Table<ArtHistoryModel>().Where(x => x.PatientId == pt.PatientId));
            LabHistories = new ObservableCollection<LabHistoryModel>(db.Table<LabHistoryModel>().Where(x => x.PatientId == pt.PatientId));
            Visits = new ObservableCollection<VisitModel>(db.Table<VisitModel>().Where(x => x.PatientId == pt.PatientId).OrderBy(x => x.VisitDt));
            
            Outcomes = new ObservableCollection<OutcomeModel>(db.Table<OutcomeModel>().Where(x => x.PatientId == pt.PatientId));

            HepCPatient = db.Table<HepCModel>().Where(x => x.PatientId == pt.PatientId).SingleOrDefault();
            if (HepCPatient == null)
            {
                HepCPatient = new HepCModel();
                HepCPatient.PatientId = CurrentPatient.PatientId.Value;               
            }
        }

        public bool SavePatient()
        {
            return SavePatient(LocalDb.Instance.db);
        }

        internal bool SavePatient(SQLite.SQLiteConnection db)
        {

            if (!CurrentPatient.PatientId.HasValue)
            {
                var ingoResult = false;
                var artResult = false;
                if (CurrentPatient.ArtId != null && CurrentPatient.ArtId.Length > 0)
                    artResult = db.Table<PatientModel>().FirstOrDefault(x => x.ArtId == CurrentPatient.ArtId) != null ? true : false;

                if (CurrentPatient.IngoId != null && CurrentPatient.IngoId.Length > 0)
                    ingoResult = db.Table<PatientModel>().FirstOrDefault(x => x.IngoId == CurrentPatient.IngoId) != null ? true : false;

                if (ingoResult || artResult)
                    return false;
            }
            db.RunInTransaction(() =>
            {
                CurrentPatient.creator = GlobalVars.UserID;
                CurrentPatient.date_created = DateTime.Now;
                db.InsertOrReplace(CurrentPatient);

                foreach (var fm in FamilyMembers)
                {
                    fm.PatientId = CurrentPatient.PatientId.Value;
                    db.InsertOrReplace(fm);
                }
                foreach (var ah in ArtHistories)
                {
                    ah.PatientId = CurrentPatient.PatientId.Value;
                    db.InsertOrReplace(ah);
                }

                foreach (var lh in LabHistories)
                {
                    lh.PatientId = CurrentPatient.PatientId.Value;
                    db.InsertOrReplace(lh);
                }

                HepCPatient.PatientId = CurrentPatient.PatientId.Value;

                db.InsertOrReplace(HepCPatient);

                foreach (var dfm in DelFamilyMembers)
                    db.Delete(dfm);

                foreach (var dah in DelArtHistories)
                    db.Delete(dah);

                foreach (var dlh in DelLabHistories)
                    db.Delete(dlh);
            });

            return true;
        }

        public bool SaveVisits()
        {
            return SaveVisits(LocalDb.Instance.db);
        }

        internal bool SaveVisits(SQLite.SQLiteConnection db)
        {
            if (!CurrentPatient.PatientId.HasValue)
                return false;
            var patient = db.Table<PatientModel>()
                .FirstOrDefault(p => p.PatientId == CurrentPatient.PatientId);
            if (patient == null)
                return false;

            db.RunInTransaction(() =>
            {
                foreach (var visit in Visits)
                {
                    visit.PatientId = CurrentPatient.PatientId.Value;
                    db.InsertOrReplace(visit);
                }
                foreach (var deleted in DelVisits)
                    db.Delete(deleted);

                var firstCd4 = Visits.Where(v => v.CD4.HasValue).OrderBy(v => v.VisitDt).FirstOrDefault();
                if (firstCd4 != null)
                {
                    patient.BaselineCd4Result = CurrentPatient.BaselineCd4Result = firstCd4.CD4;
                    patient.BaselineCd4Dt = CurrentPatient.BaselineCd4Dt = firstCd4.CD4ResultDt;
                }
                var firstVl = Visits.Where(v => v.VL.HasValue).OrderBy(v => v.VisitDt).FirstOrDefault();
                if (firstVl != null)
                {
                    patient.BaselineVlResult = CurrentPatient.BaselineVlResult = firstVl.VL;
                    patient.BaselineVlDt = CurrentPatient.BaselineVlDt = firstVl.VLResultDt;
                }
                patient.ArtStartDt = CurrentPatient.ArtStartDt;
                patient.TransferInDt = CurrentPatient.TransferInDt;
                patient.CurrentArtLine = CurrentPatient.CurrentArtLine;
                patient.CurrentArtRegimen = CurrentPatient.CurrentArtRegimen;
                patient.LastChangedArtDt = CurrentPatient.LastChangedArtDt;
                patient.LastChangedType = CurrentPatient.LastChangedType;
                patient.LastChangedReason = CurrentPatient.LastChangedReason;

                // A visit added after an outcome (patient came back), or that return visit
                // deleted again: re-check the current status against the outcome table.
                var savedVisits = db.Table<VisitModel>().Where(v => v.PatientId == patient.PatientId).ToList();
                var savedOutcomes = db.Table<OutcomeModel>().Where(o => o.PatientId == patient.PatientId).ToList();
                patient.ApplyOutcomeStatus(savedVisits, savedOutcomes);
                CurrentPatient.CurrentStatus = patient.CurrentStatus;
                db.Update(patient);
            });
            DelVisits.Clear();
            return true;
        }

        public bool SaveOutcomes()
        {
            return SaveOutcomes(LocalDb.Instance.db);
        }

        internal bool SaveOutcomes(SQLite.SQLiteConnection db)
        {
            if (!CurrentPatient.PatientId.HasValue)
                return false;
            var patient = db.Table<PatientModel>()
                .FirstOrDefault(p => p.PatientId == CurrentPatient.PatientId);
            if (patient == null)
                return false;

            var newClinic = string.Empty;
            db.RunInTransaction(() =>
            {
                foreach (var outcome in Outcomes.OrderBy(o => o.OutcomeDt))
                {
                    outcome.PatientId = CurrentPatient.PatientId.Value;
                    db.InsertOrReplace(outcome);
                    if (outcome.OutcomeType == GlobalVars.EOF_TransferOut)
                        newClinic = outcome.NewClinic;
                }
                foreach (var deleted in DelOutcomes)
                    db.Delete(deleted);

                patient.NewClinic = newClinic;

                // Outcome added, edited or deleted: the current status follows the latest
                // outcome unless a later visit shows the patient came back.
                var savedVisits = db.Table<VisitModel>().Where(v => v.PatientId == patient.PatientId).ToList();
                var savedOutcomes = db.Table<OutcomeModel>().Where(o => o.PatientId == patient.PatientId).ToList();
                patient.ApplyOutcomeStatus(savedVisits, savedOutcomes);
                CurrentPatient.CurrentStatus = patient.CurrentStatus;
                db.Update(patient);
            });
            CurrentPatient.NewClinic = newClinic;
            DelOutcomes.Clear();
            return true;
        }

        public bool SavePatientOld()
        {
            return SavePatient();
        }
        public void NotifyChanges(string name)
        {
            NotifyPropertyChanged(name);
        }

        public event PropertyChangedEventHandler PropertyChanged;

        // This method is called by the Set accessor of each property.
        // The CallerMemberName attribute that is applied to the optional propertyName
        // parameter causes the property name of the caller to be substituted as an argument.
        private void NotifyPropertyChanged([CallerMemberName] String propertyName = "")
        {
            if (PropertyChanged != null)
            {
                PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
}
