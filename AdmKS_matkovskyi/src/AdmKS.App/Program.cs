// ============================================================================
// Файл: Program.cs
// Призначення: ТОЧКА ВХОДУ — з цього файлу Windows починає виконання програми.
//
// Послідовність дій при запуску:
//   1. Відкриває базу даних користувачів (Database\users.json).
//   2. Якщо в базі ще немає користувачів Matkovskyi_1 … Matkovskyi_5 — створює їх.
//   3. Відкриває головне вікно (MainForm), яке одразу просить увійти.
// Якщо базу відкрити не вдалося — показує помилку і завершує роботу.
// ============================================================================

using AdmKS.Services;
using AdmKS.Storage;
using AdmKS.UI;

namespace AdmKS;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Налаштування WinForms (High DPI, візуальні стилі, шрифт) згенеровані SDK з .csproj.
        ApplicationConfiguration.Initialize();

        UserService userService;
        try
        {
            // Композиція залежностей: сховище -> сервіс -> UI.
            // Щоб змінити формат бази (наприклад, на SQLite), достатньо
            // реалізувати IUserRepository і підставити його тут.
            var repository = new JsonUserRepository(AppPaths.UserDatabaseFile);
            userService = new UserService(repository);

            // Створюємо 5 початкових користувачів, якщо їх ще немає в базі.
            userService.EnsureInitialUsers(AppInfo.InitialUserPrefix, AppInfo.InitialUserCount);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не вдалося відкрити базу даних користувачів:\n{AppPaths.UserDatabaseFile}\n\n{ex.Message}",
                AppInfo.WindowTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Application.Run(new MainForm(userService));
    }
}
