using ControleGastos.Data;
using ControleGastos.Servicos;
using ControleGastos.Telas;

namespace ControleGastos;

static class Program
{
    // Fica em C:\Users\SEU_USUARIO\AppData\Local\MeusGastos\erros.log
    private static readonly string ArquivoLog = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MeusGastos", "erros.log");

    [STAThread]
    static void Main()
    {
        // Erros durante o uso (ex.: clique em um botão) passam por TratarErro
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (s, e) => TratarErro(e.Exception);

        ApplicationConfiguration.Initialize();

        try
        {
            Db.CriarTabelas();
            FazerBackupAutomatico();
            MostrarBoasVindas();
            Application.Run(new Form1());
        }
        catch (Exception ex)   // erros ao iniciar
        {
            TratarErro(ex);
        }
    }

    // Se o backup falhar, avisa, mas deixa o programa abrir normalmente
    private static void FazerBackupAutomatico()
    {
        try { BackupAutomatico.Fazer(); }
        catch (Exception ex)
        {
            GravarLog(ex);
            MessageBox.Show($"O backup automático de hoje falhou:\n{ex.Message}\n\nO programa vai abrir normalmente.",
                "Meus Gastos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // Aparece uma vez só, mesmo se a pessoa clicar em "Agora não"
    private static void MostrarBoasVindas()
    {
        if (Perfil.Cadastrado || ConfigRepo.Ler("BoasVindasVista", "Não") == "Sim") return;

        Tema.Carregar();
        using var janela = new BoasVindas(primeiroAcesso: true);
        janela.ShowDialog();
        ConfigRepo.Salvar("BoasVindasVista", "Sim");
    }

    private static void TratarErro(Exception ex)
    {
        GravarLog(ex);
        MessageBox.Show($"Algo deu errado:\n{ex.Message}\n\nDetalhes em:\n{ArquivoLog}",
            "Meus Gastos", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private static void GravarLog(Exception ex)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ArquivoLog)!);
            File.AppendAllText(ArquivoLog, $"[{DateTime.Now:dd/MM/yyyy HH:mm:ss}] {ex}\n\n");
        }
        catch { /* falhar ao gravar o log não pode gerar outro erro */ }
    }
}