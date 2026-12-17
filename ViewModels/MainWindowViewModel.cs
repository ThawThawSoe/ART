using OpenMRSLite.Helpers;
using System;
using OpenMRSLite.Helpers.Reports;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using OpenMRSLite.DAL;
using OpenMRSLite.Models.Local;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace OpenMRSLite.ViewModels
{
    public class AttendanceGraphModel
    {
        public int DateAxis { get; set; }
        public int PatientCount { get; set; }
    }

    public class AppointmentGraphModel
    {
        public int DateAxis { get; set; }
        public int PatientCount { get; set; }
    }

    public class MainWindowViewModel : INotifyPropertyChanged
    {
        private DateTime startDt;
        private DateTime endDt;


        public int TotalPtCount { get; set; }
        public int TodayPt { get; set; }
        public int TodayApp { get; set; }
        public int MissingPt { get; set; }

        int _selYear = 2021;
        public int SelYear
        {
            get { return _selYear; }
            set
            {
                _selYear = value;
                startDt = new DateTime(_selYear, SelMonth, 1);
                endDt = startDt.AddMonths(1);
                loadGraph();
            }
        }
        int _selMonth = 1;

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            if (PropertyChanged != null)
                PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
        }

        public int SelMonth
        {
            get { return _selMonth; }
            set
            {
                _selMonth = value;
                startDt = new DateTime(SelYear, _selMonth, 1);
                endDt = startDt.AddMonths(1);
                loadGraph();
            }
        }

        public string GraphHeader { get; set; }
        public double PatientCountInterval { get; private set; } = 1;
        public string GraphFooter { get; set; }
        public ObservableCollection<AttendanceGraphModel> PatientsAttendance { get; set; } = new ObservableCollection<AttendanceGraphModel>();
        public ObservableCollection<AppointmentGraphModel> PatientsAppointment { get; set; } = new ObservableCollection<AppointmentGraphModel>();
        public MainWindowViewModel()
        {
            // The XAML designer creates this view model too, inside Visual Studio,
            // where there is no database and the native SQLite library cannot load.
            if (DesignerProperties.GetIsInDesignMode(new System.Windows.DependencyObject())) return;

            SelYear = DateTime.Now.Year;
            SelMonth = DateTime.Now.Month;
        }

        public void LoadDashboard()
        {
            loadGraph();
            loadIndicators(DateTime.Now);
        }        

        private void loadIndicators(DateTime dt)
        {
            var db = LocalDb.Instance.db;
            var now = DateTime.Now.Date;
            TotalPtCount = db.Table<PatientModel>().Count();
            TodayPt = db.Table<VisitModel>().Where(x => x.VisitDt == dt).Count();
            TodayApp = db.Table<VisitModel>().Where(x => x.NextVisitDt == dt).Count();
            MissingPt = MissedAppointmentReport.Build(db.Table<PatientModel>().ToList(),
                db.Table<VisitModel>().ToList(), db.Table<OutcomeModel>().ToList(), now).Count;
        }

        private void loadGraph()
        {
            var db = LocalDb.Instance.db;
            // startDt is the 1st at 00:00 and visit dates carry no time, so the
            // lower bound must be inclusive or every visit on the 1st is dropped.
            // endDt is the 1st of the next month, so "< endDt" is already correct
            // and keeps the whole of the last day.
            var atts = db.Table<VisitModel>()
                .Where(x => x.VisitDt >= startDt && x.VisitDt < endDt)
                .GroupBy(x => x.VisitDt.Day).Select(x => new AttendanceGraphModel { DateAxis = x.Key, PatientCount = x.Count() }).ToList();

            var apps = LocalDb.Instance.db.Table<VisitModel>()
                .Where(x => x.NextVisitDt >= startDt && x.NextVisitDt < endDt)
                .GroupBy(x => x.NextVisitDt.Day).Select(x => new AppointmentGraphModel { DateAxis = x.Key, PatientCount = x.Count() }).ToList();

            var totalDays = DateTime.DaysInMonth(SelYear, SelMonth);
            var largestCount = atts.Select(x => x.PatientCount)
                .Concat(apps.Select(x => x.PatientCount))
                .DefaultIfEmpty(0)
                .Max();
            PatientCountInterval = Math.Max(1, Math.Ceiling(largestCount / 5.0));
            OnPropertyChanged(nameof(PatientCountInterval));

            PatientsAttendance.Clear();
            PatientsAppointment.Clear();
            
            GraphHeader = startDt.ToString("MMMM yyyy");
            GraphFooter = $"OpenMRS Lite v{GlobalConst.AppVersion}";

            OnPropertyChanged(nameof(GraphHeader));
            var rand = new Random();
            for (int i = 1; i <= totalDays; i++)
            {
                var att = atts.FirstOrDefault(x => x.DateAxis == i);
                if (att != null)
                    PatientsAttendance.Add(att);
                else
                    PatientsAttendance.Add(new AttendanceGraphModel { DateAxis = i, PatientCount = 0 });

                var app = apps.FirstOrDefault(x => x.DateAxis == i);
                if (app != null)
                    PatientsAppointment.Add(app);
                else
                    PatientsAppointment.Add(new AppointmentGraphModel { DateAxis = i, PatientCount = 0 });
            }
        }
    }
}
