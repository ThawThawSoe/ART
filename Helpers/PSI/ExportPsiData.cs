using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Helpers.PSI
{
    public class ExportPsiData
    {
        public List<PsiPatientModel> PatientList { get; set; } = new List<PsiPatientModel>();
        public List<PsiArtStatusModel> ArtStatusList { get; set; } = new List<PsiArtStatusModel>();
        public List<PsiClientStatusModel> ClientStatusList { get; set; } = new List<PsiClientStatusModel>();
        public List<PsiVisitModel> VisitList { get; set; } = new List<PsiVisitModel>();
        public List<PsiLabModel> LabList { get; set; } = new List<PsiLabModel>();
        public List<PsiOIModel> OIList { get; set; } = new List<PsiOIModel>();
        public List<PsiTBModel> TBList { get; set; } = new List<PsiTBModel>();

        public ExportPsiData() { }

    }
}
