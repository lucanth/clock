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
        Width = 200, BackColor = Visual.Cartao, ForeColor = Visual.Texto
    };
    private readonly MaskedTextBox hora = new MaskedTextBox("00:00") {
        Width = 200, BackColor = Visual.Cartao, ForeColor = Visual.Texto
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
    private readonly Label resumo = Visual.Rotulo("", false);
    private readonly Label proximo = Visual.Rotulo("", false);
    private readonly Label quando = Visual.Rotulo("", true);
    private readonly Label relogio = Visual.Rotulo("", true);
    private readonly Button pausa = Visual.Botao("Pausar alarme", false);
    private readonly Timer timer = new Timer { Interval = 1000 };
    private readonly Sons previa = new Sons();
    private readonly TabControl abas = new TabControl { Dock = DockStyle.Fill, Padding = new Point(16, 8) };
    private Agendamento salvo;
    private string[] arquivos;

    public Configurador(string nomeTarefa)
    {
        this.nomeTarefa = nomeTarefa;
        Visual.Aplicar(this);
        Text = "CLOCK · Despertador";
        ClientSize = new Size(760, 624);
        MinimumSize = new Size(592, 456);
        var raiz = Visual.Grade(100);
        raiz.AutoSize = false;
        raiz.Dock = DockStyle.Fill;
        raiz.Padding = new Padding(24, 16, 24, 8);
        Controls.Add(raiz);

        var topo = Visual.Grade(100, 0);
        var info = Visual.Grade(100);
        resumo.Font = Visual.Fonte(11, true);
        proximo.Font = Visual.Fonte(30, true);
        proximo.Margin = Padding.Empty;
        resumo.Margin = Padding.Empty;
        Visual.Linha(info, resumo);
        Visual.Linha(info, proximo);
        Visual.Linha(info, quando);
        var acoes = Visual.Grade(100);
        acoes.Anchor = AnchorStyles.Right;
        var salvar = Visual.Botao("Salvar e armar", true);
        salvar.Name = "salvar";
        salvar.Click += Salvar;
        AcceptButton = salvar;
        pausa.Name = "pausar";
        pausa.Click += Pausar;
        foreach (Button b in new [] { salvar, pausa })
        {
            b.MinimumSize = new Size(176, 40);
            b.Margin = new Padding(0, 4, 0, 4);
            b.Dock = DockStyle.Fill;
            Visual.Linha(acoes, b);
        }
        Visual.Linha(topo, info, acoes);
        topo.Margin = new Padding(0, 0, 0, 16);
        Visual.Linha(raiz, topo);
        Visual.Linha(raiz, abas);
        raiz.RowStyles[1] = new RowStyle(SizeType.Percent, 100);
        abas.Margin = Padding.Empty;

        var alarme = Pagina("Horário");
        data.Name = "data";
        hora.Name = "hora";
        data.Culture = hora.Culture = System.Globalization.CultureInfo.InvariantCulture;
        data.Font = hora.Font = Visual.Fonte(15, true);
        data.Width = hora.Width = 160;
        var campos = Visual.Grade(50, 50);
        Visual.Linha(campos, Titulo("Data"), Titulo("Hora"));
        Visual.Linha(campos, data, hora);
        Visual.Linha(campos, Visual.Rotulo("Dia, mês e ano", true), Visual.Rotulo("Formato de 24 horas", true));
        Visual.Linha(campos, Titulo("Volume (%)"), Titulo("Soneca (min)"));
        Visual.Linha(campos, volume, soneca);
        Visual.Linha(alarme, campos);
        Visual.Linha(alarme, Visual.Rotulo("O volume também depende do som do Windows.", true));
        diario.Text = "Repetir todos os dias";
        acordado.Text = "Manter o PC acordado até o alarme";
        diario.Margin = acordado.Margin = new Padding(0, 8, 0, 8);
        Visual.Linha(alarme, diario);
        Visual.Linha(alarme, acordado);
        Visual.Linha(alarme, Visual.Rotulo("A tela pode apagar. O PC precisa estar ligado.", true));

        var audio = Pagina("Sons e intervalos");
        Visual.Linha(audio, Titulo("Ordem dos sons"));
        lista.DisplayMember = "Nome";
        lista.AccessibleName = "Ordem dos sons";
        lista.HorizontalScrollbar = true;
        lista.BorderStyle = BorderStyle.FixedSingle;
        lista.Height = 112;
        lista.Dock = DockStyle.Top;
        lista.Margin = new Padding(0, 0, 0, 8);
        Visual.Linha(audio, lista);
        var botoes = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, Margin = Padding.Empty };
        AdicionarBotao(botoes, "Ouvir", "ouvir", Ouvir);
        AdicionarBotao(botoes, "Parar", "pararPrevia", (s,e) => previa.Stop());
        AdicionarBotao(botoes, "Adicionar WAV", "adicionar", Adicionar);
        AdicionarBotao(botoes, "Remover", "remover", Remover);
        AdicionarBotao(botoes, "Subir", "subir", (s,e) => Mover(-1));
        AdicionarBotao(botoes, "Descer", "descer", (s,e) => Mover(1));
        Visual.Linha(audio, botoes);
        Visual.Linha(audio, Visual.Rotulo("Use WAV PCM de 16 bits. Remover mantém o arquivo no PC.", true));
        lista.DoubleClick += Ouvir;
        lista.SelectedIndexChanged += (s,e) => previa.Stop();
        abas.SelectedIndexChanged += (s,e) => previa.Stop();
        var ciclos = Visual.Grade(100, 0);
        Campo(ciclos, "Trocar de som a cada (min)", troca);
        Campo(ciclos, "Duração do toque (s)", toque);
        Campo(ciclos, "Silêncio entre toques (s)", silencio);
        Visual.Linha(audio, ciclos);

        var seguranca = Pagina("Proteção");
        protecao.Text = "Tocar de novo se eu ficar inativo";
        protecao.Margin = new Padding(0, 8, 0, 16);
        Visual.Linha(seguranca, protecao);
        Visual.Linha(seguranca, Visual.Rotulo("Depois de parar o alarme, o CLOCK observa o uso do teclado e do mouse.", true));
        var tempos = Visual.Grade(100, 0);
        Campo(tempos, "Observar por (min)", verificacao);
        Campo(tempos, "Tocar após quantos minutos sem atividade?", inatividade);
        Visual.Linha(seguranca, tempos);
        Visual.Linha(seguranca, Visual.Rotulo("Ao parar o segundo toque, a proteção termina.", true));
        protecao.CheckedChanged += (s,e) => { verificacao.Enabled = inatividade.Enabled = protecao.Checked; };

        var rodape = Visual.Grade(100, 0);
        rodape.Margin = new Padding(0, 16, 0, 0);
        var testar = Visual.Botao("Testar alarme", false);
        testar.Name = "testar";
        testar.Margin = new Padding(0, 0, 0, 8);
        testar.Click += (s,e) => {
            try {
                previa.Stop();
                var config = Agendamento.Ler(nomeTarefa);
                Process.Start(Application.ExecutablePath, "--test " + (config == null ? 100 : config.Volume));
            } catch (Exception erro) { ExibirErro(erro); }
        };
        var dicas = new ToolTip();
        dicas.SetToolTip(testar, "Teste rápido com as opções salvas ou os padrões iniciais.");
        Disposed += (s,e) => dicas.Dispose();
        Visual.Linha(rodape, relogio, testar);
        Visual.Linha(raiz, rodape);
        Agendamento atual = salvo = Agendamento.Ler(nomeTarefa);
        Preferencias opcoes = atual == null ? new Preferencias() : atual.Opcoes;
        DateTime inicio = atual == null ? DateTime.Today.AddHours(7) : atual.Horario.LocalDateTime;
        if (inicio <= DateTime.Now)
        {
            inicio = DateTime.Today.Add(inicio.TimeOfDay);
            if (inicio <= DateTime.Now) inicio = inicio.AddDays(1);
        }
        data.Name = "data";
        hora.Name = "hora";
        data.Text = inicio.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture);
        hora.Text = inicio.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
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
        volume.AccessibleName = "Volume em porcentagem";
        soneca.AccessibleName = "Soneca em minutos";
        timer.Tick += (s,e) => AtualizarRelogio();
        AtualizarRelogio();
        timer.Start();
        ResumeLayout(true);
        Shown += (s,e) => data.Focus();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape) { Close(); return true; }
        if (keyData == Keys.Enter) { AcceptButton.PerformClick(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void AtualizarRelogio()
    {
        DateTime agora = DateTime.Now;
        relogio.Text = agora.ToString("'Agora  'HH:mm:ss'   ·   'dddd, dd/MM/yyyy", new System.Globalization.CultureInfo("pt-BR"));
        bool pausado = salvo != null && !salvo.Ativo;
        bool repetir = salvo != null && salvo.Opcoes.RepetirDiariamente;
        DateTime inicio = salvo == null ? DateTime.MinValue : salvo.Horario.LocalDateTime;
        if (repetir && inicio <= agora)
        {
            inicio = agora.Date.Add(inicio.TimeOfDay);
            if (inicio <= agora) inicio = inicio.AddDays(1);
        }
        bool armado = !pausado && inicio > agora;
        pausa.Enabled = salvo != null && (armado || pausado);
        pausa.Text = pausado ? "Retomar alarme" : "Pausar alarme";
        resumo.ForeColor = armado ? Visual.Destaque : Visual.Suave;
        resumo.Text = armado ? "Próximo alarme · Armado" : pausado ? "Alarme pausado" : "Nenhum alarme armado";
        proximo.Visible = armado || pausado;
        proximo.Text = proximo.Visible ? inicio.ToString("HH:mm") : "";
        quando.Text = armado ? inicio.ToString("dd/MM/yyyy") + (repetir ? " · Todos os dias" : " · Uma vez") :
            pausado && inicio > agora ? "Horário salvo · " + inicio.ToString("dd/MM/yyyy") :
            salvo == null ? "Escolha um horário e salve para armar." : "O horário passou. Salve uma nova data.";
    }

    private static NumericUpDown Numero(string nome, int min, int max)
    {
        return new NumericUpDown { Name = nome, Minimum = min, Maximum = max, Width = 144,
            Font = Visual.Fonte(12, false), Margin = new Padding(0, 0, 0, 8) };
    }

    private static Label Titulo(string texto)
    {
        var titulo = Visual.Rotulo(texto, false);
        titulo.Font = Visual.Fonte(10, true);
        titulo.Margin = new Padding(0, 8, 0, 8);
        return titulo;
    }

    private TableLayoutPanel Pagina(string titulo)
    {
        var pagina = new TabPage(titulo) { BackColor = Visual.Cartao, ForeColor = Visual.Texto,
            Padding = new Padding(24, 8, 24, 8), AutoScroll = true };
        var tabela = Visual.Grade(100);
        pagina.Controls.Add(tabela);
        abas.TabPages.Add(pagina);
        return tabela;
    }

    private static void Campo(TableLayoutPanel tabela, string texto, Control campo)
    {
        campo.AccessibleName = texto;
        campo.Margin = new Padding(8, 8, 0, 8);
        var rotulo = Visual.Rotulo(texto, false);
        rotulo.Margin = Padding.Empty;
        Visual.Linha(tabela, rotulo, campo);
    }

    private static void AdicionarBotao(Control pai, string texto, string nome, EventHandler acao)
    {
        Button botao = Visual.Botao(texto, false);
        botao.Name = nome;
        botao.TabIndex = pai.Controls.Count;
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
            {
                abas.SelectedIndex = 0;
                data.Focus();
                throw new ArgumentException("Use uma data válida (dd/mm/aaaa) e uma hora entre 00:00 e 23:59.");
            }
            if (inicio <= DateTime.Now)
            {
                abas.SelectedIndex = 0;
                hora.Focus();
                throw new ArgumentException("Escolha uma data e hora futuras. Para amanhã, altere a data.");
            }
            if (arquivos.Length == 0)
            {
                abas.SelectedIndex = 1;
                throw new ArgumentException("Clique em Adicionar WAV e escolha pelo menos um som.");
            }
            if (protecao.Checked && inatividade.Value > verificacao.Value)
            {
                abas.SelectedIndex = 2;
                inatividade.Focus();
                throw new ArgumentException("Reduza a inatividade para até " + verificacao.Value + " min ou aumente o tempo de observação.");
            }
            var config = new Agendamento(new DateTimeOffset(inicio), (int)volume.Value) {
                Opcoes = new Preferencias {
                    TrocaMinutos = (int)troca.Value, SomSegundos = (int)toque.Value,
                    SilencioSegundos = (int)silencio.Value, SonecaMinutos = (int)soneca.Value,
                    Protecao = protecao.Checked, VerificacaoMinutos = (int)verificacao.Value,
                    InatividadeMinutos = (int)Math.Min(inatividade.Value, verificacao.Value), RepetirDiariamente = diario.Checked,
                    ManterAcordado = acordado.Checked, Arquivos = arquivos
                }
            };
            config.Armar(nomeTarefa);
            salvo = config;
            AtualizarRelogio();
            if (nomeTarefa == Agendamento.NomeTarefa)
                Process.Start(Application.ExecutablePath, "--reserva");
        }
        catch (Exception erro) { ExibirErro(erro); }
    }

    private void Pausar(object sender, EventArgs args)
    {
        try
        {
            salvo = Agendamento.Ler(nomeTarefa);
            if (salvo == null) throw new InvalidOperationException("Salve um horário antes de pausar.");
            Agendamento.Pausar(nomeTarefa, salvo.Ativo);
            salvo.Ativo = !salvo.Ativo;
            AtualizarRelogio();
            if (salvo.Ativo && nomeTarefa == Agendamento.NomeTarefa)
                Process.Start(Application.ExecutablePath, "--reserva");
        }
        catch (Exception erro) { ExibirErro(erro); }
    }

    private void ExibirErro(Exception erro)
    {
        string texto = erro.Message;
        if (erro is IOException || erro is UnauthorizedAccessException)
        {
            abas.SelectedIndex = 1;
            texto += "\nConfira se o WAV pode ser lido ou escolha outro arquivo.";
        }
        MessageBox.Show(this, texto, "Confira os dados", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { timer.Dispose(); previa.Dispose(); }
        base.Dispose(disposing);
    }
}

