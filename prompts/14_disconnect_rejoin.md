# Bước 14 — Mất kết nối, slot dự phòng và quay lại trận


## Bối cảnh bắt buộc

Làm trong `D:\Saban`, Unity project ở `Game/`. Đọc `AGENTS.md`, `docs/MVP_RULES.md`, `docs/TECH_SPEC.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md` và code hiện có.

Chốt Unity/C#, Windows x86_64, backend **Mono**, tối đa **6 người tính cả host**. CTF là minigame duy nhất nhưng MVP vẫn có tuyển quân và chiến đấu PvP sa bàn. Chỉ làm bước này; dùng đúng API của editor/package đã khóa.

Triển khai code và cấu hình/scene/prefab thực tế cần thiết, không chỉ trả lời kế hoạch. Không giả định bước trước đã xong nếu trạng thái hoặc project không chứng minh. Khi có blocker, tiếp tục phần độc lập làm được và nêu chính xác việc còn cần; không tạo bằng chứng giả.

## Phụ thuộc

Roster/token được chuẩn bị ở bước 04, full flow đã chạy.

## Yêu cầu triển khai

1. Giữ slot 60 giây cho khách bị ngắt; token server-issued gắn match/slot, không tin display name hoặc ClientId cũ. Hợp lệ thì ánh xạ ClientId mới về slot hiện có, không tăng tổng người.
2. Cho rejoin vào phase hiện tại bằng snapshot có version, đồng bộ scene và clock rồi mới mở input. Không chạy lại StartMatch, trao phiếu hoặc spawn quân gốc.
3. Định nghĩa và implement hành vi theo pha: CTF drop cờ/dừng avatar, Draft tự pass khi đến lượt, Planning giữ lệnh, Battle theo lệnh cuối/giữ vị trí; không tự mua hộ.
4. Dọn pending approval khi timeout; tổng active+pending+reserved luôn ≤6. Người mới không vào giữa trận, kể cả có người đã bỏ; sau timeout đánh dấu departed với state quân nhất quán.
5. Host thoát kết thúc trận có thông báo và đưa khách về trạng thái có thể tạo/join phòng mới; không hứa host migration. Shutdown hủy callback, timer, view của đúng session.
6. Test rejoin trong CTF đang mang cờ, đang đến lượt Draft, chuyển scene và cuối Battle; token sai/hết hạn, một token hai connection, người thứ 7, reconnect sau FinalResults.

## Điều kiện nghiệm thu

- Rejoin lấy lại đúng phe/phiếu/quân/điểm, không nhận bản sao hoặc điểm thưởng lại.
- Server không vượt 6 slot kể cả lúc reconnect đồng thời với join mới.
- Host-left và shutdown không treo màn hoặc giữ cờ/mua quân đang chờ mãi.

## Ngoài phạm vi bước này

Không lưu/khôi phục trận sau khi host process chết; không cloud persistence.


## Bàn giao bước này

- Liệt kê thay đổi và cách mở/chạy kiểm tra ngắn gọn.
- Chạy compile/tests/check phù hợp nếu có Unity, ghi lệnh hoặc thao tác cùng kết quả thật trong `docs/verification/`.
- Ghi riêng `PASS`, `FAIL` và `NOT_RUN`; không đánh đồng viết xong với chạy xong.
- Cập nhật `docs/IMPLEMENTATION_STATUS.md` và `docs/DECISIONS.md` nếu có quyết định mới.
- Dừng sau bước hiện tại. Không tự làm prompt tiếp theo.
