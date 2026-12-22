using System.Globalization;
using Microsoft.Data.Sqlite;
using ControleGastos.Models;

namespace ControleGastos.Data;

public class BancoDeDados
{
    private readonly string _conexao;

    public BancoDeDados()
    {
        // Guarda o arquivo numa pasta do usuário: C:\Users\VOCÊ\AppData\Local\ControleGastos
        string pasta = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ControleGastos");
        Directory.CreateDirectory(pasta);
        _conexao = $"Data Source={Path.Combine(pasta, "gastos.db")}";
        CriarTabela();
    }

    private void CriarTabela()
    {
        using var con = new SqliteConnection(_conexao);
        con.Open();
        var cmd = con.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS Transacoes (
                Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                Descricao TEXT    NOT NULL,
                Centavos  INTEGER NOT NULL,
                Categoria TEXT    NOT NULL,
                Tipo      TEXT    NOT NULL,
                Data      TEXT    NOT NULL
            );";
        cmd.ExecuteNonQuery();
    }

    public void Inserir(Transacao t)
    {
        using var con = new SqliteConnection(_conexao);
        con.Open();
        var cmd = con.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO Transacoes (Descricao, Centavos, Categoria, Tipo, Data)
            VALUES ($descricao, $centavos, $categoria, $tipo, $data);";
        cmd.Parameters.AddWithValue("$descricao", t.Descricao);
        cmd.Parameters.AddWithValue("$centavos", (long)Math.Round(t.Valor * 100));
        cmd.Parameters.AddWithValue("$categoria", t.Categoria);
        cmd.Parameters.AddWithValue("$tipo", t.Tipo);
        cmd.Parameters.AddWithValue("$data", t.Data.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        cmd.ExecuteNonQuery();
    }

    public List<Transacao> ListarTodas()
    {
        var lista = new List<Transacao>();
        using var con = new SqliteConnection(_conexao);
        con.Open();
        var cmd = con.CreateCommand();
        cmd.CommandText = @"SELECT Id, Descricao, Centavos, Categoria, Tipo, Data
                            FROM Transacoes ORDER BY Data DESC, Id DESC;";
        using var leitor = cmd.ExecuteReader();
        while (leitor.Read())
        {
            lista.Add(new Transacao
            {
                Id        = leitor.GetInt32(0),
                Descricao = leitor.GetString(1),
                Valor     = leitor.GetInt64(2) / 100m,
                Categoria = leitor.GetString(3),
                Tipo      = leitor.GetString(4),
                Data      = DateTime.ParseExact(leitor.GetString(5), "yyyy-MM-dd", CultureInfo.InvariantCulture)
            });
        }
        return lista;
    }

    public void Excluir(int id)
    {
        using var con = new SqliteConnection(_conexao);
        con.Open();
        var cmd = con.CreateCommand();
        cmd.CommandText = "DELETE FROM Transacoes WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }
}