using System;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

public sealed class Preferencias
{
    public int TrocaMinutos = 5;
    public int SomSegundos = 12;
    public int SilencioSegundos = 3;
    public int SonecaMinutos = 5;
    public bool Protecao = true;
    public int VerificacaoMinutos = 30;
    public int InatividadeMinutos = 15;
    public bool RepetirDiariamente;
    public bool ManterAcordado = true;
    public string[] Arquivos = Enumerable.Range(0, Sons.Count).Select(i => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Media", Sons.Name(i))).ToArray();

    public void Validar()
    {
        if (TrocaMinutos < 1 || TrocaMinutos > 120 || SomSegundos < 1 || SomSegundos > 600 ||
            SilencioSegundos < 0 || SilencioSegundos > 600 || SonecaMinutos < 1 || SonecaMinutos > 120 ||
            VerificacaoMinutos < 1 || VerificacaoMinutos > 240 || InatividadeMinutos < 1 ||
            InatividadeMinutos > VerificacaoMinutos)
            throw new ArgumentException("Confira os intervalos. A inatividade deve caber no período de verificação.");
        if (Arquivos == null || Arquivos.Length == 0)
            throw new ArgumentException("Adicione pelo menos um som.");
        using (var som = new Sons())
            foreach (string arquivo in Arquivos)
                som.Load(arquivo, 50);
    }

    public string Serializar()
    {
        using (var writer = new StringWriter())
        {
            new XmlSerializer(typeof(Preferencias)).Serialize(writer, this);
            return writer.ToString();
        }
    }

    public static Preferencias Ler(string texto)
    {
        if (string.IsNullOrEmpty(texto) || !texto.TrimStart().StartsWith("<?xml"))
            return new Preferencias();
        using (var reader = new StringReader(texto))
            return (Preferencias)new XmlSerializer(typeof(Preferencias)).Deserialize(reader);
    }
}
