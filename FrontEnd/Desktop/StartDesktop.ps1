$ErrorActionPreference = 'Stop'
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'Cần .NET 8 SDK và Windows Desktop Runtime để chạy ứng dụng Windows Forms.'
}
dotnet run --project (Join-Path $PSScriptRoot 'LoViSong.Desktop.csproj')
if ($LASTEXITCODE -ne 0) { throw 'Không khởi chạy được Windows Forms. Xem lỗi build ở trên.' }
