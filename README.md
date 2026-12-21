# CLOCK

Despertador para Windows com soneca, repetição diária e uma proteção opcional que volta a tocar se você ficar sem usar o teclado ou o mouse depois de parar o alarme.

![Painel do CLOCK com o próximo alarme e os ajustes de horário](docs/painel.png)

## Baixar e abrir

1. Acesse a página de [Releases](https://github.com/lucanth/clock/releases) e baixe **CLOCK.exe** na seção **Assets** da versão desejada.
2. Guarde o arquivo em uma pasta permanente onde você tenha permissão de escrita. O Agendador de Tarefas usa esse caminho para abrir o programa.
3. Abra **CLOCK.exe**. O programa dispensa instalação.

O executável não tem assinatura digital. Se o Microsoft Defender SmartScreen exibir um aviso, confira a origem do arquivo. Só escolha **Mais informações** e **Executar assim mesmo** se confiar no download.

## Configurar o alarme

1. Em **Horário**, escolha uma data e hora futuras. Ajuste o volume e a duração da soneca. Se quiser, marque a repetição diária ou a opção de manter o PC acordado.
2. Em **Sons e intervalos**, ouça os sons, adicione arquivos WAV PCM de 16 bits e ajuste a ordem, a duração do toque e as pausas. Remover um som da lista preserva o arquivo original.
3. Em **Proteção**, escolha por quanto tempo observar a atividade após o primeiro toque e quantos minutos de inatividade fazem o alarme tocar de novo. O segundo intervalo deve caber no primeiro.
4. Clique em **Salvar e armar** e confira o próximo alarme no topo. Você pode fechar o painel. O Windows mantém o agendamento na tarefa `CLOCK - Despertador`.

No painel, **Enter** salva e arma o alarme e **Esc** fecha a janela. **Pausar alarme** suspende o agendamento e silencia o toque em andamento. Use **Retomar alarme** para reativá-lo. **Testar alarme** executa uma simulação acelerada com as configurações salvas.

Durante o toque, use **Soneca** para adiar o alarme ou **Pausar** para silenciá-lo até retomar. O botão vermelho interrompe o som e inicia a proteção, se ativada. Se o alarme voltar a tocar por inatividade, o botão vermelho encerra o segundo toque.

![Tela de toque com relógio, botão vermelho, pausa e soneca](docs/toque.png)

Mantenha a sessão do Windows conectada e confira o volume do sistema. A retomada da suspensão depende do equipamento e das configurações de energia. O alarme não liga um computador desligado.

## Requisitos

- Windows 10 ou 11 de 64 bits.
- .NET Framework 4.8 ou superior, já incluído nas versões recentes do Windows 10 e no Windows 11.

## Compilar

Na pasta do projeto, execute no PowerShell

```powershell
.\build.ps1
```

O script usa o compilador C# de 64 bits do .NET Framework instalado no Windows e gera um único arquivo, `dist\CLOCK.exe`, com ícone e manifesto incorporados. Compilar não agenda alarmes.

## Licença

[MIT](LICENSE) © 2026 lucanth
