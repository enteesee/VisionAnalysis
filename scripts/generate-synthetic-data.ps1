<#
.SYNOPSIS
    Generates 100% synthetic Vision_Log data (Matching CSV, Align CSV, Overlay & Origin PNGs)
    for local testing and CI UI screenshot verification. Contains no real factory data.
#>
param(
    [Parameter(Mandatory = $false)]
    [string]$OutDir = (Join-Path $env:TEMP "VisionAnalysis_Synthetic_Log")
)

$ErrorActionPreference = "Stop"
$inv = [System.Globalization.CultureInfo]::InvariantCulture

function Fmt([double]$v, [string]$f = "0.###") {
    return $v.ToString($f, $inv)
}

function NextGaussian([System.Random]$rng, [double]$mean, [double]$sd) {
    $u1 = 1.0 - $rng.NextDouble()
    $u2 = 1.0 - $rng.NextDouble()
    $z = [Math]::Sqrt(-2.0 * [Math]::Log($u1)) * [Math]::Sin(2.0 * [Math]::PI * $u2)
    return $mean + $sd * $z
}

function New-SyntheticImage {
    param(
        [string]$Path,
        [double]$MarkX,
        [double]$MarkY,
        [double]$DlX,
        [double]$DlY,
        [string]$Label,
        [bool]$IsOverlay
    )
    $w = 640
    $h = 480
    $bmp = New-Object System.Drawing.Bitmap($w, $h)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias

    # Dark camera sensor background
    $bgColor = if ($IsOverlay) { [System.Drawing.Color]::FromArgb(20, 26, 36) } else { [System.Drawing.Color]::FromArgb(28, 32, 40) }
    $g.Clear($bgColor)

    # Subtle sensor grid
    $gridPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(38, 48, 64), 1)
    for ($x = 0; $x -lt $w; $x += 40) { $g.DrawLine($gridPen, $x, 0, $x, $h) }
    for ($y = 0; $y -lt $h; $y += 40) { $g.DrawLine($gridPen, 0, $y, $w, $y) }

    # Synthetic substrate edge & fiducial cross centered near DL point (or Mark point)
    $fx = if ($DlX -gt 0 -or $DlY -gt 0) { [int][Math]::Round($DlX) } else { [int][Math]::Round($MarkX) }
    $fy = if ($DlX -gt 0 -or $DlY -gt 0) { [int][Math]::Round($DlY) } else { [int][Math]::Round($MarkY) }
    $fx = [Math]::Max(60, [Math]::Min($w - 60, $fx))
    $fy = [Math]::Max(60, [Math]::Min($h - 60, $fy))

    $panelBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(44, 54, 72))
    $g.FillRectangle($panelBrush, $fx - 52, $fy - 52, 104, 104)

    $fidPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(185, 205, 230), 3)
    $g.DrawRectangle($fidPen, $fx - 26, $fy - 26, 52, 52)
    $g.DrawLine($fidPen, $fx - 40, $fy, $fx + 40, $fy)
    $g.DrawLine($fidPen, $fx, $fy - 40, $fx, $fy + 40)

    # Synthetic distraction blob near Vision NG point
    $mx = [Math]::Max(40, [Math]::Min($w - 40, [int][Math]::Round($MarkX)))
    $my = [Math]::Max(40, [Math]::Min($h - 40, [int][Math]::Round($MarkY)))
    $noiseBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(90, 120, 130, 145))
    $g.FillEllipse($noiseBrush, $mx - 14, $my - 10, 28, 20)

    # Synthetic watermark
    $font = New-Object System.Drawing.Font("Segoe UI", 10, [System.Drawing.FontStyle]::Bold)
    $txtBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(140, 203, 213, 225))
    $kind = if ($IsOverlay) { "SYNTHETIC OVERLAY" } else { "SYNTHETIC ORIGIN" }
    $g.DrawString("$kind | $Label", $font, $txtBrush, 14, $h - 26)

    $dir = Split-Path -Parent $Path
    if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
    $bmp.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)

    $txtBrush.Dispose()
    $font.Dispose()
    $noiseBrush.Dispose()
    $fidPen.Dispose()
    $panelBrush.Dispose()
    $gridPen.Dispose()
    $g.Dispose()
    $bmp.Dispose()
}

$hasDrawing = $false
try {
    Add-Type -AssemblyName System.Drawing
    $hasDrawing = $true
} catch {
    Write-Warning "System.Drawing unavailable; synthetic PNG images will be skipped."
}

if (Test-Path $OutDir) {
    Remove-Item -Recurse -Force $OutDir
}
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

$rng = New-Object System.Random(20260101)
$markPositions = @(
    "MAIN_CHAMBER1_TARGET_0",
    "MAIN_CHAMBER1_TARGET_1",
    "MAIN_CHAMBER1_TARGET_2",
    "MAIN_CHAMBER1_TARGET_3",
    "MAIN_CHAMBER1_OBJECT_0",
    "MAIN_CHAMBER1_OBJECT_1",
    "MAIN_CHAMBER1_OBJECT_2",
    "MAIN_CHAMBER1_OBJECT_3"
)
# Per-position base NG probability & baseline Align CamPos score
$posNgBase = @{
    "MAIN_CHAMBER1_TARGET_0" = 0.020
    "MAIN_CHAMBER1_TARGET_1" = 0.026
    "MAIN_CHAMBER1_TARGET_2" = 0.022
    "MAIN_CHAMBER1_TARGET_3" = 0.032
    "MAIN_CHAMBER1_OBJECT_0" = 0.040
    "MAIN_CHAMBER1_OBJECT_1" = 0.034
    "MAIN_CHAMBER1_OBJECT_2" = 0.048
    "MAIN_CHAMBER1_OBJECT_3" = 0.105
}
$posScoreBase = @{
    "MAIN_CHAMBER1_TARGET_0" = 0.985
    "MAIN_CHAMBER1_TARGET_1" = 0.978
    "MAIN_CHAMBER1_TARGET_2" = 0.982
    "MAIN_CHAMBER1_TARGET_3" = 0.970
    "MAIN_CHAMBER1_OBJECT_0" = 0.955
    "MAIN_CHAMBER1_OBJECT_1" = 0.962
    "MAIN_CHAMBER1_OBJECT_2" = 0.942
    "MAIN_CHAMBER1_OBJECT_3" = 0.892
}

$matchHeader = "DateTime,EQPID,ProcessName,MarkPos,CellID,Final_MarkFinder,PPID,DL_USE,DL_Model_Ver,DL_Request,Mark_X,Mark_Y,DL_X,DL_Y,Manual_X,Manual_Y"

$alignCols = New-Object System.Collections.Generic.List[string]
$alignCols.AddRange([string[]]@("DateTime","CellID","EQPID","ProcessName","Rev_X","Rev_Y","Rev_T","VisionOffset_X","VisionOffset_Y","VisionOffset_T","ProcessTime","RetryCount"))
for ($c = 1; $c -le 8; $c++) {
    $alignCols.AddRange([string[]]@("CamPos${c}_Name","CamPos${c}_FindType","CamPos${c}_Score","CamPos${c}_ScoreSpec","CamPos${c}_PixelX","CamPos${c}_PixelY","CamPos${c}_CrossAngle"))
}
for ($l = 1; $l -le 4; $l++) {
    $alignCols.AddRange([string[]]@("Length${l}_Name","Length${l}_Value","Length${l}_Spec","Length${l}_Tor","Length${l}_Judge"))
}
$alignHeader = ($alignCols -join ",")

$startDate = [DateTime]::new(2026, 1, 1)
$imageCandidates = New-Object System.Collections.Generic.List[object]
$totalMatchRows = 0
$totalAlignRows = 0
$cellSeq = 1

for ($dayIdx = 0; $dayIdx -lt 7; $dayIdx++) {
    $day = $startDate.AddDays($dayIdx)
    $yyMMdd = $day.ToString("yyMMdd", $inv)
    $folderTag = if ($dayIdx -lt 5) { "${yyMMdd}_Done" } else { $yyMMdd }

    $matchDir = Join-Path $OutDir "ProcessLog\MatchingLog\$folderTag"
    $alignDir = Join-Path $OutDir "ProcessLog\Align\$folderTag"
    New-Item -ItemType Directory -Force -Path $matchDir | Out-Null
    New-Item -ItemType Directory -Force -Path $alignDir | Out-Null

    # Day 5 (index 4) intentionally elevated to exercise SPC 3-sigma OOC alert
    $dayMult = if ($dayIdx -eq 4) { 2.35 } elseif ($dayIdx -eq 6) { 0.85 } else { 1.0 }

    $matchByHour = @{}
    $alignByHour = @{}

    # 30 synthetic cells per day spread across 24 hours
    for ($ci = 0; $ci -lt 30; $ci++) {
        $hour = ($ci * 23 + $dayIdx * 5) % 24
        # Cluster extra activity around hour 14
        if ($ci -ge 25) { $hour = 14 }
        $minute = $rng.Next(0, 58)
        $second = $rng.Next(0, 55)
        $ts = $day.AddHours($hour).AddMinutes($minute).AddSeconds($second)

        $eqp = if (($ci + $dayIdx) % 3 -eq 0) { "EQP-SYN-02" } else { "EQP-SYN-01" }
        $pc = if ($eqp -eq "EQP-SYN-01") { "PC01" } else { "PC02" }
        $proc = if ($eqp -eq "EQP-SYN-01") { "ALIGN_PROC_A" } else { "ALIGN_PROC_B" }
        $ppid = if ($ci % 2 -eq 0) { "RECIPE_DEMO_01" } else { "RECIPE_DEMO_02" }
        $modelVer = if ($dayIdx -ge 3) { "DL_MODEL_V2.0" } elseif ($ci % 11 -eq 0) { "" } else { "DL_MODEL_V1.2" }
        $cellId = "SYNCELL{0}{1:D4}" -f $yyMMdd, $cellSeq
        $cellSeq++

        # Latent cell difficulty factor -> creates realistic Align <-> Matching correlation
        $cellStress = $rng.NextDouble()
        $revX = NextGaussian $rng 0.008 (0.045 + 0.06 * $cellStress)
        $revY = NextGaussian $rng -0.005 (0.042 + 0.06 * $cellStress)
        $revT = NextGaussian $rng 0.001 (0.012 + 0.015 * $cellStress)
        $vox = NextGaussian $rng 0.004 0.018
        $voy = NextGaussian $rng -0.003 0.018
        $vot = NextGaussian $rng 0.000 0.006
        $ptime = [Math]::Max(0.45, (NextGaussian $rng (1.15 + 0.45 * $cellStress) 0.18))
        $retry = if ($cellStress -gt 0.90) { 1 } else { 0 }

        $hourMult = if ($hour -eq 14) { 2.4 } elseif ($hour -eq 15 -or $hour -eq 2) { 1.4 } else { 0.85 }

        $alignRow = New-Object System.Collections.Generic.List[string]
        $alignRow.AddRange([string[]]@(
            $ts.ToString("yyyy-MM-dd HH:mm:ss", $inv),
            $cellId, $eqp, $proc,
            (Fmt $revX "0.0000"), (Fmt $revY "0.0000"), (Fmt $revT "0.0000"),
            (Fmt $vox "0.0000"), (Fmt $voy "0.0000"), (Fmt $vot "0.0000"),
            (Fmt $ptime "0.000"), $retry.ToString($inv)
        ))

        $hKey = "${eqp}|${pc}|" + $hour.ToString("D2", $inv)
        if (-not $matchByHour.ContainsKey($hKey)) { $matchByHour[$hKey] = New-Object System.Collections.Generic.List[string] }
        if (-not $alignByHour.ContainsKey($hKey)) { $alignByHour[$hKey] = New-Object System.Collections.Generic.List[string] }

        for ($pi = 0; $pi -lt $markPositions.Count; $pi++) {
            $mp = $markPositions[$pi]
            $baseSc = $posScoreBase[$mp]
            $camScore = [Math]::Max(0.76, [Math]::Min(0.998, (NextGaussian $rng ($baseSc - 0.055 * $cellStress) 0.018)))
            $camSpec = 0.85
            $markX = [Math]::Round((NextGaussian $rng 320.0 35.0), 1)
            $markY = [Math]::Round((NextGaussian $rng 240.0 28.0), 1)
            $markX = [Math]::Max(110.0, [Math]::Min(530.0, $markX))
            $markY = [Math]::Max(90.0, [Math]::Min(390.0, $markY))
            $crossAngle = NextGaussian $rng 90.0 0.25

            $scorePenalty = if ($camScore -lt 0.90) { 3.2 } elseif ($camScore -lt 0.95) { 1.6 } else { 0.65 }
            $ngProb = [Math]::Min(0.55, $posNgBase[$mp] * $dayMult * $hourMult * $scorePenalty)
            $isNg = $rng.NextDouble() -lt $ngProb

            $dlReq = "FALSE"
            $finalFinder = "Vision_Mark"
            $dlX = 0.0; $dlY = 0.0
            $manX = 0.0; $manY = 0.0
            $findType = "Pattern"
            $outcomeTag = "ok"

            if ($isNg) {
                $dlReq = "TRUE"
                $findType = "DeepLearning"
                $roll = $rng.NextDouble()
                $rescueCutoff = if ($modelVer -eq "DL_MODEL_V2.0") { 0.93 } else { 0.85 }
                if ($roll -lt $rescueCutoff) {
                    $outcomeTag = "rescued"
                    $finalFinder = "DeepLearning"
                    # Heavy-tailed synthetic deviation distribution (4 px to 185 px)
                    $magRoll = $rng.NextDouble()
                    $dist = if ($magRoll -gt 0.86) { 105.0 + $rng.NextDouble() * 80.0 }
                            elseif ($magRoll -gt 0.62) { 35.0 + $rng.NextDouble() * 65.0 }
                            else { 4.0 + $rng.NextDouble() * 28.0 }
                    $ang = $rng.NextDouble() * 2.0 * [Math]::PI
                    $dlX = [Math]::Max(40.0, [Math]::Min(600.0, [Math]::Round($markX + [Math]::Cos($ang) * $dist, 1)))
                    $dlY = [Math]::Max(40.0, [Math]::Min(440.0, [Math]::Round($markY + [Math]::Sin($ang) * $dist, 1)))
                }
                elseif ($roll -lt ($rescueCutoff + 0.055)) {
                    $outcomeTag = "manual"
                    $finalFinder = "Manual"
                    $ang = $rng.NextDouble() * 2.0 * [Math]::PI
                    $dist = 45.0 + $rng.NextDouble() * 95.0
                    $manX = [Math]::Max(40.0, [Math]::Min(600.0, [Math]::Round($markX + [Math]::Cos($ang) * $dist, 1)))
                    $manY = [Math]::Max(40.0, [Math]::Min(440.0, [Math]::Round($markY + [Math]::Sin($ang) * $dist, 1)))
                    if ($rng.NextDouble() -lt 0.6) {
                        $dlX = [Math]::Max(40.0, [Math]::Min(600.0, [Math]::Round($manX + (NextGaussian $rng 0 12), 1)))
                        $dlY = [Math]::Max(40.0, [Math]::Min(440.0, [Math]::Round($manY + (NextGaussian $rng 0 12), 1)))
                    }
                }
                else {
                    $outcomeTag = "noresult"
                    $finalFinder = "None"
                }

                $dev = if ($dlX -ne 0 -or $dlY -ne 0) {
                    [Math]::Sqrt([Math]::Pow($dlX - $markX, 2) + [Math]::Pow($dlY - $markY, 2))
                } elseif ($manX -ne 0 -or $manY -ne 0) {
                    [Math]::Sqrt([Math]::Pow($manX - $markX, 2) + [Math]::Pow($manY - $markY, 2))
                } else { 0.0 }

                $imageCandidates.Add([pscustomobject]@{
                    FolderTag = $folderTag
                    Timestamp = $ts
                    CellId    = $cellId
                    MarkPos   = $mp
                    Outcome   = $outcomeTag
                    Dev       = $dev
                    MarkX     = $markX
                    MarkY     = $markY
                    DlX       = if ($dlX -ne 0 -or $dlY -ne 0) { $dlX } else { $manX }
                    DlY       = if ($dlX -ne 0 -or $dlY -ne 0) { $dlY } else { $manY }
                })
            }

            $mLine = @(
                $ts.ToString("yyyy-MM-dd HH:mm:ss", $inv),
                $eqp, $proc, $mp, $cellId, $finalFinder, $ppid,
                "TRUE", $modelVer, $dlReq,
                (Fmt $markX "0.0"), (Fmt $markY "0.0"),
                (Fmt $dlX "0.0"), (Fmt $dlY "0.0"),
                (Fmt $manX "0.0"), (Fmt $manY "0.0")
            ) -join ","
            $matchByHour[$hKey].Add($mLine)
            $totalMatchRows++

            $alignRow.AddRange([string[]]@(
                $mp, $findType, (Fmt $camScore "0.0000"), (Fmt $camSpec "0.00"),
                (Fmt $markX "0.0"), (Fmt $markY "0.0"), (Fmt $crossAngle "0.00")
            ))
        }

        # 4 synthetic Length inspection entries per Align cell
        for ($l = 1; $l -le 4; $l++) {
            $spec = 100.0 + ($l - 1) * 25.0
            $tor = 0.500
            $err = NextGaussian $rng 0.0 (0.14 + 0.16 * $cellStress)
            $val = $spec + $err
            $judge = if ([Math]::Abs($err) -le $tor) { "TRUE" } else { "FALSE" }
            $alignRow.AddRange([string[]]@(
                "LEN_SYN_$l", (Fmt $val "0.000"), (Fmt $spec "0.000"), (Fmt $tor "0.000"), $judge
            ))
        }

        # Keep ~96% Align join coverage
        if ($ci -lt 29) {
            $alignByHour[$hKey].Add(($alignRow -join ","))
            $totalAlignRows++
        }
    }

    foreach ($hKey in $matchByHour.Keys) {
        $parts = $hKey.Split('|')
        $mFile = Join-Path $matchDir ("[Matching][{0}][{1}]{2}_{3}.csv" -f $parts[0], $parts[1], $yyMMdd, $parts[2])
        $lines = New-Object System.Collections.Generic.List[string]
        $lines.Add($matchHeader)
        $lines.AddRange($matchByHour[$hKey])
        [System.IO.File]::WriteAllLines($mFile, $lines, [System.Text.UTF8Encoding]::new($false))
    }

    foreach ($hKey in $alignByHour.Keys) {
        if ($alignByHour[$hKey].Count -eq 0) { continue }
        $parts = $hKey.Split('|')
        $aFile = Join-Path $alignDir ("[Align][{0}][{1}]{2}_{3}.csv" -f $parts[0], $parts[1], $yyMMdd, $parts[2])
        $lines = New-Object System.Collections.Generic.List[string]
        $lines.Add($alignHeader)
        $lines.AddRange($alignByHour[$hKey])
        [System.IO.File]::WriteAllLines($aFile, $lines, [System.Text.UTF8Encoding]::new($false))
    }
}

# Generate synthetic Overlay & Origin PNGs for top Manual and largest DL cases
$imgCount = 0
if ($hasDrawing -and $imageCandidates.Count -gt 0) {
    $manualTop = $imageCandidates | Where-Object { $_.Outcome -eq "manual" } | Sort-Object Dev -Descending | Select-Object -First 4
    $rescuedTop = $imageCandidates | Where-Object { $_.Outcome -eq "rescued" } | Sort-Object Dev -Descending | Select-Object -First 12
    $selected = @($manualTop) + @($rescuedTop)

    $idx = 0
    foreach ($c in $selected) {
        if ($null -eq $c) { continue }
        $ts14 = $c.Timestamp.ToString("yyyyMMddHHmmss", $inv)
        $ovPath = Join-Path $OutDir ("ImageLog_Overlay\{0}\[Overlay][{1}][{2}]_{3}.png" -f $c.FolderTag, $c.CellId, $c.MarkPos, $ts14)
        New-SyntheticImage -Path $ovPath -MarkX $c.MarkX -MarkY $c.MarkY -DlX $c.DlX -DlY $c.DlY -Label "$($c.CellId) $($c.MarkPos)" -IsOverlay $true
        $imgCount++

        # Also create an Origin image for the first 5 cases so Image Candidates switcher is populated
        if ($idx -lt 5) {
            $tsPlus1 = $c.Timestamp.AddSeconds(1).ToString("yyyyMMddHHmmss", $inv)
            $orPath = Join-Path $OutDir ("Image\{0}\[Origin][{1}][{2}]_{3}.png" -f $c.FolderTag, $c.CellId, $c.MarkPos, $tsPlus1)
            New-SyntheticImage -Path $orPath -MarkX $c.MarkX -MarkY $c.MarkY -DlX $c.DlX -DlY $c.DlY -Label "$($c.CellId) $($c.MarkPos)" -IsOverlay $false
            $imgCount++
        }
        $idx++
    }
}

Write-Host "Generated synthetic Vision_Log at: $OutDir"
Write-Host "  Matching rows : $totalMatchRows"
Write-Host "  Align cells   : $totalAlignRows"
Write-Host "  Synthetic PNGs: $imgCount"
