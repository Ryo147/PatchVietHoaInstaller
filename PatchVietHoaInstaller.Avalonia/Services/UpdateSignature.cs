using System;
using System.Security.Cryptography;
using System.Text;

namespace VietHoaInstaller.Services
{
    /// <summary>
    /// Chữ ký ECDSA P-256 cho file tự cập nhật. Khoá bí mật nằm trên máy người phát hành (tools/ReleaseSigner),
    /// khoá công khai nhúng ở đây. Nhờ vậy chiếm được tài khoản GitHub hay CI cũng không giả được bản cập nhật.
    /// Chữ ký phủ: tag + tên asset + SHA-256 của file, nên không thể đem file đã ký của bản cũ gắn vào bản mới.
    /// </summary>
    internal static class UpdateSignature
    {
        /// <summary>Khoá công khai (SubjectPublicKeyInfo, base64). Chạy "ReleaseSigner keygen" rồi dán giá trị in ra vào đây.</summary>
        public const string PublicKey = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEu/DpJBnWsnUQ4wzDQMaqiKLy6pShRhYHrldrYO/AQ1/sfRQRC0OQclUNRGtwc+VwGcgszGgMlOLhrhEVQoqXhw==";
        private static byte[] Message(string tag, string assetName, string sha256Hex) =>
            Encoding.UTF8.GetBytes($"PatchVietHoaInstaller|v1|{tag}|{assetName}|{sha256Hex.ToLowerInvariant()}");

        public static string Sign(ECDsa privateKey, string tag, string assetName, string sha256Hex) =>
            Convert.ToBase64String(privateKey.SignData(Message(tag, assetName, sha256Hex), HashAlgorithmName.SHA256,
                DSASignatureFormat.IeeeP1363FixedFieldConcatenation));

        public static bool Verify(string publicKeyBase64, string signatureBase64, string tag, string assetName, string sha256Hex)
        {
            if (string.IsNullOrWhiteSpace(publicKeyBase64)) return false;
            try
            {
                using var key = ECDsa.Create();
                key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKeyBase64), out _);
                return key.VerifyData(Message(tag, assetName, sha256Hex), Convert.FromBase64String(signatureBase64.Trim()),
                    HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
            }
            catch (Exception e) when (e is FormatException or CryptographicException or ArgumentException)
            {
                return false;
            }
        }
    }
}
