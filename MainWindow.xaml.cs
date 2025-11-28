using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Bank
{
    public partial class MainWindow : Window
    {
        // Баланс банкомата (1 миллион рублей)
        private decimal _atmBalance = 1000000m;

        // Максимальная сумма за одну операцию
        private const decimal MAX_OPERATION_AMOUNT = 50000m;

        // Фиксированные номиналы
        private readonly List<int> _fixedDenominations = new List<int> { 5000, 2000, 1000, 500, 200, 100, 50 };

        public MainWindow()
        {
            InitializeComponent();
            UpdateBalanceDisplay();
            InitializeDenominations();
        }

        private void InitializeDenominations()
        {
            // Устанавливаем фиксированные номиналы
            DenominationsTextBox.Text = string.Join(", ", _fixedDenominations);
        }

        private void UpdateBalanceDisplay()
        {
            AtmBalanceTextBlock.Text = $"{_atmBalance:N0} руб.";

            // Меняем цвет в зависимости от состояния баланса
            if (_atmBalance == 0)
                AtmBalanceTextBlock.Foreground = System.Windows.Media.Brushes.Red;
            else if (_atmBalance < 200000)
                AtmBalanceTextBlock.Foreground = System.Windows.Media.Brushes.Orange;
            else if (_atmBalance < 500000)
                AtmBalanceTextBlock.Foreground = System.Windows.Media.Brushes.DarkOrange;
            else
                AtmBalanceTextBlock.Foreground = System.Windows.Media.Brushes.DarkGreen;
        }

        private void WithdrawAllButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_atmBalance == 0)
                {
                    MessageBox.Show("Банкомат пуст! Нечего снимать.", "Информация",
                                  MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // Устанавливаем сумму равной всему балансу
                int withdrawAmount = (int)_atmBalance;
                AmountTextBox.Text = withdrawAmount.ToString();

                // Автоматически выполняем расчет
                ProcessWithdrawal(withdrawAmount);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при попытке снять все деньги: {ex.Message}", "Ошибка",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void QuickAmount_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button)
            {
                string amountText = button.Content.ToString().Replace(" ", "");
                AmountTextBox.Text = amountText;
            }
        }

        private void CalculateButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int amount = int.Parse(AmountTextBox.Text);
                ProcessWithdrawal(amount);
            }
            catch (FormatException)
            {
                MessageBox.Show("Пожалуйста, введите корректное числовое значение.", "Ошибка формата",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Произошла ошибка: {ex.Message}", "Ошибка",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ProcessWithdrawal(int amount)
        {
            // 1. Проверка валидности данных
            if (amount <= 0)
            {
                MessageBox.Show("Сумма должна быть положительным числом.", "Ошибка",
                              MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 2. Проверка лимитов банкомата
            if (!ValidateAmount(amount))
            {
                return;
            }

            // 3. Решение задачи с помощью жадного алгоритма
            var result = SolveWithGreedy(amount, _fixedDenominations);

            // 4. Отображение результата
            DisplayResult(result, amount);
        }

        private bool ValidateAmount(int amount)
        {
            // Проверка максимальной суммы за операцию
            if (amount > MAX_OPERATION_AMOUNT)
            {
                MessageBox.Show($"Максимальная сумма за одну операцию: {MAX_OPERATION_AMOUNT:N0} руб.",
                              "Превышен лимит", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            // Проверка достаточности средств в банкомате
            if (amount > _atmBalance)
            {
                MessageBox.Show($"В банкомате недостаточно средств!\nДоступно: {_atmBalance:N0} руб.\nЗапрошено: {amount:N0} руб.",
                              "Недостаточно средств", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            // Проверка кратности суммы (минимальный номинал 50 руб.)
            if (amount % 50 != 0)
            {
                MessageBox.Show("Сумма должна быть кратной 50 рублям!", "Некорректная сумма",
                              MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        private Dictionary<int, int> SolveWithGreedy(int amount, List<int> denominations)
        {
            var result = new Dictionary<int, int>();

            // Инициализируем словарь нулями
            foreach (var denom in denominations)
            {
                result[denom] = 0;
            }

            int remaining = amount;

            // Жадный алгоритм - берем самые крупные купюры
            foreach (var denom in denominations.OrderByDescending(x => x))
            {
                if (remaining >= denom)
                {
                    int count = remaining / denom;
                    result[denom] = count;
                    remaining -= count * denom;
                }

                // Если сумма собрана полностью, выходим из цикла
                if (remaining == 0)
                    break;
            }

            return result;
        }

        private void DisplayResult(Dictionary<int, int> result, int requestedAmount)
        {
            // Очищаем предыдущие результаты
            ResultListBox.Items.Clear();

            // Добавляем только те номиналы, которые были использованы
            int totalNotes = 0;
            int totalAmount = 0;

            foreach (var kvp in result.OrderByDescending(x => x.Key))
            {
                if (kvp.Value > 0)
                {
                    string line = $"{kvp.Key} руб. × {kvp.Value} шт. = {kvp.Key * kvp.Value} руб.";
                    ResultListBox.Items.Add(line);
                    totalNotes += kvp.Value;
                    totalAmount += kvp.Key * kvp.Value;
                }
            }

            // Проверяем, удалось ли собрать полную сумму
            if (totalAmount < requestedAmount)
            {
                int remaining = requestedAmount - totalAmount;
                ResultListBox.Items.Add($"");
                ResultListBox.Items.Add($"⚠️ Невозможно выдать полную сумму!");
                ResultListBox.Items.Add($"Остаток: {remaining} руб.");

                TotalNotesTextBlock.Text = $"Выдано купюр: {totalNotes}";
                TotalAmountTextBlock.Text = $"Выдано суммы: {totalAmount} руб. (запрошено: {requestedAmount} руб.)";
                TotalAmountTextBlock.Foreground = System.Windows.Media.Brushes.Red;
            }
            else
            {
                // Обновляем баланс банкомата
                _atmBalance -= totalAmount;
                UpdateBalanceDisplay();

                TotalNotesTextBlock.Text = $"Всего купюр: {totalNotes}";
                TotalAmountTextBlock.Text = $"Общая сумма: {totalAmount} руб.";
                TotalAmountTextBlock.Foreground = System.Windows.Media.Brushes.DarkGreen;

                // Показываем сообщение об успехе
                if (totalNotes > 0)
                {
                    ResultListBox.Items.Add($"");
                    ResultListBox.Items.Add($"✅ Операция выполнена успешно!");
                    ResultListBox.Items.Add($"Остаток в банкомате: {_atmBalance:N0} руб.");

                    string message = $"Сумма {requestedAmount} руб. успешно выдана!\n" +
                                   $"Количество купюр: {totalNotes}\n" +
                                   $"Остаток в банкомате: {_atmBalance:N0} руб.";

                    if (_atmBalance == 0)
                    {
                        message += "\n\n💡 Банкомат пуст!";
                    }

                    MessageBox.Show(message, "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }

            // Если не удалось выдать ни одной купюры
            if (totalNotes == 0 && totalAmount == 0)
            {
                ResultListBox.Items.Add("Невозможно выдать указанную сумму доступными номиналами");
                ResultListBox.Items.Add("Попробуйте сумму, кратную 50 рублям");
                TotalNotesTextBlock.Text = "Купюр не выдано";
                TotalAmountTextBlock.Text = "Сумма не выдана";
                TotalAmountTextBlock.Foreground = System.Windows.Media.Brushes.Red;
            }
        }
    }
}