# Bàn giao kỹ thuật Sa bàn Điện Biên Phủ · bản đang xác minh

- Mở project Game bằng Unity trong Game/ProjectSettings/ProjectVersion.txt. Cảnh vào game là DevNetwork; game dùng Windows x64 Mono, LAN host, tối đa sáu người.
- Lõi giữ roster, đồng hồ, quân và điểm. Networking kết nối và áp luật phía host; UI hiển thị và gửi thao tác. Không thêm hệ thống ngoài MVP.
- tools/Build-SabanRelease.ps1 tạo thư mục và ZIP mới, kiểm Mono/scene/profile, ghi mã SHA256. Không ghi đè bản trước hay tự phát hành.
- [Hướng dẫn chơi](PLAYER_GUIDE.md) · [Tình trạng](IMPLEMENTATION_STATUS.md) · [Nghiệm thu đồ họa desktop](VISUAL_ACCEPTANCE.md).
- Ghi riêng test timing rút gọn, test đủ thời lượng, sáu tiến trình cùng máy, sáu máy thật, người mới, âm thanh thật, FPS và băng thông. Không lấy build/ZIP làm chứng minh nghiệm thu.
- Đây chưa phải bàn giao cuối. Kiểm tra lỗi blocking, thêm QA nhiều máy/người mới và duyệt đồ họa trước khi chốt.

## Bản Windows nên dùng để chơi thử
- Gói mới nhất: `Builds/Windows-Mono/RC-Astra-Woodland-20261213-Player.zip`, 46.207.300 byte. SHA-256: `8EFA03D6C423EB7ADAB234A31341970C1190582706A569DCE3716DED746C53AE`. 232 tệp đã đối chiếu với player.
- Chạy `Builds/Windows-Mono/RC-Astra-Woodland-20261213/Saban.exe`, hoặc giải nén toàn bộ ZIP rồi mở file đó. Bản x86-64 Mono không Development tự bật đồ họa Woodland. Các bản Home, Lobby và thử nghiệm trước vẫn giữ riêng.
- Có menu/phòng chờ mới và đồng bộ giao diện trong trận. [Ảnh và số đo đồ họa Astra](verification/astra-woodland/README.md) · [Kiểm tra đúng bản ZIP](verification/astra-woodland/integrated-candidate/README.md).
- Chưa phát hành công khai, chưa có một trận đủ thời lượng trên 6 máy thật. [Phiếu chơi thử LAN](verification/LAN_PLAYTEST_SHEET.md) để nghiệm thu tiếp.
