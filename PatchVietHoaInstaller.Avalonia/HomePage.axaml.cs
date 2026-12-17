using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Transformation;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using VietHoaInstaller.Models;
using VietHoaInstaller.Services;

namespace VietHoaInstaller
{
    /// <summary>
    /// Trang cài đặt/gỡ Việt hóa — toàn bộ logic thật của app nằm ở đây.
    ///
    /// GHI CHÚ PORT: 3 thay đổi chính so với bản WPF gốc:
    /// 1) OpenFolderDialog (WPF) -> IStorageProvider.OpenFolderPickerAsync (Avalonia), API async.
    /// 2) MessageBox.Show (WPF) -> SimpleMessageBox.ShowAsync (xem Services/SimpleMessageBox.cs).
    /// 3) BitmapImage + pack:// (WPF) -> Avalonia Bitmap + avares:// qua AssetLoader.
    /// Toàn bộ logic nghiệp vụ (validate, install, uninstall, auto-detect Steam...) giữ nguyên 100%.
    /// </summary>
    public partial class HomePage : UserControl
    {
        private static string AppVersion => PlatformHelper.AppVersion;

        private readonly PatchInstallerService _installer = new();
        private CancellationTokenSource? _cts;
        private GameProfile? _selectedProfile;

        // Đếm số lần UpdateBanner() được gọi -> chặn race condition khi người dùng đổi game liên tục:
        // lệnh decode ảnh CŨ (đang chạy nền) có thể hoàn thành SAU lệnh MỚI, nếu không chặn sẽ đè banner
        // đúng bằng banner sai (của game trước). Xem cách dùng trong UpdateBanner().
        private int _bannerRequestId;

        public HomePage()
        {
            InitializeComponent();
            PointerMoved += OnParallaxMove;
            // Nút Cài: cắt vát 2 góc (trên-trái, dưới-phải) 12px như bản HTML; tính lại mỗi khi đổi kích thước.
            BtnInstall.SizeChanged += (_, e) =>
            {
                double w = e.NewSize.Width, h = e.NewSize.Height;
                BtnInstall.Clip = Geometry.Parse(FormattableString.Invariant($"M12,0 L{w},0 L{w},{h - 12} L{w - 12},{h} L0,{h} L0,12 Z"));
            };
            AppendLog($"Khởi động ứng dụng v{AppVersion}");
            LoadDefaultGame();
        }

        /// <summary>Thư mục game đang hiển thị trong ô đường dẫn — dùng khi shell cần lưu lại trước khi tự cập nhật.</summary>
        /// <summary>Ảnh game đã decode xong — MainWindow dùng làm nền mờ chung cho mọi trang.</summary>
        public event Action<Bitmap>? BannerChanged;

        public string CurrentGameFolder => TxtGamePath.Text?.Trim() ?? "";

        /// <summary>Cho phép trang Thư viện yêu cầu chọn sẵn 1 game khi chuyển về Trang chủ.</summary>
        public void SelectGame(GameProfile profile) => ApplySelectedProfile(profile);

        /// <summary>Xóa sạch nhật ký hoạt động — dùng bởi nút "Xóa nhật ký hoạt động" ở trang Cài đặt.</summary>
        public void ClearLog()
        {
            TxtLog.Inlines?.Clear();
            AppendLog("Đã xóa nhật ký hoạt động.");
        }

        private Window? OwnerWindow => TopLevel.GetTopLevel(this) as Window;

        private void LoadDefaultGame()
        {
            if (GameCatalog.All.Count > 0)
                ApplySelectedProfile(GameCatalog.All[0]);
        }

        private void ApplySelectedProfile(GameProfile profile)
        {
            // Đang cài/gỡ thì không đổi game: _installer dùng chung (ExpectedHash, InstallMode...).
            if (_cts != null) return;

            _selectedProfile = profile;
            DecodeTitle(profile.Title);
            UiTheme.ApplyAccent(profile.AccentColor);
            UiTheme.CurrentGameName = profile.Name;
            BuildCredits(profile);

            _installer.PatchDownloadUrl = profile.PatchDownloadUrl;
            _installer.RequiredGameFiles = profile.RequiredGameFiles;
            _installer.InstallMode = profile.InstallMode;
            _installer.ModFolderRelativePath = profile.ModFolderRelativePath;
            _installer.SkipGameFolderValidation = profile.SkipGameFolderValidation;
            _installer.ProfileName = profile.Name;
            _installer.ExpectedHash = profile.ExpectedHash;
            _installer.HashAlgorithmName = profile.HashAlgorithmName;
            _installer.GitHubOwner = profile.GitHubOwner;
            _installer.GitHubRepo = profile.GitHubRepo;
            _installer.GitHubReleaseTag = profile.GitHubReleaseTag;
            _installer.AssetNameContains = profile.AssetNameContains;
            _installer.KnownPatchVersion = profile.KnownPatchVersion;

            if (string.IsNullOrWhiteSpace(profile.ApplicableGameVersion))
            {
                TxtApplicableVersion.IsVisible = false;
            }
            else
            {
                TxtApplicableVersion.Text = $"Áp dụng cho: {profile.ApplicableGameVersion}";
                TxtApplicableVersion.IsVisible = true;
            }

            if (profile.IsComingSoon)
            {
                TxtGamePath.Text = "";
                BtnBrowse.IsEnabled = false;
                BtnAutoDetect.IsEnabled = false;
                BtnInstall.IsEnabled = false;
                BtnUninstall.IsEnabled = false;
                SetStatus(profile.IsPlanned ? "Dự kiến" : profile.TranslationPercent > 0
                    ? $"Đang dịch {profile.TranslationPercent}%" : "Chưa hoàn thành bản Việt hóa", "#FFB454");
                UpdateBanner(profile.BannerImagePath);
                AppendLog($"Đã chọn game: {profile.Name} (bản Việt hóa chưa hoàn thành, chưa thể cài đặt).");
                return; // dừng ở đây, không chạy các bước validate/refresh thư mục phía dưới
            }

            BtnBrowse.IsEnabled = true;

            // ===== Đổi nhãn tùy theo profile có phải bundle trình khởi động (Fluffy...) hay không =====
            LblFolderLabel.Text = profile.SkipGameFolderValidation
                ? "Thư mục cài đặt FluffyModManager + PATCH:"
                : "Thư mục game:";
            BtnAutoDetect.IsEnabled = !profile.SkipGameFolderValidation;

            UpdateBanner(profile.BannerImagePath);
            AppendLog($"Đã chọn game: {profile.Name}");

            if (!string.IsNullOrWhiteSpace(profile.InstallNote))
                AppendLog($"LƯU Ý: {profile.InstallNote}");

            // ===== XÓA đường dẫn cũ khi đổi game — rồi thử tự điền lại ĐÚNG thư mục đã ghi nhớ cho
            // riêng game này (không còn dùng biến LastGameFolder dùng chung cho mọi game như trước). =====
            TxtGamePath.Text = "";
            BtnInstall.IsEnabled = false;
            BtnUninstall.IsEnabled = false;
            SetStatus("Chưa chọn thư mục", "#FFB454");

            var settings = SettingsManager.Load();
            if (settings.GameFolders.TryGetValue(profile.Name, out var rememberedFolder) &&
                !string.IsNullOrWhiteSpace(rememberedFolder) && Directory.Exists(rememberedFolder))
            {
                TxtGamePath.Text = rememberedFolder;
                RefreshStatusForFolder(rememberedFolder, showErrorDialog: false);
            }
        }

        // ================= CHỌN THƯ MỤC GAME =================
        private async void BtnBrowse_Click(object? sender, RoutedEventArgs e)
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel?.StorageProvider is not { } storage) return;

            bool isLauncherBundle = _selectedProfile?.SkipGameFolderValidation == true;

            IStorageFolder? startFolder = null;
            if (Directory.Exists(TxtGamePath.Text))
            {
                try { startFolder = await storage.TryGetFolderFromPathAsync(new Uri(TxtGamePath.Text!)); }
                catch { /* không tìm được thư mục khởi điểm -> mở dialog ở vị trí mặc định */ }
            }

            var result = await storage.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = isLauncherBundle
                    ? "Chọn thư mục muốn cài Fluffy Mod Manager + PATCH"
                    : "Chọn thư mục cài đặt PATCH",
                AllowMultiple = false,
                SuggestedStartLocation = startFolder
            });

            var folder = result.Count > 0 ? result[0] : null;
            string? folderPath = folder?.TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(folderPath))
                return;

            TxtGamePath.Text = folderPath;

            if (_selectedProfile is { } browseProfile)
            {
                var settings = SettingsManager.Load();
                settings.GameFolders[browseProfile.Name] = folderPath;
                SettingsManager.Save(settings);
            }

            await RefreshStatusForFolderAsync(folderPath, showErrorDialog: true);
        }

        /// <summary>Cập nhật trạng thái + bật/tắt nút dựa trên thư mục game hiện tại (bản không hiện dialog lỗi).</summary>
        private void RefreshStatusForFolder(string gameFolder, bool showErrorDialog = false)
            => _ = RefreshStatusForFolderAsync(gameFolder, showErrorDialog);

        private async Task RefreshStatusForFolderAsync(string gameFolder, bool showErrorDialog)
        {
            AppendLog($"Kiểm tra thư mục: {gameFolder}");

            // 1) Đã cài Việt hóa trước đó chưa?
            if (_installer.IsInstalled(gameFolder))
            {
                SetStatus("Đã cài đặt Việt hóa", "#3DDC97");
                BtnInstall.IsEnabled = false;
                BtnUninstall.IsEnabled = true;
                AppendLog("-> Đã cài đặt Việt hóa từ trước.");
                return;
            }

            // 2) Có đúng là thư mục game không?
            var check = _installer.ValidateGameFolder(gameFolder);
            if (!check.IsValid)
            {
                SetStatus("Sai thư mục game", "#FF5A4A");
                BtnInstall.IsEnabled = false;
                BtnUninstall.IsEnabled = false;
                AppendLog("-> Sai thư mục game, không tìm thấy file gốc cần thiết.");

                if (showErrorDialog && OwnerWindow != null)
                {
                    await SimpleMessageBox.ShowAsync(OwnerWindow, check.Message, "Thư mục không hợp lệ");
                }
                return;
            }

            // 3) Hợp lệ và chưa cài -> sẵn sàng cài đặt
            SetStatus("Chưa cài đặt Việt hóa", "#FFB454");
            BtnInstall.IsEnabled = true;
            BtnUninstall.IsEnabled = false;
            AppendLog("-> Thư mục hợp lệ, sẵn sàng cài đặt.");
        }

        // ================= CÀI ĐẶT PATCH (THẬT) =================
        private async void BtnInstall_Click(object? sender, RoutedEventArgs e)
        {
            if (OwnerWindow is not { } owner) return;

            if (_selectedProfile is { IsComingSoon: true })
            {
                await SimpleMessageBox.ShowAsync(owner,
                    "Bản Việt hóa cho game này chưa hoàn thành, chưa thể cài đặt.", "Chưa hỗ trợ");
                return;
            }

            string gameFolder = TxtGamePath.Text?.Trim() ?? "";

            if (!Directory.Exists(gameFolder))
            {
                bool isLauncherBundle = _selectedProfile?.SkipGameFolderValidation == true;
                await SimpleMessageBox.ShowAsync(owner,
                    isLauncherBundle
                        ? "Vui lòng chọn thư mục muốn cài trình khởi động trước."
                        : "Vui lòng chọn thư mục game hợp lệ trước.",
                    "Thiếu thông tin");
                return;
            }

            if (_installer.IsInstalled(gameFolder))
            {
                await SimpleMessageBox.ShowAsync(owner,
                    "Thư mục này đã được cài Việt hóa trước đó.\nVui lòng gỡ Việt hóa trước nếu muốn cài lại.",
                    "Đã cài đặt");
                RefreshStatusForFolder(gameFolder);
                return;
            }

            var folderCheck = _installer.ValidateGameFolder(gameFolder);
            if (!folderCheck.IsValid)
            {
                await SimpleMessageBox.ShowAsync(owner, folderCheck.Message, "Thư mục không hợp lệ");
                RefreshStatusForFolder(gameFolder);
                return;
            }

            if (_selectedProfile is { } profile && profile.SupportedBuildIds.Count > 0)
            {
                string? currentBuildId = SteamLocatorService.GetInstalledBuildId(gameFolder, profile.SteamAppId);

                // currentBuildId == null nghĩa là không đọc được -> không đủ dữ liệu để so sánh, bỏ qua cảnh báo.
                if (currentBuildId != null && !profile.SupportedBuildIds.Contains(currentBuildId))
                {
                    var buildWarning = await SimpleMessageBox.ShowAsync(owner,
                        $"Phiên bản game hiện tại (build {currentBuildId}) khác với bản mà nhóm dịch đã test bản Việt hóa này.\n" +
                        "Patch có thể không hoạt động đúng hoặc gây lỗi game.\n\nBạn có muốn tiếp tục cài đặt không?",
                        "Cảnh báo phiên bản game", SimpleMessageBoxButtons.YesNo);

                    if (buildWarning != SimpleMessageBoxResult.Yes)
                        return;
                }
            }

            AppendLog($"Bắt đầu cài đặt Việt hóa cho: {_selectedProfile?.Name ?? gameFolder}");

            SetBusyState(true);
            PanelProgress.IsVisible = true;
            SetStatus("Đang cài đặt Việt hóa...", "#FFB454");

            _cts = new CancellationTokenSource();
            var progress = CreateProgressReporter();

            // Đọc lại mỗi lần cài để nhận ngay giới hạn tốc độ mới nếu người dùng vừa đổi ở trang Cài đặt.
            _installer.MaxDownloadSpeedKBps = SettingsManager.Load().MaxDownloadSpeedKBps;

            try
            {
                await _installer.InstallAsync(gameFolder, progress, _cts.Token);

                SetStatus("Đã cài đặt Việt hóa", "#3DDC97");
                BtnUninstall.IsEnabled = true;
                BtnInstall.IsEnabled = false;
                AppendLog("Cài đặt Việt hóa thành công.");

                // ===== Thông báo vị trí file cần chạy và hỏi có muốn chạy ngay không =====
                if (_selectedProfile is { } p && !string.IsNullOrWhiteSpace(p.LaunchExeRelativePath))
                {
                    string exePath = Path.Combine(gameFolder, p.ModFolderRelativePath, p.LaunchExeRelativePath);
                    if (File.Exists(exePath))
                    {
                        AppendLog($"Đã cài {Path.GetFileName(exePath)} tại: {exePath}");

                        var runNow = await SimpleMessageBox.ShowAsync(owner,
                            $"Cài đặt hoàn tất!\n\n{Path.GetFileName(exePath)} đã được cài tại:\n{exePath}\n\nBạn có muốn chạy {Path.GetFileName(exePath)} ngay bây giờ không?",
                            "Hoàn tất", SimpleMessageBoxButtons.YesNo);

                        if (runNow == SimpleMessageBoxResult.Yes)
                        {
                            try
                            {
                                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                                {
                                    FileName = exePath,
                                    WorkingDirectory = Path.GetDirectoryName(exePath),
                                    UseShellExecute = true
                                });
                            }
                            catch (Exception ex)
                            {
                                AppendLog($"Không thể chạy {Path.GetFileName(exePath)}: {ex.Message}");
                            }
                        }
                    }
                    else
                    {
                        AppendLog($"CẢNH BÁO: không tìm thấy {exePath} sau khi cài — kiểm tra lại nội dung file zip patch.");
                    }
                }

                // Hiện "Hoàn tất" trong chốc lát rồi tự ẩn thanh tiến trình
                await Task.Delay(800);
                PanelProgress.IsVisible = false;
                ProgressInstall.Value = 0;
                TxtPercent.Text = "0%";
            }
            catch (OperationCanceledException)
            {
                AppendLog("Đã hủy cài đặt.");
                ResetAfterAbort(gameFolder);
            }
            catch (Exception ex)
            {
                SetStatus("Cài đặt thất bại", "#FF5A4A");
                AppendLog($"LỖI: {ex.Message}");
                ResetAfterAbort(gameFolder, keepStatus: true);
                await OfferErrorReport("Cài đặt thất bại", ex);
            }
            finally
            {
                SetBusyState(false);
                _cts?.Dispose();
                _cts = null;
            }
        }

        // ================= GỠ VIỆT HÓA (THẬT) =================
        private async void BtnUninstall_Click(object? sender, RoutedEventArgs e)
        {
            if (OwnerWindow is not { } owner) return;

            string gameFolder = TxtGamePath.Text?.Trim() ?? "";

            if (SettingsManager.Load().ConfirmBeforeUninstall)
            {
                var confirm = await SimpleMessageBox.ShowAsync(owner,
                    "Bạn có chắc muốn gỡ bản Việt hóa và khôi phục file gốc?",
                    "Xác nhận gỡ Việt hóa", SimpleMessageBoxButtons.YesNo, emphasizeCancel: false);

                if (confirm != SimpleMessageBoxResult.Yes)
                    return;
            }

            AppendLog($"Bắt đầu gỡ Việt hóa: {gameFolder}");

            SetBusyState(true);
            PanelProgress.IsVisible = true;
            SetStatus("Đang gỡ Việt hóa...", "#FFB454");

            _cts = new CancellationTokenSource();
            var progress = CreateProgressReporter();

            try
            {
                await _installer.UninstallAsync(gameFolder, progress, _cts.Token);

                SetStatus("Chưa cài đặt Việt hóa", "#FFB454");
                BtnInstall.IsEnabled = true;
                BtnUninstall.IsEnabled = false;
                ProgressInstall.Value = 0;
                TxtPercent.Text = "0%";
                PanelProgress.IsVisible = false;
                AppendLog("Gỡ Việt hóa thành công.");
            }
            catch (OperationCanceledException)
            {
                AppendLog("Đã hủy gỡ Việt hóa.");
                ResetAfterAbort(gameFolder);
            }
            catch (Exception ex)
            {
                SetStatus("Gỡ Việt hóa thất bại", "#FF5A4A");
                AppendLog($"LỖI: {ex.Message}");
                ResetAfterAbort(gameFolder, keepStatus: true);
                await OfferErrorReport("Gỡ Việt hóa thất bại", ex);
            }
            finally
            {
                SetBusyState(false);
                _cts?.Dispose();
                _cts = null;
            }
        }

        // ================= TỰ ĐỘNG DÒ TÌM THƯ MỤC GAME QUA STEAM =================
        private async void BtnAutoDetect_Click(object? sender, RoutedEventArgs e)
        {
            if (OwnerWindow is not { } owner) return;

            if (_selectedProfile is not { } profile)
            {
                await SimpleMessageBox.ShowAsync(owner, "Vui lòng chọn game trước.", "Thiếu thông tin");
                return;
            }

            if (string.IsNullOrWhiteSpace(profile.SteamAppId))
            {
                await SimpleMessageBox.ShowAsync(owner,
                    "Game này chưa hỗ trợ tự động dò tìm, vui lòng bấm \"Chọn...\" để chọn thư mục thủ công.",
                    "Chưa hỗ trợ");
                return;
            }

            string? foundFolder = SteamLocatorService.FindGameInstallFolder(profile.SteamAppId);
            if (foundFolder == null)
            {
                AppendLog($"Tự động dò tìm thất bại cho: {profile.Name}");
                await SimpleMessageBox.ShowAsync(owner,
                    "Không tìm thấy game qua Steam. Có thể bạn chưa cài Steam, chưa cài game này, cài ở ổ đĩa " +
                    "Steam đã gỡ liên kết (offline library), hoặc đang dùng bản không qua Steam.\n" +
                    "Vui lòng bấm \"Chọn...\" để chọn thư mục thủ công.",
                    "Không tìm thấy");
                return;
            }

            AppendLog($"Tự động tìm thấy thư mục: {foundFolder}");
            TxtGamePath.Text = foundFolder;

            var settings = SettingsManager.Load();
            settings.GameFolders[profile.Name] = foundFolder;
            SettingsManager.Save(settings);

            await RefreshStatusForFolderAsync(foundFolder, showErrorDialog: true);
        }

        /// <summary>Wrapper mỏng gọi ErrorReportService dùng chung (xem Services/ErrorReportService.cs) —
        /// giữ lại tên hàm cũ để không phải sửa 2 chỗ gọi bên trên, tự động kèm tên game đang chọn.</summary>
        private Task OfferErrorReport(string title, Exception ex)
            => ErrorReportService.OfferReportAsync(OwnerWindow, title, ex, _selectedProfile?.Name);

        // ================= HELPER UI =================

        /// <summary>Ghi 1 dòng vào khung "Nhật ký hoạt động", kèm giờ:phút:giây, tô màu theo mức độ, tự cuộn xuống dòng mới nhất.</summary>
        // Mỗi dòng log chiếm 2 Inline (timestamp + message). Giới hạn số dòng để InlineCollection không
        // phình to vô hạn qua nhiều lượt cài/gỡ trong 1 phiên chạy app -> mỗi lần Add/ScrollToEnd sẽ càng
        // lúc càng chậm nếu không giới hạn, nhất là khi patch nhiều file (giờ đã throttle ở nguồn, nhưng
        // vẫn nên chặn ở đây phòng trường hợp người dùng cài/gỡ nhiều lần liên tục trong 1 phiên).
        private const int MaxLogLines = 400;

        /// <summary>
        /// Progress bar + nhãn chi tiết cập nhật MỌI lần report (real-time, đúng tốc độ tải thật, mượt
        /// không khựng). Khung log CHỈ ghi tối đa 1 dòng mỗi ~700ms — lúc tải, message đổi gần như MỖI
        /// LẦN report (byte/tốc độ luôn khác nhau) nên dedup theo chuỗi cũ (so sánh != lastLoggedMessage)
        /// gần như vô dụng: 20ms/lần x message luôn khác nhau = log tràn ~50 dòng/giây, trôi chữ quá
        /// nhanh không đọc kịp. Luôn ghi dòng CUỐI (Percent >= 100) dù chưa đủ 700ms, để log không bị
        /// cắt cụt ngay trước lúc hoàn tất.
        /// Dùng chung cho cả InstallAsync lẫn UninstallAsync — trước đây 2 chỗ copy y hệt logic này.
        /// </summary>
        private IProgress<InstallProgress> CreateProgressReporter()
        {
            string? lastLoggedMessage = null;
            DateTime lastLogUtc = DateTime.MinValue;

            return new Progress<InstallProgress>(p =>
            {
                // Báo cáo đến trễ sau khi người dùng đã bấm Hủy sẽ làm thanh tiến trình nhảy lại -> bỏ qua.
                if (_cts is null || _cts.IsCancellationRequested) return;

                ProgressInstall.Value = p.Percent;
                TxtPercent.Text = $"{p.Percent}%";
                TxtProgressDetail.Text = p.Message;

                bool isFinal = p.Percent >= 100;
                bool dueForLog = (DateTime.UtcNow - lastLogUtc).TotalMilliseconds >= 700;
                if (p.Message == lastLoggedMessage || (!dueForLog && !isFinal))
                    return;

                lastLoggedMessage = p.Message;
                lastLogUtc = DateTime.UtcNow;
                AppendLog(p.Message);
            });
        }

        private void AppendLog(string message)
        {
            string timestamp = $"[{DateTime.Now:HH:mm:ss}] ";
            IBrush messageBrush = ClassifyLogBrush(message);

            TxtLog.Inlines ??= new InlineCollection();

            while (TxtLog.Inlines.Count > MaxLogLines * 2)
            {
                TxtLog.Inlines.RemoveAt(0);
                TxtLog.Inlines.RemoveAt(0);
            }

            TxtLog.Inlines.Add(new Run(timestamp) { Foreground = GetBrushResource("TextMutedBrush", Brushes.Gray) });
            TxtLog.Inlines.Add(new Run(message + "\n") { Foreground = messageBrush });

            LogScrollViewer.ScrollToEnd();

            // Ghi song song vào bộ nhớ log DÙNG CHUNG toàn app (khác với InlineCollection ở trên chỉ để
            // hiển thị UI) — để ErrorReportService đính kèm được vào nội dung báo lỗi dù lỗi xảy ra ở
            // trang khác, không chỉ HomePage. Xem Services/AppLog.cs.
            AppLog.Add(message);
        }

        /// <summary>Lấy 1 SolidColorBrush đã khai báo trong App.axaml theo key, trả về fallback nếu thiếu
        /// (Avalonia's FindResource ném exception khi không thấy key, khác hành vi khoan dung hơn của WPF).</summary>
        private IBrush GetBrushResource(string key, IBrush fallback)
            => this.TryFindResource(key, out var value) && value is IBrush brush ? brush : fallback;

        /// <summary>Đoán mức độ nghiêm trọng của 1 dòng log qua từ khóa, để tô màu cho dễ quét mắt.</summary>
        private IBrush ClassifyLogBrush(string message)
        {
            if (message.Contains("LỖI", StringComparison.OrdinalIgnoreCase) || message.StartsWith("Không thể", StringComparison.OrdinalIgnoreCase))
                return GetBrushResource("DangerBrush", Brushes.OrangeRed);

            if (message.Contains("CẢNH BÁO", StringComparison.OrdinalIgnoreCase))
                return GetBrushResource("WarnBrush", Brushes.Orange);

            if (message.Contains("thành công", StringComparison.OrdinalIgnoreCase))
                return GetBrushResource("SuccessBrush", Brushes.Green);

            if (message.Contains("LƯU Ý", StringComparison.OrdinalIgnoreCase))
                return GetBrushResource("WarnBrush", Brushes.Orange);

            return GetBrushResource("TextMutedBrush", Brushes.Gray);
        }

        /// <summary>Khóa các nút thao tác trong lúc đang cài/gỡ để tránh bấm chồng lệnh.</summary>
        /// <summary>
        /// _cts và toàn bộ đường xử lý hủy (OperationCanceledException -> set status, ghi log, dọn file
        /// tạm) đã có sẵn từ trước — chỉ thiếu đúng cái nút để gọi Cancel(). Trước đó lỡ bấm cài nhầm
        /// game/nhầm thư mục thì không có cách nào dừng ngoài tắt cứng app, tệ nhất là tắt đúng lúc đang
        /// ghi đè file game.
        /// </summary>
        private void BtnCancel_Click(object? sender, RoutedEventArgs e)
        {
            if (_cts is null || _cts.IsCancellationRequested) return;

            BtnCancel.IsEnabled = false;
            AppendLog("Đang hủy, vui lòng đợi thao tác hiện tại kết thúc...");
            _cts.Cancel();
        }

        /// <summary>
        /// Sau khi hủy/lỗi: ẩn và đưa thanh tiến trình về 0, rồi dò lại thư mục để bật đúng nút Cài/Gỡ.
        /// Trước đây nhánh hủy chỉ đổi chữ trạng thái nên thanh tiến trình đứng nguyên và 2 nút bị khóa mãi.
        /// keepStatus: giữ dòng trạng thái lỗi vừa đặt, chỉ khôi phục nút.
        /// </summary>
        private void ResetAfterAbort(string gameFolder, bool keepStatus = false)
        {
            PanelProgress.IsVisible = false;
            ProgressInstall.Value = 0;
            TxtPercent.Text = "0%";
            TxtProgressDetail.Text = "";

            if (keepStatus)
            {
                bool installed = _installer.IsInstalled(gameFolder);
                BtnInstall.IsEnabled = !installed && _installer.ValidateGameFolder(gameFolder).IsValid;
                BtnUninstall.IsEnabled = installed;
            }
            else
            {
                RefreshStatusForFolder(gameFolder);
            }
        }

        private void SetBusyState(bool isBusy)
        {
            BtnBrowse.IsEnabled = !isBusy;
            BtnCancel.IsEnabled = isBusy;

            if (isBusy)
            {
                BtnInstall.IsEnabled = false;
                BtnUninstall.IsEnabled = false;
            }
        }

        // Banner rộng ~700px logic (cửa sổ 720px, CanResize="False"), x2.5 để dư dả cho màn hình HiDPI.
        // Ảnh nguồn 2K/4K decode thẳng full-res rồi mới co lại lúc render sẽ rất nặng CPU/RAM và gây
        // giật khung hình animation — decode thẳng xuống kích thước này nhẹ hơn nhiều lần.
        private const int BannerDecodeTargetWidth = 1800;

        /// <summary>Đổi ảnh banner theo game đang chọn. Nếu thiếu đường dẫn hoặc ảnh lỗi thì giữ nguyên ảnh cũ, không crash app.</summary>
        private bool _artFlip;

        private async void UpdateBanner(string bannerImagePath)
        {
            if (string.IsNullOrWhiteSpace(bannerImagePath))
                return;

            // "Vé số thứ tự" cho lần gọi này -> nếu có lệnh MỚI hơn gọi vào trong lúc đang decode nền,
            // lệnh CŨ này phải tự biết mình đã lỗi thời và không được ghi đè banner nữa (xem check bên dưới).
            int requestId = ++_bannerRequestId;

            try
            {
                var uri = new Uri(bannerImagePath, UriKind.Absolute);

                // Decode ở background thread: dù đã decode xuống kích thước nhỏ hơn, ảnh nguồn 2K/4K vẫn
                // tốn vài chục ms để giải mã — chạy trên UI thread sẽ làm animation chuyển trang/banner
                // đang chạy song song bị khựng lại giữa chừng (giật). Task.Run đẩy việc decode ra khỏi
                // UI thread, chỉ quay lại UI thread để gán Source sau khi đã có bitmap sẵn sàng.
                var bitmap = await Task.Run(() =>
                {
                    using var stream = AssetLoader.Open(uri);
                    return Bitmap.DecodeToWidth(stream, BannerDecodeTargetWidth);
                });

                // Trong lúc chờ decode, người dùng đã bấm sang game khác -> bỏ kết quả này, không ghi đè.
                if (requestId != _bannerRequestId)
                    return;

                BannerChanged?.Invoke(bitmap);

                // Đổi chéo 2 lớp: lớp mới hiện dần + hạ từ 1,05 về 1; lớp cũ mờ đi (Transition trong XAML lo phần animate).
                var next = _artFlip ? BannerBorder : BannerBorder2;
                var prev = _artFlip ? BannerBorder2 : BannerBorder;
                _artFlip = !_artFlip;
                ((ImageBrush)next.Background!).Source = bitmap;
                next.Opacity = 1;
                next.RenderTransform = TransformOperations.Parse("scale(1)");
                prev.Opacity = 0;
                prev.RenderTransform = TransformOperations.Parse("scale(1.05)");
                PlaySweep();
            }
            catch
            {
                // Ảnh banner bị thiếu/lỗi -> bỏ qua, giữ nguyên banner hiện tại thay vì crash app
            }
        }

        // Ảnh game xê dịch tối đa ±8px ngược chiều chuột (Margin -10 ở XAML che mép).
        private void OnParallaxMove(object? sender, Avalonia.Input.PointerEventArgs e)
        {
            if (UiTheme.ReduceMotion || Bounds.Width < 1 || Bounds.Height < 1) return;
            var p = e.GetPosition(this);
            var t = (TranslateTransform)ArtHost.RenderTransform!;
            t.X = -(p.X / Bounds.Width - 0.5) * 16;
            t.Y = -(p.Y / Bounds.Height - 0.5) * 8;
        }

        private static readonly char[] DecodeChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789#%&".ToCharArray();

        private int _decodeId;

        // Chữ tên game "giải mã" từ ký tự ngẫu nhiên sang tên thật, 12 nhịp x 30ms.
        // _decodeId: đổi game giữa chừng thì lượt cũ tự dừng, không ghi đè tên mới.
        private void DecodeTitle(string finalText)
        {
            int id = ++_decodeId;
            TxtSelectedGame.Text = finalText;
            if (UiTheme.ReduceMotion || finalText.Length == 0) return;
            var rnd = new Random();
            int step = 0;
            var timer = new Avalonia.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
            timer.Tick += (_, _) =>
            {
                step++;
                if (id != _decodeId) { timer.Stop(); return; }
                if (step >= 12) { timer.Stop(); TxtSelectedGame.Text = finalText; return; }
                var chars = finalText.ToCharArray();
                for (int i = finalText.Length * step / 12; i < chars.Length; i++)
                    if (!char.IsWhiteSpace(chars[i])) chars[i] = DecodeChars[rnd.Next(DecodeChars.Length)];
                TxtSelectedGame.Text = new string(chars);
            };
            timer.Start();
        }

        // Đường quét: Transition của TranslateTransform.Y (1,1s) chạy theo đồng hồ khung hình nên mượt hơn timer thủ công.
        // Muốn về 0 mà không bị animate ngược thì tắt Transition tạm thời rồi bật lại ở khung sau.
        private void PlaySweep()
        {
            if (UiTheme.ReduceMotion) return;
            var t = (TranslateTransform)SweepLine.RenderTransform!;
            var saved = t.Transitions;
            t.Transitions = null;
            t.Y = 0;
            SweepLine.Opacity = 0;
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                t.Transitions = saved;
                SweepLine.Opacity = 0.85;
                t.Y = 440;
                Avalonia.Threading.DispatcherTimer.RunOnce(() => SweepLine.Opacity = 0, TimeSpan.FromMilliseconds(850));
            }, Avalonia.Threading.DispatcherPriority.Render);
        }

        private void BuildCredits(GameProfile profile)
        {
            CreditsPanel.Children.Clear();
            CreditsPanel.RowDefinitions.Clear();
            int r = 0;
            foreach (var c in profile.Credits)
            {
                CreditsPanel.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                // Nhãn mono hoa nhỏ mờ 50% bên phải, tên bên trái — như bản HTML (dt/dd).
                var role = new TextBlock { Text = c.Role.ToUpperInvariant(), FontSize = 10.5, LetterSpacing = 1.5, FontFamily = new FontFamily("Consolas,DejaVu Sans Mono,monospace"), Margin = new Thickness(0, 3, 0, 3), HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top, Foreground = new SolidColorBrush(Color.Parse("#80FFFFFF")) };
                var names = new TextBlock { Text = string.Join("   ", c.Names), FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 1, 0, 1), Foreground = Brushes.White };
                Grid.SetRow(role, r); Grid.SetColumn(role, 0);
                Grid.SetRow(names, r); Grid.SetColumn(names, 2);
                CreditsPanel.Children.Add(role);
                CreditsPanel.Children.Add(names);
                r++;
            }
        }

        private void SetStatus(string text, string hexColor)
        {
            TxtStatus.Text = text;
            TxtHudSys.Text = $"SYS v{PlatformHelper.AppVersion} · ";
            TxtHudStatus.Text = System.Text.RegularExpressions.Regex.Replace(text, @"\d+%", "").Trim().ToUpperInvariant();
            var brush = new SolidColorBrush(Color.Parse(hexColor));
            TxtStatus.Foreground = brush;
            StatusDot.Fill = brush;

            // Hiệu ứng "nảy" nhẹ mỗi khi trạng thái đổi. Avalonia's Transition nội suy tuyến tính đơn giản
            // (khác easing 3-keyframe của bản WPF gốc) — ưu tiên đúng hành vi hơn đúng tuyệt đối easing.
            // GHI CHÚ: phải đặt X=1.0 ở tick dispatcher SAU, nếu không cả 2 giá trị (0.9 rồi 1.0) sẽ được
            // gán trong cùng 1 frame và Transition sẽ không có gì để nội suy (nhảy thẳng, không "nảy").
            ((ScaleTransform)StatusRow.RenderTransform!).ScaleX = 0.9;
            ((ScaleTransform)StatusRow.RenderTransform!).ScaleY = 0.9;
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                ((ScaleTransform)StatusRow.RenderTransform!).ScaleX = 1.0;
                ((ScaleTransform)StatusRow.RenderTransform!).ScaleY = 1.0;
            }, Avalonia.Threading.DispatcherPriority.Render);
        }
    }
}