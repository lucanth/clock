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
    private readonly Button stop = new Button();
    private readonly bool test;
    private readonly DateTimeOffset startAt;
    private readonly int volume;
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

    private Despertador(bool test, DateTimeOffset startAt, int volume)
    {
        this.test = test;
        this.startAt = startAt;
        this.volume = volume;
        soundInterval = test ? TimeSpan.FromSeconds(2) : TimeSpan.FromMinutes(5);
        idleLimit = test ? TimeSpan.FromSeconds(3) : TimeSpan.FromMinutes(15);
        watchDuration = test ? TimeSpan.FromSeconds(9) : TimeSpan.FromMinutes(30);
        logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, test ? "teste.log" : "despertador.log");
        BuildWindow();
        timer.Tick += Tick;
    }

    [STAThread]
    private static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        try
        {
            if (args.Length == 1 && args[0] == "--configurar")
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

            using (var alarm = new Despertador(test, startAt, volume))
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
            SetThreadExecutionState(Continuous | SystemRequired);
            try
            {
                while (true)
                {
                    Agendamento agendamento = Agendamento.Ler(Agendamento.NomeTarefa);
                    if (agendamento == null)
                        return 0;
                    if (DateTimeOffset.Now >= agendamento.Horario.AddSeconds(8))
                    {
                        using (Process.Start(Application.ExecutablePath, agendamento.Argumentos())) { }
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
        form.StartPosition = FormStartPosition.CenterScreen;
        form.ClientSize = new Size(560, 300);
        form.FormBorderStyle = FormBorderStyle.FixedDialog;
        form.MaximizeBox = false;
        form.MinimizeBox = false;
        form.ControlBox = false;
        form.TopMost = true;
        form.BackColor = Color.FromArgb(21, 24, 32);
        form.ForeColor = Color.White;
        form.AutoScaleMode = AutoScaleMode.Dpi;
        form.FormClosing += (sender, args) => { args.Cancel = !exiting && ringing; };

        title.Location = new Point(20, 28);
        title.Size = new Size(520, 90);
        title.TextAlign = ContentAlignment.MiddleCenter;
        title.Font = new Font("Segoe UI", 24, FontStyle.Bold);
        form.Controls.Add(title);

        stop.Text = "PARAR ALARME";
        stop.Location = new Point(40, 140);
        stop.Size = new Size(480, 115);
        stop.Font = new Font("Segoe UI", 24, FontStyle.Bold);
        stop.FlatStyle = FlatStyle.Flat;
        stop.FlatAppearance.BorderSize = 0;
        stop.FlatAppearance.MouseOverBackColor = Color.FromArgb(170, 25, 38);
        stop.FlatAppearance.MouseDownBackColor = Color.FromArgb(143, 20, 32);
        stop.BackColor = Color.FromArgb(195, 28, 45);
        stop.ForeColor = Color.White;
        stop.Cursor = Cursors.Hand;
        stop.Click += StopAlarm;
        form.Controls.Add(stop);
    }

    private void Run()
    {
        timer.Start();
        Application.Run(this);
    }

    private void Ring()
    {
        ringStarted = clock.Elapsed;
        currentSound = -1;
        ringing = true;
        SetPowerRequest(Continuous | SystemRequired | DisplayRequired);
        title.Text = test ? "Teste do despertador" : returned ? "Hora de levantar" : "Bom dia!";
        form.Show();
        PostMessage(form.Handle, 0x0112, new IntPtr(0xF170), new IntPtr(-1));
        form.Activate();
        Log(returned ? "Alarme reativado por inatividade." : "Alarme iniciado.");
        Log("Volume configurado: " + volume + "%.");
        UpdateSound(TimeSpan.Zero);
    }

    private void StopAlarm(object sender, EventArgs args)
    {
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
        watching = true;
        SetPowerRequest(Continuous | SystemRequired);
        Log("Primeiro toque encerrado pelo botão. Monitorando inatividade.");
    }

    private void Tick(object sender, EventArgs args)
    {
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
            if (test && (returned || elapsed >= TimeSpan.FromSeconds(3)) && soundChanges >= 2)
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

    private void UpdateSound(TimeSpan elapsed)
    {
        int sound = (int)(elapsed.Ticks / soundInterval.Ticks % Sons.Count);
        int seconds = test ? 2 : 15;
        bool audible = elapsed.TotalSeconds % seconds < seconds * 0.8;
        if (sound != currentSound)
        {
            player.Stop();
            playing = false;
            currentSound = sound;
            try
            {
                player.Load(sound, volume);
                soundChanges++;
                unavailableSoundLogged = false;
                Log("Som: " + Sons.Name(sound));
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
            player.Dispose();
            form.Dispose();
        }
        base.Dispose(disposing);
    }
}
