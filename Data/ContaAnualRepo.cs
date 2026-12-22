using System.Globalization;
using ControleGastos.Models;
using Microsoft.Data.Sqlite;

namespace ControleGastos.Data;

// Uma conta com data marcada: IPVA, IPTU, seguro, material escolar...
public class ContaAnual
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public decimal Valor { get; set; }
    public DateTime Vencimento { get; set; }
    public int CategoriaId { get; set; }
    public bool Repete { get; set; }          // ao pagar, já cria a do ano que vem
    public string Recibo { get; set; } = "";  // código que liga a conta ao lançamento do pagamento
    public bool Paga { get; set; }            // calculado: existe um lançamento com esse recibo?
}

public static class ContaAnualRepo
{
    // Abre o banco e garante que a tabela existe (se já existir, não faz nada)
    private static SqliteConnection Abrir()
    {
        var con = Db.Abrir();
        using var cmd = con.CreateCommand();
        cmd.CommandText =
            "CREATE TABLE IF NOT EXISTS ContasAnuais (" +
            "Id INTEGER PRIMARY KEY AUTOINCREMENT, Nome TEXT NOT NULL, Valor INTEGER NOT NULL, " +
            "Vencimento TEXT NOT NULL, CategoriaId INTEGER NOT NULL, Repete INTEGER NOT NULL, Recibo TEXT NOT NULL)";
        cmd.ExecuteNonQuery();
        return con;
    }

    public static List<ContaAnual> Listar()
    {
        var recibos = LancamentoRepo.Listar()
            .Where(l => l.GrupoParcela != null)
            .Select(l => l.GrupoParcela!)
            .ToHashSet();

        var lista = new List<ContaAnual>();
        using var con = Abrir();
        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT Id, Nome, Valor, Vencimento, CategoriaId, Repete, Recibo FROM ContasAnuais ORDER BY Vencimento, Nome";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            string recibo = r.GetString(6);
            lista.Add(new ContaAnual
            {
                Id = r.GetInt32(0),
                Nome = r.GetString(1),
                Valor = Sql.Reais(r.GetInt64(2)),
                Vencimento = DateTime.ParseExact(r.GetString(3), "yyyy-MM-dd", CultureInfo.InvariantCulture),
                CategoriaId = r.GetInt32(4),
                Repete = r.GetInt64(5) == 1,
                Recibo = recibo,
                Paga = recibos.Contains(recibo)
            });
        }
        return lista;
    }

    public static void Inserir(ContaAnual c)
    {
        c.Recibo = "anual-" + Guid.NewGuid();   // código único
        using var con = Abrir();
        using var cmd = con.CreateCommand();
        cmd.CommandText = "INSERT INTO ContasAnuais (Nome, Valor, Vencimento, CategoriaId, Repete, Recibo) " +
                          "VALUES ($nome, $valor, $vence, $categoria, $repete, $recibo)";
        Preencher(cmd, c);
        cmd.Parameters.AddWithValue("$recibo", c.Recibo);
        cmd.ExecuteNonQuery();
    }

    public static void Atualizar(ContaAnual c)
    {
        using var con = Abrir();
        using var cmd = con.CreateCommand();
        cmd.CommandText = "UPDATE ContasAnuais SET Nome = $nome, Valor = $valor, Vencimento = $vence, " +
                          "CategoriaId = $categoria, Repete = $repete WHERE Id = $id";
        Preencher(cmd, c);
        cmd.Parameters.AddWithValue("$id", c.Id);
        cmd.ExecuteNonQuery();
    }

    private static void Preencher(SqliteCommand cmd, ContaAnual c)
    {
        cmd.Parameters.AddWithValue("$nome", c.Nome);
        cmd.Parameters.AddWithValue("$valor", Sql.Centavos(c.Valor));
        cmd.Parameters.AddWithValue("$vence", c.Vencimento.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$categoria", c.CategoriaId);
        cmd.Parameters.AddWithValue("$repete", c.Repete ? 1 : 0);
    }

    // Apaga só a conta. Se já foi paga, o lançamento do pagamento continua.
    public static void Excluir(int id)
    {
        using var con = Abrir();
        using var cmd = con.CreateCommand();
        cmd.CommandText = "DELETE FROM ContasAnuais WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    // Cria o lançamento do pagamento e, se a conta se repete, já deixa pronta a do ano que vem
    public static void MarcarPaga(ContaAnual c, FormaPagamento forma)
    {
        if (c.Paga) return;
        LancamentoRepo.Inserir(new Lancamento
        {
            Descricao = c.Nome, Valor = c.Valor, Data = DateTime.Today, CategoriaId = c.CategoriaId,
            Forma = forma, GrupoParcela = c.Recibo, Parcela = 1, TotalParcelas = 1
        });

        if (!c.Repete) return;
        var proximo = c.Vencimento.AddYears(1);
        if (Listar().Any(x => x.Nome == c.Nome && x.Vencimento == proximo)) return;   // já existe
        Inserir(new ContaAnual
        {
            Nome = c.Nome, Valor = c.Valor, Vencimento = proximo, CategoriaId = c.CategoriaId, Repete = true
        });
    }

    // Apaga o lançamento do pagamento, e a conta volta a ficar pendente
    public static void DesmarcarPaga(ContaAnual c)
    {
        if (c.Paga) LancamentoRepo.ExcluirGrupo(c.Recibo);
    }
}