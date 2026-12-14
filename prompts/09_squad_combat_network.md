# Bước 09 — Chiến đấu PvP authoritative cho sáu phe


## Bối cảnh bắt buộc

Làm trong `D:\Saban`, Unity project ở `Game/`. Đọc `AGENTS.md`, `docs/MVP_RULES.md`, `docs/TECH_SPEC.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md` và code hiện có.

Chốt Unity/C#, Windows x86_64, backend **Mono**, tối đa **6 người tính cả host**. CTF là minigame duy nhất nhưng MVP vẫn có tuyển quân và chiến đấu PvP sa bàn. Chỉ làm bước này; dùng đúng API của editor/package đã khóa.

Triển khai code và cấu hình/scene/prefab thực tế cần thiết, không chỉ trả lời kế hoạch. Không giả định bước trước đã xong nếu trạng thái hoặc project không chứng minh. Khi có blocker, tiếp tục phần độc lập làm được và nêu chính xác việc còn cần; không tạo bằng chứng giả.

## Phụ thuộc

Bước 08 có combat chạy cục bộ, bước 03–07 có session/roster/draft.

## Yêu cầu triển khai

1. Nối combat domain vào host authoritative; spawn/despawn view theo UnitId, không network riêng từng lính trang trí. Khách gửi order có sequence, server lấy sender từ metadata rồi xác thực slot và unit ownership.
2. Server mô phỏng path, hit, suppression, capture, mục tiêu và ledger; đồng bộ trạng thái/chuyển đổi cần thiết. Client không tự chốt kill qua collider hoặc animation.
3. Đồng bộ quân nhìn thấy theo từng phe. Quân ẩn không gửi vị trí cập nhật cho client đối phương; last-known marker nếu dùng phải đóng dấu thời gian và không lộ vị trí thật. Bảo toàn army view của chủ sở hữu.
4. Rate-limit/validate lệnh, reject sai pha, sai owner, đích không hợp lệ và lệnh quá hạn. Giới hạn sửa lệnh 2 giây/tổ theo server time, không dùng cooldown UI làm bảo vệ duy nhất.
5. Nối vòng đời deployed/captured/repairing với kho bước 07. Lưu combat state độc lập scene; có snapshot dùng cho quay lại sa bàn và rejoin sau này.
6. Kiểm tra host và ít nhất hai client khác phe: bắn cùng mục tiêu, giành điểm, bắt trước khi kill và giả mạo lệnh quân khác. Thử tải tối đa 36 squad nếu tài nguyên máy cho phép.

## Điều kiện nghiệm thu

- Khách không điều khiển quân phe khác, không tự tăng điểm hoặc làm nhiều bản sao squad.
- Các máy chốt cùng kết quả combat và chủ mục tiêu.
- Có phép kiểm tra dữ liệu quân ẩn thực sự không tới client không được biết; không chỉ tắt renderer.

## Ngoài phạm vi bước này

Không dùng deterministic lockstep hay full rollback nếu chưa có dữ liệu chứng minh cần; chưa host migration.


## Bàn giao bước này

- Liệt kê thay đổi và cách mở/chạy kiểm tra ngắn gọn.
- Chạy compile/tests/check phù hợp nếu có Unity, ghi lệnh hoặc thao tác cùng kết quả thật trong `docs/verification/`.
- Ghi riêng `PASS`, `FAIL` và `NOT_RUN`; không đánh đồng viết xong với chạy xong.
- Cập nhật `docs/IMPLEMENTATION_STATUS.md` và `docs/DECISIONS.md` nếu có quyết định mới.
- Dừng sau bước hiện tại. Không tự làm prompt tiếp theo.
