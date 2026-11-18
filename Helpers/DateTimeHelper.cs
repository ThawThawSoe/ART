using System;

namespace OpenMRSLite.Helpers
{
    public static class DateTimeHelper
    {
        public static int MonthDifference(this DateTime lValue, DateTime rValue)
        {
            return Math.Abs((lValue.Month - rValue.Month) + 12 * (lValue.Year - rValue.Year));
        }

        public static DateTime? ParseDateTime(string input)
        {
            DateTime defaultDt = DateTime.Now;
            if ((DateTime.TryParseExact(input, "dd-MM-yyyy", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out defaultDt)) ||
                (DateTime.TryParseExact(input, "dd-MMM-yy", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out defaultDt)) ||
                (DateTime.TryParseExact(input, "dd-MMM-yyyy", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out defaultDt)) ||
                (DateTime.TryParseExact(input, "d/M/yyyy", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out defaultDt)) ||
                (DateTime.TryParseExact(input, "dd/MM/yyyy", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out defaultDt)) ||
                (DateTime.TryParseExact(input, "dd/MMM/yyyy", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out defaultDt)) ||
                (DateTime.TryParseExact(input, "M/d/yyyy", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out defaultDt)) ||
                (DateTime.TryParseExact(input, "MM/dd/yyyy", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out defaultDt)) ||
                (DateTime.TryParseExact(input, "d/M/yy", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out defaultDt)) ||
                (DateTime.TryParseExact(input, "dd/MM/yy", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out defaultDt)) ||
                (DateTime.TryParseExact(input, "M/d/yy", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out defaultDt)) ||
                (DateTime.TryParseExact(input, "MM/dd/yy", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out defaultDt)) ||
                (DateTime.TryParseExact(input, "yyyy/MM/dd", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out defaultDt)) ||
                (DateTime.TryParseExact(input, "yyyy/M/d", null, System.Globalization.DateTimeStyles.AllowWhiteSpaces, out defaultDt)))
                return defaultDt;

            return null;
        }
    }
}
