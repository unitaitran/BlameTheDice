# Bước 06 — Cướp cờ cho hai đến sáu người qua mạng


## Bối cảnh bắt buộc

Làm trong `D:\Saban`, Unity project ở `Game/`. Đọc `AGENTS.md`, `docs/MVP_RULES.md`, `docs/TECH_SPEC.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md` và code hiện có.

Chốt Unity/C#, Windows x86_64, backend **Mono**, tối đa **6 người tính cả host**. CTF là minigame duy nhất nhưng MVP vẫn có tuyển quân và chiến đấu PvP sa bàn. Chỉ làm bước này; dùng đúng API của editor/package đã khóa.

Triển khai code và cấu hình/scene/prefab thực tế cần thiết, không chỉ trả lời kế hoạch. Không giả định bước trước đã xong nếu trạng thái hoặc project không chứng minh. Khi có blocker, tiếp tục phần độc lập làm được và nêu chính xác việc còn cần; không tạo bằng chứng giả.

## Phụ thuộc

Bước 03–05 chạy; dùng lobby và state machine hiện có.

## Yêu cầu triển khai

1. Spawn avatar cho roster 2–6 từ server, ánh xạ owner input đúng slot. Client gửi input/intent, server mô phỏng và kiểm tra tốc độ; nội suy hình ảnh, không tin transform client.
2. Chuyển nhặt/chạm/trả cờ thành command server validation theo khoảng cách, hướng, cooldown, pha và thời hạn. Carrier flag authoritative; không dùng local trigger tự cộng điểm.
3. Đồng bộ cờ đang mang/rơi/respawn, bảng điểm, server countdown và kết quả. Chuyển Carried atomically khi hai người nhặt cùng lúc; rate-limit input/request.
4. Xử lý tạm thời disconnect: dừng avatar, drop cờ ở điểm hợp lệ, không xóa điểm. Hệ thống kết quả xác định người hòa từ số cờ.
5. Load/cleanup arena đúng NGO scene lifecycle, sẵn sàng chạy CTF nhiều vòng liên tiếp. Lưu trận sa bàn domain độc lập; không giữ cờ stale qua lần chạy sau.
6. Test contention hai client, gửi lại cùng RequestId, thao tác sai avatar, trả sau deadline và host có input như client. Thử 6 instance nếu máy cho phép; ghi mức đã xác nhận.

## Điều kiện nghiệm thu

- Mọi máy thấy cùng số cờ và kết quả; client không tự sửa phiếu hoặc điểm.
- Không duplicate flag, gán nhầm avatar hoặc cộng điểm hai lần khi lag.
- Ba lần chạy CTF liên tiếp không giữ state vòng trước.

## Ngoài phạm vi bước này

Chưa nối draft hoàn chỉnh hoặc prediction phức tạp trước khi đo nhu cầu.


## Bàn giao bước này

- Liệt kê thay đổi và cách mở/chạy kiểm tra ngắn gọn.
- Chạy compile/tests/check phù hợp nếu có Unity, ghi lệnh hoặc thao tác cùng kết quả thật trong `docs/verification/`.
- Ghi riêng `PASS`, `FAIL` và `NOT_RUN`; không đánh đồng viết xong với chạy xong.
- Cập nhật `docs/IMPLEMENTATION_STATUS.md` và `docs/DECISIONS.md` nếu có quyết định mới.
- Dừng sau bước hiện tại. Không tự làm prompt tiếp theo.
