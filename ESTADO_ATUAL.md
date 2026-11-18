# CLOCK

Alarme único agendado para **18/11/2026 às 07:00**, horário de São Paulo, na sessão do Uto. A tarefa do Windows se chama `CLOCK - Despertador` e usa `WakeToRun`. Os temporizadores de despertar do plano de energia ativo foram habilitados na tomada e na bateria.

- O atalho **Configurar despertador**, na Área de Trabalho, abre a janela de configuração. Escolha data, hora e volume de 1% a 100% e clique em **Salvar e armar**.
- A janela lista `Alarm01.wav` a `Alarm10.wav` na ordem de toque e reproduz o som selecionado com o volume do controle. O percentual é aplicado ao alarme e respeita o volume geral do Windows.
- O alarme toca em ciclos de 12 segundos de som e 3 de pausa. A cada 5 minutos, muda para outro som do Windows.
- A janela aparece por cima das outras com o botão vermelho **PARAR ALARME**. Se a sessão estiver bloqueada, o botão fica acessível após desbloquear.
- No primeiro clique, o som para e o aplicativo verifica a atividade do teclado e do mouse por 30 minutos. Ao atingir 15 minutos seguidos sem atividade nessa janela, o alarme volta a tocar. O segundo clique encerra.
- O aplicativo pede ao Windows para acender o monitor durante o toque. O processo de reserva acompanha o horário salvo na tarefa e inibe a suspensão automática até o primeiro toque. A tarefa agendada continua configurada para despertar o computador se ele for suspenso manualmente.

Para agendar pelo terminal, execute `Armar-Despertador.ps1` no PowerShell da conta que receberá o alarme. Passe `-Horario` com data, hora e fuso, como `2030-05-10T07:00:00-03:00`, e `-Volume` de 1 a 100. O script compila `CLOCK.exe` quando necessário. O parâmetro opcional `-ManterAcordado` inicia a proteção contra suspensão automática até a hora do toque.

O diagnóstico do alarme fica em `despertador.log`. O teste acelerado usa `CLOCK.exe --test 38` e grava em `teste.log`. Ele verifica a troca de som, o botão e a reativação por inatividade na sessão do Uto. O teste ocorre com o PC acordado.
