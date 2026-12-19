using ControleGastos.Data;
using ControleGastos.Models;
using ControleGastos.Servicos;

namespace ControleGastos.Telas;

public class TelaContas : UserControl
{
    private DateTime mesAtual = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private readonly Label lblMes = Ui.Texto("", 11, negrito: true);
    private readonly TableLayoutPanel calendario = new() { Dock = DockStyle.Fill, ColumnCount = 7, RowCount = 7 };
    private readonly ToolTip dica = new();

    // ----- Formulário -----
    private readonly TextBox txtNome = new() { Width = 150 };
    private readonly NumericUpDown numValor = new() { Width = 100, DecimalPlaces = 2, Maximum = 10_000_000, ThousandsSeparator = true };
    private readonly NumericUpDown numDia = new() { Width = 60, Minimum = 1, Maximum = 31, Value = 10 };
    private readonly ComboBox cboCategoria = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };
    private readonly Button btnSalvar = new() { Text = "Adicionar", AutoSize = true };
    private readonly Button btnCancelar = new() { Text = "Cancelar", AutoSize = true, Visible = false };
    private readonly Label lblErro = Ui.Texto("", 9, cor: Ui.Vermelho);

    // ----- Lista e ações -----
    private readonly DataGridView grade = Campos.Grade();
    private readonly ComboBox cboForma = Campos.ComboFormas();
    private List<Conta> contas = new();
    private Dictionary<int, StatusConta> status = new();
    private Conta? emEdicao;

    public TelaContas()
    {
        BackColor = Ui.Fundo;
        Padding = new Padding(28, 20, 28, 16);

        // ----- Topo: navegação de mês + legenda de cores -----
        var anterior = new Button { Text = "‹", Width = 34 };
        var proximo = new Button { Text = "›", Width = 34, Margin = new Padding(3, 3, 24, 3) };
        anterior.Click += (s, e) => { mesAtual = mesAtual.AddMonths(-1); Carregar(); };
        proximo.Click += (s, e) => { mesAtual = mesAtual.AddMonths(1); Carregar(); };
        lblMes.Margin = new Padding(8, 6, 8, 0);
        var linhaMes = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 8, 0, 8) };
        linhaMes.Controls.AddRange(new Control[] { anterior, lblMes, proximo });
        foreach (var s in Enum.GetValues<StatusConta>())
        {
            var (fundo, texto) = Cores(s);
            linhaMes.Controls.Add(new Label
            {
                Text = Vencimentos.Texto(s), AutoSize = true, BackColor = fundo, ForeColor = texto,
                Padding = new Padding(6, 2, 6, 2), Margin = new Padding(6, 6, 0, 0)
            });
        }
        var topo = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        topo.Controls.AddRange(new Control[] { Ui.Titulo("Contas"), linhaMes });

        // ----- Calendário: 7 colunas (Dom a Sáb), cabeçalho + 6 semanas -----
        for (int i = 0; i < 7; i++) calendario.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 7));
        calendario.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        for (int i = 0; i < 6; i++) calendario.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 6));

        // ----- Formulário (nova conta / editar) -----
        var form = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, BackColor = Color.White, Padding = new Padding(10, 8, 10, 4) };
        form.Controls.Add(Campos.ComRotulo("Conta", txtNome));
        form.Controls.Add(Campos.ComRotulo("Valor (R$)", numValor));
        form.Controls.Add(Campos.ComRotulo("Vence dia", numDia));
        form.Controls.Add(Campos.ComRotulo("Categoria", cboCategoria));
        btnSalvar.Margin = new Padding(0, 20, 6, 0);
        btnCancelar.Margin = new Padding(0, 20, 6, 0);
        lblErro.Margin = new Padding(0, 24, 0, 0);
        form.Controls.AddRange(new Control[] { btnSalvar, btnCancelar, lblErro });
        btnSalvar.Click += (s, e) => Salvar();
        btnCancelar.Click += (s, e) => LimparFormulario();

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
        var acoes = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(0, 6, 0, 0) };
        acoes.Controls.AddRange(new Control[] { lblPagar, cboForma, btnPagar, btnDesmarcar, btnEditar, btnExcluir });

        grade.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Editar(); };
        grade.CellFormatting += PintarStatus;

        // Lado direito: formulário em cima, ações embaixo, tabela no meio
        var direita = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 0, 0, 0) };
        direita.Controls.Add(grade);
        direita.Controls.Add(acoes);
        direita.Controls.Add(form);

        // Corpo: calendário à esquerda (55%), lista à direita (45%)
        var corpo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        corpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        corpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        corpo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        corpo.Controls.Add(calendario, 0, 0);
        corpo.Controls.Add(direita, 1, 0);

        Controls.Add(corpo);
        Controls.Add(topo);

        CarregarCategorias();
        Carregar();
    }

    private static (Color fundo, Color texto) Cores(StatusConta s) => s switch
    {
        StatusConta.Paga => (Color.FromArgb(225, 245, 238), Color.FromArgb(8, 80, 65)),
        StatusConta.Pendente => (Color.FromArgb(250, 238, 218), Color.FromArgb(133, 79, 11)),
        StatusConta.Atrasada => (Color.FromArgb(252, 235, 235), Color.FromArgb(163, 45, 45)),
        _ => (Color.FromArgb(239, 239, 239), Color.FromArgb(94, 94, 94))
    };

    private string MesRef => Sql.MesRef(mesAtual.Year, mesAtual.Month);

    private void CarregarCategorias()
    {
        cboCategoria.Items.Clear();
        foreach (var c in CategoriaRepo.Listar()) cboCategoria.Items.Add(new Opcao<int>(c.Nome, c.Id));
        if (cboCategoria.Items.Count > 0) cboCategoria.SelectedIndex = 0;
    }

    private void Carregar()
    {
        int ano = mesAtual.Year, mes = mesAtual.Month;
        string nomeMes = mesAtual.ToString("MMMM 'de' yyyy", Ui.BR);
        lblMes.Text = char.ToUpper(nomeMes[0]) + nomeMes[1..];

        contas = ContaRepo.Listar();
        status = contas.ToDictionary(c => c.Id, c => Vencimentos.Status(c, ano, mes));

        grade.DataSource = contas.Select(c => new
        {
            Vence = $"Dia {Vencimentos.Data(c, ano, mes).Day:00}",
            Conta = c.Nome,
            Valor = Ui.Dinheiro(c.Valor),
            Status = Vencimentos.Texto(status[c.Id])
        }).ToList();

        MontarCalendario();
    }

    private void MontarCalendario()
    {
        calendario.SuspendLayout();
        Ui.Limpar(calendario);
        string[] semana = { "Dom", "Seg", "Ter", "Qua", "Qui", "Sex", "Sáb" };
        for (int i = 0; i < 7; i++)
            calendario.Controls.Add(Ui.Texto(semana[i], 9, true, Ui.TextoSuave), i, 0);

        int primeiro = (int)mesAtual.DayOfWeek;   // 0 = domingo
        int dias = DateTime.DaysInMonth(mesAtual.Year, mesAtual.Month);
        for (int d = 1; d <= dias; d++)
        {
            int posicao = primeiro + d - 1;
            calendario.Controls.Add(CelulaDia(d), posicao % 7, 1 + posicao / 7);
        }
        calendario.ResumeLayout();
    }

    private Control CelulaDia(int dia)
    {
        var hoje = DateTime.Today;
        bool ehHoje = mesAtual.Year == hoje.Year && mesAtual.Month == hoje.Month && dia == hoje.Day;
        var cel = new Panel
        {
            Dock = DockStyle.Fill, Margin = new Padding(2), Padding = new Padding(3),
            BackColor = ehHoje ? Color.FromArgb(225, 236, 252) : Color.White
        };

        var doDia = contas.Where(c => Vencimentos.Data(c, mesAtual.Year, mesAtual.Month).Day == dia).ToList();
        // Com Dock = Top, o último controle adicionado fica mais em cima.
        // Por isso: contas de trás para frente, e o número do dia por último.
        for (int i = doDia.Count - 1; i >= 0; i--)
        {
            var c = doDia[i];
            var (fundo, texto) = Cores(status[c.Id]);
            var chip = new Label
            {
                Text = c.Nome, Dock = DockStyle.Top, Height = 18, AutoEllipsis = true,
                BackColor = fundo, ForeColor = texto, Font = new Font("Segoe UI", 8)
            };
            dica.SetToolTip(chip, $"{c.Nome} — {Ui.Dinheiro(c.Valor)} — {Vencimentos.Texto(status[c.Id])}");
            cel.Controls.Add(chip);
        }
        cel.Controls.Add(new Label
        {
            Text = dia.ToString(), Dock = DockStyle.Top, Height = 18,
            Font = new Font("Segoe UI", 9, ehHoje ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = ehHoje ? Color.FromArgb(24, 95, 165) : Ui.TextoSuave
        });
        return cel;
    }

    private void PintarStatus(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.CellStyle is null || e.RowIndex < 0 || e.RowIndex >= contas.Count) return;
        if (grade.Columns[e.ColumnIndex].Name != "Status") return;
        var (fundo, texto) = Cores(status[contas[e.RowIndex].Id]);
        e.CellStyle.BackColor = fundo;
        e.CellStyle.ForeColor = texto;
    }

    private Conta? Selecionada()
    {
        int i = grade.CurrentRow?.Index ?? -1;
        return i >= 0 && i < contas.Count ? contas[i] : null;
    }

    private void Pagar()
    {
        var c = Selecionada();
        if (c is null) return;
        ContaRepo.MarcarPaga(c, MesRef, Campos.Valor<FormaPagamento>(cboForma));   // cria o lançamento "recibo"
        Carregar();
    }

    private void Desmarcar()
    {
        var c = Selecionada();
        if (c is null) return;
        ContaRepo.DesmarcarPaga(c.Id, MesRef);   // apaga o lançamento "recibo"
        Carregar();
    }

    private void Salvar()
    {
        string nome = txtNome.Text.Trim();
        if (nome == "") { Erro("Dê um nome para a conta.", txtNome); return; }
        if (numValor.Value <= 0) { Erro("O valor precisa ser maior que zero.", numValor); return; }
        if (cboCategoria.SelectedItem is null) { Erro("Crie uma categoria primeiro.", cboCategoria); return; }

        var conta = emEdicao ?? new Conta();
        conta.Nome = nome;
        conta.Valor = numValor.Value;
        conta.DiaVencimento = (int)numDia.Value;
        conta.CategoriaId = Campos.Valor<int>(cboCategoria);

        if (emEdicao != null) ContaRepo.Atualizar(conta);
        else ContaRepo.Inserir(conta);

        LimparFormulario();
        Carregar();
    }

    private void Editar()
    {
        var c = Selecionada();
        if (c is null) return;
        emEdicao = c;
        txtNome.Text = c.Nome;
        numValor.Value = Math.Min(c.Valor, numValor.Maximum);
        numDia.Value = c.DiaVencimento;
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
            $"Excluir a conta \"{c.Nome}\"?\n\nOs pagamentos que você já fez continuam nos lançamentos.",
            "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (resposta != DialogResult.Yes) return;
        ContaRepo.Excluir(c.Id);
        LimparFormulario();
        Carregar();
    }

    private void LimparFormulario()
    {
        emEdicao = null;
        txtNome.Clear();
        numValor.Value = 0;
        numDia.Value = 10;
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