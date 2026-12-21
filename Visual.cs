using System.Drawing;
using System.Windows.Forms;

internal static class Visual
{
    public static readonly Color Fundo = Color.FromArgb(242, 246, 247);
    public static readonly Color Cartao = Color.White;
    public static readonly Color Texto = Color.FromArgb(21, 39, 48);
    public static readonly Color Suave = Color.FromArgb(70, 91, 102);
    public static readonly Color Destaque = Color.FromArgb(0, 107, 101);
    public static readonly Color Vermelho = Color.FromArgb(178, 32, 48);

    public static Font Fonte(float tamanho, bool forte)
    {
        return new Font("Segoe UI", tamanho, forte ? FontStyle.Bold : FontStyle.Regular);
    }

    public static void Aplicar(Form form)
    {
        form.SuspendLayout();
        form.AutoScaleDimensions = new SizeF(96, 96);
        form.AutoScaleMode = AutoScaleMode.Dpi;
        form.BackColor = Fundo;
        form.ForeColor = Texto;
        form.Font = Fonte(10, false);
        form.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        form.StartPosition = FormStartPosition.CenterScreen;
        form.FormBorderStyle = FormBorderStyle.Sizable;
    }

    public static TableLayoutPanel Grade(params int[] pesos)
    {
        var grade = new TableLayoutPanel { ColumnCount = pesos.Length, Dock = DockStyle.Top,
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty };
        foreach (int peso in pesos)
            grade.ColumnStyles.Add(peso == 0 ? new ColumnStyle(SizeType.AutoSize) :
                new ColumnStyle(SizeType.Percent, peso));
        return grade;
    }

    public static void Linha(TableLayoutPanel grade, params Control[] itens)
    {
        int linha = grade.RowCount++;
        grade.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        for (int i = 0; i < itens.Length; i++)
        {
            itens[i].TabIndex = grade.Controls.Count;
            grade.Controls.Add(itens[i], i, linha);
        }
    }

    public static Label Rotulo(string texto, bool suave)
    {
        return new Label { AutoSize = true, Text = texto, UseMnemonic = false,
            ForeColor = suave ? Suave : Texto, Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 0, 0, 8) };
    }

    public static Button Botao(string texto, bool principal)
    {
        var b = new Button {
            Text = texto, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(0, 40), Padding = new Padding(12, 4, 12, 4),
            FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
            BackColor = principal ? Destaque : Cartao,
            ForeColor = principal ? Color.White : Texto,
            Font = Fonte(10, principal), Margin = new Padding(0, 0, 8, 8),
            FlatAppearance = { BorderSize = 1, BorderColor = principal ? Destaque : Color.FromArgb(115, 135, 145),
                MouseOverBackColor = principal ? Color.FromArgb(0, 90, 85) : Color.FromArgb(228, 239, 240),
                MouseDownBackColor = principal ? Color.FromArgb(0, 72, 68) : Color.FromArgb(210, 226, 228) }
        };
        b.Paint += (s,e) => {
            if (!b.Focused) return;
            using (var pen = new Pen(b.ForeColor, 2))
                e.Graphics.DrawRectangle(pen, 4, 4, b.Width - 9, b.Height - 9);
        };
        return b;
    }
}
