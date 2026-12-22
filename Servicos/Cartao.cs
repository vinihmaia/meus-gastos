using ControleGastos.Data;
using ControleGastos.Models;

namespace ControleGastos.Servicos;

// Uma fatura: quando começou, quando fecha e quando vence
public record Fatura(DateTime Inicio, DateTime Fechamento, DateTime Vencimento);

// Regras da fatura do cartão de crédito
public static class Cartao
{
    // Um dia do mês, sem passar do último dia (dia 31 em fevereiro vira 28 ou 29)
    private static DateTime Dia(DateTime mes, int dia) =>
        new(mes.Year, mes.Month, Math.Min(dia, DateTime.DaysInMonth(mes.Year, mes.Month)));

    // A fatura "aberta" hoje: as compras novas entram nela
    public static Fatura FaturaAtual(DateTime hoje)
    {
        int diaFecha = ConfigRepo.DiaFechamentoCartao;
        var fechamento = Dia(hoje, diaFecha);
        if (hoje > fechamento) fechamento = Dia(hoje.AddMonths(1), diaFecha);   // já fechou: vale a do mês que vem
        return Montar(fechamento);
    }

    // A última fatura que fechou, se ainda não passou do vencimento. Senão, devolve null.
    public static Fatura? FaturaFechada(DateTime hoje)
    {
        var fechamento = Dia(FaturaAtual(hoje).Fechamento.AddMonths(-1), ConfigRepo.DiaFechamentoCartao);
        var fatura = Montar(fechamento);
        return fatura.Vencimento >= hoje ? fatura : null;
    }

    // A partir do fechamento, calcula o início e o vencimento
    private static Fatura Montar(DateTime fechamento)
    {
        int diaFecha = ConfigRepo.DiaFechamentoCartao;
        int diaVence = ConfigRepo.DiaVencimentoCartao;

        var inicio = Dia(fechamento.AddMonths(-1), diaFecha).AddDays(1);   // dia seguinte ao fechamento anterior
        var vencimento = Dia(fechamento, diaVence);
        if (vencimento <= fechamento) vencimento = Dia(fechamento.AddMonths(1), diaVence);   // sempre vence depois de fechar
        return new Fatura(inicio, fechamento, vencimento);
    }

    // Soma das compras no crédito dentro do período da fatura
    public static decimal Total(DateTime inicio, DateTime fechamento) =>
        LancamentoRepo.Listar()
            .Where(l => l.Forma == FormaPagamento.Credito && l.Data >= inicio && l.Data <= fechamento)
            .Sum(l => l.Valor);
}