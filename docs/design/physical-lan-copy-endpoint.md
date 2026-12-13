# Sao chép địa chỉ phòng LAN

**Phạm vi:** sảnh LAN thường, chỉ chủ phòng. Không đổi kết nối, quyền vào lại hoặc biểu mẫu của khách.

1. Trong sảnh, kiểm tra địa chỉ bên cạnh **Sao chép**. Nếu máy có hai địa chỉ, bấm **Đổi IP** để chọn địa chỉ của Wi‑Fi hoặc Ethernet đang dùng chung với máy khách. Không mặc định chọn địa chỉ VPN, máy ảo hoặc bộ điều hợp đang ngắt kết nối. Đối chiếu IPv4 của kết nối đang hoạt động trong Cài đặt mạng Windows khi chưa chắc chắn. Trò chơi không tự đoán tuyến nào đến được máy khách.
2. Chỉ khi chủ phòng bấm **Sao chép**, trò chơi mới ghi **một** địa chỉ dạng `IPv4:cổng` vào bộ nhớ tạm. Nhãn **Đã sao chép** hiện khoảng hai giây. Thao tác này không tự gửi lời mời. Nếu chỉ có địa chỉ nội bộ máy hoặc không có địa chỉ hợp lệ thì nút không hiện.
3. Khách chọn **Vào phòng**. Điền phần trước dấu `:` vào **IP chủ phòng**, phần sau vào **Cổng**. Kiểm tra cổng ngay cả khi ô đã có số mặc định. Biểu mẫu hiện **không** tự tách chuỗi khi dán nguyên vào một ô.

## Kiểm tra

- Đã kiểm tra 28 điều kiện bằng C# với dữ liệu giả và bộ nhớ tạm mô phỏng: một hoặc hai địa chỉ, thay đổi thứ tự chọn và làm mới, địa chỉ trùng, địa chỉ lỗi, cổng ngoài phạm vi, địa chỉ cũ mất hiệu lực, hết giờ thông báo, không hiện ở chế độ chơi với máy, khách hoặc phòng bảo mật. Không đọc hay ghi bộ nhớ tạm hệ thống. Biên dịch riêng Saban.UI bằng Roslyn đạt, không thay thế kiểm chứng Unity.
- Cần thử thủ công trên Windows: chủ phòng chọn từng địa chỉ, bấm sao chép, tự dán vào trình soạn thảo để xác nhận chỉ có một cặp IP và cổng. Chuyển IP rồi đợi hết thông báo; bấm sẵn sàng từ máy khác không làm mất lựa chọn còn hợp lệ. Thử trên hai máy vật lý cùng mạng, khách nhập hai ô riêng, vào đúng phòng và chơi hết một vòng. Kiểm tra thêm khi chỉ có một kết nối.
- Chỉ ghi kết quả đạt hoặc không đạt, loại kết nối và độ phân giải. Không đưa địa chỉ thực, nội dung bộ nhớ tạm hoặc dữ liệu mời vào ảnh và nhật ký công khai.

Bản LAN Ready R1 đã qua hai ảnh kiểm chứng trong Windows 1920×1080 và 2560×1440. Dùng địa chỉ TEST-NET và đầu ghi mô phỏng, không đọc hoặc ghi bộ nhớ tạm thật. Chưa thử hai máy.
