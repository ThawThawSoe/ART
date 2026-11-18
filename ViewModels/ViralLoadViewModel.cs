using Google.Protobuf.Collections;
using Google.Protobuf.WellKnownTypes;
using OpenMRSLite.DAL;
using OpenMRSLite.Helpers;
using OpenMRSLite.Models.Local;
using QRCoder;
using RestSharp.Extensions;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace OpenMRSLite.ViewModels
{
    public class ViralLoadViewModel : INotifyPropertyChanged
    {
        AgeConverterInt AgeConverter = new AgeConverterInt();
        SexConverters GenderConverter = new SexConverters();
        ArtLineConverters ArtLineConverter = new ArtLineConverters();
        public PatientModel CurrentPatient { get; set; } = new PatientModel();
        public VisitModel CurrentVisit { get; set; } = new VisitModel();
        public int? LastCD4 { get; set; }
        public DateTime? LastCD4ResultDt { get; set; }
        public int? LastVL { get; set; }
        public DateTime? LastVLResultDt { get; set; }
        public string SiteName { get; set; }
        public string SiteCode { get; set; }

        public string Age { get; set; }

        public string ToStringForQRCode
        {
            get
            {
                return $"{CurrentPatient.Name}, {CurrentPatient.ArtId}," +
                       $"{AgeConverter.Convert(CurrentPatient.DOB, typeof(string), null, CultureInfo.InvariantCulture)},{SiteCode},{SiteName}," +
                       $"{((string)((IValueConverter)GenderConverter).Convert(CurrentPatient.Gender, typeof(string), null, CultureInfo.InvariantCulture))}," +
                       $"{(string.IsNullOrEmpty(CurrentVisit.ArtDrugCombined) ? "No" : "Yes")},{CurrentPatient.ArtStartDt?.ToString("dd/MM/yyyy",CultureInfo.InvariantCulture)},{CurrentVisit.ArtDrugCombined}," +
                       $"{((string)((IValueConverter)ArtLineConverter).Convert(CurrentVisit.ArtLine, typeof(string), null, CultureInfo.InvariantCulture))}," +
                       $"{LastVL},{LastVLResultDt?.ToString("dd/MM/yyyy",CultureInfo.InvariantCulture)},{LastCD4},{LastCD4ResultDt?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}," +
                       $"{VLReason}," +
                       $"{Specimentype}," +
                       $"{CurrentVisit.VLSampleCollectDt?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)},{CurrentVisit.VLSampleCollectDt?.ToString("hh:mm tt")},," +
                       $",{SiteName},,,,,,,";
            }
        }

        public string VLReason
        {
            get
            {
                string reason = "";
                switch (CurrentVisit.VLReason)
                {
                    case 163629: reason = "Routine"; break;
                    case 163631: reason = "Targeted - Clinical Failure"; break;
                    case 163632: reason = "Targeted - Immunological Failure"; break;
                    case 163630: reason = "Targeted"; break;
                    case 163633: reason = "Repeated after enhanced adherence"; break;
                    case 163634: reason = string.Concat("Others","",CurrentVisit.VLReasonOther); break;
                }
                return reason;
            }
        }

        public string Specimentype
        {
            get
            {
                string type = "";
                switch (CurrentVisit.Specimentype)
                {
                    case 163636: type = "Plasma"; break;
                    case 163637: type = "Whole blood"; break;
                    case 163638: type = "DBS"; break;
                }
                return type;
            }
        }

        // This property generates the QR image directly
        public BitmapImage QRCodeImage
        {
            get
            {
                using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
                {
                    QRCodeData qrCodeData = qrGenerator.CreateQrCode(EncryptionHelper.EncryptData(ToStringForQRCode), QRCodeGenerator.ECCLevel.Q);
                    using (QRCode qrCode = new QRCode(qrCodeData))
                    {
                        Bitmap qrCodeBitmap = qrCode.GetGraphic(20);

                        using (MemoryStream ms = new MemoryStream())
                        {
                            qrCodeBitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                            ms.Position = 0;

                            BitmapImage bitmapImage = new BitmapImage();
                            bitmapImage.BeginInit();
                            bitmapImage.StreamSource = ms;
                            bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                            bitmapImage.EndInit();

                            return bitmapImage;
                        }
                    }
                }
            }
        }

        public ViralLoadViewModel()
        {
            
        }
        public ViralLoadViewModel(VisitModel vt) : this()
        {
            CurrentVisit = vt;
            var db = LocalDb.Instance.db;
            var visitList = db.Table<VisitModel>().Where(x => x.PatientId == vt.PatientId && x.VisitDt < vt.VisitDt).ToList();
            CurrentPatient = db.Table<PatientModel>().Where(x => x.PatientId == vt.PatientId).FirstOrDefault();
            var config = db.Table<ConfigurationModel>().ToList();
            if (config != null)
            {
                SiteName = config.Where(x => x.ConfigName == "SITE_NAME").Select(x => x.ConfigValue).FirstOrDefault();
                SiteCode = config.Where(x => x.ConfigName == "SITE_CODE").Select(x => x.ConfigValue).FirstOrDefault();
            }
            var vl = visitList.Where(x => x.VL.HasValue).OrderByDescending(x => x.VisitDt).FirstOrDefault();
            if (vl != null)
            {
                LastVL = vl.VL;
                LastVLResultDt = vl.VLResultDt??vl.VisitDt;
            }
            var cd4 = visitList.Where(x => x.CD4.HasValue).OrderByDescending(x => x.VisitDt).FirstOrDefault();
            if (cd4 != null)
            {
                LastCD4 = cd4.CD4;
                LastCD4ResultDt = cd4.CD4ResultDt ?? cd4.VisitDt;
            }
        }

        public bool SaveViralLoadData()
        {
            var db = LocalDb.Instance.db;
            db.RunInTransaction(() =>
            {
                db.InsertOrReplace(CurrentPatient);
                db.InsertOrReplace(CurrentVisit);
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
