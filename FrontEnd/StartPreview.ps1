$ErrorActionPreference = 'Stop'
$nodeCommand = Get-Command node -ErrorAction SilentlyContinue
if ($nodeCommand) {
    $nodePath = $nodeCommand.Source
} else {
    $runtime = Get-ChildItem -LiteralPath 'C:/Program Files/WindowsApps' -Directory -Filter 'OpenAI.CodexPrimaryRuntime*' -ErrorAction SilentlyContinue |
        Sort-Object Name -Descending |
        Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName 'dependencies/node/bin/node.exe') } |
        Select-Object -First 1
    if (-not $runtime) { throw 'Cần cài Node.js để mở bản thiết kế. Không cần cài npm package.' }
    $nodePath = Join-Path $runtime.FullName 'dependencies/node/bin/node.exe'
}
Write-Host 'Mở http://127.0.0.1:4173/Web/ hoặc http://127.0.0.1:4173/Desktop/'
& $nodePath (Join-Path $PSScriptRoot 'preview.mjs')
