using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace ControleGastos.Telas;

// Gráfico de rosca (pizza com furo no meio), desenhado "à mão"
public class GraficoPizza : Control
{
    // Etiqueta para o WinForms: esta lista é preenchida pelo código, o designer visual não deve gravá-la
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<(string Nome, decimal Valor, Color Cor)> Fatias { get; set; } = new();

    public GraficoPizza()
    {
        DoubleBuffered = true;   // desenha numa "folha" escondida e mostra pronta: sem piscar
        ResizeRedraw = true;     // redesenha quando muda de tamanho
        BackColor = Color.White;
        ForeColor = Ui.TextoNormal;
        Font = new Font("Segoe UI", 9);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;   // bordas suaves
        using var pincelTexto = new SolidBrush(ForeColor);

        decimal total = Fatias.Sum(f => f.Valor);
        if (total <= 0)
        {
            g.DrawString("Sem gastos neste mês.", Font, pincelTexto, 10, 10);
            return;
        }

        // Rosca à esquerda
        int lado = Math.Max(10, Math.Min(Height - 20, Width / 2 - 20));
        var area = new Rectangle(10, (Height - lado) / 2, lado, lado);
        float inicio = -90;   // começa no "meio-dia" e gira no sentido horário
        foreach (var f in Fatias)
        {
            float angulo = (float)(f.Valor / total * 360);   // fatia = parte do total × 360 graus
            using var pincel = new SolidBrush(f.Cor);
            g.FillPie(pincel, area, inicio, angulo);
            inicio += angulo;
        }

        // Furo no meio (pintado com a cor de fundo) + total no centro
        int furo = lado / 2;
        var centro = new Rectangle(area.X + (lado - furo) / 2, area.Y + (lado - furo) / 2, furo, furo);
        using (var pincelFundo = new SolidBrush(BackColor)) g.FillEllipse(pincelFundo, centro);
        using var formato = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        using var fonteTotal = new Font("Segoe UI", 10, FontStyle.Bold);
        g.DrawString(Ui.Dinheiro(total), fonteTotal, pincelTexto, centro, formato);

        // Legenda à direita: quadradinho colorido + nome + porcentagem
        int x = area.Right + 16, y = area.Y;
        foreach (var f in Fatias)
        {
            using var pincel = new SolidBrush(f.Cor);
            g.FillRectangle(pincel, x, y + 3, 10, 10);
            g.DrawString($"{f.Nome}  {(f.Valor / total).ToString("P0", Ui.BR)}", Font, pincelTexto, x + 16, y);
            y += 20;
        }
    }
}

// Gráfico de barras verticais, uma barra por mês
public class GraficoBarras : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<(string Rotulo, decimal Valor, bool Destaque)> Barras { get; } = new();

    public GraficoBarras()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.White;
        ForeColor = Ui.TextoNormal;
        Font = new Font("Segoe UI", 9);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Barras.Count == 0) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pincelTexto = new SolidBrush(ForeColor);
        using var formato = new StringFormat { Alignment = StringAlignment.Center };

        decimal maximo = Math.Max(1, Barras.Max(b => b.Valor));   // a maior barra ocupa a altura toda
        int topo = 24, linhaBase = Height - 28;   // espaço para o valor em cima e o mês embaixo
        int alturaUtil = linhaBase - topo;
        float faixa = (Width - 20f) / Barras.Count;   // espaço de cada mês
        float larguraBarra = faixa * 0.6f;

        for (int i = 0; i < Barras.Count; i++)
        {
            var b = Barras[i];
            float altura = (float)(b.Valor / maximo) * alturaUtil;   // regra de três
            float x = 10 + i * faixa + (faixa - larguraBarra) / 2;
            using var pincel = new SolidBrush(b.Destaque ? Color.FromArgb(216, 90, 48) : Color.FromArgb(240, 153, 123));
            g.FillRectangle(pincel, x, linhaBase - altura, larguraBarra, altura);

            float meio = x + larguraBarra / 2;
            g.DrawString(ValorCurto(b.Valor), Font, pincelTexto, new RectangleF(meio - 50, linhaBase - altura - 18, 100, 16), formato);
            g.DrawString(b.Rotulo, Font, pincelTexto, new RectangleF(meio - 50, linhaBase + 6, 100, 16), formato);
        }

        using var caneta = new Pen(Color.FromArgb(120, ForeColor), 1);
        g.DrawLine(caneta, 10, linhaBase, Width - 10, linhaBase);
    }

    // "R$ 1,2 mil" em vez de "R$ 1.234,56", para caber em cima da barra
    private static string ValorCurto(decimal v) =>
        v >= 1000 ? $"R$ {(v / 1000).ToString("0.#", Ui.BR)} mil" : v.ToString("C0", Ui.BR);
}