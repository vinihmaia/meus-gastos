using System.Drawing.Text;
using System.Globalization;
using ControleGastos.Models;

namespace ControleGastos.Telas;

// Códigos dos ícones da fonte de ícones do Windows (Segoe Fluent Icons / Segoe MDL2 Assets).
// Se algum aparecer como quadradinho, é só trocar o código aqui.
public static class Icone
{
    public const string Painel = "\uE80F";        // casa
    public const string Lancamentos = "\uE7BF";   // carrinho
    public const string Contas = "\uE787";        // calendário
    public const string Categorias = "\uE8EC";    // etiqueta
    public const string Rendas = "\uE898";        // seta para cima (dinheiro entrando)
    public const string Metas = "\uE7C1";         // bandeira
    public const string Graficos = "\uE9D2";      // gráfico
    public const string Importar = "\uE896";      // download
    public const string Configuracoes = "\uE713"; // engrenagem
    public const string Adicionar = "\uE710";     // +
    public const string Salario = "\uE825";       // banco
    public const string Fatura = "\uE8C7";        // cartão
    public const string Sobra = "\uE73E";         // check
    public const string Relogio = "\uE823";       // relógio
}

// Cores, fontes e "peças" de tela reutilizáveis por todas as telas
public static class Ui
{
    public static readonly CultureInfo BR = new("pt-BR");
    public static string Dinheiro(decimal v) => v.ToString("C", BR);

    // ----- Paleta "Floresta": menu e cor de destaque -----
    public static readonly Color Lateral = Color.FromArgb(18, 58, 46);
    public static readonly Color LateralHover = Color.FromArgb(24, 70, 56);
    public static readonly Color LateralAtivo = Color.FromArgb(30, 82, 67);
    public static readonly Color TextoMenu = Color.FromArgb(184, 227, 210);
    public static readonly Color Destaque = Color.FromArgb(47, 163, 122);
    public static readonly Color DestaqueEscuro = Color.FromArgb(36, 132, 98);   // botão principal com o mouse em cima

    // ----- Cores gerais -----
    public static readonly Color Fundo = Color.FromArgb(246, 246, 244);
    public static readonly Color TextoNormal = Color.FromArgb(32, 32, 32);
    public static readonly Color TextoSuave = Color.FromArgb(112, 112, 112);
    public static readonly Color Verde = Color.FromArgb(15, 110, 86);
    public static readonly Color Vermelho = Color.FromArgb(200, 50, 50);
    public static readonly Color TrilhoBarra = Color.FromArgb(228, 228, 225);

    public static Color Cor(string hex) => ColorTranslator.FromHtml(hex);

    // ----- Fontes: usa a mais moderna que estiver instalada no PC -----
    private static readonly HashSet<string> Instaladas = ListarFontes();
    public static readonly string NomeFonte = Primeira("Segoe UI Variable Text", "Segoe UI");          // Windows 11 / 10
    public static readonly string FonteIcones = Primeira("Segoe Fluent Icons", "Segoe MDL2 Assets");   // Windows 11 / 10

    private static HashSet<string> ListarFontes()
    {
        using var colecao = new InstalledFontCollection();
        return colecao.Families.Select(f => f.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static string Primeira(params string[] nomes) => nomes.FirstOrDefault(Instaladas.Contains) ?? nomes[^1];

    public static Font CriarFonte(float tamanho, bool negrito = false) =>
        new(NomeFonte, tamanho, negrito ? FontStyle.Bold : FontStyle.Regular);

    // ----- Textos -----
    public static Label Texto(string texto, float tamanho = 10, bool negrito = false, Color? cor = null) => new()
    {
        Text = texto,
        AutoSize = true,
        Font = CriarFonte(tamanho, negrito),
        ForeColor = cor ?? TextoNormal,
        Margin = new Padding(0, 2, 0, 2)
    };

    public static Label Titulo(string texto) => Texto(texto, 18, negrito: true);

    public static Label Secao(string texto)
    {
        var l = Texto(texto, 12, negrito: true);
        l.Margin = new Padding(0, 18, 0, 4);
        return l;
    }

    // Apaga (e libera da memória) tudo que está dentro de um controle
    public static void Limpar(Control pai)
    {
        while (pai.Controls.Count > 0) pai.Controls[0].Dispose();
    }

    // ----- Ícones -----
    // Ícone como texto (uma "letra" da fonte de ícones)
    public static Label IconeTexto(string icone, float tamanho, Color cor) => new()
    {
        Text = icone, AutoSize = true, Font = new Font(FonteIcones, tamanho), ForeColor = cor, Margin = new Padding(0, 3, 6, 0)
    };

    // Ícone desenhado numa imagem (para usar dentro de botões)
    public static Bitmap IconeImagem(string icone, int tamanho, Color cor)
    {
        var imagem = new Bitmap(tamanho, tamanho);
        using var g = Graphics.FromImage(imagem);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;   // bordas suaves
        using var fonte = new Font(FonteIcones, tamanho * 0.75f, GraphicsUnit.Pixel);
        using var pincel = new SolidBrush(cor);
        using var formato = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(icone, fonte, pincel, new RectangleF(0, 0, tamanho, tamanho), formato);
        return imagem;
    }

    // Botão verde de ação principal (ex.: "+ Novo lançamento")
    public static Button BotaoPrincipal(string texto, string? icone = null)
    {
        var b = new Button
        {
            Text = icone is null ? texto : "  " + texto, Tag = "principal", AutoSize = true,
            FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, BackColor = Destaque, ForeColor = Color.White,
            Font = CriarFonte(10, negrito: true), Padding = new Padding(10, 5, 12, 5)
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = DestaqueEscuro;
        if (icone != null)
        {
            b.Image = IconeImagem(icone, 16, Color.White);
            b.TextImageRelation = TextImageRelation.ImageBeforeText;
        }
        return b;
    }

    // ----- Cartões -----
    // Cartão branco: (ícone) + título pequeno em cima, valor grande embaixo
    public static Control Cartao(string titulo, string valor, Color? corValor = null, Control? extra = null, string? icone = null)
    {
        var c = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false,
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.White, Padding = new Padding(14, 10, 14, 10),
            Margin = new Padding(0, 0, 12, 12), MinimumSize = new Size(210, 0)
        };
        var cabecalho = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
        if (icone != null) cabecalho.Controls.Add(IconeTexto(icone, 11, Destaque));
        cabecalho.Controls.Add(Texto(titulo, 9, cor: TextoSuave));
        c.Controls.Add(cabecalho);
        c.Controls.Add(Texto(valor, 16, negrito: true, cor: corValor));
        if (extra != null) c.Controls.Add(extra);
        return c;
    }

    // "Alimentação — R$ 503,20 de R$ 900,00" + barra colorida
    public static Control BarraCategoria(Categoria cat, decimal usado)
    {
        bool estourou = cat.Limite > 0 && usado > cat.Limite;
        string valores = cat.Limite > 0 ? $"{Dinheiro(usado)} de {Dinheiro(cat.Limite)}" : Dinheiro(usado);
        if (estourou) valores += "  (acima do limite!)";

        var bloco = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false,
            AutoSize = true, Margin = new Padding(0, 6, 0, 4)
        };
        bloco.Controls.Add(Texto($"{cat.Nome} — {valores}", 10, cor: estourou ? Vermelho : null));

        if (cat.Limite > 0)
        {
            const int largura = 420;
            var trilho = new Panel { Size = new Size(largura, 8), BackColor = TrilhoBarra, Margin = new Padding(0, 2, 0, 0) };
            int preenchido = (int)(largura * Math.Min(1m, usado / cat.Limite));
            trilho.Controls.Add(new Panel { Size = new Size(preenchido, 8), BackColor = estourou ? Vermelho : Cor(cat.Cor) });
            bloco.Controls.Add(trilho);
        }
        return bloco;
    }

    // Janelinha que pede um valor em reais. Devolve null se a pessoa cancelar.
    public static decimal? PedirValor(string titulo, decimal atual)
    {
        using var janela = new Form
        {
            Text = titulo, FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false,
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(12)
        };
        var numero = new NumericUpDown { DecimalPlaces = 2, Maximum = 10_000_000, ThousandsSeparator = true, Width = 160 };
        numero.Value = Math.Min(atual, numero.Maximum);
        var salvar = new Button { Text = "Salvar", DialogResult = DialogResult.OK, AutoSize = true };
        var cancelar = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, AutoSize = true };
        var linha = new FlowLayoutPanel { AutoSize = true, Location = new Point(12, 12) };
        linha.Controls.AddRange(new Control[] { numero, salvar, cancelar });
        janela.Controls.Add(linha);
        janela.AcceptButton = salvar;
        janela.CancelButton = cancelar;
        return janela.ShowDialog() == DialogResult.OK ? numero.Value : null;
    }
}