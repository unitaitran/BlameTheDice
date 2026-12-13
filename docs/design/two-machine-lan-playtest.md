# Phiếu chơi thử LAN trên hai máy Windows

**Chưa chạy trên hai máy thật.** Một máy chạy hai tiến trình chỉ là kiểm tra cục bộ. Hai bài dưới đây độc lập: bài A kiểm tra bản phát hành thường; bài B chỉ kiểm tra bản dev DTLS có sẵn cấu hình. Không dùng kết quả của bài này thay bài kia.

## Chuẩn bị chung

- Hai PC thật, cùng mạng LAN tin cậy; một PC **chủ phòng**, một PC **khách**. Mỗi bài dùng cùng gói build trên cả hai máy, ghi mã bản/commit hoặc SHA-256 của gói, chế độ và bản đồ. Không dùng Tailscale, VPN, máy ảo hoặc hai phiên trên cùng một PC cho phiếu này.
- Ghi giờ địa phương bắt đầu và lấy **T+00:00** khi chủ phòng mở phòng; ghi **mm:ss** ở mỗi mốc. Chủ phòng giữ game và kết nối hoạt động suốt bài, trừ bước đóng chủ phòng cuối cùng.
- Dùng cấu hình tường lửa hiện có. Không tắt tường lửa, không mở cổng router, không đổi mạng hoặc quy tắc bảo mật để cố chạy. Nếu LAN bị chặn, ghi ‘Bị chặn’ và dừng bài. Chỉ ngắt mạng trên máy khách và chỉ khi không ảnh hưởng công việc khác đang chạy ở máy đó.

## A. Bản phát hành thường: vào phòng và chơi một vòng

1. Chủ phòng mở **Tạo phòng**; khách dùng IPv4 LAN và cổng của chủ phòng để **Vào phòng**. Ghi thời gian cả hai thấy đúng tên/nhân vật, trạng thái Sẵn sàng và cùng bản đồ, chế độ, số vòng.
2. Chơi một vòng board bình thường. Tại ngã rẽ, ghi tên người đang đi, số bước còn lại và hướng đã chọn. Kiểm tra hai máy thấy cùng kết quả di chuyển; máy không đến lượt không hiện túi đồ riêng của người kia.
3. Hoàn thành minigame, ghi điểm/hạng ở cả hai máy. Xác nhận vòng tiếp theo đi theo thứ tự hạng, không có lượt hoặc điểm bị tính hai lần.
4. Chủ phòng rời phòng bình thường. Khách trở lại luồng vào phòng, không kẹt màn hình. **Không kỳ vọng vào lại đúng ghế ở bản LAN thường.** Không dùng bản phát hành thường để chạy bài B.

## B. Dev DTLS đã được chuẩn bị: vào lại đúng ghế

**Điều kiện bắt buộc:** Nhóm phát triển cung cấp sẵn bản dev có thể mở phòng trên LAN thật, cấu hình DTLS cho máy chủ và lời mời chỉ chứa dữ liệu tin cậy công khai. Khách đối chiếu dấu vân tay đầy đủ với chủ phòng qua một kênh đã xác minh độc lập (ví dụ đối chiếu trực tiếp trên màn hình máy chủ, không lấy cả hai từ cùng một tin nhắn chưa xác minh). Không yêu cầu người chơi tự tạo hoặc gửi khóa riêng. Không hạ xuống LAN thường nếu xác minh lỗi. Nếu chỉ có công cụ thử ở `127.0.0.1` hoặc chưa có cấu hình tin cậy, ghi ‘Chưa chạy’, không tự thay bài.

1. Dùng lời mời đã xác minh để vào đúng phòng. Chụp/ghi ghế, vòng, điểm, vị trí, số bước còn lại và các hướng khi **máy khách đang tới lượt và vừa dừng ở ngã rẽ thật**. Chủ phòng không chọn hộ.
2. **Ngắt sớm, lần 1:** Tắt Wi‑Fi hoặc rút dây LAN **chỉ trên máy khách**, không thoát game. Ghi T ngắt vật lý và T chủ phòng nhận ra mất kết nối. Kết nối lại ngay khi chủ phòng ghi nhận, bấm **Vào lại** nếu giao diện yêu cầu. Nếu máy khách trở lại trước khi chủ phòng tự đi, phải đúng ghế, cùng số bước và hướng, không gieo lại; khách tự chọn một hướng. Nếu mạng quay lại quá chậm hoặc kết nối không rớt thật, đánh dấu lượt thử chưa đủ điều kiện và thử lại.
3. **Ngắt muộn, lần 2:** Chờ một ngã rẽ khác hoặc trận mới. Ngắt khách như trên; giữ mất kết nối đến khi chủ phòng thực sự cho quân đi tiếp theo lối hợp lệ mặc định. Mục tiêu kết nối lại khoảng **12–20 giây** kể từ lúc chủ phòng phát hiện rớt mạng, vẫn trong hạn giữ ghế **45 giây**. Vào lại phải đúng ghế và trạng thái **hiện tại**; không quay ngược ngã rẽ, không gieo lại, không tự tiêu đồ/nhận quà thêm. Ghi cả T tự đi và T nhận lại ghế. Có thể mất tối đa khoảng 10 giây để chủ phòng tự chọn, hoặc sớm hơn nếu giờ lượt cũ đã gần hết; lấy hành vi quan sát được làm mốc, không lấy thời điểm tắt Wi‑Fi.
4. **Điểm minigame:** Hoàn thành và ghi điểm/hạng ở hai máy. Nếu thử ngắt sau khi một điểm đã được xác nhận, khi trở lại chỉ thấy điểm đã chốt, không nộp lại hoặc cộng lần hai. Nếu muốn thử riêng chế độ chỉ minigame, lập một dòng riêng; không suy ra kết quả nhiều người từ hai PC.
5. **Hết hạn và chủ phòng đóng (chạy riêng, đóng host sau cùng):** Ở một lần rớt riêng, giữ khách offline **quá 45 giây kể từ khi host phát hiện**. Khi bật mạng lại, không thể giành lại ghế đã hết hạn, và trận trên host vẫn tiếp tục. Sau đó dùng phiên mới nếu cần để có khách hợp lệ, rồi chủ phòng đóng game bằng thao tác thường. Khách có thể còn thấy lời mời thử lại ngắn hạn trong lúc chưa phân biệt được mất mạng và đóng host, nhưng không được nhận ghế/ảnh chụp trạng thái mới; thất bại trả về luồng vào phòng, không chờ vô hạn. Không khởi động lại host để ‘giúp’ lượt thử này.

## Kết quả tối thiểu

| Bài / mốc | T host / T khách | Quan sát hai máy hoặc lỗi | Đạt / Lỗi / Chưa chạy |
| --- | --- | --- | --- |
| A: vào phòng → chọn đường → minigame → đóng | | | |
| B: xác minh lời mời, vào đúng phòng | | | |
| B: ngắt sớm ở ngã rẽ, giữ lựa chọn | | | |
| B: ngắt muộn ở ngã rẽ, không lùi trạng thái | | | |
| B: điểm/hạng minigame tính đúng một lần | | | |
| B: hết hạn không nhận lại ghế, host vẫn chơi | | | |
| B: host đóng, khách không có ghế mới và thoát chờ | | | |

**Dừng và ghi lại ngay** nếu sai ghế, lộ đồ/thẻ riêng của người khác, sai dấu vân tay hoặc tự hạ bảo mật, lặp lượt/điểm, trận đứng hoặc crash. Nếu không dựng được đúng điều kiện thì ghi ‘Chưa chạy’/‘Bị chặn’, đừng đánh dấu đạt. Ghi bản build, pha, thao tác trước lỗi và ảnh/log đã che IP, tên thật, lời mời và khóa. Hai PC không chứng minh sáu máy đồng thời, tám người, liên mạng hoặc khả năng chịu tải.
