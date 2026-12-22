using Microsoft.Data.Sqlite;
using ControleGastos.Models;

namespace ControleGastos.Data;

// Cada "Repo" é o balcão de uma tabela. (Em projetos grandes, cada um fica no seu próprio arquivo.)

public static class CategoriaRepo
{
    private static Categoria Ler(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0), Nome = r.GetString(1), Cor = r.GetString(2), Limite = Sql.Reais(r.GetInt64(3))
    };

    public static List<Categoria> Listar() =>
        Sql.Listar("SELECT Id, Nome, Cor, LimiteCentavos FROM Categorias ORDER BY Nome", Ler);

    // Devolve o Id criado, ou null se já existir uma categoria com esse nome
    public static int? Inserir(Categoria c)
    {
        try
        {
            return Sql.Inserir("INSERT INTO Categorias (Nome, Cor, LimiteCentavos) VALUES ($n, $c, $l)",
                ("$n", c.Nome), ("$c", c.Cor), ("$l", Sql.Centavos(c.Limite)));
        }
        catch (SqliteException e) when (e.SqliteErrorCode == 19) { return null; }
    }

    // Devolve false se o novo nome já existir em outra categoria
    public static bool Atualizar(Categoria c)
    {
        try
        {
            Sql.Executar("UPDATE Categorias SET Nome = $n, Cor = $c, LimiteCentavos = $l WHERE Id = $id",
                ("$n", c.Nome), ("$c", c.Cor), ("$l", Sql.Centavos(c.Limite)), ("$id", c.Id));
            return true;
        }
        catch (SqliteException e) when (e.SqliteErrorCode == 19) { return false; }
    }

    // Devolve false se a categoria estiver em uso (o banco bloqueia)
    public static bool Excluir(int id)
    {
        try
        {
            Sql.Executar("DELETE FROM Categorias WHERE Id = $id", ("$id", id));
            return true;
        }
        catch (SqliteException e) when (e.SqliteErrorCode == 19) { return false; }
    }
}

public static class LancamentoRepo
{
    private const string Colunas =
        "Id, Descricao, Centavos, Data, CategoriaId, Forma, ContaId, MesReferencia, GrupoParcela, Parcela, TotalParcelas";

    private static Lancamento Ler(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0),
        Descricao = r.GetString(1),
        Valor = Sql.Reais(r.GetInt64(2)),
        Data = Sql.TextoParaData(r.GetString(3)),
        CategoriaId = r.GetInt32(4),
        Forma = (FormaPagamento)r.GetInt32(5),
        ContaId = r.IsDBNull(6) ? null : r.GetInt32(6),
        MesReferencia = r.IsDBNull(7) ? null : r.GetString(7),
        GrupoParcela = r.IsDBNull(8) ? null : r.GetString(8),
        Parcela = r.GetInt32(9),
        TotalParcelas = r.GetInt32(10)
    };

    private static (string, object?)[] Parametros(Lancamento l) => new (string, object?)[]
    {
        ("$d", l.Descricao), ("$v", Sql.Centavos(l.Valor)), ("$dt", Sql.DataParaTexto(l.Data)),
        ("$c", l.CategoriaId), ("$f", (int)l.Forma), ("$conta", l.ContaId), ("$ref", l.MesReferencia),
        ("$g", l.GrupoParcela), ("$p", l.Parcela), ("$tp", l.TotalParcelas), ("$id", l.Id)
    };

    // Filtra por mês e por texto na descrição (os dois são opcionais)
    public static List<Lancamento> Listar(int? ano = null, int? mes = null, string? busca = null)
    {
        string filtroMes = ano.HasValue && mes.HasValue ? Sql.MesRef(ano.Value, mes.Value) + "-%" : "%";
        string filtroTexto = "%" + (busca ?? "").Trim() + "%";
        return Sql.Listar(
            $"SELECT {Colunas} FROM Lancamentos WHERE Data LIKE $m AND Descricao LIKE $t ORDER BY Data DESC, Id DESC",
            Ler, ("$m", filtroMes), ("$t", filtroTexto));
    }

    public static int Inserir(Lancamento l) =>
        Sql.Inserir("INSERT INTO Lancamentos (Descricao, Centavos, Data, CategoriaId, Forma, ContaId, MesReferencia, " +
                    "GrupoParcela, Parcela, TotalParcelas) VALUES ($d, $v, $dt, $c, $f, $conta, $ref, $g, $p, $tp)",
                    Parametros(l));

    public static void Atualizar(Lancamento l) =>
        Sql.Executar("UPDATE Lancamentos SET Descricao = $d, Centavos = $v, Data = $dt, CategoriaId = $c, Forma = $f, " +
                     "ContaId = $conta, MesReferencia = $ref, GrupoParcela = $g, Parcela = $p, TotalParcelas = $tp " +
                     "WHERE Id = $id", Parametros(l));

    public static void Excluir(int id) =>
        Sql.Executar("DELETE FROM Lancamentos WHERE Id = $id", ("$id", id));

    // Apaga todas as parcelas de uma mesma compra
    public static void ExcluirGrupo(string grupo) =>
        Sql.Executar("DELETE FROM Lancamentos WHERE GrupoParcela = $g", ("$g", grupo));

    public static decimal TotalDoMes(int ano, int mes) =>
        Sql.Reais(Convert.ToInt64(Sql.Valor(
            "SELECT COALESCE(SUM(Centavos), 0) FROM Lancamentos WHERE Data LIKE $m",
            ("$m", Sql.MesRef(ano, mes) + "-%"))));
}

public static class ContaRepo
{
    private static Conta Ler(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0), Nome = r.GetString(1), Valor = Sql.Reais(r.GetInt64(2)),
        DiaVencimento = r.GetInt32(3), CategoriaId = r.GetInt32(4)
    };

    public static List<Conta> Listar() =>
        Sql.Listar("SELECT Id, Nome, Centavos, DiaVencimento, CategoriaId FROM Contas ORDER BY DiaVencimento, Nome", Ler);

    public static int Inserir(Conta c) =>
        Sql.Inserir("INSERT INTO Contas (Nome, Centavos, DiaVencimento, CategoriaId) VALUES ($n, $v, $d, $c)",
            ("$n", c.Nome), ("$v", Sql.Centavos(c.Valor)), ("$d", c.DiaVencimento), ("$c", c.CategoriaId));

    public static void Atualizar(Conta c) =>
        Sql.Executar("UPDATE Contas SET Nome = $n, Centavos = $v, DiaVencimento = $d, CategoriaId = $c WHERE Id = $id",
            ("$n", c.Nome), ("$v", Sql.Centavos(c.Valor)), ("$d", c.DiaVencimento), ("$c", c.CategoriaId), ("$id", c.Id));

    public static void Excluir(int id) =>
        Sql.Executar("DELETE FROM Contas WHERE Id = $id", ("$id", id));

    // Paga no mês = existe um lançamento "recibo" ligado a ela com aquela referência
    public static bool EstaPaga(int contaId, string mesRef) =>
        Convert.ToInt64(Sql.Valor("SELECT COUNT(*) FROM Lancamentos WHERE ContaId = $c AND MesReferencia = $r",
            ("$c", contaId), ("$r", mesRef))) > 0;

    public static void MarcarPaga(Conta c, string mesRef, FormaPagamento forma)
    {
        if (EstaPaga(c.Id, mesRef)) return;   // não deixa pagar duas vezes
        LancamentoRepo.Inserir(new Lancamento
        {
            Descricao = c.Nome, Valor = c.Valor, Data = DateTime.Today, CategoriaId = c.CategoriaId,
            Forma = forma, ContaId = c.Id, MesReferencia = mesRef
        });
    }

    public static void DesmarcarPaga(int contaId, string mesRef) =>
        Sql.Executar("DELETE FROM Lancamentos WHERE ContaId = $c AND MesReferencia = $r",
            ("$c", contaId), ("$r", mesRef));
}

public static class RendaRepo
{
    private static Renda Ler(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0), Descricao = r.GetString(1), Valor = Sql.Reais(r.GetInt64(2)),
        Data = Sql.TextoParaData(r.GetString(3)), Tipo = r.GetString(4)
    };

    public static List<Renda> ListarDoMes(int ano, int mes) =>
        Sql.Listar("SELECT Id, Descricao, Centavos, Data, Tipo FROM Rendas WHERE Data LIKE $m ORDER BY Data DESC",
            Ler, ("$m", Sql.MesRef(ano, mes) + "-%"));

    public static int Inserir(Renda r) =>
        Sql.Inserir("INSERT INTO Rendas (Descricao, Centavos, Data, Tipo) VALUES ($d, $v, $dt, $t)",
            ("$d", r.Descricao), ("$v", Sql.Centavos(r.Valor)), ("$dt", Sql.DataParaTexto(r.Data)), ("$t", r.Tipo));

    public static void Excluir(int id) =>
        Sql.Executar("DELETE FROM Rendas WHERE Id = $id", ("$id", id));

    public static decimal TotalDoMes(int ano, int mes) =>
        Sql.Reais(Convert.ToInt64(Sql.Valor(
            "SELECT COALESCE(SUM(Centavos), 0) FROM Rendas WHERE Data LIKE $m",
            ("$m", Sql.MesRef(ano, mes) + "-%"))));
}

public static class MetaRepo
{
    private static Meta Ler(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0), Nome = r.GetString(1), Alvo = Sql.Reais(r.GetInt64(2)),
        Guardado = Sql.Reais(r.GetInt64(3)), Prazo = Sql.TextoParaData(r.GetString(4))
    };

    public static List<Meta> Listar() =>
        Sql.Listar("SELECT Id, Nome, AlvoCentavos, GuardadoCentavos, Prazo FROM Metas ORDER BY Prazo", Ler);

    public static int Inserir(Meta m) =>
        Sql.Inserir("INSERT INTO Metas (Nome, AlvoCentavos, GuardadoCentavos, Prazo) VALUES ($n, $a, $g, $p)",
            ("$n", m.Nome), ("$a", Sql.Centavos(m.Alvo)), ("$g", Sql.Centavos(m.Guardado)), ("$p", Sql.DataParaTexto(m.Prazo)));

    // Soma um valor ao que já foi guardado (valor negativo = retirar; nunca fica abaixo de zero)
    public static void Guardar(int id, decimal valor) =>
        Sql.Executar("UPDATE Metas SET GuardadoCentavos = MAX(0, GuardadoCentavos + $v) WHERE Id = $id",
            ("$v", Sql.Centavos(valor)), ("$id", id));

    public static void Excluir(int id) =>
        Sql.Executar("DELETE FROM Metas WHERE Id = $id", ("$id", id));
}

public static class ConfigRepo
{
    public static string Ler(string chave, string padrao = "") =>
        Sql.Valor("SELECT Valor FROM Config WHERE Chave = $k", ("$k", chave)) as string ?? padrao;

    // Se a chave já existe, substitui o valor; se não existe, cria
    public static void Salvar(string chave, string valor) =>
        Sql.Executar("INSERT OR REPLACE INTO Config (Chave, Valor) VALUES ($k, $v)", ("$k", chave), ("$v", valor));

    // Atalhos já com o tipo certo: ConfigRepo.Salario = 4500; salva direto no banco
    public static decimal Salario
    {
        get => Sql.Reais(long.Parse(Ler("Salario", "0")));
        set => Salvar("Salario", Sql.Centavos(value).ToString());
    }
    public static int DiaSalario
    {
        get => int.Parse(Ler("DiaSalario", "5"));
        set => Salvar("DiaSalario", value.ToString());
    }
    public static int DiaFechamentoCartao
    {
        get => int.Parse(Ler("DiaFechamentoCartao", "25"));
        set => Salvar("DiaFechamentoCartao", value.ToString());
    }
    public static int DiaVencimentoCartao
    {
        get => int.Parse(Ler("DiaVencimentoCartao", "5"));
        set => Salvar("DiaVencimentoCartao", value.ToString());
    }
}