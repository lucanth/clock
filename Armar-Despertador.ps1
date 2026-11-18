param(
    [Parameter(Mandatory)]
    [DateTimeOffset]$Horario,
    [switch]$ManterAcordado
)

$ErrorActionPreference = 'Stop'
$executavel = Join-Path $PSScriptRoot 'Despertador.exe'
if ($Horario -le [DateTimeOffset]::Now) {
    throw 'Escolha um horario futuro.'
}
$fonte = Get-Item -LiteralPath (Join-Path $PSScriptRoot 'Despertador.cs')
$compilado = Get-Item -LiteralPath $executavel -ErrorAction SilentlyContinue
if (!$compilado -or $compilado.LastWriteTimeUtc -lt $fonte.LastWriteTimeUtc) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    & $compiler /nologo /codepage:65001 /target:winexe /reference:System.Windows.Forms.dll `
        /reference:System.Drawing.dll "/out:$executavel" $fonte.FullName
    if ($LASTEXITCODE -ne 0) {
        throw 'Falha ao compilar o despertador.'
    }
}

$usuario = [Security.Principal.WindowsIdentity]::GetCurrent().Name
$principal = New-ScheduledTaskPrincipal -UserId $usuario -LogonType Interactive
$acao = New-ScheduledTaskAction -Execute $executavel -WorkingDirectory $PSScriptRoot
$gatilho = New-ScheduledTaskTrigger -Once -At $Horario.LocalDateTime
$opcoes = New-ScheduledTaskSettingsSet -WakeToRun -StartWhenAvailable `
    -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero)

Register-ScheduledTask -TaskName 'CLOCK - Despertador' -Action $acao -Trigger $gatilho `
    -Settings $opcoes -Principal $principal -Force | Out-Null
if ($ManterAcordado) {
    Start-Process -FilePath $executavel -ArgumentList @('--aguardar', $Horario.ToString('o')) -WindowStyle Hidden
}

$tarefa = Get-ScheduledTask -TaskName 'CLOCK - Despertador'
$info = $tarefa | Get-ScheduledTaskInfo
[pscustomobject]@{
    Tarefa = $tarefa.TaskName
    ProximoToque = $info.NextRunTime.ToString('dd/MM/yyyy HH:mm:ss')
    Usuario = $tarefa.Principal.UserId
    WakeToRun = $tarefa.Settings.WakeToRun
    ExecucaoNaBateria = !$tarefa.Settings.DisallowStartIfOnBatteries
}
