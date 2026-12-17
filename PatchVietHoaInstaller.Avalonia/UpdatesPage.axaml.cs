using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using System;
using System.Threading.Tasks;
using VietHoaInstaller.Models;
using VietHoaInstaller.Services;

namespace VietHoaInstaller
{
    public partial class UpdatesPage : UserControl
    {
        private const string AppUpdateOwner = "Ryo147";
        private const string AppUpdateRepo = "PatchVietHoaInstaller";

        private static string AppVersion => PlatformHelper.AppVersion;

        private GitHubReleaseAsset? _pendingAsset;
        private string? _pendingHash;
        private string _pendingTag = "";
        private string? _releaseUrl;

        /// <summary>Báo cho Shell (MainWindow) biết người dùng bấm "Cập nhật ngay", kèm asset + hash đã tìm sẵn.</summary>
        public event Action<GitHubReleaseAsset, string?, string>? UpdateNowRequested;

        public UpdatesPage()
        {
            InitializeComponent();
            TxtCurrentVersion.Text = $"Phiên bản hiện tại  v{AppVersion}";
            BuildPatchList();
            _ = LoadLatestReleaseAsync();
        }

        /// <summary>Danh sách game kèm trạng thái bản dịch (dữ liệu có sẵn trong GameCatalog, không gọi mạng).</summary>
        private void BuildPatchList()
        {
            bool first = true;
            var settings = SettingsManager.Load();
            foreach (var g in GameCatalog.All)
            {
                // Version patch phải là bản THẬT đã cài trên máy (manifest ghi lúc cài), không phải KnownPatchVersion
                // hardcode trong app (chỉ là mốc lúc build, hay lệch với bản thật) — cùng nguồn với update-checker.
                string installed = settings.GameFolders.TryGetValue(g.Name, out var folder)
                    ? PatchInstallerService.TryGetInstalledPatchVersion(folder, g.Name)
                    : "";
                string text = g.IsPlanned ? "Dự kiến"
                    : g.IsComingSoon ? (g.TranslationPercent > 0 ? $"Đang dịch {g.TranslationPercent}%" : "Đang thực hiện")
                    : installed != "" ? $"Đã cài · v{installed.TrimStart('v', 'V')}"
                    : "Chưa cài";
                string dot = g.IsComingSoon ? "#59FFFFFF" : installed != "" ? "#3EC486" : "#8CFFFFFF";

                var row = new Border { Classes = { "Row" } };
                if (first) row.Classes.Add("First");
                first = false;
                var left = new StackPanel { Spacing = 3 };
                left.Children.Add(new TextBlock { Text = g.Title, Foreground = Brushes.White, FontSize = 14 });
                var stat = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal };
                stat.Children.Add(new Avalonia.Controls.Shapes.Ellipse { Width = 8, Height = 8, Fill = new SolidColorBrush(Color.Parse(dot)), Margin = new Avalonia.Thickness(0, 0, 8, 0), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center });
                stat.Children.Add(new TextBlock { Text = text, Foreground = new SolidColorBrush(Color.Parse("#B8FFFFFF")), FontSize = 13 });
                left.Children.Add(stat);
                row.Child = left;
                PatchList.Children.Add(row);
            }
        }

        private async Task LoadLatestReleaseAsync()
        {
            var fetchResult = await GitHubReleaseService.GetLatestReleaseWithStatusAsync(AppUpdateOwner, AppUpdateRepo);
            var release = fetchResult.Release;

            if (release == null || string.IsNullOrWhiteSpace(release.TagName))
            {
                SetStatusDot("#59FFFFFF");
                TxtLatestStatus.Text = fetchResult.Status switch
                {
                    GitHubFetchStatus.RateLimited =>
                        "Đã đạt giới hạn số lần kiểm tra tới GitHub trong giờ này. Vui lòng thử lại sau ít phút.",
                    GitHubFetchStatus.NetworkError =>
                        "Không kết nối được tới GitHub — vui lòng kiểm tra lại kết nối mạng rồi thử lại.",
                    GitHubFetchStatus.NotFound =>
                        "Không tìm thấy bản phát hành nào trên GitHub cho app này.",
                    _ => "Không thể kiểm tra bản cập nhật lúc này. Vui lòng thử lại sau."
                };
                return;
            }

            bool isNewer = GitHubReleaseService.IsNewerVersion(AppVersion, release.TagName);

            if (isNewer)
            {
                SetStatusDot("#FF8A3D");
                TxtLatestStatus.Text = $"Có bản mới: {release.TagName}";
            }
            else
            {
                SetStatusDot("#3EC486");
                TxtLatestStatus.Text = $"Bạn đang dùng bản mới nhất ({release.TagName}).";
            }

            // Changelog ngắn thôi — chỉ hiện khi nhóm dịch có ghi chú, tránh chiếm nhiều chỗ khi trống.
            if (!string.IsNullOrWhiteSpace(release.Body))
            {
                TxtChangelog.Text = release.Body;
                TxtChangelog.IsVisible = true;
            }

            if (!string.IsNullOrWhiteSpace(release.HtmlUrl))
            {
                _releaseUrl = release.HtmlUrl;
                TxtOpenReleaseLink.IsVisible = true;
            }

            if (isNewer)
            {
                // GHI CHÚ PORT: bản WPF gốc chỉ tìm asset đuôi ".exe" — đúng cho Windows nhưng sẽ không
                // bao giờ khớp trên Linux (asset build cho Linux, nếu có, sẽ không có đuôi .exe). Vì repo
                // GitHub hiện tại chỉ publish file .exe (build Windows), tự-cập-nhật trên Linux sẽ luôn
                // rơi vào nhánh "tải thủ công qua link GitHub" bên dưới cho tới khi nhóm dịch build và
                // đính kèm thêm asset riêng cho Linux trong quy trình release.
                string assetHint = System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(
                    System.Runtime.InteropServices.OSPlatform.Windows) ? ".exe" : "linux";

                var asset = GitHubReleaseService.FindAsset(release, assetHint);
                if (asset != null)
                {
                    _pendingAsset = asset;
                    _pendingHash = GitHubReleaseService.ExtractSha256Hex(asset.Digest);
                    _pendingTag = release.TagName;
                    BtnUpdateNow.IsVisible = true;
                    BtnUpdateNow.IsEnabled = true;
                }
                else
                {
                    // Không có asset phù hợp với OS hiện tại -> không tự cập nhật được, chỉ còn cách tải thủ công qua link GitHub
                    TxtLatestStatus.Text += " (không thể tự cập nhật, vui lòng tải thủ công)";
                }
            }
        }

        private void SetStatusDot(string hexColor)
        {
            StatusDot.Fill = new SolidColorBrush(Color.Parse(hexColor));
        }

        private void BtnUpdateNow_Click(object? sender, RoutedEventArgs e)
        {
            if (_pendingAsset == null)
                return;

            UpdateNowRequested?.Invoke(_pendingAsset, _pendingHash, _pendingTag);
        }

        /// <summary>MainWindow gọi để báo tiến trình tải/cài trong lúc tự cập nhật.</summary>
        public void SetUpdateInProgress(string message)
        {
            BtnUpdateNow.IsEnabled = false;
            TxtLatestStatus.Text = $"🔄 {message}";
        }

        /// <summary>MainWindow gọi khi tự cập nhật thất bại — cho phép người dùng thử lại.</summary>
        public void SetUpdateFailed()
        {
            BtnUpdateNow.IsEnabled = true;
            TxtLatestStatus.Text = "Đã có bản cập nhật mới, nhưng lần tải vừa rồi thất bại.";
        }

        private void BtnOpenRelease_Click(object? sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(_releaseUrl))
                PlatformHelper.OpenUrlInBrowser(_releaseUrl);
        }
    }
}
