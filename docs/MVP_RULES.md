# Luật MVP — nguồn chuẩn cho các prompt

Các số dưới đây là thông số khởi đầu để triển khai và chơi thử. Đặt trong cấu hình thay vì rải literal trong code. Những thay đổi về 6 người và chỉ một minigame ở đây thay cho thông số cũ.

## 1. Người chơi, pha và thắng thua

- 2–6 người thật, gồm host; không spectator, không bot trong MVP. Luôn cấp đủ 6 vị trí có thể dùng, chọn tập vị trí cân bằng theo số người thực tế.
- Chỉ bắt đầu khi mọi người đã ready, cùng protocol/content version. Chốt danh sách người chơi lúc bắt đầu.
- Ở phòng chờ, mỗi người chọn 1 trong 10 tướng (được trùng nhau). Chỉ đổi khi chưa ready; server duyệt. Tướng hiện chỉ là bản sắc hình ảnh và vai chiến trận, chưa có chỉ số (D021).
- Pha: Lobby, Briefing, CaptureTheFlag, Draft, Planning, Battle, RoundResults, FinalResults.
- Đồng hồ và mọi chuyển pha do server quyết định bằng timestamp chung. UI client không tự chạy luật theo countdown cục bộ.
- 6 vòng. Thời lượng lần lượt: Briefing 15s, CTF 60s, Draft tối đa 70s, Planning 45s, Battle 90s, Results 15s.
- Hết 6 vòng so điểm công trạng; hòa thì so số lần hoàn thành chiếm mục tiêu, rồi biên chế tổn thất thấp hơn; còn hòa thì đồng hạng.
- Tên hiển thị, cờ mang trong minigame và điểm công trạng là các dữ liệu khác nhau. Thắng minigame nhận phiếu; không trực tiếp cộng điểm công trạng.
- Quân sa bàn, vị trí, máu, chủ mục tiêu và công sự được giữ giữa các vòng. Mô phỏng sa bàn dừng trong pha ngoài Battle. Quân trong minigame là nhân vật khác, không thay thế tổ lính.

## 2. Cướp cờ — minigame duy nhất

- Arena sân chơi riêng, 6 khu trả cờ quanh rìa, 3 điểm sinh cờ ở giữa. Vùng trả của mỗi người gắn với slot ổn định; không đồng nhất với vị trí căn cứ trên sa bàn.
- 60 giây. Mỗi nhân vật mang tối đa một cờ. Đứng đủ gần cờ và bấm tương tác để lấy; server duyệt khoảng cách, trạng thái và tính duy nhất.
- Đưa cờ vào vùng trả của chính mình nhận 1 điểm minigame. Cờ rời người mang và xuất hiện lại tại điểm sinh sau 2 giây. Điểm minigame về 0 đầu mỗi vòng.
- Người **không mang cờ** có thể bấm chạm để đánh rơi cờ của đối thủ: tầm thử 1,25m, góc phía trước 90 độ, cooldown 1,2s. Người mang cờ không được chạm người khác. Giá trị đều cấu hình được.
- Chạm hợp lệ làm người mang rơi cờ tại vị trí hợp lệ gần nhất và khựng 0,8s. Chủ vừa làm rơi chưa được nhặt lại trong 1 giây. Không có sát thương hoặc loại người trong minigame.
- Cờ rơi không ai lấy trong 10 giây quay về điểm sinh. Nếu rơi ngoài arena, server đưa tới điểm hợp lệ gần nhất; nếu không có thì về điểm sinh.
- Tốc độ thử 4,5m/s khi không mang và 3,8m/s khi mang; server giới hạn vector input, không nhận vị trí khai báo từ client làm sự thật.
- Cờ không thể đồng thời thuộc hai người. Các tương tác cùng tick phân xử bằng thứ tự server nhận hợp lệ; ghi log người thắng thao tác.
- Trả cờ hợp lệ khi serverTime < phaseEndTime. Khi hết giờ, không cộng cờ đang mang và không nhận yêu cầu trễ. Điểm cuối do server chốt một lần.
- Người có cùng số cờ đồng hạng; không dùng ping hoặc thời gian gói tin làm tiêu chí phụ cho xếp hạng.
- Hoạt động cờ cleanup hết khi ra khỏi pha; không rơi điểm hoặc nhân vật minigame sang sa bàn.

## 3. Phiếu và lượt tuyển cho 6 người

| Vị trí xếp hạng | 1 | 2 | 3 | 4 | 5 | 6 |
|---|---|---|---|---|---|---|
| Phiếu nhận | 4 | 4 | 3 | 3 | 2 | 2 |

- Ít hơn 6 người dùng N vị trí đầu. Đồng hạng nhận floor(trung bình phần thưởng của các vị trí nhóm đó chiếm). Ví dụ 3 người đồng hạng đầu: floor((4+4+3)/3)=3 phiếu/người.
- Thứ tự trong nhóm đồng hạng theo danh sách slot đã trộn một lần bằng seed trận, xoay offset mỗi vòng. Không ưu tiên host; thuật toán xác định và kiểm tra được.
- Phiếu có thể giữ qua vòng, tối đa 6 sau trao thưởng. Không thu phiếu để trả quân. Phiếu không chuyển giữa người chơi.
- Hai lượt rắn theo thứ hạng: 1→2→...→N, rồi N→...→2→1. Mỗi lượt chọn đúng một tổ hoặc bỏ, tối đa 5 giây. Dành tối đa 10 giây cho hiển thị kết quả/đệm, tổng pha không vượt 70 giây.
- Giải quyết lượt sớm khi đã chọn/bỏ; mất kết nối hoặc hết giờ tự bỏ. Hết toàn bộ lượt có thể chuyển Planning sớm.
- Mua quân là giao dịch nguyên tử: đúng pha, đúng lượt, còn kho, đủ phiếu, đủ giới hạn, UnitId chưa có chủ khác. RequestId gửi lại không mua lần hai.

## 4. Kho quân và vòng đời

| Loại | Tổng khi 6 người | Giá phiếu | Biên chế |
|---|---:|---:|---:|
| Bộ binh | 24 | 1 | 1 |
| Trinh sát | 6 | 2 | 1 |
| Công binh | 6 | 2 | 1 |
| Cối | 6 | 3 | 2 |

- Với N người, kho là 4N bộ binh và N của mỗi loại khác. Tổng 7N tổ. Không tạo slot người ảo để nhận quân.
- Ban đầu mỗi phe có 2 bộ binh nền và 1 trinh sát, trừ từ tổng kho. Bộ binh nền có HomePlayerId cố định; các quân còn lại là quân bổ sung.
- Tối đa 6 tổ và 8 biên chế mỗi phe, gồm cả quân đã mua chờ đặt. Quân đang sửa/bị bắt không chiếm slot triển khai, nhưng vẫn là UnitId hiện có.
- Trạng thái: Available, PendingDeployment, Deployed, Surrendered, Captured, Repairing. Dữ liệu riêng lưu loại quân, chủ hiện tại, chủ nền, roundAvailable và mã trận.
- Bộ binh nền bị hạ hoặc bắt trở lại chủ ở Planning của vòng kế, tại vùng hợp lệ. Không vào kho chung. Không cấp bản sao nếu quân đó vẫn sống.
- Quân bổ sung mất ở vòng r trở lại kho Available ở Draft vòng r+2; không tự về chủ cũ, cần mua lại. Quân bị bắt dùng cùng lịch sau khi chốt điểm bắt ở Results vòng r.
- Trả quân còn sống chỉ tại căn cứ trong Draft, về kho, không hoàn phiếu; không được trả bộ binh nền. Không giao dịch giữa người chơi trong MVP.
- Mỗi UnitId chỉ tồn tại trong một trạng thái; mọi chuyển trạng thái do server. Chưa có quân chỉ huy riêng, xe tăng, thuyền hoặc tài nguyên đạn dược.

## 5. Tổ quân, bày trận và chiến đấu

- Mỗi tổ là một đơn vị mô phỏng, hiển thị 2–4 lính nhựa. 6 người tối đa 36 tổ; khởi đầu đo với tối đa 144 mô hình trang trí, không hứa hiệu năng trước benchmark.
- Bộ binh và công binh chiếm mục tiêu/bắt quân được. Trinh sát tầm nhìn lớn hơn. Cối gây hỏa lực vùng theo cấu hình, cần tầm nhìn phe mình; không bắn xuyên mọi vật cản.
- Các thuộc tính máu, tốc độ, tầm nhìn/bắn, nhịp bắn, sát thương, ảnh hưởng công sự đặt trong catalog. Chưa chốt giá trị chiến đấu trước prototype, người triển khai đề xuất bảng đầu tiên và ghi DECISIONS.
- Quân mới chỉ đặt trong vùng căn cứ hợp lệ ở Planning. Quân tiền tuyến giữ vị trí, không teleport về nhà. Quân chưa đặt khi hết Planning được đặt tự động ở điểm an toàn; nếu không có thì tiếp tục PendingDeployment, không mất phiếu/quân.
- Tư thế: tiến công, giữ vị trí, phục kích, hộ tống, rút lui. Ưu tiên triển khai đi/giữ/tấn công/rút trước, rồi thêm phục kích/hộ tống trong bước điều khiển.
- Chỉ chỉnh vị trí tăng viện trong Planning. Battle cho sửa lệnh, giới hạn thử 2 giây giữa hai lần đổi lệnh một tổ; không tạm dừng riêng.
- Lệnh phải có quyền sở hữu, đúng pha, đích hợp lệ và còn đường. Không cho client ra lệnh tổ khác. Input minigame vô hiệu ngoài CTF; input quân vô hiệu ngoài Planning/Battle theo chức năng.
- Sát thương có thể dự đoán, không chí mạng hoặc bắn trượt ngẫu nhiên MVP. Phá hủy/va chạm hình ảnh không quyết định kết quả gameplay.
- Tinh thần dùng mô hình thử đơn giản: bị sát thương tăng suppression, được yên hồi suppression; vượt ngưỡng thì Surrendered trong thời gian cấu hình. Không thêm hệ thống chỉ huy phức tạp.
- Tổ đầu hàng ngừng bắn. Bộ binh/công binh đối thủ tiếp nhận trong 3 giây liên tục tại phạm vi cấu hình; bị ngắt nếu rời phạm vi hoặc chịu sát thương. Được phe mình tiếp cận an toàn thì hồi phục theo luật ghi rõ trong bảng combat prototype.
- Bắt thành công chuyển Captured và rời mô phỏng. Chưa làm hộ tống tù binh trong MVP.

## 6. Mục tiêu và điểm công trạng

- 3 điểm kiểm soát trung lập. Bộ binh/công binh chiếm bằng hiện diện 5 giây; có phe đối địch đủ điều kiện trong vùng thì dừng, không chọn phe theo tick ngẫu nhiên.
- Khi đổi chủ, tiến trình cũ reset. Sau khi đã chiếm, giữ chủ khi quân rời đi. Vùng đang contested ở lúc chốt vòng không cho điểm.
- Giữ mục tiêu cuối Battle: 2 điểm/mục tiêu. Ghi riêng số lần hoàn thành chiếm để phân xử hòa.
- Hạ tổ: điểm bằng biên chế; bắt: biên chế+1 **thay** điểm hạ. Tổng điểm hạ/bắt tối đa 6 điểm/người/vòng.
- Chia điểm hạ cho các phe gây sát thương hợp lệ trong 10 giây cuối theo tỷ lệ sát thương thực; dùng số nguyên phần nghìn cho sổ điểm, không cộng cả sát thương vượt lượng máu còn lại.
- Captured không cộng thêm điểm hạ cho người gây sát thương. Mỗi UnitId chỉ tính một sự kiện hạ hoặc bắt trong vòng.
- Môi trường hạ quân không trao điểm hạ cho đối thủ. Ghi nguyên nhân để người chơi hiểu.
- Đột kích căn cứ: bộ binh/công binh tương tác trong vùng cờ căn cứ đối thủ liên tục 5 giây, bị ngắt bởi sát thương hoặc quân thủ đủ điều kiện có mặt. Thành công +5 điểm; mỗi căn cứ chỉ có một lần thưởng toàn trận đấu **trong mỗi vòng**, không phải mỗi kẻ tấn công một lần.
- Căn cứ đã bị đột kích được bảo hộ tới hết Battle hiện tại, vẫn cho quân chủ đi ra. Bản MVP chỉ triển khai quân mới ở Planning nên không cần thêm cơ chế tắt tăng viện giữa Battle.
- Battle hết giờ khóa lệnh; RoundResults dành tối đa 2 giây đầu để giải quyết hit đã lên lịch, rồi chốt điểm một lần. Cửa sổ này nằm trong 15 giây Results. Không nhận đòn mới trong Results.
- Đạn hình ảnh có thể là VFX; thời điểm hit do server lên lịch. Hit quá cửa sổ giải quyết phải có luật hủy nhất quán, không giữ giao dịch điểm lơ lửng.

## 7. Map Điện Biên Phủ và yếu tố may mắn

- Sa bàn chuyển thể: 6 căn cứ ngoại vi trên vùng an toàn, 3 mục tiêu trung tâm, tuyến hào, đường trống, điểm cao, hầm và một đoạn đường công binh có thể sửa.
- Hoán vị vị trí xuất phát bằng seed một lần đầu trận, không tự shuffle lại quân giữa vòng. Với 2–5 người chọn tập vị trí phân bố cân bằng.
- Mỗi vòng có 1 đợt oanh kích mẫu. Server chọn từ danh sách đã cân bằng bằng seed, công bố hành lang ở Briefing; trong Battle báo gần tác động ít nhất 12 giây, có thể tăng sau playtest.
- Không đánh vào căn cứ hoặc vùng đặt quân. Có đường rút/chỗ trú khả thi cho quân chậm. Không chọn vùng chỉ vì người nào đang dẫn điểm.
- Hầm/công sự giảm sát thương theo dữ liệu; công binh sửa điểm định sẵn. Trạng thái công sự theo các model dựng sẵn, không phá hủy địa hình tự do.
- Terrain thay đổi phải cập nhật đường đi. Nếu path mất hiệu lực, dừng ở vị trí hợp lệ và tìm lại; không teleport hoặc đi xuyên vật cản.
- Đây là game lính nhựa lấy cảm hứng lịch sử; không khẳng định bốn/sáu phe hay chu kỳ bom là diễn biến lịch sử nguyên bản.
- Vì chỉ có CTF nên MVP không bốc minigame. Thẻ chiến thuật và thủy triều ở map khác để phase sau.

## 8. Mất kết nối và khôi phục

- Lobby có slot active, pending approval, reserved reconnect. Tổng không vượt 6; reconnect hợp lệ lấy lại slot cũ.
- Chỉ vào mới ở Lobby. Trong trận chỉ cho người đã có mặt quay lại, dùng token ngẫu nhiên server cấp; tên và ClientId cũ không chứng minh danh tính.
- Khách mất kết nối giữ slot 60 giây. Quân tiếp tục lệnh cuối/giữ vị trí. CTF làm rơi cờ, dừng nhân vật; Draft tự bỏ lượt; không tự bốc/mua hộ.
- Hết thời gian thì đánh dấu rời trận, không cấp slot cho người mới trong trận. Bộ dữ liệu tổ quân vẫn được xử lý nhất quán; không chuyển quân của người đó cho ai khác.
- Host thoát kết thúc trận với thông báo. Không host migration và không dedicated server MVP.
- Mô hình host LAN phòng bạn bè không ngăn host gian lận. Không quảng cáo đây là nền tảng xếp hạng bảo đảm chống gian lận.
