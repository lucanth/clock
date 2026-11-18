# CLOCK

Alarme único agendado para **18/11/2026 às 07:00**, horário de São Paulo, na sessão do Uto. A tarefa do Windows se chama `CLOCK - Despertador` e usa `WakeToRun`. Os temporizadores de despertar do plano de energia ativo foram habilitados na tomada e na bateria.

- O alarme toca em ciclos de 12 segundos de som e 3 de pausa. A cada 5 minutos, muda para outro som do Windows.
- A janela aparece por cima das outras com o botão vermelho **PARAR ALARME**. Se a sessão estiver bloqueada, o botão fica acessível após desbloquear.
- No primeiro clique, o som para e o aplicativo verifica a atividade do teclado e do mouse por 30 minutos. Ao atingir 15 minutos seguidos sem atividade nessa janela, o alarme volta a tocar. O segundo clique encerra.
- O aplicativo pede ao Windows para acender o monitor durante o toque. Um processo de reserva inibe a suspensão automática até as 07:00. A tarefa agendada continua configurada para despertar o computador se ele for suspenso manualmente.

Para agendar outro horário, execute `Armar-Despertador.ps1` no PowerShell da conta que receberá o alarme. Passe `-Horario` com data, hora e fuso, como `2030-05-10T07:00:00-03:00`. O script compila o executável quando necessário. O parâmetro opcional `-ManterAcordado` inicia a proteção contra suspensão automática até a hora do toque.

O diagnóstico do alarme fica em `despertador.log`. O teste acelerado usa `Despertador.exe --test` e grava em `teste.log`. Ele confirmou a troca de som, o botão e a reativação por inatividade na sessão do Uto. O teste ocorreu com o PC acordado.
