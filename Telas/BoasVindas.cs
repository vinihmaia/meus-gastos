using System.Net.Mail;
using ControleGastos.Data;
using ControleGastos.Servicos;

namespace ControleGastos.Telas;

// Janela de boas-vindas (primeiro acesso) e de edição do perfil: é a mesma janela
public class BoasVindas : Form
{
    private readonly TextBox txtNome = new() { Width = 320 };
    private readonly TextBox txtEmail = new() { Width = 320, PlaceholderText = "opcional" };
    private readonly NumericUpDown numSalario = new() { Width = 150, DecimalPlaces = 2, Maximum = 10_000_000, ThousandsSeparator = true };
    private readonly NumericUpDown numDia = new() { Width = 70, Minimum = 1, Maximum = 31 };
    private readonly ComboBox cboModo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly Label lblErro = Ui.Texto("", 9, cor: Ui.Vermelho);

    public BoasVindas(bool primeiroAcesso)
    {
        Text = primeiroAcesso ? "Bem-vindo ao Meus Gastos" : "Editar perfil";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = primeiroAcesso ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = primeiroAcesso;   // no primeiro acesso a janela principal ainda não existe
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Color.White;
        Font = Ui.CriarFonte(9.75f);

        // Preenche com o que já existe (no primeiro acesso, o nome vem do usuário do Windows)
        var regras = Pagamentos.Atuais();
        cboModo.Items.AddRange(new object[] { "º dia útil do mês", "dia fixo do mês" });
        txtNome.Text = Perfil.Nome;
        txtEmail.Text = Perfil.Email;
        numSalario.Value = Math.Min(regras.Salario, numSalario.Maximum);
        numDia.Value = Math.Clamp(regras.NumeroSalario, 1, 31);
        cboModo.SelectedIndex = regras.PorDiaUtil ? 0 : 1;

        // Faixa verde no topo
        var topo = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true,
            BackColor = Ui.Lateral, Padding = new Padding(24, 20, 24, 18), Margin = new Padding(0),
            MinimumSize = new Size(470, 0)
        };
        topo.Controls.Add(Ui.Texto(primeiroAcesso ? "Bem-vindo!" : "Seu perfil", 18, negrito: true, cor: Color.White));
        topo.Controls.Add(Ui.Texto(primeiroAcesso
            ? "Vamos deixar o sistema com a sua cara. Leva menos de 1 minuto."
            : "Altere seus dados quando quiser.", 10, cor: Ui.TextoMenu));

        // Campos
        var formulario = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true,
            Padding = new Padding(24, 16, 24, 6), Margin = new Padding(0)
        };
        formulario.Controls.Add(Campos.ComRotulo("Como você quer ser chamado?", txtNome));
        if (primeiroAcesso)
            formulario.Controls.Add(Ui.Texto("Puxamos o nome do seu usuário do Windows. Pode corrigir.", 9, cor: Ui.TextoSuave));
        formulario.Controls.Add(Campos.ComRotulo("E-mail (opcional)", txtEmail));
        formulario.Controls.Add(Linha(Campos.ComRotulo("Salário mensal (R$)", numSalario),
            Campos.ComRotulo("Cai no", numDia), Campos.ComRotulo(" ", cboModo)));
        formulario.Controls.Add(Ui.Texto("Seus dados ficam salvos só neste computador.", 9, cor: Ui.TextoSuave));
        formulario.Controls.Add(lblErro);

        // Botões
        var btnOk = Ui.BotaoPrincipal(primeiroAcesso ? "Começar" : "Salvar");
        var btnCancelar = new Button
        {
            Text = primeiroAcesso ? "Agora não" : "Cancelar", AutoSize = true,
            DialogResult = DialogResult.Cancel, Margin = new Padding(8, 4, 0, 0)
        };
        btnOk.Click += (s, e) => Salvar();
        var botoes = new FlowLayoutPanel { AutoSize = true, Padding = new Padding(24, 4, 24, 20), Margin = new Padding(0) };
        botoes.Controls.AddRange(new Control[] { btnOk, btnCancelar });

        var pilha = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true,
            Margin = new Padding(0), Location = new Point(0, 0)
        };
        pilha.Controls.AddRange(new Control[] { topo, formulario, botoes });
        Controls.Add(pilha);

        AcceptButton = btnOk;          // Enter = Começar/Salvar
        CancelButton = btnCancelar;    // Esc = Agora não/Cancelar
        Tema.Aplicar(this);            // acompanha o tema claro/escuro
    }

    private void Salvar()
    {
        string nome = txtNome.Text.Trim();
        string email = txtEmail.Text.Trim();
        if (nome == "") { lblErro.Text = "Digite seu nome."; txtNome.Focus(); return; }
        if (email != "" && !MailAddress.TryCreate(email, out _))
        {
            lblErro.Text = "Esse e-mail não parece válido.";
            txtEmail.Focus();
            return;
        }

        Perfil.Salvar(nome, email);

        // "with" copia as regras atuais e muda só estes campos (o adiantamento fica intacto)
        Pagamentos.Salvar(Pagamentos.Atuais() with
        {
            Salario = numSalario.Value,
            NumeroSalario = (int)numDia.Value,
            PorDiaUtil = cboModo.SelectedIndex == 0
        });
        DialogResult = DialogResult.OK;   // fecha a janela avisando que deu certo
    }

    private static FlowLayoutPanel Linha(params Control[] itens)
    {
        var l = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
        l.Controls.AddRange(itens);
        return l;
    }
}