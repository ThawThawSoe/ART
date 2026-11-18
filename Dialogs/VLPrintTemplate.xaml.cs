using OpenMRSLite.Helpers;
using OpenMRSLite.Models.Local;
using OpenMRSLite.ViewModels;
using PdfSharp.Drawing;
using QRCoder;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace OpenMRSLite.Dialogs
{
    /// <summary>
    /// Interaction logic for HcvPrintTemplate.xaml
    /// </summary>
    public partial class VLPrintTemplate : UserControl
    {
        //public VisitModel data { get; set; } = new VisitModel();
        public ViralLoadViewModel data { get; set; } = new ViralLoadViewModel();

        public VLPrintTemplate()
        {
            InitializeComponent();
        }

        public VLPrintTemplate(VisitModel visit)
        {
            InitializeComponent();
            data = new ViralLoadViewModel(visit);
            DataContext = this.data;
            imgQrCode.Source = data.QRCodeImage;
        }
    }
}
