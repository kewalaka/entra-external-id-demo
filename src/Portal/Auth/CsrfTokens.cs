using System;
using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace Portal.Auth
{
    public static class CsrfTokens
    {
        private static readonly ConcurrentDictionary<string, string> ByUser =
            new ConcurrentDictionary<string, string>(StringComparer.Ordinal);

        public static string Issue(string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return null;
            }

            var token = NewToken();
            ByUser[userId] = token;
            return token;
        }

        public static bool Validate(string userId, string token)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
            {
                return false;
            }

            string expected;
            if (!ByUser.TryGetValue(userId, out expected))
            {
                return false;
            }

            return FixedTimeEquals(expected, token);
        }

        public static void Clear(string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return;
            }

            string removed;
            ByUser.TryRemove(userId, out removed);
        }

        private static bool FixedTimeEquals(string a, string b)
        {
            if (a == null || b == null || a.Length != b.Length)
            {
                return false;
            }

            var mismatch = 0;
            for (var i = 0; i < a.Length; i++)
            {
                mismatch |= a[i] ^ b[i];
            }

            return mismatch == 0;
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