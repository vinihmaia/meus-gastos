using ControleGastos.Data;
using ControleGastos.Models;
using ControleGastos.Telas;

namespace ControleGastos.Servicos;

public enum StatusConta { Paga, Pendente, Atrasada, NaoPaga }

// Regras de vencimento das contas (usadas pela tela de Contas e pelos avisos)
public static class Vencimentos
{
    private const int AvisarMensal = 3;   // dias de antecedência do aviso
    private const int AvisarAnual = 7;    // contas do ano costumam ser maiores: avisa antes

    // Data do vencimento naquele mês (dia 31 em fevereiro vira o último dia do mês)
    public static DateTime Data(Conta c, int ano, int mes) =>
        new(ano, mes, Math.Min(c.DiaVencimento, DateTime.DaysInMonth(ano, mes)));

    public static StatusConta Status(Conta c, int ano, int mes)
    {
        if (ContaRepo.EstaPaga(c.Id, Sql.MesRef(ano, mes))) return StatusConta.Paga;
        var hoje = DateTime.Today;
        bool mesPassado = ano < hoje.Year || (ano == hoje.Year && mes < hoje.Month);
        if (mesPassado) return StatusConta.NaoPaga;   // não dá para saber se a conta já existia naquela época
        return Data(c, ano, mes) < hoje ? StatusConta.Atrasada : StatusConta.Pendente;
    }

    public static string Texto(StatusConta s) => s switch
    {
        StatusConta.Paga => "Paga",
        StatusConta.Pendente => "Pendente",
        StatusConta.Atrasada => "Atrasada",
        _ => "Não paga"
    };

    // Ao abrir o programa: avisa contas atrasadas ou perto de vencer
    public static void MostrarAvisos(IWin32Window dono)
    {
        var hoje = DateTime.Today;
        var avisos = new List<string>();

        foreach (var c in ContaRepo.Listar())
        {
            foreach (var m in new[] { hoje, hoje.AddMonths(1) })   // este mês e o próximo
            {
                if (ContaRepo.EstaPaga(c.Id, Sql.MesRef(m.Year, m.Month))) continue;
                Avisar(avisos, c.Nome, c.Valor, (Data(c, m.Year, m.Month) - hoje).Days, AvisarMensal);
            }
        }
        foreach (var a in ContaAnualRepo.Listar().Where(a => !a.Paga))
            Avisar(avisos, a.Nome, a.Valor, (a.Vencimento - hoje).Days, AvisarAnual);

        if (avisos.Count > 0)
            MessageBox.Show(dono, string.Join("\n", avisos), "Contas precisando de atenção",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private static void Avisar(List<string> avisos, string nome, decimal valor, int dias, int antecedencia)
    {
        if (dias < 0) avisos.Add($"• {nome} ({Ui.Dinheiro(valor)}) está ATRASADA há {-dias} dia(s)");
        else if (dias == 0) avisos.Add($"• {nome} ({Ui.Dinheiro(valor)}) vence HOJE");
        else if (dias <= antecedencia) avisos.Add($"• {nome} ({Ui.Dinheiro(valor)}) vence em {dias} dia(s)");
    }
}