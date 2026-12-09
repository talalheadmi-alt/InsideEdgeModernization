param(
    [string]$Server = "JO-SERVER",
    [string]$Database = "InsidEdge",
    [string]$OutFile = "$env:TEMP\ie-schema.txt"
)

# Read-only helper: lists columns, keys, identity columns and triggers of the legacy tables the portal reads.
$connectionString = "Data Source=$Server;Initial Catalog=$Database;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Application Name=InsideEdge-SchemaQuery;Connect Timeout=15"
$tables = "'employee','emp_phone_num','emp_phone_type','emp_title','department','menu','operation'"
$queries = [ordered]@{
    'columns' = @"
SELECT TABLE_NAME, COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE, ORDINAL_POSITION
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME IN ($tables)
ORDER BY TABLE_NAME, ORDINAL_POSITION
"@
    'triggers' = @"
SELECT OBJECT_NAME(t.parent_id) AS table_name, t.name AS trigger_name, t.is_disabled
FROM sys.triggers t
WHERE OBJECT_NAME(t.parent_id) IN ($tables)
"@
    'primary_keys' = @"
SELECT kcu.TABLE_NAME, kcu.COLUMN_NAME, kcu.ORDINAL_POSITION
FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS tc
JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE kcu ON tc.CONSTRAINT_NAME = kcu.CONSTRAINT_NAME
WHERE tc.CONSTRAINT_TYPE = 'PRIMARY KEY' AND kcu.TABLE_NAME IN ($tables)
ORDER BY kcu.TABLE_NAME, kcu.ORDINAL_POSITION
"@
    'identity_columns' = @"
SELECT OBJECT_NAME(c.object_id) AS table_name, c.name AS column_name
FROM sys.identity_columns c
WHERE OBJECT_NAME(c.object_id) IN ($tables)
"@
    'menu_shape' = @"
SELECT COUNT(*) AS menus,
       SUM(CASE WHEN parent_menu_id IS NULL OR parent_menu_id = 0 THEN 1 ELSE 0 END) AS roots,
       SUM(CASE WHEN active_ind = 'Y' AND display_ind = 'Y' THEN 1 ELSE 0 END) AS visible
FROM dbo.menu
"@
}

$lines = New-Object System.Collections.Generic.List[string]
try {
    $connection = New-Object System.Data.SqlClient.SqlConnection $connectionString
    $connection.Open()
    foreach ($name in @($queries.get_Keys())) {
        $lines.Add("### $name")
        $command = $connection.CreateCommand()
        $command.CommandText = $queries[$name]
        $reader = $command.ExecuteReader()
        while ($reader.Read()) {
            $values = for ($i = 0; $i -lt $reader.FieldCount; $i++) { [string]$reader.GetValue($i) }
            $lines.Add(($values -join ' | '))
        }
        $reader.Close()
    }
    $connection.Close()
}
catch {
    $lines.Add("ERROR: $($_.Exception.Message)")
}

$lines | Set-Content -Path $OutFile -Encoding UTF8
"done" | Add-Content -Path $OutFile
