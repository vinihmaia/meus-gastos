using ControleGastos.Data;
using ControleGastos.Models;

namespace ControleGastos.Telas;

public class TelaCategorias : UserControl
{
    private static readonly string[] Paleta =
        { "#1D9E75", "#378ADD", "#7F77DD", "#D85A30", "#D4537E", "#BA7517", "#639922", "#878787" };

    private readonly TextBox txtNome = new() { Width = 160 };
    private readonly NumericUpDown numLimite = new() { Width = 110, DecimalPlaces = 2, Maximum = 10_000_000, ThousandsSeparator = true };
    private readonly FlowLayoutPanel cores = new() { AutoSize = true, WrapContents = false };
    private readonly Button btnSalvar = new() { Text = "Criar categoria", AutoSize = true };
    private readonly Button btnCancelar = new() { Text = "Cancelar", AutoSize = true, Visible = false };
    private readonly Label lblErro = Ui.Texto("", 9, cor: Ui.Vermelho);
    private readonly DataGridView grade = Campos.Grade();

    private string corEscolhida = Paleta[0];
    private List<Categoria> categorias = new();
    private Dictionary<int, decimal> gastoNoMes = new();
    private Categoria? emEdicao;

    public TelaCategorias()
    {
        BackColor = Ui.Fundo;
        Padding = new Padding(28, 20, 28, 16);

        // Bolinhas de cor: clicar escolhe a cor
        foreach (var hex in Paleta)
        {
            var b = new Button
            {
                Width = 26, Height = 26, FlatStyle = FlatStyle.Flat, BackColor = Ui.Cor(hex),
                Tag = hex, Margin = new Padding(0, 0, 6, 0), Cursor = Cursors.Hand
            };
            b.Click += (s, e) => EscolherCor(hex);
            cores.Controls.Add(b);
        }

        var form = new FlowLayoutPanel
        {
            AutoSize = true, BackColor = Color.White, Padding = new Padding(12, 10, 12, 6),
            Margin = new Padding(0, 12, 0, 8), MaximumSize = new Size(820, 0)
        };
        form.Controls.Add(Campos.ComRotulo("Nome", txtNome));
        form.Controls.Add(Campos.ComRotulo("Limite por mês (0 = sem limite)", numLimite));
        form.Controls.Add(Campos.ComRotulo("Cor", cores));
        btnSalvar.Margin = new Padding(0, 20, 6, 0);
        btnCancelar.Margin = new Padding(0, 20, 6, 0);
        lblErro.Margin = new Padding(0, 24, 0, 0);
        form.Controls.AddRange(new Control[] { btnSalvar, btnCancelar, lblErro });
        btnSalvar.Click += (s, e) => Salvar();
        btnCancelar.Click += (s, e) => LimparFormulario();
        txtNome.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Salvar(); } };

        var topo = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        topo.Controls.AddRange(new Control[] { Ui.Titulo("Categorias"), form });

        var btnEditar = new Button { Text = "Editar selecionada", AutoSize = true };
        var btnExcluir = new Button { Text = "Excluir selecionada", AutoSize = true };
        btnEditar.Click += (s, e) => Editar();
        btnExcluir.Click += (s, e) => Excluir();
        var rodape = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(0, 8, 0, 0) };
        rodape.Controls.AddRange(new Control[] { btnEditar, btnExcluir });

        grade.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Editar(); };
        grade.CellFormatting += Pintar;
        grade.DataBindingComplete += (s, e) =>
        {
            if (grade.Columns["GastoNoMes"] is { } gasto) gasto.HeaderText = "Gasto este mês";
            if (grade.Columns["Cor"] is { } cor) cor.FillWeight = 20;   // coluna estreita
        };

        // A ordem importa: Fill primeiro
        Controls.Add(grade);
        Controls.Add(rodape);
        Controls.Add(topo);

        EscolherCor(Paleta[0]);
        Carregar();
    }

    // Marca a bolinha escolhida com uma borda escura
    private void EscolherCor(string hex)
    {
        corEscolhida = hex;
        foreach (var b in cores.Controls.OfType<Button>())
        {
            b.FlatAppearance.BorderSize = (string?)b.Tag == hex ? 3 : 0;
            b.FlatAppearance.BorderColor = Color.FromArgb(32, 32, 32);
        }
    }

    private void Carregar()
    {
        var hoje = DateTime.Today;
        categorias = CategoriaRepo.Listar();
        gastoNoMes = LancamentoRepo.Listar(hoje.Year, hoje.Month)
            .GroupBy(l => l.CategoriaId)
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Valor));

        grade.DataSource = categorias.Select(c =>
        {
            decimal gasto = gastoNoMes.GetValueOrDefault(c.Id);
            return new
            {
                Cor = "",
                Categoria = c.Nome,
                Limite = c.Limite > 0 ? Ui.Dinheiro(c.Limite) : "sem limite",
                GastoNoMes = Ui.Dinheiro(gasto),
                Uso = c.Limite > 0 ? (gasto / c.Limite).ToString("P0", Ui.BR) : "—"
            };
        }).ToList();
    }

    private void Pintar(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.CellStyle is null || e.RowIndex < 0 || e.RowIndex >= categorias.Count) return;
        var cat = categorias[e.RowIndex];
        string coluna = grade.Columns[e.ColumnIndex].Name;
        if (coluna == "Cor")
        {
            e.CellStyle.BackColor = Ui.Cor(cat.Cor);
            e.CellStyle.SelectionBackColor = Ui.Cor(cat.Cor);   // mantém a cor mesmo com a linha selecionada
        }
        else if (coluna == "Uso" && cat.Limite > 0 && gastoNoMes.GetValueOrDefault(cat.Id) > cat.Limite)
        {
            e.CellStyle.ForeColor = Ui.Vermelho;   // passou do limite
        }
    }

    private Categoria? Selecionada()
    {
        int i = grade.CurrentRow?.Index ?? -1;
        return i >= 0 && i < categorias.Count ? categorias[i] : null;
    }

    private void Salvar()
    {
        string nome = txtNome.Text.Trim();
        if (nome == "") { Erro("Dê um nome para a categoria."); return; }

        var cat = new Categoria { Id = emEdicao?.Id ?? 0, Nome = nome, Limite = numLimite.Value, Cor = corEscolhida };
        bool deuCerto = emEdicao != null ? CategoriaRepo.Atualizar(cat) : CategoriaRepo.Inserir(cat) != null;
        if (!deuCerto) { Erro("Já existe uma categoria com esse nome."); return; }

        LimparFormulario();
        Carregar();
    }

    private void Editar()
    {
        var c = Selecionada();
        if (c is null) return;
        emEdicao = c;
        txtNome.Text = c.Nome;
        numLimite.Value = Math.Min(c.Limite, numLimite.Maximum);
        EscolherCor(c.Cor);
        btnSalvar.Text = "Salvar alteração";
        btnCancelar.Visible = true;
        lblErro.Text = "";
        txtNome.Focus();
    }

    private void Excluir()
    {
        var c = Selecionada();
        if (c is null) return;
        var resposta = MessageBox.Show($"Excluir a categoria \"{c.Nome}\"?", "Confirmar",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (resposta != DialogResult.Yes) return;

        if (!CategoriaRepo.Excluir(c.Id))   // o banco bloqueia se estiver em uso
        {
            MessageBox.Show("Essa categoria está em uso por lançamentos ou contas.\nMude a categoria deles antes de excluir.",
                "Não dá para excluir", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        LimparFormulario();
        Carregar();
    }

    private void LimparFormulario()
    {
        emEdicao = null;
        txtNome.Clear();
        numLimite.Value = 0;
        EscolherCor(Paleta[0]);
        btnSalvar.Text = "Criar categoria";
        btnCancelar.Visible = false;
        lblErro.Text = "";
    }

    private void Erro(string mensagem)
    {
        lblErro.Text = mensagem;
        txtNome.Focus();
    }
}