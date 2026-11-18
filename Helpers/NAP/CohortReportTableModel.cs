using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Helpers.NAP
{
    public class CohortReportTableModel
    {
        // 12 months
        public List<CohortReportDataModel> month12CheckAdult_M { get; set; } = new List<CohortReportDataModel>(); 
        public List<CohortReportDataModel> month12CheckAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12CheckChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12CheckChild_F { get; set; } = new List<CohortReportDataModel>();

        // 1.1
        public List<CohortReportDataModel> month12ArtInitiateAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12ArtInitiateAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12ArtInitiateChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12ArtInitiateChild_F { get; set; } = new List<CohortReportDataModel>();

        // 1.2
        public List<CohortReportDataModel> month12TransferInAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12TransferInAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12TransferInChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12TransferInChild_F { get; set; } = new List<CohortReportDataModel>();

        // 1.3
        public List<CohortReportDataModel> month12TransferOutAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12TransferOutAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12TransferOutChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12TransferOutChild_F { get; set; } = new List<CohortReportDataModel>();

        // 1.4
        public List<CohortReportDataModel> month12OnArtAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12OnArtAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12OnArtChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12OnArtChild_F { get; set; } = new List<CohortReportDataModel>();

        // 1.5
        public List<CohortReportDataModel> month12ExpiredAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12ExpiredAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12ExpiredChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12ExpiredChild_F { get; set; } = new List<CohortReportDataModel>();

        // 1.6
        public List<CohortReportDataModel> month12LfuAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12LfuAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12LfuChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12LfuChild_F { get; set; } = new List<CohortReportDataModel>();

        // 1.7
        public List<CohortReportDataModel> month12ArtStopAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12ArtStopAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12ArtStopChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month12ArtStopChild_F { get; set; } = new List<CohortReportDataModel>();

        // ====================================================>
        // 24 months
        public List<CohortReportDataModel> month24CheckAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24CheckAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24CheckChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24CheckChild_F { get; set; } = new List<CohortReportDataModel>();
        
        // 2.1
        public List<CohortReportDataModel> month24ArtInitiateAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24ArtInitiateAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24ArtInitiateChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24ArtInitiateChild_F { get; set; } = new List<CohortReportDataModel>();

        // 2.2
        public List<CohortReportDataModel> month24TransferInAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24TransferInAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24TransferInChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24TransferInChild_F { get; set; } = new List<CohortReportDataModel>();

        // 2.3
        public List<CohortReportDataModel> month24TransferOutAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24TransferOutAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24TransferOutChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24TransferOutChild_F { get; set; } = new List<CohortReportDataModel>();

        // 2.4
        public List<CohortReportDataModel> month24OnArtAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24OnArtAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24OnArtChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24OnArtChild_F { get; set; } = new List<CohortReportDataModel>();

        // 2.5
        public List<CohortReportDataModel> month24ExpiredAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24ExpiredAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24ExpiredChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24ExpiredChild_F { get; set; } = new List<CohortReportDataModel>();

        // 2.6
        public List<CohortReportDataModel> month24LfuAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24LfuAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24LfuChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24LfuChild_F { get; set; } = new List<CohortReportDataModel>();

        // 2.7
        public List<CohortReportDataModel> month24ArtStopAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24ArtStopAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24ArtStopChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month24ArtStopChild_F { get; set; } = new List<CohortReportDataModel>();

        // ===================================================>
        // 60 month
        public List<CohortReportDataModel> month60CheckAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60CheckAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60CheckChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60CheckChild_F { get; set; } = new List<CohortReportDataModel>();

        // 3.1
        public List<CohortReportDataModel> month60ArtInitiateAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60ArtInitiateAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60ArtInitiateChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60ArtInitiateChild_F { get; set; } = new List<CohortReportDataModel>();

        // 3.2
        public List<CohortReportDataModel> month60TransferInAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60TransferInAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60TransferInChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60TransferInChild_F { get; set; } = new List<CohortReportDataModel>();

        // 3.3
        public List<CohortReportDataModel> month60TransferOutAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60TransferOutAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60TransferOutChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60TransferOutChild_F { get; set; } = new List<CohortReportDataModel>();

        // 3.4
        public List<CohortReportDataModel> month60OnArtAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60OnArtAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60OnArtChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60OnArtChild_F { get; set; } = new List<CohortReportDataModel>();

        // 3.5
        public List<CohortReportDataModel> month60ExpiredAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60ExpiredAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60ExpiredChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60ExpiredChild_F { get; set; } = new List<CohortReportDataModel>();

        // 3.6
        public List<CohortReportDataModel> month60LfuAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60LfuAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60LfuChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60LfuChild_F { get; set; } = new List<CohortReportDataModel>();

        // 3.7
        public List<CohortReportDataModel> month60ArtStopAdult_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60ArtStopAdult_F { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60ArtStopChild_M { get; set; } = new List<CohortReportDataModel>();
        public List<CohortReportDataModel> month60ArtStopChild_F { get; set; } = new List<CohortReportDataModel>();
    }
}
