using OfficeOpenXml.Style;
using OfficeOpenXml;
using OpenMRSLite.DAL;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Drawing;

namespace OpenMRSLite.Helpers.Import
{
    public class LegacyFixer
    {
        string fileName;
        #region Mappings
        Dictionary<string, int> entryDict = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "VCT", 1 },
            { "PMTCT", 2 },
            { "STI", 3 },
            { "TB", 4 },
            { "Outpatient", 5 },
            { "Inpatient", 6 },
            { "Private", 7 },
            { "NGO", 8 },
            { "Self referred", 9 },
            { "Drug treatment unit", 10 },
            { "Others", 11 },
            { "Transfer In Pre ART", 12 },
            { "Transfer In On ART", 13 }
        };
        Dictionary<string, int> martialDict = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "Single", 1 },
            { "Married", 2 },
            { "Widowed", 3 },
            { "Divorce/Separate", 4 },
            { "Not applicable", 5 }
        };

        Dictionary<string, int> riskFactorDict = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "Heterosexual", 1 },
            { "MSM", 2 },
            { "SW", 3 },
            { "IDU", 4 },
            { "Blood transfusion", 5 },
            { "Mother to child", 6 },
            { "Unknown", 7 }
        };

        Dictionary<string, int> alcoholDict = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "Habitual", 1 },
            { "Social", 2 },
            { "Never", 3 }
        };
        #endregion
        public LegacyFixer(string fileName)
        {
            this.fileName = fileName;
        }

        public void fix()
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var pack = new ExcelPackage(new FileInfo(fileName)))
            {                
                Dictionary<string, int> blArtMap = new Dictionary<string, int>();
                List<string> duplicatedArtList = new List<string>();
                List<string> blArtList = new List<string>();
                List<string> vwArtList = new List<string>();
                List<string> pgkArtList = new List<string>();

                // Base line
                var bl = pack.Workbook.Worksheets[0];
                for (int r = 2; r <= bl.Dimension.End.Row; r++)
                {
                    // DOB
                    if (bl.Cells[r, 3].Value == null)
                    {
                        makeRed(bl.Cells[r, 3]);
                    }
                    else
                    {
                        fixDateFormat(bl.Cells[r, 3]);
                    }

                    fixDateFormat(bl.Cells[r, 14]);

                    // Township
                    if (bl.Cells[r, 11].Value != null)
                    {
                        var townStr = bl.Cells[r, 11].Value.ToString();
                        if (!GlobalVars.TownshipsConceptDict.ContainsKey(townStr))
                            makeRed(bl.Cells[r, 11]);
                    }

                    var blArtTypeRange = bl.Cells[r, 26];
                    if (blArtTypeRange.Value != null)
                    {
                        if (blArtTypeRange.Value.ToString().Trim() == "PMTCT")
                            blArtTypeRange.Value = 1;
                        else if (blArtTypeRange.Value.ToString().Trim() == "Earlier ART")
                            blArtTypeRange.Value = 2;
                        else if (blArtTypeRange.Value.ToString().Trim() == "PEP")
                            blArtTypeRange.Value = 3;
                    }

                    // Entry point
                    var entryRange = bl.Cells[r, 16];
                    if (entryRange.Value != null)
                    {
                        if (entryDict.ContainsKey(entryRange.Value.ToString().Trim()))
                            entryRange.Value = entryDict[entryRange.Value.ToString().Trim()];
                    }

                    // Martial Status
                    var martialRange = bl.Cells[r, 21];
                    if (martialRange.Value != null)
                    {
                        if (martialDict.ContainsKey(martialRange.Value.ToString().Trim()))
                            martialRange.Value = martialDict[martialRange.Value.ToString().Trim()];
                    }

                    // Risk Factor
                    var riskRange = bl.Cells[r, 22];
                    if (riskRange.Value != null)
                    {
                        if (riskFactorDict.ContainsKey(riskRange.Value.ToString().Trim()))
                            riskRange.Value = riskFactorDict[riskRange.Value.ToString().Trim()];
                    }

                    // Alcohol
                    var alcoholRange = bl.Cells[r, 32];
                    if (alcoholRange.Value != null)
                    {
                        if (alcoholDict.ContainsKey(alcoholRange.Value.ToString().Trim()))
                            alcoholRange.Value = alcoholDict[alcoholRange.Value.ToString().Trim()];
                    }

                    // Check Invalid ART History Drug, Rows : 28, 35, 40, 45, 
                    var artHistCols = new List<int> { 28, 35, 40, 45, 50 };
                    var artDateCols = new List<int> { 32, 37, 42, 47, 52 };
                    for (int c = 0; c < artHistCols.Count; c++)
                    {
                        var col = artHistCols[c];
                        var blArtPlace = bl.Cells[r, col - 1];
                        if (blArtPlace.Value != null)
                        {
                            if (blArtPlace.Value.ToString().Trim() == "Public")
                                blArtPlace.Value = 1;
                            else if (blArtPlace.Value.ToString().Trim() == "Private")
                                blArtPlace.Value = 2;
                            else if (blArtPlace.Value.ToString().Trim() == "INGO")
                                blArtPlace.Value = 3;
                        }

                        if (bl.Cells[r, col].Value != null)
                        {
                            var artStr = bl.Cells[r, col].Value.ToString();
                            if (!ARTRegimenHelper.ArtConceptDict.ContainsKey(artStr))
                                makeRed(bl.Cells[r, col]);
                        }
                        var dc = artDateCols[c];
                        fixDateFormat(bl.Cells[r, dc]);
                        fixDateFormat(bl.Cells[r, dc + 1]);
                    }

                    // Normalize ART Number
                    var blArtRange = bl.Cells[r, 6];
                    if (blArtRange.Value != null)
                    {
                        var artNo = blArtRange.Value.ToString();
                        var newArtNo = fixArtNo(artNo);
                        if (newArtNo != null)
                            blArtRange.Value = newArtNo;
                        else
                            makeRed(blArtRange);

                        if (blArtList.Contains(artNo))
                        {
                            makeRed(blArtRange);
                            makeRed(bl.Cells[blArtMap[artNo], 6]);
                            if (!duplicatedArtList.Contains(artNo))
                                duplicatedArtList.Add(artNo);
                        }
                        else
                        {
                            blArtList.Add(artNo);
                            blArtMap[artNo] = r;
                        }
                    }
                }

                // Visit-Wise
                var vw = pack.Workbook.Worksheets[1];
                for (int r = 2; r <= vw.Dimension.End.Row; r++)
                {
                    fixDateFormat(vw.Cells[r, 4]);
                    fixDateFormat(vw.Cells[r, 10]);
                    fixDateFormat(vw.Cells[r, 33]);

                    // Normalize ART Number
                    var artNoRange = vw.Cells[r, 2];
                    if (artNoRange.Value != null)
                    {
                        var artNo = artNoRange.Value.ToString();
                        var newArtNo = fixArtNo(artNo);
                        if (newArtNo != null)
                            artNoRange.Value = newArtNo;
                        else
                            makeRed(artNoRange);

                        if (duplicatedArtList.Contains(newArtNo))
                            makeRed(artNoRange);

                        if (!blArtList.Contains(artNo))
                            makeRed(artNoRange);
                        else if (!vwArtList.Contains(artNo))
                            vwArtList.Add(artNo);

                        // TB 
                        if (vw.Cells[r, 15].Value != null)
                        {
                            if (!GlobalVars.TownshipsConceptDict.ContainsKey(vw.Cells[r, 15].Value.ToString()))
                                makeRed(vw.Cells[r, 15]);
                        }
                        fixDateFormat(vw.Cells[r, 14]);
                        fixDateFormat(vw.Cells[r, 20]);

                        // Check PGK case
                        var eof = vw.Cells[r, 21];
                        /*if (eof.Value != null && eof.Value.ToString() == "T/In PGK")
                        {
                            pgkArtList.Add(newArtNo);
                        }*/

                        if (eof.Value != null)
                        {
                            if (eof.Value.ToString() == "Death")
                            {
                                eof.Value = 1;
                                if (vw.Cells[r, 22].Value == null)
                                    vw.Cells[r, 22].Value = vw.Cells[r, 4].Value;
                            }
                            else if (eof.Value.ToString().ToUpper() == "T/OUT")
                            {
                                eof.Value = 3;
                                if (vw.Cells[r, 22].Value == null)
                                    vw.Cells[r, 22].Value = vw.Cells[r, 4].Value;
                                if (vw.Cells[r, 23].Value == null)
                                    vw.Cells[r, 23].Value = vw.Cells[r, 21].Value;
                            }
                        }

                        // WHO Staging
                        var who = vw.Cells[r, 30].Value;
                        if (who == null)
                            vw.Cells[r, 30].Value = 2;
                        else if (who.ToString() == "I")
                            vw.Cells[r, 30].Value = 1;
                        else if (who.ToString() == "II")
                            vw.Cells[r, 30].Value = 2;
                        else if (who.ToString() == "III")
                            vw.Cells[r, 30].Value = 3;
                        else if (who.ToString() == "IV")
                            vw.Cells[r, 30].Value = 4;
                    }

                    // Check Invalid ART regimen
                    var vwArtRange = vw.Cells[r, 5];
                    if (vwArtRange.Value != null)
                    {
                        var artStr = vwArtRange.Value.ToString();
                        if (!ARTRegimenHelper.ArtConceptDict.ContainsKey(artStr))
                            makeRed(vwArtRange);
                        else
                            vw.Cells[r, 6].Value = ARTRegimenHelper.ArtDosageDict[artStr];
                    }
                }

                // PGK case
                /*for (int r = 2; r <= bl.Dimension.End.Row; r++)
                {
                    var blArt = bl.Cells[r, 6];
                    if (pgkArtList.Contains(blArt.Value.ToString()))
                        makeRed(blArt);
                }*/
                pack.Save();
                MessageBox.Show("Legacy Excel is fixed.", "Legacy Excel");
            }
        }

        private string fixArtNo(string input)
        {
            var ArtNo = input.Replace('\\', '/').Replace(" ", "");
            var segments = ArtNo.Split('/');
            if (segments.Count() == 4)
            {
                var centerCode = segments[0].Trim().PadLeft(3, '0');
                var typeCode = segments[1].Trim().PadLeft(2, '0');
                var patientCode = segments[2].Trim().PadLeft(5, '0');
                var yearCode = segments[3].Trim().PadLeft(2, '0');

                var newArtNo = String.Format("{0}/{1}/{2}/{3}", centerCode, typeCode, patientCode, yearCode);
                return newArtNo;
            }
            else if (segments.Count() == 3)
            {
                var centerCode = segments[0].Trim().PadLeft(3, '0');
                var typeCode = "02";
                var patientCode = segments[1].Trim().PadLeft(5, '0');
                var yearCode = segments[2].Trim().PadLeft(2, '0');

                var newArtNo = String.Format("{0}/{1}/{2}/{3}", centerCode, typeCode, patientCode, yearCode);
                return newArtNo;
            }
            return null;
        }

        private void makeRed(ExcelRange cell)
        {
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(Color.Red);
        }

        private void makeGreen(ExcelRange cell)
        {
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(Color.Green);
        }

        public void fixDateFormat(ExcelRange cell)
        {
            if (cell.Value != null)
            {
                var value = cell.Value.ToString();
                int result = 0;
                DateTime dt = DateTime.Now;
                if (int.TryParse(value, out result))
                    System.Diagnostics.Debug.WriteLine("Integer");
                else if (DateTime.TryParseExact(value, "dd-MMM-yyyy", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out dt))
                    System.Diagnostics.Debug.WriteLine("Formal Date");
                else if (DateTime.TryParseExact(value, "d-M-yyyy", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out dt))
                    cell.Value = dt;
                else if (DateTime.TryParseExact(value, "dd-MM-yyyy", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out dt))
                    cell.Value = dt;
                else if (DateTime.TryParseExact(value, "d/M/yyyy", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out dt))
                    cell.Value = dt;
                else if (DateTime.TryParseExact(value, "dd/MM/yyyy", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out dt))
                    cell.Value = dt;
                else if (DateTime.TryParseExact(value, "MM/dd/yyyy", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out dt))
                    cell.Value = dt;
                else
                    System.Diagnostics.Debug.WriteLine("Can't parse");
            }
        }
    }
}
