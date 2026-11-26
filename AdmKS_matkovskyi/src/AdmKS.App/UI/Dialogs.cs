// ============================================================================
// Файл: UI/Dialogs.cs
// Призначення: ДОПОМІЖНІ ФУНКЦІЇ ДЛЯ ВІКОН (щоб не повторювати код).
//
//   • Error / Info / Confirm — стандартні повідомлення та питання «Так/Ні»;
//   • ConfigureDialog, CreateFormLayout, AddRow, CreateButtonRow — розмітка
//     діалогових вікон (підписи, поля, кнопки);
//   • Prompt — вікно введення рядка (ім'я нового користувача).
// ============================================================================

namespace AdmKS.UI;

/// <summary>
/// Допоміжні методи для повідомлень і типових елементів діалогових вікон.
/// Інтерфейс будується в коді (без дизайнера), тому спільні налаштування винесено сюди.
/// </summary>
internal static class Dialogs
{
    public static void Error(IWin32Window owner, string message) =>
        MessageBox.Show(owner, message, "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);

    public static void Info(IWin32Window owner, string message) =>
        MessageBox.Show(owner, message, AppInfo.WindowTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static bool Confirm(IWin32Window owner, string message) =>
        MessageBox.Show(owner, message, AppInfo.WindowTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    /// <summary>Налаштовує форму як невелике модальне діалогове вікно з авторозміром.</summary>
    public static void ConfigureDialog(Form form, string title, Control content)
    {
        form.Text = title;
        form.FormBorderStyle = FormBorderStyle.FixedDialog;
        form.StartPosition = FormStartPosition.CenterParent;
        form.MinimizeBox = false;
        form.MaximizeBox = false;
        form.ShowInTaskbar = false;
        form.AutoSize = true;
        form.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        form.Padding = new Padding(12);

        content.Location = new Point(12, 12);
        form.Controls.Add(content);
    }

    /// <summary>Таблична розкладка «підпис — поле» з авторозміром.</summary>
    public static TableLayoutPanel CreateFormLayout(int columns = 2) => new()
    {
        ColumnCount = columns,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
    };

    /// <summary>Додає рядок «підпис: поле» до табличної розкладки.</summary>
    public static void AddRow(TableLayoutPanel layout, string caption, Control field)
    {
        layout.Controls.Add(new Label
        {
            Text = caption,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(3, 6, 8, 3),
        });
        layout.Controls.Add(field);
    }

    /// <summary>
    /// Рядок кнопок, вирівняний праворуч. Кнопки передаються у візуальному порядку зліва направо.
    /// </summary>
    public static FlowLayoutPanel CreateButtonRow(params Button[] buttons)
    {
        var panel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 10, 0, 0),
        };

        // RightToLeft розміщує першу додану кнопку крайньою праворуч, тому додаємо у зворотному порядку.
        foreach (var button in Enumerable.Reverse(buttons))
        {
            button.AutoSize = true;
            button.MinimumSize = new Size(90, 0);
            panel.Controls.Add(button);
        }
        return panel;
    }

    /// <summary>Простий діалог введення рядка. null — користувач натиснув «Скасувати».</summary>
    public static string? Prompt(IWin32Window owner, string title, string caption)
    {
        using var form = new Form();
        var layout = CreateFormLayout(columns: 1);
        var input = new TextBox { Width = 320 };
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Скасувати", DialogResult = DialogResult.Cancel };

        layout.Controls.Add(new Label { Text = caption, AutoSize = true });
        layout.Controls.Add(input);
        layout.Controls.Add(CreateButtonRow(ok, cancel));

        ConfigureDialog(form, title, layout);
        form.AcceptButton = ok;
        form.CancelButton = cancel;

        return form.ShowDialog(owner) == DialogResult.OK ? input.Text.Trim() : null;
    }
}
