using Microsoft.Data.Sqlite;

namespace ControleGastos.Data;

public static class Db
{
    private static readonly string Pasta = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ControleGastos");
    private static readonly string Caminho = Path.Combine(Pasta, "gastos_v2.db");

    // Abre uma conexão com as chaves estrangeiras ligadas
    public static SqliteConnection Abrir()
    {
        Directory.CreateDirectory(Pasta);
        var con = new SqliteConnection($"Data Source={Caminho};Foreign Keys=True");
        con.Open();
        return con;
    }

    public static void CriarTabelas()
    {
        using var con = Abrir();
        using var cmd = con.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS Categorias (
                Id             INTEGER PRIMARY KEY AUTOINCREMENT,
                Nome           TEXT    NOT NULL UNIQUE COLLATE NOCASE,
                Cor            TEXT    NOT NULL,
                LimiteCentavos INTEGER NOT NULL DEFAULT 0
            );
            CREATE TABLE IF NOT EXISTS Contas (
                Id            INTEGER PRIMARY KEY AUTOINCREMENT,
                Nome          TEXT    NOT NULL,
                Centavos      INTEGER NOT NULL,
                DiaVencimento INTEGER NOT NULL CHECK (DiaVencimento BETWEEN 1 AND 31),
                CategoriaId   INTEGER NOT NULL REFERENCES Categorias(Id)
            );
            CREATE TABLE IF NOT EXISTS Lancamentos (
                Id            INTEGER PRIMARY KEY AUTOINCREMENT,
                Descricao     TEXT    NOT NULL,
                Centavos      INTEGER NOT NULL,
                Data          TEXT    NOT NULL,
                CategoriaId   INTEGER NOT NULL REFERENCES Categorias(Id),
                Forma         INTEGER NOT NULL DEFAULT 0,
                ContaId       INTEGER REFERENCES Contas(Id) ON DELETE SET NULL,
                MesReferencia TEXT,
                GrupoParcela  TEXT,
                Parcela       INTEGER NOT NULL DEFAULT 0,
                TotalParcelas INTEGER NOT NULL DEFAULT 0
            );
            CREATE TABLE IF NOT EXISTS Rendas (
                Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                Descricao TEXT    NOT NULL,
                Centavos  INTEGER NOT NULL,
                Data      TEXT    NOT NULL,
                Tipo      TEXT    NOT NULL
            );
            CREATE TABLE IF NOT EXISTS Metas (
                Id               INTEGER PRIMARY KEY AUTOINCREMENT,
                Nome             TEXT    NOT NULL,
                AlvoCentavos     INTEGER NOT NULL,
                GuardadoCentavos INTEGER NOT NULL DEFAULT 0,
                Prazo            TEXT    NOT NULL
            );
            CREATE TABLE IF NOT EXISTS Config (
                Chave TEXT PRIMARY KEY,
                Valor TEXT NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();
        CriarDadosIniciais(con);
    }

    // Só na primeira vez: cria categorias padrão e configurações
    private static void CriarDadosIniciais(SqliteConnection con)
    {
        using var contar = con.CreateCommand();
        contar.CommandText = "SELECT COUNT(*) FROM Categorias;";
        if (Convert.ToInt64(contar.ExecuteScalar()) > 0) return;

        var padrao = new (string Nome, string Cor)[]
        {
            ("Alimentação", "#1D9E75"), ("Transporte", "#378ADD"), ("Moradia", "#7F77DD"),
            ("Lazer", "#D85A30"), ("Educação", "#BA7517"), ("Serviços", "#D4537E"), ("Outros", "#878787")
        };
        foreach (var (nome, cor) in padrao)
        {
            using var ins = con.CreateCommand();
            ins.CommandText = "INSERT INTO Categorias (Nome, Cor) VALUES ($n, $c);";
            ins.Parameters.AddWithValue("$n", nome);
            ins.Parameters.AddWithValue("$c", cor);
            ins.ExecuteNonQuery();
        }

        using var cfg = con.CreateCommand();
        cfg.CommandText = """
            INSERT OR IGNORE INTO Config (Chave, Valor) VALUES
            ('Salario', '0'), ('DiaSalario', '5'),
            ('DiaFechamentoCartao', '25'), ('DiaVencimentoCartao', '5');
            """;
        cfg.ExecuteNonQuery();
    }
}
