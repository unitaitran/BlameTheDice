# Bước 01 — Tạo Unity project và khóa target PC Mono


## Bối cảnh bắt buộc

Làm trong `D:\Saban`, Unity project ở `Game/`. Đọc `AGENTS.md`, `docs/MVP_RULES.md`, `docs/TECH_SPEC.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md` và code hiện có.

Chốt Unity/C#, Windows x86_64, backend **Mono**, tối đa **6 người tính cả host**. CTF là minigame duy nhất nhưng MVP vẫn có tuyển quân và chiến đấu PvP sa bàn. Chỉ làm bước này; dùng đúng API của editor/package đã khóa.

Triển khai code và cấu hình/scene/prefab thực tế cần thiết, không chỉ trả lời kế hoạch. Không giả định bước trước đã xong nếu trạng thái hoặc project không chứng minh. Khi có blocker, tiếp tục phần độc lập làm được và nêu chính xác việc còn cần; không tạo bằng chứng giả.

## Phụ thuộc

Bước 00 đã khảo sát. Có editor được xác minh hoặc project do người dùng tạo.

## Yêu cầu triển khai

1. Tạo/mở Unity URP project thật ở Game/, giữ tài liệu/prompt ngoài Assets. Nếu chỉ có thể tạo bằng Hub thủ công, cung cấp thao tác ngắn và ghi blocker; không tự coi thư mục .cs là project hoàn tất.
2. Khóa editor và package thực: URP, Input System, uGUI/TextMeshPro, Unity Test Framework trước; NGO/Navigation thêm khi tới bước cần. Ghi ProjectVersion, manifest, lockfile và DECISIONS.
3. Đặt Windows x86_64, Mono scripting backend và API compatibility theo TECH_SPEC. Bật runInBackground; không đổi sang IL2CPP để làm build qua.
4. Tạo cấu trúc Assets/_Saban, scene Bootstrap và DevSandbox, camera/ánh sáng/floor, EventSystem phù hợp Input System. Xử lý TextMeshPro essentials nếu bản editor yêu cầu, ghi rõ thao tác còn lại.
5. Tạo công cụ Editor dựng scaffold có thể chạy lại không phá tài sản người dùng. Có menu kiểm tra project target và tham chiếu thiếu; không viết scene YAML/GUID bằng tay.
6. Thêm .gitignore Unity đúng phạm vi, README cách mở, log vị trí scene và build settings/profile. Tách Editor khỏi runtime bằng thư mục/assembly phù hợp.

## Điều kiện nghiệm thu

- Editor mở project, scene mẫu Play được và không có lỗi compile đã biết.
- Kiểm tra cấu hình báo Windows64/Mono thật; báo chưa kiểm chứng nếu chưa chạy editor.
- Công cụ scaffold chạy hai lần không tạo bản sao lộn xộn.

## Ngoài phạm vi bước này

Không tạo lobby hoặc gameplay. Không cài plugin dịch vụ cloud.


## Bàn giao bước này

- Liệt kê thay đổi và cách mở/chạy kiểm tra ngắn gọn.
- Chạy compile/tests/check phù hợp nếu có Unity, ghi lệnh hoặc thao tác cùng kết quả thật trong `docs/verification/`.
- Ghi riêng `PASS`, `FAIL` và `NOT_RUN`; không đánh đồng viết xong với chạy xong.
- Cập nhật `docs/IMPLEMENTATION_STATUS.md` và `docs/DECISIONS.md` nếu có quyết định mới.
- Dừng sau bước hiện tại. Không tự làm prompt tiếp theo.
