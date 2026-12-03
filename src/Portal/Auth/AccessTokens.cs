using System;
using System.Security.Claims;
using Microsoft.Owin.Security;
using Microsoft.Owin.Security.DataHandler;
using Microsoft.Owin.Security.OAuth;

namespace Portal.Auth
{
    public static class AccessTokens
    {
        public static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

        public static TicketDataFormat Format { get; set; }

        public static string Protect(UserTicket user)
        {
            if (Format == null)
            {
                throw new InvalidOperationException("Access token format has not been configured.");
            }

            var identity = new ClaimsIdentity(OAuthDefaults.AuthenticationType);
            identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, user.UserId));
            identity.AddClaim(new Claim(ClaimTypes.Name, user.Name ?? string.Empty));
            if (!string.IsNullOrEmpty(user.Email))
            {
                identity.AddClaim(new Claim(ClaimTypes.Email, user.Email));
            }

            identity.AddClaim(new Claim("provider", user.Provider ?? string.Empty));
            identity.AddClaim(new Claim("provider_key", user.ProviderKey ?? string.Empty));

            var properties = new AuthenticationProperties
            {
                IssuedUtc = DateTimeOffset.UtcNow,
                ExpiresUtc = DateTimeOffset.UtcNow.Add(Lifetime)
            };

            return Format.Protect(new AuthenticationTicket(identity, properties));
        }

        public sealed class UserTicket
        {
            public string UserId { get; set; }
            public string Name { get; set; }
            public string Email { get; set; }
            public string Provider { get; set; }
            public string ProviderKey { get; set; }
        }
    }
}
