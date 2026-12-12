using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Avalonia.Controls.Primitives;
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
            SetView(settings.LibraryDefaultView);
        }

        private readonly List<GameListItem> _all = new();

        // Bỏ dấu để "dich" khớp "Dịch", "Resident" khớp mọi kiểu gõ.
        private static string Fold(string t) => new string(t.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray())
            .Replace('đ', 'd').Replace('Đ', 'D').ToLowerInvariant();

        private void TxtSearch_Changed(object? sender, TextChangedEventArgs e)
        {
            var q = Fold(TxtSearch.Text?.Trim() ?? "");
            var found = q.Length == 0 ? _all : _all.Where(i => Fold(i.Title).Contains(q) || Fold(i.Name).Contains(q)).ToList();
            GameList.ItemsSource = found;
            TxtEmpty.IsVisible = found.Count == 0;
        }

        private void View_Click(object? sender, RoutedEventArgs e)
        {
            if (sender is ToggleButton { Tag: string tag }) SetView(tag);
        }

        /// <summary>Đổi kiểu xem: lưới ngang (mặc định) / danh sách / lưới vuông 3 cột.</summary>
        private void SetView(string tag)
        {
            if (tag != "list" && tag != "square") tag = "grid";
            BtnViewGrid.IsChecked = tag == "grid";
            BtnViewList.IsChecked = tag == "list";
            BtnViewSquare.IsChecked = tag == "square";

            var key = tag == "list" ? "ListTpl" : tag == "square" ? "SquareTpl" : "GridTpl";
            GameList.ItemTemplate = (IDataTemplate)Resources[key]!;
            GameList.ItemsPanel = tag switch
            {
                // WrapPanel + ItemWidth = (rộng + 12)/3: 3 cột đều nhau, khe 12px (thẻ có lề 6px mỗi bên, panel lùi -6px), hàng sát nhau.
                "square" => new FuncTemplate<Panel?>(() => new WrapPanel { ItemWidth = SquareCellWidth(), Margin = new Thickness(-6, 0, -6, 0) }),
                "list" => new FuncTemplate<Panel?>(() => new StackPanel { Spacing = 8 }),
                _ => new FuncTemplate<Panel?>(() => new StackPanel { Spacing = 14 }),
            };
        }

        private double SquareCellWidth() => Math.Max(120, Math.Floor(((GameScroll?.Bounds.Width ?? 700) - 14 + 12) / 3));

        // Đổi cỡ cửa sổ: cập nhật độ rộng ô của lưới vuông.
        private void GameScroll_SizeChanged(object? sender, SizeChangedEventArgs e)
        {
            if (GameList.ItemsPanelRoot is WrapPanel { ItemWidth: > 0 } wp)
                wp.ItemWidth = SquareCellWidth();
        }

        private void BtnInstallGame_Click(object? sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: GameProfile profile })
                InstallRequested?.Invoke(profile);
        }
    }
}
