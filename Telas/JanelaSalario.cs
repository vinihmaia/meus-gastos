using ControleGastos.Servicos;

namespace ControleGastos.Telas;

// Janela para cadastrar salário e adiantamento, com prévia das próximas datas
public class JanelaSalario : Form
{
    private readonly NumericUpDown numSalario = CampoValor();
    private readonly NumericUpDown numNumero = CampoDia();
    private readonly ComboBox cboModo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly CheckBox chkAdiantamento = new() { Text = "Recebo adiantamento", AutoSize = true };
    private readonly NumericUpDown numAdiantamento = CampoValor();
    private readonly NumericUpDown numDiaAdiantamento = CampoDia();
    private readonly CheckBox chkSabado = new() { Text = "Sábado conta como dia útil (regra da CLT)", AutoSize = true };
    private readonly Label lblPrevia = Ui.Texto("", 10);

    private static NumericUpDown CampoValor() => new() { Width = 140, DecimalPlaces = 2, Maximum = 10_000_000, ThousandsSeparator = true };
    private static NumericUpDown CampoDia() => new() { Width = 60, Minimum = 1, Maximum = 31 };

    public JanelaSalario()
    {
        Text = "Salário e adiantamento";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Color.White;
        Font = Ui.CriarFonte(9.75f);

        cboModo.Items.AddRange(new object[] { "º dia útil do mês", "dia fixo do mês" });

        // Preenche com o que está salvo
        var r = Pagamentos.Atuais();
        numSalario.Value = Math.Min(r.Salario, numSalario.Maximum);
        numNumero.Value = Math.Clamp(r.NumeroSalario, 1, 31);
        cboModo.SelectedIndex = r.PorDiaUtil ? 0 : 1;
        chkAdiantamento.Checked = r.TemAdiantamento;
        numAdiantamento.Value = Math.Min(r.Adiantamento, numAdiantamento.Maximum);
        numDiaAdiantamento.Value = Math.Clamp(r.DiaAdiantamento, 1, 31);
        chkSabado.Checked = r.SabadoConta;

        var p = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true,
            Padding = new Padding(24, 18, 24, 20), Location = new Point(0, 0)
        };
        p.Controls.Add(Ui.Texto("Salário e adiantamento", 16, negrito: true));
        p.Controls.Add(Ui.Texto("Coloque o valor que cai na sua conta (o líquido).", 9, cor: Ui.TextoSuave));

        p.Controls.Add(Ui.Secao("Salário"));
        p.Controls.Add(Linha(Campos.ComRotulo("Valor (R$)", numSalario), Campos.ComRotulo("Cai no", numNumero),
            Campos.ComRotulo(" ", cboModo)));

        p.Controls.Add(Ui.Secao("Adiantamento"));
        p.Controls.Add(chkAdiantamento);
        p.Controls.Add(Linha(Campos.ComRotulo("Valor (R$)", numAdiantamento), Campos.ComRotulo("Cai no dia", numDiaAdiantamento)));

        p.Controls.Add(Ui.Secao("Regras"));
        p.Controls.Add(chkSabado);
        p.Controls.Add(Ui.Texto("Se a data cair em fim de semana ou feriado, o pagamento é antecipado para o dia útil anterior.",
            9, cor: Ui.TextoSuave));

        p.Controls.Add(Ui.Secao("Próximos pagamentos"));
        p.Controls.Add(lblPrevia);

        var salvar = Ui.BotaoPrincipal("Salvar");
        var cancelar = new Button { Text = "Cancelar", AutoSize = true, DialogResult = DialogResult.Cancel, Margin = new Padding(8, 4, 0, 0) };
        salvar.Click += (s, e) =>
        {
            Pagamentos.Salvar(LerTela());
            DialogResult = DialogResult.OK;   // fecha avisando que deu certo
        };
        var botoes = Linha(salvar, cancelar);
        botoes.Margin = new Padding(0, 16, 0, 0);
        p.Controls.Add(botoes);
        Controls.Add(p);
        AcceptButton = salvar;
        CancelButton = cancelar;

        // Qualquer mudança atualiza a prévia na hora
        foreach (var n in new[] { numSalario, numNumero, numAdiantamento, numDiaAdiantamento })
            n.ValueChanged += (s, e) => AtualizarPrevia();
        cboModo.SelectedIndexChanged += (s, e) => AtualizarPrevia();
        chkAdiantamento.CheckedChanged += (s, e) => AtualizarPrevia();
        chkSabado.CheckedChanged += (s, e) => AtualizarPrevia();
        AtualizarPrevia();

        Tema.Aplicar(this);   // acompanha o tema claro/escuro
    }

    private RegrasPagamento LerTela() => new(
        numSalario.Value, cboModo.SelectedIndex == 0, (int)numNumero.Value,
        chkAdiantamento.Checked, numAdiantamento.Value, (int)numDiaAdiantamento.Value, chkSabado.Checked);

    // Mostra as próximas 4 datas com as regras que estão na tela (mesmo antes de salvar)
    private void AtualizarPrevia()
    {
        numAdiantamento.Enabled = numDiaAdiantamento.Enabled = chkAdiantamento.Checked;
        chkSabado.Enabled = cboModo.SelectedIndex == 0;   // o sábado só importa na contagem de dias úteis

        var linhas = Pagamentos.Proximos(LerTela(), DateTime.Today, 4).Select(pg =>
        {
            string linha = $"{pg.Nome}: {pg.Real.ToString("dddd, dd/MM/yyyy", Ui.BR)} — {Ui.Dinheiro(pg.Valor)}";
            if (pg.FoiAntecipado) linha += $"   (antecipado: cairia {pg.Prevista.ToString("dddd, dd/MM", Ui.BR)})";
            return linha;
        });
        lblPrevia.Text = string.Join("\n", linhas);
    }

    private static FlowLayoutPanel Linha(params Control[] itens)
    {
        var l = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
        l.Controls.AddRange(itens);
        return l;
    }
}