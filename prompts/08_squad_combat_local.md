# Bước 08 — Chiến đấu tổ quân và mục tiêu bản cục bộ


## Bối cảnh bắt buộc

Làm trong `D:\Saban`, Unity project ở `Game/`. Đọc `AGENTS.md`, `docs/MVP_RULES.md`, `docs/TECH_SPEC.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md` và code hiện có.

Chốt Unity/C#, Windows x86_64, backend **Mono**, tối đa **6 người tính cả host**. CTF là minigame duy nhất nhưng MVP vẫn có tuyển quân và chiến đấu PvP sa bàn. Chỉ làm bước này; dùng đúng API của editor/package đã khóa.

Triển khai code và cấu hình/scene/prefab thực tế cần thiết, không chỉ trả lời kế hoạch. Không giả định bước trước đã xong nếu trạng thái hoặc project không chứng minh. Khi có blocker, tiếp tục phần độc lập làm được và nêu chính xác việc còn cần; không tạo bằng chứng giả.

## Phụ thuộc

Catalog/lifecycle đã có; bước này dùng DevCombat để ổn định luật trước khi network.

## Yêu cầu triển khai

1. Tạo squad prefab và view 2–4 lính placeholder, một state chiến thuật/tổ. Tạo bảng số đầu tiên cho 4 loại quân trong cấu hình, ghi DECISIONS và lý do tương đối.
2. Dựng map xám có NavMesh và vật cản, di chuyển/giữ/tấn công/rút, tầm nhìn/LOS, cooldown và damage có thể dự đoán. Trinh sát hữu ích về tầm nhìn; cối cần tầm nhìn phe mình và vùng tác động.
3. Implement suppression, Surrendered, capture 3 giây và hồi/giải cứu đơn giản. Chốt công thức thử trong DECISIONS, không thêm mô hình morale phức tạp.
4. Implement 3 mục tiêu: chiếm 5 giây, contested, giữ chủ khi rời, chốt +2 cuối vòng. Căn cứ bị raid theo tương tác 5 giây và bảo hộ toàn cục tới hết vòng.
5. Nối ledger điểm theo supply, cap 6, capture thay kill, proportional kill credit cửa sổ 10 giây; tách hạ bởi môi trường. Test các sequence có nhiều phe và reset vòng.
6. Tạo test harness điều khiển hai phe local để thử chiến đấu. Animation/VFX không quyết định hit; record nguyên nhân hạ/capture và chuyển unit lifecycle đúng.

## Điều kiện nghiệm thu

- Đủ 4 loại quân có vai trò nhìn thấy được và không cần networking để test luật.
- Không cộng cả kill và capture hoặc hơn một raid reward một căn cứ/vòng.
- Tổ không đi xuyên obstacle hoặc tự chiếm mục tiêu khi không đủ loại quân.

## Ngoài phạm vi bước này

Chưa hoàn thiện mỹ thuật, phá hủy tự do, xe tăng, thuyền hoặc chỉ huy.


## Bàn giao bước này

- Liệt kê thay đổi và cách mở/chạy kiểm tra ngắn gọn.
- Chạy compile/tests/check phù hợp nếu có Unity, ghi lệnh hoặc thao tác cùng kết quả thật trong `docs/verification/`.
- Ghi riêng `PASS`, `FAIL` và `NOT_RUN`; không đánh đồng viết xong với chạy xong.
- Cập nhật `docs/IMPLEMENTATION_STATUS.md` và `docs/DECISIONS.md` nếu có quyết định mới.
- Dừng sau bước hiện tại. Không tự làm prompt tiếp theo.
