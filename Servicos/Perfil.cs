using System.Globalization;
using ControleGastos.Data;

namespace ControleGastos.Servicos;

// Dados de quem usa o programa (ficam salvos só neste computador, na tabela Config)
public static class Perfil
{
    public static bool Cadastrado => ConfigRepo.Ler("NomeUsuario") != "";
    public static string Nome => ConfigRepo.Ler("NomeUsuario", NomeDoWindows());
    public static string PrimeiroNome => Nome.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
    public static string Email => ConfigRepo.Ler("Email");

    public static void Salvar(string nome, string email)
    {
        ConfigRepo.Salvar("NomeUsuario", nome);
        ConfigRepo.Salvar("Email", email);
    }

    // O usuário do Windows "Vinicius.maia" vira "Vinicius Maia"
    public static string NomeDoWindows()
    {
        var partes = Environment.UserName.Split(new[] { '.', '_', '-', ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var regras = CultureInfo.GetCultureInfo("pt-BR").TextInfo;
        return string.Join(" ", partes.Select(p => regras.ToTitleCase(p.ToLowerInvariant())));
    }
}