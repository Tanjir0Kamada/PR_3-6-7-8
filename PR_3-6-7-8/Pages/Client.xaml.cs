using PR_3_6_7_8.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace PR_3_6_7_8.Pages
{
    /// <summary>
    /// Логика взаимодействия для Client.xaml
    /// </summary>
    public partial class Client : Page
    {
        private DispatcherTimer _timer;
        private Accounts _currentUser;
        private Employees _currentEmployee;
        private string _role;

        public Client(Accounts user, string role)
        {
            InitializeComponent();
            _currentUser = user;
            _currentEmployee = null;
            _role = role;

            if (user == null)
            {
                txtGreeting.Text = "Здравствуйте, Гость!";
                txtRole.Text = "Гость";
            }
            else
            {
                using (var db = new AutoCenterEntities())
                {
                    _currentEmployee = db.Employees
                        .FirstOrDefault(e => e.ID_Account == user.ID_Account);
                }

                string fio = _currentEmployee != null
                    ? string.Join(" ", new[] { _currentEmployee.LastName, _currentEmployee.FirstName, _currentEmployee.Patronymic }
                        .Where(s => !string.IsNullOrWhiteSpace(s)))
                    : user.Login;

                UpdateGreeting(fio);
                txtRole.Text = "Роль: " + role;
            }

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += Timer_Tick;
            _timer.Start();
        }

        // Перегрузка для гостя
        public Client(Accounts user, Employees employee, string role) : this(user, role)
        {
            _currentEmployee = employee;
            if (employee != null)
            {
                string fio = string.Join(" ", new[] { employee.LastName, employee.FirstName, employee.Patronymic }
                    .Where(s => !string.IsNullOrWhiteSpace(s)));
                UpdateGreeting(fio);
            }
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            DateTime now = DateTime.Now;
            txtCurrentTime.Text = "Текущее время: " + now.ToString("HH:mm:ss");

            TimeSpan endWork = new TimeSpan(19, 0, 1);
            TimeSpan timeLeft = endWork - now.TimeOfDay;

            if (timeLeft.TotalSeconds > 0)
            {
                txtCountdown.Text = $"До конца рабочего дня: {timeLeft.Hours:D2}:{timeLeft.Minutes:D2}:{timeLeft.Seconds:D2}";
            }
            else
            {
                _timer.Stop();
                MessageBox.Show("Рабочий день окончен. Сеанс завершен.");
                NavigationService.Navigate(new Autho());
                return;
            }

            if (_currentEmployee != null)
            {
                string fio = string.Join(" ", new[] { _currentEmployee.LastName, _currentEmployee.FirstName, _currentEmployee.Patronymic }
                    .Where(s => !string.IsNullOrWhiteSpace(s)));
                UpdateGreeting(fio);
            }
        }

        private void UpdateGreeting(string fio)
        {
            TimeSpan now = DateTime.Now.TimeOfDay;

            if (now >= new TimeSpan(10, 0, 0) && now <= new TimeSpan(12, 0, 59))
                txtGreeting.Text = $"Доброе утро, {fio}!";
            else if (now >= new TimeSpan(12, 1, 0) && now <= new TimeSpan(17, 0, 59))
                txtGreeting.Text = $"Добрый день, {fio}!";
            else if (now >= new TimeSpan(17, 1, 0) && now <= new TimeSpan(19, 0, 0))
                txtGreeting.Text = $"Добрый вечер, {fio}!";
        }

        private void btnLogout_Click(object sender, RoutedEventArgs e)
        {
            _timer.Stop();
            NavigationService.Navigate(new Autho());
        }

        private void Page_Unloaded(object sender, RoutedEventArgs e)
        {
            _timer?.Stop();
        }
    }
}
