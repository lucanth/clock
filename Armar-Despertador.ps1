param(
    [Parameter(Mandatory)]
    [DateTimeOffset]$Horario,
    [ValidateRange(1, 100)]
    [int]$Volume = 100,
    [switch]$ManterAcordado
)

$ErrorActionPreference = 'Stop'
$executavel = Join-Path $PSScriptRoot 'CLOCK.exe'
if ($Horario -le [DateTimeOffset]::Now) {
    throw 'Escolha um horario futuro.'
}
$fontes = 'Despertador.cs', 'Agendamento.cs', 'Configurador.cs', 'Sons.cs', 'Preferencias.cs', 'Visual.cs' | ForEach-Object {
    Get-Item -LiteralPath (Join-Path $PSScriptRoot $_)
}
$compilado = Get-Item -LiteralPath $executavel -ErrorAction SilentlyContinue
if (!$compilado -or ($fontes | Where-Object LastWriteTimeUtc -gt $compilado.LastWriteTimeUtc)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    & $compiler /nologo /codepage:65001 /target:winexe /reference:System.Windows.Forms.dll `
        /reference:System.Drawing.dll /reference:Microsoft.CSharp.dll "/out:$executavel" $fontes.FullName
    if ($LASTEXITCODE -ne 0) {
        throw 'Falha ao compilar o despertador.'
    }
}

$inicio = $Horario.ToString("yyyy-MM-dd'T'HH:mm:sszzz", [cultureinfo]::InvariantCulture)
$processo = Start-Process -FilePath $executavel -ArgumentList @('--agendar', $Volume, $inicio) -WindowStyle Hidden -PassThru -Wait
if ($processo.ExitCode -ne 0) {
    throw 'Falha ao armar o despertador. Veja despertador.log.'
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
