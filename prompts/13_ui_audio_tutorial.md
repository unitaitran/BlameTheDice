# Bước 13 — UI tiếng Việt, hướng dẫn và phản hồi


## Bối cảnh bắt buộc

Làm trong `D:\Saban`, Unity project ở `Game/`. Đọc `AGENTS.md`, `docs/MVP_RULES.md`, `docs/TECH_SPEC.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md` và code hiện có.

Chốt Unity/C#, Windows x86_64, backend **Mono**, tối đa **6 người tính cả host**. CTF là minigame duy nhất nhưng MVP vẫn có tuyển quân và chiến đấu PvP sa bàn. Chỉ làm bước này; dùng đúng API của editor/package đã khóa.

Triển khai code và cấu hình/scene/prefab thực tế cần thiết, không chỉ trả lời kế hoạch. Không giả định bước trước đã xong nếu trạng thái hoặc project không chứng minh. Khi có blocker, tiếp tục phần độc lập làm được và nêu chính xác việc còn cần; không tạo bằng chứng giả.

## Phụ thuộc

Bước 12 đã có trận end-to-end, UI dev còn thô.

## Yêu cầu triển khai

1. Hoàn thiện màn chính/Lobby/Briefing/CTF/Draft/Planning/Battle/Results/FinalResults bằng uGUI/TextMeshPro và font có dấu. Không để người chơi cuối phải dùng console hoặc Inspector.
2. HUD cho 6 người đọc được: màu+kí hiệu phe, điểm, ngân phiếu, lượt draft, số tổ/biên chế, timer, cảnh báo, quân repair và vòng trở lại. Không cho UI tự thay đổi domain state.
3. Tạo onboarding ngắn đúng một minigame: đi, nhặt, trả và chạm; phần sa bàn chỉ chọn/di chuyển/chiếm/đọc bom. Có thể xem lại; không ép học mọi thuộc tính trong một màn.
4. Thêm âm báo placeholder hợp lệ, volume, cảnh báo bom có hình/phụ đề, giảm rung/chớp và cỡ UI. Không tải nhạc/asset không rõ quyền.
5. Bảng Results giải thích nguồn điểm, quân mất do đối thủ/môi trường, cap điểm và trường hợp hòa. Có thông báo lỗi join/full/version/host-left bằng ngôn ngữ người chơi.
6. Chỉ lưu cài đặt cục bộ cần thiết; không lưu session token vào log hoặc repository. Kiểm tra tương tác ở 1080p, cửa sổ nhỏ, tên dài và 6 người cùng xuất hiện.

## Điều kiện nghiệm thu

- Người mới có thể vào phòng, chơi, hiểu điểm và chơi lại bằng giao diện.
- Chữ tiếng Việt không mất glyph; các cảnh báo không chỉ dựa màu/âm thanh.
- Không còn OnGUI debug trong flow sản phẩm trừ chế độ development được tách rõ.

## Ngoài phạm vi bước này

Chưa hoàn thiện art thương mại, voice chat, cửa hàng hoặc account.


## Bàn giao bước này

- Liệt kê thay đổi và cách mở/chạy kiểm tra ngắn gọn.
- Chạy compile/tests/check phù hợp nếu có Unity, ghi lệnh hoặc thao tác cùng kết quả thật trong `docs/verification/`.
- Ghi riêng `PASS`, `FAIL` và `NOT_RUN`; không đánh đồng viết xong với chạy xong.
- Cập nhật `docs/IMPLEMENTATION_STATUS.md` và `docs/DECISIONS.md` nếu có quyết định mới.
- Dừng sau bước hiện tại. Không tự làm prompt tiếp theo.
