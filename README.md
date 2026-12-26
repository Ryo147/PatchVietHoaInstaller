# PatchVietHoaInstaller

Phần mềm cài đặt Patch Việt Hóa dành cho nhóm Dịch Những Năm 2000 (Dịch 2000s). Hỗ trợ cài đặt tự động, sao lưu file gốc và kiểm tra cập nhật cho các bản Việt hóa game do nhóm hoàn thành.

> **Lưu ý quan trọng:** Phần mềm này hoàn toàn miễn phí. Mọi chi phí phải bỏ ra để lấy phần mềm này đều là lừa đảo. Phần mềm được viết ra để phục vụ cộng đồng game thủ mong muốn chơi các bản Việt hóa chất lượng và không cồng kềnh khi cài đặt.

**Develop by Claude / Edit by Nhựa Inox (Ryo147)**


## Tính năng chính

- **Tự tìm thư mục cài đặt game** – Phần mềm tự động quét Registry và các đường dẫn phổ biến (Steam, thư mục cài đặt thủ công) để định vị game đã cài trên máy.
- **Cài đặt 1 click** – Chỉ cần chọn game và nhấn cài đặt, phần mềm sẽ tự động tải và áp dụng bản Việt hóa cho các game đã được nhóm hỗ trợ.
- **Sao lưu (Backup) file gốc** – Tự động backup các file bị ghi đè khi cài patch, giúp bạn dễ dàng khôi phục lại bản gốc khi cần gỡ bản Việt hóa.
- **Tối ưu dung lượng** – Sử dụng các phần mềm bên ngoài như Fluffy Mod Manager để áp dụng patch một cách tối ưu, giảm thiểu dung lượng tải về.
- **Kiểm tra cập nhật tự động** – Chạy nền dưới khay hệ thống (system tray) để kiểm tra xem có bản patch mới cho game nào không.
- **Hiển thị phiên bản game tương thích** – Cho biết rõ game của bạn có tương thích với bản patch hiện tại hay không trước khi cài đặt.
- **Hỗ trợ đa nền tảng** – Bắt đầu từ v4.0.0, phần mềm hỗ trợ cả Windows và Linux.
- **Giao diện dễ sử dụng** – Thiết kế trực quan với các tab Dự án, Thư viện, Cài đặt và Cập nhật.


## Hướng dẫn sử dụng

### Yêu cầu hệ thống

| Nền tảng | Yêu cầu tối thiểu |
|---|---|
| **Windows** | Windows 10 trở lên, .NET Runtime tương thích |
| **Linux** | Bất kỳ bản phân phối nào hỗ trợ .NET (Ubuntu, Fedora, Arch, ...). *Lưu ý: Bản Linux có thể còn lỗi do thiếu môi trường thử nghiệm.* |

### Cài đặt

1. Tải file cài đặt phù hợp với HĐH của bạn từ trang Releases (https://github.com/Ryo147/PatchVietHoaInstaller/releases).
   - **Windows:** `PatchVietHoaInstaller.exe`
   - **Linux:** `PatchVietHoaInstaller_linux-x64.zip`
2. Chạy file thực thi (trên Linux có thể cần cấp quyền execute: `chmod +x PatchVietHoaInstaller`).
3. Chọn game bạn muốn cài đặt bản Việt hóa từ danh sách.
4. Nhấn **Cài đặt** và chờ quá trình hoàn tất.

### Gỡ bản Việt hóa

Phần mềm hỗ trợ sao lưu file gốc trong quá trình cài patch. Bạn có thể dùng tính năng khôi phục để gỡ bản Việt hóa và trả lại trạng thái ban đầu của game.


## Độ an toàn

Do bộ cài có cơ chế can thiệp ghi đè file và truy cập Registry để tìm đường dẫn game, một số trình Antivirus có thể sẽ cảnh báo nhầm (False Positive).

Xem báo cáo chi tiết trên VirusTotal: [Windows](https://www.virustotal.com/gui/file/bf19593291b93b3ef76733c48d8b86f9443b3de5b81034d322d9af06a6572d27) | [Linux](https://www.virustotal.com/gui/file/b3b1c02617bdc0087f834a76876624154b3e0aa01c165699838b35ebf0f2564c)


## Phiên bản gần đây

### 4.4.4 (2026-12-26)

- Trang Cập nhật: mục Patch Việt hóa nay báo bản mới của từng game, có nút "Cập nhật" chuyển về Trang chủ với game đã chọn sẵn.
- Trang Cập nhật tự làm mới khi mở tab và khi kiểm tra nền tìm thấy bản mới; thêm nút "Kiểm tra lại".
- Bỏ biểu tượng cảm xúc ở trang Cập nhật.
- Script tự cập nhật trên Windows dừng sau khoảng 30 giây nếu không thay được file (trước đây có thể lặp mãi).
- Báo lỗi lên GitHub không còn kèm tên tài khoản Windows trong đường dẫn.
- Ghi file cài đặt an toàn khi mất điện giữa chừng.

### 4.4.3 (2026-12-15)

- Plague Inc: sao lưu file có sẵn trước khi cài, gỡ cài đặt sẽ khôi phục lại.
- Cài và gỡ từ chối symlink/junction nằm trong thư mục game.
- Chuyển thư mục tải tạm ra khỏi thư mục tạm dùng chung.
- Không cho chọn lại game khi đang cài Patch.
- Không cài Patch khi không lấy được hash xác thực từ GitHub (hết lượt gọi API hoặc mất mạng), thay vì bỏ qua bước kiểm tra.
- Siết kiểm tra tính xác thực của bộ cài và quy trình build. Bản Linux tạm chưa tự kiểm tra file.
- Cài dở dang (lỗi giữa chừng) vẫn lưu danh sách file đã chép, nên Gỡ cài đặt khôi phục được.
- Tự cập nhật nay yêu cầu chữ ký của người phát hành (ECDSA), nên chiếm được tài khoản GitHub cũng không giả được bản cập nhật.
- Sửa lỗi tự cập nhật không khởi động lại app khi đang bật "Thu nhỏ xuống khay" (app bị ẩn xuống khay thay vì thoát nên không thay được file).
- Ghi chú phát hành ở trang Cập nhật cao hơn và có thanh cuộn khi dài.
- Bỏ mã xác thực bản dựng (BuildAuthenticity) vì đã có chữ ký cập nhật, hết cảnh báo nhầm cho người tự build.
- Không chọn nhầm file chữ ký (.sig) làm bản cập nhật.
- Thêm bộ test tự động (chạy trong CI trên Linux), bỏ file build tự sinh khỏi git.

### 4.4.2 (2026-12-13)

- Sửa lỗi crash ở trang Cài đặt khi bật/tắt "Thu nhỏ xuống khay", "Tự kiểm tra Patch" hoặc đổi chu kỳ kiểm tra (khi tự kiểm tra đang tắt).
- Chặn các sự kiện Cài đặt chạy sớm lúc trang đang dựng.

### 4.4.1 (2026-12-12)

- Sửa trang Cập nhật hiển thị sai phiên bản Patch: nay đọc phiên bản thật đã cài trên máy thay vì số ghi sẵn trong app.

### 4.4.0 (2026-12-12)

- **Làm mới giao diện** theo phong cách Sci-Fi nhẹ: ảnh game tràn lên thanh tiêu đề, nền mờ theo ảnh game dùng chung cho mọi trang, màu nhấn đổi theo từng game, bo góc vuông hơn.
- Trang chủ: hiển thị tên người dịch / kỹ thuật của từng game, thanh tiến trình chia đoạn, bỏ nút "Đổi game" (đã có tab Dự án).
- Tab Dự án: thêm ô tìm kiếm và 3 kiểu xem (lưới ngang, danh sách, lưới vuông), có hiệu ứng chuyển kiểu xem và khung góc khi rê chuột; thêm dự án Devil May Cry 4 Special Edition (Dự kiến).
- Tab Cập nhật: thêm danh sách Patch Việt hóa từng game.
- Thêm hiệu ứng vào trang, thanh trượt mới và tùy chọn **Giảm chuyển động** trong Cài đặt.
- Sửa lỗi bấm Hủy khi cài/gỡ làm thanh tiến trình đứng yên và khóa nút; gỡ Việt hóa không còn đếm ngược 3 giây.
- Bỏ tùy chọn tự mở thư mục game sau khi cài.
- Publish Windows/Linux luôn ra một file duy nhất.

### 4.3.0 (2026-10-24)

- Thêm thời gian còn lại (ETA) khi tải Patch và tùy chọn giới hạn tốc độ tải.
- Tab Dự án chuyển sang dạng lưới thẻ với banner lớn, sửa banner bị mờ.
- Thêm quy ước đánh số phiên bản (VERSIONING.md).

### 4.2.0.1 (2026-08-04)

- Cập nhật danh sách phiên bản game/app được hỗ trợ.
- Chuẩn hóa chuỗi phiên bản ứng dụng sang định dạng 4 phần (x.y.z.w).

### 4.2.0 (2026-07-28)

- Cải thiện tính năng Kiểm tra phiên bản PatchVH.
- Sửa lỗi tải Patch sai hash trên Linux.
- Thêm tính năng thông báo native cho hệ điều hành.

### 4.1.0 (2026-07-27)

- Thêm tính năng chạy nền dưới khay hệ thống (system tray) để kiểm tra cập nhật Patch.
- Hiển thị phiên bản game tương thích.
- Thay đổi nhẹ phần văn bản hiển thị ở tab Dự án.

### 4.0.0 (2026-07-27)

- **Hỗ trợ thêm HĐH Linux** thông qua port sang Avalonia UI framework (cross-platform).
- *Lưu ý: Bản Linux có thể có lỗi hoặc bug vì không có môi trường thử nghiệm đầy đủ.*


## Tải về

Tải phiên bản mới nhất tại trang Releases (https://github.com/Ryo147/PatchVietHoaInstaller/releases).

| Nền tảng | File | Dung lượng (xấp xỉ) |
|---|---|---|
| Windows | PatchVietHoaInstaller.exe | ~74 MB |
| Linux | PatchVietHoaInstaller_linux-x64.zip | ~40 MB |


## Đóng góp & Phản hồi

Nếu bạn gặp lỗi hoặc có góp ý, vui lòng mở Issue trên GitHub: https://github.com/Ryo147/PatchVietHoaInstaller/issues


## Giấy phép

Dự án được phân phối theo giấy phép Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).


## DISCLAIMER

Nhóm mình chỉ là nhóm Việt hóa game nhỏ lẻ. Nên website và phần mềm đều là do Claude x GLM-5.2 lập trình. Nếu các bạn không vừa ý, mong các bạn thông cảm và góp ý nhẹ nhàng. Nhóm mình sẽ cố gắng cải thiện hơn trong tương lai
