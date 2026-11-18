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
            var db = LocalDb.Instance.db;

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

                var sortedOutcomes = Outcomes.OrderBy(x => x.OutcomeDt).ToList();
                var newClinic = string.Empty;
                foreach (var oh in sortedOutcomes)
                {
                    oh.PatientId = CurrentPatient.PatientId.Value;
                    db.InsertOrReplace(oh);
                    if (oh.OutcomeType == GlobalVars.EOF_TransferOut)
                        newClinic = oh.NewClinic;
                }

                foreach (var v in Visits)
                {
                    var firstCd4Visit = Visits.Where(x => x.CD4.HasValue).OrderBy(x => x.VisitDt).FirstOrDefault();
                    if(firstCd4Visit != null)
                    {
                        CurrentPatient.BaselineCd4Result = firstCd4Visit.CD4;
                        CurrentPatient.BaselineCd4Dt = firstCd4Visit.CD4ResultDt;
                        db.InsertOrReplace(CurrentPatient);
                    }
                    var firstVlVisit = Visits.Where(x => x.VL.HasValue).OrderBy(x => x.VisitDt).FirstOrDefault();
                    if (firstVlVisit != null)
                    {
                        CurrentPatient.BaselineVlResult = firstVlVisit.VL;
                        CurrentPatient.BaselineVlDt = firstVlVisit.VLResultDt;
                        db.InsertOrReplace(CurrentPatient);
                    }

                    v.PatientId = CurrentPatient.PatientId.Value;
                    db.InsertOrReplace(v);

                    HepCPatient.PatientId = v.VisitID.Value;
                    db.InsertOrReplace(HepCPatient);
                }

                CurrentPatient.NewClinic = newClinic;
                db.InsertOrReplace(CurrentPatient);
                HepCPatient.PatientId = CurrentPatient.PatientId.Value;

                db.InsertOrReplace(HepCPatient);

                foreach (var dfm in DelFamilyMembers)
                    db.Delete(dfm);

                foreach (var dah in DelArtHistories)
                    db.Delete(dah);

                foreach (var dlh in DelLabHistories)
                    db.Delete(dlh);

                foreach (var doh in DelOutcomes)
                    db.Delete(doh);

                foreach (var dv in DelVisits)
                    db.Delete(dv);
            });

            return true;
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
