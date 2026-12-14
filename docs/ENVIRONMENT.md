# Môi trường triển khai

Khảo sát ngày 12/12/2026 tại `D:\Saban`.

## Đã xác minh

- Windows 11 Home x64, phiên bản hệ điều hành 10.0.26300.
- Workspace ban đầu chỉ có `AGENTS.md`, `README.md`, `PACK_MANIFEST.json`, `docs/` và `prompts/`. Chưa có `Game/`, asset, `.meta` hoặc checkout Git; `git status --short` báo không phải repository.
- Không tìm thấy Unity Editor/Hub trên PATH, các đường dẫn cài thông dụng hoặc registry uninstall. Người dùng xác nhận chưa cài Unity và yêu cầu cài trong phiên làm việc này.
- Ổ C còn khoảng 70,9 GiB; ổ D còn khoảng 207,3 GiB tại lúc khảo sát. Có Git, .NET SDK và WinGet; các công cụ này không thay thế kiểm tra Unity.
- Phạm vi: Windows x86_64/Mono, tối đa 6 người gồm host, một minigame CTF, có tuyển quân hữu hạn và chiến đấu PvP. Các nhắc tới 4 người trong tài liệu mô tả thiết kế cũ, không phải luật hiện tại.

## Kiểm kê phần cứng (chưa benchmark)

- CPU: Intel Core Ultra 9 275HX; RAM hệ thống báo khoảng 31,4 GiB.
- GPU được Windows liệt kê: NVIDIA GeForce RTX 5060 Laptop GPU (driver `32.0.16.1656`), Intel Graphics (`32.0.101.8860`); có thêm MuMuPlayer Virtual Display Adapter.
- Dữ liệu lấy bằng CIM chỉ đọc. Chưa xác nhận Unity player dùng GPU nào; không suy ra FPS hoặc cấu hình tối thiểu từ kiểm kê này. Khi đo bước 15 phải ghi renderer, độ phân giải, build và số instance thực tế.

## Phiên bản được người dùng chọn

- Quyết định mới nhất: **Unity 6.7**, thay đề xuất 6.3 bên dưới. Patch `6000.7.0f1 (ea2b73bb28cf)` đã cài và khóa trong project.
- [Release 6000.7.0f1](https://unity.com/releases/editor/whats-new/6000.7.0f1).
- [Tài liệu Mono bản 6000.7](https://docs.unity.com/en-us/engine/6000.7/manual/programming-environment/scripting-backends/mono) xác nhận backend Mono; vẫn cần kiểm tra thực tế Windows build support, cấu hình và build.
- Bộ cài 6.3 đã tải xong nhưng không dùng cho project; không xóa tự động. Kích thước 4.207.776.656 byte, chữ ký `Valid` (Unity Technologies SF), SHA256 `9e41080552187a8d3cc4534e00b7df1b008c5a081b0f011f596a4ae0054d3b4a`.
- Hub đang tải `UnitySetup64-6000.7.0f1.exe.download`; đồng thời có WebGL/documentation trong hàng đợi do thao tác cài tại Hub. Không tải thêm một bộ cài 6.7 trùng lặp.
- Bộ cài 6.3 đã được mở trước khi nhận quyết định đổi phiên bản. Cửa sổ `Unity 6000.3.30f1 Setup` chạy với quyền cao hơn helper; yêu cầu dừng tiến trình bị Windows từ chối. Đã hướng dẫn người dùng tự Cancel/Close cửa sổ này; chưa có bằng chứng editor 6.3 được cài, không sử dụng nó cho project.
- Người dùng xác nhận đã đóng bộ cài cũ; kiểm tra tiến trình sau đó chỉ còn `UnitySetup64-6000.7.0f1`. Đang cài tại `D:\Unity\6000.7.0f1`; chưa có `Unity.exe` lúc quan sát đầu lượt cài.
- Editor đã cài tại `D:\Unity\6000.7.0f1\Editor\Unity.exe`, product version `6000.7.0f1_ea2b73bb28cf`, có `Data\PlaybackEngines\windowsstandalonesupport`.
- Tạo `D:\Saban\Game` bằng `-createProject` + `-cloneFromTemplate` với template URP `17.3.2` đi kèm editor: exit 0, log `D:\Saban-Tools\01-create.log`. Entitlement được Unity xử lý thành công; không thực hiện thao tác nhận license thay người dùng.
- ProjectVersion xác nhận `6000.7.0f1 (ea2b73bb28cf)`; package thực: URP `17.7.0`, Input System `6.7.0`, uGUI/TMP `2.7.0`, Test Framework `1.9.0`. Manifest bỏ các tích hợp IDE/collab tự thêm bởi template, thêm Test Framework trực tiếp; giữ các module Unity gốc.
- Các lượt cài phần mềm tiếp theo phải đặt trên ổ D theo yêu cầu người dùng. Dùng `D:\Unity` cho editor và `D:\Saban-Tools` cho công cụ/bộ cài.

## Đề xuất ban đầu (đã thay thế)

- Unity 6.3 LTS `6000.3.30f1`, release ngày 03/12/2026; chưa khóa cho project tới khi editor thực sự tạo/mở project.
- [Release và bộ cài chính thức](https://unity.com/releases/editor/whats-new/6000.3.30f1).
- [Hỗ trợ Unity 6.3 LTS](https://unity.com/releases/unity-6/support).
- Unity Hub `4.0.3.65535` từ WinGet `Unity.UnityHub`, bộ cài MSIX `4.0.3` trên CDN Unity. SHA256 công bố: `2ad183eafd89b0b909a2d167bb8e688087dc6c800bb1d03fb85037284743f15a`.
- Bộ cài lưu ngoài project tại `D:\Saban-Tools\Installers`.

## Kết quả cài Unity Hub

- Đã tải MSIX từ CDN Unity; SHA256 thực tế khớp mã công bố ở trên.
- `Get-AuthenticodeSignature`: `Valid`, bên ký Unity Technologies SF.
- `Add-AppxPackage` thành công. `Get-AppxPackage UnityTechnologies.UnityHub` xác nhận version `4.0.3.65535`.
- Hub mở được bằng `unityhub.exe`; ban đầu giao diện hiển thị `Unity Hub Software License Terms`, nút `Agree` chưa bật. Chưa chấp thuận thay người dùng. Sau thao tác của người dùng, Hub đã vào màn Projects và đang tải 6.7; chưa xác minh license Editor hoạt động.
- Thử `app\unity.exe --help` trực tiếp trong thư mục package MSIX bị Windows từ chối truy cập; chưa có kết quả CLI cài editor. Không thay đổi ACL hoặc thiết lập bảo mật để vượt qua.
- Đã tải bộ cài editor `6000.3.30f1` từ liên kết Windows trên trang release chính thức; người dùng sau đó chọn 6.7. Việc tải không đồng nghĩa đã cài editor.

## Kết quả hiện tại và phần chưa xác minh

- Đã tạo/mở project bằng batchmode, compile scaffold thành công; cấu hình thực tế Windows64/Mono/.NET Standard 2.1, `runInBackground=true`.
- Manifest/lockfile dùng phiên bản thật nêu trên. Scene, prefab, material và `.meta` được Unity sinh bằng Editor script.
- Scaffold chạy lặp giữ nguyên 32 asset/meta; PlayMode 1/1 PASS. Xem `docs/verification/01_project_setup.md`.
- Bước 02 đã chạy Unity EditMode 18/18 PASS và PlayMode 1/1 PASS. Chưa kiểm tra hình ảnh trực tiếp, build Windows player, gameplay hoặc nhiều instance; các phần đó thuộc bước tiếp theo.
- Đăng nhập Unity ID và chấp thuận/kích hoạt license cần người dùng tự thực hiện nếu Hub yêu cầu; không ghi thông tin đăng nhập/token vào bằng chứng.

## Quy trình sau khi cài

1. Trong Hub, cài editor **6.7 (`6000.7.0f1`)** Windows x64; xác minh Windows Standalone Mono có trong editor. Không cần IL2CPP, CoreCLR, Android, Web hoặc Visual Studio cho bước scaffold.
2. Tạo project Universal 3D (URP), tên thư mục `Game`, vị trí cha `D:\Saban`, để project nằm đúng `D:\Saban\Game`.
3. Xác minh `ProjectVersion.txt`, manifest và lockfile do Unity tạo; cấu hình Windows64/Mono, .NET Standard 2.1 và Input System qua công cụ Editor ở bước 01.
4. Dùng đường dẫn Unity.exe thực tế cho các lệnh dưới đây; chưa chạy các lệnh này khi editor/license còn thiếu:

```powershell
& $unityEditor -batchmode -nographics -quit -projectPath 'D:\Saban\Game' -logFile 'D:\Saban-Tools\compile.log'
& $unityEditor -batchmode -nographics -projectPath 'D:\Saban\Game' -runTests -testPlatform EditMode -testResults 'D:\Saban-Tools\editmode.xml' -logFile 'D:\Saban-Tools\editmode.log'
```

Biến `$unityEditor` phải trỏ tới file editor đã xác minh. Kết quả cài và kiểm tra thực tế sẽ được cập nhật ở đây và `docs/verification/`.
