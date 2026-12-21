param(
    [Parameter(Mandatory)]
    [DateTimeOffset]$Horario,
    [ValidateRange(1, 100)]
    [int]$Volume = 100,
    [switch]$ManterAcordado
)

$ErrorActionPreference = 'Stop'
$executavel = Join-Path $PSScriptRoot 'dist\CLOCK.exe'
if ($Horario -le [DateTimeOffset]::Now) {
    throw 'Escolha um horario futuro.'
}
& (Join-Path $PSScriptRoot 'build.ps1') -SeNecessario

$inicio = $Horario.ToString("yyyy-MM-dd'T'HH:mm:sszzz", [cultureinfo]::InvariantCulture)
$processo = Start-Process -FilePath $executavel -ArgumentList @('--agendar', $Volume, $inicio) -WindowStyle Hidden -PassThru -Wait
if ($processo.ExitCode -ne 0) {
    throw 'Falha ao armar o despertador. Veja dist\despertador.log.'
}
if ($ManterAcordado) {
    Start-Process -FilePath $executavel -ArgumentList '--reserva' -WindowStyle Hidden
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
