using ControleGastos.Models;

namespace ControleGastos.Telas;

// Item de lista suspensa: o texto que aparece + o valor de verdade por trás
public record Opcao<T>(string Texto, T Valor)
{
    public override string ToString() => Texto;
}

// Peças de formulário reutilizadas pelas telas de cadastro
public static class Campos
{
    // Rótulo pequeno em cima + campo embaixo
    public static Control ComRotulo(string rotulo, Control campo)
    {
        var p = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false,
            AutoSize = true, Margin = new Padding(0, 0, 10, 6)
        };
        p.Controls.Add(Ui.Texto(rotulo, 9, cor: Ui.TextoSuave));
        p.Controls.Add(campo);
        return p;
    }

    public static string NomeForma(FormaPagamento f) => f switch
    {
        FormaPagamento.Pix => "Pix",
        FormaPagamento.Debito => "Débito",
        FormaPagamento.Credito => "Crédito",
        _ => "Dinheiro"
    };

    public static ComboBox ComboFormas()
    {
        var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
        foreach (var f in Enum.GetValues<FormaPagamento>())
            cb.Items.Add(new Opcao<FormaPagamento>(NomeForma(f), f));
        cb.SelectedIndex = 0;
        return cb;
    }

    // Lê o valor "de verdade" do item escolhido (o ! diz ao C#: "aqui nunca é nulo")
    public static T Valor<T>(ComboBox cb) => ((Opcao<T>)cb.SelectedItem!).Valor;

    // Seleciona na lista o item que tem esse valor
    public static void Selecionar<T>(ComboBox cb, T valor)
    {
        for (int i = 0; i < cb.Items.Count; i++)
        {
            if (cb.Items[i] is Opcao<T> o && EqualityComparer<T>.Default.Equals(o.Valor, valor))
            {
                cb.SelectedIndex = i;
                return;
            }
        }
    }

    // Tabela só de leitura, com seleção da linha inteira
    public static DataGridView Grade() => new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false, RowHeadersVisible = false, MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        BackgroundColor = Color.White, BorderStyle = BorderStyle.None
    };
}