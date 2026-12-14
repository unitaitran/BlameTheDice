# Gợi ý thao tác đầu tiên

Đề xuất để thử trong Unity, chưa triển khai. Giúp người mới biết **bấm gì tiếp** mà không thêm hộp hướng dẫn hoặc đổi luật.

Một nhãn ngắn bên cạnh nút thật ở thanh hành động, không nhận chuột, không che quân hay cách bấm khác. Chỉ hiện cho người đang cầm lượt trên máy này. Không thêm phím, không gửi mạng, không dừng đồng hồ.

| Trạng thái | Neo vào | Nhãn |
| --- | --- | --- |
| Được gieo | Nút xúc xắc | **Space · Gieo** |
| Đang hiện số, đang đi hoặc tự dừng | Không | Để số trên đầu quân hiển thị trọn nhịp. |
| Ngã rẽ cần chọn | Giữa hai nút rẽ đang bật | **Chọn lối sáng**. Không chỉ định một hướng. |
| Có thể giao hoặc nộp | Nút hành động chính đang bật | **Giao gạo** / **Giao hàng** / **Nộp bộ thẻ** theo bản đồ. |

Dùng điều kiện thực của nút sau khi cập nhật HUD; nút nhận hàng không phải nút giao. Ẩn ngay khi gửi thao tác. Chỉ ghi đã học khi trò chơi xác nhận; mỗi loại gợi ý một lần, kể cả khi lần đầu gặp ở vòng sau. Khi cần, **Esc → Xem lại gợi ý** đặt lại riêng trên máy này, không gieo lại.

Ẩn khi đổi người, bấm Esc, xem bản đồ, rê chuột xem chú thích, chọn vật phẩm, vào minigame hoặc mất kết nối. Không lưu thông tin thẻ hay hàng riêng vào nhãn. Khi quay lại, xét trạng thái mới thay vì khôi phục nhãn cũ.

## Ba ca cần kiểm tra trong bản Unity chạy thật

1. Chơi thử mới: Space và nhấp chuột mỗi cách chỉ gieo một lần. Thấy rõ số trước khi đi; dừng ở ngã rẽ cho đến khi chọn. Lượt sau không lặp gợi ý đã học.
2. Trạm: thử kho nhận hàng, trạm giao đủ / thiếu hàng và bàn Củ Chi đủ / thiếu bộ. Nhãn chỉ xuất hiện khi giao được; cả bàn sáng lẫn bàn thường đều nhận đủ bộ.
3. Phòng 6 người, chơi chuyền máy, Esc và chế độ 8 người chỉ minigame: không lộ gợi ý người khác, không che nút, không nhận thao tác xuyên menu. Xem lại gợi ý không thay đổi lượt. Chụp 1280×720 và 1920×1080.
