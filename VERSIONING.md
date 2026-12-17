# Quy tắc tổ chức phiên bản — PatchVietHoaInstaller

Tài liệu này là quy ước duy nhất cho số phiên bản, tag và release của app. Các quy tắc bám theo code đang chạy (`GitHubReleaseService.IsNewerVersion`, `release.yml`), nên vi phạm sẽ làm app tự cập nhật sai.

## 1. Hai loại phiên bản, không trộn lẫn

| Loại | Là gì | Nơi lưu | Ví dụ |
|---|---|---|---|
| **Phiên bản app** | Chính bộ cài PatchVietHoaInstaller | `<Version>` trong `PatchVietHoaInstaller.Avalonia/VietHoaInstaller.csproj` + tag Git | `4.3.0` |
| **Phiên bản bản Việt hóa (patch game)** | File patch của từng game | Tên asset `..._v{version}.zip` ở repo patch của game đó | `PatchVH_P.I_v1.1.zip` → `1.1` |

Hai loại tăng số độc lập. Sửa bản dịch một game **không** làm tăng phiên bản app, và ngược lại.

## 2. Định dạng phiên bản app: `MAJOR.MINOR.PATCH` hoặc `MAJOR.MINOR.PATCH.DATA`

Chỉ dùng số, 3 hoặc 4 thành phần. Không dùng hậu tố (`-beta`, `-rc1`, `+build`).

> Lý do: app so sánh bằng `Version.TryParse`. Chuỗi có hậu tố không parse được, app quay về so sánh chuỗi thô và coi mọi chuỗi khác nhau là "có bản mới", khiến người dùng bị báo cập nhật sai.

Khi nào tăng số nào:

- **MAJOR**: thay đổi phá vỡ tương thích hoặc đổi lớn (đổi framework, định dạng `manifest.json`/settings không đọc được bản cũ, bỏ hỗ trợ một hệ điều hành).
- **MINOR**: thêm tính năng hoặc cải tiến nhìn thấy được (trang mới, tùy chọn mới, ETA/giới hạn tốc độ tải).
- **PATCH**: sửa lỗi hoặc chỉnh nhỏ trong code của app.
- **DATA (thành phần thứ 4)**: bản **không đổi gì về cấu trúc/code app**, chỉ cập nhật dự án Việt hóa (thêm game vào danh mục, cập nhật danh sách phiên bản game/app được hỗ trợ, đổi hash/liên kết patch). Ví dụ `4.2.0` → `4.2.0.1` → `4.2.0.2`.

Tăng số cao hơn thì reset các số thấp về 0 và bỏ thành phần DATA (`4.3.0.2` → `4.3.1` hoặc `4.4.0`). Bản chỉ có 3 thành phần hiểu là DATA = 0 (`4.3.0` = `4.3.0.0`).

### Cách app đọc phiên bản

Mọi nơi trong app (Giới thiệu, Trang chủ, Cập nhật, kiểm tra cập nhật ở khung chính, báo lỗi) đọc phiên bản qua một hàm chung `PlatformHelper.AppVersion`: trả `4.3.0` khi số thứ 4 bằng 0, trả `4.3.0.1` khi số thứ 4 lớn hơn 0. Không tự đọc `Version.ToString(n)` ở chỗ khác, vì cắt mất số thứ 4 sẽ khiến bản đang chạy `4.3.0.1` tự coi mình là `4.3.0`, còn tag `4.3.0.1` luôn lớn hơn, nên app báo "có bản mới" mãi dù đã cập nhật.

## 3. Nguồn sự thật và tag

- Số phiên bản **ghi ở một chỗ duy nhất**: `<Version>` trong csproj.
- Tag Git = đúng số đó, **không có chữ `v`**: `4.4.0` hoặc `4.4.0.1`. Workflow bắt tag dạng `*.*.*` (khớp cả 4 thành phần); app vẫn đọc được tag có `v`, nhưng ta thống nhất không dùng.
- Tên asset phát hành cố định, app updater phụ thuộc vào đây:
  - `PatchVietHoaInstaller_win-x64.exe`
  - `PatchVietHoaInstaller_linux-x64.zip`

## 4. Quy trình phát hành

1. Hoàn tất code trên `main`, build thử cả Windows và Linux.
2. Sửa `<Version>` trong csproj, commit riêng: `Bump version to 4.4.0`.
3. Push `main`.
4. Tạo và push tag: `git tag 4.4.0 && git push origin 4.4.0`.
5. Workflow `Build & Release PatchVietHoaInstaller` tự build 2 nền tảng và tạo GitHub Release kèm 2 asset.
6. Kiểm tra: tab Releases có đủ 2 asset; chạy bản cũ và xác nhận trang Cập nhật báo có bản mới.
7. Thêm mục mới vào "Phiên bản gần đây" trong README.

Lưu ý:

- **Chạy workflow bằng tay (`workflow_dispatch`) chỉ để build thử**, luôn fail ở bước tạo Release vì không có tag. Không dùng để phát hành.
- Bump csproj **trước** khi tag, nếu không file build ra mang số cũ.
- Tag trùng tên sẽ báo `already exists`. Không dùng lại số đã phát hành.

## 5. Tag và release đã phát hành là bất biến

- Không xóa hoặc di chuyển tag của bản đã có người tải.
- Bản lỗi thì **phát hành bản PATCH mới** (`4.4.0` lỗi → `4.4.1`), không ghi đè.
- Ngoại lệ duy nhất: tag vừa đẩy nhầm mà workflow chưa tạo Release (hoặc Release đã bị xóa). Khi đó mới xóa tag cũ rồi tạo lại.

## 6. Ghi chú phát hành (changelog)

Nội dung Release là thứ trang Cập nhật hiển thị cho người dùng, nên viết bằng tiếng Việt, ngắn, theo nhóm:

```
## Mới
- ...
## Cải thiện
- ...
## Sửa lỗi
- ...
```

Mỗi mục một dòng, nói việc người dùng thấy được, không nêu tên hàm hay file. Mục tương ứng cũng được chép vào README, phần "Phiên bản gần đây".

## 7. Nhánh và commit

- `main` luôn ở trạng thái build được. Việc lớn làm trên nhánh `feature/<tên-ngắn>`, sửa lỗi gấp trên `fix/<tên-ngắn>`.
- Tin nhắn commit: câu mệnh lệnh ngắn, tiếng Anh, ví dụ `Add download ETA and speed-limit setting`. Commit tăng version dùng đúng mẫu `Bump version to X.Y.Z`.
- Chỉ tag trên `main`.

## 8. Quy tắc cho patch game (Việt hóa)

- Tên asset theo quy ước `<Tên>_v{MAJOR.MINOR}.zip` (cho phép tới 4 thành phần số). App tách số bằng regex `_v(\d+(\.\d+){1,3})` ngay trước đuôi file.
- Tăng **MINOR** khi thêm/sửa nội dung dịch, **MAJOR** khi đổi cấu trúc file patch hoặc cách cài.
- Hash kỳ vọng (`ExpectedHash`) trong profile game phải cập nhật cùng lúc với asset mới, nếu không bước xác thực toàn vẹn sẽ từ chối file.

## 9. Danh sách kiểm tra trước khi tag

- [ ] `<Version>` trong csproj đã bump và đã push
- [ ] Số trong tag khớp csproj: 3 hoặc 4 phần, không có `v`, không có hậu tố- [ ] Build Windows + Linux đều qua
- [ ] Ghi chú phát hành đã soạn
- [ ] Không dùng lại số phiên bản cũ

## 10. Ký bản phát hành (bắt buộc để app tự cập nhật được)

App chỉ tự cập nhật khi file có chữ ký (`<tên asset>.sig`) khớp khoá công khai trong `Services/UpdateSignature.cs`. Khoá bí mật chỉ nằm trên máy bạn.

**Làm 1 lần:**
1. `dotnet run --project tools/ReleaseSigner -- keygen khoa-bi-mat.txt`
2. Dán dòng `public const string PublicKey = "..."` mà lệnh in ra vào `Services/UpdateSignature.cs`, commit, push.
3. Sao lưu `khoa-bi-mat.txt` ở 2 nơi an toàn (không commit, không gửi ai). Mất khoá thì người dùng cũ không tự cập nhật được nữa; lộ khoá thì phải đổi khoá và phát hành lại.

**Mỗi lần phát hành (sau khi push tag, CI tạo release xong):**
1. `gh release download <tag> -R Ryo147/PatchVietHoaInstaller -D dist`
2. `dotnet run --project tools/ReleaseSigner -- sign khoa-bi-mat.txt <tag> dist/PatchVietHoaInstaller_win-x64.exe dist/PatchVietHoaInstaller_linux-x64.zip`
3. `gh release upload <tag> dist/*.sig -R Ryo147/PatchVietHoaInstaller`

`<tag>` phải đúng chuỗi tag của release (ví dụ `4.4.3`). Trong lúc chưa có file `.sig`, app báo "chưa có chữ ký" và không tự cập nhật (người dùng vẫn tải tay được).
