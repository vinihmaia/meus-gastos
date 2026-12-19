using ControleGastos.Data;
using ControleGastos.Models;

namespace ControleGastos.Telas;

public class TelaMetas : UserControl
{
    private readonly TextBox txtNome = new() { Width = 200 };
    private readonly NumericUpDown numAlvo = new() { Width = 120, DecimalPlaces = 2, Maximum = 10_000_000, ThousandsSeparator = true };
    private readonly DateTimePicker dtpPrazo = new() { Width = 120, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddMonths(6) };
    private readonly Label lblErro = Ui.Texto("", 9, cor: Ui.Vermelho);
    private readonly FlowLayoutPanel lista = new()
    {
        Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
        AutoScroll = true, Padding = new Padding(0, 8, 0, 0)
    };

    public TelaMetas()
    {
        BackColor = Ui.Fundo;
        Padding = new Padding(28, 20, 28, 16);

        var btnCriar = new Button { Text = "Criar meta", AutoSize = true, Margin = new Padding(0, 20, 6, 0) };
        btnCriar.Click += (s, e) => Criar();
        txtNome.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Criar(); } };
        lblErro.Margin = new Padding(0, 24, 0, 0);

        var form = new FlowLayoutPanel
        {
            AutoSize = true, BackColor = Color.White, Padding = new Padding(12, 10, 12, 6),
            Margin = new Padding(0, 12, 0, 8), MaximumSize = new Size(820, 0)
        };
        form.Controls.Add(Campos.ComRotulo("Meta", txtNome));
        form.Controls.Add(Campos.ComRotulo("Valor da meta (R$)", numAlvo));
        form.Controls.Add(Campos.ComRotulo("Até quando", dtpPrazo));
        form.Controls.AddRange(new Control[] { btnCriar, lblErro });

        var topo = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        topo.Controls.AddRange(new Control[]
        {
            Ui.Titulo("Metas de economia"),
            Ui.Texto("Ex.: \"Viagem: R$ 2.000 até julho\". Clique em Guardar sempre que separar um dinheiro para ela.", 10, cor: Ui.TextoSuave),
            form
        });

        // A ordem importa: Fill primeiro
        Controls.Add(lista);
        Controls.Add(topo);
        Carregar();
    }

    private void Carregar()
    {
        Ui.Limpar(lista);
        var metas = MetaRepo.Listar();
        if (metas.Count == 0)
            lista.Controls.Add(Ui.Texto("Nenhuma meta ainda. Crie a primeira aqui em cima!", 10, cor: Ui.TextoSuave));
        foreach (var m in metas) lista.Controls.Add(CartaoMeta(m));
    }

    // Um cartão por meta: progresso, quanto falta, quanto guardar por mês e botões
    private Control CartaoMeta(Meta m)
    {
        var hoje = DateTime.Today;
        decimal falta = Math.Max(0, m.Alvo - m.Guardado);
        decimal pct = m.Alvo > 0 ? Math.Min(1, m.Guardado / m.Alvo) : 0;

        var card = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true,
            BackColor = Color.White, Padding = new Padding(14, 10, 14, 10),
            Margin = new Padding(0, 0, 0, 10), MinimumSize = new Size(480, 0)
        };
        card.Controls.Add(Ui.Texto(m.Nome, 12, negrito: true));
        card.Controls.Add(Ui.Texto($"{Ui.Dinheiro(m.Guardado)} de {Ui.Dinheiro(m.Alvo)}  ({pct.ToString("P0", Ui.BR)})", 10, cor: Ui.TextoSuave));

        const int largura = 440;
        var trilho = new Panel { Size = new Size(largura, 10), BackColor = Ui.TrilhoBarra, Margin = new Padding(0, 6, 0, 6) };
        trilho.Controls.Add(new Panel
        {
            Size = new Size((int)(largura * pct), 10),
            BackColor = falta == 0 ? Ui.Verde : Color.FromArgb(55, 138, 221)
        });
        card.Controls.Add(trilho);

        string info;
        if (falta == 0)
            info = "Meta alcançada! Parabéns.";
        else if (m.Prazo.Date < hoje)
            info = $"O prazo ({m.Prazo:dd/MM/yyyy}) já passou. Faltam {Ui.Dinheiro(falta)}.";
        else
        {
            int meses = Math.Max(1, (m.Prazo.Year - hoje.Year) * 12 + m.Prazo.Month - hoje.Month);
            decimal porMes = Math.Ceiling(falta / meses * 100) / 100;   // arredonda para cima: não falta centavo
            info = $"Faltam {Ui.Dinheiro(falta)}. Guardando {Ui.Dinheiro(porMes)} por mês, você chega lá até {m.Prazo:MM/yyyy}.";
        }
        card.Controls.Add(Ui.Texto(info, 10, cor: falta == 0 ? Ui.Verde : null));

        var guardar = new Button { Text = "Guardar", AutoSize = true };
        var retirar = new Button { Text = "Retirar", AutoSize = true };
        var excluir = new Button { Text = "Excluir", AutoSize = true };
        guardar.Click += (s, e) => Movimentar(m, +1);
        retirar.Click += (s, e) => Movimentar(m, -1);
        excluir.Click += (s, e) => Excluir(m);
        var botoes = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 6, 0, 0) };
        botoes.Controls.AddRange(new Control[] { guardar, retirar, excluir });
        card.Controls.Add(botoes);
        return card;
    }

    private void Criar()
    {
        string nome = txtNome.Text.Trim();
        if (nome == "") { Erro("Dê um nome para a meta.", txtNome); return; }
        if (numAlvo.Value <= 0) { Erro("O valor da meta precisa ser maior que zero.", numAlvo); return; }

        MetaRepo.Inserir(new Meta { Nome = nome, Alvo = numAlvo.Value, Guardado = 0, Prazo = dtpPrazo.Value.Date });
        txtNome.Clear();
        numAlvo.Value = 0;
        lblErro.Text = "";
        Carregar();
    }

    // sinal +1 = guardar, -1 = retirar
    private void Movimentar(Meta m, int sinal)
    {
        string pergunta = sinal > 0 ? $"Quanto você guardou para \"{m.Nome}\"?" : $"Quanto você retirou de \"{m.Nome}\"?";
        var valor = Ui.PedirValor(pergunta, 0);
        if (valor is null || valor <= 0) return;
        MetaRepo.Guardar(m.Id, sinal * valor.Value);
        BeginInvoke(new Action(Carregar));   // recarrega depois que o clique terminar
    }

    private void Excluir(Meta m)
    {
        var resposta = MessageBox.Show($"Excluir a meta \"{m.Nome}\"?", "Confirmar",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (resposta != DialogResult.Yes) return;
        MetaRepo.Excluir(m.Id);
        BeginInvoke(new Action(Carregar));
    }

    private void Erro(string mensagem, Control campo)
    {
        lblErro.Text = mensagem;
        campo.Focus();
    }
}