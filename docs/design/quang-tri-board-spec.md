# Blame the Dice | Echoes of the Thạch Hãn
**Vietnamese:** Ký ức bên Thạch Hãn · **Map id (proposed):** `quang_tri_echoes`
Second board design draft for 2–6 players. Not an archaeological map or an event reconstruction.

## Historical reference vs. gameplay
- The Nguyễn-era citadel began as earthworks; in 1837 under Minh Mạng it was rebuilt in fired brick. Use weathered reddish masonry as a distant material cue, not as a scaled reconstruction. [Phường Quảng Trị: Lịch sử hình thành](https://phuongquangtri.quangtri.gov.vn/l%E1%BB%8Bch-s%E1%BB%AD-h%C3%ACnh-th%C3%A0nh)
- The modern memorial landscape commemorates 1972. The province documents a park/plaza, remembrance buildings and a lantern tradition on the Thạch Hãn. Depict the water and tree-lined banks, but separate today's remembrance from 1972. No memorial, grave or ceremony is a tile, shortcut, obstacle or score source. [Du lịch Quảng Trị: Khát vọng hòa bình](https://dulich.quangtri.gov.vn/vi/detailcultural/?id=culture_395&t=thanh-co-quang-tri-khat-vong-hoa-binh)
- All districts, footsteps, archive material, rain schedule and route connections below are fictional. Collect illustrated reproductions from public-facing kiosks, never artifacts picked from ruins. No re-enactment, militarized objectives, combat, explosives, or injury. Place map note in lobby preview / pause, not persistent HUD.

## Core loop and UI
Roll (Space) → walk remaining pips on highlighted links → if more than one link is open, choose when reaching its junction → resolve only the final landing → finish. On each Archive landing, automatically take a missing matching icon (paper photo, pencil sketch, postcard); duplicates yield nothing. Hold at most one of each. On any Exhibit landing with all three, display one Deposit icon; clicking consumes the set and scores 1. No other action is required or permitted on this map. Public scoreboard shows completed sets; held cards visible only to active owner, and hover explains icons. A player who loses connection cannot block others; retain existing board reconnect policy. Do not add PvP items or damage to this preset. First-pass match: 8 rounds, finish all players' last round, rank by most completed sets then unique held cards; exact tie is shared. No auto-roll, exact landing bonus for passing, or points for visiting real memorials.

## Graph (60 nodes, directed)
Every integer ID below is one node. Main ring edges are i → i+1 for 00–58 and 59 → 00; all always open. A link costs exactly one pip, irrespective of render length; never draw a direct ray when terrain suggests otherwise. No reverse edge and no hidden adjacency. Add **only** the six directed edges below; each can depart toward another district rather than rejoining the next node. Ordering/render is clockwise. Origins are distinct.

| IDs | District / camera silhouette | Non-ordinary IDs |
|---|---|---|
| 00–14 | Lantern Street / pale lime plaster, indigo awnings and sheltered high street | 00 Start; 02, 07, 11, 14 Photo kiosks |
| 15–29 | Brick Gardens / terracotta edging, tree-canopy and garden retaining terraces with broad flat landings | 15 Start; 16, 21, 25, 29 Sketch kiosks |
| 30–44 | River Walk / bluish water, reeds, wide raised path, with two low shortcut approaches visually below it | 30, 40 Start; 32, 35, 39, 44 Postcard kiosks |
| 45–59 | Exhibit Square / shaded civic plaza, warm interior glow and paper displays; no shrine silhouettes | 45, 55 Start; 46, 50, 53, 58 Exhibits |

Remaining IDs are ordinary footsteps with no raised marker. Joiners allocate six start slots in order 00, 30, 15, 45, 40, 55. Never award a kiosk/win on initial placement. Reward nodes are walk-level on flat walkways, with icon and ring visible for color-blind users; block view-obscuring foliage behind them. Present previews at desktop 1920×1080 and 2560×1440.

| Junction | Stay on clockwise ring | Take branch | Choice |
|---|---|---|---|
| 04 | 05; nearby Photo 07 | 21; land on Sketch with one pip | Begin a set or fill its second slot |
| 12 | 13; nearby Photo 14 | 32; land on Postcard with one pip, dry only | Get the river card now vs. guarantee a sheltered path |
| 24 | 25; land on Sketch with one pip | 46; land on Exhibit with one pip | Collect if missing vs. cash out an existing set |
| 34 | 35; land on Postcard with one pip | 50; land on Exhibit with one pip, dry only | Finish collecting vs. cash out |
| 42 | 43; nearby Postcard 44 | 07; land on Photo with one pip | Keep shopping on the bank vs. return to town |
| 54 | 55; nearby Exhibit 58 | 25; land on Sketch with one pip | Stay close to multiple deposits vs. get a missing card |

### Rain state and acceptance
Host-owned state changes only at the start of a round. Default: rounds 3, 6, 9… Rain, all other rounds Dry. Rain blocks only 12→32 and 34→50; main ring 12→13 and 34→35 still open. The Postcard at 32 and Exhibit at 50 remain on the safe high walkway and reachable by ring. A saved turn keeps the serialized round's weather. No mid-roll forced stop, teleport, timing pressure or unexpected drowning. Forecast icon at a junction uses slash + closed-gate shape and plain-language hover. Keep bridge/river labels hover-only. In reduced-motion mode replace animated rain with static sign + wet reflections; branch preview stays legible.
1. Assert 60 unique IDs, 60 mandatory links, six unique origins, 66 edges Dry / 64 Rain; from each node, traverse to all 59 others in both modes. No start is a reward.
2. At 12 with one pip Dry, legal destinations are 13 or 32; Rain only 13. At 34 with one pip Dry, 35 or 50; Rain only 35. Verify preview and host validation agree; a Rain client requesting blocked link is rejected without spending a pip.
3. Player at 24 with a full set and one pip can go to 46 and Deposit once, or move to 25 and receive no duplicate. Player with one extra pip via 46 does not Deposit just for crossing it. Inventory remains private to same player; observers see set count only.
4. Playtest eight rounds with 2/4/6 players: mock representative scripted route scoring, then target most live players completing a set. If not, tune kiosk placement rather than add free rewards. Report route-use rates; if a branch's take rate is below 15% or above 85% over 20 relevant visits, inspect preview clarity and destination balance before adjusting nodes.
5. Each route line follows a legible environmental path at desktop size. Four distinct districts with no floating discs or scenery cutting across travel; six departures do not appear to rejoin at the next junction. Each point on both low shortcuts has a visible adjoining playable or closed approach, not intersecting building or deep water. UI accepts keyboard route navigation and equivalent mouse selection without always-on descriptions.

## Prototype Unity

The live layout uses the same fictional districts and 60 node centers as the data draft but replaces the draft's long diagonal paths. Live shortcuts: 4→11, 12→20, 24→31, 34→42, 44→51 and 52→59. Only 12→20 and 34→42 close in rain (rounds 3, 6 and 9); the raised clockwise ring stays open. The live per-node placements are in `Game/Assets/_Saban/Scripts/Core/QuangTriBoard.cs`.

Get a copy by stopping on an archive space; simply passing it doesn't grant one. Keep the three types private. One copy of each makes a set, which is scored only at an exhibit desk. Unsubmitted copies break ties on submitted sets. Minigames set the next turn order; there are no attack items or playable combat around the exhibits.
