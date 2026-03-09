namespace Servicentre.ReceptionsPlus.App.LDAP {
    public class AuthOptions {
        public string UserRoleSID { get; set; } = string.Empty;
        public string UserRoleName { get; set; }
        public bool SkipAuthentication { get; set; }
    }
}
