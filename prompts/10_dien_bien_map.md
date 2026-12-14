# Bước 10 — Sa bàn Điện Biên Phủ cho sáu vị trí


## Bối cảnh bắt buộc

Làm trong `D:\Saban`, Unity project ở `Game/`. Đọc `AGENTS.md`, `docs/MVP_RULES.md`, `docs/TECH_SPEC.md`, `docs/DECISIONS.md`, `docs/IMPLEMENTATION_STATUS.md` và code hiện có.

Chốt Unity/C#, Windows x86_64, backend **Mono**, tối đa **6 người tính cả host**. CTF là minigame duy nhất nhưng MVP vẫn có tuyển quân và chiến đấu PvP sa bàn. Chỉ làm bước này; dùng đúng API của editor/package đã khóa.

Triển khai code và cấu hình/scene/prefab thực tế cần thiết, không chỉ trả lời kế hoạch. Không giả định bước trước đã xong nếu trạng thái hoặc project không chứng minh. Khi có blocker, tiếp tục phần độc lập làm được và nêu chính xác việc còn cần; không tạo bằng chứng giả.

## Phụ thuộc

Combat và networking bước 08–09 chạy; thông số map theo MVP_RULES.

## Yêu cầu triển khai

1. Dựng scene sa bàn placeholder chuyển thể: 6 căn cứ ngoại vi, 3 mục tiêu, đường chính/phụ, tuyến hào, hầm trú, điểm cao và một đoạn đường công binh sửa. Giữ nhãn lịch sử đúng phạm vi chuyển thể.
2. Tạo dữ liệu spawn set theo N=2..6 và hoán vị theo match seed; so khoảng cách/đường đi tới mục tiêu. Không chỉ tắt hai slot trong bố cục 4 người cũ rồi gọi là cân bằng 6.
3. Implement MapRuleController server authoritative, chọn một hành lang oanh kích/vòng từ mẫu bằng seed, công bố ở Briefing; cảnh báo gần tác động ít nhất 12 giây trong Battle.
4. Tạo vùng công sự/hầm giảm sát thương và sửa đường bằng công binh, các trạng thái dựng sẵn; cập nhật navigation khi tuyến đổi. Căn cứ và deployment không nằm trong vùng oanh kích.
5. Lưu trạng thái map khi rời sang CTF, dừng clock/mô phỏng ngoài Battle, tiếp tục đúng khi quay lại; không reroll hành lang để né hậu quả hoặc gây hit hai lần.
6. Kiểm tra squad chậm có đường thoát, vào/ra hào sát giờ hit, nhiều client thấy cùng cảnh báo và sửa đường đồng thời. Ghi sơ đồ map và mẫu oanh kích trong docs/maps/DienBienPhu.md.

## Điều kiện nghiệm thu

- 6 căn cứ và các route hoạt động; không có căn cứ luôn bị đánh bom.
- Cảnh báo, thời điểm hit, công sự và path đúng trên host/client.
- Nguồn lịch sử và các thay đổi vì PvP được ghi, không mô tả bố cục 6 phe là trận thật.

## Ngoài phạm vi bước này

Không thêm Bạch Đằng, thủy triều, địa đạo hoặc mô phỏng địa hình phá hủy toàn phần.


## Bàn giao bước này

- Liệt kê thay đổi và cách mở/chạy kiểm tra ngắn gọn.
- Chạy compile/tests/check phù hợp nếu có Unity, ghi lệnh hoặc thao tác cùng kết quả thật trong `docs/verification/`.
- Ghi riêng `PASS`, `FAIL` và `NOT_RUN`; không đánh đồng viết xong với chạy xong.
- Cập nhật `docs/IMPLEMENTATION_STATUS.md` và `docs/DECISIONS.md` nếu có quyết định mới.
- Dừng sau bước hiện tại. Không tự làm prompt tiếp theo.
