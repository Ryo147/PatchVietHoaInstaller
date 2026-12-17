// Công cụ ký bản phát hành. Xem hướng dẫn trong VERSIONING.md (mục "Ký bản phát hành").
//   dotnet run --project tools/ReleaseSigner -- keygen <file-khoa-bi-mat>
//   dotnet run --project tools/ReleaseSigner -- sign <file-khoa-bi-mat> <tag> <file> [<file>...]
using System.Security.Cryptography;
using VietHoaInstaller.Services;

if (args.Length >= 2 && args[0] == "keygen")
{
    string path = args[1];
    if (File.Exists(path)) { Console.Error.WriteLine($"Từ chối: {path} đã tồn tại (không ghi đè khoá cũ)."); return 1; }
    using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    File.WriteAllText(path, Convert.ToBase64String(key.ExportPkcs8PrivateKey()));
    Console.WriteLine($"Đã lưu khoá BÍ MẬT vào {path}. Sao lưu nơi an toàn, KHÔNG commit, KHÔNG gửi cho ai.");
    Console.WriteLine("Dán dòng này vào Services/UpdateSignature.cs:");
    Console.WriteLine($"public const string PublicKey = \"{Convert.ToBase64String(key.ExportSubjectPublicKeyInfo())}\";");
    return 0;
}

if (args.Length >= 4 && args[0] == "sign")
{
    using var key = ECDsa.Create();
    key.ImportPkcs8PrivateKey(Convert.FromBase64String(File.ReadAllText(args[1]).Trim()), out _);
    string tag = args[2];
    foreach (string file in args.Skip(3))
    {
        string hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)));
        File.WriteAllText(file + ".sig", UpdateSignature.Sign(key, tag, Path.GetFileName(file), hash));
        Console.WriteLine($"Đã ký {file} -> {file}.sig");
    }
    return 0;
}

Console.Error.WriteLine("Cách dùng:\n  keygen <file-khoa-bi-mat>\n  sign <file-khoa-bi-mat> <tag> <file> [<file>...]");
return 1;
