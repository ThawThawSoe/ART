using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Markup;
using Type = System.Type;

namespace OpenMRSLite.Helpers
{
    public class SexConverters : MarkupExtension, IValueConverter
    {
        private static SexConverters _converter = null;
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            if (_converter == null)
                _converter = new SexConverters();
            return _converter;
        }

        object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value != null)
            {
                int code = (int)value;
                string des = "";
                switch (code)
                {
                    case 1:
                        des = "Male";
                        break;
                    case 2:
                        des = "Female";
                        break;
                }
                return des;
            }
            return null;
        }

        object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class YesNoConverters : MarkupExtension, IValueConverter
    {
        private static YesNoConverters _converter = null;
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            if (_converter == null)
                _converter = new YesNoConverters();
            return _converter;
        }

        object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value != null)
            {
                string des = "";
                switch (value)
                {
                    case true:
                        des = "Yes";
                        break;
                    case false:
                        des = "No";
                        break;
                }
                return des;
            }
            return null;
        }

        object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BooleanConverter : MarkupExtension, IValueConverter
    {
        private static BooleanConverter _converter = null;
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            return _converter ?? (_converter = new BooleanConverter());
        }
        object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null || parameter == null)
                return false;

            bool currentValue = System.Convert.ToBoolean(value);
            bool paramValue = System.Convert.ToBoolean(parameter);

            return currentValue == paramValue;
        }

        object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isChecked && isChecked)
            {
                return System.Convert.ToBoolean(parameter);
            }

            return Binding.DoNothing;
        }
    }

    public class IntConverter : MarkupExtension, IValueConverter
    {
        private static IntConverter _converter;

        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            return _converter ?? (_converter = new IntConverter());
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null || parameter == null)
                return false;

            return System.Convert.ToInt32(value) ==
                   System.Convert.ToInt32(parameter);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isChecked && isChecked)
            {
                return System.Convert.ToInt32(parameter);
            }

            return Binding.DoNothing;
        }
    }

    public class HivStatusConverters : MarkupExtension, IValueConverter
    {
        private static HivStatusConverters _converter = null;
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            if (_converter == null)
                _converter = new HivStatusConverters();
            return _converter;
        }

        object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value != null)
            {
                int code = (int)value;
                string des = "unknown";
                switch (code)
                {
                    case 1:
                        des = "Positive (+)";
                        break;
                    case 2:
                        des = "Negative (-)";
                        break;
                    case 3:
                        des = "unknown";
                        break;
                }
                return des;
            }
            return null;
        }

        object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class ArtTypeConverters : MarkupExtension, IValueConverter
    {
        private static ArtTypeConverters _converter = null;
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            if (_converter == null)
                _converter = new ArtTypeConverters();
            return _converter;
        }

        object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value != null)
            {
                int code = (int)value;
                string des = "";
                switch (code)
                {
                    case 1:
                        des = "PMTCT";
                        break;
                    case 2:
                        des = "Earlier ART";
                        break;
                    case 3:
                        des = "PEP";
                        break;
                }
                return des;
            }
            return null;
        }

        object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class ArtPlaceConverters : MarkupExtension, IValueConverter
    {
        private static ArtPlaceConverters _converter = null;
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            if (_converter == null)
                _converter = new ArtPlaceConverters();
            return _converter;
        }

        object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value != null)
            {
                int code = (int)value;
                string des = "";
                switch (code)
                {
                    case 1:
                        des = "Public";
                        break;
                    case 2:
                        des = "Private";
                        break;
                    case 3:
                        des = "INGO";
                        break;
                }
                return des;
            }
            return null;
        }

        object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class ArtLineConverters : MarkupExtension, IValueConverter
    {
        private static ArtLineConverters _converter = null;
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            if (_converter == null)
                _converter = new ArtLineConverters();
            return _converter;
        }

        object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value != null)
            {
                int code = (int)value;
                string des = "";
                switch (code)
                {
                    case 1:
                        des = GlobalVars.FirstLineART;
                        break;
                    case 2:
                        des = GlobalVars.SecondLineART;
                        break;
                    case 3:
                        des = GlobalVars.ThirdLineART;
                        break;
                    case 5:
                        des = "Pre ART";   // saved as 5 when Pre ART is ticked on the Regimen page
                        break;
                }
                return des;
            }
            return null;
        }

        object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class ArtAdherenceConverters : MarkupExtension, IValueConverter
    {
        private static ArtAdherenceConverters _converter = null;
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            if (_converter == null)
                _converter = new ArtAdherenceConverters();
            return _converter;
        }

        object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value != null)
            {
                int code = (int)value;
                string des = "";
                switch (code)
                {
                    case 1:
                        des = ">95%";
                        break;
                    case 2:
                        des = "80-95%";
                        break;
                    case 3:
                        des = "<80%";
                        break;
                }
                return des;
            }
            return null;
        }

        object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class RegimenSubConverters : MarkupExtension, IValueConverter
    {
        private static RegimenSubConverters _converter = null;
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            if (_converter == null)
                _converter = new RegimenSubConverters();
            return _converter;
        }

        object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value != null)
            {
                int code = (int)value;
                string des = "";
                switch (code)
                {
                    case 1:
                        des = "Pre ART";
                        break;
                    case 2:
                        des = "on ART";
                        break;
                    case 3:
                        des = "Substitute";
                        break;
                    case 4:
                        des = "Switch";
                        break;
                    case 5:
                        des = "Stop";
                        break;
                    case 6:
                        des = "Restart Continue";
                        break;
                    case 7:
                        des = "Restart Substitute";
                        break;
                    case 8:
                        des = "Restart Switch";
                        break;
                }
                return des;
            }
            return null;
        }

        object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class RegimenReasonConverters : MarkupExtension, IMultiValueConverter
    {
        private static RegimenReasonConverters _converter = null;
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            if (_converter == null)
                _converter = new RegimenReasonConverters();
            return _converter;
        }

        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            int changeType = 0;
            int code = 0;
            try
            {
                changeType = (int)values[0];
                code = (int)values[1];
            }
            catch(Exception ex)
            {
                Console.WriteLine("Converters.cs 310 ::> "+ ex.Message);
            }
            //int changeType = (int)values[0];
            //int code = (int)values[1];
            string des = "";
            if ((changeType == GlobalVars.ART_SUB) || (changeType == GlobalVars.ART_RESTART_SUB) || (changeType == GlobalVars.ART_SWITCH) || (changeType == GlobalVars.ART_RESTART_SWITCH))
            {
                switch (code)
                {
                    case 0:
                        des = "";
                        break;
                    case 1:
                        des = "Toxicity";
                        break;
                    case 2:
                        des = "Pregnancy";
                        break;
                    case 3:
                        des = "New TB";
                        break;
                    case 4:
                        des = "New Drug";
                        break;
                    case 5:
                        des = "Out of Stock";
                        break;
                    case 6:
                        des = "Other/Tx Failure";
                        break;
                    case 7:
                        des = "Clinical";
                        break;
                    case 8:
                        des = "Immunology";
                        break;
                    case 9:
                        des = "Virology";
                        break;
                }
            }
            else if (changeType == GlobalVars.ART_STOP)
            {
                switch (code)
                {
                    case 0:
                        des = "";
                        break;
                    case 1:
                        des = "Toxicity";
                        break;
                    case 2:
                        des = "Pregnancy";
                        break;
                    case 3:
                        des = "Failure";
                        break;
                    case 4:
                        des = "Poor Adherence";
                        break;
                    case 5:
                        des = "Illness";
                        break;
                    case 6:
                        des = "Out of Stock";
                        break;
                }
            }
            
            return des;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class TbAssessmentConverters : MarkupExtension, IValueConverter
    {
        private static TbAssessmentConverters _converter = null;
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            if (_converter == null)
                _converter = new TbAssessmentConverters();
            return _converter;
        }

        object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value != null)
            {
                int code = (int)value;
                string des = "";
                switch (code)
                {
                    case 0:
                        des = "";
                        break;
                    case 1:
                        des = "No TB";
                        break;
                    case 2:
                        des = "TB";
                        break;
                    case 3:
                        des = "Not Done";
                        break;
                }
                return des;
            }
            return null;
        }

        object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class OutcomeConverters : MarkupExtension, IValueConverter
    {
        private static OutcomeConverters _converter = null;
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            if (_converter == null)
                _converter = new OutcomeConverters();
            return _converter;
        }

        object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value != null)
            {
                int code = (int)value;
                string des = "";

                switch (code)
                {
                    case 0:
                        des = "Unknown";
                        break;
                    case 1:
                        des = "Death";
                        break;
                    case 2:
                        des = "LFU";
                        break;
                    case 3:
                        des = "Transferred out";
                        break;
                    case 4:
                        des = "Regular";
                        break;
                    case 5:
                        des = "Missing";
                        break;
                }
                return des;
            }
            return null;
        }

        object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class RelationConverters : MarkupExtension, IValueConverter
    {
        private static RelationConverters _converter = null;
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            if (_converter == null)
                _converter = new RelationConverters();
            return _converter;
        }

        object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value != null)
            {
                int code = (int)value;
                string des = "";
                switch (code)
                {
                    case 0:
                        des = "";
                        break;
                    case 1:
                        des = "Spouse,first marriage";
                        break;
                    case 2:
                        des = "Spouse,second marriage";
                        break;
                    case 3:
                        des = "Spouse,third marriage";
                        break;
                    case 4:
                        des = "Child";
                        break;
                }
                return des;
            }
            return null;
        }

        object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class SpecimenTypeConverter : MarkupExtension, IValueConverter
    {
        private static SpecimenTypeConverter _converter = null;
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            if (_converter == null)
                _converter = new SpecimenTypeConverter();
            return _converter;
        }
        object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null || parameter == null)
                return false;

            return value.ToString() == parameter.ToString();
        }

        object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool isChecked = (bool)value;

            if (isChecked)
                return int.Parse(parameter.ToString());

            return Binding.DoNothing;
        }
    }

    public class VlReasonConverter : MarkupExtension, IValueConverter
    {
        private static VlReasonConverter _converter = null;
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            if (_converter == null)
                _converter = new VlReasonConverter();
            return _converter;
        }
        object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            /*if (value == null || parameter == null)
                return false;

            return value.ToString() == parameter.ToString();*/
            if (value == null || parameter == null)
                return false;

            int vlReason = System.Convert.ToInt32(value);
            int param = System.Convert.ToInt32(parameter);

            // Special rule for 163630 (Targeted)
            if (param == 163630)
            {
                return vlReason == 163630 || vlReason == 163631 || vlReason == 163632;
            }

            // Normal behavior
            return vlReason == param;
        }

        object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            /*bool isChecked = (bool)value;

            if (isChecked)
                return int.Parse(parameter.ToString());

            return Binding.DoNothing;*/
            if (value is bool isChecked && isChecked)
            {
                return System.Convert.ToInt32(parameter);
            }

            return Binding.DoNothing;
        }
    }

    public class AgeConverter : MarkupExtension, IValueConverter
    {
        private static AgeConverter _converter;

        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            return _converter ?? (_converter = new AgeConverter());
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null)
                return null;

            DateTime birthdate;

            if (!DateTime.TryParse(value.ToString(), out birthdate))
                return null;

            DateTime today = DateTime.Today;

            int age = today.Year - birthdate.Year;

            // Adjust age if birthday has not occurred yet this year
            if (today.Month < birthdate.Month)
            {
                age--;
            }
            else if (today.Month == birthdate.Month &&
                     today.Day < birthdate.Day)
            {
                age--;
            }

            return string.Concat(age," yr");
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }

    public class AgeConverterInt : MarkupExtension, IValueConverter
    {
        private static AgeConverterInt _converter;

        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            return _converter ?? (_converter = new AgeConverterInt());
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null)
                return null;

            DateTime birthdate;

            if (!DateTime.TryParse(value.ToString(), out birthdate))
                return null;

            DateTime today = DateTime.Today;

            int age = today.Year - birthdate.Year;

            // Adjust age if birthday has not occurred yet this year
            if (today.Month < birthdate.Month)
            {
                age--;
            }
            else if (today.Month == birthdate.Month &&
                     today.Day < birthdate.Day)
            {
                age--;
            }

            return age.ToString();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
