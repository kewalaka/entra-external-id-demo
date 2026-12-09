using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Web.Http;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Portal.Controllers
{
    [RoutePrefix("api/signup")]
    public sealed class SignupController : ApiController
    {
        [HttpPost]
        [AllowAnonymous]
        [Route("domains")]
        public async Task<IHttpActionResult> Domains()
        {
            var body = await Request.Content.ReadAsStringAsync();
            var email = ReadEmail(body);
            var allowed = ConfigurationManager.AppSettings["AllowedEmailDomains"];
            var action = Allowed(allowed, email) ? "continueWithDefaultBehavior" : "showBlockPage";
            return Content(HttpStatusCode.OK, Response(action));
        }

        internal static bool Allowed(string configured, string email)
        {
            var allowed = DomainsOf(configured);
            if (allowed.Count == 0)
            {
                return true;
            }

            var domain = DomainOf(email);
            return domain != null && allowed.Contains(domain);
        }

        private static string ReadEmail(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return null;
            }

            JObject root;
            try
            {
                root = JObject.Parse(body);
            }
            catch (JsonReaderException)
            {
                return null;
            }

            var identities = root["data"]?["userSignUpInfo"]?["identities"] as JArray;
            if (identities == null)
            {
                return null;
            }

            foreach (var identity in identities)
            {
                if (string.Equals((string)identity["signInType"], "email", StringComparison.OrdinalIgnoreCase))
                {
                    return (string)identity["issuerAssignedId"];
                }
            }

            return null;
        }

        private static HashSet<string> DomainsOf(string configured)
        {
            if (string.IsNullOrWhiteSpace(configured))
            {
                return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }

            return new HashSet<string>(
                configured.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(DomainOf)
                    .Where(domain => domain != null),
                StringComparer.OrdinalIgnoreCase);
        }

        private static string DomainOf(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var text = value.Trim().TrimStart('@');
            var at = text.LastIndexOf('@');
            if (at >= 0)
            {
                text = text.Substring(at + 1);
            }

            text = text.Trim().TrimEnd('.').ToLowerInvariant();
            return text.Length == 0 || text.IndexOf('.') < 0 ? null : text;
        }

        private static JObject Response(string action)
        {
            var item = new JObject
            {
                ["@odata.type"] = "microsoft.graph.attributeCollectionStart." + action
            };
            if (action == "showBlockPage")
            {
                item["title"] = "This email domain is not accepted";
                item["message"] = "Use an email address from an approved domain.";
            }

            return new JObject
            {
                ["data"] = new JObject
                {
                    ["@odata.type"] = "microsoft.graph.onAttributeCollectionStartResponseData",
                    ["actions"] = new JArray(item)
                }
            };
        }
    }
}
