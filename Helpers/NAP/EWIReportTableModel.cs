using System.Collections.Generic;

namespace OpenMRSLite.Helpers.NAP
{
    public class EWIReportTableModel
    {
        public const int AV02 = 2;
        public const int AV03 = 3;
        public const int AV06 = 6;
        public const int AV08 = 84;
        public const int AV11 = 11;
        public const int AV14 = 14;

        public const int N = 1;
        public const int D = 2;
        public List<PatientInfoModel> AV02_D { get; set; } = new List<PatientInfoModel>();
        public List<PatientInfoModel> AV02_N { get; set; } = new List<PatientInfoModel>();
        public List<PatientInfoModel> AV03_D { get; set; } = new List<PatientInfoModel>();
        public List<PatientInfoModel> AV03_N { get; set; } = new List<PatientInfoModel>();
        public List<PatientInfoModel> AV06_D { get; set; } = new List<PatientInfoModel>();
        public List<PatientInfoModel> AV06_N { get; set; } = new List<PatientInfoModel>();
        public List<PatientInfoModel> AV08_D { get; set; } = new List<PatientInfoModel>();
        public List<PatientInfoModel> AV08_N { get; set; } = new List<PatientInfoModel>();
        public List<PatientInfoModel> AV11_D { get; set; } = new List<PatientInfoModel>();
        public List<PatientInfoModel> AV11_N { get; set; } = new List<PatientInfoModel>();
        public List<PatientInfoModel> AV14_D { get; set; } = new List<PatientInfoModel>();
        public List<PatientInfoModel> AV14_N { get; set; } = new List<PatientInfoModel>();

        public void group(PatientInfoModel pt, int Line, int NorD)
        {
            switch (Line)
            {
                case AV02:
                    if (NorD == N)
                        AV02_N.Add(pt);
                    else
                        AV02_D.Add(pt);
                    break;
                case AV03:
                    if (NorD == N)
                        AV03_N.Add(pt);
                    else
                        AV03_D.Add(pt);
                    break;
                case AV06:
                    if (NorD == N)
                        AV06_N.Add(pt);
                    else
                        AV06_D.Add(pt);
                    break;
                case AV08:
                    if (NorD == N)
                        AV08_N.Add(pt);
                    else
                        AV08_D.Add(pt);
                    break;
                case AV11:
                    if (NorD == N)
                        AV11_N.Add(pt);
                    else
                        AV11_D.Add(pt);
                    break;
                case AV14:
                    if (NorD == N)
                        AV14_N.Add(pt);
                    else
                        AV14_D.Add(pt);
                    break;
            }
        }
    }
}
