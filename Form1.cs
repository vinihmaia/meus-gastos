using System.Runtime.InteropServices;
using ControleGastos.Data;
using ControleGastos.Servicos;
using ControleGastos.Telas;

namespace ControleGastos;

public partial class Form1 : Form
{
    private readonly FlowLayoutPanel menu = new()
    {
        Dock = DockStyle.Left, Width = 210, FlowDirection = FlowDirection.TopDown, WrapContents = false,
        BackColor = Ui.Lateral, Padding = new Padding(10, 18, 10, 10)
    };
    private readonly Panel conteudo = new() { Dock = DockStyle.Fill, BackColor = Ui.Fundo };
    private string telaAtual = "Painel";

    // Itens do menu: nome + ícone, na ordem em que aparecem
    private static readonly (string Nome, string Icone)[] ItensMenu =
    {
        ("Painel", Icone.Painel), ("Lançamentos", Icone.Lancamentos), ("Contas", Icone.Contas),
        ("Contas do ano", Icone.Relogio), ("Categorias", Icone.Categorias), ("Rendas", Icone.Rendas),
        ("Metas", Icone.Metas), ("Gráficos", Icone.Graficos), ("Importar extrato", Icone.Importar),
        ("Configurações", Icone.Configuracoes)
    };

    // Cada item tem duas versões do ícone: normal (verde-claro) e ativo (branco)
    private readonly Dictionary<string, (Bitmap Normal, Bitmap Ativo)> icones = new();

    public Form1()
    {
        InitializeComponent();
        Tema.Carregar();   // lê do banco se o tema salvo é claro ou escuro
        Text = "Meus Gastos";
        Font = Ui.CriarFonte(9.75f);   // fonte padrão de tudo que não tiver fonte própria
        Size = new Size(1180, 740);
        MinimumSize = new Size(920, 580);
        StartPosition = FormStartPosition.CenterScreen;

        menu.Controls.Add(new Label
        {
            Text = "Meus Gastos", ForeColor = Color.White, AutoSize = true,
            Font = Ui.CriarFonte(15, negrito: true), Margin = new Padding(10, 0, 0, 22)
        });

        foreach (var (nome, icone) in ItensMenu)
        {
            icones[nome] = (Ui.IconeImagem(icone, 18, Ui.TextoMenu), Ui.IconeImagem(icone, 18, Color.White));
            var b = new Button
            {
                Text = "   " + nome, Tag = nome, Width = 190, Height = 42, FlatStyle = FlatStyle.Flat,
                ForeColor = Ui.TextoMenu, BackColor = Ui.Lateral, Font = Ui.CriarFonte(10), Cursor = Cursors.Hand,
                Image = icones[nome].Normal, ImageAlign = ContentAlignment.MiddleLeft,
                TextAlign = ContentAlignment.MiddleLeft, TextImageRelation = TextImageRelation.ImageBeforeText,
                Padding = new Padding(14, 0, 0, 0), Margin = new Padding(0, 0, 0, 3)
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Ui.LateralHover;   // efeito ao passar o mouse
            b.Paint += PintarFaixa;
            b.Click += (s, e) => Abrir(nome);
            menu.Controls.Add(b);
        }

        // A ordem importa: quem ocupa "o resto do espaço" (Fill) entra primeiro
        Controls.Add(conteudo);
        Controls.Add(menu);

        // A barra de título só existe depois que a janela é criada pelo Windows
        HandleCreated += (s, e) => AplicarBarraTitulo();

        Abrir("Painel");

        // Logo depois que a janela aparece: avisos de contas (se estiverem ligados nas Configurações)
        Shown += (s, e) =>
        {
            if (ConfigRepo.Ler("AvisosAoAbrir", "Sim") == "Sim") Vencimentos.MostrarAvisos(this);
        };
    }

    // Troca a tela da direita
    public void Abrir(string nome)
    {
        telaAtual = nome;
        Ui.Limpar(conteudo);
        Control tela = nome switch
        {
            "Painel" => new TelaPainel(),
            "Lançamentos" => new TelaLancamentos(),
            "Contas" => new TelaContas(),
            "Contas do ano" => new TelaContasAnuais(),
            "Categorias" => new TelaCategorias(),
            "Rendas" => new TelaRendas(),
            "Metas" => new TelaMetas(),
            "Gráficos" => new TelaGraficos(),
            "Importar extrato" => new TelaImportar(),
            "Configurações" => new TelaConfig(),
            _ => EmBreve(nome)
        };
        tela.Dock = DockStyle.Fill;
        conteudo.Controls.Add(tela);

        conteudo.BackColor = Ui.Fundo;
        Tema.Aplicar(conteudo);   // no tema escuro, "traduz" as cores da tela
        AtualizarMenu();
    }

    // Destaca o item ativo: fundo mais claro, texto e ícone brancos, faixa verde
    private void AtualizarMenu()
    {
        foreach (var b in menu.Controls.OfType<Button>())
        {
            string item = (string)b.Tag!;
            bool ativo = item == telaAtual;
            b.BackColor = ativo ? Ui.LateralAtivo : Ui.Lateral;
            b.ForeColor = ativo ? Color.White : Ui.TextoMenu;
            b.FlatAppearance.MouseOverBackColor = ativo ? Ui.LateralAtivo : Ui.LateralHover;
            b.Image = ativo ? icones[item].Ativo : icones[item].Normal;
            b.Invalidate();   // pede para redesenhar (e a faixa aparecer ou sumir)
        }
    }

    // Faixa verde à esquerda do item ativo
    private void PintarFaixa(object? sender, PaintEventArgs e)
    {
        if (sender is not Button b || (string?)b.Tag != telaAtual) return;
        using var pincel = new SolidBrush(Ui.Destaque);
        e.Graphics.FillRectangle(pincel, 0, 9, 4, b.Height - 18);
    }

    // Chamado pela tela de Configurações quando o tema muda
    public void AtualizarTema() => BeginInvoke(new Action(() =>
    {
        Abrir(telaAtual);
        AplicarBarraTitulo();
    }));

    // ===================== Barra de título escura =====================
    // O C# chama uma função do próprio Windows (isso se chama P/Invoke)
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr janela, int atributo, ref int valor, int tamanho);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr janela, IntPtr depoisDe, int x, int y, int largura, int altura, uint opcoes);

    private void AplicarBarraTitulo()
    {
        if (!IsHandleCreated) return;
        int escura = Tema.Escuro ? 1 : 0;
        // 20 = "modo escuro" da barra (Windows 10 versão 20H1 em diante e Windows 11); 19 nas versões mais antigas
        if (DwmSetWindowAttribute(Handle, 20, ref escura, sizeof(int)) != 0)
            DwmSetWindowAttribute(Handle, 19, ref escura, sizeof(int));

        // Pede ao Windows para redesenhar a moldura da janela na hora
        const uint SemTamanho = 0x1, SemMover = 0x2, SemOrdem = 0x4, MolduraMudou = 0x20;
        SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, SemTamanho | SemMover | SemOrdem | MolduraMudou);
    }

    private static Control EmBreve(string nome)
    {
        var p = new Panel { BackColor = Ui.Fundo, Padding = new Padding(28) };
        var aviso = Ui.Texto($"{nome}: tela não encontrada.", 12, cor: Ui.TextoSuave);
        aviso.Dock = DockStyle.Top;
        p.Controls.Add(aviso);
        return p;
    }
}