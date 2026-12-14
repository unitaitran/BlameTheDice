# Củ Chi · Quyết định sau phản biện

Luật chơi muốn giữ điểm riêng của đèn luân phiên, nhưng mô phỏng định hướng cho thấy bản nháp thưa và khóa quầy tối khiến chỉ khoảng 2–3% người chơi mô phỏng nộp được bộ. Đồ họa muốn tránh hai mặt sàn chồng nhau và dây tắt dài cắt đường; QA phản đối làm toàn mặt đất vì sẽ gần như chỉ đổi cảnh Quảng Trị.

**Chốt bản chơi đầu:** 60 ô trên không gian trưng bày hư cấu; một tuyến đi xuôi qua dốc rộng xuống phòng trưng bày mở mái rồi trở lên, luôn một mặt đi ở mỗi vị trí ngang. Không sao chép cấu trúc địa đạo thật. Các nhánh khác ngắn, không chồng nhau. Mọi quầy và bàn nộp tiếp tục hoạt động trong mọi pha đèn. Nộp một bộ ba thẻ ở bàn đang được chiếu thì nhận thêm dấu đèn công khai, dùng phân hạng khi bằng số bộ, không thêm bước bấm. Túi thẻ vẫn riêng; không có cơ chế tấn công ở khu trưng bày.

**Ngưỡng kiểm tra:** mọi ô đi tới được ở cả ba pha, các lựa chọn dẫn tới kết quả khác nhau trong 1–6 bước; mô phỏng 60 ván cho từng cỡ phòng 2/4/6, tất cả kết thúc, mục tiêu ít nhất một nửa người mô phỏng nộp bộ; thử 24 lần chọn đường và qua dốc ở 1080p/1440p, không che hẳn quân quá 150 ms, không để nóc bắt chuột. LAN phải đồng bộ đèn, album, dấu đèn, và không làm lộ thẻ của ghế khác. Nếu chưa đạt, chưa gọi là bản chơi hoàn chỉnh.

## Kiểm tra phần luật

Bản runtime dùng sáu nhánh ngắn 4→11, 13→20, 21→28, 32→39, 41→48, 50→57. Hai đoạn dốc nằm quanh ô 28–31 và 58–1. Không đổi liên kết trong ba pha đèn. Bản prototype riêng là tham chiếu thiết kế, không phải bố cục đưa nguyên xi vào Unity.

Trong bài chạy .NET, toàn bộ 180 ván mô phỏng chín vòng kết thúc. Người mô phỏng nộp được ít nhất một bộ: 69% với 2 người, 66% với 4 người, 73% với 6 người. Đây là kết quả CPU, không phải chơi thử với người thật.
