
namespace Servicentre.ReceptionsPlus.App.LDAP {
    public class LdapOptions {
        public string Path { get; set; }
        public string DomainName { get; set; }
        public string UserFilter { get; set; }
        public bool UseSSL { get; set; }
        public bool SkipCertificateValidation { get; set; }
        public string RootDN { get; set; }
        public bool AutoRootDiscovery { get; set; }
    }
}
