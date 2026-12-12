using Avalonia.Controls;
using Avalonia.Interactivity;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Avalonia.Controls.Templates;
using VietHoaInstaller.Models;
using VietHoaInstaller.Services;

namespace VietHoaInstaller
{
    /// <summary>
    /// Trang liệt kê toàn bộ game trong GameCatalog. Trạng thái "Đã cài" được xác định qua thư mục đã
    /// ghi nhớ RIÊNG cho từng game (AppSettings.GameFolders) — nếu thư mục đó còn tồn tại và có
    /// manifest.json hợp lệ, coi là đã cài. Không có thư mục ghi nhớ (chưa từng cài qua tool này, hoặc
    /// cài ở máy khác) -> hiển thị "Hoàn thành" (khả dụng) như trước, không suy diễn sai.
    /// </summary>
    public partial class LibraryPage : UserControl
    {
        public event Action<GameProfile>? InstallRequested;

        public LibraryPage()
        {
            InitializeComponent();

            var settings = SettingsManager.Load();

            var items = GameCatalog.All
                .Select(profile =>
                {
                    settings.GameFolders.TryGetValue(profile.Name, out var rememberedFolder);
                    return new GameListItem(profile, rememberedFolder);
                })
                .ToList();

            _all = items;
            GameList.ItemsSource = items;
            var view = settings.LibraryDefaultView;
            CmbView.SelectedIndex = view == "list" ? 1 : view == "square" ? 2 : 0;
            ApplyView();

            int available = items.Count(i => i.CanInstall);
            int installed = items.Count(i => i.IsInstalled);
            int comingSoon = items.Count - available;
            TxtProjectCount.Text = comingSoon > 0
                ? $"{items.Count} dự án — {available} hoàn thành ({installed} đã cài), {comingSoon} đang thực hiện"
                : $"{items.Count} dự án hoàn thành ({installed} đã cài)";
        }

        private readonly List<GameListItem> _all = new();

        // Bỏ dấu để "dich" khớp "Dịch", "Resident" khớp mọi kiểu gõ.
        private static string Fold(string t) => new string(t.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray())
            .Replace('đ', 'd').Replace('Đ', 'D').ToLowerInvariant();

        private void TxtSearch_Changed(object? sender, TextChangedEventArgs e)
        {
            var q = Fold(TxtSearch.Text?.Trim() ?? "");
            GameList.ItemsSource = q.Length == 0 ? _all : _all.Where(i => Fold(i.Title).Contains(q) || Fold(i.Name).Contains(q)).ToList();
        }

        private void CmbView_Changed(object? sender, SelectionChangedEventArgs e) => ApplyView();

        private void ApplyView()
        {
            if (GameList == null || CmbView?.SelectedItem is not ComboBoxItem { Tag: string tag }) return;
            var key = tag == "list" ? "ListTpl" : tag == "square" ? "SquareTpl" : "GridTpl";
            GameList.ItemTemplate = (IDataTemplate)Resources[key]!;
            GameList.ItemsPanel = tag == "list"
                ? new FuncTemplate<Panel?>(() => new StackPanel())
                : new FuncTemplate<Panel?>(() => new WrapPanel());
        }

        private void BtnInstallGame_Click(object? sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: GameProfile profile })
                InstallRequested?.Invoke(profile);
        }
    }
}
