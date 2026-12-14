# Bước 02 — Luật domain, cấu hình và invariant


## Bối cảnh bắt buộc

Làm trong `D:\Saban`, Unity project ở `Game/`. Đọc `AGENTS.md`, `docs/MVP_RULES.md`, `docs/TECH_SPEC.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md` và code hiện có.

Chốt Unity/C#, Windows x86_64, backend **Mono**, tối đa **6 người tính cả host**. CTF là minigame duy nhất nhưng MVP vẫn có tuyển quân và chiến đấu PvP sa bàn. Chỉ làm bước này; dùng đúng API của editor/package đã khóa.

Triển khai code và cấu hình/scene/prefab thực tế cần thiết, không chỉ trả lời kế hoạch. Không giả định bước trước đã xong nếu trạng thái hoặc project không chứng minh. Khi có blocker, tiếp tục phần độc lập làm được và nêu chính xác việc còn cần; không tạo bằng chứng giả.

## Phụ thuộc

Bước 01 mở/compile được hoặc blocker đã ghi rõ.

## Yêu cầu triển khai

1. Tạo model thuần C# cho PlayerSlotId, UnitId, MatchId, RoundId, phase, roster, bank, unit lifecycle và ledger điểm. Dùng ID ổn định, không dùng NGO ClientId làm danh tính domain.
2. Tạo cấu hình MatchRules/UnitCatalog với thông số MVP_RULES: max 6, 6 vòng, timing, kho theo N, giá, biên chế và giới hạn. Không lặp các con số trong UI/network.
3. Implement khởi tạo kho 7N tổ, cấp 2 bộ binh nền + 1 trinh sát mỗi người, invariant một UnitId/một trạng thái và giới hạn 6 tổ/8 biên chế.
4. Implement tính thưởng CTF đồng hạng, thứ tự rắn và nhóm hòa xoay vòng; bank cap; các chuyển trạng thái phục hồi r+1/r+2. Chưa gọi networking hoặc UI trong core.
5. Thiết kế ledger điểm idempotent bằng EventId, phân biệt điểm minigame và công trạng, fixed-point cho chia điểm hạ quân; cấu hình trần hạ/bắt mỗi vòng.
6. Viết EditMode tests có ý nghĩa: N=2..6, kho không nhân bản, đồng hạng nhiều người, phiếu trần, thứ tự 12 lượt, request lặp và lịch phục hồi. Không thêm framework DI hoặc event bus tổng quát nếu chưa cần.

## Điều kiện nghiệm thu

- Core không phụ thuộc UI hoặc NetworkManager.
- Tests chứng minh trường hợp biên và chạy được bằng Unity Test Runner nếu có editor.
- Có một nguồn cấu hình thay vì hardcode 4/6 rải rác.

## Ngoài phạm vi bước này

Chưa dựng combat hoàn chỉnh, AI quân hay minigame view.


## Bàn giao bước này

- Liệt kê thay đổi và cách mở/chạy kiểm tra ngắn gọn.
- Chạy compile/tests/check phù hợp nếu có Unity, ghi lệnh hoặc thao tác cùng kết quả thật trong `docs/verification/`.
- Ghi riêng `PASS`, `FAIL` và `NOT_RUN`; không đánh đồng viết xong với chạy xong.
- Cập nhật `docs/IMPLEMENTATION_STATUS.md` và `docs/DECISIONS.md` nếu có quyết định mới.
- Dừng sau bước hiện tại. Không tự làm prompt tiếp theo.
