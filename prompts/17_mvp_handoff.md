# Bước 17 — Nghiệm thu MVP và hướng dẫn bước tiếp


## Bối cảnh bắt buộc

Làm trong `D:\Saban`, Unity project ở `Game/`. Đọc `AGENTS.md`, `docs/MVP_RULES.md`, `docs/TECH_SPEC.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md` và code hiện có.

Chốt Unity/C#, Windows x86_64, backend **Mono**, tối đa **6 người tính cả host**. CTF là minigame duy nhất nhưng MVP vẫn có tuyển quân và chiến đấu PvP sa bàn. Chỉ làm bước này; dùng đúng API của editor/package đã khóa.

Triển khai code và cấu hình/scene/prefab thực tế cần thiết, không chỉ trả lời kế hoạch. Không giả định bước trước đã xong nếu trạng thái hoặc project không chứng minh. Khi có blocker, tiếp tục phần độc lập làm được và nêu chính xác việc còn cần; không tạo bằng chứng giả.

## Phụ thuộc

Các bước 00–16 đã có trạng thái và evidence; không mặc định đều PASS.

## Yêu cầu triển khai

1. Đọc spec và repo cuối, lập đối chiếu từng yêu cầu: Unity/C#/Mono, tối đa 6 gồm host, một CTF minigame, tuyển quân hữu hạn, combat PvP và map Điện Biên Phủ.
2. Chạy smoke flow bằng build: vào phòng, CTF, nhận phiếu, draft, planning, battle, kết quả sáu vòng, chơi lại; dùng preset rút gọn trước rồi ít nhất một lượt timing chuẩn nếu có thể.
3. Đối chiếu những phần đã có implementation với phần đã thử; không đánh dấu 6 người PASS khi mới thử hai hoặc chỉ đọc code.
4. Tạo docs/MVP_HANDOFF.md gồm cách mở project/build, scene chính, thông số, architecture map, kiểm tra, known issues và blocker. Không chôn lỗi nghiêm trọng ở cuối một đoạn “hoàn tất”.
5. Cập nhật status cuối và danh sách việc tiếp theo theo ưu tiên: sửa blocker, cân bằng/đo hiệu năng, hoàn thiện art; sau đó mới các map/minigame/thẻ ngoài MVP.
6. Không code thêm tính năng phase sau trong bước nghiệm thu. Nếu phát hiện lỗi blocking có thể sửa gọn thì sửa và chạy lại; nếu lớn, ghi rõ yêu cầu chưa đạt.

## Điều kiện nghiệm thu

- Có ma trận yêu cầu/evidence/trạng thái giúp người dùng biết chính xác MVP đạt tới đâu.
- Hướng dẫn chạy không phụ thuộc người viết nhớ thao tác Inspector chưa ghi.
- Không còn claim build/test/số người đã thử trái với bằng chứng.

## Ngoài phạm vi bước này

Không tự phát hành, thêm asset lớn hoặc đổi luật cốt lõi để hợp thức hóa kết quả.


## Bàn giao bước này

- Liệt kê thay đổi và cách mở/chạy kiểm tra ngắn gọn.
- Chạy compile/tests/check phù hợp nếu có Unity, ghi lệnh hoặc thao tác cùng kết quả thật trong `docs/verification/`.
- Ghi riêng `PASS`, `FAIL` và `NOT_RUN`; không đánh đồng viết xong với chạy xong.
- Cập nhật `docs/IMPLEMENTATION_STATUS.md` và `docs/DECISIONS.md` nếu có quyết định mới.
- Dừng sau bước hiện tại. Không tự làm prompt tiếp theo.
