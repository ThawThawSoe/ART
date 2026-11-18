using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenMRSLite.Helpers
{
    public class DeviceInformation
    {
        public static string GetDeviceId()
        {
            string deviceId = string.Empty;
            RegistryKey regKey = null;

            try
            {
                var regDefault = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", false);
                deviceId = regDefault.GetValue("ProductId").ToString();
            }
            catch (Exception ex)
            {
                deviceId = string.Empty; //deviceId = $"Error: {ex.Message}";
            }
            finally
            {
                regKey?.Close();
            }

            return deviceId;
        }
    }


}
