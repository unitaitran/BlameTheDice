# Tiêu chí duyệt hình ảnh và UX của Sa bàn

Tài yêu cầu lấy chất lượng hình ảnh và bản đồ của [Pummel Party](https://store.steampowered.com/app/880940/Pummel_Party/) làm chuẩn tham chiếu. Giữ nhận diện và vật liệu riêng của Sa bàn, không sao chép models, textures, bố cục map hoặc UI của game tham chiếu. Không thay luật, thêm map hoặc tăng số người để đạt chuẩn hình ảnh.

- Map 3D đọc được ở camera chơi: các vùng chính tách sắc độ, mốc nhận diện có bóng/độ sâu, mô hình có hình khối sạch; chi tiết trang trí không che đường đi, người chơi hoặc mục tiêu.
- Hệ UI nhất quán: một hành động chính mỗi màn, phân cấp thông tin rõ, chữ Việt sắc nét và đủ tương phản. Thử 1280×720 và 1920×1080, cỡ chữ 100% và 110%, sáu tên gần giống nhau.
- Chuyển màn có nhịp nhẹ, không làm chậm thao tác hay ảnh hưởng thời gian server; vẫn đọc được cảnh báo nếu tắt âm, và không bỏ qua tùy chọn giảm chớp/chuyển động.
- Kiểm tra ảnh hoặc video player thật (Home, Lobby, CTF, Draft, sa bàn và tổng kết). Đối chiếu hiệu năng cùng cảnh, máy, độ phân giải trước/sau; ghi dung lượng build và nêu chi phí của tài sản lớn. Không coi ảnh trùng hash từ cửa sổ ẩn là bằng chứng.
- Nếu bản cuối chưa đạt, Tài yêu cầu GPT‑6.3 Astra làm lại đồ họa. Chưa bàn giao mốc này, không khẳng định model đã chạy. Giữ phạm vi sửa đồ họa tách khỏi luật và kết nối.

## Hướng riêng cho sa bàn Điện Biên Phủ
- Sáu căn cứ là sáu khoảng rừng thưa. Cây khung phía sau, mặt trước giữ thoáng; đường đất và dấu hướng đặt theo lối đi thật trong game. Đây là thiết kế đường đi hư cấu, không vẽ tuyến quân sự lịch sử.
- Điều khiển mặc định: nhấp trái chọn tổ, nhấp phải để đi/tương tác theo cơ chế hiện có. Di/thu phóng camera là trợ giúp. Chuyển nhóm, xếp lệnh và hộ tống xuống mục Phím nâng cao; không ép người mới học chúng.

Ảnh chính thức của [Rebuilt Games](https://www.rebuiltgames.com/home) là tham chiếu cho chất liệu 3D, ánh sáng và phân lớp mốc. Mô hình hiện vẫn cần một lượt art riêng: tăng hình khối tán cây/công trình, chất liệu đất và gỗ, chiều sâu của bìa rừng; không dùng chi tiết nhỏ làm lối đi khó đọc.

## Chuẩn desktop và hướng hình ảnh đã chốt sau đó

- Tiêu chuẩn chính là desktop toàn màn hình ở 1920×1080 và 2560×1440, tên dài tiếng Việt đọc được. 1280×720 là kiểm tra dự phòng, không dùng làm màn hình chốt thẩm mỹ.
- Ảnh Tài gửi là mốc chất lượng: thân/cành cây thật sự có cấu trúc, cỏ đá theo cụm, mặt đất và vật liệu có chiều sâu, ánh sáng định hướng và bóng có chủ đích. Không giữ viền đồ chơi, cây khối tròn và nền ô lặp làm nhận diện chính. Không sao chép mô hình, texture hoặc ảnh của bản tham chiếu.
- Tách rõ ba lớp: không gian chính để chơi; thông tin theo ngữ cảnh hoặc hiện tạm lúc cần; hướng dẫn, bảng chi tiết, phím phụ và tùy chỉnh vào Cài đặt. Không đẩy cảnh báo bắt buộc vào menu. Sắp lại Home, Lobby, CTF, Draft, Planning/Battle, Results và Settings trên một hệ phân cấp desktop.
- Giữ đường đi dễ đọc, các điểm giao lộ và căn cứ thấy rõ từ camera mặc định. Đồ trang trí không có collider trên đường chơi. Kiểm tra số mesh/material, bộ nhớ và FPS trước khi chấp nhận tăng độ chi tiết.
- Mốc đồ họa không làm dừng tự động ở mỗi prompt. Ghi bằng chứng từng bước; tiếp tục phần độc lập khi phép thử cần máy thứ hai hoặc người thử chưa thực hiện được. Không đóng thủ công phần chưa kiểm chứng.