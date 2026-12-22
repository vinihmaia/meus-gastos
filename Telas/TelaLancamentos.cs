using System.Text;
using ControleGastos.Data;
using ControleGastos.Models;

namespace ControleGastos.Telas;

public class TelaLancamentos : UserControl
{
    // A partir de quanto do limite da categoria o aviso aparece (0.80 = 80%)
    private const decimal AvisarEm = 0.80m;
    private static readonly Color CorAtencao = Color.FromArgb(186, 117, 23);   // laranja: legível no tema claro e no escuro

    // ----- Filtros -----
    private DateTime mesAtual = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private readonly Label lblMes = Ui.Texto("", 11, negrito: true);
    private readonly CheckBox chkTodos = new() { Text = "Todos os meses", AutoSize = true };
    private readonly TextBox txtBusca = new() { Width = 220, PlaceholderText = "Buscar pela descrição..." };

    // ----- Formulário -----
    private readonly TextBox txtDescricao = new() { Width = 200 };
    private readonly NumericUpDown numValor = new() { Width = 110, DecimalPlaces = 2, Maximum = 10_000_000, ThousandsSeparator = true };
    private readonly DateTimePicker dtpData = new() { Width = 120, Format = DateTimePickerFormat.Short };
    private readonly ComboBox cboCategoria = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
    private readonly ComboBox cboForma = Campos.ComboFormas();
    private readonly NumericUpDown numParcelas = new() { Width = 60, Minimum = 1, Maximum = 48 };
    private readonly Label lblParcelas = Ui.Texto("", 9, cor: Ui.TextoSuave);
    private readonly Button btnSalvar = new() { Text = "Adicionar", AutoSize = true };
    private readonly Button btnCancelar = new() { Text = "Cancelar", AutoSize = true, Visible = false };
    private readonly Label lblErro = Ui.Texto("", 9, cor: Ui.Vermelho);
    private readonly Label lblAviso = Ui.Texto("", 10, negrito: true);   // aviso de limite da categoria

    // ----- Lista -----
    private readonly DataGridView grade = Campos.Grade();
    private readonly Label lblTotal = Ui.Texto("", 11, negrito: true);
    private List<Lancamento> lista = new();
    private Dictionary<int, Categoria> categorias = new();
    private Lancamento? emEdicao;   // null = adicionando um novo

    public TelaLancamentos()
    {
        BackColor = Ui.Fundo;
        Padding = new Padding(28, 20, 28, 16);

        // Linha de filtros: ‹ mês › | todos os meses | busca
        var anterior = new Button { Text = "‹", Width = 34 };
        var proximo = new Button { Text = "›", Width = 34 };
        anterior.Click += (s, e) => { mesAtual = mesAtual.AddMonths(-1); Carregar(); };
        proximo.Click += (s, e) => { mesAtual = mesAtual.AddMonths(1); Carregar(); };
        chkTodos.CheckedChanged += (s, e) => Carregar();
        txtBusca.TextChanged += (s, e) => Carregar();
        lblMes.Margin = new Padding(8, 6, 8, 0);
        chkTodos.Margin = new Padding(16, 6, 0, 0);
        txtBusca.Margin = new Padding(24, 3, 0, 0);
        var filtros = Linha(anterior, lblMes, proximo, chkTodos, txtBusca);

        // Formulário de cadastro/edição
        var form = new FlowLayoutPanel
        {
            AutoSize = true, BackColor = Color.White, Padding = new Padding(12, 10, 12, 4),
            Margin = new Padding(0, 12, 0, 4), MaximumSize = new Size(820, 0)
        };
        form.Controls.Add(Campos.ComRotulo("Descrição", txtDescricao));
        form.Controls.Add(Campos.ComRotulo("Valor (R$)", numValor));
        form.Controls.Add(Campos.ComRotulo("Data", dtpData));
        form.Controls.Add(Campos.ComRotulo("Categoria", cboCategoria));
        form.Controls.Add(Campos.ComRotulo("Forma", cboForma));
        form.Controls.Add(Campos.ComRotulo("Parcelas", numParcelas));
        lblParcelas.Margin = new Padding(0, 24, 10, 0);
        btnSalvar.Margin = new Padding(0, 20, 6, 0);
        btnCancelar.Margin = new Padding(0, 20, 0, 0);
        form.Controls.AddRange(new Control[] { lblParcelas, btnSalvar, btnCancelar });

        cboForma.SelectedIndexChanged += (s, e) => AtualizarParcelas();
        numParcelas.ValueChanged += (s, e) => AtualizarParcelas();
        numValor.ValueChanged += (s, e) => AtualizarParcelas();
        btnSalvar.Click += (s, e) => Salvar();
        btnCancelar.Click += (s, e) => LimparFormulario();
        txtDescricao.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Salvar(); } };

        var topo = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        topo.Controls.AddRange(new Control[] { Ui.Titulo("Lançamentos"), filtros, form, lblErro, lblAviso });

        // Rodapé: total + botões
        var btnEditar = new Button { Text = "Editar selecionado", AutoSize = true };
        var btnExcluir = new Button { Text = "Excluir selecionado", AutoSize = true };
        var btnExportar = new Button { Text = "Exportar para Excel...", AutoSize = true };
        btnEditar.Click += (s, e) => EditarSelecionado();
        btnExcluir.Click += (s, e) => ExcluirSelecionado();
        btnExportar.Click += (s, e) => Exportar();
        lblTotal.Margin = new Padding(0, 6, 24, 0);
        var rodape = Linha(lblTotal, btnEditar, btnExcluir, btnExportar);
        rodape.Dock = DockStyle.Bottom;
        rodape.Padding = new Padding(0, 8, 0, 0);

        // Tabela: duplo clique = editar; coluna Valor alinhada à direita
        grade.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditarSelecionado(); };
        grade.DataBindingComplete += (s, e) =>
        {
            if (grade.Columns["Valor"] is { } col) col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        };

        // A ordem importa: quem ocupa "o resto" (Fill) entra primeiro
        Controls.Add(grade);
        Controls.Add(rodape);
        Controls.Add(topo);

        CarregarCategorias();
        LimparFormulario();
        Carregar();
    }

    private static FlowLayoutPanel Linha(params Control[] itens)
    {
        var l = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 8, 0, 0) };
        l.Controls.AddRange(itens);
        return l;
    }

    private void CarregarCategorias()
    {
        var cats = CategoriaRepo.Listar();
        categorias = cats.ToDictionary(c => c.Id);
        cboCategoria.Items.Clear();
        foreach (var c in cats) cboCategoria.Items.Add(new Opcao<int>(c.Nome, c.Id));
        if (cboCategoria.Items.Count > 0) cboCategoria.SelectedIndex = 0;
    }

    private string NomeCategoria(int id) => categorias.TryGetValue(id, out var c) ? c.Nome : "—";

    // Busca no banco conforme os filtros e preenche a tabela
    private void Carregar()
    {
        string nomeMes = mesAtual.ToString("MMMM 'de' yyyy", Ui.BR);
        lblMes.Text = char.ToUpper(nomeMes[0]) + nomeMes[1..];
        lblMes.Enabled = !chkTodos.Checked;

        lista = chkTodos.Checked
            ? LancamentoRepo.Listar(busca: txtBusca.Text)
            : LancamentoRepo.Listar(mesAtual.Year, mesAtual.Month, txtBusca.Text);

        grade.DataSource = lista.Select(l => new
        {
            Data = l.Data.ToString("dd/MM/yyyy"),
            Descrição = l.TotalParcelas > 1 ? $"{l.Descricao} ({l.Parcela}/{l.TotalParcelas})" : l.Descricao,
            Categoria = NomeCategoria(l.CategoriaId),
            Forma = Campos.NomeForma(l.Forma),
            Valor = Ui.Dinheiro(l.Valor)
        }).ToList();

        lblTotal.Text = $"Total: {Ui.Dinheiro(lista.Sum(l => l.Valor))}   ({lista.Count} lançamentos)";
    }

    // Parcelamento só existe no crédito. Mostra a prévia: "= 3x de R$ 33,33"
    private void AtualizarParcelas()
    {
        bool podeParcelar = Campos.Valor<FormaPagamento>(cboForma) == FormaPagamento.Credito && emEdicao is null;
        numParcelas.Enabled = podeParcelar;
        if (!podeParcelar) numParcelas.Value = 1;
        int n = (int)numParcelas.Value;
        lblParcelas.Text = n > 1 ? $"= {n}x de {Ui.Dinheiro(Math.Round(numValor.Value / n, 2))}" : "";
    }

    private void Salvar()
    {
        string descricao = txtDescricao.Text.Trim();
        if (descricao == "") { Erro("Preencha a descrição.", txtDescricao); return; }
        if (numValor.Value <= 0) { Erro("O valor precisa ser maior que zero.", numValor); return; }
        if (cboCategoria.SelectedItem is null) { Erro("Crie uma categoria primeiro.", cboCategoria); return; }

        int categoriaId = Campos.Valor<int>(cboCategoria);
        var forma = Campos.Valor<FormaPagamento>(cboForma);
        var data = dtpData.Value.Date;

        if (emEdicao != null)   // editando: muda só este lançamento (se for parcela, só esta parcela)
        {
            emEdicao.Descricao = descricao;
            emEdicao.Valor = numValor.Value;
            emEdicao.Data = data;
            emEdicao.CategoriaId = categoriaId;
            emEdicao.Forma = forma;
            LancamentoRepo.Atualizar(emEdicao);
        }
        else if (numParcelas.Value > 1)
        {
            InserirParcelado(descricao, numValor.Value, (int)numParcelas.Value, data, categoriaId, forma);
        }
        else
        {
            LancamentoRepo.Inserir(new Lancamento
            {
                Descricao = descricao, Valor = numValor.Value, Data = data, CategoriaId = categoriaId, Forma = forma
            });
        }

        LimparFormulario();
        Carregar();
        MostrarAvisoLimite(categoriaId, data);   // depois de limpar, senão o aviso sumiria
    }

    // Avisa quando a categoria chega perto do limite do mês, ou passa dele
    private void MostrarAvisoLimite(int categoriaId, DateTime data)
    {
        if (!categorias.TryGetValue(categoriaId, out var cat) || cat.Limite <= 0) return;   // sem limite: nada a avisar

        decimal gasto = LancamentoRepo.Listar(data.Year, data.Month)
            .Where(l => l.CategoriaId == categoriaId)
            .Sum(l => l.Valor);
        if (gasto < cat.Limite * AvisarEm) return;

        string mes = data.ToString("MMMM", Ui.BR);
        bool passou = gasto > cat.Limite;
        lblAviso.Text = passou
            ? $"{cat.Nome} passou do limite de {mes}: {Ui.Dinheiro(gasto)} de {Ui.Dinheiro(cat.Limite)} ({Ui.Dinheiro(gasto - cat.Limite)} acima)."
            : $"{cat.Nome} já usou {(gasto / cat.Limite).ToString("P0", Ui.BR)} do limite de {mes}. Restam {Ui.Dinheiro(cat.Limite - gasto)}.";
        lblAviso.ForeColor = passou ? Ui.Vermelho : CorAtencao;
        Tema.Aplicar(lblAviso);   // no tema escuro, clareia o vermelho
    }

    // Divide o total em N parcelas, uma por mês. A última absorve a diferença
    // do arredondamento: R$ 100 em 3x = 33,33 + 33,33 + 33,34 (soma exata).
    private static void InserirParcelado(string descricao, decimal total, int n, DateTime primeira, int categoriaId, FormaPagamento forma)
    {
        string grupo = Guid.NewGuid().ToString();   // código único que liga as parcelas da mesma compra
        decimal parcela = Math.Round(total / n, 2);
        for (int i = 1; i <= n; i++)
        {
            LancamentoRepo.Inserir(new Lancamento
            {
                Descricao = descricao,
                Valor = i < n ? parcela : total - parcela * (n - 1),
                Data = primeira.AddMonths(i - 1),
                CategoriaId = categoriaId,
                Forma = forma,
                GrupoParcela = grupo,
                Parcela = i,
                TotalParcelas = n
            });
        }
    }

    // ===================== Exportar para Excel =====================
    // Gera um CSV: arquivo de texto em que cada linha é um lançamento e o ";" separa as colunas
    private void Exportar()
    {
        if (lista.Count == 0)
        {
            MessageBox.Show("Não há lançamentos na lista para exportar.", "Exportar", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialogo = new SaveFileDialog
        {
            Title = "Exportar lançamentos", Filter = "Planilha CSV (*.csv)|*.csv",
            FileName = chkTodos.Checked ? "lancamentos-todos.csv" : $"lancamentos-{mesAtual:yyyy-MM}.csv"
        };
        if (dialogo.ShowDialog() != DialogResult.OK) return;

        var texto = new StringBuilder();
        texto.AppendLine("Data;Descrição;Categoria;Forma;Parcela;Valor");
        foreach (var l in lista)
        {
            // "2 de 10" e não "2/10", porque o Excel transformaria em data (2 de outubro)
            string parcela = l.TotalParcelas > 1 ? $"{l.Parcela} de {l.TotalParcelas}" : "";
            texto.AppendLine(string.Join(";",
                l.Data.ToString("dd/MM/yyyy"),
                CampoCsv(l.Descricao),
                CampoCsv(NomeCategoria(l.CategoriaId)),
                Campos.NomeForma(l.Forma),
                parcela,
                l.Valor.ToString("0.00", Ui.BR)));   // sem "R$", para o Excel conseguir somar
        }

        try
        {
            File.WriteAllText(dialogo.FileName, texto.ToString(), new UTF8Encoding(true));   // "true": o Excel acerta os acentos
            MessageBox.Show($"{lista.Count} lançamento(s) exportado(s)!", "Exportar", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Não foi possível salvar. Se o arquivo estiver aberto no Excel, feche e tente de novo.\n\n{ex.Message}",
                "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // Protege textos que confundiriam a planilha
    private static string CampoCsv(string s)
    {
        if (s.Length > 0 && "=+-@".Contains(s[0])) s = "'" + s;   // senão o Excel acharia que é uma fórmula
        return s.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
    }

    private Lancamento? Selecionado()
    {
        int i = grade.CurrentRow?.Index ?? -1;
        return i >= 0 && i < lista.Count ? lista[i] : null;
    }

    private void EditarSelecionado()
    {
        var l = Selecionado();
        if (l is null) return;
        emEdicao = l;
        txtDescricao.Text = l.Descricao;
        numValor.Value = Math.Min(l.Valor, numValor.Maximum);
        dtpData.Value = l.Data;
        Campos.Selecionar(cboCategoria, l.CategoriaId);
        Campos.Selecionar(cboForma, l.Forma);
        btnSalvar.Text = "Salvar alteração";
        btnCancelar.Visible = true;
        lblErro.Text = "";
        lblAviso.Text = "";
        AtualizarParcelas();
        txtDescricao.Focus();
    }

    private void ExcluirSelecionado()
    {
        var l = Selecionado();
        if (l is null) return;

        if (l.GrupoParcela != null)
        {
            var resposta = MessageBox.Show(
                $"\"{l.Descricao}\" é a parcela {l.Parcela} de {l.TotalParcelas}.\n\n" +
                "Sim = excluir TODAS as parcelas desta compra\nNão = excluir só esta parcela",
                "Excluir parcela", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (resposta == DialogResult.Cancel) return;
            if (resposta == DialogResult.Yes) LancamentoRepo.ExcluirGrupo(l.GrupoParcela);
            else LancamentoRepo.Excluir(l.Id);
        }
        else
        {
            var resposta = MessageBox.Show($"Excluir \"{l.Descricao}\"?", "Confirmar",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (resposta != DialogResult.Yes) return;
            LancamentoRepo.Excluir(l.Id);
        }

        LimparFormulario();
        Carregar();
    }

    private void LimparFormulario()
    {
        emEdicao = null;
        txtDescricao.Clear();
        numValor.Value = 0;
        dtpData.Value = DateTime.Today;
        numParcelas.Value = 1;
        btnSalvar.Text = "Adicionar";
        btnCancelar.Visible = false;
        lblErro.Text = "";
        lblAviso.Text = "";
        AtualizarParcelas();
    }

    private void Erro(string mensagem, Control campo)
    {
        lblErro.Text = mensagem;
        campo.Focus();
    }
}