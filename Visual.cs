using System.Drawing;
using System.Windows.Forms;

internal static class Visual
{
    public static readonly Color Fundo = Color.FromArgb(16, 22, 34);
    public static readonly Color Cartao = Color.FromArgb(26, 35, 51);
    public static readonly Color Texto = Color.FromArgb(234, 240, 249);
    public static readonly Color Suave = Color.FromArgb(156, 174, 197);
    public static readonly Color Destaque = Color.FromArgb(66, 211, 182);

    public static void Aplicar(Form form)
    {
        form.BackColor = Fundo;
        form.ForeColor = Texto;
        form.Font = new Font("Segoe UI", 10);
        form.AutoScaleMode = AutoScaleMode.Dpi;
        form.StartPosition = FormStartPosition.CenterScreen;
    }

    public static Button Botao(string texto, bool principal)
    {
        return new Button {
            Text = texto, AutoSize = false, Height = 42, Width = 150,
            FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
            BackColor = principal ? Destaque : Cartao,
            ForeColor = principal ? Fundo : Texto,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Margin = new Padding(0, 0, 10, 0),
            FlatAppearance = { BorderSize = 0 }
        };
    }
}
