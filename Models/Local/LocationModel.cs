using OpenMRSLite.DAL;
using OpenMRSLite.Helpers;
using OpenMRSLite.Models.OpenMRS;
using SQLite;
using System;
using System.Collections.Generic;

namespace OpenMRSLite.Models.Local
{
    [Table("location")]
    public class LocationModel
    {
        [PrimaryKey, AutoIncrement]
        [Column("location_id")]
        public int? SiteId { get; set; }
        
        [Unique]
        [Column("location_code")]
        public string SiteCode { get; set; } = string.Empty;

        [Column("name")]
        public string Name { get; set; } = string.Empty; // assume service delivery point        

        public string SSRName { get; set; } = string.Empty;

        [Column("description")]
        public string Description { get; set; } = string.Empty;

        [Column("address")]
        public string Address { get; set; } = string.Empty;

        [Column("city")]
        public string City { get; set; } = string.Empty;


        [Column("state")]
        public string State { get; set; } = string.Empty;

        [Column("township")]
        public string Township { get; set; } = string.Empty;

        [Column("postal_code")]
        public string PostalCode { get; set; } = string.Empty;

        [Column("country")]
        public string Country { get; set; } = string.Empty;

        


        [Column("retired")]
        public Boolean Retired { get; set; } = false;

        #region creator and changed_by
        public int creator { get; set; }
        public DateTime date_created { get; set; }
        public int? changed_by { get; set; }
        public DateTime? date_changed { get; set; }

        #endregion



        public LocationModel() { }

        public static List<LocationModel> getSites()
        {
            var db = LocalDb.Instance.db;
            return db.Table<LocationModel>().OrderBy(x => x.Name).ToList();
        }

        public static void saveSite(LocationModel site)
        {
            Console.WriteLine("this is sitemode data");
            var db = LocalDb.Instance.db;
            db.RunInTransaction(() =>
            {
                db.InsertOrReplace(site);
            });
        }
        public static void saveSites(List<LocationModel> sites)
        {
            var db = LocalDb.Instance.db;
            db.RunInTransaction(() =>
            {
                foreach (var site in sites)
                    db.InsertOrReplace(site);
            });
        }

        public static void deleteSites(List<LocationModel> sites)
        {
            var db = LocalDb.Instance.db;
            db.RunInTransaction(() =>
            {
                foreach (var site in sites)
                    db.Delete(site);
            });
        }
    }
}
