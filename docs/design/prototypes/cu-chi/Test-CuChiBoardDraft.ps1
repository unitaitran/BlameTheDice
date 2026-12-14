$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $PSScriptRoot 'CuChiBoardDraft.cs')
$board = [BlameTheDice.Design.CuChi.CuChiBoardDraft]
$card = [BlameTheDice.Design.CuChi.Card]
function Assert([bool]$ok, [string]$detail) { if (-not $ok) { throw $detail } }

Assert ($board::Nodes.Count -eq 60 -and $board::Links.Count -eq 66) '60 nodes, 66 links expected'
Assert (($board::Starts -join ',') -eq '0,30,15,45,10,25') 'fixed spawn order'
Assert (($board::Nodes | Where-Object Kind -eq Start).Count -eq 6) 'six unique starts'
Assert (($board::Nodes | Where-Object Kind -eq Curator).Count -eq 4) 'four curator desks'
Assert (($board::Nodes | Where-Object Kind -eq Display).Count -eq 12) 'twelve displays'
foreach ($name in @('Garden', 'Craft', 'Everyday')) {
    Assert (($board::Nodes | Where-Object Collection -eq $name).Count -eq 4) "four $name displays"
}
foreach ($district in @('Garden', 'Courtyard', 'GalleryEast', 'GalleryWest')) {
    Assert (($board::Nodes | Where-Object District -eq $district).Count -eq 15) "fifteen nodes in $district"
}
$optional = $board::Links | Where-Object IsOptional
Assert (($optional | ForEach-Object { "$($_.From)>$($_.To)" }) -join ',' -eq '5>19,12>35,22>11,27>46,37>54,52>7') 'exact optional routing'
foreach ($edge in $optional) {
    Assert ($board::Nodes[$edge.From].District -ne $board::Nodes[$edge.To].District) 'every branch leads to another district'
}
Assert (($board::Links | Where-Object IsLayerCrossing).Count -eq 5) 'five fictional layer crossing edges, including two on ring'
foreach ($r in 1..3) {
    $light = $board::SpotlightForRound($r)
    Assert ($light -eq $board::SpotlightForRound($r + 3)) 'three-phase repetition'
    $exits = @{}
    foreach ($id in 0..59) {
        Assert ($board::Nodes[$id].Id -eq $id) "stable ID $id"
        $exits[$id] = @($board::GetExits($id) | ForEach-Object To)
        Assert ($exits[$id] -contains (($id + 1) % 60)) "clockwise ring broken at $id"
    }
    $lit = @($board::Nodes | Where-Object { $board::EligibleNewCard($_.Id, $light, $card::None) -ne $card::None })
    Assert ($lit.Count -eq 8) 'exactly 8 eligible displays in a phase'
    foreach ($start in 0..59) {
        $seen = [System.Collections.Generic.HashSet[int]]::new()
        $q = [System.Collections.Generic.Queue[int]]::new()
        [void]$seen.Add($start); $q.Enqueue($start)
        while ($q.Count -gt 0) {
            foreach ($next in $exits[$q.Dequeue()]) { if ($seen.Add($next)) { $q.Enqueue($next) } }
        }
        Assert ($seen.Count -eq 60) "not fully connected from $start in phase $r"
    }
    Write-Output "PASS: phase $r ($light), 66 links and 60/60 reachable from every start; 8 awards"
}
Assert ($board::EligibleNewCard(35, $board::SpotlightForRound(1), $card::None) -eq $card::None) '35 unlit in phase one'
Assert ($board::EligibleNewCard(35, $board::SpotlightForRound(2), $card::None) -eq $card::Everyday) '35 eligible in phase two'
Assert ($board::EligibleNewCard(35, $board::SpotlightForRound(2), $card::Everyday) -eq $card::None) 'duplicates denied'
Assert ($board::EligibleNewCard(23, $board::SpotlightForRound(3), $card::None) -eq $card::None) '23 unlit phase three'
Assert ($board::EligibleNewCard(11, $board::SpotlightForRound(3), $card::None) -eq $card::Garden) '11 active phase three'
Assert ($board::CanShowcase(46, $board::CompleteSet) -and -not $board::CanShowcase(46, $card::Craft) -and -not $board::CanShowcase(47, $board::CompleteSet)) 'desk and complete set required'
Write-Output 'PASS: reward eligibility, stable junctions and showcase preconditions'
