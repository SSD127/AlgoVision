using AlgoVision.Core.DTOs;
using AlgoVision.Core.Entities;
using AlgoVision.Core.Enums;

namespace AlgoVision.UI.Forms;

internal sealed class AlgorithmEditForm : Form
{
    private readonly TextBox _name = new();
    private readonly TextBox _description = new();
    private readonly TextBox _pseudocode = new();
    private readonly TextBox[] _complexities = Enumerable.Range(0, 4).Select(_ => new TextBox()).ToArray();
    private readonly ComboBox _category = new();
    private readonly ComboBox _type = new();
    private readonly AlgorithmDto? _source;

    public AlgorithmDto? Result { get; private set; }

    public AlgorithmEditForm(IReadOnlyList<AlgorithmCategory> categories, AlgorithmDto? algorithm = null)
    {
        _source = algorithm;
        Text = algorithm == null ? "Algoritma Ekle" : "Algoritmayı Düzenle";
        ClientSize = new Size(650, 610);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;

        var categoryLabel = AddLabel("Kategori", 18, 18);
        _category.SetBounds(175, 15, 450, 28);
        _category.DropDownStyle = ComboBoxStyle.DropDownList;
        _category.DataSource = categories.ToList();
        _category.DisplayMember = nameof(AlgorithmCategory.Name);
        _category.ValueMember = nameof(AlgorithmCategory.Id);

        AddTextField("Ad", _name, 58);
        AddTextField("Açıklama", _description, 98);
        AddTextField("Sözde kod", _pseudocode, 138, 135);
        var labels = new[] { "En iyi (Ω)", "Ortalama (Θ)", "En kötü (O)", "Bellek" };
        for (var i = 0; i < _complexities.Length; i++) AddTextField(labels[i], _complexities[i], 286 + i * 38);
        AddLabel("Algoritma türü", 447, 18);
        _type.SetBounds(175, 444, 450, 28);
        _type.DropDownStyle = ComboBoxStyle.DropDownList;
        _type.DataSource = Enum.GetValues<AlgorithmType>();

        var save = new Button { Text = "Kaydet", DialogResult = DialogResult.None };
        save.SetBounds(435, 555, 90, 34);
        save.Click += (_, _) => Save();
        var cancel = new Button { Text = "İptal", DialogResult = DialogResult.Cancel };
        cancel.SetBounds(535, 555, 90, 34);
        Controls.AddRange(new Control[] { categoryLabel, _category, _type, save, cancel });
        CancelButton = cancel;

        if (algorithm != null)
        {
            _name.Text = algorithm.Name;
            _description.Text = algorithm.Description;
            _pseudocode.Text = algorithm.Pseudocode;
            _complexities[0].Text = algorithm.BestCase;
            _complexities[1].Text = algorithm.AverageCase;
            _complexities[2].Text = algorithm.WorstCase;
            _complexities[3].Text = algorithm.SpaceComplexity;
            _category.SelectedValue = algorithm.CategoryId;
            _type.SelectedItem = algorithm.Type;
        }
        else if (_category.Items.Count > 0) _category.SelectedIndex = 0;
    }

    private Label AddLabel(string text, int top, int height)
    {
        var label = new Label { Text = text, AutoSize = false };
        label.SetBounds(18, top, 150, height);
        Controls.Add(label);
        return label;
    }

    private void AddTextField(string label, TextBox box, int top, int height = 28)
    {
        var caption = AddLabel(label, top + 3, 22);
        box.SetBounds(175, top, 450, height);
        if (height > 28) box.Multiline = true;
        Controls.Add(box);
    }

    private void Save()
    {
        if (_category.SelectedItem is not AlgorithmCategory category || _type.SelectedItem is not AlgorithmType type)
        {
            MessageBox.Show("Kategori ve algoritma türü seçin.", "Eksik bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        Result = new AlgorithmDto(_source?.Id ?? 0, category.Id, category.Name, _name.Text.Trim(), _description.Text.Trim(), _pseudocode.Text.Trim(),
            _complexities[0].Text.Trim(), _complexities[1].Text.Trim(), _complexities[2].Text.Trim(), _complexities[3].Text.Trim(), type);
        if (string.IsNullOrWhiteSpace(Result.Name))
        {
            MessageBox.Show("Algoritma adı zorunludur.", "Eksik bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
