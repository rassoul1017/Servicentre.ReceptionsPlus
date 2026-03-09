using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using Servicentre.ReceptionsPlus.App.LDAP;


namespace Servicentre.ReceptionsPlus.App.Pages {
    [AllowAnonymous]
    public class LoginModel : PageModel {
        public string SuccessMessage { get; set; }
        public string RedirectUrl { get; set; }
        public string ErrorMessage { get; set; }
        private LdapAuthService _ldapAuthService { get; init; }
        private AuthOptions _authOptions;
        private readonly ILogger<LoginModel> _logger;

        [BindProperty] public string Username { get; set; }
        [BindProperty] public string Password { get; set; }
        
        public LoginModel(
            LdapAuthService ldapAuthService, 
            IOptions<AuthOptions> authOptions,
            ILogger<LoginModel> logger
            ) {
            _ldapAuthService = ldapAuthService;
            _authOptions = authOptions.Value;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> OnPostAsync(string returnUrl = null) {
            try {
                if (!_authOptions.SkipAuthentication) {
                    var groupNames = await _ldapAuthService.ValidateUserAsync(Username, Password);
                    if (!groupNames.Contains(_authOptions.UserRoleName)) {
                        throw new Exception($"L'utilisateur spécifié ({Username}) ne possède pas le groupe de sécurité nécessaire pour accéder à l'application Réception.");
                    }
                }
                var claims = new List<Claim> {
                    new Claim(ClaimTypes.Name, Username),
                    new Claim(ClaimTypes.Role, "User")
                };
                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var claimsPrincipal = new ClaimsPrincipal(claimsIdentity);
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, claimsPrincipal);
                SuccessMessage = "Connexion réussi.";
                RedirectUrl = returnUrl ?? "/";
                return Page();
            }
            catch (Exception ex) {
                ErrorMessage = ex.Message;
                _logger.LogError(ex, "Error login");
                return Page();
            }
        }
    }
}