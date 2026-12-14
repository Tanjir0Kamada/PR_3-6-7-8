using PR_3_6_7_8.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using PR_3_6_7_8.Services;

namespace PR_3_6_7_8.Pages
{
    public partial class Autho : Page
    {
        private DispatcherTimer lockoutTimer;
        private int secondsLeft = 0;

        // Храним счётчики и блокировки в памяти, т.к. в БД нет соответствующих полей
        private static readonly Dictionary<string, int> _failedAttempts
            = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, DateTime> _lockoutEnd
            = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        public Autho()
        {
            InitializeComponent();
            lockoutTimer = new DispatcherTimer();
            lockoutTimer.Interval = TimeSpan.FromSeconds(1);
            lockoutTimer.Tick += LockoutTimer_Tick;
        }

        // ---------- Гость ----------
        private void btnEnterGuests_Click(object sender, RoutedEventArgs e)
        {
            TimeSpan now = DateTime.Now.TimeOfDay;
            if (now < new TimeSpan(10, 0, 0) || now > new TimeSpan(19, 0, 0))
            {
                MessageBox.Show("Доступ запрещен. Рабочее время системы: с 10:00 до 19:00");
                return;
            }
            NavigationService.Navigate(new Client(null, "Гость"));
        }

        // ---------- Показать пароль ----------
        private void chkShowPassword_Checked(object sender, RoutedEventArgs e)
        {
            txtPasswordVisible.Text = psbPassword.Password;
            txtPasswordVisible.Visibility = Visibility.Visible;
            psbPassword.Visibility = Visibility.Collapsed;
        }

        private void chkShowPassword_Unchecked(object sender, RoutedEventArgs e)
        {
            psbPassword.Password = txtPasswordVisible.Text;
            txtPasswordVisible.Visibility = Visibility.Collapsed;
            psbPassword.Visibility = Visibility.Visible;
        }

        // ---------- Капча ----------
        private void GenerateCaptcha()
        {
            txtBlockCaptcha.Visibility = Visibility.Visible;
            txtboxCaptcha.Visibility = Visibility.Visible;
            string captchaText = CaptchaGenerator.GenerateCaptchaText(6);
            txtBlockCaptcha.Text = "Капча: " + captchaText;
        }

        // ---------- Вход ----------
        private void btnEnter_Click(object sender, RoutedEventArgs e)
        {
            if (secondsLeft > 0) return;

            TimeSpan now = DateTime.Now.TimeOfDay;
            TimeSpan startWork = new TimeSpan(10, 0, 0);
            TimeSpan endWork = new TimeSpan(19, 0, 0);

            if (now < startWork || now > endWork)
            {
                MessageBox.Show("Доступ запрещен. Рабочее время системы: с 10:00 до 19:00");
                return;
            }

            string login = txtLogin.Text.Trim();
            string password = psbPassword.Visibility == Visibility.Visible
                ? psbPassword.Password
                : txtPasswordVisible.Text;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Введите логин и пароль!");
                return;
            }

            // Проверка блокировки из памяти
            if (_lockoutEnd.TryGetValue(login, out DateTime endTime) && endTime > DateTime.Now)
            {
                TimeSpan remaining = endTime - DateTime.Now;
                StartLockout((int)Math.Ceiling(remaining.TotalSeconds));
                return;
            }

            string hashedPassword = HashPasswords.GetHash(password);

            using (var db = new AutoCenterEntities())
            {
                var account = db.Accounts.FirstOrDefault(a => a.Login == login);

                bool isSuccess = false;
                string failReason = null;

                // Капча
                if (txtBlockCaptcha.Visibility == Visibility.Visible)
                {
                    string currentCaptcha = txtBlockCaptcha.Text.Replace("Капча: ", "").Trim();
                    if (txtboxCaptcha.Text.Trim() != currentCaptcha)
                        failReason = "Неверная капча";
                }

                if (failReason == null)
                {
                    if (account != null && account.Password != null)
                    {
                        // Сравниваем строкой, без преобразования в байты
                        if (string.Equals(account.Password, hashedPassword, StringComparison.OrdinalIgnoreCase))
                            isSuccess = true;
                        else
                            failReason = "Неверный пароль";
                    }
                    else
                    {
                        failReason = "Пользователь не найден";
                    }
                }

                if (isSuccess)
                {
                    // Сбрасываем счётчики в памяти
                    _failedAttempts.Remove(login);
                    _lockoutEnd.Remove(login);

                    MessageBox.Show("Вы успешно вошли!");

                    // Accounts связан с Employees
                    var employee = db.Employees.FirstOrDefault(emp => emp.ID_Account == account.ID_Account);

                    string role = "Сотрудник";
                    if (employee != null)
                    {
                        var prof = db.Professions.FirstOrDefault(p => p.ID_Profession == employee.ID_Profession);
                        if (prof != null && prof.Name.Contains("Администратор"))
                            role = "Администратор";
                    }

                    LoadPage(role, account, employee);
                }
                else
                {
                    // Увеличиваем счётчик в памяти
                    if (!_failedAttempts.ContainsKey(login))
                        _failedAttempts[login] = 0;

                    _failedAttempts[login]++;

                    if (_failedAttempts[login] >= 3)
                    {
                        int extraLevel = _failedAttempts[login] - 3;
                        int lockoutSeconds = 30 * (int)Math.Pow(2, extraLevel);
                        _lockoutEnd[login] = DateTime.Now.AddSeconds(lockoutSeconds);

                        MessageBox.Show($"Превышено число попыток! Блокировка на {lockoutSeconds} секунд.");
                        StartLockout(lockoutSeconds);
                    }
                    else
                    {
                        MessageBox.Show($"Неверный логин или пароль! Осталось попыток: {3 - _failedAttempts[login]}");
                        GenerateCaptcha();
                        psbPassword.Clear();
                        txtPasswordVisible.Clear();
                    }
                }
            }
        }

        private void StartLockout(int seconds)
        {
            secondsLeft = seconds;
            txtLockoutTimer.Visibility = Visibility.Visible;
            txtAttemptsLeft.Visibility = Visibility.Collapsed;
            txtLogin.IsEnabled = false;
            psbPassword.IsEnabled = false;
            txtPasswordVisible.IsEnabled = false;
            txtboxCaptcha.IsEnabled = false;
            btnEnter.IsEnabled = false;
            chkShowPassword.IsEnabled = false;
            UpdateLockoutText();
            lockoutTimer.Start();
        }

        private void LockoutTimer_Tick(object sender, EventArgs e)
        {
            secondsLeft--;
            if (secondsLeft <= 0)
            {
                lockoutTimer.Stop();
                txtLockoutTimer.Visibility = Visibility.Collapsed;
                txtLogin.IsEnabled = true;
                psbPassword.IsEnabled = true;
                txtPasswordVisible.IsEnabled = true;
                txtboxCaptcha.IsEnabled = true;
                btnEnter.IsEnabled = true;
                chkShowPassword.IsEnabled = true;
                txtboxCaptcha.Clear();
            }
            else UpdateLockoutText();
        }

        private void UpdateLockoutText()
        {
            txtLockoutTimer.Text = $"Повторный ввод доступен через: {secondsLeft} сек.";
        }

        // ---------- Навигация ----------
        private void LoadPage(string role, Accounts user, Employees employee)
        {
            if (user == null)
            {
                NavigationService.Navigate(new Client(null, "Гость"));
                return;
            }

            switch (role)
            {
                case "Администратор":
                    MessageBox.Show("Страница администратора в разработке");
                    break;
                default:
                    NavigationService.Navigate(new Client(user, employee, role));
                    break;
            }
        }
    }
}