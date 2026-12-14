# Bước 12 — Ghép trận sáu vòng từ Lobby tới kết quả


## Bối cảnh bắt buộc

Làm trong `D:\Saban`, Unity project ở `Game/`. Đọc `AGENTS.md`, `docs/MVP_RULES.md`, `docs/TECH_SPEC.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md` và code hiện có.

Chốt Unity/C#, Windows x86_64, backend **Mono**, tối đa **6 người tính cả host**. CTF là minigame duy nhất nhưng MVP vẫn có tuyển quân và chiến đấu PvP sa bàn. Chỉ làm bước này; dùng đúng API của editor/package đã khóa.

Triển khai code và cấu hình/scene/prefab thực tế cần thiết, không chỉ trả lời kế hoạch. Không giả định bước trước đã xong nếu trạng thái hoặc project không chứng minh. Khi có blocker, tiếp tục phần độc lập làm được và nêu chính xác việc còn cần; không tạo bằng chứng giả.

## Phụ thuộc

Bước 04–11 đã đủ các phần chính; đọc trạng thái kiểm tra trước khi tích hợp.

## Yêu cầu triển khai

1. Tạo MatchCoordinator server điều phối toàn flow trong PROJECT_BRIEF, vòng 1..6, phase timestamp và barrier scene load. Tối đa 6 người, không chỉ chạy demo ngắt quãng từng scene.
2. Nối Briefing→CTF→trao phiếu→Draft→Planning→Battle→Results. CTF luôn là minigame duy nhất. Chốt kết quả/trao thưởng idempotent với MatchId/RoundId.
3. Giữ roster, bank, UnitIds, vị trí/máu/tinh thần, chủ mục tiêu, map state và ledger qua chuyển scene. Không tạo roster hoặc quân khởi đầu lại mỗi vòng.
4. Battle hết giờ khóa lệnh; Results xử lý tối đa 2 giây đầu cho hit đã lên lịch rồi chốt điểm một lần. Timer Results vẫn tổng 15 giây; không để đạn stale bay sang CTF và cộng điểm.
5. Nối phục hồi bộ binh nền vòng kế và quân bổ sung r+2; reset các cờ per-round như raid protection, kill cap, CTF score. Giữ tổng công trạng.
6. Hết vòng 6 tính kết quả và tie-break đúng luật. Về Lobby reset state trận, giữ kết nối, ready=false; tạo MatchId/seed mới khi chơi lại.
7. Tạo preset developer timing ngắn để kiểm tra flow, không làm thay luật mặc định. Chạy ít nhất 2 trận rút gọn liên tiếp để phát hiện event đăng ký lặp/NetworkObject rò rỉ.

## Điều kiện nghiệm thu

- Chơi được trọn trận từ nút Start tới kết quả mà không dùng nút debug nhảy pha.
- Quân và state sa bàn không mất khi chuyển sang minigame.
- Không trao phiếu, tính điểm hoặc cấp quân khởi đầu hai lần khi đổi scene.

## Ngoài phạm vi bước này

Không thêm mode, map, thẻ chiến thuật hoặc chức năng online ngoài LAN.


## Bàn giao bước này

- Liệt kê thay đổi và cách mở/chạy kiểm tra ngắn gọn.
- Chạy compile/tests/check phù hợp nếu có Unity, ghi lệnh hoặc thao tác cùng kết quả thật trong `docs/verification/`.
- Ghi riêng `PASS`, `FAIL` và `NOT_RUN`; không đánh đồng viết xong với chạy xong.
- Cập nhật `docs/IMPLEMENTATION_STATUS.md` và `docs/DECISIONS.md` nếu có quyết định mới.
- Dừng sau bước hiện tại. Không tự làm prompt tiếp theo.
