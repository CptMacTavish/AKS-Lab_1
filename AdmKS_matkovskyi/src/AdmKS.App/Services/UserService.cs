// ============================================================================
// Файл: Services/UserService.cs
// Призначення: ГОЛОВНА ЛОГІКА РОБОТИ З КОРИСТУВАЧАМИ («двигун» програми).
//
//   • EnsureInitialUsers() — створення 5 початкових користувачів;
//   • AddUser()            — додавання нового користувача;
//   • SetInitialPassword() — створення (введення) паролю;
//   • ChangePassword()     — зміна паролю (потрібен поточний пароль);
//   • Authenticate()       — автентифікація (перевірка імені та паролю).
// Усі перевірки виконуються тут, а не у вікнах, тому вимоги до складного
// паролю неможливо обійти через інтерфейс.
// ============================================================================

using System.Text.RegularExpressions;
using AdmKS.Models;
using AdmKS.Security;
using AdmKS.Storage;

namespace AdmKS.Services;

/// <summary>
/// Бізнес-логіка роботи з користувачами: додавання, створення та зміна паролів,
/// автентифікація. Усі перевірки виконуються тут, а не у формах, тому вимоги
/// до паролів неможливо обійти через інтерфейс.
/// </summary>
public sealed class UserService
{
    // Ім'я: літери (будь-якого алфавіту), цифри, «_», «-», «.»; довжина 3–32.
    private static readonly Regex UserNameRegex = new(@"^[\p{L}\d_.\-]{3,32}$", RegexOptions.Compiled);

    private readonly IUserRepository _repository;

    public UserService(IUserRepository repository) => _repository = repository;

    public string DatabaseLocation => _repository.Location;

    public IReadOnlyList<User> GetUsers() => _repository.GetAll();

    public User? FindUser(string userName) => _repository.Find(userName.Trim());

    /// <summary>
    /// Створює початкових користувачів Prefix_1 … Prefix_N, яких ще немає в базі.
    /// Повторний виклик нічого не дублює.
    /// </summary>
    public void EnsureInitialUsers(string prefix, int count)
    {
        for (int i = 1; i <= count; i++)
        {
            string userName = $"{prefix}_{i}";
            if (_repository.Find(userName) is null)
                _repository.Add(new User { UserName = userName, CreatedAt = DateTime.Now });
        }
    }

    /// <summary>Додає нового користувача без паролю (пароль задається окремо).</summary>
    public OperationResult AddUser(string userName)
    {
        userName = userName.Trim();

        if (!UserNameRegex.IsMatch(userName))
            return OperationResult.Fail("Ім'я користувача має містити 3–32 символи: літери, цифри, «_», «-» або «.».");

        if (_repository.Find(userName) is not null)
            return OperationResult.Fail($"Користувач «{userName}» вже існує.");

        _repository.Add(new User { UserName = userName, CreatedAt = DateTime.Now });
        return OperationResult.Ok($"Користувача «{userName}» додано до бази даних.");
    }

    /// <summary>Створення (введення) паролю для користувача, у якого пароль ще не задано.</summary>
    public OperationResult SetInitialPassword(string userName, string newPassword, PasswordPolicy policy)
    {
        var user = _repository.Find(userName);
        if (user is null)
            return OperationResult.Fail($"Користувача «{userName}» не знайдено.");

        if (user.HasPassword)
            return OperationResult.Fail("Пароль уже задано. Для зміни потрібно вказати поточний пароль.");

        return ApplyPassword(user, newPassword, policy);
    }

    /// <summary>Зміна паролю: вимагає підтвердження поточним паролем.</summary>
    public OperationResult ChangePassword(string userName, string currentPassword, string newPassword, PasswordPolicy policy)
    {
        var user = _repository.Find(userName);
        if (user?.Password is null)
            return OperationResult.Fail($"Користувача «{userName}» не знайдено або пароль ще не задано.");

        if (!PasswordHasher.Verify(currentPassword, user.Password))
            return OperationResult.Fail("Поточний пароль введено невірно.");

        if (PasswordHasher.Verify(newPassword, user.Password))
            return OperationResult.Fail("Новий пароль має відрізнятися від поточного.");

        return ApplyPassword(user, newPassword, policy);
    }

    public AuthenticationResult Authenticate(string userName, string password)
    {
        var user = _repository.Find(userName.Trim());

        if (user is null)
            return new AuthenticationResult(AuthenticationStatus.UserNotFound, null);

        if (user.Password is null)
            return new AuthenticationResult(AuthenticationStatus.PasswordNotSet, user);

        return PasswordHasher.Verify(password, user.Password)
            ? new AuthenticationResult(AuthenticationStatus.Success, user)
            : new AuthenticationResult(AuthenticationStatus.InvalidPassword, null);
    }

    /// <summary>Спільна частина створення/зміни: перевірка вимог, хешування, збереження.</summary>
    private OperationResult ApplyPassword(User user, string newPassword, PasswordPolicy policy)
    {
        var validation = PasswordValidator.Validate(newPassword, policy);
        if (!validation.IsValid)
        {
            return OperationResult.Fail(
                $"Пароль не відповідає вимогам ({policy.ToDisplayName().ToLowerInvariant()} пароль):\n• "
                + string.Join("\n• ", validation.Errors));
        }

        user.Password = PasswordHasher.Hash(newPassword);
        user.PasswordPolicy = policy;
        user.PasswordChangedAt = DateTime.Now;
        _repository.Update(user);

        return OperationResult.Ok($"Пароль користувача «{user.UserName}» успішно збережено ({policy.ToDisplayName().ToLowerInvariant()}).");
    }
}
