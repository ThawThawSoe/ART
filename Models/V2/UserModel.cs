using SQLite;

namespace OpenMRSLite.Models.V2
{
    [Table("Users")]
    public class UserModel : BaseModel
    {
        [PrimaryKey]
        public int UserID { get; set; }

        public string LoginName { get; set; }
        public string Password { get; set; }
        public string DisplayName { get; set; }
        public string OTP { get; set; }
        public string Roles { get; set; }
        public bool IsActive { get; set; }
    }
}
