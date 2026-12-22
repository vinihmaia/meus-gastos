using ControleGastos.Data;
using ControleGastos.Models;

namespace ControleGastos.Servicos;

// Quanto dá para gastar por dia, e até qual pagamento esse ritmo precisa durar
public record RitmoDiario(decimal PorDia, DateTime Ate, int Dias);

public static class Orcamento
{
    // Conta a partir do último salário. Com adiantamento, testa dois prazos
    // (até o adiantamento e até o próximo salário) e fica com o menor valor.
    public static RitmoDiario PorDia(RegrasPagamento r, DateTime hoje)
    {
        var salarios = new List<Pagamento>();
        var pagamentos = new List<Pagamento>();
        var mesAtual = new DateTime(hoje.Year, hoje.Month, 1);
        for (int i = -2; i <= 2; i++)   // dois meses para trás e dois para a frente
        {
            var m = mesAtual.AddMonths(i);
            salarios.Add(Pagamentos.Salario(r, m.Year, m.Month));
            if (r.TemAdiantamento) pagamentos.Add(Pagamentos.Adiantamento(r, m.Year, m.Month));
        }
        pagamentos.AddRange(salarios);

        var inicio = salarios.Where(p => p.Real <= hoje).Max(p => p.Real);          // último salário que caiu
        var proximoSalario = salarios.Where(p => p.Real > hoje).Min(p => p.Real);

        decimal extras = ExtrasRecebidas(inicio, hoje);
        var lancamentos = LancamentoRepo.Listar().Where(l => l.Data >= inicio).ToList();
        var contas = ContaRepo.Listar();
        var anuais = ContaAnualRepo.Listar().Where(a => !a.Paga).ToList();

        var prazos = pagamentos.Select(p => p.Real)
            .Where(d => d > hoje && d <= proximoSalario)
            .Distinct().OrderBy(d => d);

        RitmoDiario? menor = null;
        foreach (var fim in prazos)
        {
            decimal entra = extras + pagamentos.Where(p => p.Real >= inicio && p.Real < fim).Sum(p => p.Valor);
            decimal sai = lancamentos.Where(l => l.Data < fim).Sum(l => l.Valor)   // inclui parcelas futuras
                        + ContasNaoPagas(contas, hoje, fim)
                        + anuais.Where(a => a.Vencimento < fim).Sum(a => a.Valor);
            int dias = (fim - hoje).Days;
            decimal porDia = Math.Max(0, (entra - sai) / dias);
            if (menor is null || porDia < menor.PorDia) menor = new RitmoDiario(porDia, fim, dias);
        }
        return menor!;   // sempre existe: o próximo salário é um dos prazos
    }

    // Rendas extras que já caíram desde o último salário
    private static decimal ExtrasRecebidas(DateTime inicio, DateTime hoje)
    {
        decimal total = 0;
        for (var m = new DateTime(inicio.Year, inicio.Month, 1); m <= hoje; m = m.AddMonths(1))
            total += RendaRepo.ListarDoMes(m.Year, m.Month)
                .Where(x => x.Data.Date >= inicio && x.Data.Date <= hoje)
                .Sum(x => x.Valor);
        return total;
    }

    // Contas mensais em aberto (deste mês em diante) que vencem antes do prazo
    private static decimal ContasNaoPagas(List<Conta> contas, DateTime hoje, DateTime fim)
    {
        decimal total = 0;
        for (var m = new DateTime(hoje.Year, hoje.Month, 1); m < fim; m = m.AddMonths(1))
            foreach (var c in contas)
                if (Vencimentos.Data(c, m.Year, m.Month) < fim && !ContaRepo.EstaPaga(c.Id, Sql.MesRef(m.Year, m.Month)))
                    total += c.Valor;
        return total;
    }
}