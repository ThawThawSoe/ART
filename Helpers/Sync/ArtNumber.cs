using System.Text.RegularExpressions;

namespace OpenMRSLite.Helpers.Sync
{
    /// <summary>
    /// The shape of an ART number. Must agree exactly with HubSync.Core's
    /// ArtNumber and with the hub's own check, because the hub keys patients on
    /// this value: one programme number is one patient record.
    ///
    ///   NNN/YY/LNNNN/YY    e.g. 001/12/A0001/12   (letter then four digits)
    ///   NNN/YY/NNNNN/YY    e.g. 001/12/00001/12   (five digits)
    ///
    /// [0-9] rather than \d, because in .NET \d also matches Myanmar digits and
    /// the hub's stored values are ASCII. The alternation is grouped so both
    /// branches sit inside the anchors - written as ^A|B$ the anchors bind one
    /// branch each and pasted-in junk passes.
    /// </summary>
    public static class ArtNumber
    {
        public const string Pattern =
            @"^(?:[0-9]{3}/[0-9]{2}/[a-zA-Z][0-9]{4}/[0-9]{2}|[0-9]{3}/[0-9]{2}/[0-9]{5}/[0-9]{2})$";

        public const string Expected =
            "NNN/YY/LNNNN/YY or NNN/YY/NNNNN/YY, for example 001/12/A0001/12 or 001/12/00001/12";

        private static readonly Regex Shape =
            new Regex(Pattern, RegexOptions.CultureInvariant | RegexOptions.Compiled);

        public static bool IsValid(string artId)
        {
            return !string.IsNullOrWhiteSpace(artId) && Shape.IsMatch(artId.Trim());
        }

        /// <summary>Why a value was refused, specific enough to fix at the facility.</summary>
        public static string Explain(string artId)
        {
            if (string.IsNullOrWhiteSpace(artId)) return "no ART number recorded";

            var value = artId.Trim();
            if (value != artId) return "has leading or trailing spaces";

            var groups = value.Split('/');
            if (groups.Length != 4) return groups.Length + " group(s) separated by '/', expected 4";

            if (groups[0].Length != 3) return "first group is " + groups[0].Length + " character(s), expected 3 digits";
            if (groups[1].Length != 2) return "second group is " + groups[1].Length + " character(s), expected 2 digits";
            if (groups[2].Length != 5) return "third group is " + groups[2].Length + " character(s), expected 5";
            if (groups[3].Length != 2) return "fourth group is " + groups[3].Length + " character(s), expected 2 digits";

            return "right lengths, wrong characters";
        }
    }
}
