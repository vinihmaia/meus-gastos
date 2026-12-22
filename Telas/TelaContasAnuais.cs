using ControleGastos.Data;
using ControleGastos.Models;

namespace ControleGastos.Telas;

// Contas com data marcada: IPVA, IPTU, seguro, material escolar...
public class TelaContasAnuais : UserControl
{
    private int ano;
    private readonly Label lblAno = Ui.Texto("", 11, negrito: true);

    // ----- Formulário -----
    private readonly TextBox txtNome = new() { Width = 170 };
    private readonly NumericUpDown numValor = new() { Width = 110, DecimalPlaces = 2, Maximum = 10_000_000, ThousandsSeparator = true };
    private readonly DateTimePicker dtpVence = new() { Width = 120, Format = DateTimePickerFormat.Short };
    private readonly NumericUpDown numParcelas = new() { Width = 60, Minimum = 1, Maximum = 12 };
    private readonly ComboBox cboCategoria = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
    private readonly CheckBox chkRepete = new() { Text = "Repete todo ano", AutoSize = true, Checked = true };
    private readonly Button btnSalvar = new() { Text = "Adicionar", AutoSize = true };
    private readonly Button btnCancelar = new() { Text = "Cancelar", AutoSize = true, Visible = false };
    private readonly Label lblErro = Ui.Texto("", 9, cor: Ui.Vermelho);

    // ----- Lista e ações -----
    private readonly DataGridView grade = Campos.Grade();
    private readonly ComboBox cboForma = Campos.ComboFormas();
    private readonly Label lblTotal = Ui.Texto("", 11, negrito: true);
    private Dictionary<int, string> categorias = new();
    private List<ContaAnual> contas = new();
    private ContaAnual? emEdicao;

    public TelaContasAnuais()
    {
        BackColor = Ui.Fundo;
        Padding = new Padding(28, 20, 28, 16);

        // Abre no ano da primeira conta em aberto (em dezembro, isso costuma ser o ano que vem)
        ano = ContaAnualRepo.Listar().Where(c => !c.Paga).Select(c => c.Vencimento.Year)
            .DefaultIfEmpty(DateTime.Today.Year).First();

        var anterior = new Button { Text = "‹", Width = 34 };
        var proximo = new Button { Text = "›", Width = 34 };
        anterior.Click += (s, e) => { ano--; Carregar(); };
        proximo.Click += (s, e) => { ano++; Carregar(); };
        lblAno.Margin = new Padding(8, 6, 8, 0);
        var linhaAno = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 8, 0, 0) };
        linhaAno.Controls.AddRange(new Control[] { anterior, lblAno, proximo });

        var form = new FlowLayoutPanel
        {
            AutoSize = true, BackColor = Color.White, Padding = new Padding(12, 10, 12, 6),
            Margin = new Padding(0, 12, 0, 8), MaximumSize = new Size(820, 0)
        };
        form.Controls.Add(Campos.ComRotulo("Conta", txtNome));
        form.Controls.Add(Campos.ComRotulo("Valor de cada parcela", numValor));
        form.Controls.Add(Campos.ComRotulo("1º vencimento", dtpVence));
        form.Controls.Add(Campos.ComRotulo("Parcelas", numParcelas));
        form.Controls.Add(Campos.ComRotulo("Categoria", cboCategoria));
        chkRepete.Margin = new Padding(0, 23, 12, 0);
        btnSalvar.Margin = new Padding(0, 20, 6, 0);
        btnCancelar.Margin = new Padding(0, 20, 6, 0);
        lblErro.Margin = new Padding(0, 24, 0, 0);
        form.Controls.AddRange(new Control[] { chkRepete, btnSalvar, btnCancelar, lblErro });
        btnSalvar.Click += (s, e) => Salvar();
        btnCancelar.Click += (s, e) => LimparFormulario();
        txtNome.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Salvar(); } };

        var topo = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        topo.Controls.AddRange(new Control[]
        {
            Ui.Titulo("Contas do ano"),
            Ui.Texto("Contas que não são todo mês: IPVA, IPTU, seguro, material escolar...", 10, cor: Ui.TextoSuave),
            linhaAno, form
        });

        // ----- Ações sobre a conta selecionada -----
        var lblPagar = Ui.Texto("Pagar com:", 9, cor: Ui.TextoSuave);
        lblPagar.Margin = new Padding(0, 7, 4, 0);
        var btnPagar = new Button { Text = "Marcar como paga", AutoSize = true };
        var btnDesmarcar = new Button { Text = "Desmarcar", AutoSize = true };
        var btnEditar = new Button { Text = "Editar", AutoSize = true };
        var btnExcluir = new Button { Text = "Excluir", AutoSize = true };
        btnPagar.Click += (s, e) => Pagar();
        btnDesmarcar.Click += (s, e) => Desmarcar();
        btnEditar.Click += (s, e) => Editar();
        btnExcluir.Click += (s, e) => Excluir();
        lblTotal.Margin = new Padding(0, 6, 24, 0);
        var rodape = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(0, 8, 0, 0) };
        rodape.Controls.AddRange(new Control[] { lblTotal, lblPagar, cboForma, btnPagar, btnDesmarcar, btnEditar, btnExcluir });

        grade.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Editar(); };
        grade.CellFormatting += PintarStatus;

        // A ordem importa: Fill primeiro
        Controls.Add(grade);
        Controls.Add(rodape);
        Controls.Add(topo);

        var cats = CategoriaRepo.Listar();
        categorias = cats.ToDictionary(c => c.Id, c => c.Nome);
        foreach (var c in cats) cboCategoria.Items.Add(new Opcao<int>(c.Nome, c.Id));
        if (cboCategoria.Items.Count > 0) cboCategoria.SelectedIndex = 0;

        Carregar();
    }

    private static string Situacao(ContaAnual c) =>
        c.Paga ? "Paga" : c.Vencimento < DateTime.Today ? "Atrasada" : "Pendente";

    private void Carregar()
    {
        lblAno.Text = ano.ToString();
        contas = ContaAnualRepo.Listar().Where(c => c.Vencimento.Year == ano).ToList();

        grade.DataSource = contas.Select(c => new
        {
            Vence = c.Vencimento.ToString("dd/MM/yyyy"),
            Conta = c.Nome,
            Valor = Ui.Dinheiro(c.Valor),
            Categoria = categorias.GetValueOrDefault(c.CategoriaId) ?? "—",
            Repete = c.Repete ? "todo ano" : "só esta vez",
            Status = Situacao(c)
        }).ToList();

        decimal falta = contas.Where(c => !c.Paga).Sum(c => c.Valor);
        lblTotal.Text = $"Total de {ano}: {Ui.Dinheiro(contas.Sum(c => c.Valor))}  ·  falta pagar {Ui.Dinheiro(falta)}";
    }

    private void PintarStatus(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.CellStyle is null || e.RowIndex < 0 || e.RowIndex >= contas.Count) return;
        if (grade.Columns[e.ColumnIndex].Name != "Status") return;
        var (fundo, texto) = Situacao(contas[e.RowIndex]) switch
        {
            "Paga" => (Color.FromArgb(225, 245, 238), Color.FromArgb(8, 80, 65)),
            "Atrasada" => (Color.FromArgb(252, 235, 235), Color.FromArgb(163, 45, 45)),
            _ => (Color.FromArgb(250, 238, 218), Color.FromArgb(133, 79, 11))
        };
        e.CellStyle.BackColor = fundo;
        e.CellStyle.ForeColor = texto;
    }

    private ContaAnual? Selecionada()
    {
        int i = grade.CurrentRow?.Index ?? -1;
        return i >= 0 && i < contas.Count ? contas[i] : null;
    }

    private void Salvar()
    {
        string nome = txtNome.Text.Trim();
        if (nome == "") { Erro("Dê um nome para a conta.", txtNome); return; }
        if (numValor.Value <= 0) { Erro("O valor precisa ser maior que zero.", numValor); return; }
        if (cboCategoria.SelectedItem is null) { Erro("Crie uma categoria primeiro.", cboCategoria); return; }

        var primeiro = dtpVence.Value.Date;
        int categoriaId = Campos.Valor<int>(cboCategoria);

        if (emEdicao != null)   // editando: muda só esta conta (ou só esta parcela)
        {
            emEdicao.Nome = nome;
            emEdicao.Valor = numValor.Value;
            emEdicao.Vencimento = primeiro;
            emEdicao.CategoriaId = categoriaId;
            emEdicao.Repete = chkRepete.Checked;
            ContaAnualRepo.Atualizar(emEdicao);
        }
        else
        {
            int n = (int)numParcelas.Value;
            for (int i = 0; i < n; i++)   // uma conta por parcela, mês a mês
            {
                ContaAnualRepo.Inserir(new ContaAnual
                {
                    Nome = n > 1 ? $"{nome} ({i + 1}/{n})" : nome,
                    Valor = numValor.Value, Vencimento = primeiro.AddMonths(i),
                    CategoriaId = categoriaId, Repete = chkRepete.Checked
                });
            }
        }

        ano = primeiro.Year;   // pula para o ano da conta salva
        LimparFormulario();
        Carregar();
    }

    private void Pagar()
    {
        var c = Selecionada();
        if (c is null || c.Paga) return;
        if (!categorias.ContainsKey(c.CategoriaId))
        {
            MessageBox.Show("A categoria desta conta foi excluída. Edite a conta e escolha outra antes de pagar.",
                "Escolha uma categoria", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        ContaAnualRepo.MarcarPaga(c, Campos.Valor<FormaPagamento>(cboForma));
        LimparFormulario();
        Carregar();
    }

    private void Desmarcar()
    {
        var c = Selecionada();
        if (c is null) return;
        ContaAnualRepo.DesmarcarPaga(c);
        Carregar();
    }

    private void Editar()
    {
        var c = Selecionada();
        if (c is null) return;
        if (c.Paga)
        {
            MessageBox.Show("Esta conta já foi paga. Clique em \"Desmarcar\" antes de editar.",
                "Conta paga", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        emEdicao = c;
        txtNome.Text = c.Nome;
        numValor.Value = Math.Min(c.Valor, numValor.Maximum);
        dtpVence.Value = c.Vencimento;
        numParcelas.Value = 1;
        numParcelas.Enabled = false;
        chkRepete.Checked = c.Repete;
        Campos.Selecionar(cboCategoria, c.CategoriaId);
        btnSalvar.Text = "Salvar alteração";
        btnCancelar.Visible = true;
        lblErro.Text = "";
        txtNome.Focus();
    }

    private void Excluir()
    {
        var c = Selecionada();
        if (c is null) return;
        var resposta = MessageBox.Show(
            $"Excluir \"{c.Nome}\" de {c.Vencimento:dd/MM/yyyy}?\n\nSe já foi paga, o pagamento continua nos lançamentos.",
            "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (resposta != DialogResult.Yes) return;
        ContaAnualRepo.Excluir(c.Id);
        LimparFormulario();
        Carregar();
    }

    private void LimparFormulario()
    {
        emEdicao = null;
        txtNome.Clear();
        numValor.Value = 0;
        dtpVence.Value = DateTime.Today;
        numParcelas.Value = 1;
        numParcelas.Enabled = true;
        chkRepete.Checked = true;
        btnSalvar.Text = "Adicionar";
        btnCancelar.Visible = false;
        lblErro.Text = "";
    }

    private void Erro(string mensagem, Control campo)
    {
        lblErro.Text = mensagem;
        campo.Focus();
    }
}