# Blame the Dice! / Gieo Xong Tính

Game sa bàn 3D cho 2–6 người. Gieo xúc xắc, chọn đường, giao hàng và dùng vật dụng để lật kèo. Chơi thử với máy hoặc lập phòng LAN.

## Chơi

- Tạo phòng: gửi bạn bè IP và cổng hiển thị trong sảnh. Vào phòng: nhập IP và cổng của chủ phòng. Hai bên dùng cùng phiên bản game.
- Mỗi người chọn nhân vật và bấm **Sẵn sàng**. Chủ phòng chọn bố cục bản đồ, số vòng và chế độ **Sa bàn + minigame** hoặc **Chỉ minigame**.
- **Space** gieo xúc xắc. Khi đến ngã rẽ, giữ Shift rồi rê chuột nếu muốn xem điểm đến; bấm chọn như bình thường.
- **Ctrl** bật/tắt xem bản đồ tự do; **WASD** di chuyển camera. **Esc** mở cài đặt hoặc rời phòng.
- **Trò dân gian** luân phiên: Nhảy dây, Kéo co, Ô ăn quan, Bịt mắt bắt dê và Ném còn. Bấm Sẵn sàng, rồi dùng Space hoặc chọn đáp án tùy trò.

## Bản đồ hiện tại

**Điện Biên 1954** có 60 ô, với hai bố cục **Mường Thanh** và **Nậm Rốm** trên cùng thung lũng. Đây là sa bàn cách điệu, không phải bản đồ tái dựng lịch sử. Dừng đúng ô quà để nhận đồ; ô bom là hiệu ứng hư cấu mất một tim. Hết tim thì về điểm đầu, hồi đầy và giữ hàng đang chở.

## Phát triển

- Dùng Unity **6000.7.0f1** với mô-đun Windows Build Support (Mono).
- Mở thư mục `Game` bằng Unity Hub, rồi mở `Assets/_Saban/Scenes/SupplyBoard.unity`.
- Chạy **EditMode** và **PlayMode** trong Unity Test Runner.
- Build Windows 64-bit / Mono. Giữ file `BlameTheDice.exe` và thư mục dữ liệu đi kèm trong cùng thư mục.
- Build, cache Unity, nhật ký kiểm thử cục bộ và bản sao lưu không nằm trong repo.
