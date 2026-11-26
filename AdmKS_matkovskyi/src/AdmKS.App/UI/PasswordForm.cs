// ============================================================================
// Файл: UI/PasswordForm.cs
// Призначення: ВІКНО СТВОРЕННЯ / ЗМІНИ ПАРОЛЮ.
//
//   • перемикач «Простий / Складний»;
//   • поля нового паролю і підтвердження (+ поточного — при зміні);
//   • підказка в реальному часі: довжина, використані набори символів,
//     відповідає пароль вимогам чи ні.
// ============================================================================

using AdmKS.Models;
using AdmKS.Security;
using AdmKS.Services;

namespace AdmKS.UI;

public enum PasswordFormMode
{
    /// <summary>Створення (введення) паролю для користувача без паролю.</summary>
    Create,

    /// <summary>Зміна існуючого паролю (потрібен поточний пароль).</summary>
    Change,
}

/// <summary>
/// Вікно створення/зміни паролю з вибором типу (простий/складний)
/// і живою підказкою, чи відповідає пароль вимогам.
/// </summary>
public sealed class PasswordForm : Form
{
    private readonly UserService _userService;
    private readonly User _user;
    private readonly PasswordFormMode _mode;

    private readonly TextBox _currentPasswordBox = NewPasswordBox();
    private readonly TextBox _newPasswordBox = NewPasswordBox();
    private readonly TextBox _confirmPasswordBox = NewPasswordBox();
    private readonly RadioButton _simpleRadio = new() { Text = PasswordPolicy.Simple.ToDisplayName(), AutoSize = true };
    private readonly RadioButton _complexRadio = new() { Text = PasswordPolicy.Complex.ToDisplayName(), AutoSize = true };
    private readonly CheckBox _showPasswordsCheck = new() { Text = "Показати паролі", AutoSize = true };
    private readonly Label _analysisLabel = new() { AutoSize = true, MaximumSize = new Size(420, 0) };

    public PasswordForm(UserService userService, User user, PasswordFormMode mode)
    {
        _userService = userService;
        _user = user;
        _mode = mode;

        var layout = Dialogs.CreateFormLayout();

        Dialogs.AddRow(layout, "Користувач:", new Label
        {
            Text = user.UserName,
            AutoSize = true,
            Font = new Font(Font, FontStyle.Bold),
            Margin = new Padding(3, 6, 3, 3),
        });

        if (mode == PasswordFormMode.Change)
            Dialogs.AddRow(layout, "Поточний пароль:", _currentPasswordBox);

        var policyPanel = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        policyPanel.Controls.AddRange(new Control[] { _simpleRadio, _complexRadio });
        Dialogs.AddRow(layout, "Тип паролю:", policyPanel);

        Dialogs.AddRow(layout, "Новий пароль:", _newPasswordBox);
        Dialogs.AddRow(layout, "Підтвердження:", _confirmPasswordBox);

        layout.Controls.Add(new Label());          // порожня клітинка під підписами
        layout.Controls.Add(_showPasswordsCheck);

        var hint = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(420, 0),
            ForeColor = SystemColors.GrayText,
            Margin = new Padding(3, 10, 3, 3),
            Text = "Простий — будь-яка довжина і будь-які символи.\n" +
                   $"Складний — не менше {PasswordValidator.ComplexMinLength} символів і щонайменше " +
                   $"{PasswordValidator.ComplexMinCharacterSets} з 4 наборів: цифри, латинські літери, " +
                   "українські літери, спецсимволи.",
        };
        AddFullWidth(layout, hint);
        AddFullWidth(layout, _analysisLabel);

        var okButton = new Button { Text = "Зберегти" };
        var cancelButton = new Button { Text = "Скасувати", DialogResult = DialogResult.Cancel };
        okButton.Click += (_, _) => Save();
        AddFullWidth(layout, Dialogs.CreateButtonRow(okButton, cancelButton));

        string title = mode == PasswordFormMode.Create ? "Створення паролю" : "Зміна паролю";
        Dialogs.ConfigureDialog(this, title, layout);
        AcceptButton = okButton;
        CancelButton = cancelButton;

        // За замовчуванням — тип, з яким пароль було задано востаннє.
        (user.PasswordPolicy == PasswordPolicy.Complex ? _complexRadio : _simpleRadio).Checked = true;

        // Перерахунок підказки при будь-якій зміні паролю або типу.
        _newPasswordBox.TextChanged += (_, _) => UpdateAnalysis();
        _simpleRadio.CheckedChanged += (_, _) => UpdateAnalysis();
        _showPasswordsCheck.CheckedChanged += (_, _) => TogglePasswordVisibility();
        UpdateAnalysis();
    }

    private PasswordPolicy SelectedPolicy => _complexRadio.Checked ? PasswordPolicy.Complex : PasswordPolicy.Simple;

    private static TextBox NewPasswordBox() => new() { Width = 260, UseSystemPasswordChar = true };

    private static void AddFullWidth(TableLayoutPanel layout, Control control)
    {
        layout.Controls.Add(control);
        layout.SetColumnSpan(control, 2);
    }

    private void TogglePasswordVisibility()
    {
        bool hide = !_showPasswordsCheck.Checked;
        _currentPasswordBox.UseSystemPasswordChar = hide;
        _newPasswordBox.UseSystemPasswordChar = hide;
        _confirmPasswordBox.UseSystemPasswordChar = hide;
    }

    /// <summary>
    /// Показує довжину паролю, використані набори символів і результат перевірки.
    /// Це лише підказка — остаточна перевірка виконується в UserService.
    /// </summary>
    private void UpdateAnalysis()
    {
        string password = _newPasswordBox.Text;
        var result = PasswordValidator.Validate(password, SelectedPolicy);

        string sets = result.UsedSets.Count == 0
            ? "—"
            : string.Join(", ", result.UsedSets.Select(k => CharacterSets.Get(k).ShortName));

        string status = result.IsValid
            ? "✔ Пароль відповідає вимогам."
            : "✖ " + string.Join("\n✖ ", result.Errors);

        _analysisLabel.Text = $"Довжина: {password.Length}.  Набори символів ({result.UsedSets.Count}): {sets}\n{status}";
        _analysisLabel.ForeColor = result.IsValid ? Color.ForestGreen : Color.Firebrick;
    }

    private void Save()
    {
        if (_newPasswordBox.Text != _confirmPasswordBox.Text)
        {
            Dialogs.Error(this, "Новий пароль і підтвердження не збігаються.");
            _confirmPasswordBox.Focus();
            return;
        }

        var result = _mode == PasswordFormMode.Create
            ? _userService.SetInitialPassword(_user.UserName, _newPasswordBox.Text, SelectedPolicy)
            : _userService.ChangePassword(_user.UserName, _currentPasswordBox.Text, _newPasswordBox.Text, SelectedPolicy);

        if (!result.Success)
        {
            // Сервіс повторно перевіряє вимоги, тож порушити їх неможливо навіть в обхід підказки.
            Dialogs.Error(this, result.Message);
            return;
        }

        Dialogs.Info(this, result.Message);
        DialogResult = DialogResult.OK;
    }
}
