# Vào lại đúng lúc chọn lối

## Phản biện sau bản gợi ý lượt đầu

Kịch bản khôi phục thông thường, khôi phục sau khi đã thấy quà, và kiểm tra xác minh phòng đều đã đạt trên cùng một máy. Nhóm luật lưu ý việc làm lời mời dễ dùng không giúp nếu quay lại bị mất lựa chọn. Nhóm QA xác định ngã rẽ đang chờ là ca đáng kiểm nhất: bot hiện thay ngay khi Human=false. Nhóm giao diện chỉ ra rủi ro thứ hai: nếu máy đã chọn mà hai nút cũ vẫn hiển thị, người chơi sẽ tưởng game bỏ thao tác.

## Chốt và phạm vi

Giữ lựa chọn chỉ một khoảng ngắn, có giới hạn từ phía chủ phòng, không đặt lại bộ đếm khi mất kết nối nhiều lần. Quay lại sớm phải giữ đúng ghế, ô, bước và các lối; quay lại muộn hiện đúng kết quả phía máy chủ. Không dùng vật phẩm riêng hoặc nhận quà tùy chọn thay người chơi; không thay hiệu ứng bắt buộc của luật nếu không cần. Khi chủ phòng đóng hoặc hết hạn giữ ghế, không được vào nhầm ván hay giữ trận đứng. Không thêm nút vào lại trong LAN thường; chưa phát hành phần này.

## Nghiệm thu

- Hai tiến trình localhost, ngắt/vào lại tại cùng một ngã rẽ với một bước. Chọn đường khác với mặc định sau khi quay lại sớm, chỉ ghi một lần đáp. Vào muộn phải thấy đường mặc định đã được chốt, không thể mở lại thao tác cũ.
- Ca hết hạn dùng đồng hồ thật của bản phát triển; ca chủ rời dùng hành động Rời phòng thông thường.
- Chỉ người vừa quay lại có thể nhận lời nhắc ngắn sau khi máy chủ xác nhận đã tự chọn. Đây là UX vòng tiếp theo, không yêu cầu khi bài kiểm thử luật chưa đạt.
- Bằng chứng từ localhost không thay cho kiểm thử trên ít nhất hai máy khác nhau.

## Kết quả test ngã rẽ

Hai tiến trình trên một máy Windows, cùng bản phát triển R2: quay lại sớm giữ đúng ghế và đủ hai lối; người chơi đi ô 50 thay vì lối mặc định. Quay lại muộn giữ lối 5 đã chốt, không thể mở lại lựa chọn cũ. Hai ca đều chỉ đáp ô một lần và không tự dùng vật phẩm hay đặt bẫy. Unity: 237 EditMode và 18 PlayMode đạt, gồm tám ca mới về lối công khai, ván vượt lầy và hiệu ứng đáp ô. Ca chủ phòng rời đạt trên bản R1; R2 dùng để xác nhận lại cùng ca hết hạn.
