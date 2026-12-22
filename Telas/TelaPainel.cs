using ControleGastos.Data;
using ControleGastos.Servicos;

namespace ControleGastos.Telas;

public class TelaPainel : UserControl
{
    public TelaPainel()
    {
        BackColor = Ui.Fundo;
        Montar();
    }

    // Monta (ou remonta) a tela inteira com os números do mês atual
    private void Montar()
    {
        Ui.Limpar(this);

        var hoje = DateTime.Today;
        int ano = hoje.Year, mes = hoje.Month;
        string mesRef = Sql.MesRef(ano, mes);
        var fimDoMes = new DateTime(ano, mes, DateTime.DaysInMonth(ano, mes));

        // ----- Os números -----
        var regras = Pagamentos.Atuais();
        var proximo = Pagamentos.Proximos(regras, hoje, 1).FirstOrDefault();

        decimal extras = RendaRepo.TotalDoMes(ano, mes);
        decimal gasto = LancamentoRepo.TotalDoMes(ano, mes);

        // Pendentes = contas mensais em aberto + contas do ano que vencem até o fim deste mês
        var anuais = ContaAnualRepo.Listar().Where(a => !a.Paga).ToList();
        var pendentes = ContaRepo.Listar()
            .Where(c => !ContaRepo.EstaPaga(c.Id, mesRef))
            .Select(c => (Nome: c.Nome, Valor: c.Valor, Vence: Vencimentos.Data(c, ano, mes)))
            .Concat(anuais.Where(a => a.Vencimento <= fimDoMes).Select(a => (Nome: a.Nome, Valor: a.Valor, Vence: a.Vencimento)))
            .OrderBy(p => p.Vence)
            .ToList();
        var chegando = anuais.Where(a => a.Vencimento > fimDoMes && a.Vencimento <= hoje.AddDays(60)).ToList();

        decimal aPagar = pendentes.Sum(p => p.Valor);
        decimal sobra = regras.RendaMensal + extras - gasto - aPagar;
        var ritmo = Orcamento.PorDia(regras, hoje);
        var aberta = Cartao.FaturaAtual(hoje);
        var fechada = Cartao.FaturaFechada(hoje);   // null se não há fatura esperando pagamento

        // ----- A tela: uma "pilha" de cima para baixo, com rolagem -----
        var pilha = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, AutoScroll = true, Padding = new Padding(28, 24, 28, 24)
        };
        Controls.Add(pilha);

        // ----- Saudação -----
        string primeiroNome = Perfil.PrimeiroNome;
        pilha.Controls.Add(Ui.Texto(primeiroNome == "" ? "Olá!" : $"Olá, {primeiroNome}!", 20, negrito: true));

        string data = hoje.ToString("dddd, d 'de' MMMM 'de' yyyy", Ui.BR);
        var linhaData = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
        linhaData.Controls.Add(Ui.Texto(char.ToUpper(data[0]) + data[1..], 10, cor: Ui.TextoSuave));
        var editarPerfil = new LinkLabel
        {
            Text = "Editar perfil", AutoSize = true, Font = Ui.CriarFonte(9.5f), Margin = new Padding(12, 3, 0, 0),
            LinkColor = Ui.Destaque, ActiveLinkColor = Ui.DestaqueEscuro
        };
        editarPerfil.LinkClicked += (s, e) =>
        {
            using var janela = new BoasVindas(primeiroAcesso: false);
            if (janela.ShowDialog(FindForm()) == DialogResult.OK) BeginInvoke(new Action(Montar));
        };
        linhaData.Controls.Add(editarPerfil);
        pilha.Controls.Add(linhaData);

        // ----- Atalho: vai direto para a tela de Lançamentos -----
        var novo = Ui.BotaoPrincipal("Novo lançamento", Icone.Adicionar);
        novo.Margin = new Padding(0, 14, 0, 4);
        novo.Click += (s, e) =>
        {
            if (FindForm() is Form1 janela) janela.BeginInvoke(new Action(() => janela.Abrir("Lançamentos")));
        };
        pilha.Controls.Add(novo);

        // ----- Renda do mês: salário + adiantamento -----
        var detalheRenda = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Margin = new Padding(0) };
        string composicao = regras.TemAdiantamento
            ? $"Salário {Ui.Dinheiro(regras.Salario)} + adiantamento {Ui.Dinheiro(regras.Adiantamento)}"
            : $"Salário {Ui.Dinheiro(regras.Salario)}";
        detalheRenda.Controls.Add(Ui.Texto(composicao, 9, cor: Ui.TextoSuave));
        var editarSalario = new LinkLabel
        {
            Text = "Editar salário e adiantamento", AutoSize = true, LinkColor = Ui.Destaque, ActiveLinkColor = Ui.DestaqueEscuro
        };
        editarSalario.LinkClicked += (s, e) =>
        {
            using var janela = new JanelaSalario();
            if (janela.ShowDialog(FindForm()) == DialogResult.OK) BeginInvoke(new Action(Montar));
        };
        detalheRenda.Controls.Add(editarSalario);

        // ----- Próximo pagamento -----
        string quando = proximo is null ? "—"
            : proximo.Real == hoje ? $"{proximo.Nome} · cai hoje"
            : $"{proximo.Nome} · {proximo.Real.ToString("ddd, dd/MM", Ui.BR)}" + (proximo.FoiAntecipado ? " (antecipado)" : "");

        // ----- Cartões -----
        var cartoes = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 14, 0, 8), MaximumSize = new Size(700, 0) };
        cartoes.Controls.Add(Ui.Cartao("Renda do mês", Ui.Dinheiro(regras.RendaMensal), extra: detalheRenda, icone: Icone.Salario));
        cartoes.Controls.Add(Ui.Cartao("Próximo pagamento", proximo is null ? "—" : Ui.Dinheiro(proximo.Valor),
            extra: Ui.Texto(quando, 9, cor: Ui.TextoSuave), icone: Icone.Contas));
        cartoes.Controls.Add(Ui.Cartao("Rendas extras do mês", Ui.Dinheiro(extras), icone: Icone.Rendas));
        cartoes.Controls.Add(Ui.Cartao("Gasto no mês", Ui.Dinheiro(gasto), icone: Icone.Lancamentos));
        cartoes.Controls.Add(Ui.Cartao($"Contas a pagar ({pendentes.Count})", Ui.Dinheiro(aPagar), icone: Icone.Contas));

        // Fatura que já fechou e espera pagamento: só aparece se tiver valor
        if (fechada != null)
        {
            decimal valorFechada = Cartao.Total(fechada.Inicio, fechada.Fechamento);
            if (valorFechada > 0)
            {
                string venceQuando = fechada.Vencimento == hoje ? "vence HOJE" : $"vence {fechada.Vencimento.ToString("dd/MM", Ui.BR)}";
                cartoes.Controls.Add(Ui.Cartao("Fatura fechada, a pagar", Ui.Dinheiro(valorFechada),
                    extra: Ui.Texto($"fechou {fechada.Fechamento.ToString("dd/MM", Ui.BR)}, {venceQuando}", 9, cor: Ui.TextoSuave),
                    icone: Icone.Fatura));
            }
        }
        cartoes.Controls.Add(Ui.Cartao("Fatura em aberto", Ui.Dinheiro(Cartao.Total(aberta.Inicio, aberta.Fechamento)),
            extra: Ui.Texto($"fecha {aberta.Fechamento.ToString("dd/MM", Ui.BR)}, vence {aberta.Vencimento.ToString("dd/MM", Ui.BR)}",
                9, cor: Ui.TextoSuave),
            icone: Icone.Fatura));

        cartoes.Controls.Add(Ui.Cartao("Sobra prevista do mês", Ui.Dinheiro(sobra), sobra >= 0 ? Ui.Verde : Ui.Vermelho, icone: Icone.Sobra));
        cartoes.Controls.Add(Ui.Cartao("Pode gastar por dia", Ui.Dinheiro(ritmo.PorDia),
            extra: Ui.Texto($"para durar até o pagamento de {ritmo.Ate.ToString("dd/MM", Ui.BR)} ({ritmo.Dias} dia(s))",
                9, cor: Ui.TextoSuave),
            icone: Icone.Relogio));
        pilha.Controls.Add(cartoes);

        // ----- Gastos por categoria -----
        pilha.Controls.Add(Ui.Secao("Gastos por categoria"));
        var porCategoria = LancamentoRepo.Listar(ano, mes)
            .GroupBy(l => l.CategoriaId)
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Valor));
        int mostradas = 0;
        foreach (var cat in CategoriaRepo.Listar())
        {
            decimal usado = porCategoria.GetValueOrDefault(cat.Id);
            if (usado == 0 && cat.Limite == 0) continue;   // sem gasto e sem limite: não mostra
            pilha.Controls.Add(Ui.BarraCategoria(cat, usado));
            mostradas++;
        }
        if (mostradas == 0)
            pilha.Controls.Add(Ui.Texto("Nenhum gasto lançado neste mês ainda.", 10, cor: Ui.TextoSuave));

        // ----- Contas ainda não pagas -----
        pilha.Controls.Add(Ui.Secao("Contas ainda não pagas"));
        if (pendentes.Count == 0)
            pilha.Controls.Add(Ui.Texto("Nenhuma conta pendente.", 10, cor: Ui.TextoSuave));
        foreach (var p in pendentes)
        {
            bool atrasada = p.Vence < hoje;
            string dia = p.Vence.ToString("dd/MM", Ui.BR);
            string situacao = atrasada ? $"ATRASADA (venceu {dia})" : p.Vence == hoje ? "vence HOJE" : $"vence {dia}";
            pilha.Controls.Add(Ui.Texto($"{p.Nome} — {Ui.Dinheiro(p.Valor)} — {situacao}", 10,
                cor: atrasada ? Ui.Vermelho : null));
        }

        // ----- Contas do ano que estão chegando: dá tempo de se preparar -----
        if (chegando.Count > 0)
        {
            pilha.Controls.Add(Ui.Secao($"Contas do ano nos próximos 60 dias: {Ui.Dinheiro(chegando.Sum(a => a.Valor))}"));
            foreach (var a in chegando)
                pilha.Controls.Add(Ui.Texto($"{a.Nome} — {Ui.Dinheiro(a.Valor)} — vence {a.Vencimento.ToString("dd/MM/yyyy", Ui.BR)}", 10));
        }
    }
}