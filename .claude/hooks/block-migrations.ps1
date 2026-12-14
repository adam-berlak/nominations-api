# PreToolUse hook: blocks Edit/Write on files under Migrations/.
# Migrations must be generated with `dotnet ef migrations add <Name>`.

$ErrorActionPreference = 'Stop'

$raw = [Console]::In.ReadToEnd()
$payload = $raw | ConvertFrom-Json

$filePath = $payload.tool_input.file_path
if (-not $filePath) { exit 0 }

$projectDir = $env:CLAUDE_PROJECT_DIR
if (-not $projectDir) { $projectDir = $payload.cwd }

$path = $filePath -replace '\\', '/'
$root = ($projectDir -replace '\\', '/').TrimEnd('/') + '/'

if ($path.StartsWith($root, [StringComparison]::OrdinalIgnoreCase)) {
    $path = $path.Substring($root.Length)
}

if ($path -match '^(\./)?Migrations/') {
    [Console]::Error.WriteLine("Blocked: $filePath is a migration file. Do not hand-write or edit migrations. Change the model and run 'dotnet ef migrations add <Name>' instead.")
    exit 2
}

exit 0
