using OpenMRSLite.Models.Local;
using OpenMRSLite.ViewModels;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using Syncfusion.UI.Xaml.Charts;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Numerics;
using System.Security.Policy;
using System.Windows.Documents;
using System.Windows.Shapes;
using static System.Windows.Forms.LinkLabel;

namespace OpenMRSLite.Helpers
{
    internal class UnicodeFontResolver : IFontResolver
    {
        public const string FamilyName = "Pyidaungsu";

        // Some PdfSharp versions read this; harmless on versions that don't.
        public string DefaultFontName => FamilyName;

        public byte[] GetFont(string faceName)
        {
            if (faceName == FamilyName + "#Bold")
                return Load("mmrtextb.ttf");
            return Load("mmrtext.ttf");
        }

        public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic)
            => new FontResolverInfo(FamilyName + (isBold ? "#Bold" : "#Regular"));

        private static byte[] Load(string fileName)
        {
            var asm = typeof(UnicodeFontResolver).Assembly;
            var res = asm.GetManifestResourceNames()
                         .FirstOrDefault(r => r.EndsWith(fileName, StringComparison.OrdinalIgnoreCase));
            if (res == null)
                throw new FileNotFoundException(
                    "Embedded font '" + fileName + "' not found. Add it to the project and set " +
                    "its Build Action to 'Embedded Resource'.");
            using (var s = asm.GetManifestResourceStream(res))
            {
                var buf = new byte[s.Length];
                s.Read(buf, 0, buf.Length);
                return buf;
            }
        }
    }

    public static class PDFWriter
    {
        // Output file path that the caller must set before invoking Write_WhiteCardPDF.
        public static string FILE_NAME = string.Empty;
        public static string SITE = ConfigurationModel.getCurrentSiteName();
        private const string FONT = "Pyidaungsu";
        private static bool _fontsRegistered = false;
        // ---- shared drawing state ----
        private static XFont _font;       // normal cell text
        private static XFont _fontSmall;  // tight table cells
        private static XFont _fontExtraSmall;  // tight table cells
        private static XFont _fontBox;    // digits inside boxed fields
        private static XFont _fontX;      // checkbox "X"
        
        private static readonly XBrush DefaultFontColor = XBrushes.Blue;

        private static void RegisterFonts()
        {
            if (_fontsRegistered) return;
            try { GlobalFontSettings.FontResolver = new UnicodeFontResolver(); }
            catch { /* already set elsewhere in the app – safe to ignore */ }
            _fontsRegistered = true;
        }

        private static readonly XStringFormat BaseLeft = new XStringFormat
        {
            Alignment = XStringAlignment.Near,
            LineAlignment = XLineAlignment.BaseLine
        };

        private static readonly XStringFormat Center = new XStringFormat
        {
            Alignment = XStringAlignment.Center,
            LineAlignment = XLineAlignment.Center
        };

        // Simple point holder (avoids C# 7 value-tuples for broad compatibility).
        private struct Pt
        {
            public double X;
            public double Y;
            public Pt(double x, double y) { X = x; Y = y; }
        }

        public static bool Write_WhiteCardPDF(WhiteCardViewModel data)
        {
            //string inputPath = @".\hiv_white_card.pdf";
            string inputPath = @".\artwhitecard.pdf";
            if (!File.Exists(inputPath))
                return false;
            if (string.IsNullOrEmpty(FILE_NAME))
                return false;

            Console.Write($"PDF file name : {FILE_NAME}");
            RegisterFonts();

            _font = new XFont("Arial", 8.5, XFontStyle.Regular);
            _fontSmall = new XFont("Arial", 8, XFontStyle.Regular);
            _fontExtraSmall = new XFont("Arial", 6, XFontStyle.Regular);
            _fontBox = new XFont("Arial", 9, XFontStyle.Regular);
            _fontX = new XFont("Arial", 9, XFontStyle.Bold);

            // Open the template we will write into ...
            using (PdfDocument doc = PdfReader.Open(inputPath, PdfDocumentOpenMode.Modify))
            // ... and a second, untouched copy we import blank page-3's from for overflow.
            using (PdfDocument template = PdfReader.Open(inputPath, PdfDocumentOpenMode.Import))
            {
                // ---------- PAGE 1 ----------
                using (XGraphics g = NewGfx(doc.Pages[0]))
                    FillPage1(g, data);

                // ---------- PAGE 2 ----------
                using (XGraphics g = NewGfx(doc.Pages[1]))
                    FillPage2(g, data);

                // ---------- PAGE 3 (+ overflow copies) ----------
                var visits = data.Visits != null ? data.Visits.OrderBy(x=>x.VisitDt).ToList() : new List<VisitModel>();
                var outcomes = data.Outcomes != null ? data.Outcomes.Where(x=> x.OutcomeReportDt.HasValue).OrderBy(x => x.OutcomeReportDt).ToList() : new List<OutcomeModel>();
                var chunks = Chunk(visits, P3_ROW_TOP.Length);   // 13 visits per page
                if (chunks.Count == 0)
                    chunks.Add(new List<VisitModel>());          // still render the blank page 3

                // first chunk goes on the existing template page 3
                using (XGraphics g = NewGfx(doc.Pages[2]))
                    FillPage3(g, chunks[0], outcomes);

                // every additional chunk gets a freshly imported blank page 3
                for (int i = 1; i < chunks.Count; i++)
                {
                    PdfPage extra = doc.AddPage(template.Pages[2]);
                    using (XGraphics g = NewGfx(extra))
                        FillPage3(g, chunks[i], outcomes);
                }

                doc.Save(FILE_NAME);
            }
            return true;
        }

        private static XGraphics NewGfx(PdfPage page)
            => XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append);

        // =====================================================================
        //  low level drawing helpers
        // =====================================================================

        /// <summary>Draw text whose baseline sits at (x, y) (left aligned).</summary>
        private static void Text(XGraphics g, double x, double y, string s, XFont font = null)
        {
            if (string.IsNullOrEmpty(s)) return;
            g.DrawString(s, font ?? _font, DefaultFontColor, new XPoint(x, y), BaseLeft);
        }

        /// <summary>Put an "X" centred on a checkbox at (cx, cy).</summary>
        private static void Check(XGraphics g, double cx, double cy, bool on = true)
        {
            if (!on) return;
            g.DrawString("X", _fontX, DefaultFontColor, new XPoint(cx, cy), Center);
        }

        /// <summary>Place each character of <paramref name="text"/> into the boxes
        /// whose left positions are given by <paramref name="xs"/>, baseline = y.</summary>
        private static void Digits(XGraphics g, double[] xs, string text, double y)
        {
            if (string.IsNullOrEmpty(text)) return;
            for (int i = 0; i < text.Length && i < xs.Length; i++)
                g.DrawString(text[i].ToString(), _fontBox, DefaultFontColor, new XPoint(xs[i], y), BaseLeft);
        }

        /// <summary>Fill a dd / mm / (yy or yyyy) boxed date.</summary>
        private static void DateBoxes(XGraphics g, double[] dd, double[] mm, double[] yy, DateTime? value, double y)
        {
            if (value == null) return;
            DateTime v = value.Value;
            Digits(g, dd, v.ToString("dd"), y);
            Digits(g, mm, v.ToString("MM"), y);
            Digits(g, yy, yy.Length >= 4 ? v.ToString("yyyy") : v.ToString("yy"), y);
        }

        private static string Dmy(DateTime? v) =>
            v == null || !v.HasValue ? "" : v.Value.ToString("dd/MM/yy", CultureInfo.InvariantCulture);
        private static int AgeFrom(DateTime dob)
        {
            var t = DateTime.Today;
            int a = t.Year - dob.Year;
            if (dob.Date > t.AddYears(-a)) a--;
            return a < 0 ? 0 : a;
        }

        private static List<List<T>> Chunk<T>(List<T> src, int size)
        {
            var res = new List<List<T>>();
            for (int i = 0; i < src.Count; i += size)
                res.Add(src.GetRange(i, Math.Min(size, src.Count - i)));
            return res;
        }

        /// <summary>Safe substring (returns "" when out of range).</summary>
        private static string Sub(string s, int start, int len)
        {
            if (string.IsNullOrEmpty(s) || start >= s.Length) return "";
            return s.Substring(start, Math.Min(len, s.Length - start));
        }

        // =====================================================================
        //  PAGE 1 — Sections 1-4 and Section 6
        // =====================================================================

        // boxed character fields (baselines / left positions, all measured)
        private static readonly double[] REG_G1 = { 136.5, 147, 158.2 };
        private static readonly double[] REG_G2 = { 176.8, 187.2 };
        private static readonly double[] REG_G3 = { 209, 220.6, 231.4, 242.6, 252.6 };
        private static readonly double[] REG_G4 = { 272, 282.1 };
        private const double REG_Y = 142;

        private static readonly double[] DOB_DD = { 170.2, 181.65 };
        private static readonly double[] DOB_MM = { 200.8, 211 };
        private static readonly double[] DOB_YY = { 229.9, 241.9, 253.4, 266.9 };
        private const double DOB_Y = 184;

        private static readonly double[] HIV_DD = { 104, 115 };
        private static readonly double[] HIV_MM = { 133.2, 144 };
        private static readonly double[] HIV_YY = { 164, 175.1 };
        private const double HIV_Y = 274.2;

        // enrollment status
        private static readonly Dictionary<int, Pt> EN = new Dictionary<int, Pt>{
            {1,new Pt(159.3,74.9)},{2,new Pt(237.3,74.9)},{3,new Pt(273.5,74.9)},{4,new Pt(326.3,74.9)},{5,new Pt(379.4,73.5)}
        };

        // entry point
        private static readonly Dictionary<int, Pt> EP = new Dictionary<int, Pt>{
            {1,new Pt(229,285)},{2,new Pt(265.5,285)},{3,new Pt(316.2,284.6)},{4,new Pt(349.2,284.6)},
            {5,new Pt(41.5,297.4)},{6,new Pt(100.6,297.4)},{7,new Pt(150.1,297.1)},{8,new Pt(194.1,297.2)},
            {9,new Pt(230.6,297)},{10,new Pt(294.8,295.9)},
            {11,new Pt(42,309.4) },{12,new Pt(42.2,320.9) },{13,new Pt(42.1,332.8)}
        };

        // risk-factor
        private static readonly Dictionary<int, double> RISK_Y = new Dictionary<int, double>{
            {1,376.1},{2,381.1},{4,384.5},{8,394.1},{16,418.1}
        };
        private const double RISK_X = 96;
        //MSM 1, TGW 2, SW  3, IDU 4, unknown 5

        // marital status (1 single,2 married,3 widowed,4 divorce/separate,5 not applicable)
        private static readonly Dictionary<int, Pt> MARITAL = new Dictionary<int, Pt>{
            {1,new Pt(279.5,368)},{2,new Pt(322,368)},{3,new Pt(361.5,368)},{4,new Pt(229,378)},{5,new Pt(302,378)}
        };

        // alcoholism (1 habitual,2 social,3 never)
        private static readonly Dictionary<int, double> ALCOHOL_X = new Dictionary<int, double>{
            {1,85.9},{2,136.8},{3,182.4}
        };

        // family table rows
        private static readonly double[] FAM_ROW_Y = { 430, 445, 460, 475 };
        private static void FillPage1(XGraphics g, WhiteCardViewModel d)
        {
            var p = d.CurrentPatient ?? new PatientModel();
            if (GlobalConst.MultipleSite)
                SITE = p.SiteName;
            Text(g, 539, 69, SITE);

            Pt ep;
            // Status of Enrollment
            if (EN.TryGetValue(p.EnrollmentStatus, out ep)) Check(g, ep.X, ep.Y);

            #region Section 1 : Patient Identification
            string reg = new string((p.ArtId ?? "").Where(char.IsLetterOrDigit).ToArray());
            Digits(g, REG_G1, Sub(reg, 0, 3), REG_Y);
            Digits(g, REG_G2, Sub(reg, 3, 2), REG_Y);
            Digits(g, REG_G3, Sub(reg, 5, 5), REG_Y);
            Digits(g, REG_G4, Sub(reg, 10, 2), REG_Y);

            Text(g, 115, 167, p.Name); 
            
            Text(g, 63, 181, AgeFrom(p.DOB).ToString()); DateBoxes(g, DOB_DD, DOB_MM, DOB_YY, p.DOB, DOB_Y); Check(g, 319.2, 180.8, p.Gender == 1); Check(g, 360, 180.8, p.Gender == 2);

            Text(g, 155, 194.5, p.PatientPhoneNo);
            Text(g, 85, 207, p.Address);
            
            Text(g, 200, 220.5, p.Township); Text(g, 337, 220, p.Region);
            
            Text(g, 200, 234, p.SupporterName);            
            Text(g, 200, 260, p.SupporterPhoneNo);

            DateBoxes(g, HIV_DD, HIV_MM, HIV_YY, p.HIVTestDt, HIV_Y); Text(g, 233, 273.3, p.HIVTestPlace);

            if (EP.TryGetValue(p.EntryPoint, out ep)) Check(g, ep.X, ep.Y);
            if (p.EntryPoint == 11) Text(g, 88, 308.5, p.EntryPointOther);

            // transferred-in
            Text(g, 115, 346, p.NameOfPrevClinic); Text(g, 282, 346, Dmy(p.TransferInDt));
            #endregion

            #region Section 2 : Personal History
            double ry; // , ry2
            if (RISK_Y.TryGetValue(p.RiskFactor, out ry)) Check(g, RISK_X, ry);
            //if (RISK_Y.TryGetValue(p.RiskFactor2, out ry2)) Check(g, RISK_X, ry2);

            Check(g, 136.8, 432, p.SubTherapy); Check(g, 156.8, 432, !p.SubTherapy);
            Text(g, 77.5, 442.7, p.TypeOfSub);
            Text(g, 186.1, 434.3, Dmy(p.SubStartDt), _fontSmall);
            Text(g, 186.2, 442.2, Dmy(p.SubStopDt), _fontSmall);
            
            Check(g, 85.9, 452, p.Literate); Check(g, 136.3, 452, !p.Literate);
            Check(g, 85.9, 463.5, p.Employed); Check(g, 136.3, 463.5, !p.Employed);
            
            double ax;
            if (ALCOHOL_X.TryGetValue(p.Alcoholism, out ax)) Check(g, ax, 473.5);

            if (p.MonthlyIncome > 0) Text(g, 115, 494.6, p.MonthlyIncome.ToString());
            #endregion

            #region Section 3 : Family History
            Pt mc;
            if (MARITAL.TryGetValue(p.MaritalStatus, out mc)) Check(g, mc.X, mc.Y);
            var fam = d.FamilyMembers ?? new System.Collections.ObjectModel.ObservableCollection<FamilyHistoryModel>();
            for (int i = 0; i < fam.Count && i < FAM_ROW_Y.Length; i++)
            {
                double y = FAM_ROW_Y[i];
                var f = fam[i];
                Text(g, 227, y, f.Name);
                Text(g, 316, y, $"{f.Age}/{SexLetter(f.Sex)}");
                Text(g, 356, y, HivSign(f.HIVStatus));
                Text(g, 386, y, f.ARTStatus == true ? "Y" : (f.ARTStatus == false ? "N" : ""));
            }
            #endregion

            #region Section 4 : ART History
            Check(g, 48.6, 544.5, p.ArtBefore); Check(g, 79, 544.5, !p.ArtBefore); 
            if (p.ArtBefore)
            {
                //1 PMTCT, 2 Earlier ART, 3 PEP
                Check(g, 160.4, 525.6, p.ArtHistoryType == 1); Check(g, 202.9, 525.6, p.ArtHistoryType == 2); Check(g, 257, 525.6, p.ArtHistoryType == 3);
                var arts = (d.ArtHistories ?? new System.Collections.ObjectModel.ObservableCollection<ArtHistoryModel>()).OrderBy(a => a.ArtStartDt ?? DateTime.MaxValue).ToList();
                if(arts.Count > 0)
                {
                    Check(g, 332.2, 525.6, arts[0].ArtPlace == 1); Check(g, 370.4, 525.6, arts[0].ArtPlace == 2);
                }
            }
            // "Drugs and duration"
            // Text(g, 190, 549.5, "");
            #endregion

            #region Section 6 : baseline CD4 / ART Initiate Date
            // At 1st visit row -> baseline CD4 ; At 24-months row -> most recent CD4

            if (p.BaselineCd4Result != null)
            {
                Text(g, 735, 407.3, p.BaselineCd4Result.ToString() + StrConcat(Dmy(p.BaselineCd4Dt)));
            }

            if (d.Visits.Count > 0)
            {
                VisitModel en = d.Visits.OrderBy(x => x.VisitDt).FirstOrDefault();
                if (en != null) Text(g, 536.2, 407.3, Dmy(en.VisitDt));

                VisitModel vts = d.Visits.Where(x => x.WHOStage > 0).OrderBy(x => x.VisitDt).FirstOrDefault();
                if(vts != null) Text(g, 589, 407.3, WhoStage(vts.WHOStage));

                VisitModel wgt = d.Visits.Where(x => x.Weight > 0).OrderBy(x => x.VisitDt).FirstOrDefault();
                if (wgt != null) Text(g, 622, 407.3, wgt == null || wgt.Weight==0? "" : wgt.Weight.ToString());

                VisitModel hgt = d.Visits.Where(x => x.Height > 0).OrderBy(x => x.VisitDt).FirstOrDefault();
                if (hgt != null) Text(g, 667, 407.3, hgt == null || hgt.Height == 0 ? "" : hgt.Height.ToString());
            }
            
            Text(g, 536.2, 458.3, Dmy(p.ArtStartDt));
            #endregion
        }
        private static string SexLetter(int sex) => sex == 1 ? "M" : (sex == 2 ? "F" : "");
        private static string HivSign(int status) => status == 1 ? "+" : (status == 2 ? "-" : "?");

        // =====================================================================
        //  PAGE 2 — Sections 7, 8 and 9
        // =====================================================================

        // Section 7 table column LEFT edges, top row & row pitch.
        private static readonly double[] S7V = { 35.5, 116.5, 163.5, 207.1, 293, 316.2, 363.1, 409.2 };
        private const double S7_TOP = 102.0, S7_PITCH = 20.5;
        private static double S7Cell(int c) => S7V[c] + 2;

        // Section 9 death / transferred-out date boxes.
        private static readonly double[] D9_DD = { 657, 668 };
        private static readonly double[] D9_MM = { 687, 697 };
        private static readonly double[] D9_YY = { 717, 729 };

        // Section 8 TB blocks (top of each of the 4 blocks).
        private static readonly double[] TB_TOP = { 59.6, 166.6, 273.6, 380.6 };

        private static void FillPage2(XGraphics g, WhiteCardViewModel d)
        {
            var p = d.CurrentPatient ?? new PatientModel();
            var arts = (d.ArtHistories ?? new System.Collections.ObjectModel.ObservableCollection<ArtHistoryModel>())
                       .OrderBy(a => a.ArtStartDt ?? DateTime.MaxValue).ToList();
            var visits = (d.Visits ?? new System.Collections.ObjectModel.ObservableCollection<VisitModel>()).ToList();

            #region Section 7 : ART regimens / substitution-switch-stop
            int row = 0;
            foreach (var a in arts)
            {
                if (row >= 19) break;
                double y = S7_TOP + S7_PITCH * row + 13;
                Text(g, S7Cell(0), y, $"{a.ArtDrug}".Trim(), _fontSmall);
                Text(g, S7Cell(1), y, Dmy(a.ArtStartDt), _fontSmall);
                Text(g, S7Cell(2), y, Dmy(a.ArtEndDt), _fontSmall);
                if(row==0) Text(g, S7Cell(3), y, "Start", _fontSmall);
                row++;
            }

            var prev = string.Empty;
            foreach (var v in visits.Where(v => v.ArtChangeType > 1).OrderBy(v => v.VisitDt))
            {
                if (row >= 19) break;
                if (!string.IsNullOrEmpty(prev) && !string.IsNullOrEmpty(v.ArtDrugCombined) 
                    && prev.Equals(v.ArtDrugCombined, StringComparison.OrdinalIgnoreCase))
                    continue;
                else
                {
                    prev = v.ArtDrugCombined;
                    
                    double y = S7_TOP + S7_PITCH * row + 13;
                    Text(g, S7Cell(0), y, v.ArtDrugCombined, _fontSmall);
                    Text(g, S7Cell(1), y, Dmy(v.VisitDt), _fontSmall);
                    Text(g, S7Cell(3), y, ArtChangeText(v.ArtChangeType), _fontSmall);
                    Text(g, S7Cell(4), y, v.ArtReason > 0 ? v.ArtReason.ToString() : "", _fontSmall);
                    row++;
                }
            }
            #endregion

            #region Section 8 : TB treatment (one block per TB-treated visit, max 4)
            var tbVisits = visits.Where(v => v.TbStartDt != null || v.TbRegimen > 0 || v.TBStatus == 4).OrderBy(v => v.TbStartDt ?? DateTime.MaxValue).ToList();
            DateTime? startVt = null;
            int tbCount = 0;
            for (int i = 0; i < tbVisits.Count; i++)
            {
                if (startVt != tbVisits[i].TbStartDt)
                {
                    startVt = tbVisits[i].TbStartDt;
                    FillTbBlock(g, TB_TOP[tbCount], tbVisits[i]);
                    tbCount++;
                }
                
                if (tbVisits[i].TbStopDt != null && tbCount > 0)
                {
                    FillTbOutcomeBlock(g, TB_TOP[tbCount-1], tbVisits[i]);                    
                }
            }
                
            #endregion

            #region Section 9 : End of follow-up
            var outcomes = (d.Outcomes ?? new System.Collections.ObjectModel.ObservableCollection<OutcomeModel>()).ToList();
            var death = outcomes.FirstOrDefault(o => o.OutcomeType == 1);
            var transfer = outcomes.FirstOrDefault(o => o.OutcomeType == 3);
            if (death != null)
            {
                Check(g, 439.8, 516);
                DateBoxes(g, D9_DD, D9_MM, D9_YY, death.OutcomeDt, 519);
            }
            if (transfer != null)
            {
                Check(g, 439.5, 531);
                DateBoxes(g, D9_DD, D9_MM, D9_YY, transfer.OutcomeDt, 534.2);
                Text(g, 475, 552, transfer.NewClinic ?? "");
            }
            #endregion
        }

        private static string ArtChangeText(int t)
        {
            switch (t) { 
                case 2: return "Continue"; 
                case 3: return "Substitute"; 
                case 4: return "Switch";
                case 5: return "Stop";
                case 6: return "Restart";
                case 7: return "Restart Substitute";
                case 8: return "Restart Switch";
            }
            return "";
        }

        private static void FillTbBlock(XGraphics g, double top, VisitModel v)
        {
            // Disease classification
            Check(g, 440.5, top + 19, v.TbClassification == 1 || v.TbClassification == 2); // Pulmonary TB / EP
            Check(g, 447, top + 31, v.TbDiagnosis == 1);   // bacteriologically confirmed
            Check(g, 447, top + 44, v.TbDiagnosis == 2);   // clinically diagnosed
            Check(g, 440.5, top + 61, v.TbDrugSensitivity > 0); // drug sensitivity assessed

            Check(g, 445.5, top + 74, v.TbDrugSensitivity == 1); // sensitive
            Check(g, 445.5, top + 87, v.TbDrugSensitivity == 2); // drug resistant

            // TB regimen (1 initial, 2 retreatment, 3 childhood, 4 SLD)
            Check(g, 545, top + 17, v.TbRegimen == 1);
            Check(g, 545, top + 30, v.TbRegimen == 2);
            Check(g, 545, top + 43, v.TbRegimen == 3);
            Check(g, 545, top + 56, v.TbRegimen == 4);
            DateBoxes(g, new double[] { 540.6, 552.8 }, new double[] { 568, 579.9 }, new double[] { 595.7, 607.5 }, v.TbStartDt, top + 93.5);

            // TB registration
            Text(g, 660, top + 23, v.TbTownship, _fontSmall);
            Text(g, 660, top + 38, v.TbClinic, _fontSmall);
            Text(g, 665, top + 54, v.TbNumber, _fontSmall);
        }

        private static void FillTbOutcomeBlock(XGraphics g, double top, VisitModel v)
        {
            // Treatment outcome (1 cure,2 Rx completed,3 Rx failure,4 died,5 loss,6 not eval,7 move SLD)
            Check(g, 689, top + 65, v.TbOutcome == 1);  // cure
            Check(g, 716, top + 65, v.TbOutcome == 2);  // Rx completed
            Check(g, 625, top + 78, v.TbOutcome == 3);  // Rx failure
            Check(g, 667, top + 78, v.TbOutcome == 4);  // died
            Check(g, 693, top + 78, v.TbOutcome == 5);  // loss to follow-up
            Check(g, 756, top + 78, v.TbOutcome == 6);  // not evaluated
            Check(g, 625.2, top + 92, v.TbOutcome == 7);  // move to SLD
            //Text(g, 722, top + 92, Dmy(v.TbStopDt), _fontSmall); 735.5
            DateBoxes(g, new double[] { 722.6, 735 }, new double[] { 751.7, 762.8 }, new double[] { 780.8, 791 }, v.TbStartDt, top + 95);

        }
        // =====================================================================
        //  PAGE 3 — Section 10 visit follow-up (13 rows; duplicates on overflow)
        // =====================================================================

        // column dividers and the resulting 14 column LEFT edges
        private static readonly double[] P3_DIV = // 192.6 who(3) //art
            { 40, 87.4, 138, 186, 225, 257.9, 329, 381, 411.9, 445, 549, 594.1, 638, 704.8, 805.5 };
        // top of each of the 13 data rows
        private static readonly double[] P3_ROW_TOP =
            { 110.3, 135.1, 160.1, 185.2, 210.2, 235.2, 260.3, 285.3, 310.3, 335.3, 360.3, 385.4, 410.4 };

        private static double P3Cell(int c) => P3_DIV[c] + 2;

        private static void FillPage3(XGraphics g, List<VisitModel> visits, List<OutcomeModel> outcomes)
        {
            for (int r = 0; r < visits.Count && r < P3_ROW_TOP.Length; r++)
            {
                var v = visits[r];
                double y = P3_ROW_TOP[r] + 15;

                Text(g, P3Cell(0), y, Dmy(v.VisitDt), _fontSmall);                       // date of visit
                Text(g, P3Cell(1), y, Dmy(v.NextVisitDt), _fontSmall);                   // next visit
                Text(g, P3Cell(2), y, $"{v.Weight}/{v.Height}", _fontSmall);             // weight / height
                Text(g, P3Cell(3), y, WhoStage(v.WHOStage), _fontSmall);                 // WHO stage
                Text(g, P3Cell(4), y, PregnancyFp(v), _fontSmall);                       // pregnancy / FP
                Text(g, P3Cell(5), y, string.IsNullOrEmpty(v.OI) ? v.OiOther : v.OI, _fontSmall); // OI
                Text(g, P3Cell(6), y, v.CPT == true ? "Y" : "N", _fontSmall);                     // CPT
                Text(g, P3Cell(7), y, TbStatusCode(v.TBStatus), _fontSmall);             // TB status
                Text(g, P3Cell(8), y, v.IPT ? "Y" : "", _fontSmall);                     // IPT
                Text(g, P3Cell(9), y-4, v.ArtDrugCombined??"", _fontSmall);               // IPT
                Text(g, P3Cell(9)-1, y+5, StrConcat(v.ArtDosageCombined), _fontSmall);           // ARV drugs & dose
                Text(g, P3Cell(10), y, AdherenceCode(v.ARTAdherence), _fontSmall);       // adherence
                Text(g, P3Cell(11), y, v.ARTSideEffects, _fontSmall);                    // side effects
                //Text(g, P3Cell(12), y-4, LabCell(v), _fontExtraSmall);
                //DrawCellLines(g, P3Cell(12), P3_ROW_TOP[r], P3_DIV[13] - P3Cell(12), LabLines(v), _fontSmall);
                DrawCellLines(g, P3Cell(12), P3_ROW_TOP[r]+1.5, 168, LabLines(v), _fontSmall);
                                                  // referred to CoC
                foreach(var ot in outcomes)
                {
                    string outcome = "";
                    if (ot.OutcomeType == 1) outcome = "Died";
                    else if (ot.OutcomeType == 2) outcome = "LFU";
                    else if (ot.OutcomeType == 3) outcome = "T/O";
                    if (v.VisitDt.Date == ot.OutcomeReportDt.Value.Date)
                        {
                            if (!string.IsNullOrEmpty(ot.NewClinic))
                                Text(g, P3Cell(13), y + 5, string.Concat(outcome, " : ", ot.NewClinic), _fontSmall);
                            else Text(g, P3Cell(13), y + 5, outcome, _fontSmall);
                        }
                }
            }
        }

        private static string WhoStage(int s)
        {
            switch (s) { 
                case 1: return "I"; 
                case 2: return "II"; 
                case 3: return "III"; 
                case 4: return "IV";
            }
            return "";
        }
        private static string PregnancyFp(VisitModel v)
        {
            if (v.Pregnancy) return v.EDD != null ? "Y/" + v.EDD.Value.ToString("dd/MM/yy") : "Y";
            return v.FamilyPlanning > 0 ? "FP/" + v.FamilyPlanning : "";
        }
        private static string TbStatusCode(int tb)
        {
            switch (tb) { case 1: return "No"; case 2: return "TB Rx"; case 3: return "ND"; }
            return "";
        }
        private static string AdherenceCode(int a)
        {
            switch (a) { case 1: return ">95%"; case 2: return "80-95%"; case 3: return "<80%"; }
            return "";
        }
        private static string StrConcat(string dosage)
        {
            if (string.IsNullOrEmpty(dosage))
                return string.Empty;
            return string.Concat(" (", dosage, ")");
        }
        private static string Slot(string name, string dose)
            => string.IsNullOrEmpty(name) ? "" : (name + (string.IsNullOrEmpty(dose) ? "" : " " + dose));
        private static List<string> LabLines(VisitModel v)
        {
            var parts = new List<string>();
            AddIf(parts, LabItem("VL", v.VL, v.VLResultDt));
            AddIf(parts, LabItem("CD4", v.CD4, v.CD4ResultDt));
            AddIf(parts, LabItem("HBV", BCLabTest(v.HBV), v.HBVResultDt));
            AddIf(parts, LabItem("HCV", BCLabTest(v.HCV), v.HCVResultDt));
            AddIf(parts, LabItem("Cr", v.Cr, null));
            return parts;
        }
        private static string LabItem(string label, object value, DateTime? dt)
        {
            if (value == null) return null;
            string s = label + ": " + value;
            string d = Dmy(dt);
            return string.IsNullOrEmpty(d) ? s : s + " (" + d + ")";
        }
        private static void AddIf(List<string> list, string s)
        {
            if (!string.IsNullOrEmpty(s)) list.Add(s);
        }

        /// <summary>
        /// Draw a set of strings inside a narrow cell: each item begins on its own line,
        /// any line wider than <paramref name="cellWidth"/> is character-wrapped, and the
        /// total number of lines is capped so the text never overflows the row.
        /// </summary>
        private const double CELL_LINE_H = 8;     // vertical distance between wrapped lines
        private const double CELL_FIRST_OFFSET = 5; // first baseline below the row top
        private const double P3_ROW_HEIGHT = 25;  // visit-row height on page 3
        /// P3_DIV = { 40, 87.4, 138, 186, 225, 257.9, 322.5, 383, 411.9, 445, 549, 594.1, 640, 704.8, 805.5 };
        //  P3_ROW_TOP = { 110.3, 135.1, 160.1, 185.2, 210.2, 235.2, 260.3, 285.3, 310.3, 335.3, 360.3, 385.4, 410.4 }
        // r = 1, y = 16,
        //                  640     ,   135.1       , 704.8 - 640 - 2 =  62.8 ,     
        // DrawCellLines(g, P3Cell(12), P3_ROW_TOP[r], P3_DIV[13] - P3Cell(12), LabLines(v), _fontExtraSmall);
        private static void DrawCellLines(XGraphics g, double left, double rowTop,
            double cellWidth, IEnumerable<string> items, XFont font)
        {
            // left=640 , rowTop=135.1 , cellWidth=62.8
            Console.WriteLine($"rowTop ::> {rowTop}");
            var lines = new List<string>();
            if (items == null || items.Count() == 0)
                return;
            /*foreach (var item in items) 
                WrapInto(g, item, font, cellWidth, lines);*/
            if(items != null && items.Count() > 0)
                WrapInto(g, string.Join(", ", items.ToList()), font, cellWidth, lines);

            int maxLines = (int)((P3_ROW_HEIGHT - CELL_FIRST_OFFSET) / CELL_LINE_H); //6
            Console.WriteLine($"maxLines ::> {maxLines}");
            int n = Math.Min(lines.Count, maxLines);
            for (int i = 0; i < n; i++)
                g.DrawString(lines[i], font, DefaultFontColor, new XPoint(left, rowTop + CELL_FIRST_OFFSET + i * CELL_LINE_H), BaseLeft);
        }

        private static void WrapInto(XGraphics g, string s, XFont font, double maxWidth, List<string> outLines)
        {
            if (string.IsNullOrEmpty(s)) return;
            if (g.MeasureString(s, font).Width <= maxWidth) { outLines.Add(s); return; }

            string cur = "";
            foreach (char c in s)
            {
                string test = cur + c;
                if (cur.Length > 0 && g.MeasureString(test, font).Width > maxWidth)
                {
                    outLines.Add(cur);
                    cur = c.ToString();
                }
                else cur = test;
            }
            if (cur.Length > 0) outLines.Add(cur);
        }
        private static string BCLabTest(bool? val) => val == true ? "+" : (val == false ? "-" : null);
    }
}
