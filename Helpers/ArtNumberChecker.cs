using System;
using System.Collections.Generic;
using System.Linq;
using SQLite;
using OpenMRSLite.Helpers.Sync;

namespace OpenMRSLite.Helpers
{
    /// <summary>One patient whose ART number is not in the expected format.</summary>
    public class ArtNumberIssue
    {
        public int PatientId { get; set; }
        public string PatientName { get; set; }
        public string Value { get; set; }

        /// <summary>Why the value was refused, from ArtNumber.Explain.</summary>
        public string Problem { get; set; }

        /// <summary>
        /// What the value becomes once padded into the expected format, or null
        /// when it cannot be converted safely and a person has to decide.
        /// </summary>
        public string Converted { get; set; }
    }

    /// <summary>What a run of the checker found.</summary>
    public class ArtNumberCheckResult
    {
        public int Checked { get; set; }
        public int Blank { get; set; }
        public List<ArtNumberIssue> Issues { get; set; } = new List<ArtNumberIssue>();
    }

    /// <summary>What a run of the converter did.</summary>
    public class ArtNumberConvertResult
    {
        public int Converted { get { return Applied.Count; } }

        /// <summary>The issues written, with the number each now has in Converted.</summary>
        public List<ArtNumberIssue> Applied { get; set; } = new List<ArtNumberIssue>();

        /// <summary>Conversions skipped because another patient already holds that number.</summary>
        public List<string> Collisions { get; set; } = new List<string>();
    }

    /// <summary>
    /// Finds ART numbers that are not in the expected format and pads them into
    /// it. Lite's counterpart of AdminTools' NapNumberChecker; Lite keeps the
    /// number in one place only, Patients.ArtId.
    ///
    /// "Expected format" is ArtNumber's - the same rule the sync applies - so a
    /// number this tool accepts is one the hub accepts, and every patient the
    /// sync holds back for a wrong format is listed here.
    /// </summary>
    public static class ArtNumberChecker
    {
        public static bool IsValid(string artId)
        {
            return ArtNumber.IsValid(artId);
        }

        /// <summary>
        /// Turns a wrongly written ART number into the expected format by padding
        /// each group out to its proper width, e.g. 49/02/220/18 becomes
        /// 049/02/00220/18 and 049/02/D795/18 becomes 049/02/D0795/18. Myanmar
        /// digits are written as 0-9, and surrounding spaces are dropped.
        ///
        /// Only padding is done. Nothing is ever truncated, reordered or guessed,
        /// so a value that is too long, has the wrong number of groups, or holds
        /// unexpected characters is left for a person to decide about. The result
        /// is checked against the format before it is offered.
        /// </summary>
        /// <returns>true when a valid replacement could be built.</returns>
        public static bool TryConvert(string artId, out string converted)
        {
            converted = null;
            if (string.IsNullOrWhiteSpace(artId)) return false;

            var parts = AsciiDigits(artId.Trim()).Split('/');
            if (parts.Length != 4) return false;

            var first = PadDigits(parts[0], 3);
            var second = PadDigits(parts[1], 2);
            var third = PadThirdGroup(parts[2]);
            var fourth = PadDigits(parts[3], 2);
            if (first == null || second == null || third == null || fourth == null) return false;

            var candidate = string.Join("/", first, second, third, fourth);

            // never hand back something that is not actually in the format
            if (!IsValid(candidate)) return false;

            converted = candidate;
            return true;
        }

        /// <summary>Myanmar digits (U+1040-U+1049) as ASCII 0-9; everything else unchanged.</summary>
        private static string AsciiDigits(string value)
        {
            var chars = value.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (chars[i] >= '၀' && chars[i] <= '၉') chars[i] = (char)('0' + (chars[i] - '၀'));
            return new string(chars);
        }

        /// <summary>ASCII digits, padded up to width. Null when it is not digits, or is already too long.</summary>
        private static string PadDigits(string part, int width)
        {
            part = part.Trim();
            if (part.Length == 0 || part.Length > width || !part.All(c => c >= '0' && c <= '9')) return null;
            return part.PadLeft(width, '0');
        }

        /// <summary>
        /// The third group is either five digits, or a letter followed by four
        /// digits. The letter is kept as the clinic wrote it; only the digits after
        /// it are padded.
        /// </summary>
        private static string PadThirdGroup(string part)
        {
            part = part.Trim();
            if (part.Length == 0) return null;

            if ((part[0] >= 'A' && part[0] <= 'Z') || (part[0] >= 'a' && part[0] <= 'z'))
            {
                var digits = PadDigits(part.Substring(1), 4);
                return digits == null ? null : part[0] + digits;
            }

            return PadDigits(part, 5);
        }

        /// <summary>
        /// Every patient whose ART number is not in the expected format. Blank
        /// numbers are counted but not listed: a patient not given a number yet is
        /// a different problem from one whose number is written wrongly.
        /// </summary>
        public static ArtNumberCheckResult Run(SQLiteConnection db)
        {
            var result = new ArtNumberCheckResult();

            foreach (var p in db.Query<PatientRow>("SELECT PatientId, Name, ArtId FROM Patients ORDER BY PatientId"))
            {
                if (string.IsNullOrWhiteSpace(p.ArtId))
                {
                    result.Blank++;
                    continue;
                }

                result.Checked++;
                if (IsValid(p.ArtId)) continue;

                string converted;
                TryConvert(p.ArtId, out converted);
                result.Issues.Add(new ArtNumberIssue
                {
                    PatientId = p.PatientId,
                    PatientName = p.Name ?? "",
                    Value = p.ArtId,
                    Problem = ArtNumber.Explain(p.ArtId),
                    Converted = converted
                });
            }

            return result;
        }

        /// <summary>
        /// Writes the new numbers, all in one transaction. A number already held
        /// by another patient is skipped and reported, because two patients with
        /// one number would be merged into one record on the hub. Compared trimmed
        /// and case-insensitively, the way the sync finds duplicates.
        ///
        /// The Patients trigger stamps LastUpdated, so each corrected patient goes
        /// to the hub on the next sync with their visits.
        /// </summary>
        public static ArtNumberConvertResult Convert(SQLiteConnection db, IList<ArtNumberIssue> issues)
        {
            var outcome = new ArtNumberConvertResult();

            var owners = new Dictionary<string, HashSet<int>>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in db.Query<PatientRow>("SELECT PatientId, ArtId FROM Patients WHERE ArtId IS NOT NULL"))
            {
                if (string.IsNullOrWhiteSpace(p.ArtId)) continue;
                Claim(owners, p.ArtId.Trim(), p.PatientId);
            }

            db.RunInTransaction(() =>
            {
                foreach (var issue in issues)
                {
                    if (string.IsNullOrEmpty(issue.Converted)) continue;

                    HashSet<int> holders;
                    if (owners.TryGetValue(issue.Converted, out holders) && holders.Any(id => id != issue.PatientId))
                    {
                        outcome.Collisions.Add(issue.Value + " -> " + issue.Converted + " (patient " + issue.PatientId +
                                               ", number already used by patient " +
                                               string.Join(",", holders.Where(id => id != issue.PatientId)) + ")");
                        continue;
                    }

                    db.Execute("UPDATE Patients SET ArtId = ? WHERE PatientId = ?", issue.Converted, issue.PatientId);
                    Claim(owners, issue.Converted, issue.PatientId);
                    outcome.Applied.Add(issue);
                }
            });

            return outcome;
        }

        /// <summary>
        /// Marks the number as taken from here on, so a later issue converting to
        /// the same one is caught rather than written on top of it.
        /// </summary>
        private static void Claim(Dictionary<string, HashSet<int>> owners, string value, int patientId)
        {
            HashSet<int> holders;
            if (!owners.TryGetValue(value, out holders))
            {
                holders = new HashSet<int>();
                owners[value] = holders;
            }
            holders.Add(patientId);
        }

        private class PatientRow
        {
            public int PatientId { get; set; }
            public string Name { get; set; }
            public string ArtId { get; set; }
        }
    }
}
