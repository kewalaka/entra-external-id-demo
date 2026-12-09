using System;
using System.Configuration;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Web.Http;
using Microsoft.Owin.Security;
using Portal.Auth;
using Portal.Models;

namespace Portal.Controllers
{
    [RoutePrefix("api/Account")]
    public sealed class AccountController : ApiController
    {
        [HttpGet]
        [AllowAnonymous]
        [Route("Providers")]
        public IHttpActionResult Providers()
        {
            return Ok(new[]
            {
                new
                {
                    Name = Startup.MicrosoftProvider,
                    DisplayName = "Microsoft",
                    Enabled = MicrosoftConfigured()
                },
                new
                {
                    Name = "Google",
                    DisplayName = "Google",
                    Enabled = GoogleConfigured()
                }
            });
        }

        [HttpGet]
        [AllowAnonymous]
        [OverrideAuthentication]
        [HostAuthentication(Startup.ExternalCookie)]
        [Route("Login")]
        public IHttpActionResult Login(string provider, string response_type, string client_id, string redirect_uri)
        {
            var known = FindProvider(provider);
            if (known == null)
            {
                return BadRequest("Unknown provider.");
            }

            if (!string.Equals(response_type, "session", StringComparison.Ordinal)
                || !string.Equals(client_id, "self", StringComparison.Ordinal))
            {
                return BadRequest("Unsupported client.");
            }

            if (!IsAllowedRedirect(redirect_uri))
            {
                return BadRequest("Redirect URI is not allowed.");
            }

            if (!known.Enabled)
            {
                return Content(HttpStatusCode.ServiceUnavailable, new
                {
                    Message = known.Name + " client id and secret are not configured."
                });
            }

            var identity = User.Identity as ClaimsIdentity;
            if (identity == null || !identity.IsAuthenticated)
            {
                var context = Request.GetOwinContext();
                context.Authentication.Challenge(
                    new AuthenticationProperties { RedirectUri = Request.RequestUri.PathAndQuery },
                    known.AuthenticationType);
                return Unauthorized();
            }

            var providerKey = identity.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(providerKey))
            {
                return Content(HttpStatusCode.BadGateway, new { Message = known.Name + " did not return a subject." });
            }

            var name = FirstValue(identity, ClaimTypes.Name, "name") ?? providerKey;
            var email = FirstValue(identity, ClaimTypes.Email, "email");
            var user = UserStore.FindOrCreate(known.Name, providerKey, name, email);

            var auth = Request.GetOwinContext().Authentication;
            RefreshTokenStore.Issue(user.UserId, Startup.ApplicationSessionLifetime);
            var application = new ClaimsIdentity(Startup.ApplicationCookie);
            application.AddClaim(new Claim(ClaimTypes.NameIdentifier, user.UserId));
            auth.SignIn(
                new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.Add(Startup.ApplicationSessionLifetime)
                },
                application);
            auth.SignOut(Startup.ExternalCookie);

            var home = BuildHomeRedirect(redirect_uri);
            var response = Request.CreateResponse(HttpStatusCode.Redirect);
            response.Headers.Location = home;
            response.Headers.CacheControl = new System.Net.Http.Headers.CacheControlHeaderValue
            {
                NoStore = true
            };
            return ResponseMessage(response);
        }

        [HttpPost]
        [AllowAnonymous]
        [Route("Refresh")]
        public IHttpActionResult Refresh()
        {
            return Content(HttpStatusCode.Gone, new
            {
                Message = "Session cookies replaced token refresh. Sign in again."
            });
        }

        [HttpPost]
        [Route("Logout")]
        public IHttpActionResult Logout()
        {
            var userId = CurrentUserId();
            var header = Request.Headers.Contains("X-Portal-Csrf")
                ? Request.Headers.GetValues("X-Portal-Csrf").FirstOrDefault()
                : null;
            if (!CsrfTokens.Validate(userId, header))
            {
                return Content(HttpStatusCode.Forbidden, new { Message = "CSRF validation failed." });
            }

            if (!string.IsNullOrEmpty(userId))
            {
                RefreshTokenStore.RevokeUser(userId);
                CsrfTokens.Clear(userId);
            }

            Request.GetOwinContext().Authentication.SignOut(Startup.ApplicationCookie);
            return Ok(new { Message = (string)null });
        }

        [HttpGet]
        [Route("UserInfo")]
        public IHttpActionResult UserInfo()
        {
            var user = UserStore.FindById(CurrentUserId());
            if (user == null)
            {
                return Content(HttpStatusCode.Unauthorized, new { Message = "Session user was not found." });
            }

            return Ok(new
            {
                user.UserId,
                user.Name,
                user.Email,
                user.Provider,
                Subject = user.ProviderKey,
                csrf = CsrfTokens.Issue(user.UserId)
            });
        }

        private string CurrentUserId()
        {
            var identity = User.Identity as ClaimsIdentity;
            return identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        }

        private static string FirstValue(ClaimsIdentity identity, params string[] types)
        {
            foreach (var type in types)
            {
                var value = identity.FindFirst(type)?.Value;
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }

            return null;
        }

        private static bool GoogleConfigured()
        {
            return HasSettings("GoogleClientId", "GoogleClientSecret");
        }

        private static bool MicrosoftConfigured()
        {
            return HasSettings("MicrosoftClientId", "MicrosoftClientSecret");
        }

        private static bool HasSettings(params string[] keys)
        {
            return keys.All(key => !string.IsNullOrWhiteSpace(ConfigurationManager.AppSettings[key]));
        }

        private static ProviderChoice FindProvider(string provider)
        {
            if (string.Equals(provider, "Google", StringComparison.OrdinalIgnoreCase))
            {
                return new ProviderChoice("Google", "Google", GoogleConfigured());
            }

            if (string.Equals(provider, Startup.MicrosoftProvider, StringComparison.OrdinalIgnoreCase))
            {
                return new ProviderChoice(Startup.MicrosoftProvider, Startup.MicrosoftProvider, MicrosoftConfigured());
            }

            return null;
        }

        private static Uri BuildHomeRedirect(string redirectUri)
        {
            if (!Uri.TryCreate(redirectUri, UriKind.Absolute, out var uri))
            {
                throw new InvalidOperationException("Redirect URI is not absolute.");
            }

            var builder = new UriBuilder(uri) { Fragment = "/home" };
            return builder.Uri;
        }

        private sealed class ProviderChoice
        {
            public ProviderChoice(string name, string authenticationType, bool enabled)
            {
                Name = name;
                AuthenticationType = authenticationType;
                Enabled = enabled;
            }

            public string Name { get; }
            public string AuthenticationType { get; }
            public bool Enabled { get; }
        }

        private static bool IsAllowedRedirect(string redirectUri)
        {
            if (string.IsNullOrWhiteSpace(redirectUri) || !Uri.TryCreate(redirectUri, UriKind.Absolute, out var uri))
            {
                return false;
            }

            if (!string.Equals(uri.PathAndQuery, "/", StringComparison.Ordinal) || !string.IsNullOrEmpty(uri.Fragment))
            {
                return false;
            }

            var allowed = ConfigurationManager.AppSettings["AllowedRedirectOrigins"] ?? string.Empty;
            return allowed
                .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(value => value.Trim().TrimEnd('/'))
                .Any(origin => string.Equals(origin, uri.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase));
        }
    }
}