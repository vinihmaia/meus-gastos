using ControleGastos.Data;

namespace ControleGastos;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Db.CriarTabelas();
        Application.Run(new Form1());
    }
}