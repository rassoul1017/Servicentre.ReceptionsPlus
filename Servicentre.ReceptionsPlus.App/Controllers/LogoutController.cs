using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace Servicentre.ReceptionsPlus.App.Controllers {
    [Route("[controller]")]
    [ApiController]
    public class LogoutController : ControllerBase {
        [HttpGet()]
        public async Task<IActionResult> Logout() {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return LocalRedirect("/");
        }
    }
}
