using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Crypto;

namespace OpenMRSLite.Helpers
{
    public class EncryptionHelper
    {
        // Matching the Java static key
        private static readonly string key = "Q0hBSU9wZW5NUlMrTElNUw==";
        private static readonly byte[] key_Array = Convert.FromBase64String(key);
        public static readonly string qr_pass = "Q0hBSU9wZW5NUlM=";

        // Fixed IV to match Java: { 1, 2, 3, 4, 5, 6, 6, 5, 4, 3, 2, 1, 7, 7, 7, 7 }
        private static readonly byte[] iv = { 1, 2, 3, 4, 5, 6, 6, 5, 4, 3, 2, 1, 7, 7, 7, 7 };

        public static string EncryptData(string input)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = key_Array;
                aes.IV = iv;

                // Equivalent to AES/CBC/PKCS5Padding in Java
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

                byte[] inputBytes = Encoding.UTF8.GetBytes(input);

                byte[] encryptedBytes = encryptor.TransformFinalBlock(
                    inputBytes,
                    0,
                    inputBytes.Length
                );

                return Convert.ToBase64String(encryptedBytes);
            }
        }

        public static string EncryptData(string input, string password)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = key_Array;
                aes.IV = iv;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7; // PKCS7 is the .NET equivalent of PKCS5 //  cipher in java

                ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

                using (MemoryStream ms = new MemoryStream())
                {
                    using (CryptoStream cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    {
                        byte[] plainBytes = Encoding.UTF8.GetBytes(input);
                        cs.Write(plainBytes, 0, plainBytes.Length);
                    }
                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }

        public static RSA LoadPublicKey(string fileName)
        {
            byte[] keyBytes = File.ReadAllBytes(fileName);
            // BouncyCastle automatically detects X509 / SubjectPublicKeyInfo
            AsymmetricKeyParameter pubKey = PublicKeyFactory.CreateKey(keyBytes);

            return DotNetUtilities.ToRSA((Org.BouncyCastle.Crypto.Parameters.RsaKeyParameters)pubKey);
        }

        public static RSA LoadPrivateKey(string fileName)
        {
            byte[] keyBytes = File.ReadAllBytes(fileName);
            // BouncyCastle automatically detects PKCS#8
            AsymmetricKeyParameter privKey = PrivateKeyFactory.CreateKey(keyBytes);

            return DotNetUtilities.ToRSA((Org.BouncyCastle.Crypto.Parameters.RsaPrivateCrtKeyParameters)privKey);
        }

        public static string EncryptPassword(string password, RSA publicKey)
        {
            byte[] data = Encoding.UTF8.GetBytes(password);
            // Default Java RSA/ECB/PKCS1Padding corresponds to RSAEncryptionPadding.Pkcs1
            byte[] encrypted = publicKey.Encrypt(data, RSAEncryptionPadding.Pkcs1);
            return Convert.ToBase64String(encrypted);
        }

        public static string DecryptPassword(string encryptedPass, RSA privateKey)
        {
            byte[] data = Convert.FromBase64String(encryptedPass);
            byte[] decrypted = privateKey.Decrypt(data, RSAEncryptionPadding.Pkcs1);
            return Encoding.UTF8.GetString(decrypted);
        }
    }
}
