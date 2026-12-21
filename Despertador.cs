using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class Despertador : ApplicationContext
{
    private const uint Continuous = 0x80000000;
    private const uint SystemRequired = 1;
    private const uint DisplayRequired = 2;

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInput
    {
        public uint Size;
        public uint Tick;
    }

    [DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref LastInput input);

    [DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint flags);

    [DllImport("user32.dll")]
    private static extern IntPtr PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly Timer timer = new Timer { Interval = 250 };
    private readonly Sons player = new Sons();
    private readonly Form form = new Form();
    private readonly Label title = new Label();
    private readonly Button stop = Visual.Botao("Parar alarme", true);
    private readonly bool test;
    private readonly DateTimeOffset startAt;
    private readonly int volume;
    private readonly Preferencias opcoes;
    private readonly bool acompanhaTarefa;
    private readonly Button pause = Visual.Botao("Pausar", false);
    private readonly Button snooze = Visual.Botao("Soneca", false);
    private readonly Label detalhe = new Label();
    private readonly Label horaAtual = new Label();
    private readonly Timer controle = new Timer { Interval = 1000 };
    private bool pausado;
    private bool pausaExterna;
    private DateTimeOffset? sonecaAte;
    private readonly TimeSpan soundInterval;
    private readonly TimeSpan idleLimit;
    private readonly TimeSpan watchDuration;
    private readonly string logPath;
    private TimeSpan ringStarted;
    private TimeSpan firstStop;
    private int currentSound = -1;
    private int soundChanges;
    private bool ringing;
    private bool started;
    private bool watching;
    private bool returned;
    private bool playing;
    private bool exiting;
    private bool unavailableSoundLogged;

    private Despertador(bool test, DateTimeOffset startAt, int volume, Preferencias opcoes, bool acompanhaTarefa)
    {
        this.test = test;
        this.startAt = startAt;
        this.volume = volume;
        this.opcoes = opcoes;
        this.acompanhaTarefa = acompanhaTarefa;
        soundInterval = test ? TimeSpan.FromSeconds(2) : TimeSpan.FromMinutes(opcoes.TrocaMinutos);
        idleLimit = test ? TimeSpan.FromSeconds(3) : TimeSpan.FromMinutes(opcoes.InatividadeMinutos);
        watchDuration = test ? TimeSpan.FromSeconds(9) : TimeSpan.FromMinutes(opcoes.VerificacaoMinutos);
        logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, test ? "teste.log" : "despertador.log");
        BuildWindow();
        timer.Tick += Tick;
        controle.Tick += Controle;
    }

    [STAThread]
    private static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        try
        {
            if (args.Length == 0 || (args.Length == 1 && args[0] == "--configurar"))
            {
                using (var configurador = new Configurador(Agendamento.NomeTarefa))
                    Application.Run(configurador);
                return 0;
            }
            if (args.Length == 1 && args[0] == "--reserva")
                return AguardarEmReserva();
            return Executar(args);
        }
        catch (Exception erro)
        {
            if (args.Length == 1 && args[0] == "--configurar")
                MessageBox.Show(erro.Message, "Configurar despertador", MessageBoxButtons.OK, MessageBoxIcon.Error);
            else
                File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "despertador.log"),
                    DateTimeOffset.Now.ToString("o") + " " + erro + Environment.NewLine);
            return 1;
        }
    }

    private static int Executar(string[] args)
    {
        if (args.Length == 2 && args[0] == "--diario")
        {
            Agendamento diario = Agendamento.Ler(Agendamento.NomeTarefa);
            if (diario == null || !diario.Ativo) return 0;
            DateTime ocorrencia = DateTime.Today.Add(diario.Horario.LocalDateTime.TimeOfDay);
            if (ocorrencia > DateTime.Now) ocorrencia = ocorrencia.AddDays(-1);
            args = new [] { "--alarme", diario.Volume.ToString(CultureInfo.InvariantCulture),
                new DateTimeOffset(ocorrencia).ToString(Agendamento.Formato, CultureInfo.InvariantCulture) };
        }
        bool test = (args.Length == 1 || args.Length == 2) && args[0] == "--test";
        bool agendar = args.Length == 3 && args[0] == "--agendar";
        bool agendado = args.Length == 3 && args[0] == "--alarme";
        DateTimeOffset startAt = DateTimeOffset.Now;
        int volume = Sons.DefaultVolume;
        if (test && args.Length == 2 && !Agendamento.VolumeValido(args[1], out volume))
            return 2;
        if (agendar || agendado)
        {
            if (!Agendamento.VolumeValido(args[1], out volume) ||
                !DateTimeOffset.TryParseExact(args[2], Agendamento.Formato, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out startAt))
                return 2;
        }
        else if (args.Length != 0 && !test)
            return 2;

        if (agendar)
        {
            new Agendamento(startAt, volume).Armar(Agendamento.NomeTarefa);
            return 0;
        }

        var mutexName = test ? @"Local\CLOCK.Despertador.Teste" : @"Local\CLOCK.Despertador";
        if (agendado)
            mutexName += "." + startAt.UtcDateTime.Ticks;
        bool firstInstance;
        using (var mutex = new System.Threading.Mutex(true, mutexName, out firstInstance))
        {
            if (!firstInstance)
                return 0;

            Agendamento salvo = Agendamento.Ler(Agendamento.NomeTarefa);
            Preferencias opcoes = salvo == null ? new Preferencias() : salvo.Opcoes;
            using (var alarm = new Despertador(test, startAt, volume, opcoes, agendado))
            {
                try
                {
                    alarm.Run();
                    return test && !alarm.returned ? 1 : 0;
                }
                catch (Exception error)
                {
                    alarm.Log(error.ToString());
                    return 1;
                }
                finally
                {
                    alarm.player.Stop();
                    SetThreadExecutionState(Continuous);
                }
            }
        }
    }

    private static int AguardarEmReserva()
    {
        bool primeira;
        using (var mutex = new System.Threading.Mutex(true, @"Local\CLOCK.Despertador.Reserva", out primeira))
        {
            if (!primeira)
                return 0;
            try
            {
                while (true)
                {
                    Agendamento agendamento = Agendamento.Ler(Agendamento.NomeTarefa);
                    if (agendamento == null)
                        return 0;
                    if (!agendamento.Ativo)
                        return 0;
                    SetThreadExecutionState(agendamento.Opcoes.ManterAcordado
                        ? Continuous | SystemRequired : Continuous);
                    DateTimeOffset ocorrencia = agendamento.Horario;
                    if (agendamento.Opcoes.RepetirDiariamente && ocorrencia.Date < DateTimeOffset.Now.Date)
                        ocorrencia = new DateTimeOffset(DateTime.Today.Add(ocorrencia.LocalDateTime.TimeOfDay));
                    if (DateTimeOffset.Now >= ocorrencia.AddSeconds(8))
                    {
                        if (Agendamento.UltimaExecucao(Agendamento.NomeTarefa) < ocorrencia.LocalDateTime.AddSeconds(-2))
                            using (Process.Start(Application.ExecutablePath, "--alarme " + agendamento.Volume + " " +
                                ocorrencia.ToString(Agendamento.Formato, CultureInfo.InvariantCulture))) { }
                        return 0;
                    }
                    System.Threading.Thread.Sleep(2000);
                }
            }
            finally
            {
                SetThreadExecutionState(Continuous);
            }
        }
    }

    private void BuildWindow()
    {
        form.Text = test ? "CLOCK — Teste do despertador" : "CLOCK — Despertador";
        Visual.Aplicar(form);
        form.ClientSize = new Size(576, 408);
        form.MinimumSize = new Size(448, 392);
        form.MinimizeBox = false;
        form.ControlBox = false;
        form.TopMost = true;
        form.FormClosing += (sender, args) => { args.Cancel = !exiting; };

        var raiz = Visual.Grade(100);
        raiz.AutoSize = false;
        raiz.Dock = DockStyle.Fill;
        raiz.AutoScroll = true;
        raiz.Padding = new Padding(24);
        form.Controls.Add(raiz);
        title.Font = Visual.Fonte(14, true);
        horaAtual.Font = Visual.Fonte(48, true);
        detalhe.ForeColor = Visual.Suave;
        detalhe.UseMnemonic = false;
        detalhe.AutoEllipsis = true;
        foreach (Label item in new [] { title, horaAtual, detalhe })
        {
            item.TextAlign = ContentAlignment.MiddleCenter;
            item.Dock = DockStyle.Fill;
            item.Margin = Padding.Empty;
            item.MinimumSize = new Size(0, item == horaAtual ? 96 : 40);
            Visual.Linha(raiz, item);
        }
        raiz.RowStyles[1] = new RowStyle(SizeType.Percent, 100);
        stop.Dock = DockStyle.Fill;
        stop.MinimumSize = new Size(0, 80);
        stop.Margin = new Padding(0, 16, 0, 16);
        stop.Font = Visual.Fonte(20, true);
        stop.BackColor = stop.FlatAppearance.BorderColor = Visual.Vermelho;
        stop.FlatAppearance.MouseOverBackColor = Color.FromArgb(156, 24, 39);
        stop.FlatAppearance.MouseDownBackColor = Color.FromArgb(134, 18, 30);
        stop.Click += StopAlarm;
        Visual.Linha(raiz, stop);
        var opcoesToque = Visual.Grade(50, 50);
        pause.Dock = snooze.Dock = DockStyle.Fill;
        pause.Margin = new Padding(0, 0, 8, 0);
        snooze.Margin = new Padding(8, 0, 0, 0);
        Visual.Linha(opcoesToque, pause, snooze);
        Visual.Linha(raiz, opcoesToque);
        snooze.Text = "Soneca · " + opcoes.SonecaMinutos + " min";
        pause.Click += (s,e) => {
            sonecaAte = null;
            if (acompanhaTarefa && pausaExterna)
            {
                Agendamento.Pausar(Agendamento.NomeTarefa, false);
                pausaExterna = false;
            }
            DefinirPausa(!pausado);
        };
        snooze.Click += (s,e) => {
            sonecaAte = DateTimeOffset.Now.AddMinutes(opcoes.SonecaMinutos);
            DefinirPausa(true);
        };
        form.ResumeLayout(true);
    }

    private void Run()
    {
        timer.Start();
        controle.Start();
        Application.Run(this);
    }

    private void Ring()
    {
        ringStarted = clock.Elapsed;
        currentSound = -1;
        ringing = true;
        SetPowerRequest(Continuous | SystemRequired | DisplayRequired);
        horaAtual.Text = DateTime.Now.ToString("HH:mm:ss");
        title.Text = test ? "Teste do despertador" : returned ? "Alarme por inatividade" : "Hora de levantar";
        stop.Text = returned ? "Encerrar alarme" : "Parar alarme";
        form.Show();
        PostMessage(form.Handle, 0x0112, new IntPtr(0xF170), new IntPtr(-1));
        form.Activate();
        Log(returned ? "Alarme reativado por inatividade." : "Alarme iniciado.");
        Log("Volume configurado: " + volume + "%.");
        UpdateSound(TimeSpan.Zero);
    }

    private void StopAlarm(object sender, EventArgs args)
    {
        pausado = false;
        pausaExterna = false;
        sonecaAte = null;
        clock.Start();
        player.Stop();
        playing = false;
        ringing = false;
        form.Hide();
        if (returned)
        {
            Log("Segundo toque encerrado pelo botão.");
            Finish();
            return;
        }

        firstStop = clock.Elapsed;
        if (!opcoes.Protecao && !test)
        {
            Log("Alarme encerrado com proteção desativada.");
            Finish();
            return;
        }
        watching = true;
        SetPowerRequest(Continuous | SystemRequired);
        Log("Primeiro toque encerrado pelo botão. Monitorando inatividade.");
    }

    private void Tick(object sender, EventArgs args)
    {
        if (pausado)
            return;
        if (!started)
        {
            if (DateTimeOffset.Now < startAt)
                return;
            started = true;
            Ring();
        }

        if (ringing)
        {
            TimeSpan elapsed = clock.Elapsed - ringStarted;
            UpdateSound(elapsed);
            if (test && (returned || elapsed >= TimeSpan.FromSeconds(3)) &&
                (soundChanges >= 2 || opcoes.Arquivos.Length == 1))
                stop.PerformClick();
            return;
        }

        if (watching)
        {
            TimeSpan sinceStop = clock.Elapsed - firstStop;
            TimeSpan idle = ReadIdle();
            // After resume, count only inactivity that already existed before the deadline.
            TimeSpan overdue = sinceStop > watchDuration ? sinceStop - watchDuration : TimeSpan.Zero;
            if (sinceStop >= idleLimit && idle >= idleLimit + overdue)
            {
                watching = false;
                returned = true;
                Log("Inatividade detectada: " + idle.TotalSeconds.ToString("F1") + " s.");
                Ring();
            }
            else if (sinceStop >= watchDuration)
            {
                Log("Verificação encerrada sem reativação.");
                Finish();
            }
        }
    }

    private static TimeSpan ReadIdle()
    {
        var input = new LastInput { Size = (uint)Marshal.SizeOf(typeof(LastInput)) };
        if (!GetLastInputInfo(ref input))
            throw new InvalidOperationException("Não foi possível consultar a atividade da sessão.");
        return TimeSpan.FromMilliseconds(unchecked((uint)Environment.TickCount - input.Tick));
    }

    private void DefinirPausa(bool valor)
    {
        pausado = valor;
        pause.Text = valor ? "Retomar" : "Pausar";
        if (valor)
        {
            clock.Stop();
            player.Stop();
            playing = false;
            SetPowerRequest(Continuous | SystemRequired);
        }
        else
        {
            clock.Start();
            if (ringing) SetPowerRequest(Continuous | SystemRequired | DisplayRequired);
        }
        Log(valor ? "Alarme pausado." : "Alarme retomado.");
    }

    private void Controle(object sender, EventArgs args)
    {
        horaAtual.Text = DateTime.Now.ToString("HH:mm:ss");
        if (acompanhaTarefa)
        {
            Agendamento atual = Agendamento.Ler(Agendamento.NomeTarefa);
            bool pausaPainel = atual != null && !atual.Ativo;
            if (pausaPainel != pausaExterna)
            {
                pausaExterna = pausaPainel;
                sonecaAte = null;
                DefinirPausa(pausaPainel);
            }
            snooze.Enabled = !pausaExterna;
        }
        if (sonecaAte.HasValue && DateTimeOffset.Now >= sonecaAte.Value)
        {
            sonecaAte = null;
            DefinirPausa(false);
        }
        detalhe.Text = sonecaAte.HasValue ? "Retoma às " + sonecaAte.Value.ToString("HH:mm") :
            pausado ? "Pausado · clique em Retomar para continuar" :
            currentSound >= 0 ? "Volume " + volume + "% · " + Path.GetFileName(opcoes.Arquivos[currentSound]) : "";
    }

    private void UpdateSound(TimeSpan elapsed)
    {
        int sound = (int)(elapsed.Ticks / soundInterval.Ticks % opcoes.Arquivos.Length);
        int seconds = test ? 2 : opcoes.SomSegundos + opcoes.SilencioSegundos;
        bool audible = test ? elapsed.TotalSeconds % seconds < 1.6 :
            elapsed.TotalSeconds % seconds < opcoes.SomSegundos;
        if (sound != currentSound)
        {
            player.Stop();
            playing = false;
            currentSound = sound;
            try
            {
                player.Load(opcoes.Arquivos[sound], volume);
                soundChanges++;
                unavailableSoundLogged = false;
                Log("Som: " + Path.GetFileName(opcoes.Arquivos[sound]));
            }
            catch (Exception error)
            {
                unavailableSoundLogged = true;
                Log("Falha ao carregar o som: " + error.Message);
            }
        }

        if (audible && !playing)
        {
            if (unavailableSoundLogged)
                SystemSounds.Exclamation.Play();
            else
                player.Play(true);
            playing = true;
        }
        else if (!audible && playing)
        {
            player.Stop();
            playing = false;
        }
    }

    private void SetPowerRequest(uint flags)
    {
        if (SetThreadExecutionState(flags) == 0)
            Log("O Windows recusou a solicitação de energia.");
    }

    private void Finish()
    {
        exiting = true;
        timer.Stop();
        controle.Stop();
        form.Close();
        ExitThread();
    }

    private void Log(string message)
    {
        File.AppendAllText(logPath, DateTimeOffset.Now.ToString("o") + " " + message + Environment.NewLine);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Dispose();
            controle.Dispose();
            player.Dispose();
            form.Dispose();
        }
        base.Dispose(disposing);
    }
}

