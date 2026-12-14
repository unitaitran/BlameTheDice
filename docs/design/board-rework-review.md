# Board rework: art and gameplay acceptance

Review the current map in the Windows player against the user’s visual reference before calling it finished. Start with a layout and player-camera shot, not a collection of props.

| Board | What must read from gameplay | What must read at overview |
| --- | --- | --- |
| Điện Biên Phủ | The foothill and summit paths diverge cleanly; curves are broad and two branch destinations remain in frame. | A broad wooded basin with Nậm Rốm, two bridges and independent paths on the slopes. |
| Bạch Đằng | A coherent shore, dock or bridge; tide state changes the usable option, not marker visibility. | A single winding river between connected banks, not islands in open water. |
| Thành cổ Quảng Trị | A recognizably pale arched public gate and a clear path along its moat or plaza. | A square moat, public memorial lawn and plaza, with a branching fictional board layout. |
| Địa đạo Củ Chi | A clear, visually tight visitor entrance and lower camera-visible passages; player and both choices remain visible. | A stylized below-grade cutaway, not an overhead surface park; the fictional walk loops connect. |

Use the source photos for present-day landmarks, terrain silhouettes and atmosphere. All playable routes are invented. Do not treat the game as an exact historical site survey.

Playable standards:
- 60 playable spaces per board (Nậm Rốm remains an alternate Điện Biên Phủ preset).
- Ordinary spaces remain identifiable as simple inlays; their icon treatment is deliberately distinct from special spaces. Use both close and overview checks.
- In a LAN lobby, the host applies a map; the guest can browse. For play with bots, the local player applies it.
- A roll can be sent by the active player's button or Space, including when camera exploration is active. Validate with two users who have the same nickname.
- Board matches switch through a rules/ready page and into an arena with the board hidden. Do not begin before all present human seats are ready. Minigame rank still sets the next board turn order.
- Check EditMode and PlayMode, the desktop picker, both roll controls, each board's alternate state, and the native LAN round. Record separate physical-machine tests separately from tests using two processes on one machine.

Relevant executable proof modes: -supply-picker-proof; -supply-first-turn-proof preview-space / preview-click; -supply-ready-ui-proof and -supply-mini-wait-proof, optionally with -supply-arena-ui-proof; -supply-picker-lan-proof with -supply-mini-wait-proof and -supply-smoke host/client. Existing tide, weather and museum motion proofs remain in use.
