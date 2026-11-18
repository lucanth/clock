using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Windows.Forms;

internal sealed class Agendamento
{
    public const string NomeTarefa = "CLOCK - Despertador";
    public const string Formato = "yyyy-MM-dd'T'HH:mm:sszzz";
    public const int VolumeMinimo = 1;
    public readonly DateTimeOffset Horario;
    public readonly int Volume;
    public Preferencias Opcoes = new Preferencias();
    public bool Ativo = true;

    public Agendamento(DateTimeOffset horario, int volume)
    {
        Horario = horario;
        Volume = volume;
    }

    private static dynamic Pasta()
    {
        dynamic servico = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
        servico.Connect();
        return servico.GetFolder("\\");
    }

    public static Agendamento Ler(string nome)
    {
        dynamic tarefa;
        try
        {
            tarefa = Pasta().GetTask(nome);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (COMException erro)
        {
            if (erro.ErrorCode == unchecked((int)0x80070002))
                return null;
            throw;
        }
        dynamic definicao = tarefa.Definition;
        string limite = definicao.Triggers.Item(1).StartBoundary;
        string argumentos = definicao.Actions.Item(1).Arguments;
        var horario = DateTimeOffset.Parse(limite, CultureInfo.InvariantCulture);
        int volume = Sons.DefaultVolume;
        if (!string.IsNullOrEmpty(argumentos))
        {
            string[] partes = argumentos.Split(' ');
            int configurado;
            if (((partes.Length == 3 && partes[0] == "--alarme") ||
                (partes.Length == 2 && partes[0] == "--diario")) && VolumeValido(partes[1], out configurado))
                volume = configurado;
        }
        return new Agendamento(horario, volume) {
            Opcoes = Preferencias.Ler((string)definicao.RegistrationInfo.Description),
            Ativo = (bool)tarefa.Enabled
        };
    }

    public static void Pausar(string nome, bool pausado)
    {
        Pasta().GetTask(nome).Enabled = !pausado;
    }

    public static DateTime UltimaExecucao(string nome)
    {
        return (DateTime)Pasta().GetTask(nome).LastRunTime;
    }

    public string Argumentos()
    {
        return "--alarme " + Volume.ToString(CultureInfo.InvariantCulture) + " " +
            Horario.ToString(Formato, CultureInfo.InvariantCulture);
    }

    public static bool VolumeValido(string texto, out int volume)
    {
        return int.TryParse(texto, NumberStyles.None, CultureInfo.InvariantCulture, out volume) &&
            volume >= VolumeMinimo && volume <= Sons.DefaultVolume;
    }

    public void Armar(string nome)
    {
        if (Horario <= DateTimeOffset.Now)
            throw new ArgumentException("Escolha uma data e um horário no futuro.");
        if (Volume < VolumeMinimo || Volume > Sons.DefaultVolume)
            throw new ArgumentException("Escolha um volume entre 1% e 100%.");
        Opcoes.Validar();

        const int criarOuAtualizar = 6;
        const int sessaoInterativa = 3;
        const int gatilhoUnico = 1;
        const int abrirPrograma = 0;

        dynamic servico = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
        servico.Connect();
        dynamic pasta = servico.GetFolder("\\");
        dynamic tarefa = servico.NewTask(0);
        string usuario = WindowsIdentity.GetCurrent().Name;

        tarefa.Principal.UserId = usuario;
        tarefa.Principal.LogonType = sessaoInterativa;
        tarefa.RegistrationInfo.Description = Opcoes.Serializar();
        tarefa.Settings.Enabled = Ativo;
        tarefa.Settings.WakeToRun = true;
        tarefa.Settings.StartWhenAvailable = true;
        tarefa.Settings.DisallowStartIfOnBatteries = false;
        tarefa.Settings.StopIfGoingOnBatteries = false;
        tarefa.Settings.ExecutionTimeLimit = "PT0S";
        tarefa.Settings.MultipleInstances = 0; // A newly armed occurrence can run during an earlier one.
        dynamic gatilho = tarefa.Triggers.Create(Opcoes.RepetirDiariamente ? 2 : gatilhoUnico);
        if (Opcoes.RepetirDiariamente)
            gatilho.DaysInterval = 1;
        gatilho.StartBoundary = Horario.ToString(Formato, CultureInfo.InvariantCulture);
        dynamic acao = tarefa.Actions.Create(abrirPrograma);
        acao.Path = Application.ExecutablePath;
        acao.WorkingDirectory = Path.GetDirectoryName(Application.ExecutablePath);
        acao.Arguments = Opcoes.RepetirDiariamente ? "--diario " + Volume : Argumentos();

        pasta.RegisterTaskDefinition(nome, tarefa, criarOuAtualizar, usuario, null, sessaoInterativa, null);
    }
}
