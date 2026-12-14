# Nguồn tham khảo

Tra cứu trong cuộc trao đổi ngày 12/12/2026. Luật, thông số và các prompt là đề xuất phát triển; các nguồn dưới đây không chứng minh cân bằng hoặc hiệu năng.

## Kỹ thuật

- [Unity 6000.7.0f1 release](https://unity.com/releases/editor/whats-new/6000.7.0f1): editor thực tế người dùng chọn và project đã khóa, revision `ea2b73bb28cf`.
- [Mono bản 6000.7](https://docs.unity.com/en-us/engine/6000.7/manual/programming-environment/scripting-backends/mono): backend cần giữ cho Windows player.
- [Editor command line bản 6000.7](https://docs.unity.com/en-us/engine/6000.7/manual/unity-editor/command-line-arguments/editor): tạo project từ template, executeMethod và lưu log; không dùng `-quit` khi chạy Test Runner bất đồng bộ.
- [SetScriptingBackend bản 6000.7](https://docs.unity.com/en-us/engine/6000.7/script-reference/unityeditor/playersettings/setscriptingbackend) và [SetApiCompatibilityLevel](https://docs.unity.com/en-us/engine/6000.7/script-reference/unityeditor/playersettings/setapicompatibilitylevel): dùng overload `NamedBuildTarget` cho scaffold đã kiểm tra.
- [Hướng dẫn nâng lên 6.7](https://docs.unity.com/en-us/engine/6000.7/manual/upgrade-guides/upgrade-guide-unity67): lưu ý breaking changes NGO 3.x; tài liệu NGO 2.7 phía dưới chỉ là tham khảo cũ.
- [Registry NGO chính thức](https://packages.unity.com/com.unity.netcode.gameobjects): NGO `3.3.0` yêu cầu Unity `6000.7`, Unity Netcode `7.2.0`, Transport `6.7.0`; bước 03 đã resolve/khóa đúng các phiên bản này và compile trong Editor. Runtime/build smoke được ghi riêng trong báo cáo bước 03.
- [Unity 6 support](https://unity.com/releases/unity-6/support): đối chiếu phiên bản còn hỗ trợ lúc khởi tạo.
- [Unity 6.3 scripting backends](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/scripting-backends): Mono là backend runtime, khác IL2CPP.
- [Unity netcode overview](https://docs.unity.com/multiplayer/netcode/netcode): chọn NGO cho workflow GameObject.
- [NGO manual 2.7](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.7/manual/index.html): bản tài liệu tham khảo, **không ép package 2.7 nếu editor chọn bản khác**.
- [Connection approval](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.7/manual/basics/connection-approval.html): đọc đúng bản package cài trước khi xử lý max player.
- [Client–server topology](https://docs.unity.cn/Packages/com.unity.netcode.gameobjects%402.6/manual/terms-concepts/client-server.html): mô hình máy chủ quyết định; API thực tế theo package đã khóa.
- [AI Navigation](https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/manual/index.html): NavMesh, obstacle và links; đội hình và địa hình đổi cần code riêng.

## Ý tưởng và lịch sử

- [Pummel Party](https://store.steampowered.com/app/880940/Pummel_Party/): cảm hứng nhịp minigame cạnh tranh.
- [Toy Soldiers HD](https://store.steampowered.com/app/1446160/Toy_Soldiers_HD/): cảm hứng lính đồ chơi và sa bàn.
- [Toy Tactics](https://store.steampowered.com/app/1772530/Toy_Tactics/): cảm hứng tổ chức đội hình mô hình.
- [AVAKids, danh sách trò dân gian do người dùng đưa](https://www.avakids.com/me-va-be/top-100-tro-choi-dan-gian-viet-nam-pho-bien-trong-dip-tet-1478960): tham khảo cướp cờ; luật CTF trong MVP là chuyển thể riêng.
- [Cục Di sản văn hóa, Chiến trường Điện Biên Phủ](https://dsvh.gov.vn/di-tich-lich-su-chien-truong-dien-bien-phu-bo-sung-23-diem-di-tich-1537): căn cứ tham khảo địa hình, công sự, đường vận chuyển và sự đánh phá.
- [VnExpress, công binh mở hào](https://vnexpress.net/cach-cong-binh-khoet-nui-mo-hao-vay-lan-dien-bien-phu-70-nam-truoc-4730665.html): chất liệu chiến hào.

Sa bàn 6 phe, số quân, vùng bom và chu kỳ oanh kích là thiết kế gameplay, không phải sơ đồ tái hiện nguyên trạng chiến dịch.
