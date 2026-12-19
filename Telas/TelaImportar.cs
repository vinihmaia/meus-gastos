using ControleGastos.Data;
using ControleGastos.Models;
using ControleGastos.Servicos;

namespace ControleGastos.Telas;

public class TelaImportar : UserControl
{
    private readonly Label lblArquivo = Ui.Texto("Nenhum arquivo escolhido", 10, cor: Ui.TextoSuave);
    private readonly ComboBox cboForma = Campos.ComboFormas();
    private readonly CheckBox chkPositivos = new()
    {
        Text = "Neste arquivo, os gastos aparecem como valores positivos (comum em faturas de cartão)", AutoSize = true
    };
    private readonly DataGridView grade = Campos.Grade();
    private readonly Label lblResumo = Ui.Texto("", 10, negrito: true);

    private readonly List<Categoria> categorias;
    private List<ItemExtrato> lidos = new();              // tudo o que veio do arquivo
    private readonly List<ItemExtrato> gastos = new();    // só os gastos, na mesma ordem das linhas da tabela

    public TelaImportar()
    {
        BackColor = Ui.Fundo;
        Padding = new Padding(28, 20, 28, 16);
        categorias = CategoriaRepo.Listar();
        Campos.Selecionar(cboForma, FormaPagamento.Debito);

        var btnEscolher = new Button { Text = "Escolher arquivo...", AutoSize = true, Margin = new Padding(0, 18, 10, 0) };
        btnEscolher.Click += (s, e) => EscolherArquivo();
        lblArquivo.Margin = new Padding(0, 24, 20, 0);
        chkPositivos.Margin = new Padding(0, 6, 0, 8);
        chkPositivos.CheckedChanged += (s, e) => Processar();

        var opcoes = new FlowLayoutPanel { AutoSize = true, MaximumSize = new Size(900, 0), Margin = new Padding(0, 8, 0, 4) };
        opcoes.Controls.AddRange(new Control[] { btnEscolher, lblArquivo, Campos.ComRotulo("Forma de pagamento dos gastos", cboForma) });

        var topo = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        topo.Controls.AddRange(new Control[]
        {
            Ui.Titulo("Importar extrato"),
            Ui.Texto("Exporte o extrato no app ou site do banco em OFX (mais confiável) ou CSV, e escolha o arquivo aqui.", 10, cor: Ui.TextoSuave),
            Ui.Texto("Entradas (como o salário) não são importadas. Rendas extras você lança na tela Rendas.", 9, cor: Ui.TextoSuave),
            opcoes, chkPositivos
        });

        MontarColunas();

        var btnImportar = new Button { Text = "Importar selecionados", AutoSize = true };
        btnImportar.Click += (s, e) => Importar();
        lblResumo.Margin = new Padding(0, 6, 24, 0);
        var rodape = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(0, 8, 0, 0) };
        rodape.Controls.AddRange(new Control[] { lblResumo, btnImportar });

        // A ordem importa: Fill primeiro
        Controls.Add(grade);
        Controls.Add(rodape);
        Controls.Add(topo);
    }

    private void MontarColunas()
    {
        grade.ReadOnly = false;                               // aqui dá para marcar linhas e trocar a categoria
        grade.EditMode = DataGridViewEditMode.EditOnEnter;   // um clique já abre a lista de categorias
        grade.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Importar", HeaderText = "Importar", FillWeight = 40 });
        grade.Columns.Add(new DataGridViewTextBoxColumn { Name = "Data", HeaderText = "Data", ReadOnly = true, FillWeight = 55 });
        grade.Columns.Add(new DataGridViewTextBoxColumn { Name = "Descricao", HeaderText = "Descrição", ReadOnly = true, FillWeight = 170 });
        grade.Columns.Add(new DataGridViewTextBoxColumn { Name = "Valor", HeaderText = "Valor", ReadOnly = true, FillWeight = 60 });
        var colCategoria = new DataGridViewComboBoxColumn { Name = "Categoria", HeaderText = "Categoria", FillWeight = 90, FlatStyle = FlatStyle.Flat };
        foreach (var c in categorias) colCategoria.Items.Add(c.Nome);
        grade.Columns.Add(colCategoria);
        grade.Columns.Add(new DataGridViewTextBoxColumn { Name = "Situacao", HeaderText = "Situação", ReadOnly = true, FillWeight = 60 });

        // Confirma na hora quando marca/desmarca a caixinha (senão só confirmaria ao sair da célula)
        grade.CurrentCellDirtyStateChanged += (s, e) =>
        {
            if (grade.IsCurrentCellDirty) grade.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        grade.DataError += (s, e) => e.ThrowException = false;   // ignora valores estranhos em vez de abrir janela de erro
    }

    private void EscolherArquivo()
    {
        using var dialogo = new OpenFileDialog
        {
            Title = "Escolher extrato",
            Filter = "Extratos (*.ofx;*.csv)|*.ofx;*.csv|Todos os arquivos (*.*)|*.*"
        };
        if (dialogo.ShowDialog() != DialogResult.OK) return;

        try
        {
            lidos = Extrato.Ler(dialogo.FileName);
            lblArquivo.Text = Path.GetFileName(dialogo.FileName);
            if (lidos.Count == 0)
                MessageBox.Show("Não encontrei movimentações nesse arquivo. Confira se é um extrato em OFX ou CSV.",
                    "Nada encontrado", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            lidos = new();
            MessageBox.Show($"Não consegui ler o arquivo:\n{ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        Processar();
    }

    // Monta a prévia: separa os gastos, sugere categorias e marca o que já foi importado antes
    private void Processar()
    {
        grade.Rows.Clear();
        gastos.Clear();
        lblResumo.Text = "";
        if (lidos.Count == 0) return;
        if (categorias.Count == 0) { lblResumo.Text = "Crie uma categoria antes de importar."; return; }

        var existentes = LancamentoRepo.Listar().Select(l => Chave(l.Data, l.Valor, l.Descricao)).ToHashSet();
        int entradas = 0, repetidos = 0;

        foreach (var item in lidos)
        {
            bool ehGasto = chkPositivos.Checked ? item.Valor > 0 : item.Valor < 0;
            if (!ehGasto) { entradas++; continue; }

            decimal valor = Math.Abs(item.Valor);
            bool jaExiste = existentes.Contains(Chave(item.Data, valor, item.Descricao));
            if (jaExiste) repetidos++;

            gastos.Add(new ItemExtrato(item.Data, item.Descricao, valor));
            int categoriaId = Extrato.SugerirCategoria(item.Descricao, categorias);
            string nomeCategoria = categorias.First(c => c.Id == categoriaId).Nome;
            grade.Rows.Add(!jaExiste, item.Data.ToString("dd/MM/yyyy"), item.Descricao, Ui.Dinheiro(valor),
                nomeCategoria, jaExiste ? "já importado" : "novo");
        }

        lblResumo.Text = $"{gastos.Count} gasto(s) encontrado(s)  ·  {repetidos} já importado(s)  ·  {entradas} entrada(s) ignorada(s)";
    }

    // "Impressão digital" de um lançamento, para reconhecer o que já foi importado
    private static string Chave(DateTime data, decimal valor, string descricao) =>
        $"{data:yyyy-MM-dd}|{valor.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}|{descricao.Trim().ToLowerInvariant()}";

    private void Importar()
    {
        grade.EndEdit();
        var idPorNome = categorias.ToDictionary(c => c.Nome, c => c.Id);
        var forma = Campos.Valor<FormaPagamento>(cboForma);
        int importados = 0;

        for (int i = 0; i < grade.Rows.Count && i < gastos.Count; i++)
        {
            var linha = grade.Rows[i];
            if (linha.Cells["Importar"].Value is not true) continue;
            if (linha.Cells["Categoria"].Value is not string nome || !idPorNome.TryGetValue(nome, out int categoriaId)) continue;

            var g = gastos[i];
            LancamentoRepo.Inserir(new Lancamento
            {
                Descricao = g.Descricao, Valor = g.Valor, Data = g.Data, CategoriaId = categoriaId, Forma = forma
            });
            importados++;
        }

        if (importados == 0)
        {
            MessageBox.Show("Nenhuma linha marcada para importar.", "Importar", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        MessageBox.Show($"{importados} lançamento(s) importado(s) com sucesso!", "Importação concluída",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
        Processar();   // os que acabaram de entrar agora aparecem como "já importado"
    }
}