using System;
using System.Security.Cryptography;
using System.Text;

namespace OpenMRSLite.Helpers.Sync
{
    /// <summary>
    /// Encrypts a stored secret with the Windows data protection API, scoped to
    /// the current Windows account. Ported from HubSync.Core's ProtectedSecret;
    /// on .NET Framework the API is in System.Security, so no package is needed.
    ///
    /// The ciphertext is useless anywhere except under the same Windows account
    /// on the same machine, so a settings file copied to a USB stick or mailed
    /// carries nothing usable. It still decrypts after a reboot without
    /// prompting, so a scheduled sync can run unattended.
    ///
    /// Not protection against someone already signed in as that account - they
    /// can decrypt it as easily as the application can.
    /// </summary>
    public static class ProtectedSecret
    {
        // Ties the ciphertext to this application, so a blob lifted from another
        // program's settings cannot be decrypted by this one and vice versa.
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("OpenMRSLite.HubSync.v1");

        private const string Prefix = "dpapi:";

        public static string Protect(string plaintext)
        {
            if (string.IsNullOrEmpty(plaintext)) return "";
            var cipher = ProtectedData.Protect(
                Encoding.UTF8.GetBytes(plaintext), Entropy, DataProtectionScope.CurrentUser);
            return Prefix + Convert.ToBase64String(cipher);
        }

        public static bool IsProtected(string value)
        {
            return !string.IsNullOrEmpty(value) && value.StartsWith(Prefix, StringComparison.Ordinal);
        }

        /// <summary>
        /// Empty when the value cannot be decrypted - the file came from another
        /// machine or account - rather than throwing, so the window still opens
        /// and the secret can be entered again. A value without the marker is
        /// refused too: a secret in the clear is not accepted from this file.
        /// </summary>
        public static string Unprotect(string stored)
        {
            if (!IsProtected(stored)) return "";
            try
            {
                var cipher = Convert.FromBase64String(stored.Substring(Prefix.Length));
                return Encoding.UTF8.GetString(
                    ProtectedData.Unprotect(cipher, Entropy, DataProtectionScope.CurrentUser));
            }
            catch (Exception)
            {
                return "";
            }
        }
    }
}
