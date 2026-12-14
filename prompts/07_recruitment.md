# Bước 07 — Chia phiếu và chọn quân hữu hạn cho sáu người


## Bối cảnh bắt buộc

Làm trong `D:\Saban`, Unity project ở `Game/`. Đọc `AGENTS.md`, `docs/MVP_RULES.md`, `docs/TECH_SPEC.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md` và code hiện có.

Chốt Unity/C#, Windows x86_64, backend **Mono**, tối đa **6 người tính cả host**. CTF là minigame duy nhất nhưng MVP vẫn có tuyển quân và chiến đấu PvP sa bàn. Chỉ làm bước này; dùng đúng API của editor/package đã khóa.

Triển khai code và cấu hình/scene/prefab thực tế cần thiết, không chỉ trả lời kế hoạch. Không giả định bước trước đã xong nếu trạng thái hoặc project không chứng minh. Khi có blocker, tiếp tục phần độc lập làm được và nêu chính xác việc còn cần; không tạo bằng chứng giả.

## Phụ thuộc

Core từ bước 02 và kết quả CTF authoritative bước 06.

## Yêu cầu triển khai

1. Server nhận kết quả CTF đúng một lần, tính phiếu 4/4/3/3/2/2 theo N và nhóm hòa, áp cap 6; ghi match/round để không trao lại khi reconnect hoặc event gửi lặp.
2. Tạo Draft coordinator với 2N lượt rắn, mỗi lượt 5 giây, tối đa pha 70 giây; bỏ lượt, timeout và người mất kết nối không làm kẹt phòng.
3. Tạo UI kho: còn bao nhiêu, giá, biên chế, tổ thuộc mình, tổ sửa và vòng về; xem trước rồi gửi yêu cầu mua. Server duyệt đúng lượt, tiền, kho và chỗ.
4. Đưa quân mua vào PendingDeployment, trừ tiền và giữ slot ngay; transaction idempotent. Trả quân bổ sung trong căn cứ theo luật, không hoàn phiếu và không trả bộ binh nền.
5. Nối lịch phục hồi đúng vòng, giữ UnitId khi về kho, không Instantiate domain mới để bù. Phân biệt unit domain với NetworkObject view.
6. Test giao dịch cạnh tranh, gửi lại, lượt quá hạn, hết biên chế, hết phiếu, hết kho, bank cap, mọi người đồng hạng và host không được ưu tiên tie.

## Điều kiện nghiệm thu

- Một roster 6 người có tối đa 12 lượt, chỉ server trừ phiếu.
- Tổng UnitId luôn 7N, khởi tạo 42 khi N=6; quân đã cấp trừ từ kho.
- Draft chạy xong và có snapshot quân tăng viện để bước sau dùng.

## Ngoài phạm vi bước này

Không spawn chiến đấu hoàn chỉnh hoặc thêm chợ/đổi quân giữa người chơi.


## Bàn giao bước này

- Liệt kê thay đổi và cách mở/chạy kiểm tra ngắn gọn.
- Chạy compile/tests/check phù hợp nếu có Unity, ghi lệnh hoặc thao tác cùng kết quả thật trong `docs/verification/`.
- Ghi riêng `PASS`, `FAIL` và `NOT_RUN`; không đánh đồng viết xong với chạy xong.
- Cập nhật `docs/IMPLEMENTATION_STATUS.md` và `docs/DECISIONS.md` nếu có quyết định mới.
- Dừng sau bước hiện tại. Không tự làm prompt tiếp theo.
