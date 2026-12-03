using System;
using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace Portal.Auth
{
    public sealed class RefreshSession
    {
        public string Token { get; set; }
        public string UserId { get; set; }
        public DateTimeOffset ExpiresUtc { get; set; }
    }

    public static class RefreshTokenStore
    {
        private static readonly ConcurrentDictionary<string, RefreshSession> Sessions =
            new ConcurrentDictionary<string, RefreshSession>(StringComparer.Ordinal);

        public static RefreshSession Issue(string userId, TimeSpan lifetime)
        {
            var session = new RefreshSession
            {
                Token = NewToken(),
                UserId = userId,
                ExpiresUtc = DateTimeOffset.UtcNow.Add(lifetime)
            };
            Sessions[session.Token] = session;
            return session;
        }

        public static RefreshSession Take(string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                return null;
            }

            RefreshSession session;
            if (!Sessions.TryRemove(token, out session))
            {
                return null;
            }

            if (session.ExpiresUtc <= DateTimeOffset.UtcNow)
            {
                return null;
            }

            return session;
        }

        public static void RevokeUser(string userId)
        {
            foreach (var pair in Sessions)
            {
                if (string.Equals(pair.Value.UserId, userId, StringComparison.Ordinal))
                {
                    RefreshSession removed;
                    Sessions.TryRemove(pair.Key, out removed);
                }
            }
        }

        private static string NewToken()
        {
            var bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }

            return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
    }
}
