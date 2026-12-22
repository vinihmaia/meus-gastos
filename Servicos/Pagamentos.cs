using ControleGastos.Data;

namespace ControleGastos.Servicos;

// Como o salário e o adiantamento caem (fica salvo na tabela Config)
public record RegrasPagamento(
    decimal Salario, bool PorDiaUtil, int NumeroSalario,
    bool TemAdiantamento, decimal Adiantamento, int DiaAdiantamento, bool SabadoConta)
{
    public decimal RendaMensal => Salario + (TemAdiantamento ? Adiantamento : 0);
}

// Um pagamento: a data "no papel" (Prevista) e a data em que cai de verdade (Real)
public record Pagamento(string Nome, decimal Valor, DateTime Prevista, DateTime Real)
{
    public bool FoiAntecipado => Real != Prevista;
}

public static class Pagamentos
{
    // ----- Ler e salvar as regras -----
    public static RegrasPagamento Atuais() => new(
        ConfigRepo.Salario,
        ConfigRepo.Ler("SalarioModo", "DiaUtil") == "DiaUtil",
        int.Parse(ConfigRepo.Ler("SalarioNumero", "5")),
        ConfigRepo.Ler("TemAdiantamento", "Não") == "Sim",
        Sql.Reais(long.Parse(ConfigRepo.Ler("Adiantamento", "0"))),
        int.Parse(ConfigRepo.Ler("DiaAdiantamento", "20")),
        ConfigRepo.Ler("SabadoConta", "Sim") == "Sim");

    public static void Salvar(RegrasPagamento r)
    {
        ConfigRepo.Salario = r.Salario;
        ConfigRepo.Salvar("SalarioModo", r.PorDiaUtil ? "DiaUtil" : "DiaFixo");
        ConfigRepo.Salvar("SalarioNumero", r.NumeroSalario.ToString());
        ConfigRepo.Salvar("TemAdiantamento", r.TemAdiantamento ? "Sim" : "Não");
        ConfigRepo.Salvar("Adiantamento", Sql.Centavos(r.Adiantamento).ToString());
        ConfigRepo.Salvar("DiaAdiantamento", r.DiaAdiantamento.ToString());
        ConfigRepo.Salvar("SabadoConta", r.SabadoConta ? "Sim" : "Não");
    }

    // ----- Datas de pagamento -----
    public static Pagamento Salario(RegrasPagamento r, int ano, int mes)
    {
        DateTime prevista;
        if (r.PorDiaUtil)
        {
            // Conta os dias úteis a partir do dia 1 até chegar no N-ésimo (ex.: 5º dia útil)
            prevista = new DateTime(ano, mes, 1);
            int contados = EhDiaUtil(prevista, r.SabadoConta) ? 1 : 0;
            while (contados < r.NumeroSalario)
            {
                prevista = prevista.AddDays(1);
                if (EhDiaUtil(prevista, r.SabadoConta)) contados++;
            }
        }
        else prevista = DiaDoMes(ano, mes, r.NumeroSalario);
        return new Pagamento("Salário", r.Salario, prevista, Antecipar(prevista));
    }

    public static Pagamento Adiantamento(RegrasPagamento r, int ano, int mes)
    {
        var prevista = DiaDoMes(ano, mes, r.DiaAdiantamento);
        return new Pagamento("Adiantamento", r.Adiantamento, prevista, Antecipar(prevista));
    }

    // Os próximos pagamentos a partir de hoje (inclusive), em ordem de data
    public static List<Pagamento> Proximos(RegrasPagamento r, DateTime hoje, int quantos)
    {
        var todos = new List<Pagamento>();
        for (int i = 0; i <= 2; i++)   // este mês e os dois seguintes
        {
            var m = hoje.AddMonths(i);
            todos.Add(Salario(r, m.Year, m.Month));
            if (r.TemAdiantamento) todos.Add(Adiantamento(r, m.Year, m.Month));
        }
        return todos.Where(p => p.Real >= hoje.Date).OrderBy(p => p.Real).Take(quantos).ToList();
    }

    // ----- Dias úteis -----
    // Domingo e feriado nunca são dias úteis. O sábado só conta se a regra mandar.
    public static bool EhDiaUtil(DateTime d, bool sabadoConta)
    {
        if (d.DayOfWeek == DayOfWeek.Sunday) return false;
        if (d.DayOfWeek == DayOfWeek.Saturday && !sabadoConta) return false;
        return !Feriados(d.Year).Contains(d.Date);
    }

    // Se cair em sábado, domingo ou feriado (banco fechado), volta para o dia útil anterior
    private static DateTime Antecipar(DateTime d)
    {
        while (!EhDiaUtil(d, sabadoConta: false)) d = d.AddDays(-1);
        return d;
    }

    private static DateTime DiaDoMes(int ano, int mes, int dia) =>
        new(ano, mes, Math.Min(dia, DateTime.DaysInMonth(ano, mes)));   // dia 31 em fevereiro vira o último dia

    // ----- Feriados -----
    private static readonly Dictionary<int, HashSet<DateTime>> cacheFeriados = new();

    // Os 10 feriados nacionais + Carnaval e Corpus Christi (dias sem banco no calendário financeiro).
    // Feriados da sua cidade ou estado não entram.
    public static HashSet<DateTime> Feriados(int ano)
    {
        if (cacheFeriados.TryGetValue(ano, out var prontos)) return prontos;   // já calculado: reaproveita
        var pascoa = Pascoa(ano);
        var feriados = new HashSet<DateTime>
        {
            new(ano, 1, 1),                              // Confraternização Universal
            pascoa.AddDays(-48), pascoa.AddDays(-47),    // Carnaval (segunda e terça)
            pascoa.AddDays(-2),                          // Sexta-feira Santa
            new(ano, 4, 21),                             // Tiradentes
            new(ano, 5, 1),                              // Dia do Trabalho
            pascoa.AddDays(60),                          // Corpus Christi
            new(ano, 9, 7),                              // Independência
            new(ano, 10, 12),                            // Nossa Senhora Aparecida
            new(ano, 11, 2),                             // Finados
            new(ano, 11, 15),                            // Proclamação da República
            new(ano, 11, 20),                            // Consciência Negra
            new(ano, 12, 25),                            // Natal
        };
        cacheFeriados[ano] = feriados;
        return feriados;
    }

    // Domingo de Páscoa (algoritmo de Meeus/Jones/Butcher): Carnaval, Sexta Santa e Corpus Christi dependem dele
    private static DateTime Pascoa(int ano)
    {
        int a = ano % 19, b = ano / 100, c = ano % 100, d = b / 4, e = b % 4;
        int f = (b + 8) / 25, g = (b - f + 1) / 3, h = (19 * a + b - d - g + 15) % 30;
        int i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7;
        int m = (a + 11 * h + 22 * l) / 451;
        int conta = h + l - 7 * m + 114;
        return new DateTime(ano, conta / 31, conta % 31 + 1);
    }
}