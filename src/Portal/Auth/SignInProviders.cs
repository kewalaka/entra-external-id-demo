using System;
using System.Configuration;
using System.Linq;

namespace Portal.Auth
{
    public sealed class SignInProvider
    {
        public SignInProvider(string name, string displayName, string authenticationType, Func<bool> isConfigured)
        {
            Name = name;
            DisplayName = displayName;
            AuthenticationType = authenticationType;
            IsConfigured = isConfigured;
        }

        public string Name { get; private set; }
        public string DisplayName { get; private set; }
        public string AuthenticationType { get; private set; }
        public Func<bool> IsConfigured { get; private set; }
    }

    public static class SignInProviders
    {
        public const string Google = "Google";
        public const string ExternalId = "ExternalId";

        private static readonly SignInProvider[] All =
        {
            new SignInProvider(ExternalId, "Email", ExternalId, ExternalIdConfigured),
            new SignInProvider(Google, "Google", Google, GoogleConfigured)
        };

        public static SignInProvider[] List()
        {
            return All;
        }

        public static SignInProvider Find(string name)
        {
            return All.FirstOrDefault(provider =>
                string.Equals(provider.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        public static bool GoogleConfigured()
        {
            return Has("GoogleClientId") && Has("GoogleClientSecret");
        }

        public static bool ExternalIdConfigured()
        {
            return Has("ExternalIdClientId")
                && Has("ExternalIdClientSecret")
                && Has("ExternalIdAuthority");
        }

        private static bool Has(string key)
        {
            return !string.IsNullOrWhiteSpace(ConfigurationManager.AppSettings[key]);
        }
    }
}
