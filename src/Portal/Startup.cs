using System;
using System.Configuration;
using System.Web.Http;
using Microsoft.Owin.Security.OAuth;
using Microsoft.Owin;
using Microsoft.Owin.Security;
using Microsoft.Owin.Security.Cookies;
using Microsoft.Owin.Security.DataHandler;
using Microsoft.Owin.Security.Google;
using Owin;
using Portal.Auth;

[assembly: OwinStartup(typeof(Portal.Startup))]

namespace Portal
{
    public sealed class Startup
    {
        public const string ExternalCookie = "ExternalCookie";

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
            if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            {
                return;
            }

            app.UseGoogleAuthentication(new GoogleOAuth2AuthenticationOptions
            {
                ClientId = clientId,
                ClientSecret = clientSecret,
                SignInAsAuthenticationType = ExternalCookie,
                CallbackPath = new PathString("/signin-google")
            });
        }
    }
}
