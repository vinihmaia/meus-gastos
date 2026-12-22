using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ControleGastos.Models;

namespace ControleGastos.Servicos;

// Uma movimentação do extrato: valor negativo = saída, positivo = entrada
public record ItemExtrato(DateTime Data, string Descricao, decimal Valor);

// Lê extratos bancários em OFX ou CSV
public static class Extrato
{
    public static List<ItemExtrato> Ler(string arquivo)
    {
        string texto = LerTexto(arquivo);
        return arquivo.EndsWith(".ofx", StringComparison.OrdinalIgnoreCase) ? LerOfx(texto) : LerCsv(texto);
    }

    // Alguns bancos salvam em UTF-8, outros no padrão antigo do Windows. Tentamos os dois.
    private static string LerTexto(string arquivo)
    {
        byte[] bytes = File.ReadAllBytes(arquivo);
        string texto;
        try { texto = new UTF8Encoding(false, true).GetString(bytes); }
        catch (DecoderFallbackException) { texto = Encoding.Latin1.GetString(bytes); }
        return texto.TrimStart('\uFEFF');   // remove a "marca invisível" (BOM) do início, se tiver
    }

    // ---------- OFX: cada movimentação fica num bloco <STMTTRN> ... </STMTTRN> ----------
    private static List<ItemExtrato> LerOfx(string texto)
    {
        var itens = new List<ItemExtrato>();
        var blocos = Regex.Matches(texto, @"<STMTTRN>(.*?)</STMTTRN>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        foreach (Match bloco in blocos)
        {
            string corpo = bloco.Groups[1].Value;
            string? data = Tag(corpo, "DTPOSTED");
            string? valor = Tag(corpo, "TRNAMT");
            string descricao = Tag(corpo, "MEMO") ?? Tag(corpo, "NAME") ?? "Sem descrição";
            if (data is null || data.Length < 8 || valor is null) continue;
            if (!DateTime.TryParseExact(data[..8], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)) continue;
            if (!TentarValor(valor, out var v)) continue;
            itens.Add(new ItemExtrato(dt, descricao, v));
        }
        return itens;
    }

    // Valor de uma tag OFX. Funciona com ou sem a tag de fechamento: <TRNAMT>-50.00
    private static string? Tag(string corpo, string nome)
    {
        var m = Regex.Match(corpo, $@"<{nome}>([^<\r\n]+)", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value.Trim() : null;
    }

    // ---------- CSV: cada banco tem um formato; achamos as colunas pelo nome no cabeçalho ----------
    private static List<ItemExtrato> LerCsv(string texto)
    {
        var linhas = texto.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Trim() != "").ToList();
        if (linhas.Count < 2) return new();

        char separador = linhas[0].Count(c => c == ';') >= linhas[0].Count(c => c == ',') ? ';' : ',';
        var cabecalho = Dividir(linhas[0], separador).Select(Normalizar).ToList();

        int colData = Achar(cabecalho, Array.Empty<int>(), "data", "date");
        int colValor = Achar(cabecalho, new[] { colData }, "valor", "amount", "quantia");
        int colDesc = Achar(cabecalho, new[] { colData, colValor }, "descri", "histor", "lancamento", "title", "estabelecimento", "memo");
        if (colData < 0 || colValor < 0)
            throw new FormatException("Não encontrei as colunas de data e de valor no cabeçalho do arquivo.");

        var itens = new List<ItemExtrato>();
        foreach (var linha in linhas.Skip(1))
        {
            var c = Dividir(linha, separador);
            if (c.Count <= Math.Max(colData, colValor)) continue;
            if (!TentarData(c[colData], out var data) || !TentarValor(c[colValor], out var valor)) continue;
            string descricao = colDesc >= 0 && colDesc < c.Count ? c[colDesc].Trim() : "";
            itens.Add(new ItemExtrato(data, descricao == "" ? "Sem descrição" : descricao, valor));
        }
        return itens;
    }

    // Primeira coluna cujo nome contém alguma das palavras (pulando as que já foram usadas)
    private static int Achar(List<string> cabecalho, int[] usadas, params string[] palavras)
    {
        foreach (var p in palavras)
            for (int i = 0; i < cabecalho.Count; i++)
                if (!usadas.Contains(i) && cabecalho[i].Contains(p)) return i;
        return -1;
    }

    // Divide a linha respeitando aspas: "Padaria, Café";-12,50 tem 2 colunas, não 3
    private static List<string> Dividir(string linha, char separador)
    {
        var partes = new List<string>();
        var atual = new StringBuilder();
        bool entreAspas = false;
        foreach (char ch in linha)
        {
            if (ch == '"') entreAspas = !entreAspas;
            else if (ch == separador && !entreAspas) { partes.Add(atual.ToString()); atual.Clear(); }
            else atual.Append(ch);
        }
        partes.Add(atual.ToString());
        return partes;
    }

    // "Descrição" vira "descricao": minúsculo e sem acento, para comparar textos
    private static string Normalizar(string s)
    {
        var semAcento = s.Normalize(NormalizationForm.FormD)
            .Where(ch => CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark);
        return new string(semAcento.ToArray()).Trim().ToLowerInvariant();
    }

    private static readonly string[] FormatosData = { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd/MM/yy", "dd-MM-yyyy" };

    private static bool TentarData(string texto, out DateTime data)
    {
        string t = texto.Trim().Trim('"');
        if (t.Length > 10) t = t[..10];   // corta o horário, se tiver ("2026-12-05 10:30")
        return DateTime.TryParseExact(t, FormatosData, CultureInfo.InvariantCulture, DateTimeStyles.None, out data);
    }

    // Aceita "-1.234,56", "R$ -50,00", "-50.00", "(50,00)"...
    private static bool TentarValor(string texto, out decimal valor)
    {
        string t = texto.Replace("R$", "").Replace(" ", "").Replace("\u00A0", "").Trim().Trim('"');
        bool entreParenteses = t.StartsWith('(') && t.EndsWith(')');   // (50,00) = negativo
        t = t.Trim('(', ')');
        if (t.LastIndexOf(',') > t.LastIndexOf('.')) t = t.Replace(".", "").Replace(',', '.');   // brasileiro: 1.234,56
        else t = t.Replace(",", "");                                                              // americano: 1,234.56
        bool ok = decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out valor);
        if (ok && entreParenteses) valor = -valor;
        return ok;
    }

    // ---------- Sugere a categoria pela descrição: "UBER *TRIP" vira Transporte ----------
    private static readonly (string[] Palavras, string Categoria)[] Regras =
    {
        (new[] { "uber", "99app", "posto", "combust", "estaciona", "metro", "onibus" }, "Transporte"),
        (new[] { "ifood", "rappi", "restaur", "padaria", "mercado", "supermerc", "lanche", "pizza", "acougue" }, "Alimentação"),
        (new[] { "netflix", "spotify", "cinema", "prime video", "disney", "steam", "ingresso" }, "Lazer"),
        (new[] { "aluguel", "condominio", "energia", "sabesp", "enel", "agua" }, "Moradia"),
        (new[] { "faculdade", "curso", "escola", "livraria", "udemy" }, "Educação"),
        (new[] { "vivo", "claro", "tim ", "internet", "telefon" }, "Serviços"),
    };

    public static int SugerirCategoria(string descricao, List<Categoria> categorias)
    {
        string d = Normalizar(descricao);
        foreach (var (palavras, nomeCategoria) in Regras)
        {
            if (!palavras.Any(p => d.Contains(p))) continue;
            var cat = categorias.FirstOrDefault(c => Normalizar(c.Nome) == Normalizar(nomeCategoria));
            if (cat != null) return cat.Id;
        }
        var outros = categorias.FirstOrDefault(c => Normalizar(c.Nome) == "outros");
        return outros?.Id ?? categorias[0].Id;
    }
}