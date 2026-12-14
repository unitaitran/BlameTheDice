# Bước 16 — Build Windows x64 dùng Mono và đóng gói


## Bối cảnh bắt buộc

Làm trong `D:\Saban`, Unity project ở `Game/`. Đọc `AGENTS.md`, `docs/MVP_RULES.md`, `docs/TECH_SPEC.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md` và code hiện có.

Chốt Unity/C#, Windows x86_64, backend **Mono**, tối đa **6 người tính cả host**. CTF là minigame duy nhất nhưng MVP vẫn có tuyển quân và chiến đấu PvP sa bàn. Chỉ làm bước này; dùng đúng API của editor/package đã khóa.

Triển khai code và cấu hình/scene/prefab thực tế cần thiết, không chỉ trả lời kế hoạch. Không giả định bước trước đã xong nếu trạng thái hoặc project không chứng minh. Khi có blocker, tiếp tục phần độc lập làm được và nêu chính xác việc còn cần; không tạo bằng chứng giả.

## Phụ thuộc

Bước 15 chỉ rõ tình trạng; build blocker đã sửa hoặc phải báo thất bại.

## Yêu cầu triển khai

1. Tạo Editor build entry point tái lập cho Windows x86_64. Dùng API backend đúng editor, kiểm tra Mono trước build và fail rõ nếu profile bị đổi; không suy luận backend từ tên folder.
2. Khóa scene list/profile, product/version và cấu hình development/release. Dựng vào Builds/Windows-Mono với cấu trúc thư mục đầy đủ; không ghi đè build người dùng đang cần mà không giữ bản riêng.
3. Chạy BuildPipeline, kiểm tra BuildReport thật; xuất build-info gồm commit nếu có, editor, package lock, target, backend và rules version. Không khẳng định build thành công nếu chỉ tạo script.
4. Kiểm tra thư mục player Mono theo phiên bản thực tế, chạy exe vào menu và host/join. Đóng gói cả output, không chỉ .exe hoặc chỉ managed DLL.
5. Tạo hướng dẫn PowerShell build dùng tham số -batchmode/-projectPath/-executeMethod/-logFile đúng đường dẫn editor đã xác minh và quoting Windows an toàn.
6. Tạo PLAYER_GUIDE.md: chạy game, host, join IP LAN/cổng, số người tối đa gồm host, minigame và flow. Mô tả network requirements; không tự sửa firewall và không nói LAN tương đương online Internet.
7. Lưu build log/smoke test. Nếu chưa có editor/module/license, bàn giao script và ghi BLOCKED; không cung cấp exe giả hoặc chuyển sang backend khác.

## Điều kiện nghiệm thu

- Có artifact thực hoặc blocker trung thực; backend được kiểm tra trước và đối chiếu output sau.
- Cả thư mục build được đóng gói và người dùng biết cách host/join.
- Build chạy ngoài Editor; kiểm tra chưa chạy phải ghi NOT_RUN.

## Ngoài phạm vi bước này

Không upload/publish Steam, cài SDK không cần thiết hoặc chuyển IL2CPP/CoreCLR.


## Bàn giao bước này

- Liệt kê thay đổi và cách mở/chạy kiểm tra ngắn gọn.
- Chạy compile/tests/check phù hợp nếu có Unity, ghi lệnh hoặc thao tác cùng kết quả thật trong `docs/verification/`.
- Ghi riêng `PASS`, `FAIL` và `NOT_RUN`; không đánh đồng viết xong với chạy xong.
- Cập nhật `docs/IMPLEMENTATION_STATUS.md` và `docs/DECISIONS.md` nếu có quyết định mới.
- Dừng sau bước hiện tại. Không tự làm prompt tiếp theo.
