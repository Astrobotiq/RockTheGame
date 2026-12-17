using System;
using System.Security.Cryptography;
using System.Text;

namespace New_Scripts.Dev.Clip
{
    /// <summary>obs-websocket v5 kimlik doğrulama hesabı (saf, test edilebilir).</summary>
    public static class ObsAuth
    {
        /// <summary>base64(sha256( base64(sha256(şifre + salt)) + challenge )).</summary>
        public static string Compute(string password, string salt, string challenge)
        {
            string secret = Base64Sha256(password + salt);
            return Base64Sha256(secret + challenge);
        }

        private static string Base64Sha256(string text)
        {
            using var sha = SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(text)));
        }
    }
}
