using ControleGastos.Data;
using ControleGastos.Models;

namespace ControleGastos.Telas;

public class TelaGraficos : UserControl
{
    private DateTime mesAtual = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private readonly Label lblMes = Ui.Texto("", 11, negrito: true);
    private readonly FlowLayoutPanel pilha = new()
    {
        Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true
    };

    public TelaGraficos()
    {
        BackColor = Ui.Fundo;
        Padding = new Padding(28, 20, 28, 16);

        var anterior = new Button { Text = "‹", Width = 34 };
        var proximo = new Button { Text = "›", Width = 34 };
        anterior.Click += (s, e) => { mesAtual = mesAtual.AddMonths(-1); Montar(); };
        proximo.Click += (s, e) => { mesAtual = mesAtual.AddMonths(1); Montar(); };
        lblMes.Margin = new Padding(8, 6, 8, 0);
        var linhaMes = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 8, 0, 0) };
        linhaMes.Controls.AddRange(new Control[] { anterior, lblMes, proximo });

        var topo = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        topo.Controls.AddRange(new Control[] { Ui.Titulo("Gráficos"), linhaMes });

        // A ordem importa: Fill primeiro
        Controls.Add(pilha);
        Controls.Add(topo);
        Montar();
    }

    private void Montar()
    {
        string nomeMes = mesAtual.ToString("MMMM 'de' yyyy", Ui.BR);
        lblMes.Text = char.ToUpper(nomeMes[0]) + nomeMes[1..];
        Ui.Limpar(pilha);

        var categorias = CategoriaRepo.Listar().ToDictionary(c => c.Id);
        var doMes = LancamentoRepo.Listar(mesAtual.Year, mesAtual.Month);

        // ----- Rosca: gastos por categoria no mês -----
        var pizza = new GraficoPizza { Size = new Size(430, 260) };
        pizza.Fatias.AddRange(doMes
            .GroupBy(l => l.CategoriaId)
            .Select(g =>
            {
                var c = categorias.GetValueOrDefault(g.Key);
                return (Nome: c?.Nome ?? "Outros", Valor: g.Sum(l => l.Valor), Cor: c is null ? Color.Gray : Ui.Cor(c.Cor));
            })
            .OrderByDescending(f => f.Valor));

        // ----- Barras: gasto total dos últimos 6 meses (o mês escolhido em destaque) -----
        var barras = new GraficoBarras { Size = new Size(430, 260) };
        for (int i = 5; i >= 0; i--)
        {
            var m = mesAtual.AddMonths(-i);
            string rotulo = m.ToString("MMM", Ui.BR).TrimEnd('.');   // "dez." vira "dez"
            barras.Barras.Add((rotulo, LancamentoRepo.TotalDoMes(m.Year, m.Month), i == 0));
        }

        var linha = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 12, 0, 0), MaximumSize = new Size(960, 0) };
        linha.Controls.Add(Cartao("Gastos por categoria", pizza));
        linha.Controls.Add(Cartao("Gasto total nos últimos 6 meses", barras));
        pilha.Controls.Add(linha);

        // ----- Comparativo com o mês anterior -----
        pilha.Controls.Add(Comparativo(categorias, doMes));
    }

    private static Control Cartao(string titulo, Control conteudo)
    {
        var c = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true,
            BackColor = Color.White, Padding = new Padding(12), Margin = new Padding(0, 0, 12, 12)
        };
        c.Controls.Add(Ui.Texto(titulo, 11, negrito: true));
        c.Controls.Add(conteudo);
        return c;
    }

    // Compara com o mês anterior. Se o mês ainda não acabou, compara só até o mesmo dia
    // (ex.: 1 a 19/dez contra 1 a 19/nov). Senão a comparação seria injusta.
    private Control Comparativo(Dictionary<int, Categoria> categorias, List<Lancamento> doMes)
    {
        var hoje = DateTime.Today;
        bool emAndamento = mesAtual.Year == hoje.Year && mesAtual.Month == hoje.Month;
        int ateDia = emAndamento ? hoje.Day : 31;
        var mesAnterior = mesAtual.AddMonths(-1);

        var atual = doMes.Where(l => l.Data.Day <= ateDia).ToList();
        var passado = LancamentoRepo.Listar(mesAnterior.Year, mesAnterior.Month).Where(l => l.Data.Day <= ateDia).ToList();
        decimal totalAtual = atual.Sum(l => l.Valor);
        decimal totalPassado = passado.Sum(l => l.Valor);

        var card = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true,
            BackColor = Color.White, Padding = new Padding(14, 10, 14, 12), Margin = new Padding(0, 0, 0, 12)
        };
        card.Controls.Add(Ui.Texto("Comparativo com o mês anterior", 11, negrito: true));
        card.Controls.Add(Ui.Texto(emAndamento
            ? $"Comparando do dia 1 ao dia {ateDia} de cada mês, já que este mês ainda não acabou."
            : "Comparando os meses inteiros.", 9, cor: Ui.TextoSuave));
        card.Controls.Add(Ui.Texto(Frase("No total", totalAtual, totalPassado), 11, negrito: true,
            cor: CorVariacao(totalAtual, totalPassado)));

        // As 5 categorias que mais mudaram (para mais ou para menos)
        var ids = atual.Select(l => l.CategoriaId).Union(passado.Select(l => l.CategoriaId)).ToList();
        var variacoes = ids
            .Select(id => (
                Nome: categorias.GetValueOrDefault(id)?.Nome ?? "Outros",
                Agora: atual.Where(l => l.CategoriaId == id).Sum(l => l.Valor),
                Antes: passado.Where(l => l.CategoriaId == id).Sum(l => l.Valor)))
            .OrderByDescending(v => Math.Abs(v.Agora - v.Antes))
            .Take(5);
        foreach (var v in variacoes)
            card.Controls.Add(Ui.Texto(Frase(v.Nome, v.Agora, v.Antes), 10, cor: CorVariacao(v.Agora, v.Antes)));
        if (ids.Count == 0)
            card.Controls.Add(Ui.Texto("Sem gastos para comparar.", 10, cor: Ui.TextoSuave));
        return card;
    }

    // "Alimentação: R$ 503,20 agora, contra R$ 426,00 no mês passado (subiu 18%)"
    private static string Frase(string nome, decimal agora, decimal antes)
    {
        string comparacao;
        if (antes == 0) comparacao = agora == 0 ? "igual" : "novo este mês";
        else
        {
            decimal pct = (agora - antes) / antes;
            comparacao = pct == 0 ? "igual"
                : pct > 0 ? $"subiu {pct.ToString("P0", Ui.BR)}"
                : $"caiu {(-pct).ToString("P0", Ui.BR)}";
        }
        return $"{nome}: {Ui.Dinheiro(agora)} agora, contra {Ui.Dinheiro(antes)} no mês passado ({comparacao})";
    }

    // Gastar mais = vermelho; gastar menos = verde
    private static Color CorVariacao(decimal agora, decimal antes) =>
        agora > antes ? Ui.Vermelho : agora < antes ? Ui.Verde : Ui.TextoNormal;
}