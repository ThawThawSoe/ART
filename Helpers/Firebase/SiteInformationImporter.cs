using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

using FireSharp.Config;
using FireSharp.Interfaces;
using FireSharp.Response;

using OpenMRSLite.DAL;
using OpenMRSLite.Models;
using OpenMRSLite.Models.Firebase;
using OpenMRSLite.Models.Local;

namespace OpenMRSLite.Helpers.Firebase
{
    public class SiteInformationImporter
    {
        public const string SCHEMA = "SiteInformation";

        IFirebaseConfig config = new FirebaseConfig
        {
            AuthSecret = "naSuPszSoxRr912UECv6RrxafEg5N0U8vq4JiMZv",
            BasePath = "https://openmrs-4d4bf-default-rtdb.firebaseio.com/"
        };

        IFirebaseClient client;

        public SiteInformationImporter()
        {
            client = new FireSharp.FirebaseClient(config);
        }

        public void SetupClientBase()
        {
            client = new FireSharp.FirebaseClient(config);
        }

        public async void AddInformation()
        {
            try
            {
                var db = LocalDb.Instance.db;
                var allPatients = db.Table<PatientModel>().ToList();

                client = new FireSharp.FirebaseClient(config);
                if (client != null)
                {
                    var flag = GlobalConst.MultipleSite;
                    SiteInformationModel data = new SiteInformationModel();
                    data.DeviceId = DeviceInformation.GetDeviceId();

                    // check
                    FirebaseResponse response = await client.GetAsync(SCHEMA + "/" + data.DeviceId);
                    SiteInformationModel result = response.ResultAs<SiteInformationModel>();
                    List<string> siteList = new List<string>();
                    if (result != null) data = result;
                    if (flag)
                    {
                        siteList = allPatients.GroupBy(x => x.SiteName).Select(x => x.FirstOrDefault().SiteName).ToList();
                        if (siteList != null && siteList.Contains(null)) siteList[siteList.IndexOf(null)] = GlobalConst.SiteName;
                    }
                    else
                    {
                        siteList.Add(GlobalConst.SiteName);
                    }

                    if (data.DbList.Count > 0)
                    {
                        bool existDb = false;
                        foreach (var siteDb in data.DbList)
                        {
                            if (siteDb.Key.Equals(GlobalConst.DbId))
                            {
                                existDb = true;
                                // update db site list
                                var list = siteDb.Value;
                                if (!flag)
                                {
                                    list.SiteList.Remove(GlobalConst.SiteName);
                                    // assume that there is only one site
                                    foreach (string site in siteList)
                                    {
                                        SiteDataModel dd = new SiteDataModel();
                                        dd.MaleTotal = allPatients.Where(x => x.Gender == 1).ToList().Count;
                                        dd.FemaleTotal = allPatients.Where(x => x.Gender == 2).ToList().Count;
                                        dd.ProcessedDatetime = DateTime.Now;
                                        siteDb.Value.SiteList.Add(site, dd);
                                    }
                                }
                                else
                                {
                                    if (list.SiteList.ContainsKey("STD Team"))
                                    {
                                        list.SiteList.Remove("STD Team");
                                    }

                                    foreach (string site in siteList)
                                    {
                                        if (list.SiteList.ContainsKey(site))
                                        {
                                            siteDb.Value.SiteList[site].MaleTotal = allPatients.Where(x => x.SiteName == (site == GlobalConst.SiteName ? null : site) && x.Gender == 1).ToList().Count;
                                            siteDb.Value.SiteList[site].FemaleTotal = allPatients.Where(x => x.SiteName == (site == GlobalConst.SiteName ? null : site) && x.Gender == 2).ToList().Count;
                                            siteDb.Value.SiteList[site].ProcessedDatetime = DateTime.Now;
                                        }
                                        else
                                        {
                                            SiteDataModel dd = new SiteDataModel();
                                            dd.MaleTotal = allPatients.Where(x => x.SiteName == (site == GlobalConst.SiteName ? null : site) && x.Gender == 1).ToList().Count;
                                            dd.FemaleTotal = allPatients.Where(x => x.SiteName == (site == GlobalConst.SiteName ? null : site) && x.Gender == 2).ToList().Count;
                                            dd.ProcessedDatetime = DateTime.Now;
                                            siteDb.Value.SiteList.Add(site, dd);
                                        }
                                    }
                                }
                                

                                // To check the sites that are no longer needed to record
                                List<string> checkAllSites = new List<string>();
                                foreach (var upd in list.SiteList)
                                {
                                    checkAllSites.Add(upd.Key);
                                }

                                foreach (string upd in checkAllSites)
                                {
                                    string temp = (upd == null) ? GlobalConst.SiteName : upd;
                                    if (!siteList.Contains(temp))
                                    {
                                        list.SiteList.Remove(temp);
                                    }
                                }
                                break;
                            }
                        }

                        if (!existDb)
                        {
                            SiteDbDataModel dbInfo = new SiteDbDataModel();
                            foreach (string site in siteList)
                            {
                                SiteDataModel dd = new SiteDataModel();
                                dd.MaleTotal = allPatients.Where(x => x.SiteName == (site == GlobalConst.SiteName ? null : site) && x.Gender == 1).ToList().Count;
                                dd.FemaleTotal = allPatients.Where(x => x.SiteName == (site == GlobalConst.SiteName ? null : site) && x.Gender == 2).ToList().Count;
                                dd.ProcessedDatetime = DateTime.Now;
                                dbInfo.SiteList.Add(site, dd);
                            }
                            data.DbList.Add(GlobalConst.DbId, dbInfo);
                        }
                    }
                    else
                    {
                        SiteDbDataModel dbInfo = new SiteDbDataModel();
                        foreach (string site in siteList)
                        {
                            SiteDataModel dd = new SiteDataModel();
                            dd.MaleTotal = allPatients.Where(x => x.SiteName == (site == GlobalConst.SiteName ? null : site) && x.Gender == 1).ToList().Count;
                            dd.FemaleTotal = allPatients.Where(x => x.SiteName == (site == GlobalConst.SiteName ? null : site) && x.Gender == 2).ToList().Count;
                            dd.ProcessedDatetime = DateTime.Now;
                            dbInfo.SiteList.Add(site, dd);
                        }
                        data.DbList.Add(GlobalConst.DbId, dbInfo);
                    }

                    data.AppVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
                    SetResponse setResponse = await client.SetAsync(SCHEMA + "/" + data.DeviceId, data);
                    //SiteInformationModel result = setResponse.ResultAs<SiteInformationModel>();
                }
            }
            catch(Exception e)
            {
                Console.WriteLine("MMM : "+ e.Message.ToString());
            }

            /*if (client != null)
            {
                SiteInformationModel data = new SiteInformationModel();
                data.DeviceId = DeviceInformation.GetDeviceId();

                // check
                FirebaseResponse response = await client.GetAsync(SCHEMA + "/" + data.DeviceId);
                SiteInformationModel result = response.ResultAs<SiteInformationModel>();
                if (result != null) data = result;
                
                if(data.DbList.Count > 0)
                {
                    bool existDb = false;
                    foreach (var siteDb in data.DbList)
                    {
                        if (siteDb.DbId.Equals(GlobalConst.DbId))
                        {
                            existDb = true;
                            // update db site list
                            foreach (var site in siteList)
                            {
                                var existingSites = siteDb.SiteList.Select(x => x.SiteName).ToList();
                                var temp = (site == null) ? GlobalConst.SiteName : site;

                                if (existingSites.Contains(temp))
                                {
                                    siteDb.SiteList.Where(x => x.SiteName == temp).ToList().ForEach(
                                    x =>
                                        {
                                            x.MaleTotal = allPatients.Where(y=> y.SiteName == temp && y.Gender == 1).ToList().Count;
                                            x.FemaleTotal = allPatients.Where(y => y.SiteName == temp && y.Gender == 2).ToList().Count;
                                            x.ProcessedDatetime = DateTime.Now;
                                        }
                                    );
                                }
                                else
                                {
                                    SiteDataModel dd = new SiteDataModel();
                                    dd.SiteName = temp;
                                    dd.MaleTotal = allPatients.Where(x => x.SiteName == temp && x.Gender == 1).ToList().Count;
                                    dd.FemaleTotal = allPatients.Where(x => x.SiteName == temp && x.Gender == 2).ToList().Count;
                                    dd.ProcessedDatetime = DateTime.Now;
                                    siteDb.SiteList.Add(dd);
                                }
                            }
                            break;
                        }
                    }

                    // new separated db
                    if (!existDb)
                    {
                        SiteDbDataModel dbInfo = new SiteDbDataModel();
                        dbInfo.DbId = GlobalConst.DbId;
                        foreach (var site in siteList)
                        {
                            SiteDataModel dd = new SiteDataModel();
                            dd.SiteName = site == null ? GlobalConst.SiteName : site;
                            dd.MaleTotal = allPatients.Where(x => x.SiteName == site && x.Gender == 1).ToList().Count;
                            dd.FemaleTotal = allPatients.Where(x => x.SiteName == site && x.Gender == 2).ToList().Count;
                            dd.ProcessedDatetime = DateTime.Now;
                            dbInfo.SiteList.Add(dd);
                        }
                        data.DbList.Add(dbInfo);
                    }
                }
                else
                {
                    SiteDbDataModel dbInfo = new SiteDbDataModel();
                    dbInfo.DbId = GlobalConst.DbId;
                    foreach(var site in siteList)
                    {
                        SiteDataModel dd = new SiteDataModel();
                        dd.SiteName = site == null ? GlobalConst.SiteName : site;
                        dd.MaleTotal = allPatients.Where(x => x.SiteName == site && x.Gender == 1).ToList().Count;
                        dd.FemaleTotal = allPatients.Where(x => x.SiteName == site && x.Gender == 2).ToList().Count;
                        dd.ProcessedDatetime = DateTime.Now;
                        dbInfo.SiteList.Add(dd);
                    }
                    data.DbList.Add(dbInfo);
                }

                
                data.AppVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
                SetResponse setResponse = await client.SetAsync(SCHEMA + "/" + data.DeviceId, data);
                //SiteInformationModel result = setResponse.ResultAs<SiteInformationModel>();
            }*/
        }

        public bool IsInternetAvailable()
        {
            try
            {
                using (var ping = new Ping())
                {
                    var reply = ping.Send("firebase.google.com", 10000); // Ping Google
                    return reply.Status == IPStatus.Success;
                }
            }
            catch
            {
                return false; // Exception occurred (no internet or other issues)
            }
        }


    }
}
