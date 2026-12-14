# Dự án và phạm vi MVP

Tên tạm: Sa bàn tuổi thơ. Nhóm học sinh chơi lính nhựa trên sa bàn lấy cảm hứng từ địa hình lịch sử Việt Nam. Các người chơi cạnh tranh trong minigame để tuyển quân hữu hạn rồi chỉ huy quân đánh nhau trực tiếp.

## Sản phẩm đầu tiên

- Windows x86_64, Unity/C#, scripting backend Mono.
- 2–6 người qua LAN/IP; target nghiệm thu tối đa 6 người, gồm host.
- Mỗi người một máy, bàn phím và chuột. Không split-screen.
- 6 vòng, điểm cao nhất thắng, không tung xúc xắc để di chuyển.
- Chỉ minigame Cướp cờ. Đây là pha nhân vật học sinh chạy và chạm; chiến đấu sa bàn là pha riêng điều khiển tổ lính.
- Map sa bàn duy nhất: Điện Biên Phủ chuyển thể PvP, 6 căn cứ ngoại vi và 3 mục tiêu trung lập.
- Quân: bộ binh, trinh sát, công binh, cối. Giới hạn mỗi phe 6 tổ và 8 biên chế.
- Dùng hình khối placeholder trước; hình ảnh hoàn chỉnh làm sau khi loop chơi được.

## Thay đổi rõ so với thiết kế trước

| Mục | MVP mới |
|---|---|
| Số người | Tối đa 6 thay vì 4 |
| Minigame | Chỉ cướp cờ, xuất hiện mỗi vòng |
| Tuyển quân | 12 lượt tối đa, tăng thời gian pha lên 70 giây |
| Kho đầy đủ MVP | 24 bộ binh, 6 trinh sát, 6 công binh, 6 cối |
| Phần thưởng minigame | 4, 4, 3, 3, 2, 2 phiếu theo thứ hạng |
| Map | 1 map MVP, các map khác thuộc phase sau |
| May mắn MVP | Hoán vị vị trí xuất phát một lần; kịch bản oanh kích theo seed có báo trước |
| Chưa làm | Thẻ chiến thuật, chỉ huy riêng, xe tăng, thuyền, bots, relay/Internet, xếp hạng công khai |

## Vòng chơi

Lobby → chọn vị trí → cấp quân đầu → Briefing 15s → CTF 60s → Draft 70s → Planning 45s → Battle 90s → RoundResults 15s → lặp đến 6 vòng → FinalResults → quay về Lobby.

Một vòng tối đa khoảng 295 giây; 6 vòng khoảng 29,5 phút, cộng chuẩn bị và chuyển cảnh. Đây là mục tiêu thiết kế cần đo, không phải thời lượng đã kiểm chứng.

Không hiện một “màn quay xúc xắc” chỉ để quyết định thứ tự. Chuyển từ minigame sang chọn quân phải nhanh, có kết quả và quyền chọn rõ ràng.
