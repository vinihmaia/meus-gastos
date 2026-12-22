using ControleGastos.Data;
using Microsoft.Data.Sqlite;

namespace ControleGastos.Servicos;

// Faz uma cópia do banco por dia, na subpasta "backups" da pasta dos dados
public static class BackupAutomatico
{
    private const int QuantosGuardar = 10;

    public static void Fazer()
    {
        using var origem = Db.Abrir();
        string pasta = Path.Combine(Path.GetDirectoryName(origem.DataSource)!, "backups");
        Directory.CreateDirectory(pasta);   // se já existir, não faz nada

        string arquivo = Path.Combine(pasta, $"auto-{DateTime.Today:yyyy-MM-dd}.db");
        if (File.Exists(arquivo)) return;   // o de hoje já foi feito

        // Copia com nome provisório e só renomeia no final:
        // se o PC desligar no meio, não sobra um backup pela metade com cara de bom
        string provisorio = arquivo + ".tmp";
        File.Delete(provisorio);
        string conexao = new SqliteConnectionStringBuilder { DataSource = provisorio, Pooling = false }.ToString();
        using (var destino = new SqliteConnection(conexao))
            origem.BackupDatabase(destino);
        File.Move(provisorio, arquivo);

        ApagarAntigos(pasta);
    }

    // A data no nome (ano-mês-dia) faz a ordem alfabética ser também a ordem do tempo
    private static void ApagarAntigos(string pasta)
    {
        var antigos = Directory.GetFiles(pasta, "auto-*.db")
            .OrderByDescending(f => f)
            .Skip(QuantosGuardar);
        foreach (var f in antigos) File.Delete(f);
    }
}