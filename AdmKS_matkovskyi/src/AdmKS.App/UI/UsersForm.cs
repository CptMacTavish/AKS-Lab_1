// ============================================================================
// Файл: UI/UsersForm.cs
// Призначення: ВІКНО «БАЗА ДАНИХ КОРИСТУВАЧІВ».
//
//   • таблиця всіх користувачів: ім'я, чи задано пароль, тип паролю, дати;
//   • кнопки «Додати користувача», «Створити пароль», «Змінити пароль»;
//   • внизу — шлях до файлу бази.
// ============================================================================

using AdmKS.Models;
using AdmKS.Services;

namespace AdmKS.UI;

/// <summary>
/// Перегляд бази даних користувачів, додавання нових користувачів,
/// створення та зміна паролів.
/// </summary>
public sealed class UsersForm : Form
{
    private readonly UserService _userService;

    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        RowHeadersVisible = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        BackgroundColor = SystemColors.Window,
    };

    private readonly Button _addButton = new() { Text = "Додати користувача…" };
    private readonly Button _setPasswordButton = new() { Text = "Створити пароль…" };
    private readonly Button _changePasswordButton = new() { Text = "Змінити пароль…" };
    private readonly Button _closeButton = new() { Text = "Закрити", DialogResult = DialogResult.Cancel };

    public UsersForm(UserService userService)
    {
        _userService = userService;

        Text = $"База даних користувачів — {AppInfo.WindowTitle}";
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        Size = new Size(820, 420);
        MinimumSize = new Size(640, 320);
        CancelButton = _closeButton;

        _grid.Columns.Add("UserName", "Ім'я користувача");
        _grid.Columns.Add("HasPassword", "Пароль задано");
        _grid.Columns.Add("Policy", "Тип паролю");
        _grid.Columns.Add("Created", "Створено");
        _grid.Columns.Add("Changed", "Пароль змінено");
        _grid.SelectionChanged += (_, _) => UpdateButtons();

        var buttons = Dialogs.CreateButtonRow(_addButton, _setPasswordButton, _changePasswordButton, _closeButton);
        buttons.Dock = DockStyle.Bottom;
        buttons.Padding = new Padding(8);

        // Поле лише для читання замість Label: довгий шлях не обрізається, його можна скопіювати.
        var locationLabel = new TextBox
        {
            Dock = DockStyle.Bottom,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = SystemColors.Control,
            ForeColor = SystemColors.GrayText,
            TabStop = false,
            Text = $"Файл бази даних: {_userService.DatabaseLocation}",
        };

        // Порядок важливий: елемент із Dock = Fill додається першим.
        Controls.Add(_grid);
        Controls.Add(locationLabel);
        Controls.Add(buttons);

        _addButton.Click += (_, _) => AddUser();
        _setPasswordButton.Click += (_, _) => EditPassword(PasswordFormMode.Create);
        _changePasswordButton.Click += (_, _) => EditPassword(PasswordFormMode.Change);

        RefreshGrid();
    }

    private User? SelectedUser =>
        _grid.CurrentRow?.Cells[0].Value is string name ? _userService.FindUser(name) : null;

    private void RefreshGrid(string? selectUserName = null)
    {
        _grid.Rows.Clear();
        foreach (var user in _userService.GetUsers())
        {
            int index = _grid.Rows.Add(
                user.UserName,
                user.HasPassword ? "Так" : "Ні",
                user.HasPassword ? user.PasswordPolicy.ToDisplayName() : "—",
                user.CreatedAt.ToString("g"),
                user.PasswordChangedAt?.ToString("g") ?? "—");

            if (string.Equals(user.UserName, selectUserName, StringComparison.OrdinalIgnoreCase))
                _grid.CurrentCell = _grid.Rows[index].Cells[0];
        }
        UpdateButtons();
    }

    /// <summary>«Створити» — лише для користувачів без паролю, «Змінити» — лише з паролем.</summary>
    private void UpdateButtons()
    {
        var user = SelectedUser;
        _setPasswordButton.Enabled = user is { HasPassword: false };
        _changePasswordButton.Enabled = user is { HasPassword: true };
    }

    private void AddUser()
    {
        string? userName = Dialogs.Prompt(this, "Новий користувач", "Ім'я нового користувача:");
        if (userName is null)
            return;

        var result = _userService.AddUser(userName);
        if (!result.Success)
        {
            Dialogs.Error(this, result.Message);
            return;
        }

        RefreshGrid(userName);
        if (Dialogs.Confirm(this, result.Message + "\n\nСтворити пароль для нового користувача зараз?"))
            EditPassword(PasswordFormMode.Create);
    }

    private void EditPassword(PasswordFormMode mode)
    {
        if (SelectedUser is not { } user)
            return;

        using var form = new PasswordForm(_userService, user, mode);
        if (form.ShowDialog(this) == DialogResult.OK)
            RefreshGrid(user.UserName);
    }
}
