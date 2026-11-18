using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

internal sealed class Configurador : Form
{
    private readonly string nomeTarefa;
    private readonly MaskedTextBox data = new MaskedTextBox("00/00/0000") {
        Width = 200, BackColor = Visual.Fundo, ForeColor = Visual.Texto
    };
    private readonly MaskedTextBox hora = new MaskedTextBox("00:00") {
        Width = 200, BackColor = Visual.Fundo, ForeColor = Visual.Texto
    };
    private readonly NumericUpDown volume = Numero("volume", 1, 100);
    private readonly NumericUpDown troca = Numero("troca", 1, 120);
    private readonly NumericUpDown toque = Numero("toque", 1, 600);
    private readonly NumericUpDown silencio = Numero("silencio", 0, 600);
    private readonly NumericUpDown soneca = Numero("soneca", 1, 120);
    private readonly NumericUpDown verificacao = Numero("verificacao", 1, 240);
    private readonly NumericUpDown inatividade = Numero("inatividade", 1, 240);
    private readonly CheckBox diario = new CheckBox { Text = "Repetir todos os dias no mesmo horário", AutoSize = true };
    private readonly CheckBox protecao = new CheckBox { Text = "Reativar o alarme se eu voltar a ficar inativo", AutoSize = true };
    private readonly CheckBox acordado = new CheckBox { Text = "Manter o PC acordado até o alarme (tela pode apagar)", AutoSize = true };
    private readonly ListBox lista = new ListBox { Name = "sons", IntegralHeight = false, Dock = DockStyle.Fill, BorderStyle = BorderStyle.None };
    private readonly Label estado = new Label { Dock = DockStyle.Fill, AutoEllipsis = true };
    private readonly Label relogio = new Label { AutoSize = true, Font = new Font("Segoe UI", 36, FontStyle.Bold) };
    private readonly Label dia = new Label { AutoSize = true, ForeColor = Visual.Suave };
    private readonly Button pausa = Visual.Botao("Pausar alarme", false);
    private readonly Timer timer = new Timer { Interval = 1000 };
    private readonly Sons previa = new Sons();
    private bool pausado;
    private string[] arquivos;

    public Configurador(string nomeTarefa)
    {
        this.nomeTarefa = nomeTarefa;
        Visual.Aplicar(this);
        Text = "CLOCK · Despertador";
        ClientSize = new Size(820, 690);
        MinimumSize = new Size(740, 650);
        var raiz = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(28), RowCount = 4, ColumnCount = 1 };
        raiz.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        raiz.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        Controls.Add(raiz);
        var cabecalho = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown };
        cabecalho.Controls.Add(relogio);
        cabecalho.Controls.Add(dia);
        raiz.Controls.Add(cabecalho, 0, 0);

        var abas = new TabControl { Dock = DockStyle.Fill, Padding = new Point(18, 10) };
        raiz.Controls.Add(abas, 0, 1);
        TableLayoutPanel alarme = Pagina(abas, "Horário");
        Linha(alarme, "Data (dd/mm/aaaa)", data);
        Linha(alarme, "Hora de início (24 h)", hora);
        Linha(alarme, "Volume do alarme (%)", volume);
        Linha(alarme, "Soneca (minutos)", soneca);
        Linha(alarme, "", diario);
        Linha(alarme, "", acordado);
        Linha(alarme, "", new Label { Text = "O volume acompanha o volume geral do Windows.\nA tarefa tenta despertar o PC da suspensão.", AutoSize = true, ForeColor = Visual.Suave });

        TableLayoutPanel audio = Pagina(abas, "Sons e intervalos");
        Linha(audio, "Trocar de som a cada (min)", troca);
        Linha(audio, "Tempo tocando (segundos)", toque);
        Linha(audio, "Silêncio entre ciclos (seg)", silencio);
        lista.DisplayMember = "Nome";
        lista.BackColor = Visual.Fundo;
        lista.ForeColor = Visual.Texto;
        lista.Height = 125;
        Linha(audio, "Ordem de reprodução", lista);
        var sonsBotoes = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
        AdicionarBotao(sonsBotoes, "Ouvir", "ouvir", Ouvir, 75);
        AdicionarBotao(sonsBotoes, "Parar", "pararPrevia", (s,e) => previa.Stop(), 75);
        AdicionarBotao(sonsBotoes, "Adicionar WAV", "adicionar", Adicionar, 130);
        AdicionarBotao(sonsBotoes, "Remover", "remover", Remover, 95);
        AdicionarBotao(sonsBotoes, "↑", "subir", (s,e) => Mover(-1), 40);
        AdicionarBotao(sonsBotoes, "↓", "descer", (s,e) => Mover(1), 40);
        Linha(audio, "", sonsBotoes);
        lista.DoubleClick += Ouvir;
        lista.SelectedIndexChanged += (s,e) => previa.Stop();

        TableLayoutPanel seguranca = Pagina(abas, "Proteção");
        Linha(seguranca, "", protecao);
        Linha(seguranca, "Verificar após parar (min)", verificacao);
        Linha(seguranca, "Reativar após inatividade (min)", inatividade);
        Linha(seguranca, "", new Label { AutoSize = true, MaximumSize = new Size(440, 0), ForeColor = Visual.Suave,
            Text = "Após o primeiro clique no botão vermelho, a proteção observa teclado e mouse durante o período escolhido. O segundo clique encerra o toque de proteção." });
        protecao.CheckedChanged += (s,e) => { verificacao.Enabled = inatividade.Enabled = protecao.Checked; };

        var acoes = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 12, 0, 0) };
        Button salvar = Visual.Botao("Salvar e armar", true);
        salvar.Name = "salvar";
        salvar.Click += Salvar;
        acoes.Controls.Add(salvar);
        pausa.Name = "pausar";
        pausa.Click += Pausar;
        acoes.Controls.Add(pausa);
        AdicionarBotao(acoes, "Testar salvo", "testar", (s,e) => {
            previa.Stop();
            Agendamento salvo = Agendamento.Ler(nomeTarefa);
            Process.Start(Application.ExecutablePath, "--test " + (salvo == null ? 100 : salvo.Volume));
        }, 150);
        raiz.Controls.Add(acoes, 0, 2);
        raiz.Controls.Add(estado, 0, 3);

        Agendamento atual = Agendamento.Ler(nomeTarefa);
        Preferencias opcoes = atual == null ? new Preferencias() : atual.Opcoes;
        DateTime inicio = atual == null ? DateTime.Today.AddHours(7) : atual.Horario.LocalDateTime;
        if (inicio <= DateTime.Now)
        {
            inicio = DateTime.Today.Add(inicio.TimeOfDay);
            if (inicio <= DateTime.Now) inicio = inicio.AddDays(1);
        }
        data.Name = "data";
        hora.Name = "hora";
        data.Text = inicio.ToString("dd/MM/yyyy");
        hora.Text = inicio.ToString("HH:mm");
        data.AccessibleName = "Data do alarme em dia mês e ano";
        hora.AccessibleName = "Hora do alarme em 24 horas";
        volume.Value = atual == null ? 100 : atual.Volume;
        troca.Value = opcoes.TrocaMinutos;
        toque.Value = opcoes.SomSegundos;
        silencio.Value = opcoes.SilencioSegundos;
        soneca.Value = opcoes.SonecaMinutos;
        verificacao.Value = opcoes.VerificacaoMinutos;
        inatividade.Value = opcoes.InatividadeMinutos;
        diario.Checked = opcoes.RepetirDiariamente;
        protecao.Checked = opcoes.Protecao;
        verificacao.Enabled = inatividade.Enabled = protecao.Checked;
        acordado.Checked = opcoes.ManterAcordado;
        arquivos = opcoes.Arquivos;
        AtualizarLista(0);
        pausado = atual != null && !atual.Ativo;
        AtualizarPausa();
        estado.Text = atual == null ? "Escolha o horário e salve para armar." :
            pausado ? "Alarme pausado." :
            atual.Horario < DateTimeOffset.Now && !atual.Opcoes.RepetirDiariamente ?
                "O último alarme já passou. Salve o próximo horário para armar." :
                "Horário salvo · " + atual.Horario.LocalDateTime.ToString("dd/MM/yyyy 'às' HH:mm");
        timer.Tick += (s,e) => AtualizarRelogio();
        timer.Start();
        AtualizarRelogio();
    }

    private void AtualizarRelogio()
    {
        relogio.Text = DateTime.Now.ToString("HH:mm:ss");
        dia.Text = DateTime.Now.ToString("dddd, dd/MM/yyyy", new System.Globalization.CultureInfo("pt-BR"));
    }

    private static NumericUpDown Numero(string nome, int min, int max)
    {
        return new NumericUpDown { Name = nome, Minimum = min, Maximum = max, Width = 160 };
    }

    private static TableLayoutPanel Pagina(TabControl abas, string titulo)
    {
        var pagina = new TabPage(titulo) { BackColor = Visual.Cartao, ForeColor = Visual.Texto, Padding = new Padding(20), AutoScroll = true };
        var tabela = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 2 };
        tabela.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 240));
        tabela.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        pagina.Controls.Add(tabela);
        abas.TabPages.Add(pagina);
        return tabela;
    }

    private static void Linha(TableLayoutPanel tabela, string titulo, Control campo)
    {
        int linha = tabela.RowCount++;
        tabela.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var rotulo = new Label { Text = titulo, AutoSize = true, Margin = new Padding(0, 5, 12, 18) };
        campo.Margin = new Padding(0, 0, 0, 16);
        if (campo is ListBox) campo.Dock = DockStyle.Top;
        tabela.Controls.Add(rotulo, 0, linha);
        tabela.Controls.Add(campo, 1, linha);
    }

    private static void AdicionarBotao(Control pai, string texto, string nome, EventHandler acao, int largura)
    {
        Button botao = Visual.Botao(texto, false);
        botao.Name = nome;
        botao.Width = largura;
        botao.Click += acao;
        pai.Controls.Add(botao);
    }

    private sealed class ArquivoSom
    {
        public string Nome { get; set; }
        public string Caminho { get; set; }
    }

    private void AtualizarLista(int selecionado)
    {
        lista.Items.Clear();
        foreach (string caminho in arquivos)
            lista.Items.Add(new ArquivoSom { Nome = Path.GetFileName(caminho), Caminho = caminho });
        if (lista.Items.Count > 0) lista.SelectedIndex = Math.Max(0, Math.Min(selecionado, lista.Items.Count - 1));
    }

    private void Ouvir(object sender, EventArgs args)
    {
        if (lista.SelectedIndex < 0) return;
        try { previa.Load(arquivos[lista.SelectedIndex], (int)volume.Value); previa.Play(false); }
        catch (Exception erro) { ExibirErro(erro); }
    }

    private void Adicionar(object sender, EventArgs args)
    {
        using (var seletor = new OpenFileDialog { Filter = "Áudio WAV PCM 16 bits|*.wav", Multiselect = true })
        {
            if (seletor.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                using (var som = new Sons())
                    foreach (string caminho in seletor.FileNames) som.Load(caminho, 50);
                arquivos = arquivos.Concat(seletor.FileNames).ToArray();
                AtualizarLista(arquivos.Length - 1);
            }
            catch (Exception erro) { ExibirErro(erro); }
        }
    }

    private void Remover(object sender, EventArgs args)
    {
        int index = lista.SelectedIndex;
        if (index < 0) return;
        previa.Stop();
        arquivos = arquivos.Where((caminho, i) => i != index).ToArray();
        AtualizarLista(index);
    }

    private void Mover(int direcao)
    {
        int origem = lista.SelectedIndex, destino = origem + direcao;
        if (origem < 0 || destino < 0 || destino >= arquivos.Length) return;
        string antigo = arquivos[destino];
        arquivos[destino] = arquivos[origem];
        arquivos[origem] = antigo;
        AtualizarLista(destino);
    }

    private void Salvar(object sender, EventArgs args)
    {
        try
        {
            previa.Stop();
            DateTime inicio;
            if (!DateTime.TryParseExact(data.Text + " " + hora.Text, "dd/MM/yyyy HH:mm",
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out inicio))
                throw new ArgumentException("Informe uma data válida em dd/mm/aaaa e a hora em HH:mm.");
            var config = new Agendamento(new DateTimeOffset(inicio), (int)volume.Value) {
                Opcoes = new Preferencias {
                    TrocaMinutos = (int)troca.Value, SomSegundos = (int)toque.Value,
                    SilencioSegundos = (int)silencio.Value, SonecaMinutos = (int)soneca.Value,
                    Protecao = protecao.Checked, VerificacaoMinutos = (int)verificacao.Value,
                    InatividadeMinutos = (int)inatividade.Value, RepetirDiariamente = diario.Checked,
                    ManterAcordado = acordado.Checked, Arquivos = arquivos
                }
            };
            config.Armar(nomeTarefa);
            pausado = false;
            AtualizarPausa();
            if (nomeTarefa == Agendamento.NomeTarefa)
                Process.Start(Application.ExecutablePath, "--reserva");
            estado.ForeColor = Visual.Destaque;
            estado.Text = "Armado · " + inicio.ToString("dd/MM/yyyy 'às' HH:mm") + " · volume " + volume.Value + "%";
        }
        catch (Exception erro) { ExibirErro(erro); }
    }

    private void Pausar(object sender, EventArgs args)
    {
        try
        {
            if (Agendamento.Ler(nomeTarefa) == null)
                throw new InvalidOperationException("Salve um horário antes de pausar.");
            Agendamento.Pausar(nomeTarefa, !pausado);
            pausado = !pausado;
            AtualizarPausa();
            estado.Text = pausado ? "Alarme pausado. Clique em Retomar alarme para ativar." : "Alarme retomado.";
            if (!pausado && nomeTarefa == Agendamento.NomeTarefa)
                Process.Start(Application.ExecutablePath, "--reserva");
        }
        catch (Exception erro) { ExibirErro(erro); }
    }

    private void AtualizarPausa() { pausa.Text = pausado ? "Retomar alarme" : "Pausar alarme"; }
    private void ExibirErro(Exception erro) { estado.ForeColor = Color.Salmon; estado.Text = erro.Message; }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { timer.Dispose(); previa.Dispose(); }
        base.Dispose(disposing);
    }
}
