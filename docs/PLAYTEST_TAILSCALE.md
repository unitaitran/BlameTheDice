# Chơi thử Valley of Fire qua Tailscale

Không cần cài Unity hoặc mở port trên router. Tailscale chỉ tạo mạng riêng cho bản LAN hiện có; chưa phải Steam/Relay.

1. Mọi người tải Tailscale tại https://tailscale.com/download, cài và đăng nhập bằng tài khoản của mình. Nhờ chủ tailnet gửi lời mời, mở link và chấp nhận tham gia **cùng tailnet**. Nếu quản trị viên bật duyệt thiết bị, chờ máy được duyệt. Không chia sẻ mật khẩu/auth key.
2. Nhận **cùng một file zip build** từ host, giải nén toàn bộ vào thư mục riêng rồi chạy `.exe`; giữ nguyên thư mục `_Data`, `MonoBleedingEdge` và các file đi kèm. Không chạy thẳng trong zip. Thoát game cũ trước khi đổi bản.
3. **Host:** bật Tailscale và kiểm tra trạng thái Connected. Trong danh sách máy Tailscale, tìm máy mình và copy **IPv4 `100.x.x.x`** (hoặc dùng `tailscale ip -4`). Mở game, nhập tên, chọn tạo phòng/Host với port mặc định **7777**. Gửi IP này và port cho bạn bè; không gửi `127.0.0.1`, IP public hay IPv6.
4. **Bạn tham gia:** bật Tailscale, mở cùng build, nhập tên; chọn Join/vào phòng, nhập **IP 100.x của host**, port giống host, rồi kết nối. Cả nhóm chọn tướng và Sẵn sàng; host bắt đầu khi tất cả đã sẵn sàng. Tối đa **6 người tính cả host**; vào phòng trước khi trận bắt đầu.
5. Nếu không vào được: kiểm tra cùng tailnet, host còn mở phòng, IP/port đúng, cùng phiên bản và thiết bị đều online. Dùng mục ping của Tailscale để kiểm tra đường tới host. Nhờ quản trị viên kiểm tra ACL/grant cho phép tới máy host/cổng UDP đã chọn. Nếu Windows Firewall hỏi, chỉ cho phép game trên mạng tin cậy theo chính sách của chủ máy; **không tắt firewall**, không tự sửa router. Ping được không đảm bảo game đã được firewall/ACL cho phép.

Bản hiện tại không có mã phòng Steam, matchmaking hay tự reconnect vào trận. Khi báo lỗi, gửi thao tác, phiên bản build và `Player.log` (Windows: `%USERPROFILE%\AppData\LocalLow\<CompanyName>\<ProductName>\Player.log`, theo tên trong Player Settings); tránh gửi thông tin tài khoản hoặc log chứa dữ liệu riêng. Tailscale nhiều máy thật chưa nằm trong phép thử loopback trên một PC.
