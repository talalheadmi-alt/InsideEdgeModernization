<#
.SYNOPSIS
  Generates the FluentValidation validators of the setup requests from the validation attributes on their properties,
  one file per table: src\Acuative.InsideEdge.Application\Setup\<Module>\Validators\<Entity>Validators.cs holds
  Create<Entity>RequestValidator and Update<Entity>RequestValidator, built from Create<Entity>Request.cs and
  Update<Entity>Request.cs in <Module>\Contracts (overwritten on every run). Requests listed in
  $handWritten keep their hand-written validators.
  Generate-SetupCode.ps1 runs this script after it writes the contracts; run it on its own after editing a contract.

  Attribute                              Rule
  Required on string                     NotEmpty()       (blank text counts as empty, as with [Required])
  Required on other types                NotNull()
  StringLength(n)                        MaximumLength(n)
  DecimalPrecision(p, s)                 DecimalPrecision(p, s)
  RegularExpression("^[YN]$", ...)       YesNoFlag()      (placed before MaximumLength, so "XX" reads "Use Y or N.")

  The attributes stay on the contracts for the setup schema and OpenAPI; SetupValidatorParityTests fails when a
  validator and the attributes disagree. Any other attribute stops the script: add its rule here and in that test.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File tools\Generate-SetupValidators.ps1
#>
param(
    [string]$SolutionRoot
)

$ErrorActionPreference = 'Stop'
if (-not $SolutionRoot) { $SolutionRoot = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path) }

$applicationDir = Join-Path $SolutionRoot 'src\Acuative.InsideEdge.Application'
$setupDir = Join-Path $applicationDir 'Setup'
# Requests that implement a shared interface and are validated by hand-written rules (Inventory\WarehouseValidators.cs).
$handWritten = @('Warehouse')
$nl = "`r`n"
$encoding = New-Object System.Text.UTF8Encoding $false

$attributeLinePattern = '^\s*\[(?<list>.+)\]\s*$'
$propertyLinePattern = '^\s*public\s+(?<type>[A-Za-z_]\w*(\[\])?)\?\s+(?<name>[A-Za-z_]\w*)\s*\{\s*get;\s*set;\s*\}\s*$'

function Assert-PropertyType([string]$actual, [string]$expected, [string]$attribute, [string]$where) {
    if ($actual -cne $expected) { throw "$attribute is only supported on $expected properties; $where is $actual." }
}

# The FluentValidation rules for one property, in attribute order except that YesNoFlag comes before MaximumLength.
function Get-Rules([string]$list, [string]$type, [string]$where) {
    $rules = New-Object System.Collections.ArrayList
    $rest = $list.Trim()
    while ($rest.Length -gt 0) {
        if ($rest -cmatch '^Required(\(\))?(?=\s*(,|$))') {
            $consumed = $Matches[0].Length
            if ($type -ceq 'string') { [void]$rules.Add('NotEmpty()') } else { [void]$rules.Add('NotNull()') }
        }
        elseif ($rest -cmatch '^StringLength\((?<length>\d+)\)') {
            $consumed = $Matches[0].Length
            $length = $Matches['length']
            Assert-PropertyType $type 'string' 'StringLength' $where
            [void]$rules.Add("MaximumLength($length)")
        }
        elseif ($rest -cmatch '^DecimalPrecision\((?<precision>\d+),\s*(?<scale>\d+)\)') {
            $consumed = $Matches[0].Length
            $precision = $Matches['precision']
            $scale = $Matches['scale']
            Assert-PropertyType $type 'decimal' 'DecimalPrecision' $where
            [void]$rules.Add("DecimalPrecision($precision, $scale)")
        }
        elseif ($rest -cmatch '^RegularExpression\("\^\[YN\]\$"(,\s*ErrorMessage\s*=\s*"[^"]*")?\)') {
            $consumed = $Matches[0].Length
            Assert-PropertyType $type 'string' 'The Y/N RegularExpression' $where
            [void]$rules.Add('YesNoFlag()')
        }
        else {
            throw "Unknown validation attribute '$rest' on $where. Add its rule to tools\Generate-SetupValidators.ps1 and SetupValidatorParityTests first."
        }

        $rest = $rest.Substring($consumed)
        if ($rest -cmatch '^\s*,\s*') {
            $rest = $rest.Substring($Matches[0].Length)
            if ($rest.Length -eq 0) { throw "The attributes of $where end with a comma." }
        }
        elseif ($rest.Trim().Length -gt 0) {
            throw "Unknown validation attribute text '$($rest.Trim())' on $where."
        }
        else {
            $rest = ''
        }
    }

    $flag = $rules.IndexOf('YesNoFlag()')
    $maximumLength = -1
    for ($i = 0; $i -lt $rules.Count; $i++) {
        if ($rules[$i] -clike 'MaximumLength(*') { $maximumLength = $i; break }
    }
    if ($maximumLength -ge 0 -and $flag -gt $maximumLength) {
        $rules.RemoveAt($flag)
        $rules.Insert($maximumLength, 'YesNoFlag()')
    }

    $rules
}

# The validator class of one request, and whether its rules need the Common\Validation namespace.
function Get-ValidatorClass([string]$path, [string]$request) {
    $fileName = [IO.Path]::GetFileName($path)
    $lines = [IO.File]::ReadAllLines($path)
    if (-not ($lines -cmatch "^\s*public sealed class $request\s*$")) { throw "$fileName does not declare 'public sealed class $request'." }

    $ruleLines = New-Object System.Collections.ArrayList
    $pending = New-Object System.Collections.ArrayList
    $usesCustomRules = $false
    foreach ($line in $lines) {
        if ($line -cmatch $attributeLinePattern) {
            [void]$pending.Add($Matches['list'])
            continue
        }

        if ($line -cmatch $propertyLinePattern) {
            $type = $Matches['type']
            $name = $Matches['name']
            if ($pending.Count -gt 0) {
                $rules = @(Get-Rules ($pending -join ', ') $type "$request.$name")
                if ($rules -contains 'YesNoFlag()' -or @($rules | Where-Object { $_ -clike 'DecimalPrecision(*' }).Count -gt 0) {
                    $usesCustomRules = $true
                }
                [void]$ruleLines.Add("        RuleFor(x => x.$name)." + ($rules -join '.') + ';')
            }
            $pending.Clear()
            continue
        }

        if ($line -cmatch '\{\s*get;') {
            throw "Unexpected property '$($line.Trim())' in $fileName. Expected 'public <type>? <Name> { get; set; }'."
        }
        if ($pending.Count -gt 0 -and $line.Trim().Length -gt 0) {
            throw "The attributes [$($pending -join ', ')] in $fileName are not followed by a property."
        }
    }
    if ($pending.Count -gt 0) { throw "The attributes [$($pending -join ', ')] at the end of $fileName are not followed by a property." }

    $sb = New-Object System.Text.StringBuilder
    [void]$sb.Append("public sealed class $($request)Validator : AbstractValidator<$request>$nl")
    [void]$sb.Append("{$nl")
    [void]$sb.Append("    public $($request)Validator()$nl")
    [void]$sb.Append("    {$nl")
    foreach ($ruleLine in $ruleLines) { [void]$sb.Append($ruleLine + $nl) }
    [void]$sb.Append("    }$nl")
    [void]$sb.Append("}$nl")

    [pscustomobject]@{ Text = $sb.ToString(); UsesCustomRules = $usesCustomRules }
}

if (-not (Test-Path $setupDir)) { throw "The setup folder $setupDir does not exist." }
# Create/Update requests of every business module (Setup\<Module>\Contracts\), keyed by entity.
$requests = @(Get-ChildItem -Path $setupDir -Directory |
    Where-Object { Test-Path (Join-Path $_.FullName 'Contracts') } |
    ForEach-Object { Get-ChildItem -Path (Join-Path $_.FullName 'Contracts') -File } |
    Where-Object { $_.Name -cmatch '^(Create|Update)\w+Request\.cs$' })
$entities = @($requests |
    ForEach-Object { [pscustomobject]@{ Entity = ($_.Name -creplace '^(Create|Update)(\w+)Request\.cs$', '$2'); Dir = $_.DirectoryName } } |
    Where-Object { $handWritten -cnotcontains $_.Entity } |
    Sort-Object Entity, Dir -Unique)
if ($entities.Count -eq 0) { throw "There are no Create*Request.cs or Update*Request.cs files under $setupDir." }
$duplicates = @($entities | Group-Object Entity | Where-Object { $_.Count -gt 1 })
if ($duplicates.Count -gt 0) { throw "The requests of $($duplicates[0].Name) are in more than one module folder." }

$written = 0
foreach ($item in $entities) {
    $entity = $item.Entity
    $contractsDir = $item.Dir
    $moduleDir = Split-Path -Parent $contractsDir
    $module = Split-Path -Leaf $moduleDir
    $validatorsDir = Join-Path $moduleDir 'Validators'
    $classes = @()
    foreach ($kind in 'Create', 'Update') {
        $request = "$kind$($entity)Request"
        $path = Join-Path $contractsDir "$request.cs"
        if (-not (Test-Path $path)) { throw "$request.cs is missing in $contractsDir; every setup table has a Create and an Update request." }
        $classes += Get-ValidatorClass $path $request
    }

    $sb = New-Object System.Text.StringBuilder
    if (@($classes | Where-Object { $_.UsesCustomRules }).Count -gt 0) { [void]$sb.Append("using Acuative.InsideEdge.Application.Common.Validation;$nl") }
    [void]$sb.Append("using Acuative.InsideEdge.Application.Setup.$module.Contracts;$nl")
    [void]$sb.Append("using FluentValidation;$nl$nl")
    [void]$sb.Append("namespace Acuative.InsideEdge.Application.Setup.$module.Validators;$nl$nl")
    [void]$sb.Append((@($classes | ForEach-Object { $_.Text }) -join $nl))

    if (-not (Test-Path $validatorsDir)) { New-Item -ItemType Directory -Path $validatorsDir | Out-Null }
    [IO.File]::WriteAllText((Join-Path $validatorsDir "$($entity)Validators.cs"), $sb.ToString(), $encoding)
    $written++
}

"Generated $written setup validator files ($($written * 2) validators) in the module folders under $setupDir."
