# Blame the Dice | Lamplight Stories
**Map selection:** Củ Chi · **Vietnamese title:** Chuyện dưới ánh đèn · **Proposed map ID:** `cu_chi_lamplight`
Design only. 2–6 players. A fictional museum diorama inspired by civilian memory and objects, not a reconstruction, a real tunnel map, or a tactical simulation.

## Sources and historical boundaries
The city tourism site describes Bến Dược and Bến Đình, the memorial at Bến Dược, and cassava with sesame salt as part of the interpretive visitor experience. The city's Mặt trận Tổ quốc records a visit honoring history and describing a living-history exhibition. These sources inform display subjects and tone, not the dimensions, position or architecture of any real space. [TP.HCM Tourism: Địa đạo Củ Chi](https://hello.hochiminhcity.gov.vn/vi/discover/dia-dao-cu-chi) · [Ủy ban MTTQ Việt Nam TP.HCM: Hoạt động về nguồn](https://ubmttq.hochiminhcity.gov.vn/tin-tuc/chitiet/7588/uy-ban-mttq-viet-nam-quan-4-to-chuc-hoat-dong-ve-nguon-tai-den-ben-duoc-dia-dao-cu-chi-va-vung-giai-phong)

The landscaped garden, courtyard, rooms, access ramps, timing, exhibits and objects are original gameplay assets, not reproductions of historical plans or period-authenticated models. Show cassava, a generic woven basket and a generic lamp as interpretive objects. Do not depict or model real tunnels, passage configurations, historic access points or other wartime mechanisms. No weapon props, combat, items targeting others, or play/scoring at memorials. Put context in a skippable lobby card and map info.
See [the three-board treatment](ba-board-tiep-theo.md) and the weather-driven [Quảng Trị spec](quang-tri-board-spec.md).

## Loop: curate a display with a lit viewing slot
Roll (Space or click); walk automatic pips; choose when reaching a junction; final landing at a display resolves once. Exhibits grant one card in their respective collection category, only when that district's spotlight is active (see table); no charges, draw randomness, or race for a shared resource. Empty/unlit/duplicate stops simply end the turn. Hold max one card each (Garden, Craft, Everyday). Exact landing on a Curator desk with all 3 shows a single button, opening a showcase. Click to score and clear inventory, or decline. Showcase is an optional visual celebration (skip or reduce motion); never blocks input for more than half a second. At the end of 9 complete rounds, most showcases win; then most unique held cards; ties are shared. Local active player sees their cards and action prompt; spectators/other clients see only completed showcase count. Collection is map-specific; no damage, food economy, tide, route closure, or punitive light meter. Lighting changes which display is useful, never where you can walk. Preview the next 2 spotlit categories with shape/icon (playable UI), but optional cultural explanation is hover only.

## Graph, view and snapshot
IDs are stable. Main clockwise ring `i -> (i+1) mod 60` always exists; a link spends one pip. Main walk zones: 00–14 Surface Garden at elevation 0; 15–29 Surface Courtyard at elevation 0; 30–44 Gallery East at elevation -3 scene units; 45–59 Gallery West at elevation -3 scene units. The gallery is a broad museum cross-section, not enclosed corridors. Ramp transitions are styled as fictional accessible visitor routes, not as historical tunnel access. For mixed-elevation edges, plan these as routes climbing along park contours and visible from outgoing camera, not vertical hops. All links always open even if no display is lit there. Exact placements:

| IDs | District palette & distinct shape cues | Nodes and roles |
|---|---|---|
| 00–14 | Garden: cassava leaves and outdoor stands, pale compacted path | Start 00, 10; Garden cards 03, 07, 11, 14 |
| 15–29 | Courtyard: straw/bamboo textures, rectangular kiosks, large plaza silhouette | Start 15, 25; Craft cards 16, 19, 23, 29 |
| 30–44 | East gallery: amber clay and broad glass/museum display silhouettes | Start 30; Everyday cards 32, 35, 39, 43 |
| 45–59 | West gallery: gray-blue plaster, round desk/light pools, ornate no-architecture-specific artifacts | Start 45; Curator desks 46, 49, 54, 58 |

All other nodes are plain floor without raised plates. Start allocation 00, 30, 15, 45, 10, 25. Main ramp flight link 29→30 with walk camera reveal; outward ramp 59→00. Six optional one-pip links only:

| At | Normal | Optional | Why choose |
|---|---|---|---|
| 05 | 06 (Garden 07 soon) | 19 (Craft) | Follow today's garden spotlight or enter the craft courtyard |
| 12 | 13 (Garden 14 soon) | 35 (Everyday) | Decide whether to descend to the current lit collection |
| 22 | 23 (Craft) | 11 (Garden) | With one pip choose directly between different card categories |
| 27 | 28 (Craft 29 soon) | 46 (Curator) | Continue looking for missing craft card or bring a full set to a desk |
| 37 | 38 (Everyday 39 soon) | 54 (Curator) | Compare one-stop cash-in with reaching the next everyday display |
| 52 | 53 (Curator 54 soon) | 07 (Garden) | Leave gallery for next garden spotlight or finish a set |

Weather is not used. Host starts round 1 lit Garden+Craft, round 2 Craft+Everyday, round 3 Everyday+Garden; repeat ([(round-1)%3]). Every collection is lit two thirds of the time. Both desks and paths remain legible at all times (desks always illuminated). Start-round event precedes first roll, replicated as explicit round and bitmask; clients render based on snapshot, never calculate rewards from materials or their local clock. Minigame/chapter changes do not alter round spotlight unexpectedly; reconnect restores round/spotlight/cards and received landing token. Only issue card when host verifies category lit and one claimed landing token. Do not use museum spotlight location to hint at the real site.

## Camera and 3D quality gate
- Broad three-quarter tracking camera aimed below crown so the board, terrain cross-section and character face share the frame. All playable walkways at least two avatar widths. On changes, ease follower position and bias gives next 2 nodes context. Use stable Y-up and fixed clockwise sense; no jump, roll tilt or sudden 180-degree reversal. At forks hold focus on both directions without auto-choosing. Ctrl toggles board preview, WASD pans; exit resumes subject without changing cursor/choice.
- Default view renders garden/courtyard above the cut section and shows layers at outer edges. Author gallery ceilings/overhead foreground at room granularity, never make floor/collider visibility depend on alpha. Fade only occluders between focus camera and avatar/playable junction; don't fade unrelated roofs. Camera-bound overlay (no alpha road) for next-node route markers; at least two distinct destination labels via icons and hover. Keep roof/back wall half silhouettes as edge hints and expose plaza from map-preview. Select lower visual tiers by baking ambient shadows and pin lights. Do not implement blacked-out rooms or eye-piercing flicker. Rounds use quiet 220–350 ms spotlight cross-fade; reduced-motion mode makes visual transition instant and eliminates celebration movement.
- Acceptance capture (QA target, not a benchmark): 1080p and 1440p desktop; on 24 seeded branch/portal decisions, no avatar fully hidden for >150 ms; no off-screen selected destination marker when control is released to player; selected path always identifiable in a grayscale screenshot with effects off. Follow settle within 600 ms and no single-frame camera displacement above 10% of screen width at transition in normal mode. On the baseline RTX 5060/32 GB profile, test 6 occupants at 1080p Medium with frame-time p95 ≤16.7 ms over a 2-minute loop, including layer crossings, after warm-up; record hardware/settings and failures. Watch avoiding extra shadow-casting lights from each spotlight; original 3D props and readable floor decals, not a flat screenshot.
- Required scenes/screens: daytime courtyard wide shot; surface→gallery transition captured before/during/after; lower gallery with foreground masked; branch choice with icon previews in grayscale; active vs spectator UI side by side. Compare keeping upper scenery present vs stronger mask on same prerecorded route.

## Verification checklist
1. Validate 60 IDs, 60 main + six optional links, full directed reachability from all starts in all 3 lighting states; roles disjoint and no gameplay inside a memorial representation.
2. Round 1, from 12 with one pip, 13 and 35 selectable; 35 awards nothing while unlit. Round 2 identical routes; 35 awards Everyday once. Passing 35 without stopping awards nothing in either round. Duplicates give no score.
3. Round 3 from 22 with one pip, 23 and 11 both selectable; only 11 grants a card under that phase. Active sees personal state; spectator can't inspect it. From 27 with one pip, 46 only offers Deposit if all three held; exact landing needs one host-validated action; no replay double score.
4. Gameplay compare with two existing designs: Bạch Đằng tide changes travel edges, Quảng Trị rain closes specific shortcuts, Củ Chi light changes eligible collection without closing any route. Run 2/4/6-player 9-round tests; if no player completes a set, adjust kiosk location/frequency before broadening deck/roll. At each route-choice marker show both card category and active/idle status, not gratuitous explanations.
