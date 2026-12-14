# Bước 04 — Phòng tối đa sáu người và ready


## Bối cảnh bắt buộc

Làm trong `D:\Saban`, Unity project ở `Game/`. Đọc `AGENTS.md`, `docs/MVP_RULES.md`, `docs/TECH_SPEC.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md` và code hiện có.

Chốt Unity/C#, Windows x86_64, backend **Mono**, tối đa **6 người tính cả host**. CTF là minigame duy nhất nhưng MVP vẫn có tuyển quân và chiến đấu PvP sa bàn. Chỉ làm bước này; dùng đúng API của editor/package đã khóa.

Triển khai code và cấu hình/scene/prefab thực tế cần thiết, không chỉ trả lời kế hoạch. Không giả định bước trước đã xong nếu trạng thái hoặc project không chứng minh. Khi có blocker, tiếp tục phần độc lập làm được và nêu chính xác việc còn cần; không tạo bằng chứng giả.

## Phụ thuộc

Bước 03 kết nối được ít nhất hai instance.

## Yêu cầu triển khai

1. Tạo roster tối đa 6 slot, host tính một slot. Hiển thị tên, màu/ký hiệu, kết nối và ready. MaxPlayers nằm trong rules; không đặt 6 client ngoài host.
2. Connection approval kiểm tra phiên bản protocol/content, pha Lobby, duplicate identity và tổng active+pending+reserved. Giữ chỗ nguyên tử để yêu cầu đồng thời không lọt người thứ 7.
3. Server cấp PlayerSlotId và reconnect token ngẫu nhiên; chỉ lưu/truyền token theo phạm vi cần thiết, không in log. Chưa cần hoàn tất rejoin nhưng chuẩn bị dữ liệu để bước 14 nối vào.
4. Start chỉ host thực hiện, cần tối thiểu 2 và mọi người active đã ready. Khóa roster khi bắt đầu, tạo MatchId/seed, chọn tập spawn cân bằng cho N và ánh xạ từng slot.
5. Tạo placeholder màn trận nhận roster/seed; người vào mới sau khi bắt đầu bị từ chối có lý do. Phòng kết thúc được về Lobby và reset ready.
6. Kiểm tra host+5 và lần join thứ 7, hai join đồng thời, người rời rồi thay slot ở Lobby, tên trùng và thao tác Start từ client thường. Nếu không chạy đủ instance, ghi số thực chạy.

## Điều kiện nghiệm thu

- Tổng slot không vượt 6; pending request không tạo lỗ vượt trần.
- Mỗi người có danh tính ổn định khác ClientId.
- Có bằng chứng Start/Ready/Reject hoạt động, không chỉ clamp giao diện.

## Ngoài phạm vi bước này

Chưa cho người mới vào giữa trận, chưa host migration hoặc spectator.


## Bàn giao bước này

- Liệt kê thay đổi và cách mở/chạy kiểm tra ngắn gọn.
- Chạy compile/tests/check phù hợp nếu có Unity, ghi lệnh hoặc thao tác cùng kết quả thật trong `docs/verification/`.
- Ghi riêng `PASS`, `FAIL` và `NOT_RUN`; không đánh đồng viết xong với chạy xong.
- Cập nhật `docs/IMPLEMENTATION_STATUS.md` và `docs/DECISIONS.md` nếu có quyết định mới.
- Dừng sau bước hiện tại. Không tự làm prompt tiếp theo.
