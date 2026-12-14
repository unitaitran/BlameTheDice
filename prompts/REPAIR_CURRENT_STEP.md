# Sửa lỗi ở bước đang làm

Đọc AGENTS.md, luật/tech spec, trạng thái và prompt hiện tại. Mình sẽ gửi thêm lỗi hoặc log bên dưới.

1. Xác định bước đang làm và kết quả mong đợi. Kiểm tra code/scene/package thật; không đoán lỗi từ một dòng tách ngữ cảnh.
2. Tái hiện bằng cách ít tốn kém nhất. Nếu chưa tái hiện được, ghi giả thuyết và bằng chứng cần thêm; không sửa lan man.
3. Sửa nguyên nhân trong phạm vi hiện tại, giữ Unity/C#/PC Mono, max 6 và luật MVP. Không giải quyết lỗi bằng tắt tính năng hoặc bỏ authority mà không nêu rõ.
4. Chạy lại phép thử gây lỗi và các kiểm tra bị ảnh hưởng. Chỉ thêm regression test khi lỗi là luật/invariant có ý nghĩa.
5. Cập nhật docs/IMPLEMENTATION_STATUS.md và bằng chứng ở docs/verification/. Nêu code đã đổi, kiểm tra thực tế và giới hạn còn lại.

Không tự nhảy sang bước kế tiếp, đổi package hàng loạt, cài editor mới hoặc ghi đè tài sản đang có để né lỗi.

Thông tin mình gửi thêm:

- Bước đang làm:
- Hành động gây lỗi:
- Kết quả thực tế:
- Kết quả mong đợi:
- Log/screenshot:
