param(
    [string]$EntriesPath = (Join-Path $PSScriptRoot 'messages'),
    [string]$Root = (Join-Path $PSScriptRoot '..\src\Acuative.InsideEdge.Application\Common\Resources')
)
# Adds or updates entries of ErrorMessages.resx and their typed properties in ErrorMessages.Designer.cs.
# Source: tools/messages/*.txt (or one file), one message per line: Name|Value|Comment. Blank lines and lines that
# start with # are ignored. To change a text, change its line and run the script again. Run from any folder:
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools\Add-ErrorMessages.ps1
$ErrorActionPreference = 'Stop'

function XmlText([string]$text) { return $text.Replace('&', '&amp;').Replace('<', '&lt;').Replace('>', '&gt;') }
function Test-Bom([string]$path) { $b = [IO.File]::ReadAllBytes($path); return ($b.Length -ge 3 -and $b[0] -eq 0xEF -and $b[1] -eq 0xBB -and $b[2] -eq 0xBF) }

$resxPath = Join-Path $Root 'ErrorMessages.resx'
$designerPath = Join-Path $Root 'ErrorMessages.Designer.cs'
$resx = [IO.File]::ReadAllText($resxPath)
$designer = [IO.File]::ReadAllText($designerPath)
$nl = if ($resx.Contains("`r`n")) { "`r`n" } else { "`n" }
$dnl = if ($designer.Contains("`r`n")) { "`r`n" } else { "`n" }

$files = if (Test-Path $EntriesPath -PathType Container) {
    @(Get-ChildItem $EntriesPath -Filter *.txt | Sort-Object Name | ForEach-Object { $_.FullName })
} else { @($EntriesPath) }

$seen = @{}
$resxAdd = New-Object System.Text.StringBuilder
$designerAdd = New-Object System.Text.StringBuilder
$changes = 0
foreach ($file in $files) {
    foreach ($line in [IO.File]::ReadAllLines($file)) {
        if (-not $line.Trim() -or $line.TrimStart().StartsWith('#')) { continue }
        $parts = $line.Split('|')
        if ($parts.Count -lt 3) { throw "${file}: expected Name|Value|Comment but found: $line" }
        $name = $parts[0].Trim()
        $value = $parts[1].Trim()
        $comment = (($parts[2..($parts.Count - 1)]) -join '|').Trim()
        if ($name -notmatch '^[A-Z][A-Za-z0-9]*$') { throw "${file}: '$name' is not a valid resource name (PascalCase letters and digits)." }
        if (-not $value) { throw "${file}: $name has no text." }
        if ($seen.ContainsKey($name)) { throw "$name is defined twice ($($seen[$name]) and $file)." }
        $seen[$name] = $file
        $xmlValue = XmlText $value
        $docValue = XmlText $value

        $valuePattern = '(<data name="' + [regex]::Escape($name) + '" xml:space="preserve">\s*<value>)(.*?)(</value>)'
        $match = [regex]::Match($resx, $valuePattern, [Text.RegularExpressions.RegexOptions]::Singleline)
        if ($match.Success) {
            if ($match.Groups[2].Value -eq $xmlValue) { continue }
            $resx = $resx.Substring(0, $match.Groups[2].Index) + $xmlValue + $resx.Substring($match.Groups[2].Index + $match.Groups[2].Length)
            $docPattern = '(///   Looks up a localized string similar to )(.*)(\.\r?\n\s*///\s*</summary>\r?\n\s*public static string ' + [regex]::Escape($name) + ' \{)'
            $docMatch = [regex]::Match($designer, $docPattern)
            if ($docMatch.Success) {
                $designer = $designer.Substring(0, $docMatch.Groups[2].Index) + $docValue + $designer.Substring($docMatch.Groups[2].Index + $docMatch.Groups[2].Length)
            }
            "updated $name"
            $changes++
            continue
        }

        if ($designer -match ('public static string ' + [regex]::Escape($name) + ' \{')) {
            throw "$name has a property in ErrorMessages.Designer.cs but no entry in ErrorMessages.resx."
        }
        [void]$resxAdd.Append("  <data name=""$name"" xml:space=""preserve"">$nl    <value>$xmlValue</value>$nl    <comment>$(XmlText $comment)</comment>$nl  </data>$nl")
        [void]$designerAdd.Append($dnl)
        [void]$designerAdd.Append("        /// <summary>$dnl        ///   Looks up a localized string similar to $docValue.$dnl        /// </summary>$dnl        public static string $name {$dnl            get {$dnl                return ResourceManager.GetString(""$name"", resourceCulture);$dnl            }$dnl        }$dnl")
        "added $name"
        $changes++
    }
}

if ($resxAdd.Length -gt 0) {
    $end = $resx.LastIndexOf('</root>')
    $resx = $resx.Substring(0, $end) + $resxAdd.ToString() + '</root>' + $nl
}
if ($designerAdd.Length -gt 0) {
    $trimmed = $designer.TrimEnd()
    $classEnd = $trimmed.LastIndexOf('}', $trimmed.LastIndexOf('}') - 1)
    $designer = $trimmed.Substring(0, $classEnd).TrimEnd() + $dnl + $designerAdd.ToString().TrimEnd() + $dnl + '    }' + $dnl + '}' + $dnl
}
if ($changes -gt 0) {
    [IO.File]::WriteAllText($resxPath, $resx, (New-Object System.Text.UTF8Encoding((Test-Bom $resxPath))))
    [IO.File]::WriteAllText($designerPath, $designer, (New-Object System.Text.UTF8Encoding((Test-Bom $designerPath))))
}
"$changes change(s); $($seen.Count) message(s) in $($files.Count) file(s)."
