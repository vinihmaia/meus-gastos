using ControleGastos.Data;

namespace ControleGastos.Telas;

// O tema escuro funciona como um "tradutor de cores": as telas são montadas
// com as cores do tema claro e, se o escuro estiver ligado, cada cor clara
// é trocada pela equivalente escura.
public static class Tema
{
    public static bool Escuro { get; private set; }

    public static void Carregar() => Escuro = ConfigRepo.Ler("Tema", "Claro") == "Escuro";

    public static void Definir(bool escuro)
    {
        Escuro = escuro;
        ConfigRepo.Salvar("Tema", escuro ? "Escuro" : "Claro");
    }

    // Paleta do tema escuro
    private static readonly Color FundoEscuro = Color.FromArgb(28, 29, 32);
    private static readonly Color CartaoEscuro = Color.FromArgb(42, 44, 48);
    private static readonly Color CampoEscuro = Color.FromArgb(56, 58, 63);
    private static readonly Color BordaEscura = Color.FromArgb(78, 80, 86);
    private static readonly Color TextoClaro = Color.FromArgb(232, 232, 232);
    private static readonly Color LinkClaro = Color.FromArgb(133, 183, 235);

    // Tradução das cores. A chave é o código numérico da cor (ToArgb), porque no C#
    // Color.White e Color.FromArgb(255, 255, 255) NÃO são iguais pelo == (um tem nome, o outro não).
    private static readonly Dictionary<int, Color> Fundos = new()
    {
        [Ui.Fundo.ToArgb()] = FundoEscuro,
        [Color.White.ToArgb()] = CartaoEscuro,
        [Ui.TrilhoBarra.ToArgb()] = BordaEscura,
        [Color.FromArgb(225, 236, 252).ToArgb()] = Color.FromArgb(38, 58, 90),   // o "hoje" do calendário
    };
    private static readonly Dictionary<int, Color> Textos = new()
    {
        [Ui.TextoNormal.ToArgb()] = TextoClaro,
        [Ui.TextoSuave.ToArgb()] = Color.FromArgb(165, 165, 165),
        [Ui.Verde.ToArgb()] = Color.FromArgb(93, 202, 165),
        [Ui.Vermelho.ToArgb()] = Color.FromArgb(240, 128, 128),
        [Color.FromArgb(24, 95, 165).ToArgb()] = LinkClaro,   // número do dia "hoje"
    };

    // Aplica o tema num controle, em tudo dentro dele e em tudo que for adicionado depois
    public static void Aplicar(Control c)
    {
        if (!Escuro) return;
        Pintar(c);
        foreach (Control filho in c.Controls) Aplicar(filho);
        c.ControlAdded -= AoAdicionar;   // evita se inscrever duas vezes
        c.ControlAdded += AoAdicionar;
    }

    private static void AoAdicionar(object? sender, ControlEventArgs e)
    {
        if (e.Control != null) Aplicar(e.Control);
    }

    private static void Pintar(Control c)
    {
        if (Fundos.TryGetValue(c.BackColor.ToArgb(), out var fundo)) c.BackColor = fundo;
        if (Textos.TryGetValue(c.ForeColor.ToArgb(), out var texto)) c.ForeColor = texto;

        switch (c)
        {
            case DataGridView g:
                g.BackgroundColor = CartaoEscuro;
                g.GridColor = BordaEscura;
                g.EnableHeadersVisualStyles = false;   // sem isso o Windows ignora a cor do cabeçalho
                g.ColumnHeadersDefaultCellStyle.BackColor = CampoEscuro;
                g.ColumnHeadersDefaultCellStyle.ForeColor = TextoClaro;
                g.DefaultCellStyle.BackColor = CartaoEscuro;
                g.DefaultCellStyle.ForeColor = TextoClaro;
                g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(52, 86, 130);
                g.DefaultCellStyle.SelectionForeColor = Color.White;
                break;
            case TextBox or NumericUpDown:
                c.BackColor = CampoEscuro;
                c.ForeColor = TextoClaro;
                break;
            case ComboBox cb:
                cb.FlatStyle = FlatStyle.Flat;   // sem isso a lista suspensa ignora a cor de fundo
                cb.BackColor = CampoEscuro;
                cb.ForeColor = TextoClaro;
                break;
            case Button b when b.Tag is null:   // botões com Tag (abas, bolinhas de cor) cuidam das próprias cores
                b.FlatStyle = FlatStyle.Flat;
                b.BackColor = CampoEscuro;
                b.ForeColor = TextoClaro;
                b.FlatAppearance.BorderColor = BordaEscura;
                break;
            case LinkLabel l:
                l.LinkColor = l.ActiveLinkColor = l.VisitedLinkColor = LinkClaro;
                break;
            case CheckBox or RadioButton:
                c.ForeColor = TextoClaro;
                break;
        }
    }
}