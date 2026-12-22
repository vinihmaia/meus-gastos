using System.Globalization;
using Microsoft.Data.Sqlite;

namespace ControleGastos.Data;

// Atalhos para não repetir o mesmo código de banco em todo lugar
public static class Sql
{
    // INSERT, UPDATE ou DELETE. Devolve quantas linhas foram afetadas.
    public static int Executar(string sql, params (string Nome, object? Valor)[] parametros)
    {
        using var con = Db.Abrir();
        using var cmd = Criar(con, sql, parametros);
        return cmd.ExecuteNonQuery();
    }

    // INSERT que devolve o Id gerado pelo banco
    public static int Inserir(string sql, params (string Nome, object? Valor)[] parametros)
    {
        using var con = Db.Abrir();
        using var cmd = Criar(con, sql.TrimEnd(' ', ';') + "; SELECT last_insert_rowid();", parametros);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    // SELECT que transforma cada linha num objeto
    public static List<T> Listar<T>(string sql, Func<SqliteDataReader, T> converter,
                                    params (string Nome, object? Valor)[] parametros)
    {
        var lista = new List<T>();
        using var con = Db.Abrir();
        using var cmd = Criar(con, sql, parametros);
        using var leitor = cmd.ExecuteReader();
        while (leitor.Read()) lista.Add(converter(leitor));
        return lista;
    }

    // SELECT que devolve um valor só (uma soma, uma contagem...)
    public static object? Valor(string sql, params (string Nome, object? Valor)[] parametros)
    {
        using var con = Db.Abrir();
        using var cmd = Criar(con, sql, parametros);
        return cmd.ExecuteScalar();
    }

    private static SqliteCommand Criar(SqliteConnection con, string sql, (string Nome, object? Valor)[] parametros)
    {
        var cmd = con.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (nome, valor) in parametros)
            cmd.Parameters.AddWithValue(nome, valor ?? DBNull.Value);   // null vira "vazio" no banco
        return cmd;
    }

    // Conversões entre o C# e o banco
    public static long Centavos(decimal reais) => (long)Math.Round(reais * 100);
    public static decimal Reais(long centavos) => centavos / 100m;
    public static string DataParaTexto(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public static DateTime TextoParaData(string s) => DateTime.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    public static string MesRef(int ano, int mes) => $"{ano:0000}-{mes:00}";   // ex.: "2026-12"
}