[CmdletBinding()]
param([Parameter(Mandatory)][string]$PackageDirectory,[string]$GitHubReleaseJson)
$ErrorActionPreference='Stop'
$manifest=Get-Content -LiteralPath (Join-Path $PackageDirectory 'stage/DiRT2VR/package.json') -Raw | ConvertFrom-Json
$release=Get-Content -LiteralPath (Join-Path $PackageDirectory 'release.json') -Raw | ConvertFrom-Json
if ($manifest.Channel -notin @('Stable','Experimental') -or $manifest.Version -notmatch '^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$') { throw 'Invalid package channel/version' }
$experimental=$manifest.Channel -eq 'Experimental'
if ($manifest.Files.'DiRT2VR/payload/direct-host.dll' -or $manifest.Files.'DiRT2VR/payload/direct-client.dll') {
    if (!$experimental) { throw 'Direct multiplayer providers belong to the Experimental channel.' }
    foreach ($role in 'host','client') {
        $key="DiRT2VR/payload/direct-$role.dll"
        if ((Get-FileHash -LiteralPath (Join-Path $PackageDirectory "stage/$key")).Hash -ne $manifest.Files.$key) { throw "Direct $role library differs from its manifest." }
    }
}
if ($release.tag_name -cne "v$($manifest.Version)" -or $release.prerelease -isnot [bool] -or $release.prerelease -ne $experimental -or $release.make_latest -cne $(if($experimental){'false'}else{'true'})) { throw 'Release designation does not match the packaged channel' }
$names=@("DiRT2VR-$($manifest.Version)-Setup.exe","DiRT2VR-$($manifest.Version).zip",'SHA256SUMS.txt')
# The warm-up arena of the Direct lobby, where this package has one.
$arena=@(Get-ChildItem -LiteralPath $PackageDirectory -Filter 'DiRT2VR-warm-up-arena-*.zip' -File)
$names+=@($arena | ForEach-Object Name)
foreach ($name in $names) {
    if (!(Test-Path -LiteralPath (Join-Path $PackageDirectory $name))) { throw "Release asset missing: $name" }
}
if ($GitHubReleaseJson) {
    # Supply the draft release JSON from: gh api repos/preseznik/DiRT2VR/releases/<id>
    $remote=Get-Content -LiteralPath $GitHubReleaseJson -Raw | ConvertFrom-Json
    if ($remote.tag_name -cne $release.tag_name -or $remote.prerelease -isnot [bool] -or $remote.prerelease -ne $experimental) { throw 'GitHub release channel/tag differs from the package; do not publish' }
    if (@($remote.assets).Count -ne $names.Count) { throw "Only these files belong in the release: $($names -join ', ')" }
    if ($manifest.Files.'DiRT2VR/payload/direct-host.dll' -and $arena.Count -ne 1) { throw 'The warm-up arena is missing: players of this version could not download it.' }
    foreach ($name in $names) {
        $asset=@($remote.assets | Where-Object name -CEQ $name)
        if ($asset.Count -ne 1 -or $asset[0].state -ne 'uploaded' -or $asset[0].digest -cne ('sha256:'+(Get-FileHash -LiteralPath (Join-Path $PackageDirectory $name)).Hash.ToLowerInvariant())) { throw "Uploaded release asset differs: $name" }
    }
}
Write-Output "PASS release $($release.tag_name): $($manifest.Channel), prerelease=$($release.prerelease), make_latest=$($release.make_latest)"
