# Bước 00 — Khảo sát điều kiện trước khi tạo dự án


## Bối cảnh bắt buộc

Làm trong `D:\Saban`, Unity project ở `Game/`. Đọc `AGENTS.md`, `docs/MVP_RULES.md`, `docs/TECH_SPEC.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md` và code hiện có.

Chốt Unity/C#, Windows x86_64, backend **Mono**, tối đa **6 người tính cả host**. CTF là minigame duy nhất nhưng MVP vẫn có tuyển quân và chiến đấu PvP sa bàn. Chỉ làm bước này; dùng đúng API của editor/package đã khóa.

Triển khai code và cấu hình/scene/prefab thực tế cần thiết, không chỉ trả lời kế hoạch. Không giả định bước trước đã xong nếu trạng thái hoặc project không chứng minh. Khi có blocker, tiếp tục phần độc lập làm được và nêu chính xác việc còn cần; không tạo bằng chứng giả.

## Phụ thuộc

Chưa cần Unity project. Không mặc định Unity đã cài hoặc D:\Saban trống.

## Yêu cầu triển khai

1. Đọc tài liệu nền, liệt kê nội dung D:\Saban và tìm project Unity đang có, AGENTS liên quan, thay đổi chưa lưu hoặc checkout có sẵn. Không ghi đè project.
2. Xác nhận rõ phạm vi: tối đa 6 người, chỉ một minigame CTF nhưng có tuyển quân và chiến đấu, target Windows Mono. Phát hiện thông số 4 người cũ nếu còn trong project.
3. Tìm Unity Hub/editor bằng đường dẫn và cấu hình thực tế, chỉ đọc. Xác định phiên bản, Windows build support, license có dùng được và khả năng chạy batchmode. Không tự cài hoặc tự xử lý đăng nhập/license.
4. Nếu chưa có editor, hoàn thành báo cáo preflight và hướng dẫn tạo project URP tại D:\Saban\Game bằng editor LTS hỗ trợ Mono. Chỉ hỏi đường dẫn/phiên bản khi thiếu thông tin thực sự ngăn bước tiếp theo.
5. Ghi docs/ENVIRONMENT.md gồm đường dẫn editor đã xác minh, phiên bản, module, lệnh dự kiến kiểm tra và blocker. Giữ dữ liệu cá nhân/secret ra ngoài log.
6. Đề xuất một patch Unity 6.3 LTS thực tế nếu khởi tạo mới; ghi quyết định là chưa khóa tới khi project được tạo/mở. Không tự nâng project nếu đã có phiên bản khác.

## Điều kiện nghiệm thu

- Có ENVIRONMENT.md phân biệt điều đã xác minh và điều chưa có.
- Biết dự án nào sẽ được sửa và bước 01 còn cần gì.
- Chưa cài software, đổi backend hoặc tạo project giả.

## Ngoài phạm vi bước này

Chưa làm gameplay, networking, cướp cờ hoặc tự chạy các prompt khác.


## Bàn giao bước này

- Liệt kê thay đổi và cách mở/chạy kiểm tra ngắn gọn.
- Chạy compile/tests/check phù hợp nếu có Unity, ghi lệnh hoặc thao tác cùng kết quả thật trong `docs/verification/`.
- Ghi riêng `PASS`, `FAIL` và `NOT_RUN`; không đánh đồng viết xong với chạy xong.
- Cập nhật `docs/IMPLEMENTATION_STATUS.md` và `docs/DECISIONS.md` nếu có quyết định mới.
- Dừng sau bước hiện tại. Không tự làm prompt tiếp theo.
