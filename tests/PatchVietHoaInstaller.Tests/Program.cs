// Test nhanh cho logic cài/gỡ (không cần framework test, không cần NuGet). Chạy: dotnet run --project tests/PatchVietHoaInstaller.Tests
// Biên dịch thẳng các file service (không kéo Avalonia). Cần quyền tạo symlink (Linux/macOS, hoặc Windows quyền admin).
using VietHoaInstaller.Services;
var p = new Progress<InstallProgress>(_ => {});
string root = Directory.CreateTempSubdirectory().FullName;
string game = Directory.CreateDirectory(Path.Combine(root, "game")).FullName;
string ex = Directory.CreateDirectory(Path.Combine(root, "ex", "BepInEx")).Parent!.FullName;
string outside = Directory.CreateDirectory(Path.Combine(root, "outside")).FullName;
File.WriteAllText(Path.Combine(ex, "winhttp.dll"), "patch");
File.WriteAllText(Path.Combine(ex, "BepInEx", "a.dll"), "patch");
var s = new PatchInstallerService();
void Check(bool ok, string what) { Console.WriteLine((ok ? "PASS " : "FAIL ") + what); if (!ok) Environment.ExitCode = 1; }
bool Throws(Action a) { try { a(); return false; } catch (InvalidOperationException) { return true; } }

File.WriteAllText(Path.Combine(game, "winhttp.dll"), "user-own");
var m = s.OverwriteGameFiles(game, ex, p);
File.WriteAllText(Path.Combine(game, "VietHoaBackup", "manifest.json"), System.Text.Json.JsonSerializer.Serialize(m));
await s.UninstallAsync(game, p);
Check(File.ReadAllText(Path.Combine(game, "winhttp.dll")) == "user-own", "user file restored");
Check(!File.Exists(Path.Combine(game, "BepInEx", "a.dll")), "patch file removed");

Directory.Delete(Path.Combine(game, "BepInEx"), true);
Directory.CreateSymbolicLink(Path.Combine(game, "BepInEx"), outside);
Check(Throws(() => s.OverwriteGameFiles(game, ex, p)), "install refuses link");
Check(!File.Exists(Path.Combine(outside, "a.dll")) && File.ReadAllText(Path.Combine(game, "winhttp.dll")) == "user-own", "nothing written");
File.WriteAllText(Path.Combine(outside, "a.dll"), "victim");
Check(Throws(() => PatchInstallerService.EnsureWithinRoot(game, "BepInEx/a.dll", "t")), "uninstall path refuses link");
Check(Throws(() => PatchInstallerService.EnsureWithinRoot(game, "../outside/a.dll", "t")), "traversal refused");
string alias = Path.Combine(root, "alias"); Directory.CreateSymbolicLink(alias, game);
Check(!Throws(() => PatchInstallerService.EnsureWithinRoot(alias, "winhttp.dll", "t")), "linked game folder still allowed");
Check(!Throws(() => PatchInstallerService.EnsureWithinRoot(game + "/", "winhttp.dll", "t")), "trailing slash ok");
var noHash = new PatchInstallerService { ExpectedHash = "", SkipGameFolderValidation = true };
string msg = ""; try { await noHash.InstallAsync(game, p); } catch (InvalidOperationException e) { msg = e.Message; }
Check(msg.Contains("hash"), "install without hash refused before download");
string game2 = Directory.CreateDirectory(Path.Combine(root, "game2")).FullName;
File.WriteAllText(Path.Combine(game2, "winhttp.dll"), "user-own");
Directory.CreateDirectory(Path.Combine(game2, "BepInEx", "a.dll")); // a directory where a file must go -> copy fails
Check(Throws2(() => s.OverwriteGameFiles(game2, ex, p)), "partial install throws");
Check(s.LoadManifest(game2) != null, "partial install leaves manifest");
await s.UninstallAsync(game2, p);
Check(File.ReadAllText(Path.Combine(game2, "winhttp.dll")) == "user-own" && !Directory.Exists(Path.Combine(game2, "VietHoaBackup")), "partial install can be uninstalled");
bool Throws2(Action a) { try { a(); return false; } catch (Exception) { return true; } }

using var sk = System.Security.Cryptography.ECDsa.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
string pub = Convert.ToBase64String(sk.ExportSubjectPublicKeyInfo());
string fh = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(new byte[] { 1, 2, 3 }));
string sg = VietHoaInstaller.Services.UpdateSignature.Sign(sk, "4.5.0", "app.exe", fh);
Check(VietHoaInstaller.Services.UpdateSignature.Verify(pub, sg, "4.5.0", "app.exe", fh.ToLowerInvariant()), "signature valid");
Check(!VietHoaInstaller.Services.UpdateSignature.Verify(pub, sg, "4.5.0", "app.exe", fh.Replace(fh[0], fh[0] == 'A' ? 'B' : 'A')), "signature rejects other file");
Check(!VietHoaInstaller.Services.UpdateSignature.Verify(pub, sg, "4.4.0", "app.exe", fh), "signature rejects other tag");
Check(!VietHoaInstaller.Services.UpdateSignature.Verify(pub, sg, "4.5.0", "other.exe", fh), "signature rejects other asset name");
using var other = System.Security.Cryptography.ECDsa.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
Check(!VietHoaInstaller.Services.UpdateSignature.Verify(Convert.ToBase64String(other.ExportSubjectPublicKeyInfo()), sg, "4.5.0", "app.exe", fh), "signature rejects other key");
Check(!VietHoaInstaller.Services.UpdateSignature.Verify("", sg, "4.5.0", "app.exe", fh) && !VietHoaInstaller.Services.UpdateSignature.Verify(pub, "not-base64!", "4.5.0", "app.exe", fh), "empty key or garbage refused");

var rel = new GitHubRelease { Assets = new() {
    new GitHubReleaseAsset { Name = "PatchVietHoaInstaller_win-x64.exe.sig" }, new GitHubReleaseAsset { Name = "PatchVietHoaInstaller_win-x64.exe" },
    new GitHubReleaseAsset { Name = "PatchVietHoaInstaller_linux-x64.zip.sig" }, new GitHubReleaseAsset { Name = "PatchVietHoaInstaller_linux-x64.zip" } } };
Check(GitHubReleaseService.FindAsset(rel, ".exe")?.Name == "PatchVietHoaInstaller_win-x64.exe", "FindAsset skips .sig (exe)");
Check(GitHubReleaseService.FindAsset(rel, "linux")?.Name == "PatchVietHoaInstaller_linux-x64.zip", "FindAsset skips .sig (linux)");

try { Directory.Delete(root, true); } catch { }
