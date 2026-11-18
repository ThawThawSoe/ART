using OpenMRSLite.DAL;
using OpenMRSLite.Helpers;
using SQLite;
using System;
using System.Security.Cryptography;
using System.Text;

namespace OpenMRSLite.Models.Local
{
    [Table("Users")]
    public class UserModel
    {
        [PrimaryKey, AutoIncrement]
        public int? UserId { get; set; }
        public int Roles { get; set; } // 1 admin, 2 normal
        public string LoginName { get; set; }
        public string Password { get; set; }
        public string DisplayName { get; set; }       
        
        public bool IsActive { get; set; }


        #region creator and changed_by
        public int creator { get; set; }
        public DateTime date_created { get; set; }
        public int? changed_by { get; set; }
        public DateTime? date_changed { get; set; }

        #endregion

        public UserModel()
        {
            UserId = 1;
            LoginName = "user";
            DisplayName = "user";
            Roles = 1; //1 is admin
            Password = makeHash("user@123");
            Roles = 0;
            IsActive = true;

            date_created = DateTime.Now;
        }

        public static void createDefaultUser()
        {
            var newUser = new UserModel();
            var userCount = LocalDb.Instance.db.Table<UserModel>().Count();
            if (userCount == 0)
                LocalDb.Instance.db.InsertOrReplace(newUser);
        }

        #region User
        public static bool checkCurrentUser(string userName, string password)
        {
            var result = false;
            var user = LocalDb.Instance.db.Table<UserModel>().FirstOrDefault(x => x.LoginName == userName);
            if (user != null && user.Password == makeHash(password))
            {
                GlobalConst.currentUser = user;
                result = true;
            }               
            return result;
        }

        public static bool setUserPassword(string currentPassword, string newPassword)
        {
            if (GlobalConst.currentUser.Password == makeHash(currentPassword))
            {
                GlobalConst.currentUser.Password = makeHash(newPassword);
                LocalDb.Instance.db.InsertOrReplace(GlobalConst.currentUser);
                return true;
            }
            return false;                
        }

        private static string makeHash(string password)
        {
            var sha1Hash = SHA1.Create();
            return BitConverter.ToString(sha1Hash.ComputeHash(Encoding.UTF8.GetBytes(password))).Replace("-", String.Empty);
        }
        #endregion
    }
}
