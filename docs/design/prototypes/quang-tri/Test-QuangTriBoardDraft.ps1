$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $PSScriptRoot 'QuangTriBoardDraft.cs')
$board = [BlameTheDice.Design.QuangTri.QuangTriBoardDraft]
function Assert([bool]$condition, [string]$detail) {
    if (-not $condition) { throw $detail }
}
Assert ($board::Nodes.Count -eq 60) '60 nodes expected'
Assert (($board::Nodes | Where-Object Kind -eq Start).Count -eq 6) 'six starts expected'
Assert (($board::Nodes | Where-Object Kind -eq Exhibit).Count -eq 4) 'four exhibits expected'
Assert (($board::Nodes | Where-Object Kind -eq Archive).Count -eq 12) 'twelve archives expected'
Assert (($board::Starts -join ',') -eq '0,30,15,45,40,55') 'stable seating order'
foreach ($artifact in @('Photo', 'Sketch', 'Postcard')) {
    Assert (($board::Nodes | Where-Object Artifact -eq $artifact).Count -eq 4) "four $artifact archives expected"
}
foreach ($district in @('LanternStreet', 'BrickGardens', 'RiverWalk', 'ExhibitSquare')) {
    Assert (($board::Nodes | Where-Object District -eq $district).Count -eq 15) "fifteen nodes in $district expected"
}
$coordinates = $board::Nodes | ForEach-Object { "$($_.Center.X),$($_.Center.Z)" }
Assert (($coordinates | Sort-Object -Unique).Count -eq 60) 'projected centers cannot overlap'
foreach ($rain in @($false, $true)) {
    $exits = @{}
    $edges = 0
    foreach ($id in 0..59) {
        Assert ($board::Nodes[$id].Id -eq $id) 'node IDs must match array order'
        $exits[$id] = @($board::OpenExits($id, $rain) | ForEach-Object To)
        Assert ($exits[$id] -contains (($id + 1) % 60)) "ring edge from $id is mandatory"
        $edges += $exits[$id].Count
    }
    $expected = if ($rain) { 64 } else { 66 }
    Assert ($edges -eq $expected) "wrong edge count in rain=$rain"
    foreach ($start in 0..59) {
        $seen = [System.Collections.Generic.HashSet[int]]::new()
        $q = [System.Collections.Generic.Queue[int]]::new()
        [void]$seen.Add($start); $q.Enqueue($start)
        while ($q.Count -gt 0) {
            foreach ($i in $exits[$q.Dequeue()]) {
                if ($seen.Add($i)) { $q.Enqueue($i) }
            }
        }
        Assert ($seen.Count -eq 60) "node $start cannot reach all nodes in rain=$rain"
    }
    foreach ($branch in $board::Links | Where-Object IsBranch) {
        Assert ((($branch.To - $branch.From + 60) % 60) -ge 12) 'branch rejoins main itinerary too soon'
        Assert ($board::Nodes[$branch.From].District -ne $board::Nodes[$branch.To].District) 'branch must reach different district'
        Assert (($exits[$branch.From] -contains $branch.To) -eq $branch.IsOpen($rain)) 'branch open state mismatch'
    }
    Write-Output "PASS: $edges edges, every node reaches 60/60 (rain=$rain)"
}
Assert (($board::OpenExits(12, $true).To -join ',') -eq '13') '12→13 remains when low shortcut closes'
Assert (($board::OpenExits(34, $true).To -join ',') -eq '35') '34→35 remains when low shortcut closes'
Assert (($board::OpenExits(12, $false).To -join ',') -eq '13,32') 'dry fork 12'
Assert (($board::OpenExits(34, $false).To -join ',') -eq '35,50') 'dry fork 34'
Assert (-not $board::IsRainRound(1) -and $board::IsRainRound(3) -and $board::IsRainRound(6) -and -not $board::IsRainRound(8)) 'round schedule'
Write-Output 'PASS: roles, districts, distinct centers, cross-district routing and weather alternates'
