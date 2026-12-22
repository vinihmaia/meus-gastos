using System.Diagnostics;
using Microsoft.Data.Sqlite;
using ControleGastos.Data;

namespace ControleGastos.Telas;

public class TelaConfig : UserControl
{
    private static readonly string[] Abas = { "Salário e cartão", "Aparência", "Sistema", "Suporte" };
    private static string abaAtual = Abas[0];   // "static": lembra a última aba mesmo quando a tela é recriada

    private readonly FlowLayoutPanel barraAbas = new() { Dock = DockStyle.Top, AutoSize = true };
    private readonly Panel areaAba = new() { Dock = DockStyle.Fill, Padding = new Padding(0, 16, 0, 0) };

    public TelaConfig()
    {
        BackColor = Ui.Fundo;
        Padding = new Padding(28, 20, 28, 16);

        var titulo = Ui.Titulo("Configurações");
        titulo.Dock = DockStyle.Top;

        foreach (var nome in Abas)
        {
            var b = new Button
            {
                Text = nome, Tag = nome, AutoSize = true, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
                Padding = new Padding(10, 4, 10, 4), Margin = new Padding(0, 10, 6, 0), Font = new Font("Segoe UI", 10)
            };
            b.FlatAppearance.BorderSize = 0;
            b.Click += (s, e) => MostrarAba(nome);
            barraAbas.Controls.Add(b);
        }

        // A ordem importa: Fill primeiro; com Dock = Top, o último adicionado fica mais em cima
        Controls.Add(areaAba);
        Controls.Add(barraAbas);
        Controls.Add(titulo);

        MostrarAba(abaAtual);
    }

    private void MostrarAba(string nome)
    {
        abaAtual = nome;
        foreach (var b in barraAbas.Controls.OfType<Button>())
        {
            bool ativa = (string?)b.Tag == nome;
            b.BackColor = ativa ? Color.FromArgb(55, 138, 221) : Tema.Escuro ? Color.FromArgb(56, 58, 63) : Color.White;
            b.ForeColor = ativa || Tema.Escuro ? Color.White : Ui.TextoNormal;
        }

        Ui.Limpar(areaAba);
        Control aba = nome switch
        {
            "Aparência" => AbaAparencia(),
            "Sistema" => AbaSistema(),
            "Suporte" => AbaSuporte(),
            _ => AbaSalarioCartao()
        };
        aba.Dock = DockStyle.Fill;
        areaAba.Controls.Add(aba);
    }

    // ===================== Aba: Salário e cartão =====================
    private Control AbaSalarioCartao()
    {
        // O salário é editado numa janela só, para não ficar salvo em dois lugares
        var btnSalario = new Button { Text = "Editar salário e adiantamento...", AutoSize = true };
        btnSalario.Click += (s, e) =>
        {
            using var janela = new JanelaSalario();
            janela.ShowDialog(FindForm());
        };

        var numFechamento = new NumericUpDown { Width = 70, Minimum = 1, Maximum = 31 };
        var numVencimento = new NumericUpDown { Width = 70, Minimum = 1, Maximum = 31 };
        numFechamento.Value = Math.Clamp(ConfigRepo.DiaFechamentoCartao, 1, 31);
        numVencimento.Value = Math.Clamp(ConfigRepo.DiaVencimentoCartao, 1, 31);

        var lblStatus = Ui.Texto("", 10, cor: Ui.Verde);
        var btnSalvar = new Button { Text = "Salvar cartão", AutoSize = true, Margin = new Padding(0, 16, 0, 4) };
        btnSalvar.Click += (s, e) =>
        {
            ConfigRepo.DiaFechamentoCartao = (int)numFechamento.Value;
            ConfigRepo.DiaVencimentoCartao = (int)numVencimento.Value;
            lblStatus.Text = "Alterações salvas!";
        };

        var p = Pilha();
        p.Controls.Add(Ui.Secao("Salário"));
        p.Controls.Add(btnSalario);
        p.Controls.Add(Ui.Secao("Cartão de crédito"));
        p.Controls.Add(Linha(Campos.ComRotulo("Dia do fechamento", numFechamento), Campos.ComRotulo("Dia do vencimento", numVencimento)));
        p.Controls.Add(Ui.Texto("Compras feitas depois do fechamento entram na fatura do mês seguinte.", 9, cor: Ui.TextoSuave));
        p.Controls.Add(btnSalvar);
        p.Controls.Add(lblStatus);
        return p;
    }

    // ===================== Aba: Aparência =====================
    private Control AbaAparencia()
    {
        var claro = new RadioButton { Text = "Tema claro", AutoSize = true, Checked = !Tema.Escuro, Margin = new Padding(0, 4, 0, 4) };
        var escuro = new RadioButton { Text = "Tema escuro", AutoSize = true, Checked = Tema.Escuro };
        escuro.CheckedChanged += (s, e) =>
        {
            if (escuro.Checked == Tema.Escuro) return;   // nada mudou
            Tema.Definir(escuro.Checked);
            (FindForm() as Form1)?.AtualizarTema();     // remonta a tela com as cores novas
        };

        var p = Pilha();
        p.Controls.Add(Ui.Secao("Tema"));
        p.Controls.Add(claro);
        p.Controls.Add(escuro);
        p.Controls.Add(Ui.Texto("Alguns detalhes desenhados pelo Windows (como o calendário dos campos de data) continuam claros.",
            9, cor: Ui.TextoSuave));
        return p;
    }

    // ===================== Aba: Sistema =====================
    private Control AbaSistema()
    {
        var chkAvisos = new CheckBox
        {
            Text = "Mostrar avisos de contas atrasadas ou vencendo ao abrir o programa",
            AutoSize = true, Checked = ConfigRepo.Ler("AvisosAoAbrir", "Sim") == "Sim"
        };
        chkAvisos.CheckedChanged += (s, e) => ConfigRepo.Salvar("AvisosAoAbrir", chkAvisos.Checked ? "Sim" : "Não");

        var btnBackup = new Button { Text = "Fazer backup...", AutoSize = true };
        var btnRestaurar = new Button { Text = "Restaurar backup...", AutoSize = true };
        var btnPasta = new Button { Text = "Abrir pasta dos dados", AutoSize = true };
        btnBackup.Click += (s, e) => FazerBackup();
        btnRestaurar.Click += (s, e) => RestaurarBackup();
        btnPasta.Click += (s, e) => AbrirPastaDados();

        var p = Pilha();
        p.Controls.Add(Ui.Secao("Avisos"));
        p.Controls.Add(chkAvisos);
        p.Controls.Add(Ui.Secao("Seus dados"));
        p.Controls.Add(Ui.Texto("O programa guarda uma cópia por dia de uso na pasta \"backups\", dentro da pasta dos dados (as 10 últimas).", 9, cor: Ui.TextoSuave));
        p.Controls.Add(Ui.Texto("Faça também um backup de vez em quando e guarde fora do computador (pendrive, nuvem).", 9, cor: Ui.TextoSuave));
        p.Controls.Add(Linha(btnBackup, btnRestaurar, btnPasta));
        return p;
    }

    // Usa a "API de backup" do SQLite: copia o banco de forma segura, mesmo com ele aberto
    private static void FazerBackup()
    {
        using var dialogo = new SaveFileDialog
        {
            Title = "Salvar backup", Filter = "Backup do Meus Gastos (*.db)|*.db",
            FileName = $"backup-meus-gastos-{DateTime.Today:yyyy-MM-dd}.db"
        };
        if (dialogo.ShowDialog() != DialogResult.OK) return;
        try
        {
            using var origem = Db.Abrir();
            using var destino = new SqliteConnection(Conexao(dialogo.FileName, somenteLeitura: false));
            origem.BackupDatabase(destino);
            MessageBox.Show("Backup salvo com sucesso!", "Backup", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Não foi possível salvar o backup:\n{ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void RestaurarBackup()
    {
        using var dialogo = new OpenFileDialog { Title = "Escolher backup", Filter = "Backup do Meus Gastos (*.db)|*.db" };
        if (dialogo.ShowDialog() != DialogResult.OK) return;

        if (!EhBackupValido(dialogo.FileName))
        {
            MessageBox.Show("Esse arquivo não parece ser um backup do Meus Gastos.", "Arquivo inválido",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        var confirmacao = MessageBox.Show(
            "Isso vai SUBSTITUIR todos os dados atuais pelos dados do backup.\n\n" +
            "Antes, uma cópia dos dados atuais será guardada na pasta dos dados.\n" +
            "No final, o programa vai reiniciar.\n\nContinuar?",
            "Restaurar backup", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (confirmacao != DialogResult.Yes) return;

        try
        {
            string copia;
            using (var origem = new SqliteConnection(Conexao(dialogo.FileName, somenteLeitura: true)))
            using (var atual = Db.Abrir())
            {
                origem.Open();

                // 1) Guarda os dados atuais. Se isto falhar, nada é substituído.
                copia = Path.Combine(Path.GetDirectoryName(atual.DataSource)!,
                    $"antes-de-restaurar-{DateTime.Now:yyyy-MM-dd-HHmmss}.db");
                using (var seguranca = new SqliteConnection(Conexao(copia, somenteLeitura: false)))
                    atual.BackupDatabase(seguranca);

                // 2) Substitui pelos dados do backup
                origem.BackupDatabase(atual);
            }

            Db.CriarTabelas();   // cria tabelas que um backup antigo talvez não tenha
            MessageBox.Show($"Backup restaurado! O programa vai reiniciar.\n\nSeus dados anteriores ficaram em:\n{copia}",
                "Pronto", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Application.Restart();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Não foi possível restaurar:\n{ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // Confere se o arquivo é mesmo um banco do Meus Gastos antes de restaurar
    private static bool EhBackupValido(string arquivo)
    {
        try
        {
            using var con = new SqliteConnection(Conexao(arquivo, somenteLeitura: true));
            con.Open();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' " +
                              "AND name IN ('Lancamentos', 'Categorias', 'Contas', 'Config')";
            return Convert.ToInt64(cmd.ExecuteScalar()) == 4;
        }
        catch (SqliteException) { return false; }   // nem é um banco SQLite
    }

    private static string Conexao(string arquivo, bool somenteLeitura) => new SqliteConnectionStringBuilder
    {
        DataSource = arquivo,
        Mode = somenteLeitura ? SqliteOpenMode.ReadOnly : SqliteOpenMode.ReadWriteCreate,
        Pooling = false   // não deixa o arquivo "preso" depois de usar
    }.ToString();

    private static void AbrirPastaDados()
    {
        using var con = Db.Abrir();
        string? pasta = Path.GetDirectoryName(con.DataSource);
        if (pasta != null) Process.Start(new ProcessStartInfo { FileName = pasta, UseShellExecute = true });
    }

    // ===================== Aba: Suporte =====================
    private Control AbaSuporte()
    {
        // Lê o número que está em <Version> no ControleGastos.csproj
        string versao = typeof(TelaConfig).Assembly.GetName().Version?.ToString(3) ?? "";

        var p = Pilha();
        p.Controls.Add(Ui.Texto("Meus Gastos", 16, negrito: true));
        p.Controls.Add(Ui.Texto($"Versão {versao}", 10, cor: Ui.TextoSuave));
        p.Controls.Add(Ui.Secao("Desenvolvido por"));
        p.Controls.Add(Ui.Texto("Vinicius Maia", 12, negrito: true));
        p.Controls.Add(Link("Site: www.vitrapi.com", "https://www.vitrapi.com/"));
        p.Controls.Add(Link("LinkedIn: linkedin.com/in/vini-maia", "https://www.linkedin.com/in/vini-maia/"));
        p.Controls.Add(Ui.Secao("Suporte"));
        p.Controls.Add(Ui.Texto("Telefone: (11) 94379-9108", 11));
        p.Controls.Add(Link("Chamar no WhatsApp", "https://wa.me/5511943799108"));
        return p;
    }

    // Link clicável que abre no navegador padrão
    private static LinkLabel Link(string texto, string url)
    {
        var l = new LinkLabel { Text = texto, AutoSize = true, Font = new Font("Segoe UI", 10), Margin = new Padding(0, 3, 0, 3) };
        l.LinkClicked += (s, e) => Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
        return l;
    }

    // ===================== Peças de layout =====================
    private static FlowLayoutPanel Pilha() => new()
    {
        FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true
    };

    private static FlowLayoutPanel Linha(params Control[] itens)
    {
        var l = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        l.Controls.AddRange(itens);
        return l;
    }
}