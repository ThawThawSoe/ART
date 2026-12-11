using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using OfficeOpenXml;

namespace OpenMRSLite.Helpers.Reports
{
    public static class ReportViewExporter
    {
        public static void Export<T>(string fileName, DataGrid grid, IEnumerable<T> reportRows,
            string worksheetName, bool excel)
        {
            var columns = grid.Columns.Where(c => c.Visibility == Visibility.Visible).OrderBy(c => c.DisplayIndex).ToList();
            if (columns.Count == 0) throw new InvalidOperationException("There are no visible report columns to export.");
            var headers = columns.Select(HeaderText).ToArray();
            var sorted = new ListCollectionView(reportRows.Cast<object>().ToList());
            using (sorted.DeferRefresh())
                foreach (var sort in grid.Items.SortDescriptions) sorted.SortDescriptions.Add(sort);
            var rows = sorted.Cast<object>().Select(row => columns.Select(c => CellValue(row, c)).ToArray()).ToList();
            if (excel)
            {
                using (var package = new ExcelPackage())
                {
                    var sheet = package.Workbook.Worksheets.Add(worksheetName);
                    sheet.Cells[1, 1].LoadFromArrays(new[] { headers.Cast<object>().ToArray() }.Concat(rows));
                    sheet.Cells[1, 1, 1, columns.Count].Style.Font.Bold = true;
                    sheet.Cells[1, 1, 1, columns.Count].Style.WrapText = true;
                    sheet.Row(1).Height = Math.Max(36, headers.Max(h => h.Split('\n').Length) * 18);
                    for (int i = 0; i < columns.Count; i++)
                    {
                        if (rows.Any(row => row[i] is DateTime)) sheet.Column(i + 1).Style.Numberformat.Format = "dd-mmm-yyyy";
                        else if (rows.All(row => row[i] == null || row[i] is string)) sheet.Column(i + 1).Style.Numberformat.Format = "@";
                    }
                    sheet.Cells[1, 1, rows.Count + 1, columns.Count].AutoFitColumns(12, 45);
                    sheet.Cells[1, 1, rows.Count + 1, columns.Count].AutoFilter = true;
                    sheet.View.FreezePanes(2, Math.Min(grid.FrozenColumnCount, columns.Count - 1) + 1);
                    package.SaveAs(new FileInfo(fileName));
                }
            }
            else File.WriteAllLines(fileName, new[] { headers.Cast<object>().ToArray() }.Concat(rows)
                .Select(row => string.Join(",", row.Select(CsvCell))), new UTF8Encoding(true));
        }

        private static string HeaderText(DataGridColumn column)
        {
            var text = column.Header as TextBlock;
            if (text != null) return new TextRange(text.ContentStart, text.ContentEnd).Text.Trim();
            var content = column.Header as ContentControl;
            return Convert.ToString(content != null ? content.Content : column.Header, CultureInfo.InvariantCulture);
        }

        private static object CellValue(object row, DataGridColumn column)
        {
            var binding = (column as DataGridBoundColumn)?.Binding as Binding;
            var path = binding?.Path?.Path;
            if (string.IsNullOrEmpty(path)) path = column.SortMemberPath;
            if (string.IsNullOrEmpty(path)) throw new InvalidOperationException("No data binding for column: " + HeaderText(column));
            object value = row;
            foreach (var member in path.Split('.'))
            {
                if (value == null) break;
                var property = value.GetType().GetProperty(member);
                if (property == null) throw new InvalidOperationException("Unknown report field: " + path);
                value = property.GetValue(value, null);
            }
            if (binding?.Converter != null) value = binding.Converter.Convert(value, typeof(string), binding.ConverterParameter,
                binding.ConverterCulture ?? CultureInfo.CurrentCulture);
            return value;
        }

        private static string CsvCell(object value)
        {
            var text = value is DateTime ? MissedAppointmentReport.FormatDate((DateTime)value) : Convert.ToString(value, CultureInfo.InvariantCulture);
            if (value is string && text.TrimStart().Length > 0 && "=+-@".Contains(text.TrimStart()[0])) text = "'" + text;
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }
    }
}
