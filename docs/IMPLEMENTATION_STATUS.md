# Trạng thái triển khai

Đã có bản ứng viên Windows x64/Mono chơi được luồng đầy đủ sáu vòng. Chưa nghiệm thu nhiều máy, thời lượng chuẩn, người mới và chất lượng đồ họa cuối.

## Quy ước

- NOT_STARTED: chưa bắt đầu.
- IN_PROGRESS: đang làm.
- BLOCKED: thiếu điều kiện, ghi rõ điều kiện.
- IMPLEMENTED_UNVERIFIED: đã viết nhưng chưa chạy kiểm tra bắt buộc.
- VERIFIED: đạt tiêu chí và có evidence.

## Các bước

| Bước | Công việc | Trạng thái | Evidence / blocker |
|---|---|---|---|
| 00 | [Khảo sát điều kiện trước khi tạo dự án](../prompts/00_preflight.md) | VERIFIED | [Evidence](verification/00_preflight.md); [môi trường](ENVIRONMENT.md); chưa có editor/project lúc khảo sát |
| 01 | [Tạo Unity project và khóa target PC Mono](../prompts/01_project_setup.md) | VERIFIED | [Evidence](verification/01_project_setup.md): Windows64/Mono; scaffold lặp giữ nguyên 32 asset/meta; PlayMode 1/1 PASS |
| 02 | [Luật domain, cấu hình và invariant](../prompts/02_core_rules.md) | VERIFIED | [Evidence](verification/02_core_rules.md) · Unity EditMode 18/18, PlayMode 1/1 PASS |
| 03 | [Host/client LAN và server clock](../prompts/03_lan_network.md) | VERIFIED | [Evidence](verification/03_lan_network.md) · Smoke 2 player PASS, EditMode 29/29, PlayMode 1/1, thao tác panel bằng chuột PASS. Chưa thử LAN hai máy vật lý. |
| 04 | [Phòng tối đa sáu người và ready](../prompts/04_six_player_lobby.md) | VERIFIED | [Evidence](verification/04_six_player_lobby.md) · [Đồ họa chibi D023](verification/04_chibi.md) · Lobby, chọn tướng, networking và smoke 10 tiến trình PASS; EditMode 50/50, PlayMode 1/1, build Mono PASS. UI Home/phòng chờ/HUD trận và sa bàn 3D làm theo D020–D022, thử bằng chuột 2 cửa sổ PASS. Còn NOT_RUN: LAN 2 máy thật, bấm Start bằng UI khi đủ 6 người |
| 05 | [Cướp cờ cục bộ và arena sáu vị trí](../prompts/05_ctf_local.md) | VERIFIED | [Evidence](verification/05_ctf_local.md) · Scene DevCTF, prefab học sinh/cờ, input actions do `CtfScaffold` tạo. EditMode 65/65, PlayMode 2/2, build Mono PASS, kịch bản 6 người trong player PASS. NOT_RUN: người thật chơi thử, FPS |
| 06 | [Cướp cờ cho hai đến sáu người qua mạng](../prompts/06_ctf_network.md) | VERIFIED | [Evidence](verification/06_ctf_network.md) · Server authoritative qua `CtfServerRound`, arena `CtfArena` load/gỡ bằng NGO mỗi lượt (D025). EditMode 70/70, PlayMode 2/2, build Mono PASS. Smoke 6 tiến trình × 6 lượt PASS 3/3 lần, smoke 2 người và hồi quy phòng chờ PASS. NOT_RUN: LAN 2 máy thật, người thật chơi qua mạng, FPS/băng thông |
| 07 | [Chia phiếu và chọn quân hữu hạn cho sáu người](../prompts/07_recruitment.md) | VERIFIED | [Kết quả](verification/07_recruitment.md) |
| 08 | [Chiến đấu tổ quân và mục tiêu bản cục bộ](../prompts/08_squad_combat_local.md) | VERIFIED | [Kết quả](verification/08_squad_combat.md) · EditMode 87/87, PlayMode 2/2, build Windows Mono và review 90 giây PASS. Chưa thử điều khiển chuột thủ công. |
| 09 | [Chiến đấu PvP authoritative cho sáu phe](../prompts/09_squad_combat_network.md) | VERIFIED | [Kết quả](verification/09_squad_combat_network.md) · LAN loopback ba tiến trình, EditMode 89/89, PlayMode 2/2 và build Windows Mono PASS. 36 tổ kiểm tra ở EditMode. |
| 10 | [Sa bàn Điện Biên Phủ cho sáu vị trí](../prompts/10_dien_bien_map.md) | VERIFIED | [Kết quả](verification/10_dien_bien_map.md) · [Sơ đồ](maps/DienBienPhu.md) · EditMode 92/92, PlayMode 2/2, Windows Mono và LAN loopback ba tiến trình PASS. |
| 11 | [Bày trận, camera và lệnh chiến thuật](../prompts/11_deployment_orders.md) | VERIFIED | TechLead duyệt vòng2, tự chạy EditMode121/121, PlayMode3/3, reviewer probes4/4 và Windows x64 Mono223682527 bytes; normal3 peer/UI16 và nhóm6 tại cầu/UI24 PASS, ảnh1280/2560. Bốn P2 đã sửa; source không drift, managed DLL khớp build bàn giao. [Evidence](verification/11_deployment_orders.md). Chưa6 máy/LAN vật lý/Tailscale/FPS/full6 vòng; không coi là nghiệm thu bước12/MVP. |
| 12 | [Ghép trận sáu vòng từ Lobby tới kết quả](../prompts/12_full_match_flow.md) | VERIFIED | TechLead duyệt vòng2: tự chạy EditMode126/126, PlayMode4/4, reviewer probes4/4, Mono223707915 bytes;4 managed DLL khớp build bàn giao.6 process2 trận×6 vòng exit0, host294+khách90 mỗi peer, Final đồng nhất/exact-once/reset PASS. Ảnh1280/2560 gap19.20/38.40px, đủ6 hàng/hạng;446 source/config không drift. [Evidence](verification/12_full_match_flow.md). Chưa default30phút/6 máy/người thật/LAN vật lý/Tailscale/FPS; không nghiệm thu MVP. |
| 13 | [UI tiếng Việt, hướng dẫn và phản hồi](../prompts/13_ui_audio_tutorial.md) | IMPLEMENTED_UNVERIFIED | R3 replay: 6 tiến trình / 1 máy, 2 trận × 6 vòng PASS. Bản map rừng mới: EditMode 129/129, PlayMode 14/14, Windows Mono 223739568 bytes, 3 tiến trình smoke + ảnh player. Chờ duyệt UX/hình ảnh và kiểm thử người mới. [Evidence map](verification/13_forest_lanes_dot.md) · [Replay](verification/13_r3_dot.md). |
| 14 | [Mất kết nối, slot dự phòng và quay lại trận](../prompts/14_disconnect_rejoin.md) | IMPLEMENTED_UNVERIFIED | Loopback 2 tiến trình: CTF, Draft, Battle và host-left PASS; còn các biến thể chuyển cảnh/hết trận. [Evidence](verification/14_reconnect_dot.md). |
| 15 | [Kiểm tra luật, sáu người và hiệu năng](../prompts/15_qa_balance_performance.md) | IMPLEMENTED_UNVERIFIED | Có hồi quy Unity, 6 tiến trình desktop, đo khung kịch bản 3 tiến trình; còn LAN/thời lượng/tải thật. [QA](verification/QA_REPORT.md). |
| 16 | [Build Windows x64 dùng Mono và đóng gói](../prompts/16_windows_mono_build.md) | VERIFIED | Gói Windows Mono không development, đầy đủ runtime, SHA256; bản player smoke hai tiến trình PASS. [Bàn giao](MVP_HANDOFF.md). |
| 17 | [Nghiệm thu MVP và hướng dẫn bước tiếp](../prompts/17_mvp_handoff.md) | IMPLEMENTED_UNVERIFIED | Có bản RC, hướng dẫn và ma trận bằng chứng. Chưa nghiệm thu hình ảnh/người thật/mạng thật hoặc đủ thời lượng. [Bàn giao](MVP_HANDOFF.md). |

## Bước đang làm


- 13/12/2026: Màn chính desktop làm lại theo yêu cầu Tài: năm nút chính, form Tạo/Tìm phòng riêng, nền sa bàn không bị các bảng phụ che. PlayMode 16/16. Tìm phòng bằng IP/cổng hiện có, chưa tự dò LAN. [Bằng chứng Home](verification/desktop-home-ui/README.md).

Bước 00–12 VERIFIED. Chưa đóng nghiệm thu hình ảnh bước 13; Tài yêu cầu tiếp tục các phần độc lập. Bước 14 qua một lượt 2 tiến trình cho ba pha nối lại. Bước 15–17 đang tích hợp/kiểm tra; không lấy kiểm thử cùng máy làm bằng chứng LAN thật.

Editor đã khóa: **6000.7.0f1 (ea2b73bb28cf)**. Bộ cài 6.3 tải trước đó không được dùng cho project.

## Bổ sung kết nối online (13/12/2026)

Đã tách `NetworkSessionService`/`IConnectionProvider`/`DirectIpConnectionProvider`, giữ LAN direct IP và scene serialized hiện có. EditMode 115/115, PlayMode 2/2, build Windows Mono và smoke 2 instance loopback (host/join/ready/scene/return/leave/rehost) PASS. Hướng test Tailscale, đích Steam và phê duyệt package được ghi trong TECH_SPEC; hướng dẫn bạn bè trong PLAYTEST_TAILSCALE. Chưa thử Tailscale nhiều máy thật. [Evidence](verification/transport_abstraction.md). Không thay trạng thái các bước gameplay bên trên.

## Nhật ký

- 13/12/2026 — Bước 13 R2: sửa focus modal, giảm chớp, cột Sáu phe, slider, nhãn toàn màn hình và vùng bấm toggle. Bổ sung test feedback qua mạng và probe Input System. Giữ log replay Start lỗi dù chạy lại đạt; thông báo lỗi và cảnh báo 33/45 giây kiểm trên fixture riêng. Chờ duyệt, chưa mở bước 14.

- 13/12/2026: bước13 thêm guide xem lại, settings cục bộ/cue tự tạo/input gate, nguồn điểm private authoritative và Final tie explanation; polish UI/palette/tên lobby. Backup13-20261213-080226, không git. Final EditMode127/127 PlayMode6/6 giữ126/4 baseline; Mono223726863 bytes;6 peer2 trận×6 vòng tại1080/1440/720 đều exit0, host286+5×90 PASS/lượt,0 FAIL. Ảnh thực và giới hạn trong [evidence13](verification/13_ui_audio_tutorial.md). Giữ IMPLEMENTED_UNVERIFIED chờ techlead/designer; chưa typography110%/usability/error pointer/hearing/LAN thật. Mọi owned Editor/player đã thoát/reaped; tasklist sạch, không bật browser/server.

- 13/12/2026: TechLead duyệt bước12 vòng2; P2 Final overlap hết, đủ6 rows/hạng và gap19.20/38.40px tại1280/2560. Tự chạy EditMode126/126, PlayMode4/4, isolated probes4/4, Mono223707915 bytes/4 DLL byte-identical;6 peer2 trận×6 vòng exit0/cùng Final/exact-once/reset PASS. Manifest446 file không drift; chỉ cập nhật review/status docs, không sửa implementation.4 owned Editor+6 player exit/reaped, tasklist sạch. [Evidence](verification/12_full_match_flow.md); chưa6 máy/LAN vật lý/Tailscale/FPS/default-duration; không làm13/không nghiệm thu MVP.

- 13/12/2026: bước12 rework P2 card Final overlap: layout theo chiều cao thực+gap24 units, giữ6 rows/hạng/font. PlayMode regression RED3/4 gap âm→GREEN4/4, EditMode126/126, Mono223707916 bytes;6 peer2 trận×6 vòng exit0/Final đồng nhất, host294+5×90 checks. Runtime bounds cùng frame ảnh1280/2560 gap19.20/38.40px không giao nhau/mục tiêu/buttons. Giữ IMPLEMENTED_UNVERIFIED chờ techlead/designer re-review. Evidence rework-r2, backup12-r2-20261213-072244;6 Editor+6 player đã thoát/reaped, tasklist sạch. Không làm13/đổi luật/packages.

- 13/12/2026: bước12 MatchCoordinator/server scene barrier, persistent army/field/ledger/morale, Results clock settlement2s trong15s, reliable final tie-break, ContentVersion5, replay reset giữ connection. RED coordinator/results/ranking→final EditMode126/126, PlayMode3/3, Windows x64 Mono223705572 bytes;6 player loopback2 trận×6 vòng exit0, mọi peer cùng final. Screenshot1280/2560 và audit exact-once/baseline tại [evidence](verification/12_full_match_flow.md). Chờ techlead/designer review; chưa làm13. Canonical3 Editor+6 player đã dọn, tasklist sạch Unity/player.

- 13/12/2026: TechLead duyệt bước11 vòng2. Tự chạy EditMode121/121, PlayMode3/3, isolated reviewer probes4/4, Windows x64 Mono Succeeded223682527 bytes;3 managed DLL byte-identical với build coder. Normal rendered3 peer/UI16 và targeted nhóm6/cầu UI24 đều PASS; đã xem1280/2560 và6 camera focus. Bốn lỗi P2 được kiểm lại, không mất baseline test. Chỉ cập nhật review/status docs, không sửa implementation.4 Editor+6 player đã thoát, tasklist sạch, manifest438 file không drift. [Evidence](verification/11_deployment_orders.md). Chuyển11 VERIFIED, chưa làm12.

- 13/12/2026: rework bước11 theo D032:4 P2 có regression RED→GREEN, thêm PlayMode integration Receive→phase cycle→death→mixed recall→input senders và player UI nhóm6 tại cầu. Final EditMode121/121, PlayMode3/3, Windows x64 Mono223682528 bytes; normal smoke3 peer/UI16 và targeted Battle2 nhóm6/UI24 đều exit0/PASS. Ảnh preview thật2560/1280, candidate/hash và logs tại [evidence](verification/11_deployment_orders.md). Fixture nhóm6 giữ quân cả3 peer vòng1, không thay smoke combat thường; chưa full6 vòng/6 máy/FPS. Giữ IN_PROGRESS chờ techlead review. Đã dọn owned Editor/player, tasklist sạch Unity/player.

- 13/12/2026: bước 11 theo D031, chờ techlead review. Sửa Deploy bypass collision và attack không kiểm route bằng RED→GREEN; thêm gate input tactical/text, lọc selection theo chủ/active, tránh click xuyên UI và input CTF chồng pha. Final thật: EditMode 115/115, PlayMode 2/2, Windows x64 Mono BuildReport 223669936 bytes; host+2 client exit 0 cùng kết quả, 16 assertion uGUI/Input System/RPC, Planning mặc định 45s. Ảnh bày trận/battle 2560/1280 và sáu camera căn cứ nằm trong [evidence](verification/11_deployment_orders.md). Giữ nguyên transport abstraction song song; chưa thử 6 máy/người thật, full-flow sáu vòng thuộc bước 12. Đã dọn mọi Editor/player do task bật, không còn Unity.exe/Saban.DevNetwork.exe.

- 12/12/2026: tạo bộ yêu cầu Unity/C#/PC Mono, tối đa 6 người, một minigame cướp cờ; chưa tạo gameplay.
- 12/12/2026: hoàn thành khảo sát 00; chưa có project/Git/Unity. Xác minh patch dự kiến 6000.3.30f1; tải Unity Hub từ CDN chính thức để cài theo yêu cầu người dùng. Chưa chạy compile/tests/build.
- 12/12/2026: Unity Hub 4.0.3 cài và mở thành công, hash/chữ ký hợp lệ. Bước 01 chờ điều khoản/license do người dùng thực hiện. CLI đóng gói bị từ chối truy cập; chưa có Editor hoặc compile/tests/build.
- 12/12/2026: người dùng chọn Unity 6.7; đã xác minh release 6000.7.0f1 và tài liệu Mono tương ứng, cập nhật TECH_SPEC/DECISIONS. Chưa khóa patch/project.
- 12/12/2026: tạo URP project bằng Editor, scaffold và kiểm tra Mono thành công. Chạy scaffold lặp giữ nguyên 32 file; PlayMode 1/1 PASS. Bắt đầu bước 02.
- 12/12/2026: kiểm chứng bước 02 bằng Unity EditMode 18/18 và PlayMode 1/1. Sẵn sàng làm bước 03.
- 12/12/2026: Windows64 Mono smoke build và kết nối hai player cho bước 03 PASS. Đã ghi kết quả và phần nghiệm thu trực quan còn lại.
- 12/12/2026: nghiệm thu trực quan panel DevNetwork bằng hai Windows player có đồ họa, thao tác bằng chuột: host, join, chuyển cảnh, yêu cầu thử, rời phòng và host lại đều PASS. Bước 03 chuyển sang VERIFIED.
- 12/12/2026: bước 04 (Claude Opus 5.5 làm phần Sol theo D018). Có LobbyRoster, payload join, duyệt kết nối đồng bộ, ready/start qua RPC, token reconnect, spawn cân bằng và về Lobby. EditMode 48/48, PlayMode 1/1, build Mono PASS, smoke host+5, người thứ 7, join đồng thời, trùng danh tính, rời rồi thay slot, client Start và vào muộn đều PASS. UI chờ Astra.
- 12/12/2026: bước 04 UI theo yêu cầu người dùng (D020–D022): Home, phòng chờ chọn 1 trong 10 tướng 3D (được trùng), HUD trận, sa bàn 3D lòng chảo Điện Biên dựng bằng code. EditMode 50/50, PlayMode 1/1, build Mono PASS, smoke 10 tiến trình PASS, thử chuột 2 cửa sổ và host + 3 bot PASS. Bước 04 VERIFIED.
- 12/12/2026: làm lại hình ảnh bước 04 theo D023. [10 tướng chibi người](verification/04_chibi_overview.png), UI của Astra, sân khấu và sa bàn mới. Sửa thời điểm công bố Lobby khi gỡ cảnh và bổ sung kiểm tra exception. Windows x64/Mono trong `Builds/Windows-Mono/Chibi/`, EditMode 50/50, PlayMode 1/1, 23 ảnh QA và smoke 10 tiến trình PASS. Xem [kết quả và giới hạn](verification/04_chibi.md).
- 12/12/2026: bước 05. Sol viết lõi Cướp cờ, Astra viết HUD, rồi Codex hết hạn mức trước khi compile. Claude làm tiếp phần Sol (D018, D024): phiên DevCTF cục bộ, input actions, prefab học sinh/cờ, sân, camera, scaffold Editor, 15 test luật, 1 test scene và kịch bản 6 người. EditMode 65/65, PlayMode 2/2, build Windows x64/Mono PASS, review player PASS. Xem [kết quả](verification/05_ctf_local.md).
- 12/12/2026: bước 06 (Claude làm phần Sol theo D018, quyết định D025). Cổng lệnh server `CtfServerRound`, `CtfNetworkState` (RPC intent, snapshot 20 Hz, kết quả NetworkVariable), `NetworkCtfSource`, scene `CtfArena` do scaffold tạo, chuỗi lượt trong `NetworkBootstrap`. EditMode 70/70, PlayMode 2/2, build Windows x64/Mono PASS. Smoke 6 tiến trình (tranh cờ, sai avatar, RequestId trùng, chạm, sau hạn, rate-limit, rời trận khi mang cờ, 36 lần bắt đầu sạch) PASS 3/3; smoke 2 người và phòng chờ PASS. Xem [kết quả](verification/06_ctf_network.md).
- 13/12/2026: bước 07 (Claude làm phần Sol và UI theo D018/D020, quyết định D026–D027). `DraftSession`, `DraftNetworkState`, `NetworkDraftSource`, màn `DraftPanel`, vòng Cướp cờ → Tuyển quân → Bày trận tạm → Kết quả. Theo yêu cầu người dùng: game mở toàn màn hình, Home thêm chi tiết, phòng chờ 6 ô với nút đổi tướng, tên tướng theo binh chủng. EditMode 76/76, PlayMode 2/2, build Windows x64/Mono PASS, smoke 6 tiến trình PASS 2 lần, smoke 2 người PASS 2 ca, smoke phòng chờ và art review toàn màn hình PASS. Xem [kết quả](verification/07_recruitment.md).
- 13/12/2026: bước 08 theo D028. DevCombat chạy đủ một Battle và sang Bày trận vòng 2. Sửa bảo hộ raid kéo dài qua vòng. EditMode 87/87, PlayMode 2/2, build Windows Mono và review player PASS. Xem [kết quả](verification/08_squad_combat.md).
- 13/12/2026: bước 09 theo D029. Host duyệt lệnh, giữ kho và trạng thái tổ quân cả trận, gửi gói đã lọc tầm nhìn. Smoke host và 2 khách, test 36 tổ, EditMode 89/89, PlayMode 2/2 và build Windows Mono PASS. Xem [kết quả](verification/09_squad_combat_network.md).
- 13/12/2026: bước 10 theo D030. Sáu vị trí, sa bàn Điện Biên, dự báo oanh kích và sửa cầu. Ba tiến trình nhận cùng cảnh báo và trạng thái cầu. EditMode 92/92, PlayMode 2/2, Windows Mono và smoke PASS. [Kết quả](verification/10_dien_bien_map.md).

## 13/12/2026 · Giao diện phòng chờ và nền tảng bàn giao đồ họa
- Phòng chờ desktop: lưới ghế 3×2, nút mời của chủ phòng, sao chép/dán IP:cổng; không đổi quy tắc kết nối. Hướng dẫn và Cài đặt dùng chung màu với menu chính. **PlayMode 17/17**. [Bằng chứng](verification/13-dot-lobby-desktop/README.md).
- Địa hình R3 còn là bản thử riêng: [so sánh và hồi quy](verification/landscape-preview/README.md). [Brief cho Astra](ASTRA_ART_HANDOFF.md). Chưa nghiệm thu đồ họa đích, người chơi mới hoặc 6 máy vật lý.


## 13/12/2026 · Gói Windows tích hợp Woodland của Astra
- [Bản ứng viên và bằng chứng](verification/astra-woodland/integrated-candidate/README.md). 132/132 EditMode, 17/17 PlayMode. Bản Windows chạy Direct3D 11 và vào lại qua ba pha bằng hai tiến trình. Gói trước không bị ghi đè.
- [Ảnh gameplay 1920×1080 và 2560×1600](verification/astra-woodland/README.md). Mặc định dùng cảnh mới, không đổi luật, đường đi, điều khiển hay mạng. Công việc kiểm thử 6 máy thật/thời lượng chuẩn và duyệt art vẫn mở.

## 13/12/2026 · Bản chơi Đường tiếp tế 1954
- Chế độ bàn cờ riêng, một nhân vật, gieo một lần/lượt, nhận/giao gạo, hai thẻ cản nhau không mất lượt. Có chơi với máy, chung máy và LAN. Không thay bản Astra hiện có.
- Gói mới `Builds/Windows-Mono/RC-DuongTiepTe-1954-R3-Player.zip`. Sáu tiến trình nội bộ chạy đủ 8 vòng và đồng nhất kết quả. [Tư liệu lịch sử và báo cáo](verification/supply-1954/README.md). Chưa thử LAN 6 máy vật lý hoặc tái dựng địa hình 3D.

- 13/12/2026: **Đường tiếp tế 1954 Woodland 3D R2**: giữ luật xúc xắc, đưa nhân vật và ô đi vào cảnh quan Woodland; không còn căn cứ chiến thuật. Astra đã rà và chỉnh cảnh quan. [Bản Windows và kiểm tra](verification/supply-3d/README.md).
- 13/12/2026: Đường tiếp tế 1954 Mường Thanh R1 nâng cấp bản đồ 3D theo nguồn địa phương, giữ luật chơi và bản Woodland cũ. [Nguồn, bản build và kiểm tra](verification/muong-thanh-3d/README.md).
- 13/12/2026: Bản Mường Thanh 36 ô R3, dành cho 2–6 người, mở hai nhánh và chỉnh cảnh quan. [Bản build và kết quả](verification/muong-thanh-36/README.md).
- 13/12/2026: Mường Thanh 50 ô: 8 ngã rẽ, đường cong di chuyển và màu phân biệt lối. [Bản chạy, ảnh, kiểm thử](verification/muong-thanh-50/README.md).
- 13/12/2026: Bản cảnh quan 1954 R2 giữ bàn 50 ô; thêm rừng, Ctrl/WASD xem đường, hiệu ứng ô và hành trang riêng theo lượt. [Bản chạy và kiểm tra](verification/muong-thanh-1954-scenery/README.md).
- 13/12/2026: Đỉnh Đồi R2 sửa nền đặt ô, sân phẳng 3 ô trên đỉnh và đường leo không có ô giữa dốc. [Ảnh và kết quả kiểm tra](verification/muong-thanh-summit/README.md).
- 13/12/2026: Dấu Tích 1954 thêm cụm sân bay dã chiến, ngoại hình hầm Đờ Cát và lán dân công trên bàn 50 ô. [Nguồn, ảnh và kiểm thử](verification/muong-thanh-period-tableaux/README.md).
- 13/12/2026: Vật dụng R2 thêm sáu món, minigame và quà theo hạng, Hộp đen chỉ quay cho hạng 1 từ vòng 3. [Bản chạy và kiểm thử](verification/muong-thanh-items/README.md).

### HUD Desktop · Mường Thanh 50 ô
Windows Mono, giao diện biểu tượng/hover riêng theo lượt, camera ngang và xa hơn; kho/phần xuất phát dễ nhận ra. EditMode 149/149 và PlayMode 18/18. Xem [bằng chứng](verification/muong-thanh-hud-gon/README.md).

### Bấm Tương Tác
Chuyển sang thao tác trên bản đồ và nút biểu tượng, bỏ hàng tên mục tiêu; [kiểm chứng](verification/muong-thanh-bam-tuong-tac/README.md).

### Blame the Dice! · Windows 64-bit
Tên chính tiếng Anh, bàn 60 ô với 11 ngã rẽ, chuột/Space, ô bom bốn tim, túi đồ riêng. Đã push mã nguồn nhánh main và dọn build cũ. [Kiểm chứng](verification/muong-thanh-60-lobby/BlameTheDice/README.md).
