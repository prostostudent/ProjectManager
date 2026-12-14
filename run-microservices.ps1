# ЛР6. Запуск усіх мікросервісів і API Gateway, кожен в окремому вікні PowerShell.
#   powershell -ExecutionPolicy Bypass -File .\run-microservices.ps1
# Файл збережено в UTF-8 з BOM, щоб Windows PowerShell 5.1 правильно читав кирилицю.
# Після запуску відкрийте http://localhost:5100/swagger (шлюз). Щоб зупинити сервіс, закрийте його вікно.

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

# Спочатку одна збірка, щоб паралельні `dotnet run` не конфліктували за спільну бібліотеку BuildingBlocks.
dotnet build (Join-Path $root 'ProjectManager.sln') --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Збірка завершилася з помилками.' }

$services = @(
    @{ Name = 'Employees Service';   Project = 'microservices\ProjectManager.EmployeesService';   Url = 'http://localhost:5101' },
    @{ Name = 'Projects Service';    Project = 'microservices\ProjectManager.ProjectsService';    Url = 'http://localhost:5102' },
    @{ Name = 'Assignments Service'; Project = 'microservices\ProjectManager.AssignmentsService'; Url = 'http://localhost:5103' },
    @{ Name = 'API Gateway';         Project = 'microservices\ProjectManager.ApiGateway';         Url = 'http://localhost:5100' }
)

$shell = (Get-Process -Id $PID).Path   # той самий PowerShell (pwsh або powershell)
foreach ($s in $services) {
    $project = Join-Path $root $s.Project
    $command = "`$Host.UI.RawUI.WindowTitle = '$($s.Name)'; dotnet run --no-build --project '$project' --launch-profile http"
    Start-Process -FilePath $shell -ArgumentList '-NoExit', '-Command', $command | Out-Null
    Write-Host ("{0,-20} {1}" -f $s.Name, $s.Url)
}

Write-Host ''
Write-Host 'Swagger шлюзу:   http://localhost:5100/swagger'
Write-Host 'Стан сервісів:   http://localhost:5100/health'
