# Bàn giao đồ họa Sa bàn cho Astra

## Phạm vi chốt
- Dự án Unity 6000.7.0f1, Windows x64 Mono tại D:\Saban\Game. Tiếp tục từ cùng cây nguồn đang làm, không ghi đè ZIP Home hoặc các RC đã lưu. Giữ nội dung game và luật; không đổi mạng, cấu hình transport, protocol, collider gameplay hoặc A*.
- Mục tiêu của Tài: chất lượng dựng cảnh, vật liệu và ánh sáng kiểu Pummel Party nhưng nhận diện riêng, không chép asset. Cây có thân/cành/tán nhiều lớp, cỏ và đá bám địa hình, gỗ/đất/cầu có chất liệu rõ. Sáu căn cứ ở khoảng rừng thưa, đường ra nhìn ra ngay ở camera chơi. Ưu tiên game dễ nhìn và dễ thao tác, không thêm bảng đè lên map.
- Thi hành trước trên lối ra đông nam → ngã rẽ → mục tiêu, so cùng camera. Sau khi nhìn rõ và đo được thì áp dụng có chọn lọc cả sáu lối. Cảnh quan do người chơi nhìn thấy và hư cấu; không dùng để tái dựng chiến thuật hoặc địa hình quân sự thật.
- Bản thử trước nằm trong CombatFieldView.ValleyPreview.cs. Chỉ mở bằng cờ thử ở Development; không tự coi là bản đạt. Dẫn chứng và ảnh trong verification/landscape-preview/README.md. Nền đã liền mạch, nhưng tán cây còn nghèo hình khối, nền còn mềm, props/công trình trống và cùng kiểu.
- Màn chính và phòng chờ đã thống nhất xanh rừng, vàng đất, chữ ngà. Không làm xấu chữ tiếng Việt hay đụng luồng Tìm phòng/Tạo phòng. Mục tiêu 1920×1080 và 2560×1440 hoặc màn thật 2560×1600. Giữ UI mặc định gọn và tùy chọn giảm chuyển động.
- Ưu tiên asset gốc. Nếu cần tái sử dụng asset, ghi nguồn/giấy phép tọa độ và dung lượng rõ; không bổ sung package hoặc cài công cụ. Đo render/độ trễ bắt đầu và dung lượng trước/sau cùng điều kiện. Gửi ảnh thực từ player với camera chơi, không dùng cap đen hoặc chỉ có render điện ảnh.
- Phần nghiệm thu thật cần người và máy vật lý. Phiếu gộp tại verification/LAN_PLAYTEST_SHEET.md. Không nói đã thử 6 máy nếu dùng 6 tiến trình trên một máy.
