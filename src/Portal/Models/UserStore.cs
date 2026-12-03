using System;
using System.Collections.Concurrent;

namespace Portal.Models
{
    public static class UserStore
    {
        private static readonly ConcurrentDictionary<string, UserRecord> Users =
            new ConcurrentDictionary<string, UserRecord>(StringComparer.Ordinal);

        public static UserRecord FindOrCreate(string provider, string providerKey, string name, string email)
        {
            var key = provider + "\n" + providerKey;
            return Users.GetOrAdd(key, _ => new UserRecord
            {
                UserId = Guid.NewGuid().ToString("N"),
                Provider = provider,
                ProviderKey = providerKey,
                Name = name,
                Email = email
            });
        }

        public static UserRecord FindById(string userId)
        {
            foreach (var user in Users.Values)
            {
                if (string.Equals(user.UserId, userId, StringComparison.Ordinal))
                {
                    return user;
                }
            }

            return null;
        }
    }
}
