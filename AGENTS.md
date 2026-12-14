# Quy tắc dự án Sa bàn tuổi thơ

## Phạm vi và nguồn luật

- Đọc `docs/MVP_RULES.md`, `docs/TECH_SPEC.md`, `docs/DECISIONS.md` và trạng thái trước khi sửa.
- Theo phạm vi người dùng đang giao. Yêu cầu ngày 12/12/2026 cho phép thực hiện lần lượt toàn bộ prompt 00–17; hoàn tất, kiểm chứng và ghi trạng thái từng bước trước khi tiếp tục. Không bỏ qua phụ thuộc hoặc mở rộng ngoài MVP.
- Quyết định người dùng mới nhất được ưu tiên. Nếu thay đổi luật, ghi vào DECISIONS và cập nhật file luật liên quan.
- Unity/C#, Windows x86_64, **Mono** là ràng buộc. Không chuyển sang Three.js, Godot, IL2CPP, CoreCLR hoặc console app thay thế.
- Tối đa **6 người tính cả host**, không có spectator MVP. Kiểm soát cả slot đang chờ duyệt và slot dành cho reconnect.
- MVP có đúng một minigame Cướp cờ; vẫn có tuyển quân và chiến đấu PvP. Không thêm minigame, thẻ, xe tăng, thuyền, map mới hoặc dịch vụ đám mây vào MVP.

## Chất lượng triển khai

- Dự án đặt ở `Game/`. Không ghi đè project có sẵn; khảo sát trước khi tạo hoặc nâng cấp.
- Xác nhận phiên bản Unity và package thật, đọc API đúng phiên bản, khóa manifest/lockfile. Không đoán overload hoặc trộn RPC từ các phiên bản khác nhau.
- Gameplay có kết quả do server xác nhận. Client gửi ý định; không tin ClientId, vị trí, điểm, số phiếu hoặc giá do client tự khai.
- Luật lõi tách khỏi UI và lớp truyền mạng; không lạm dụng service locator, singleton hoặc framework tự viết.
- Scene, prefab, input actions và cấu hình phải được tạo hoặc mô tả đủ để mở chạy. Ưu tiên công cụ Editor tái lập, không bịa GUID hoặc viết YAML Unity thủ công.
- Giữ `.meta` của asset đã có. Không đưa Library/, Temp/, Obj/, Logs/ và build lớn vào Git.
- Test tập trung luật dễ sai và tính đồng bộ; không viết test chỉ kiểm tra một getter hoặc sao chép lại chính công thức đang test.
- Không báo compile, test hoặc build thành công nếu chưa chạy. Không dùng `dotnet build` làm bằng chứng duy nhất cho project Unity.
- Không xóa dữ liệu, sửa project khác, cài software, nhận license hoặc phát hành dịch vụ ngoài phạm vi người dùng giao.

## Phối hợp model theo yêu cầu người dùng

- Sol dùng model thực tế `gpt-6.2-sol`, phụ trách điều phối, domain, dữ liệu, gameplay, networking, tích hợp, kiểm thử và build.
- Astra dùng model thực tế **`gpt-6.2-astra`** cho UI/UX Unity uGUI/TextMeshPro, được người dùng chấp thuận sau khi công cụ xác nhận không có `gpt-6.3-astra`. Phải kiểm tra model thực tế trước khi gọi; không chỉ đổi tên agent hoặc tự thay model khác.
- Trước phần UI, Sol xác định snapshot, sự kiện và API yêu cầu. Astra chỉ sửa file UI được phân công; không sửa luật, networking, packages hoặc ProjectSettings. UI đọc state và gửi ý định, không tự tính kết quả gameplay.
- Phân quyền sở hữu file rõ ràng, không đồng thời sửa cùng scene/prefab/file. Sol tích hợp và kiểm tra compile/hành vi trước khi bước đó được nhận hoàn tất.
- Theo D018: trong phiên Claude Code, Claude Opus 5.5 làm thay phần Sol từ bước 04. Theo D020, người dùng cho Claude làm UI bước 04 (`Scripts/UI/`); Astra sẽ phát triển tiếp từ bản này. Khi Astra làm, không sửa song song cùng file.
- Phần mềm cài thêm đặt trên ổ D. Tự quyết định việc kỹ thuật thông thường trong phạm vi đã giao; chỉ hỏi khi thiếu điều kiện bắt buộc hoặc quyết định không thể suy ra.

## Kết thúc từng bước

Ghi file đã đổi, việc chạy được, kiểm tra đã thực hiện, điều chưa kiểm chứng và thao tác tiếp theo. Cập nhật IMPLEMENTATION_STATUS; lưu bằng chứng ngắn gọn trong `docs/verification/`. Với yêu cầu làm cả bộ hiện tại, tiếp tục prompt kế tiếp khi bước trước đạt tiêu chí; nếu có blocker, hoàn tất phần độc lập và ghi rõ điều kiện còn thiếu.
