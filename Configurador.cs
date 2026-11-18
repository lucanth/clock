using System;
using System.Drawing;
using System.Windows.Forms;

internal sealed class Configurador : Form
{
    private readonly string nomeTarefa;
    private readonly DateTimePicker data = new DateTimePicker();
    private readonly DateTimePicker hora = new DateTimePicker();
    private readonly TrackBar volume = new TrackBar();
    private readonly Label valor = new Label();
    private readonly ListBox lista = new ListBox();
    private readonly Label estado = new Label();
    private readonly Sons previa = new Sons();

    public Configurador(string nomeTarefa)
    {
        this.nomeTarefa = nomeTarefa;
        Text = "Configurar despertador";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(500, 532);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = Color.FromArgb(245, 247, 251);
        ForeColor = Color.FromArgb(24, 35, 56);

        Label titulo = Rotulo("Configurar despertador", 24, 15, 450);
        titulo.Height = 34;
        titulo.Font = new Font("Segoe UI", 17, FontStyle.Bold);
        Rotulo("Data do alarme", 24, 59, 215);
        Rotulo("Hora de início", 246, 59, 220);
        data.Name = "data";
        data.AccessibleName = "Data do alarme";
        data.Format = DateTimePickerFormat.Custom;
        data.CustomFormat = "dd/MM/yyyy";
        data.SetBounds(24, 84, 204, 31);
        hora.Name = "hora";
        hora.AccessibleName = "Hora de início";
        hora.Format = DateTimePickerFormat.Custom;
        hora.CustomFormat = "HH:mm";
        hora.ShowUpDown = true;
        hora.SetBounds(246, 84, 230, 31);
        Controls.Add(data);
        Controls.Add(hora);

        Rotulo("Volume do alarme", 24, 132, 350);
        valor.SetBounds(402, 132, 74, 26);
        valor.TextAlign = ContentAlignment.MiddleRight;
        Controls.Add(valor);
        volume.Name = "volume";
        volume.AccessibleName = "Volume do alarme";
        volume.Minimum = Agendamento.VolumeMinimo;
        volume.Maximum = Sons.DefaultVolume;
        volume.TickStyle = TickStyle.None;
        volume.LargeChange = 10;
        volume.SetBounds(18, 161, 464, 32);
        volume.ValueChanged += (sender, args) => AtualizarVolume();
        Controls.Add(volume);
        Rotulo("O ajuste respeita o volume geral do Windows.", 24, 192, 450);

        Rotulo("Sons em ordem de toque · troca a cada 5 minutos", 24, 228, 456);
        lista.Name = "sons";
        lista.AccessibleName = "Sons em ordem de toque";
        lista.IntegralHeight = false;
        lista.SetBounds(24, 257, 452, 176);
        for (int index = 0; index < Sons.Count; index++)
            lista.Items.Add(Sons.Name(index));
        lista.SelectedIndex = 0;
        lista.DoubleClick += Ouvir;
        lista.SelectedIndexChanged += (sender, args) => previa.Stop();
        Controls.Add(lista);

        Botao("Ouvir prévia", "ouvir", 24, 443, 121, Ouvir);
        Botao("Parar prévia", "pararPrevia", 154, 443, 121, (sender, args) => previa.Stop());
        Button salvar = Botao("Salvar e armar", "salvar", 321, 443, 155, Salvar);
        salvar.FlatStyle = FlatStyle.Flat;
        salvar.FlatAppearance.BorderSize = 0;
        salvar.BackColor = Color.FromArgb(30, 74, 148);
        salvar.ForeColor = Color.White;
        salvar.Font = new Font(Font, FontStyle.Bold);
        estado.SetBounds(24, 484, 452, 42);
        estado.AccessibleName = "Estado do alarme";
        Controls.Add(estado);

        Agendamento atual = Agendamento.Ler(nomeTarefa);
        DateTime agora = DateTime.Now;
        DateTime horario = atual == null ? agora.Date.AddHours(7) : atual.Horario.LocalDateTime;
        if (horario <= agora)
        {
            horario = agora.Date.Add(horario.TimeOfDay);
            if (horario <= agora)
                horario = horario.AddDays(1);
        }
        data.Value = horario;
        hora.Value = horario;
        volume.Value = atual == null ? Sons.DefaultVolume : atual.Volume;
        AtualizarVolume();
        estado.Text = atual != null && atual.Horario > DateTimeOffset.Now
            ? "Armado para " + atual.Horario.LocalDateTime.ToString("dd/MM/yyyy 'às' HH:mm") + "."
            : "Escolha o próximo horário e clique em Salvar e armar.";
    }

    private Label Rotulo(string texto, int x, int y, int largura)
    {
        var rotulo = new Label { Text = texto };
        rotulo.SetBounds(x, y, largura, 26);
        Controls.Add(rotulo);
        return rotulo;
    }

    private Button Botao(string texto, string nome, int x, int y, int largura, EventHandler clique)
    {
        var botao = new Button { Text = texto, Name = nome };
        botao.SetBounds(x, y, largura, 35);
        botao.Click += clique;
        Controls.Add(botao);
        return botao;
    }

    private void AtualizarVolume()
    {
        valor.Text = volume.Value + "%";
    }

    private void Ouvir(object sender, EventArgs args)
    {
        if (lista.SelectedIndex < 0)
            return;
        try
        {
            previa.Load(lista.SelectedIndex, volume.Value);
            previa.Play(false);
        }
        catch (Exception erro)
        {
            MessageBox.Show(this, erro.Message, "Falha ao tocar a prévia", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void Salvar(object sender, EventArgs args)
    {
        DateTime horario = data.Value.Date.AddHours(hora.Value.Hour).AddMinutes(hora.Value.Minute);
        try
        {
            previa.Stop();
            var agendamento = new Agendamento(new DateTimeOffset(horario), volume.Value);
            agendamento.Armar(nomeTarefa);
            estado.ForeColor = Color.FromArgb(25, 104, 65);
            estado.Text = "Armado para " + horario.ToString("dd/MM/yyyy 'às' HH:mm") + " · volume " + volume.Value + "%.";
        }
        catch (Exception erro)
        {
            estado.ForeColor = Color.Firebrick;
            estado.Text = erro.Message;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            previa.Stop();
            previa.Dispose();
        }
        base.Dispose(disposing);
    }
}
