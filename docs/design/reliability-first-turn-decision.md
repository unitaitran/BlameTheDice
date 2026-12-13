# Lô tiếp theo · Giữ trận và lượt đầu dễ hiểu

**Phản biện.** Nhóm luật ưu tiên vào lại trận: một lần mất mạng có thể làm hỏng cả ván, và bản hiện tại không cho quay lại đúng ghế. Nhóm giao diện ưu tiên hướng dẫn ngay tại nút bấm: trước khi muốn chơi cùng bạn bè, người mới phải hiểu gieo ở đâu và chọn lối nào. Nhóm kiểm thử đề xuất làm gọn cả hai nhưng không chờ đủ máy vật lý mới viết các bài mô phỏng. Cả ba không chọn thêm map lúc này.

**Chốt sau khi Củ Chi qua kiểm tra khung hình:** thử giữ ghế và vào lại khi máy chủ LAN vẫn đang chạy; làm song song một gợi ý tại đúng nút trong lượt đầu. Chưa làm đổi chủ phòng, ghép phòng Internet hay chuyển lưu game. Người rớt mạng vẫn có thời gian giữ ghế, có thao tác tự động an toàn để trận không đứng; người quay lại nhận đúng vị trí và dữ liệu riêng. Không dùng tên hiển thị làm bằng chứng sở hữu ghế. Token chỉ có giá trị cho phòng và ghế được cấp, không nằm trong tóm tắt phòng.

**Nghiệm thu.** Qua ít nhất ba lần rớt mạng/vào lại ở ngã rẽ hoặc lúc nhận thưởng: không kẹt lượt, không vào nhầm ghế, không nhận thưởng lặp, không lộ đồ. Kiểm riêng lúc đang minigame 8 người và khi chủ phòng rời. Kết quả nhiều tiến trình trên cùng máy chỉ là hồi quy; trước khi nói đã thử LAN thật, cần chạy trên nhiều máy riêng. Gợi ý lượt đầu chỉ hiện cục bộ theo ngữ cảnh: gieo, chọn lối hoặc giao/nộp; tắt ngay khi thao tác và không chiếm màn hình. Test chuột và bàn phím, ưu tiên ngưỡng 4/5 người mới tự đi hết lượt đầu nếu có người chơi thử.

## Phản biện sau khi có nguyên mẫu

Nhóm luật muốn ưu tiên bảo toàn ván; nhóm UX chỉ ra rằng nếu ghép cả hai để phát hành thì việc chuẩn bị chứng chỉ làm chậm một cải thiện nhỏ mà người mới cần ngay. Nhóm đồ họa đồng ý giữ bản thử kết nối lại riêng nhưng phát hiện hai lỗi dễ hiểu nhầm: gợi ý che góc toàn cảnh, và khách LAN thường có thể tưởng rời phòng rồi vẫn quay lại được. Nhóm kiểm thử yêu cầu phân biệt vào lại đúng ghế khi chưa có hành động với bằng chứng ở ngã rẽ/lúc trao quà.

**Chốt:** kiểm tra và giao gợi ý lượt đầu với cảnh báo đúng ngữ cảnh. Phòng thử nghiệm mã hóa chạy riêng với chứng chỉ cục bộ; chưa quảng bá vào lại trận cho người chơi. Kể cả sau khi qua thử nghiệm trên một máy, cần cách xác minh lời mời đơn giản, thử trên nhiều máy và thử đúng lúc đang rẽ/nhận thưởng trước khi bật cho bản phát hành. Không gửi vé qua LAN không mã hóa. Giữ bản đã bàn giao cho tới khi có bản mới qua nghiệm thu.

## Bằng chứng trên một máy Windows

- Gợi ý gieo, chọn lối, giao gạo, nộp bộ thẻ và các trạng thái cần ẩn đều đạt ở 1920×1080 và 2560×1440. Gợi ý không can thiệp vào nút hoặc góc xem toàn cảnh.
- Hai tiến trình localhost: ngắt/vào lại qua DTLS ba lần, cùng ghế và không đổi lượt, điểm hay quyền xem vật phẩm.
- Ca hậu nhận quà: máy khách thấy kết quả trước khi rớt mạng. Sau khi vào lại còn đúng một quà chưa nhận, không phát sinh điểm và về đúng trạng thái. Chưa có bằng chứng ở quãng máy chủ đã nhận nhưng máy khách chưa thấy.
- Chưa thử trên các máy riêng, chưa phát hành cách mời người chơi hoặc vào lại trong LAN thường. Chưa thay quy tắc tự đi khi người chơi mất kết nối ở ngã rẽ.
