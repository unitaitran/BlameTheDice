# Blame the Dice! / Gieo Xong Tính

Game sa bàn 3D cho 2–6 người và Chỉ minigame cho 2–8 người. Gieo xúc xắc, chọn đường, giao hàng và dùng vật dụng để lật kèo. Chơi thử với máy hoặc lập phòng LAN.

## Chơi

- Tạo phòng: gửi bạn bè IP và cổng hiển thị trong sảnh. Vào phòng: nhập IP và cổng của chủ phòng. Hai bên dùng cùng phiên bản game.
- **Chỉ minigame**: chủ phòng chọn chế độ trước khi mời ghế thứ 7 hoặc 8. Khi chơi LAN, mọi người chơi cùng lúc theo đếm ngược của phòng. Mỗi máy thấy phần chơi riêng; điểm và hạng hiện khi vòng kết thúc. Chơi chung một bàn phím vẫn lần lượt.
- Mỗi người chọn nhân vật và bấm **Sẵn sàng**. Chủ phòng chọn bố cục bản đồ, số vòng và chế độ **Sa bàn + minigame** hoặc **Chỉ minigame**.
- **Space** gieo xúc xắc. Khi đến ngã rẽ, giữ Shift rồi rê chuột nếu muốn xem điểm đến; bấm chọn như bình thường.
- **Ctrl** bật/tắt xem bản đồ tự do; **WASD** di chuyển camera. **Esc** mở cài đặt hoặc rời phòng.
- Khi tất cả đã đi, cả phòng chơi một **trò dân gian**: Nhảy dây, Kéo co, Ô ăn quan, Bịt mắt bắt dê hoặc Ném còn. Hạng minigame quyết định thứ tự đi ở vòng kế tiếp. Vòng cuối vẫn có minigame.

## Bản đồ hiện tại

**Điện Biên 1954** có 60 ô, với hai bố cục **Mường Thanh** và **Nậm Rốm** trên cùng thung lũng. Đây là sa bàn cách điệu, không phải bản đồ tái dựng lịch sử. Dừng đúng ô quà để nhận đồ; ô bom là hiệu ứng hư cấu mất một tim. Hết tim thì về điểm đầu, hồi đầy và giữ hàng đang chở.

**Bạch Đằng** là một sa bàn sông hư cấu, có 60 ô như Điện Biên nhưng hình và luật khác. Triều cao mở đường phà; triều thấp mở lối qua bãi. Các tuyến đê và cầu cố định vẫn đi được ở cả hai trạng thái. Nhận và đưa ba loại kiện hàng khác nhau về điểm giao của chợ; kiện trùng không được tính hai lần. Hai người chơi thì người đi lượt thứ hai bắt đầu với một kiện vải.

**Quảng Trị** lấy cảm hứng từ ký ức bên Thạch Hãn. Đây là bốn khu trưng bày hư cấu, không tái hiện trận đánh. Dừng đúng điểm tư liệu để nhận bản sao ảnh, ký họa hoặc bưu thiếp; nộp một bộ đủ ba loại ở bàn trưng bày. Mỗi vòng thứ ba trời mưa và đóng hai lối tắt thấp; đường vòng vẫn thông. Hết số vòng, ai nộp nhiều bộ nhất đứng đầu.

**Củ Chi** có một khu trưng bày cắt lớp đi được qua dốc. Đây không phải sơ đồ địa đạo thật. Thu thập ba loại thẻ rồi nộp tại bất kỳ bàn trưng bày nào. Bàn đang sáng cho thêm một dấu đèn để phân hạng khi ngang số bộ; bàn tối, quầy nhận thẻ và mọi tuyến đường vẫn mở.

## Phát triển

- Dùng Unity **6000.7.0f1** với mô-đun Windows Build Support (Mono).
- Mở thư mục `Game` bằng Unity Hub, rồi mở `Assets/_Saban/Scenes/SupplyBoard.unity`.
- Chạy **EditMode** và **PlayMode** trong Unity Test Runner.
- Build Windows 64-bit / Mono. Giữ file `BlameTheDice.exe` và thư mục dữ liệu đi kèm trong cùng thư mục.
- Build, cache Unity, nhật ký kiểm thử cục bộ và bản sao lưu không nằm trong repo.
