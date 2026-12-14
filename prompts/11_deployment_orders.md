# Bước 11 — Bày trận, camera và lệnh chiến thuật


## Bối cảnh bắt buộc

Làm trong `D:\Saban`, Unity project ở `Game/`. Đọc `AGENTS.md`, `docs/MVP_RULES.md`, `docs/TECH_SPEC.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md` và code hiện có.

Chốt Unity/C#, Windows x86_64, backend **Mono**, tối đa **6 người tính cả host**. CTF là minigame duy nhất nhưng MVP vẫn có tuyển quân và chiến đấu PvP sa bàn. Chỉ làm bước này; dùng đúng API của editor/package đã khóa.

Triển khai code và cấu hình/scene/prefab thực tế cần thiết, không chỉ trả lời kế hoạch. Không giả định bước trước đã xong nếu trạng thái hoặc project không chứng minh. Khi có blocker, tiếp tục phần độc lập làm được và nêu chính xác việc còn cần; không tạo bằng chứng giả.

## Phụ thuộc

Quân pending từ draft, combat và map 6 vị trí đã có.

## Yêu cầu triển khai

1. Implement Planning 45 giây: quân mới đặt trong vùng căn cứ, kiểm tra mặt đất/va chạm/giới hạn; mua pending đã tính slot. Quân đang tiền tuyến giữ vị trí, không cho kéo miễn phí về nhà.
2. Hết giờ tự đặt pending tại điểm hợp lệ an toàn; không có chỗ thì giữ pending sang lần sau, không mất tiền/UnitId. Bộ binh nền phục hồi dùng cùng validation.
3. Input System cho chọn đơn/khung, nhóm phím số, chuột phải di chuyển/tương tác, Shift queue và camera WASD/zoom/focus. Chặn click xuyên UI và input pha khác.
4. Hoàn thiện tư thế tiến công, giữ, phục kích, hộ tống và rút bằng hành vi đơn giản có mô tả rõ; lệnh được host kiểm tra, không cho client đọc kế hoạch kín của phe khác.
5. Vẽ đường preview, marker mục tiêu và lý do invalid: sai chủ, hết pha, bị chặn, không nhìn thấy hoặc gần vùng bom. Không cam kết đường an toàn nếu người chơi chọn tiếp tục vào hazard.
6. Kiểm tra giữ lựa chọn qua đổi phase, quân chết đang được chọn, nhóm gồm tổ khác phe, path đổi do sửa đường và camera 6 phe đọc rõ.

## Điều kiện nghiệm thu

- Pending quân triển khai không nhân bản và tiền tuyến không teleport.
- Một người có thể điều khiển toàn bộ lực lượng trong giới hạn bằng UI thật.
- Input CTF và input squad không kích hoạt chồng nhau.

## Ngoài phạm vi bước này

Không làm điều khiển tay cầm/split-screen hoặc vẽ đội hình tự do phức tạp.


## Bàn giao bước này

- Liệt kê thay đổi và cách mở/chạy kiểm tra ngắn gọn.
- Chạy compile/tests/check phù hợp nếu có Unity, ghi lệnh hoặc thao tác cùng kết quả thật trong `docs/verification/`.
- Ghi riêng `PASS`, `FAIL` và `NOT_RUN`; không đánh đồng viết xong với chạy xong.
- Cập nhật `docs/IMPLEMENTATION_STATUS.md` và `docs/DECISIONS.md` nếu có quyết định mới.
- Dừng sau bước hiện tại. Không tự làm prompt tiếp theo.
