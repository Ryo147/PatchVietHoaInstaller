using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using System;
using System.Linq;

namespace VietHoaInstaller.Services
{
    /// <summary>
    /// Trạng thái giao diện dùng chung: "giảm chuyển động" và màu nhấn theo từng game.
    /// Màu nhấn đổi bằng cách sửa Color của chính các brush khai báo ở App.axaml (AccentBrush,
    /// AccentGradientBrush) — mọi nơi đang dùng StaticResource trỏ tới các brush này tự đổi theo,
    /// không cần gán lại từng control.
    /// </summary>
    public static class UiTheme
    {
        /// <summary>True = tắt hiệu ứng (đọc từ AppSettings.ReduceMotion lúc khởi động và khi đổi ở Cài đặt).</summary>
        public static bool ReduceMotion { get; set; }

        private static DispatcherTimer? _timer;
        private static Color _current = Color.Parse("#FF5A4A");

        public static void ApplyAccent(string hex)
        {
            if (Color.TryParse(hex, out var target))
                ApplyAccent(target);
        }

        public static void ApplyAccent(Color target)
        {
            _timer?.Stop();

            if (ReduceMotion)
            {
                SetNow(target);
                return;
            }

            var from = _current;
            int step = 0;
            const int steps = 12; // 12 x 25ms ~ 0,3 giây
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(25) };
            _timer.Tick += (_, _) =>
            {
                step++;
                SetNow(Lerp(from, target, step / (double)steps));
                if (step >= steps)
                    _timer?.Stop();
            };
            _timer.Start();
        }

        private static void SetNow(Color c)
        {
            _current = c;
            var res = Application.Current?.Resources;
            if (res == null) return;

            if (res.TryGetValue("AccentBrush", out var b) && b is SolidColorBrush solid)
                solid.Color = c;

            if (res.TryGetValue("AccentGradientBrush", out var g) && g is LinearGradientBrush grad && grad.GradientStops.Count >= 2)
            {
                grad.GradientStops[0].Color = c;
                grad.GradientStops[1].Color = Lighten(c);
            }
        }

        private static Color Lerp(Color a, Color b, double t)
            => Color.FromRgb(
                (byte)(a.R + (b.R - a.R) * t),
                (byte)(a.G + (b.G - a.G) * t),
                (byte)(a.B + (b.B - a.B) * t));

        /// <summary>Đầu sáng hơn của dải gradient nút chính (khớp tỉ lệ #FF5A4A -> #FF7A63 của bản cũ).</summary>
        private static Color Lighten(Color c)
            => Color.FromRgb(
                (byte)Math.Min(255, c.R + (255 - c.R) * 0.12),
                (byte)Math.Min(255, c.G + (255 - c.G) * 0.12),
                (byte)Math.Min(255, c.B + (255 - c.B) * 0.12));

        /// <summary>Tên (khóa) game đang chọn ở Trang chủ — Dự án dùng để viền màu nhấn quanh game này.</summary>
        public static string CurrentGameName { get; set; } = "";

        /// <summary>
        /// Hiệu ứng vào trang như bản HTML ("pin"): từng khối con của trang trượt từ trái 14px + hiện dần,
        /// lệch nhau 45ms. Không có khối con nào thì bỏ qua; bật "giảm chuyển động" thì không chạy.
        /// </summary>
        public static void StaggerIn(Control page)
        {
            if (ReduceMotion) return;

            Control? root = (page as UserControl)?.Content as Control;
            if (root is ScrollViewer sv) root = sv.Content as Control;
            if (root is not Panel panel || panel.Children.Count == 0) return;

            StaggerChildren(panel.Children.ToArray(), 45, -14, 0);
        }

        /// <summary>Cho từng control trượt từ (dx, dy) về chỗ cũ + hiện dần, lệch nhau stepMs (tổng không quá ~500ms).</summary>
        public static void StaggerChildren(Control[] kids, int stepMs, double dx, double dy)
        {
            if (ReduceMotion || kids.Length == 0) return;
            stepMs = Math.Max(8, Math.Min(stepMs, 450 / kids.Length));

            foreach (var k in kids)
            {
                k.Opacity = 0;
                var t = new TranslateTransform(dx, dy);
                t.Transitions = new Transitions
                {
                    new DoubleTransition { Property = TranslateTransform.XProperty, Duration = TimeSpan.FromMilliseconds(450), Easing = new CubicEaseOut() },
                    new DoubleTransition { Property = TranslateTransform.YProperty, Duration = TimeSpan.FromMilliseconds(450), Easing = new CubicEaseOut() },
                };
                k.RenderTransform = t;
                k.Transitions = new Transitions { new DoubleTransition { Property = Visual.OpacityProperty, Duration = TimeSpan.FromMilliseconds(450), Easing = new CubicEaseOut() } };
            }

            int i = 0;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(stepMs) };
            timer.Tick += (_, _) =>
            {
                if (i >= kids.Length) { timer.Stop(); return; }
                var k = kids[i++];
                k.Opacity = 1;
                if (k.RenderTransform is TranslateTransform tt) { tt.X = 0; tt.Y = 0; }
            };
            timer.Start();
        }
    }
}
