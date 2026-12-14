# Bước 03 — Host/client LAN và server clock


## Bối cảnh bắt buộc

Làm trong `D:\Saban`, Unity project ở `Game/`. Đọc `AGENTS.md`, `docs/MVP_RULES.md`, `docs/TECH_SPEC.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md` và code hiện có.

Chốt Unity/C#, Windows x86_64, backend **Mono**, tối đa **6 người tính cả host**. CTF là minigame duy nhất nhưng MVP vẫn có tuyển quân và chiến đấu PvP sa bàn. Chỉ làm bước này; dùng đúng API của editor/package đã khóa.

Triển khai code và cấu hình/scene/prefab thực tế cần thiết, không chỉ trả lời kế hoạch. Không giả định bước trước đã xong nếu trạng thái hoặc project không chứng minh. Khi có blocker, tiếp tục phần độc lập làm được và nêu chính xác việc còn cần; không tạo bằng chứng giả.

## Phụ thuộc

Bước 01–02 đủ điều kiện chạy; core compile.

## Yêu cầu triển khai

1. Cài NGO và Unity Transport tương thích editor thực tế, ghi version; đọc API chính thức đúng bản trước khi viết RPC. Không trộn API legacy và API mới.
2. Tạo NetworkBootstrap/Session service cho Host, Join IP, Leave; cổng cấu hình, kiểm tra IP/port, lỗi có thông báo. Không tự sửa firewall/router.
3. Tạo scene hoặc panel DevNetwork đủ chạy hai instance. Host authoritative, client đọc snapshot mẫu và countdown từ server time; không gửi state qua mỗi frame bằng chuỗi JSON.
4. Đặt ranh giới sender validation: RPC lấy danh tính từ metadata; yêu cầu có RequestId/sequence. Tạo một thao tác domain mẫu có thể bị từ chối đúng pha/quyền, không tin PlayerId từ payload.
5. Chuyển scene bằng phương thức NGO đúng version và có bước chờ load xác nhận; tắt input cho tới khi server cho phép. Log session/phase ngắn, không log token.
6. Có hướng dẫn chạy host ở Editor + một build client và hai build độc lập; không coi chạy hai cửa sổ trên một PC là chứng minh hai mạng khác nhau.

## Điều kiện nghiệm thu

- Host và một client kết nối, thấy cùng state và thời điểm pha.
- Leave/shutdown rồi host lại không nhân đôi NetworkManager hoặc callback.
- Client gửi sai chủ hoặc lặp request bị server từ chối/không xử lý trùng.

## Ngoài phạm vi bước này

Chưa làm relay, account, lobby đầy đủ hoặc gameplay chiến đấu.


## Bàn giao bước này

- Liệt kê thay đổi và cách mở/chạy kiểm tra ngắn gọn.
- Chạy compile/tests/check phù hợp nếu có Unity, ghi lệnh hoặc thao tác cùng kết quả thật trong `docs/verification/`.
- Ghi riêng `PASS`, `FAIL` và `NOT_RUN`; không đánh đồng viết xong với chạy xong.
- Cập nhật `docs/IMPLEMENTATION_STATUS.md` và `docs/DECISIONS.md` nếu có quyết định mới.
- Dừng sau bước hiện tại. Không tự làm prompt tiếp theo.
