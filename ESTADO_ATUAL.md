# CLOCK

Atualizado em 18/11/2026. Aplicativo nativo Windows em C# e Windows Forms.

## Abrir

O atalho **Configurar despertador.lnk** fica dentro desta pasta CLOCK. Ele abre CLOCK.exe --configurar. Abrir CLOCK.exe sem argumentos também abre o painel.

## Painel

- Relógio digital ao vivo e data em português.
- Horário permite escolher data, hora, volume de 1% a 100%, duração da soneca, repetição diária e proteção contra suspensão automática.
- Sons e intervalos permite ouvir prévias, adicionar WAV PCM de 16 bits, remover sons da lista, mudar a ordem e definir a troca de som, duração do toque e silêncio entre ciclos. Remover da lista preserva o arquivo original.
- Proteção permite ativar ou desativar a reativação por inatividade e escolher os períodos de observação e de inatividade. O período de inatividade precisa caber na observação.
- Salvar e armar valida os sons e os intervalos antes de atualizar a tarefa. As alterações valem para as próximas execuções.
- Pausar alarme desativa a tarefa agendada e silencia uma execução em andamento. Retomar alarme reativa a tarefa e a execução pausada.
- Testar salvo executa um teste acelerado com as preferências salvas. O teste encerra sozinho após verificar o botão vermelho e a proteção.

## Durante o toque

A janela mostra o relógio, o nome do som e o volume. O botão vermelho para o toque e inicia a proteção, quando habilitada. O segundo clique encerra o toque da proteção.

Pausar silencia e congela a contagem até Retomar. Soneca silencia e retoma automaticamente após o intervalo configurado. A soneca fica indisponível enquanto a tarefa estiver pausada pelo painel.

## Agendamento e energia

A tarefa do Windows se chama CLOCK - Despertador e usa a sessão interativa do usuário. As preferências são armazenadas na descrição XML da própria tarefa e os argumentos preservam o volume. Configurações da versão anterior são carregadas com os padrões originais.

O alarme único de 18/11/2026 às 07:00 já executou com retorno 0. A atualização preservou esse histórico. Para agendar o próximo, escolha data e hora no painel e clique em Salvar e armar.

A opção diária usa o gatilho diário do Agendador. O programa calcula a ocorrência atual para evitar que a data inicial antiga seja usada como identificador de todas as execuções.

WakeToRun continua ativado na tarefa, inclusive na bateria. Os temporizadores de despertar do plano de energia foram habilitados anteriormente. O processo de reserva acompanha a tarefa, respeita a opção Manter o PC acordado e verifica a última execução antes de tentar um disparo de contingência.

Se a sessão estiver bloqueada, desbloqueie para usar o botão. A retomada de suspensão depende do Windows e do firmware. Os testes desta rodada ocorreram com o PC acordado.

## Compilar e executar

Armar-Despertador.ps1 aceita -Horario com data, hora e fuso, -Volume de 1 a 100 e -ManterAcordado opcional. Ele compila os seis arquivos C# quando necessário.

CLOCK.exe --test 25 executa o teste acelerado. Os registros ficam em despertador.log e teste.log. Executáveis, atalhos e logs ficam fora do Git.

## Verificação desta rodada

Teste executado na sessão do Uto com tarefa temporária separada. Confirmados salvamento e reabertura, volume da tarefa diária, repetição diária, validação sem sobrescrever configurações válidas, dez sons, prévia, reordenação, remoção, pausa e retomada da tarefa, pausa do toque, retorno da soneca e início da proteção pelo botão vermelho. O teste acelerado completo também confirmou troca de som e segundo toque por inatividade.
