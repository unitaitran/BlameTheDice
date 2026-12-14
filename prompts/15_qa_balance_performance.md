# Bước 15 — Kiểm tra luật, sáu người và hiệu năng


## Bối cảnh bắt buộc

Làm trong `D:\Saban`, Unity project ở `Game/`. Đọc `AGENTS.md`, `docs/MVP_RULES.md`, `docs/TECH_SPEC.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md` và code hiện có.

Chốt Unity/C#, Windows x86_64, backend **Mono**, tối đa **6 người tính cả host**. CTF là minigame duy nhất nhưng MVP vẫn có tuyển quân và chiến đấu PvP sa bàn. Chỉ làm bước này; dùng đúng API của editor/package đã khóa.

Triển khai code và cấu hình/scene/prefab thực tế cần thiết, không chỉ trả lời kế hoạch. Không giả định bước trước đã xong nếu trạng thái hoặc project không chứng minh. Khi có blocker, tiếp tục phần độc lập làm được và nêu chính xác việc còn cần; không tạo bằng chứng giả.

## Phụ thuộc

MVP end-to-end và recovery đã tích hợp; chưa tự nhận production-ready.

## Yêu cầu triển khai

1. Lập matrix test cho domain, network, phase, CTF, recruitment, map và recovery. Dùng test tự động cho invariant; manual integration cho UI và nhiều instance.
2. Chạy các case trọng yếu: tranh cùng flag, delivery deadline, mua trùng, 42 UnitIds khi N=6, sai sender, cap score, capture thay kill, một raid reward/target/round và scene transition.
3. Chạy host+5, từ chối người thứ 7, nhiều join đồng thời và reconnect. Ghi rõ bao nhiêu process/máy thực đã chạy; không dùng test mock kết luận LAN sáu máy đã đạt.
4. Chọn baseline machine và ghi CPU/GPU/RAM/resolution/editor/build. Profile tải 36 squad với tối đa 144 model phụ, cối, LOS, oanh kích và UI sáu người.
5. Đo frame time, GC, network bytes/second, độ trễ lệnh; tìm bottleneck bằng profiler trước khi tối ưu. Không thêm ECS, lockstep hoặc rewrite engine chỉ theo phỏng đoán.
6. Thu số cờ, vị trí spawn, chọn quân, điểm theo nguồn, mất quân do hazard và thời gian pha qua các trận. Chỉ sửa cân bằng có lý do và ghi phiên bản rules.
7. Tạo docs/verification/QA_REPORT.md và KNOWN_ISSUES.md với mức nghiêm trọng, cách tái hiện, PASS/FAIL/NOT_RUN. Sửa blocker trong phạm vi bước rồi chạy lại case bị ảnh hưởng.

## Điều kiện nghiệm thu

- Không còn lỗi đã biết gây nhân bản quân, cộng điểm sai hoặc kẹt phase mà vẫn báo PASS.
- Báo cáo phân biệt evidence tự động với thử nghiệm nhiều instance thực.
- Mục tiêu 1080p/60fps được đo hoặc ghi NOT_VERIFIED, không bịa cấu hình tối thiểu.

## Ngoài phạm vi bước này

Không viết test getter, tăng scope nội dung hoặc tuyên bố cân bằng hoàn hảo từ vài trận.


## Bàn giao bước này

- Liệt kê thay đổi và cách mở/chạy kiểm tra ngắn gọn.
- Chạy compile/tests/check phù hợp nếu có Unity, ghi lệnh hoặc thao tác cùng kết quả thật trong `docs/verification/`.
- Ghi riêng `PASS`, `FAIL` và `NOT_RUN`; không đánh đồng viết xong với chạy xong.
- Cập nhật `docs/IMPLEMENTATION_STATUS.md` và `docs/DECISIONS.md` nếu có quyết định mới.
- Dừng sau bước hiện tại. Không tự làm prompt tiếp theo.
