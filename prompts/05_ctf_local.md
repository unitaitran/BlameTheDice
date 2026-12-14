# Bước 05 — Cướp cờ cục bộ và arena sáu vị trí


## Bối cảnh bắt buộc

Làm trong `D:\Saban`, Unity project ở `Game/`. Đọc `AGENTS.md`, `docs/MVP_RULES.md`, `docs/TECH_SPEC.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md` và code hiện có.

Chốt Unity/C#, Windows x86_64, backend **Mono**, tối đa **6 người tính cả host**. CTF là minigame duy nhất nhưng MVP vẫn có tuyển quân và chiến đấu PvP sa bàn. Chỉ làm bước này; dùng đúng API của editor/package đã khóa.

Triển khai code và cấu hình/scene/prefab thực tế cần thiết, không chỉ trả lời kế hoạch. Không giả định bước trước đã xong nếu trạng thái hoặc project không chứng minh. Khi có blocker, tiếp tục phần độc lập làm được và nêu chính xác việc còn cần; không tạo bằng chứng giả.

## Phụ thuộc

Bước 01–04 đã có hạ tầng; tạo bản DevCTF chạy cục bộ để kiểm tra luật.

## Yêu cầu triển khai

1. Tạo arena sân chơi placeholder với 6 vùng trả riêng, 3 điểm sinh cờ giữa, chướng ngại và ranh giới. Tạo prefab nhân vật học sinh và flag; dùng công cụ Editor tái lập.
2. Implement Input System cho di chuyển, nhặt và chạm theo MVP_RULES. CTF khác hẳn input điều khiển tổ quân; camera nhìn rõ sân và người chơi cục bộ.
3. Tạo flag state machine AtSpawn/Carried/Dropped/Respawning; đúng một carrier; 2 giây respawn sau trả, 10 giây trả cờ rơi, chặn chủ cũ nhặt 1 giây.
4. Chạm chỉ khi không mang cờ, có tầm/góc/cooldown; đối phương mang cờ rơi và khựng. Không damage hoặc loại nhân vật.
5. Tính thời hạn 60 giây, giao cờ về đúng vùng, bảng điểm và đồng hạng. Tạo debug harness điều khiển nhân vật thứ hai hoặc chạy input giả trong Dev scene; chưa gọi đó là bot sản phẩm.
6. Kiểm tra nhặt/trả/drop/regrab, cờ ngoài map, hết giờ khi đang mang và kết quả chỉ chốt một lần. Gỡ clean state để chạy minigame lần nữa.

## Điều kiện nghiệm thu

- Luật cờ chạy được không cần mạng, view tách được authority service.
- Không có tình huống hai người cùng sở hữu một flag hoặc cờ biến mất khỏi state.
- Scene và các tham chiếu prefab/input/camera đầy đủ.

## Ngoài phạm vi bước này

Không xây cả trận sa bàn, không thêm trò khác hoặc reward xe tăng.


## Bàn giao bước này

- Liệt kê thay đổi và cách mở/chạy kiểm tra ngắn gọn.
- Chạy compile/tests/check phù hợp nếu có Unity, ghi lệnh hoặc thao tác cùng kết quả thật trong `docs/verification/`.
- Ghi riêng `PASS`, `FAIL` và `NOT_RUN`; không đánh đồng viết xong với chạy xong.
- Cập nhật `docs/IMPLEMENTATION_STATUS.md` và `docs/DECISIONS.md` nếu có quyết định mới.
- Dừng sau bước hiện tại. Không tự làm prompt tiếp theo.
