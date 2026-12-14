# Sa bàn Điện Biên Phủ

Sa bàn đồ chơi chuyển thể từ lòng chảo Điện Biên. Hướng, vị trí và tỷ lệ là thiết kế phục vụ PvP. Sáu căn cứ và sáu hành lang oanh kích là hư cấu. Chất liệu lịch sử tham khảo [Cục Di sản văn hóa](https://dsvh.gov.vn/di-tich-lich-su-chien-truong-dien-bien-phu-bo-sung-23-diem-di-tich-1537) và [tư liệu về tuyến hào](https://vnexpress.net/cach-cong-binh-khoet-nui-mo-hao-vay-lan-dien-bien-phu-70-nam-truoc-4730665.html).

## Bố cục

Mặt sân 56 × 36 m. Tọa độ `(x,z)` tính từ góc tây nam. Mã vị trí 0–5 chạy quanh rìa theo thứ tự. Ghế người chơi giữ mã riêng và được gán vị trí bằng `SpawnLayout` từ seed trận.

```text
Bắc   5 Tây Bắc ───── cầu phụ ───── 4 Bắc ───── 3 Đông Bắc
                            │ sông │
             A ─── hầm ── B và cầu chính ── hầm ─── C
                            │ sông │
Nam   0 Tây Nam ──── cầu công binh ──── 1 Nam ─── 2 Đông Nam
```

| Mốc | Tọa độ |
|---|---|
| Căn cứ 0–5 | (8,7), (22,4.5), (47,7), (48,29), (34,31.5), (9,29) |
| Mục tiêu A, B, C | (17,18), (28,18), (39,18) |
| Sông và đường vượt | Bờ ở x=26,7 và 29,3. Điểm vượt ở z=10, 18, 27 |
| Vùng sửa cầu | Quanh (25,10) và (31,10), bán kính 1,75 m |
| Công sự | Hai hầm ở hai đầu cầu chính, bốn đoạn hào quanh hành lang. Đồi ngoài lòng chảo chặn đường và tầm nhìn |

Tập vị trí gốc theo N lần lượt là {0,3}, {0,2,4}, {0,1,3,4}, {0,1,2,3,4} và {0,1,2,3,4,5}. Xoay tập và gán cho người chơi bằng seed hiện có. Mọi căn cứ có đường đến cả ba mục tiêu. Test so độ dài đường đến mục tiêu gần nhất ở mỗi cách xoay.

## Mẫu oanh kích

| Hành lang | x từ–đến | z từ–đến |
|---|---:|---:|
| 1 | 13–23 | 13–17 |
| 2 | 32–43 | 19–23 |
| 3 | 23–33 | 15–21 |
| 4 | 20–33 | 22,6–24,3 |
| 5 | 30–41 | 11–15 |
| 6 | 12–24 | 18,8–21,6 |

Host chọn một mẫu theo seed và số vòng. Công bố trong Phổ biến, cảnh báo ở giây 33 và tác động một lần ở giây 45 của Battle. Sát thương môi trường thử là 28, trong hào còn 14 và trong hầm bằng 0. Tổ được xét theo vị trí tại thời điểm tác động. Mẫu không cắt vùng đặt quân của bất kỳ căn cứ nào.

Cầu hỏng chặn đường vượt z=10. Công binh đứng giữ tại một đầu cầu đủ 4 giây để mở đường. Rời vùng, đổi lệnh, đầu hàng hoặc chịu sát thương làm tiến độ ngắt. Nếu nhiều tổ đủ điều kiện, host tiếp tục với tổ đang sửa hoặc chọn UnitId thấp nhất khi bắt đầu lại. Cầu mở được giữ qua các vòng. Host xây lại lưới chặn và cập nhật tuyến đang đi. Cướp cờ dùng cảnh riêng, thời gian oanh kích và sửa cầu chỉ chạy trong Battle.
