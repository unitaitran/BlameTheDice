# Công nghệ và cách tổ chức

## Phiên bản và target

- Người dùng chốt Unity **6.7** ngày 12/12/2026, thay baseline đề xuất 6.3 LTS. Project đã tạo/mở thật và khóa **6000.7.0f1 (ea2b73bb28cf)** trong `Game/ProjectSettings/ProjectVersion.txt`. Giữ Windows x86_64/Mono, xác minh API và package theo bản 6000.7. Người dùng đã cho phép cài editor; không tự đăng nhập hoặc nhận license.
- Nếu máy đã có Unity 6 LTS khác, kiểm tra tương thích và nêu lựa chọn cụ thể trước khi đổi dự án; không tự nâng một project đang có.
- Unity Editor dùng C#, project GameObject/MonoBehaviour; PC Standalone Windows 64-bit, backend **Mono**, API Compatibility .NET Standard 2.1 nếu phiên bản chọn hỗ trợ.
- Không IL2CPP, CoreCLR, WebGL hoặc server .NET độc lập làm thay sản phẩm. “Mono” là scripting backend, không chỉ là dùng lớp MonoBehaviour.
- URP đơn giản, Input System, uGUI/TextMeshPro, AI Navigation, Netcode for GameObjects (NGO), Unity Transport, Unity Test Framework. Chỉ thêm package thật sự cần ở bước tương ứng.
- Không ghim số package tưởng tượng. Kiểm tra Package Manager/documentation cho đúng editor, ghi manifest và packages-lock. Không dùng preview nếu chưa có lý do được ghi rõ.
- Dùng C# compiler và thư viện mà Unity đã chọn hỗ trợ; không dùng syntax/runtime .NET mới chỉ vì máy có SDK mới.

## Cây thư mục dự kiến

```text
D:\Saban\
  README.md
  AGENTS.md
  prompts\
  docs\
    verification\
  Game\
    Assets\_Saban\
      Scripts\Core\
      Scripts\Networking\
      Scripts\Minigames\CaptureTheFlag\
      Scripts\Combat\
      Scripts\Maps\
      Scripts\UI\
      Editor\
      Tests\EditMode\
      Tests\PlayMode\
      Scenes\
      Prefabs\
      Settings\
      Art\Placeholders\
    Packages\
    ProjectSettings\
  Builds\Windows-Mono\
```

Không tạo Game/ chỉ để bỏ vào vài file .cs rồi tuyên bố đã có Unity project. Cần project settings, packages, scene, prefab và quy trình mở thực tế; nếu thiếu editor thì ghi blocker.

## Ranh giới các module

- Core: phase, roster, unit lifecycle, economy, score; càng thuần C# càng tốt; không phụ thuộc UI hoặc NetworkManager.
- Networking: session/approval, xác thực yêu cầu, snapshot, clock, chuyển scene và khôi phục.
- CTF: avatar, flag state machine, tag, delivery, kết quả. Tách khỏi trận chiến lính.
- Combat: squads, movement, line of sight, attack, suppression/capture, mục tiêu và command queue.
- Maps: vùng, công sự, lịch sự kiện và liên kết đường đi.
- UI: đọc snapshot/event và gửi yêu cầu; không tự tăng phiếu hoặc điểm.
- Editor: công cụ tạo scene/prefab và build có thể chạy lại; không đưa UnityEditor vào runtime assembly.

Namespace gợi ý `Saban.Core`, `Saban.Networking`, `Saban.Ctf`, `Saban.Combat`, `Saban.Maps`, `Saban.UI`. Tạo asmdef khi có giá trị thực, tránh phụ thuộc vòng. MonoBehaviour public cùng tên file.

## Networking

- Host authoritative; maxPlayers=6 là số tổng, không phải 6 khách ngoài host. Approval kiểm soát cả pending reservations để hai yêu cầu đồng thời không vượt giới hạn.
- Game client gửi input/lệnh có RequestId và sequence, server lấy sender từ metadata RPC. Không tin PlayerId/client-supplied owner.
- Kiểm tra đúng pha, tốc độ gửi, phạm vi, quyền sở hữu, cooldown và thời hạn. Gói trễ không tự tạo quyền ở pha kế tiếp.
- Gameplay dựa server clock. Client nội suy hình ảnh và hiển thị countdown, không tính điểm bằng animation callback.
- Không đồng bộ mỗi frame mọi lính hoặc toàn bộ danh sách inventory. Ưu tiên trạng thái theo tổ và thay đổi dữ liệu.
- Sổ quân dùng ID ổn định tách khỏi NGO NetworkObjectId. PlayerSlotId tách khỏi ClientId để reconnect.
- Mọi thao tác mua và điểm có cơ chế chống xử lý trùng. Ghi EventId, MatchId, RoundId.
- Quân chưa được nhìn thấy không được gửi vị trí hiện tại cho client đối thủ. Phân biệt last-known marker với vị trí thật. Nếu chưa làm được đầy đủ, ghi giới hạn và chưa nhận bước 09 hoàn tất.
- Scene minigame chuyển ra/vào không reset trận sa bàn. Lưu state domain và khôi phục view, hoặc giữ scene sa bàn nạp thêm nhưng tắt mô phỏng; chọn một cách và ghi quyết định.
## Online

- **Giai đoạn test (Tai chốt 13/12/2026):** bạn bè dùng Tailscale trên cùng tailnet và cùng bản build Windows Mono đóng gói **zip toàn bộ thư mục**. Host/join vẫn direct IPv4 + UDP port như LAN (mặc định 7777); IP Tailscale `100.x` không cần sửa game. Không tự sửa firewall/router. Xem [hướng dẫn chơi thử](PLAYTEST_TAILSCALE.md).
- **Ranh giới kết nối:** UI gọi `LanSessionSource`/`NetworkBootstrap`; bootstrap giữ approval, roster và gameplay nhưng mọi start/join/shutdown đi qua `NetworkSessionService`. Service nhận `IConnectionProvider`, không parse IP và không phụ thuộc transport cụ thể. `DirectIpConnectionProvider` hiện chọn/cấu hình Unity Transport, validate qua `LanEndpoint`, bind host `0.0.0.0` và gọi lifecycle NGO. Giữ tên field serialized `transport` (kiểu nền `NetworkTransport`) để scene hiện có không cần migration. Composition mặc định direct IP; có thể inject provider khác qua `NetworkBootstrap.Configure` trước khi chạy session.
- **Đích phát hành:** Steam Networking qua provider NGO tương thích Steamworks (ví dụ Facepunch/Steamworks transport), triển khai `IConnectionProvider`. Peer/lobby ID là dữ liệu provider xử lý, không ép qua parser IPv4 của direct IP. Lobby/discovery/invite Steam sẽ làm ở giai đoạn Steam, chưa có trong bản này.
- **Unity Relay:** chỉ là lựa chọn nếu cần online cho bản ngoài Steam; không phải hướng mặc định.
- **Phê duyệt package:** mọi package mạng mới (Steamworks/Facepunch/Relay/UGS/account...) vẫn cần Tai duyệt trước. Hiện không thêm package hoặc dịch vụ mới.

## Kiểm tra và build

- Editor tests cho các invariant kinh tế, điểm và pha. PlayMode/integration cho tương tác cờ, ownership, scene và đồng bộ.
- Chọn phép thử có ý nghĩa: mua lặp, tranh cờ cùng tick, người thứ 7, sai sender, host+5, reset giữa vòng, reconnect và khôi phục snapshot.
- Khi có editor, chạy batchmode tương ứng và lưu log. Editor và build kết nối được không đồng nghĩa đã thử 6 máy thực; ghi đúng quy mô kiểm tra.
- Thiết lập `runInBackground` để nhiều instance thử trên một PC không dừng khi mất focus.
- Build bằng Editor script, `BuildTarget.StandaloneWindows64`, kiểm tra/đặt `ScriptingBackend.Mono2x` cho target/profile đúng API của editor. Build phải fail rõ nếu backend khác.
- `BuildReport` phải thành công. Đóng gói cả thư mục output, không chỉ file .exe; xác nhận artifact của build Mono theo phiên bản thực tế.
- Mục tiêu thử 1080p/60fps ở máy baseline được ghi cấu hình. Không hứa trước hiệu năng hoặc cấu hình tối thiểu.

## Quy tắc tài sản

Ưu tiên tạo hình khối và material cục bộ, không tải asset hoặc sử dụng hình lịch sử chưa rõ quyền. Cảnh sáu phe có màu + ký hiệu; font UI hỗ trợ tiếng Việt. Bản khái quát cũ không tự động trở thành spec cho 6 người; dùng MVP_RULES hiện tại.
