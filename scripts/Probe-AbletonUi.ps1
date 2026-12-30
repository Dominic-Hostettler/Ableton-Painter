[CmdletBinding()]
param(
    [int]$IntervalMs = 350,
    [switch]$Once,
    [switch]$OnlyAbleton
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName WindowsBase
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -AssemblyName System.Windows.Forms

function Get-ElementAncestry {
    param([System.Windows.Automation.AutomationElement]$Element)

    $walker = [System.Windows.Automation.TreeWalker]::ControlViewWalker
    $parts = New-Object System.Collections.Generic.List[string]
    $current = $walker.GetParent($Element)
    $depth = 0

    while ($null -ne $current -and $depth -lt 5) {
        $currentInfo = $current.Current
        $name = if ([string]::IsNullOrWhiteSpace($currentInfo.Name)) { '<unnamed>' } else { $currentInfo.Name }
        $parts.Add("$($currentInfo.ControlType.ProgrammaticName):$name")
        $current = $walker.GetParent($current)
        $depth += 1
    }

    return $parts.ToArray()
}

function Get-ProbeRecord {
    param(
        [int]$X,
        [int]$Y
    )

    $point = [System.Windows.Point]::new($X, $Y)
    $element = [System.Windows.Automation.AutomationElement]::FromPoint($point)

    if ($null -eq $element) {
        return [pscustomobject]@{
            timestamp = [DateTimeOffset]::UtcNow.ToString('o')
            x = $X
            y = $Y
            found = $false
        }
    }

    $info = $element.Current
    $processName = $null
    try {
        $processName = (Get-Process -Id $info.ProcessId -ErrorAction Stop).ProcessName
    } catch {
        $processName = '<unavailable>'
    }

    $rectangle = $info.BoundingRectangle
    return [pscustomobject]@{
        timestamp = [DateTimeOffset]::UtcNow.ToString('o')
        x = $X
        y = $Y
        found = $true
        processId = $info.ProcessId
        processName = $processName
        name = $info.Name
        automationId = $info.AutomationId
        controlType = $info.ControlType.ProgrammaticName
        className = $info.ClassName
        boundingRectangle = [pscustomobject]@{
            x = [Math]::Round($rectangle.X, 2)
            y = [Math]::Round($rectangle.Y, 2)
            width = [Math]::Round($rectangle.Width, 2)
            height = [Math]::Round($rectangle.Height, 2)
        }
        isOffscreen = $info.IsOffscreen
        ancestry = Get-ElementAncestry -Element $element
    }
}

function Test-IsAbletonRecord {
    param([pscustomobject]$Record)

    if (-not $Record.found) { return $false }
    return ($Record.processName -match '^(live|ableton)' -or $Record.processName -match 'live')
}

if (-not $Once) {
    Write-Host 'Ableton UI Automation probe. Move the pointer over Live 12. Press Ctrl+C to stop.' -ForegroundColor Cyan
    Write-Host 'Use -Once for one JSON sample. Use -OnlyAbleton to hide non-Live elements.' -ForegroundColor DarkGray
}

$lastSignature = ''

while ($true) {
    $position = [System.Windows.Forms.Cursor]::Position

    try {
        $record = Get-ProbeRecord -X $position.X -Y $position.Y
    } catch {
        $record = [pscustomobject]@{
            timestamp = [DateTimeOffset]::UtcNow.ToString('o')
            x = $position.X
            y = $position.Y
            found = $false
            error = $_.Exception.Message
        }
    }

    if ($Once) {
        $record | ConvertTo-Json -Depth 8
        break
    }

    if (-not $OnlyAbleton -or (Test-IsAbletonRecord -Record $record)) {
        $signature = if ($record.found) {
            "$($record.processId)|$($record.controlType)|$($record.name)|$($record.automationId)|$($record.boundingRectangle.x),$($record.boundingRectangle.y),$($record.boundingRectangle.width),$($record.boundingRectangle.height)"
        } else {
            'not-found'
        }

        if ($signature -ne $lastSignature) {
            $lastSignature = $signature
            Write-Host ''
            Write-Host "[$($record.timestamp)] x=$($record.x) y=$($record.y)" -ForegroundColor Yellow
            if ($record.found) {
                Write-Host "  process:      $($record.processName) ($($record.processId))"
                Write-Host "  control type: $($record.controlType)"
                Write-Host "  name:         $($record.name)"
                Write-Host "  automationId: $($record.automationId)"
                Write-Host "  class:        $($record.className)"
                Write-Host "  rectangle:    x=$($record.boundingRectangle.x) y=$($record.boundingRectangle.y) w=$($record.boundingRectangle.width) h=$($record.boundingRectangle.height)"
                if ($record.ancestry.Count -gt 0) {
                    Write-Host "  ancestry:     $($record.ancestry -join '  <-  ')"
                }
            } else {
                Write-Host '  no automation element found'
                $errorProperty = $record.PSObject.Properties['error']
                if ($errorProperty -and $errorProperty.Value) { Write-Host "  error: $($errorProperty.Value)" }
            }
        }
    }

    Start-Sleep -Milliseconds $IntervalMs
}
