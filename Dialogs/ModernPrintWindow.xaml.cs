using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace OpenMRSLite.Dialogs
{
    public partial class ModernPrintWindow : Window
    {
        private UserControl _content;         
        public ModernPrintWindow(UserControl content)
        {
            InitializeComponent();

            _content = content;

            // Force A4 size
            _content.Width = 794;
            _content.Height = 1123;

            previewContent.Content = _content;

        }
        private void PrintCommand_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            PrintVL();
        }
        private void Print_Click(object sender, RoutedEventArgs e)
        {
            PrintVL();
        }
        private void PrintVL()
        {
            using (var winFormsDialog = new System.Windows.Forms.PrintDialog())
            {
                if (winFormsDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    var printQueue = new PrintQueue(new LocalPrintServer(), winFormsDialog.PrinterSettings.PrinterName);
                    var writer = PrintQueue.CreateXpsDocumentWriter(printQueue);
                    writer.Write(_content);
                }
            }
        }
        private void ExportPdf_Click(object sender, RoutedEventArgs e)
        {
            var server = new LocalPrintServer();
            var queue = server.GetPrintQueue("Microsoft Print to PDF");

            var writer = PrintQueue.CreateXpsDocumentWriter(queue);
            writer.Write(_content);
        }                
    }
}