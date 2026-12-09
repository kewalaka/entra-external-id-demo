using System;
using System.Configuration;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Web.Http;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Owin.Security.OAuth;
using Microsoft.Owin;
using Microsoft.Owin.Security;
using Microsoft.Owin.Security.Cookies;
using Microsoft.Owin.Security.DataHandler;
using Microsoft.Owin.Security.DataProtection;
using Microsoft.Owin.Security.Google;
using Microsoft.Owin.Security.OpenIdConnect;
using Owin;
using Portal.Auth;

[assembly: OwinStartup(typeof(Portal.Startup))]

namespace Portal
{
    public sealed class Startup
    {
        public const string ExternalCookie = "ExternalCookie";
        public const string MicrosoftProvider = "Microsoft";
        public const string ExternalIdProvider = "ExternalId";

        public void Configuration(IAppBuilder app)
        {
            // One protector shared by the issuer and the bearer middleware.
            // Add an External ID OIDC middleware beside UseGoogle in ConfigureIdentityProviders.
            AccessTokens.Format = new TicketDataFormat(
                app.CreateDataProtector("Portal", "Access_Token", "v1"));

            app.SetDefaultSignInAsAuthenticationType(ExternalCookie);
            app.UseCookieAuthentication(new CookieAuthenticationOptions
            {
                AuthenticationType = ExternalCookie,
                AuthenticationMode = AuthenticationMode.Passive,
                CookieName = ".Portal.External",
                CookieHttpOnly = true,
                ExpireTimeSpan = TimeSpan.FromMinutes(10)
            });

            ConfigureIdentityProviders(app);

            app.UseOAuthBearerAuthentication(new OAuthBearerAuthenticationOptions
            {
                AccessTokenFormat = AccessTokens.Format,
                AuthenticationMode = AuthenticationMode.Active
            });

            var config = new HttpConfiguration();
            config.SuppressDefaultHostAuthentication();
            config.Filters.Add(new HostAuthenticationFilter(OAuthDefaults.AuthenticationType));
            config.MapHttpAttributeRoutes();
            config.Filters.Add(new AuthorizeAttribute());
            app.UseWebApi(config);
        }

        private static void ConfigureIdentityProviders(IAppBuilder app)
        {
            var clientId = ConfigurationManager.AppSettings["GoogleClientId"];
            var clientSecret = ConfigurationManager.AppSettings["GoogleClientSecret"];
            if (!string.IsNullOrWhiteSpace(clientId) && !string.IsNullOrWhiteSpace(clientSecret))
            {
                app.UseGoogleAuthentication(new GoogleOAuth2AuthenticationOptions
                {
                    ClientId = clientId,
                    ClientSecret = clientSecret,
                    SignInAsAuthenticationType = ExternalCookie,
                    CallbackPath = new PathString("/signin-google")
                });
            }

            var microsoftId = ConfigurationManager.AppSettings["MicrosoftClientId"];
            var microsoftSecret = ConfigurationManager.AppSettings["MicrosoftClientSecret"];
            if (!string.IsNullOrWhiteSpace(microsoftId) && !string.IsNullOrWhiteSpace(microsoftSecret))
            {
                app.UseOpenIdConnectAuthentication(new OpenIdConnectAuthenticationOptions
                {
                    AuthenticationType = MicrosoftProvider,
                    ClientId = microsoftId,
                    ClientSecret = microsoftSecret,
                    Authority = "https://login.microsoftonline.com/common/v2.0",
                    CallbackPath = new PathString("/signin-microsoft"),
                    ResponseType = OpenIdConnectResponseType.Code,
                    RedeemCode = true,
                    UsePkce = true,
                    Scope = "openid profile email User.Read",
                    SignInAsAuthenticationType = ExternalCookie,
                    TokenValidationParameters = new TokenValidationParameters
                    {
                        NameClaimType = "name",
                        ValidateIssuer = true,
                        IssuerValidator = ValidateMicrosoftIssuer
                    },
                    Notifications = new OpenIdConnectAuthenticationNotifications
                    {
                        RedirectToIdentityProvider = notification =>
                        {
                            notification.ProtocolMessage.RedirectUri = PublicBase(notification.Request) + "/signin-microsoft";
                            return Task.CompletedTask;
                        },
                        AuthorizationCodeReceived = notification =>
                        {
                            notification.TokenEndpointRequest.RedirectUri = PublicBase(notification.Request) + "/signin-microsoft";
                            return Task.CompletedTask;
                        },
                        SecurityTokenValidated = notification =>
                        {
                            var source = notification.AuthenticationTicket.Identity;
                            var subject = First(source, "oid", "http://schemas.microsoft.com/identity/claims/objectidentifier", "sub", ClaimTypes.NameIdentifier);
                            if (string.IsNullOrEmpty(subject))
                            {
                                notification.HandleResponse();
                                notification.Response.Redirect("/#/signin?error=missing-subject");
                                return Task.CompletedTask;
                            }

                            var email = First(source, "email", "preferred_username", ClaimTypes.Email);
                            var name = First(source, "name", ClaimTypes.Name) ?? email ?? subject;
                            var identity = new ClaimsIdentity(source.AuthenticationType);
                            identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, subject));
                            identity.AddClaim(new Claim(ClaimTypes.Name, name));
                            if (!string.IsNullOrEmpty(email))
                            {
                                identity.AddClaim(new Claim(ClaimTypes.Email, email));
                            }

                            notification.AuthenticationTicket = new AuthenticationTicket(
                                identity,
                                notification.AuthenticationTicket.Properties);
                            return Task.CompletedTask;
                        }
                    }
                });
            }

            var externalId = ConfigurationManager.AppSettings["ExternalIdClientId"];
            var externalSecret = ConfigurationManager.AppSettings["ExternalIdClientSecret"];
            var externalAuthority = ConfigurationManager.AppSettings["ExternalIdAuthority"];
            if (string.IsNullOrWhiteSpace(externalId)
                || string.IsNullOrWhiteSpace(externalSecret)
                || string.IsNullOrWhiteSpace(externalAuthority))
            {
                return;
            }

            var userFlow = ConfigurationManager.AppSettings["ExternalIdUserFlow"];
            app.UseOpenIdConnectAuthentication(new OpenIdConnectAuthenticationOptions
            {
                AuthenticationType = ExternalIdProvider,
                ClientId = externalId,
                ClientSecret = externalSecret,
                Authority = externalAuthority.TrimEnd('/'),
                CallbackPath = new PathString("/signin-externalid"),
                ResponseType = OpenIdConnectResponseType.Code,
                RedeemCode = true,
                UsePkce = true,
                Scope = "openid profile email",
                SignInAsAuthenticationType = ExternalCookie,
                TokenValidationParameters = new TokenValidationParameters
                {
                    NameClaimType = "name",
                    ValidateIssuer = true
                },
                Notifications = new OpenIdConnectAuthenticationNotifications
                {
                    RedirectToIdentityProvider = notification =>
                    {
                        notification.ProtocolMessage.RedirectUri = PublicBase(notification.Request) + "/signin-externalid";
                        if (!string.IsNullOrWhiteSpace(userFlow))
                        {
                            notification.ProtocolMessage.SetParameter("p", userFlow);
                        }

                        return Task.CompletedTask;
                    },
                    AuthorizationCodeReceived = notification =>
                    {
                        notification.TokenEndpointRequest.RedirectUri = PublicBase(notification.Request) + "/signin-externalid";
                        return Task.CompletedTask;
                    },
                    SecurityTokenValidated = notification =>
                    {
                        var source = notification.AuthenticationTicket.Identity;
                        var oid = First(source, "oid", "http://schemas.microsoft.com/identity/claims/objectidentifier");
                        if (string.IsNullOrEmpty(oid))
                        {
                            notification.HandleResponse();
                            notification.Response.Redirect("/#/signin?error=missing-oid");
                            return Task.CompletedTask;
                        }

                        var email = First(source, "email", "preferred_username", ClaimTypes.Email);
                        var name = First(source, "name", ClaimTypes.Name, ClaimTypes.GivenName) ?? email ?? oid;
                        var identity = new ClaimsIdentity(source.AuthenticationType);
                        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, oid));
                        identity.AddClaim(new Claim(ClaimTypes.Name, name));
                        if (!string.IsNullOrEmpty(email))
                        {
                            identity.AddClaim(new Claim(ClaimTypes.Email, email));
                        }

                        notification.AuthenticationTicket = new AuthenticationTicket(
                            identity,
                            notification.AuthenticationTicket.Properties);
                        return Task.CompletedTask;
                    }
                }
            });
        }

        private static string ValidateMicrosoftIssuer(string issuer, SecurityToken token, TokenValidationParameters parameters)
        {
            if (issuer != null
                && issuer.StartsWith("https://login.microsoftonline.com/", StringComparison.OrdinalIgnoreCase)
                && issuer.EndsWith("/v2.0", StringComparison.OrdinalIgnoreCase))
            {
                return issuer;
            }

            throw new SecurityTokenInvalidIssuerException("The Microsoft issuer is not login.microsoftonline.com.");
        }

        private static string PublicBase(IOwinRequest request)
        {
            var configured = ConfigurationManager.AppSettings["PublicBaseUrl"];
            if (!string.IsNullOrWhiteSpace(configured))
            {
                return configured.TrimEnd('/');
            }

            return request.Scheme + "://" + request.Host;
        }

        private static string First(ClaimsIdentity identity, params string[] types)
        {
            return types
                .Select(type => identity.FindFirst(type)?.Value)
                .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
        }
    }
}
