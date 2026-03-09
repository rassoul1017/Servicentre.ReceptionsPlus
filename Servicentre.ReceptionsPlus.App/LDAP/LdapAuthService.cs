using System.DirectoryServices;
using System.DirectoryServices.Protocols;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using Microsoft.Extensions.Options;

namespace Servicentre.ReceptionsPlus.App.LDAP {
    public class LdapAuthService {
        private readonly LdapOptions _ldapOptions;

        public LdapAuthService(IOptions<LdapOptions> ldapOptions) {
            _ldapOptions = ldapOptions.Value;
        }

        /// <summary>
        /// Validate the user credentials & fetch its group SIDs.
        /// </summary>
        /// <remarks>
        /// This method can't bypass the SSL certificate validation of the directory.
        /// So if using SSL, make sure the SSL is recognized as valid by the application host.
        /// </remarks>
        /// <returns>Get the user's group SIDs.</returns>
        public async Task<List<string>> ValidateUserExAsync(string username, string password) {
            try {
                var groupNames = new List<string>();
                var de = new DirectoryEntry(path: _ldapOptions.Path, username, password,
                    _ldapOptions.UseSSL ? 
                        AuthenticationTypes.SecureSocketsLayer | AuthenticationTypes.Secure:
                        AuthenticationTypes.Secure
                );
                var ds = new DirectorySearcher(de);
                ds.Filter = string.Format(_ldapOptions.UserFilter, username);
                var sr = ds.FindOne();
                if (sr is null)
                    throw new LdapAuthException("Le nom d'utilisateur est invalide.");
                var user = sr.GetDirectoryEntry();
                user.RefreshCache(["tokenGroups"]);
                for (int i = 0; i < user.Properties["tokenGroups"].Count; i++) {
                    var sid = new SecurityIdentifier((byte[])user.Properties["tokenGroups"][i], 0);
                    groupNames.Add(sid.ToString()); // Directly adding SID as string.
                }
                return groupNames;
            }
            catch (COMException ex) when (ex.ErrorCode == unchecked((int)0x8007203A)) {
                throw new LdapAuthException("Le serveur d'authentification est hors-ligne.");
            }
        }

        /// <summary>
        /// Validate the user credentials & fetch its group names.
        /// </summary>
        /// <returns>Get the user's group names.</returns>
        public async Task<List<string>> ValidateUserAsync(string username, string password) {
            var domainName = _ldapOptions.DomainName;
            var rootDN = _ldapOptions.RootDN;
            var autoRootDiscovery = _ldapOptions.AutoRootDiscovery;
            var attributes = new string[] {
                "dn", 
                "uid", 
                "cn",
                "memberof"
            };
            var serverName = _ldapOptions.DomainName; // "sajb-dru-ad01.ad.sajb.ca"
            var port = _ldapOptions.UseSSL ? 636 : 389;
            var credentials = new NetworkCredential(username, password, domainName);
            var ldapidentifier = new LdapDirectoryIdentifier(serverName, port, false, false);
            var ldapConn = new LdapConnection(ldapidentifier, credentials);
            if (_ldapOptions.UseSSL) {
                // ldapConn.AuthType = AuthType.Negotiate;
                ldapConn.SessionOptions.ProtocolVersion = 3;
                ldapConn.SessionOptions.SecureSocketLayer = true;
                if (_ldapOptions.SkipCertificateValidation) {
                    ldapConn.SessionOptions.VerifyServerCertificate += delegate { return true; };
                }
                
            }
            ldapConn.Bind();
            if (autoRootDiscovery) {
                var getRootRequest = new SearchRequest(string.Empty, "objectClass=*", System.DirectoryServices.Protocols.SearchScope.Base, "rootDomainNamingContext");
                var rootResponse = (SearchResponse)ldapConn.SendRequest(getRootRequest);
                rootDN = rootResponse.Entries[0].Attributes["rootDomainNamingContext"][0].ToString();
            }
            var ldapFilter = string.Format(_ldapOptions.UserFilter, username); // $"(&(objectCategory=person)(objectClass=user)(&(sAMAccountName={username})))";
            var request = new SearchRequest(rootDN, ldapFilter, System.DirectoryServices.Protocols.SearchScope.Subtree, attributes);
            request.SizeLimit = 1;
            // This is absolutely crucial in getting the request speed we need (milliseconds), as
            // setting the DomainScope will suppress any referal creation from happening during the search
            var SearchControl = new SearchOptionsControl(System.DirectoryServices.Protocols.SearchOption.DomainScope);
            request.Controls.Add(SearchControl);
            var response = (SearchResponse)ldapConn.SendRequest(request);
            if (response.Entries.Count != 1) throw new LdapAuthException("Response doesn't contain any entry.");
            var entry = response.Entries[0];
            var groupNames = new List<string>();
            foreach (DirectoryAttribute attr in entry.Attributes.Values) {
                var attrName = attr.Name;
                if (attrName.ToLower() == "memberof") {
                    foreach (var attrValue in attr) {
                        var groupDnName = Encoding.ASCII.GetString((byte[])attrValue);
                        var dn = new CPI.DirectoryServices.DN(groupDnName);
                        var groupName = dn.RDNs.FirstOrDefault().Components.FirstOrDefault(x => x.ComponentType == "CN").ComponentValue;
                        groupNames.Add(groupName);
                    }
                }
            }
            return groupNames;
        }
    }

    public class LdapAuthException : Exception {
        public LdapAuthException(string message) : base(message) { }
    }
}
