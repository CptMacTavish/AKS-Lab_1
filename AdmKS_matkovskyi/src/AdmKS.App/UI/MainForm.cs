// ============================================================================
// Файл: UI/MainForm.cs
// Призначення: ГОЛОВНЕ ВІКНО програми із заголовком «АКС_Матковський».
//
//   • при відкритті показує вікно входу; без входу програма закривається;
//   • меню: Файл, Користувачі, Дослідження, Про автора;
//   • у центрі та в рядку стану — ім'я користувача, який увійшов,
//     тип його паролю і час входу.
// ============================================================================

using AdmKS.Models;
using AdmKS.Services;

namespace AdmKS.UI;

/// <summary>
/// Головне вікно. Заголовок — «АКС_Матковський».
/// Після автентифікації відображає ім'я користувача, який увійшов.
/// </summary>
public sealed class MainForm : Form
{
    private readonly UserService _userService;
    private User? _currentUser;
    private DateTime _loginTime;

    private readonly Label _welcomeLabel = new()
    {
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleCenter,
        Font = new Font("Segoe UI", 16F),
    };
    private readonly ToolStripStatusLabel _statusLabel = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };

    // Пункти меню, доступні лише автентифікованому користувачу.
    private readonly ToolStripMenuItem _usersMenu = new("&Користувачі");
    private readonly ToolStripMenuItem _researchMenu = new("&Дослідження");
    private readonly ToolStripMenuItem _logoutItem = new("Ви&йти з облікового запису");

    public MainForm(UserService userService)
    {
        _userService = userService;

        Text = AppInfo.WindowTitle;
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(760, 460);
        MinimumSize = new Size(560, 360);

        var menu = BuildMenu();
        var statusStrip = new StatusStrip();
        statusStrip.Items.Add(_statusLabel);

        // Порядок важливий для Dock: спочатку Fill, потім меню і рядок стану.
        Controls.Add(_welcomeLabel);
        Controls.Add(menu);
        Controls.Add(statusStrip);
        MainMenuStrip = menu;

        UpdateUiState();

        // Автентифікація при запуску: без входу застосунок закривається.
        Shown += (_, _) =>
        {
            if (!Login() && !IsDisposed)
                Close();
        };
    }

    private MenuStrip BuildMenu()
    {
        var fileMenu = new ToolStripMenuItem("&Файл");
        fileMenu.DropDownItems.Add(new ToolStripMenuItem("&Змінити користувача…", null, (_, _) => Login()));
        _logoutItem.Click += (_, _) => Logout();
        fileMenu.DropDownItems.Add(_logoutItem);
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        fileMenu.DropDownItems.Add(new ToolStripMenuItem("В&ихід", null, (_, _) => Close()));

        _usersMenu.DropDownItems.Add(new ToolStripMenuItem("&База даних користувачів…", null, (_, _) => ShowUsers()));
        _usersMenu.DropDownItems.Add(new ToolStripMenuItem("З&мінити мій пароль…", null, (_, _) => ChangeOwnPassword()));

        _researchMenu.DropDownItems.Add(new ToolStripMenuItem("&Кількість комбінацій паролів…", null, (_, _) => ShowCombinations()));

        // «Про автора» — окремий пункт верхнього рівня меню.
        var aboutItem = new ToolStripMenuItem("&Про автора", null, (_, _) => ShowAbout());

        var menu = new MenuStrip();
        menu.Items.AddRange(new ToolStripItem[] { fileMenu, _usersMenu, _researchMenu, aboutItem });
        return menu;
    }

    /// <summary>
    /// Показує вікно входу. Повертає true, якщо вхід виконано.
    /// Якщо вичерпано спроби — застосунок закривається.
    /// </summary>
    private bool Login()
    {
        using var loginForm = new LoginForm(_userService);
        var dialogResult = loginForm.ShowDialog(this);

        if (loginForm.AttemptsExhausted)
        {
            Close();
            return false;
        }

        if (dialogResult != DialogResult.OK || loginForm.AuthenticatedUser is null)
            return _currentUser is not null; // скасування «Змінити користувача» залишає поточного

        _currentUser = loginForm.AuthenticatedUser;
        _loginTime = DateTime.Now;
        UpdateUiState();
        return true;
    }

    private void Logout()
    {
        _currentUser = null;
        UpdateUiState();

        if (!Login() && !IsDisposed)
            Close();
    }

    /// <summary>Оновлює текст вікна та доступність меню залежно від того, чи виконано вхід.</summary>
    private void UpdateUiState()
    {
        bool authenticated = _currentUser is not null;
        _usersMenu.Enabled = authenticated;
        _researchMenu.Enabled = authenticated;
        _logoutItem.Enabled = authenticated;

        if (_currentUser is null)
        {
            _welcomeLabel.Text = "Користувач не автентифікований";
            _welcomeLabel.ForeColor = SystemColors.GrayText;
            _statusLabel.Text = "Вхід не виконано";
            return;
        }

        _welcomeLabel.Text = $"Вітаємо, {_currentUser.UserName}!\nВи успішно пройшли автентифікацію.";
        _welcomeLabel.ForeColor = SystemColors.ControlText;
        _statusLabel.Text =
            $"Користувач: {_currentUser.UserName}   |   Тип паролю: {_currentUser.PasswordPolicy.ToDisplayName()}   |   Вхід: {_loginTime:g}";
    }

    private void ShowUsers()
    {
        using var form = new UsersForm(_userService);
        form.ShowDialog(this);
        RefreshCurrentUser();
    }

    private void ChangeOwnPassword()
    {
        if (_currentUser is null)
            return;

        using var form = new PasswordForm(_userService, _currentUser, PasswordFormMode.Change);
        if (form.ShowDialog(this) == DialogResult.OK)
            RefreshCurrentUser();
    }

    private void ShowCombinations()
    {
        using var form = new CombinationsForm();
        form.ShowDialog(this);
    }

    private void ShowAbout() =>
        MessageBox.Show(this,
            $"Програму розробив:\n\nстудент групи {AppInfo.AuthorGroup}\n{AppInfo.AuthorLastName} {AppInfo.AuthorFirstName}",
            "Про автора", MessageBoxButtons.OK, MessageBoxIcon.Information);

    /// <summary>Перечитує дані поточного користувача (наприклад, після зміни паролю).</summary>
    private void RefreshCurrentUser()
    {
        if (_currentUser is not null)
            _currentUser = _userService.FindUser(_currentUser.UserName);
        UpdateUiState();
    }
}
