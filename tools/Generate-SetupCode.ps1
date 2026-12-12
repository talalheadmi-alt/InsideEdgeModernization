<#
.SYNOPSIS
  Generates the setup-data entities, EF Core configurations, contracts, LegacyMenus, entity services
  and Minimal API endpoint groups from the legacy schema extract (analysis\insidedge-business\evidence
  in the old repository).
  Entities, configurations, contracts and LegacyMenus are regenerated on every run, and so are the FluentValidation
  validators of the contracts (Generate-SetupValidators.ps1 runs after the contracts are written).
  Every file of a table goes to its business module (G in the table list): Domain\Setup\<Module>,
  Application\Setup\<Module>\{Contracts,Services,Validators}, Infrastructure\Persistence\Setup\<Module>\Configurations
  and WebApi\Endpoints\Setup\<Module>; the namespaces follow the folders.
  Entity services (Application\Setup\<Module>\Services\I<Entity>Service.cs and <Entity>Service.cs) are only created
  when missing and are never overwritten.
  Endpoint groups are only created when missing; use -Force to overwrite them.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File tools\Generate-SetupCode.ps1 -EvidencePath "C:\...\Acuative.InsidEdge\analysis\insidedge-business\evidence"
#>
param(
    [Parameter(Mandatory = $true)][string]$EvidencePath,
    [string]$SolutionRoot,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
if (-not $SolutionRoot) { $SolutionRoot = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path) }

$src = Join-Path $SolutionRoot 'src'
$domainRoot = Join-Path $src 'Acuative.InsideEdge.Domain\Setup'
$persistenceRoot = Join-Path $src 'Acuative.InsideEdge.Infrastructure\Persistence\Setup'
$menusFile = Join-Path $src 'Acuative.InsideEdge.Application\Identity\LegacyMenus.cs'
$applicationRoot = Join-Path $src 'Acuative.InsideEdge.Application\Setup'
$endpointsRoot = Join-Path $src 'Acuative.InsideEdge.WebApi\Endpoints\Setup'

# Tables maintained by the legacy GenericMaintanceForm. M = menu_name (the permission key),
# D = display_menu_name, R = API route, G = business module: the folder and namespace segment of every file of the
# table in each layer (Domain\Setup\<G>, Application\Setup\<G>\..., Infrastructure\Persistence\Setup\<G>\...,
# WebApi\Endpoints\Setup\<G>). adjustment (no menu) and cc_ship_method (no primary key) are left out.
$tables = @(
    @{ T = 'terms_of_billing';         M = 'Billing Terms';                D = 'Billing Terms';                  R = 'billing-terms'; G = 'Clients' },
    @{ T = 'service_type';             M = 'Client Service Type';          D = 'Service Types';                  R = 'service-types'; G = 'Clients' },
    @{ T = 'comment_type';             M = 'Comment Type';                 D = 'Comment Types';                  R = 'comment-types'; G = 'ReferenceCodes' },
    @{ T = 'contact_type';             M = 'Contact Type Codes';           D = 'Contact Types';                  R = 'contact-types'; G = 'ReferenceCodes' },
    @{ T = 'country';                  M = 'Country Codes';                D = 'Country Codes';                  R = 'countries'; G = 'Geography' },
    @{ T = 'package';                  M = 'Package';                      D = 'Packages';                       R = 'packages'; G = 'Shipping' },
    @{ T = 'period';                   M = 'Periods';                      D = 'Billing Periods';                R = 'billing-periods'; G = 'Clients' },
    @{ T = 'reason_cd';                M = 'Reason Codes';                 D = 'Reason Codes';                   R = 'reason-codes'; G = 'ReferenceCodes' },
    @{ T = 'state';                    M = 'State Codes';                  D = 'State Codes';                    R = 'states'; G = 'Geography' },
    @{ T = 'status';                   M = 'Status';                       D = 'Status Codes';                   R = 'status-codes'; G = 'ReferenceCodes' },
    @{ T = 'office';                   M = 'Telsource Office';             D = 'Office Codes';                   R = 'offices'; G = 'Employees' },
    @{ T = 'zone';                     M = 'Zone';                         D = 'Regions';                        R = 'zones'; G = 'Geography' },
    @{ T = 'equip_mounting';           M = 'Equipment Mounting';           D = 'Equipment Mounting';             R = 'equipment-mountings'; G = 'Products' },
    @{ T = 'contract_approval';        M = 'Contract Approval Codes';      D = 'Contract Approval Codes';        R = 'contract-approvals'; G = 'Clients' },
    @{ T = 'contract_coverage';        M = 'Contract Coverage Codes';      D = 'Contract Coverage Codes';        R = 'contract-coverages'; G = 'Clients' },
    @{ T = 'client_acct_type';         M = 'Client Account Type';          D = 'Client Account Types';           R = 'client-account-types'; G = 'Clients' },
    @{ T = 'client_billing_freq';      M = 'Client Billing Frequency';     D = 'Client Billing Frequency';       R = 'client-billing-frequencies'; G = 'Clients' },
    @{ T = 'client_billing_type';      M = 'Client Billing Type';          D = 'Client Billing Types';           R = 'client-billing-types'; G = 'Clients' },
    @{ T = 'client_bus_type';          M = 'Client Bus Type';              D = 'Client Business Types';          R = 'client-business-types'; G = 'Clients' },
    @{ T = 'department';               M = 'Department Codes';             D = 'Department Codes';               R = 'departments'; G = 'Employees' },
    @{ T = 'emp_phone_type';           M = 'Employee Phone Type';          D = 'Employee Phone Types';           R = 'employee-phone-types'; G = 'Employees' },
    @{ T = 'emp_skill_set';            M = 'Employee Skill Codes';         D = 'Employee Skill Codes';           R = 'employee-skills'; G = 'Employees' },
    @{ T = 'emp_title';                M = 'Employee Title Codes';         D = 'Employee Title Codes';           R = 'employee-titles'; G = 'Employees' },
    @{ T = 'emp_type';                 M = 'Employee Type Codes';          D = 'Employee Types';                 R = 'employee-types'; G = 'Employees' },
    @{ T = 'corp_credit_cards';        M = 'Corporate Credit Cards';       D = 'Credit Card Types';              R = 'credit-card-types'; G = 'Employees' },
    @{ T = 'confirmed_apptmt';         M = 'Confirmed Appointment';        D = 'Appointment Types';              R = 'appointment-types'; G = 'Scheduling' },
    @{ T = 'labor_class';              M = 'Labor Class';                  D = 'Labor Class Codes';              R = 'labor-classes'; G = 'Labor' },
    @{ T = 'labor_type';               M = 'Labor Type';                   D = 'Labor Code Types';               R = 'labor-types'; G = 'Labor' },
    @{ T = 'order_labor_type';         M = 'Order Labor Types';            D = 'Labor Ticket Types';             R = 'labor-ticket-types'; G = 'Labor' },
    @{ T = 'severity_level';           M = 'SeverityLevels';               D = 'Severity Levels';                R = 'severity-levels'; G = 'ReferenceCodes' },
    @{ T = 'prod_class';               M = 'Product Class Codes';          D = 'Product Class Codes';            R = 'product-classes'; G = 'Products' },
    @{ T = 'prod_inv_type';            M = 'Product Inventory Type';       D = 'Inventory Tracking Codes';       R = 'inventory-tracking-codes'; G = 'Products' },
    @{ T = 'prod_type';                M = 'Product Type';                 D = 'Product Types';                  R = 'product-types'; G = 'Products' },
    @{ T = 'stocking_status';          M = 'Stocking Status Codes';        D = 'Stocking Codes';                 R = 'stocking-codes'; G = 'Products' },
    @{ T = 'carrier';                  M = 'Carrier';                      D = 'Carriers';                       R = 'carriers'; G = 'Telecom' },
    @{ T = 'circuit_interface_type';   M = 'Circuit Interface Types';      D = 'Circuit Interface Types';        R = 'circuit-interface-types'; G = 'Telecom' },
    @{ T = 'circuit_signaling_type';   M = 'Circuit Signaling Types';      D = 'Circuit Signaling Types';        R = 'circuit-signaling-types'; G = 'Telecom' },
    @{ T = 'line_num_option';          M = 'Line Number Option';           D = 'Line Number Options';            R = 'line-number-options'; G = 'Telecom' },
    @{ T = 'line_type';                M = 'Line Types';                   D = 'Line Types';                     R = 'line-types'; G = 'Telecom' },
    @{ T = 'carrier_pic_cd';           M = 'Carrier Pic Codes';            D = 'Carrier Pic Codes';              R = 'carrier-pic-codes'; G = 'Telecom' },
    @{ T = 'vndr_type';                M = 'Vendor Type';                  D = 'Vendor Types';                   R = 'vendor-types'; G = 'Vendors' },
    @{ T = 'bin';                      M = 'Bin';                          D = 'Bins';                           R = 'bins'; G = 'Inventory' },
    @{ T = 'whse_bin';                 M = 'WareHouse Bin';                D = 'Warehouse Bin Locations';        R = 'warehouse-bins'; G = 'Inventory' },
    @{ T = 'ship_carrier';             M = 'Ship Carrier Desc';            D = 'Shipping Carriers';              R = 'shipping-carriers'; G = 'Shipping' },
    @{ T = 'ship_method';              M = 'Ship Method';                  D = 'Shipping Methods';               R = 'shipping-methods'; G = 'Shipping' },
    @{ T = 'ship_to_location';         M = 'Ship to Location';             D = 'Ship To Locations';              R = 'ship-to-locations'; G = 'Shipping' },
    @{ T = 'ship_via';                 M = 'Ship Via';                     D = 'Ship Via';                       R = 'ship-via'; G = 'Shipping' },
    @{ T = 'country_ship_method';      M = 'Country Ship Method';          D = 'Country Shipping Methods';       R = 'country-shipping-methods'; G = 'Shipping' },
    @{ T = 'country_shipping_req';     M = 'Country Shipping Requirement'; D = 'Country Shipping Requirements';  R = 'country-shipping-requirements'; G = 'Shipping' },
    @{ T = 'compensation';             M = 'Compensation';                 D = 'Compensation Types';             R = 'compensation-types'; G = 'Payroll' },
    @{ T = 'holiday';                  M = 'Holiday';                      D = 'Holidays';                       R = 'holidays'; G = 'Payroll' },
    @{ T = 'payroll_schedule';         M = 'Payroll Schedule';             D = 'Payroll Schedules';              R = 'payroll-schedules'; G = 'Payroll' },
    @{ T = 'sched_activity_type';      M = 'SchedActivityType';            D = 'Private Activity Types';         R = 'activity-types'; G = 'Scheduling' },
    @{ T = 'version';                  M = 'Versions';                     D = 'Versions';                       R = 'versions'; G = 'Administration' },
    @{ T = 'app_resource';             M = 'App Resource';                 D = 'Application Resources';          R = 'app-resources'; G = 'Administration' },
    @{ T = 'email';                    M = 'Email';                        D = 'Application Email Format';       R = 'email-formats'; G = 'Administration' },
    @{ T = 'prod_mkt_val_factor';      M = 'Product Market Value Factor';  D = 'Product Market Value Factor';    R = 'product-market-value-factors'; G = 'Products' },
    @{ T = 'unit_cost_adj';            M = 'Unit Cost Adjustment';         D = 'Unit Cost Adjustment Codes';     R = 'unit-cost-adjustments'; G = 'Products' },
    @{ T = 'cc_rpt_client_inv_levels'; M = 'Client Inventory Levels';      D = 'Client Inventory Levels Report'; R = 'automated-reports/client-inventory-levels'; G = 'AutomatedReports' },
    @{ T = 'cc_rpt_code_off';          M = 'Code Off Report';              D = 'Code Off Report';                R = 'automated-reports/code-off'; G = 'AutomatedReports' },
    @{ T = 'cc_rpt_open_labor';        M = 'Open Labor';                   D = 'Open Labor Report';              R = 'automated-reports/open-labor'; G = 'AutomatedReports' },
    @{ T = 'cc_rpt_project_status';    M = 'Project Status';               D = 'Project Status Report';          R = 'automated-reports/project-status'; G = 'AutomatedReports' },
    @{ T = 'cc_rpt_shipped';           M = 'Shipped';                      D = 'Shipped Report';                 R = 'automated-reports/shipped'; G = 'AutomatedReports' }
)

$classOverrides = @{ 'version' = 'AppVersion'; 'reason_cd' = 'ReasonCode' }
$propertyOverrides = @{ 'country.country' = 'CountryCode'; 'state.state' = 'StateCode'; 'zone.zone' = 'ZoneId' }
$auditColumns = @{ 'last_update_userid' = 'LastUpdateUserId'; 'last_update_dt' = 'LastUpdateDt'; 'curr_timestamp' = 'RowVersion' }
$nl = "`r`n"

function ConvertTo-Pascal([string]$name) {
    (($name -split '_') | Where-Object { $_ } | ForEach-Object { $_.Substring(0, 1).ToUpperInvariant() + $_.Substring(1).ToLowerInvariant() }) -join ''
}

function ConvertTo-Camel([string]$name) {
    $name.Substring(0, 1).ToLowerInvariant() + $name.Substring(1)
}

function Get-RouteConstraint([string]$clr) {
    switch -Exact ($clr) {
        'byte' { ':int' } 'short' { ':int' } 'int' { ':int' } 'long' { ':long' }
        'decimal' { ':decimal' } 'DateTime' { ':datetime' } 'bool' { ':bool' } 'Guid' { ':guid' }
        default { '' }
    }
}

function Get-RouteValue($info) {
    if ($info.Clr -eq 'DateTime') { return 'RouteDate.Format(dto.' + $info.Property + ')' }
    return 'dto.' + $info.Property
}

function Get-ClrType($c) {
    switch -Exact ($c.data_type) {
        'char' { 'string' } 'varchar' { 'string' } 'nchar' { 'string' } 'nvarchar' { 'string' } 'text' { 'string' } 'ntext' { 'string' }
        'tinyint' { 'byte' } 'smallint' { 'short' } 'int' { 'int' } 'bigint' { 'long' }
        'decimal' { 'decimal' } 'numeric' { 'decimal' } 'money' { 'decimal' } 'smallmoney' { 'decimal' }
        'bit' { 'bool' } 'float' { 'double' } 'real' { 'float' }
        'datetime' { 'DateTime' } 'smalldatetime' { 'DateTime' } 'date' { 'DateTime' } 'datetime2' { 'DateTime' }
        'timestamp' { 'byte[]' } 'varbinary' { 'byte[]' } 'binary' { 'byte[]' } 'image' { 'byte[]' }
        'uniqueidentifier' { 'Guid' }
        default { throw "Unmapped SQL type '$($c.data_type)' on $($c.object_name).$($c.column_name)." }
    }
}

function Get-MaxChars($c) {
    $length = [int]$c.max_length
    if ($length -le 0) { return 0 }
    if ($c.data_type -in @('nchar', 'nvarchar')) { return [int]($length / 2) }
    if ($c.data_type -in @('char', 'varchar')) { return $length }
    return 0
}

function Get-StoreType($c) {
    $type = $c.data_type
    if ($type -in @('char', 'varchar', 'nchar', 'nvarchar', 'binary', 'varbinary')) {
        if ([int]$c.max_length -eq -1) { return "$type(max)" }
        if ($type -in @('nchar', 'nvarchar')) { return "$type($([int]$c.max_length / 2))" }
        return "$type($($c.max_length))"
    }
    if ($type -in @('decimal', 'numeric')) { return "$type($($c.precision),$($c.scale))" }
    return $type
}

function Get-DefaultLiteral($c, [string]$clr) {
    $text = $c.default_definition
    if ([string]::IsNullOrWhiteSpace($text)) { return $null }
    $value = $text.Trim()
    while ($value.StartsWith('(') -and $value.EndsWith(')')) { $value = $value.Substring(1, $value.Length - 2).Trim() }

    if ($clr -eq 'string') {
        if ($value -match "^N?'(.*)'$") { return '"' + (($Matches[1] -replace "''", "'") -replace '"', '\"') + '"' }
        return $null
    }
    if ($clr -eq 'bool') {
        if ($value -eq '1') { return 'true' }
        if ($value -eq '0') { return 'false' }
        return $null
    }
    if ($clr -in @('byte', 'short', 'int', 'long', 'decimal', 'double', 'float') -and $value -match '^-?\d+(\.\d+)?$') {
        if ($clr -eq 'decimal') { return $value + 'm' }
        if ($clr -eq 'float') { return $value + 'f' }
        if ($clr -in @('byte', 'short', 'int', 'long') -and $value.Contains('.')) { return $null }
        return $value
    }
    return $null
}

function Get-Attributes($info) {
    $attributes = @()
    if (-not $info.Nullable -and -not $info.Default -and $info.Property -ne 'ActiveInd') { $attributes += 'Required' }
    if ($info.Clr -eq 'string' -and $info.MaxChars -gt 0) { $attributes += "StringLength($($info.MaxChars))" }
    if ($info.DataType -in @('decimal', 'numeric')) { $attributes += "DecimalPrecision($($info.Precision), $($info.Scale))" }
    if ($info.Property -eq 'ActiveInd') { $attributes += 'RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")' }
    return $attributes
}

function Write-Code([string]$path, [string]$content) {
    $directory = Split-Path -Parent $path
    if (-not (Test-Path $directory)) { New-Item -ItemType Directory -Path $directory | Out-Null }
    [IO.File]::WriteAllText($path, $content, (New-Object Text.UTF8Encoding $false))
}

function Write-RequestClass([string]$path, [string]$className, $infos, [bool]$withRowVersion, [string]$module) {
    $usesPrecision = [bool]($infos | Where-Object { $_.DataType -in @('decimal', 'numeric') })
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.Append("using System.ComponentModel.DataAnnotations;$nl")
    if ($usesPrecision) { [void]$sb.Append("using Acuative.InsideEdge.Application.Common.Validation;$nl") }
    [void]$sb.Append($nl + "namespace Acuative.InsideEdge.Application.Setup.$module.Contracts;$nl$nl")
    [void]$sb.Append("public sealed class $className$nl{$nl")
    $first = $true
    foreach ($info in $infos) {
        if (-not $first) { [void]$sb.Append($nl) }
        $first = $false
        $attributes = Get-Attributes $info
        if ($attributes.Count -gt 0) { [void]$sb.Append('    [' + ($attributes -join ', ') + ']' + $nl) }
        [void]$sb.Append('    public ' + $info.Clr + '? ' + $info.Property + ' { get; set; }' + $nl)
    }
    if ($withRowVersion) {
        if (-not $first) { [void]$sb.Append($nl) }
        [void]$sb.Append("    [Required]$nl    public byte[]? RowVersion { get; set; }$nl")
    }
    [void]$sb.Append("}$nl")
    Write-Code $path $sb.ToString()
}

$allColumns = Import-Csv (Join-Path $EvidencePath 'columns.csv') |
    Where-Object { $_.schema_name -eq 'dbo' -and $_.object_type_desc -eq 'USER_TABLE' }
$columnsByTable = @{}
foreach ($column in $allColumns) {
    if (-not $columnsByTable.ContainsKey($column.object_name)) { $columnsByTable[$column.object_name] = New-Object System.Collections.ArrayList }
    [void]$columnsByTable[$column.object_name].Add($column)
}

$keysByTable = @{}
foreach ($key in (Import-Csv (Join-Path $EvidencePath 'primary-keys.csv') | Where-Object { $_.schema_name -eq 'dbo' })) {
    if (-not $keysByTable.ContainsKey($key.table_name)) { $keysByTable[$key.table_name] = New-Object System.Collections.ArrayList }
    [void]$keysByTable[$key.table_name].Add($key)
}

$triggersByTable = @{}
foreach ($trigger in (Import-Csv (Join-Path $EvidencePath 'trigger-metadata.csv') | Where-Object { $_.parent_schema_name -eq 'dbo' -and $_.parent_object_name })) {
    if (-not $triggersByTable.ContainsKey($trigger.parent_object_name)) { $triggersByTable[$trigger.parent_object_name] = New-Object System.Collections.ArrayList }
    [void]$triggersByTable[$trigger.parent_object_name].Add($trigger.trigger_name)
}

$menuLines = New-Object System.Collections.ArrayList
$routes = @{}
$serviceFilesWritten = 0
$endpointsWritten = 0
$endpointsKept = 0

foreach ($table in $tables) {
    $name = $table.T
    if (-not $columnsByTable.ContainsKey($name)) { throw "Table dbo.$name is not in columns.csv." }
    if (-not $keysByTable.ContainsKey($name)) { throw "Table dbo.$name has no primary key." }
    if ($routes.ContainsKey($table.R)) { throw "Duplicate route $($table.R)." }
    $routes[$table.R] = $true

    $class = if ($classOverrides.ContainsKey($name)) { $classOverrides[$name] } else { ConvertTo-Pascal $name }
    $module = $table.G
    if (-not $module) { throw "Table dbo.$name has no business module (G)." }
    $domainDir = Join-Path $domainRoot $module
    $configDir = Join-Path $persistenceRoot "$module\Configurations"
    $contractsDir = Join-Path $applicationRoot "$module\Contracts"
    $servicesDir = Join-Path $applicationRoot "$module\Services"
    $endpointsDir = Join-Path $endpointsRoot $module
    $columns = $columnsByTable[$name] | Sort-Object { [int]$_.column_id }
    $keyColumns = @($keysByTable[$name] | Sort-Object { [int]$_.key_ordinal } | ForEach-Object { $_.column_name })

    foreach ($audit in $auditColumns.Keys) {
        $match = $columns | Where-Object { $_.column_name -eq $audit }
        if (-not $match) { throw "dbo.$name has no $audit column." }
        if ($match.is_nullable -eq 'True') { throw "dbo.$name.$audit is nullable." }
    }

    $columnInfos = @()
    foreach ($c in $columns) {
        $isAudit = $auditColumns.ContainsKey($c.column_name)
        $overrideKey = "$name.$($c.column_name)"
        $property = if ($isAudit) { $auditColumns[$c.column_name] }
                    elseif ($propertyOverrides.ContainsKey($overrideKey)) { $propertyOverrides[$overrideKey] }
                    else { ConvertTo-Pascal $c.column_name }
        if ($property -eq $class) { $property = $property + 'Value' }

        $clr = Get-ClrType $c
        $columnInfos += [pscustomobject]@{
            Column      = $c.column_name
            Property    = $property
            Clr         = $clr
            Nullable    = ($c.is_nullable -eq 'True')
            Identity    = ($c.is_identity -eq 'True')
            Computed    = ($c.is_computed -eq 'True')
            ComputedSql = $c.computed_definition
            RowVersion  = ($c.data_type -eq 'timestamp')
            Audit       = $isAudit
            Key         = ($keyColumns -contains $c.column_name)
            MaxChars    = (Get-MaxChars $c)
            StoreType   = (Get-StoreType $c)
            DataType    = $c.data_type
            Precision   = $c.precision
            Scale       = $c.scale
            Default     = (Get-DefaultLiteral $c $clr)
        }
    }

    $duplicates = $columnInfos | Group-Object Property | Where-Object { $_.Count -gt 1 }
    if ($duplicates) { throw "dbo.$name maps two columns to the property $($duplicates[0].Name)." }

    $hasActive = [bool]($columnInfos | Where-Object { $_.Column -eq 'active_ind' })
    $writable = @($columnInfos | Where-Object { -not $_.Audit -and -not $_.Computed -and -not $_.RowVersion -and -not $_.Identity })
    $writableNonKey = @($writable | Where-Object { -not $_.Key })
    $keys = @($keyColumns | ForEach-Object { $col = $_; $columnInfos | Where-Object { $_.Column -eq $col } })
    $canUpdate = $writableNonKey.Count -gt 0
    $canDelete = $hasActive -or $name.StartsWith('cc_rpt_')

    # ---------- Domain entity ----------
    $interfaces = if ($hasActive) { 'SetupEntity, IHasActiveFlag' } else { 'SetupEntity' }
    $sb = New-Object System.Text.StringBuilder
    if ($hasActive) { [void]$sb.Append("using Acuative.InsideEdge.Domain.Common;$nl$nl") }
    [void]$sb.Append("namespace Acuative.InsideEdge.Domain.Setup.$module;$nl$nl")
    [void]$sb.Append("public sealed class $class : $interfaces$nl{$nl")
    foreach ($info in ($columnInfos | Where-Object { -not $_.Audit })) {
        if ($info.Property -eq 'ActiveInd') {
            $initializer = if ($info.Default) { $info.Default } else { '"Y"' }
            [void]$sb.Append("    public string ActiveInd { get; set; } = $initializer;$nl")
            continue
        }
        $type = $info.Clr
        $initializer = ''
        if ($info.Nullable) { $type = $type + '?' }
        elseif ($info.Clr -eq 'string') { $initializer = if ($info.Default) { " = $($info.Default);" } else { ' = string.Empty;' } }
        elseif ($info.Clr -eq 'byte[]') { $initializer = ' = [];' }
        elseif ($info.Default) { $initializer = " = $($info.Default);" }
        [void]$sb.Append("    public $type $($info.Property) { get; set; }$initializer$nl")
    }
    [void]$sb.Append("}$nl")
    Write-Code (Join-Path $domainDir "$class.cs") $sb.ToString()

    # ---------- EF Core configuration ----------
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.Append("using Acuative.InsideEdge.Domain.Setup.$module;$nl")
    [void]$sb.Append("using Microsoft.EntityFrameworkCore;$nl")
    [void]$sb.Append("using Microsoft.EntityFrameworkCore.Metadata.Builders;$nl$nl")
    [void]$sb.Append("namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.$module.Configurations;$nl$nl")
    [void]$sb.Append("internal sealed class $($class)Configuration : IEntityTypeConfiguration<$class>$nl{$nl")
    [void]$sb.Append("    public void Configure(EntityTypeBuilder<$class> builder)$nl    {$nl")
    [void]$sb.Append("        builder.ToTable(""$name"", AppDbContext.LegacySchema, table =>$nl        {$nl")
    [void]$sb.Append("            table.ExcludeFromMigrations();$nl")
    if ($triggersByTable.ContainsKey($name)) {
        foreach ($trigger in $triggersByTable[$name]) { [void]$sb.Append("            table.HasTrigger(""$trigger"");$nl") }
    }
    [void]$sb.Append("        });$nl$nl")
    $keyProperties = @($keys | ForEach-Object { $_.Property })
    if ($keyProperties.Count -eq 1) {
        [void]$sb.Append("        builder.HasKey(e => e.$($keyProperties[0]));$nl$nl")
    }
    else {
        [void]$sb.Append("        builder.HasKey(e => new { " + (($keyProperties | ForEach-Object { "e.$_" }) -join ', ') + " });$nl$nl")
    }
    foreach ($info in $columnInfos) {
        $line = "        builder.Property(e => e.$($info.Property)).HasColumnName(""$($info.Column)"")"
        if ($info.RowVersion) {
            $line += '.IsRowVersion()'
        }
        else {
            $line += ".HasColumnType(""$($info.StoreType)"")"
            if ($info.Clr -eq 'string') {
                if ($info.MaxChars -gt 0) { $line += ".HasMaxLength($($info.MaxChars))" }
                if ($info.DataType -in @('char', 'varchar', 'text')) { $line += '.IsUnicode(false)' }
                if ($info.DataType -in @('char', 'nchar')) { $line += '.IsFixedLength()' }
            }
            if ($info.DataType -in @('decimal', 'numeric')) { $line += ".HasPrecision($($info.Precision), $($info.Scale))" }
            if ($info.Computed) {
                $sql = if ($info.ComputedSql) { $info.ComputedSql.Replace('"', '""') } else { '' }
                $line += ".HasComputedColumnSql(@""$sql"")"
            }
            elseif ($info.Identity) { $line += '.ValueGeneratedOnAdd()' }
            elseif ($info.Key) { $line += '.ValueGeneratedNever()' }
        }
        [void]$sb.Append("$line;$nl")
    }
    [void]$sb.Append("    }$nl}$nl")
    Write-Code (Join-Path $configDir "$($class)Configuration.cs") $sb.ToString()

    # ---------- Response DTO ----------
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.Append("namespace Acuative.InsideEdge.Application.Setup.$module.Contracts;$nl$nl")
    [void]$sb.Append("public sealed class $($class)Dto$nl{$nl")
    foreach ($info in $columnInfos) {
        $type = $info.Clr
        $initializer = ''
        if ($info.Nullable) { $type = $type + '?' }
        elseif ($info.Clr -eq 'string') { $initializer = ' = string.Empty;' }
        elseif ($info.Clr -eq 'byte[]') { $initializer = ' = [];' }
        [void]$sb.Append("    public $type $($info.Property) { get; set; }$initializer$nl")
    }
    [void]$sb.Append("}$nl")
    Write-Code (Join-Path $contractsDir "$($class)Dto.cs") $sb.ToString()

    # ---------- Requests ----------
    Write-RequestClass (Join-Path $contractsDir "Create$($class)Request.cs") "Create$($class)Request" $writable $false $module
    Write-RequestClass (Join-Path $contractsDir "Update$($class)Request.cs") "Update$($class)Request" $writableNonKey $true $module

    # ---------- Menu constant ----------
    [void]$menuLines.Add("    public const string $class = ""$($table.M)"";")

    # ---------- Entity service (created once, never overwritten) ----------
    $genericTypes = "$class, $($class)Dto, Create$($class)Request, Update$($class)Request"
    $serviceInterfaceFile = Join-Path $servicesDir "I$($class)Service.cs"
    if (-not (Test-Path $serviceInterfaceFile)) {
        $sb = New-Object System.Text.StringBuilder
        [void]$sb.Append("using Acuative.InsideEdge.Application.Common.Services;$nl")
        [void]$sb.Append("using Acuative.InsideEdge.Application.Setup.$module.Contracts;$nl")
        [void]$sb.Append("using Acuative.InsideEdge.Domain.Setup.$module;$nl$nl")
        [void]$sb.Append("namespace Acuative.InsideEdge.Application.Setup.$module.Services;$nl$nl")
        [void]$sb.Append("public interface I$($class)Service : IGenericService<$genericTypes>$nl")
        [void]$sb.Append("{$nl}$nl")
        Write-Code $serviceInterfaceFile $sb.ToString()
        $serviceFilesWritten++
    }

    $serviceFile = Join-Path $servicesDir "$($class)Service.cs"
    if (-not (Test-Path $serviceFile)) {
        $sb = New-Object System.Text.StringBuilder
        [void]$sb.Append("using Acuative.InsideEdge.Application.Common.Services;$nl")
        [void]$sb.Append("using Acuative.InsideEdge.Application.Interfaces.Persistence;$nl")
        [void]$sb.Append("using Acuative.InsideEdge.Application.Setup.$module.Contracts;$nl")
        [void]$sb.Append("using Acuative.InsideEdge.Domain.Setup.$module;$nl")
        [void]$sb.Append("using FluentValidation;$nl$nl")
        [void]$sb.Append("namespace Acuative.InsideEdge.Application.Setup.$module.Services;$nl$nl")
        [void]$sb.Append("public sealed class $($class)Service($nl")
        [void]$sb.Append("    IUnitOfWork unitOfWork,$nl")
        [void]$sb.Append("    IReadRepository<$class> reader,$nl")
        [void]$sb.Append("    IValidator<Create$($class)Request> createValidator,$nl")
        [void]$sb.Append("    IValidator<Update$($class)Request> updateValidator)$nl")
        [void]$sb.Append("    : GenericService<$genericTypes>(unitOfWork, reader, createValidator, updateValidator), I$($class)Service$nl")
        [void]$sb.Append("{$nl}$nl")
        Write-Code $serviceFile $sb.ToString()
        $serviceFilesWritten++
    }

    # ---------- Minimal API endpoint group (created once) ----------
    $endpointsFile = Join-Path $endpointsDir "$($class)Endpoints.cs"
    if ($Force -or -not (Test-Path $endpointsFile)) {
        $template = ($keys | ForEach-Object { '{' + (ConvertTo-Camel $_.Property) + (Get-RouteConstraint $_.Clr) + '}' }) -join '/'
        $keyParameters = ($keys | ForEach-Object { $_.Clr + ' ' + (ConvertTo-Camel $_.Property) }) -join ', '
        $keyArray = '[' + (($keys | ForEach-Object { ConvertTo-Camel $_.Property }) -join ', ') + ']'
        $routeValues = 'dto => new { ' + (($keys | ForEach-Object { (ConvertTo-Camel $_.Property) + ' = ' + (Get-RouteValue $_) }) -join ', ') + ' }'
        $service = "I$($class)Service"
        $dto = "$($class)Dto"
        $menu = "LegacyMenus.$class"
        $display = $table.D

        $sb = New-Object System.Text.StringBuilder
        [void]$sb.Append("using Acuative.InsideEdge.Application.Identity;$nl")
        [void]$sb.Append("using Acuative.InsideEdge.Application.Setup.$module.Contracts;$nl")
        [void]$sb.Append("using Acuative.InsideEdge.Application.Setup.$module.Services;$nl")
        [void]$sb.Append("using Acuative.InsideEdge.Domain.Identity;$nl")
        [void]$sb.Append("using Acuative.InsideEdge.SharedKernel.Paging;$nl")
        [void]$sb.Append("using Acuative.InsideEdge.WebApi.Authorization;$nl")
        [void]$sb.Append("using Acuative.InsideEdge.WebApi.Http;$nl")
        [void]$sb.Append("using Acuative.InsideEdge.WebApi.Models;$nl")
        [void]$sb.Append("using Microsoft.AspNetCore.Http.HttpResults;$nl")
        if ($canDelete) { [void]$sb.Append("using Microsoft.AspNetCore.Mvc;$nl") }
        [void]$sb.Append($nl + "namespace Acuative.InsideEdge.WebApi.Endpoints.Setup.$module;$nl$nl")
        [void]$sb.Append("internal sealed class $($class)Endpoints : IEndpointGroup$nl{$nl")
        [void]$sb.Append("    private const string GetName = ""Get$class"";$nl$nl")
        [void]$sb.Append("    public void Map(IEndpointRouteBuilder app)$nl    {$nl")
        [void]$sb.Append("        var group = app.MapGroup(""/api/$($table.R)"")$nl")
        [void]$sb.Append("            .WithTags(""$display"")$nl")
        [void]$sb.Append("            .ProducesProblem(StatusCodes.Status401Unauthorized)$nl")
        [void]$sb.Append("            .ProducesProblem(StatusCodes.Status403Forbidden);$nl$nl")

        [void]$sb.Append("        group.MapGet("""", GetListAsync)$nl")
        [void]$sb.Append("            .WithName(""Get$($class)List"")$nl")
        [void]$sb.Append("            .WithSummary(""List $display (paged; search, sort and filter by field)."")$nl")
        [void]$sb.Append("            .RequirePermission($menu, PermissionLevel.View)$nl")
        [void]$sb.Append("            .ProducesValidationProblem();$nl$nl")

        [void]$sb.Append("        group.MapGet(""$template"", GetAsync)$nl")
        [void]$sb.Append("            .WithName(GetName)$nl")
        [void]$sb.Append("            .WithSummary(""Get one $display record."")$nl")
        [void]$sb.Append("            .RequirePermission($menu, PermissionLevel.View)$nl")
        [void]$sb.Append("            .ProducesProblem(StatusCodes.Status404NotFound);$nl$nl")

        [void]$sb.Append("        group.MapPost("""", CreateAsync)$nl")
        [void]$sb.Append("            .WithName(""Create$class"")$nl")
        [void]$sb.Append("            .WithSummary(""Create a $display record."")$nl")
        [void]$sb.Append("            .RequirePermission($menu, PermissionLevel.Update)$nl")
        [void]$sb.Append("            .ProducesValidationProblem()$nl")
        [void]$sb.Append("            .ProducesProblem(StatusCodes.Status409Conflict);$nl")

        if ($canUpdate) {
            [void]$sb.Append($nl + "        group.MapPut(""$template"", UpdateAsync)$nl")
            [void]$sb.Append("            .WithName(""Update$class"")$nl")
            [void]$sb.Append("            .WithSummary(""Update a $display record. Send the rowVersion you read; keys cannot change."")$nl")
            [void]$sb.Append("            .RequirePermission($menu, PermissionLevel.Update)$nl")
            [void]$sb.Append("            .ProducesValidationProblem()$nl")
            [void]$sb.Append("            .ProducesProblem(StatusCodes.Status404NotFound)$nl")
            [void]$sb.Append("            .ProducesProblem(StatusCodes.Status409Conflict);$nl")
        }

        if ($canDelete) {
            $summary = if ($hasActive) { "Deactivate a $display record (active flag set to N). Send its rowVersion in If-Match." }
                       else { "Delete a $display record. Send its rowVersion in If-Match." }
            [void]$sb.Append($nl + "        group.MapDelete(""$template"", DeleteAsync)$nl")
            [void]$sb.Append("            .WithName(""Delete$class"")$nl")
            [void]$sb.Append("            .WithSummary(""$summary"")$nl")
            [void]$sb.Append("            .RequirePermission($menu, PermissionLevel.Update)$nl")
            [void]$sb.Append("            .ProducesValidationProblem()$nl")
            [void]$sb.Append("            .ProducesProblem(StatusCodes.Status404NotFound)$nl")
            [void]$sb.Append("            .ProducesProblem(StatusCodes.Status409Conflict);$nl")
        }

        [void]$sb.Append("    }$nl$nl")

        [void]$sb.Append("    private static async Task<Results<Ok<PagedResult<$dto>>, ProblemHttpResult>> GetListAsync($nl")
        [void]$sb.Append("        [AsParameters] ListQuery query, HttpRequest httpRequest, $service service, CancellationToken ct) =>$nl")
        [void]$sb.Append("        (await service.GetPageAsync(query.ToPageRequest(httpRequest.Query), ct)).ToOk();$nl$nl")

        [void]$sb.Append("    private static async Task<Results<Ok<$dto>, ProblemHttpResult>> GetAsync($nl")
        [void]$sb.Append("        $keyParameters, $service service, CancellationToken ct) =>$nl")
        [void]$sb.Append("        (await service.GetAsync($keyArray, ct)).ToOk();$nl$nl")

        [void]$sb.Append("    private static async Task<Results<CreatedAtRoute<$dto>, ProblemHttpResult>> CreateAsync($nl")
        [void]$sb.Append("        Create$($class)Request request, $service service, CancellationToken ct) =>$nl")
        [void]$sb.Append("        (await service.CreateAsync(request, ct)).ToCreated(GetName, $routeValues);$nl")

        if ($canUpdate) {
            [void]$sb.Append($nl + "    private static async Task<Results<Ok<$dto>, ProblemHttpResult>> UpdateAsync($nl")
            [void]$sb.Append("        $keyParameters, Update$($class)Request request, $service service, CancellationToken ct) =>$nl")
            [void]$sb.Append("        (await service.UpdateAsync($keyArray, request, ct)).ToOk();$nl")
        }

        if ($canDelete) {
            [void]$sb.Append($nl + "    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync($nl")
            [void]$sb.Append("        $keyParameters, [FromHeader(Name = ""If-Match"")] string? ifMatch, $service service, CancellationToken ct) =>$nl")
            [void]$sb.Append("        (await service.DeleteAsync($keyArray, RowVersionHeader.Parse(ifMatch), ct)).ToNoContent();$nl")
        }

        [void]$sb.Append("}$nl")
        Write-Code $endpointsFile $sb.ToString()
        $endpointsWritten++
    }
    else {
        $endpointsKept++
    }
}

$menus = "namespace Acuative.InsideEdge.Application.Identity;$nl$nl" +
    "public static class LegacyMenus$nl{$nl" + ($menuLines -join $nl) + "$nl}$nl"
Write-Code $menusFile $menus

# ---------- Validators (from the attributes on the contracts written above) ----------
& (Join-Path $PSScriptRoot 'Generate-SetupValidators.ps1') -SolutionRoot $SolutionRoot

"Generated $($tables.Count) setup tables; service files written: $serviceFilesWritten; endpoint groups written: $endpointsWritten, kept: $endpointsKept."
