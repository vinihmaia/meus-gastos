using ControleGastos.Data;
using ControleGastos.Models;
using ControleGastos.Servicos;

namespace ControleGastos.Telas;

public class TelaRendas : UserControl
{
    private static readonly string[] Tipos = { "Freela", "13º salário", "Venda", "Presente", "Outro" };

    private DateTime mesAtual = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private readonly Label lblMes = Ui.Texto("", 11, negrito: true);
    private readonly TextBox txtDescricao = new() { Width = 200 };
    private readonly NumericUpDown numValor = new() { Width = 110, DecimalPlaces = 2, Maximum = 10_000_000, ThousandsSeparator = true };
    private readonly DateTimePicker dtpData = new() { Width = 120, Format = DateTimePickerFormat.Short };
    private readonly ComboBox cboTipo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
    private readonly Label lblErro = Ui.Texto("", 9, cor: Ui.Vermelho);
    private readonly Label lblTotal = Ui.Texto("", 11, negrito: true);
    private readonly DataGridView grade = Campos.Grade();
    private List<Renda> rendas = new();

    public TelaRendas()
    {
        BackColor = Ui.Fundo;
        Padding = new Padding(28, 20, 28, 16);
        cboTipo.Items.AddRange(Tipos);
        cboTipo.SelectedIndex = 0;

        // Navegação de mês
        var anterior = new Button { Text = "‹", Width = 34 };
        var proximo = new Button { Text = "›", Width = 34 };
        anterior.Click += (s, e) => { mesAtual = mesAtual.AddMonths(-1); Carregar(); };
        proximo.Click += (s, e) => { mesAtual = mesAtual.AddMonths(1); Carregar(); };
        lblMes.Margin = new Padding(8, 6, 8, 0);
        var linhaMes = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 8, 0, 0) };
        linhaMes.Controls.AddRange(new Control[] { anterior, lblMes, proximo });

        // Formulário
        var btnAdicionar = new Button { Text = "Adicionar", AutoSize = true, Margin = new Padding(0, 20, 6, 0) };
        btnAdicionar.Click += (s, e) => Adicionar();
        txtDescricao.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Adicionar(); } };
        lblErro.Margin = new Padding(0, 24, 0, 0);
        var form = new FlowLayoutPanel
        {
            AutoSize = true, BackColor = Color.White, Padding = new Padding(12, 10, 12, 6),
            Margin = new Padding(0, 12, 0, 8), MaximumSize = new Size(820, 0)
        };
        form.Controls.Add(Campos.ComRotulo("Descrição", txtDescricao));
        form.Controls.Add(Campos.ComRotulo("Valor (R$)", numValor));
        form.Controls.Add(Campos.ComRotulo("Data", dtpData));
        form.Controls.Add(Campos.ComRotulo("Tipo", cboTipo));
        form.Controls.AddRange(new Control[] { btnAdicionar, lblErro });

        var topo = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        var subtitulo = Ui.Texto("Dinheiro que entra além do salário: freela, 13º, vendas...", 10, cor: Ui.TextoSuave);
        topo.Controls.AddRange(new Control[] { Ui.Titulo("Outras rendas"), subtitulo, linhaMes, form });

        // Rodapé: total + excluir
        var btnExcluir = new Button { Text = "Excluir selecionada", AutoSize = true };
        btnExcluir.Click += (s, e) => Excluir();
        lblTotal.Margin = new Padding(0, 6, 24, 0);
        var rodape = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(0, 8, 0, 0) };
        rodape.Controls.AddRange(new Control[] { lblTotal, btnExcluir });

        grade.DataBindingComplete += (s, e) =>
        {
            if (grade.Columns["Valor"] is { } col) col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        };

        Controls.Add(grade);
        Controls.Add(rodape);
        Controls.Add(topo);

        Carregar();
    }

    private void Carregar()
    {
        string nomeMes = mesAtual.ToString("MMMM 'de' yyyy", Ui.BR);
        lblMes.Text = char.ToUpper(nomeMes[0]) + nomeMes[1..];

        rendas = RendaRepo.ListarDoMes(mesAtual.Year, mesAtual.Month);
        grade.DataSource = rendas.Select(r => new
        {
            Data = r.Data.ToString("dd/MM/yyyy"),
            Descrição = r.Descricao,
            r.Tipo,
            Valor = Ui.Dinheiro(r.Valor)
        }).ToList();

        decimal extras = rendas.Sum(r => r.Valor);
        var regras = Pagamentos.Atuais();
        decimal rendaMensal = regras.RendaMensal;   // salário + adiantamento (se tiver)
        string rotulo = regras.TemAdiantamento ? "salário e adiantamento" : "salário";
        lblTotal.Text = $"Extras: {Ui.Dinheiro(extras)}  +  {rotulo} {Ui.Dinheiro(rendaMensal)}  =  {Ui.Dinheiro(extras + rendaMensal)} no mês";
    }

    private void Adicionar()
    {
        string descricao = txtDescricao.Text.Trim();
        if (descricao == "") { Erro("Preencha a descrição.", txtDescricao); return; }
        if (numValor.Value <= 0) { Erro("O valor precisa ser maior que zero.", numValor); return; }

        var data = dtpData.Value.Date;
        RendaRepo.Inserir(new Renda { Descricao = descricao, Valor = numValor.Value, Data = data, Tipo = cboTipo.Text });

        txtDescricao.Clear();
        numValor.Value = 0;
        lblErro.Text = "";
        mesAtual = new DateTime(data.Year, data.Month, 1);   // pula para o mês da renda lançada
        Carregar();
    }

    private void Excluir()
    {
        int i = grade.CurrentRow?.Index ?? -1;
        if (i < 0 || i >= rendas.Count) return;
        var renda = rendas[i];
        var resposta = MessageBox.Show($"Excluir \"{renda.Descricao}\" ({Ui.Dinheiro(renda.Valor)})?", "Confirmar",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (resposta != DialogResult.Yes) return;
        RendaRepo.Excluir(renda.Id);
        Carregar();
    }

    private void Erro(string mensagem, Control campo)
    {
        lblErro.Text = mensagem;
        campo.Focus();
    }
}