using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;

namespace CurrencyConverter2
{
    public class ViewModel : INotifyPropertyChanged
    {
        private readonly ICurrencyService _currencyService;
        private DateTime _selectedDate;
        private List<Currency> _currencies;
        private Currency _selectedFromCurrency;
        private Currency _selectedToCurrency;
        private decimal _sum; 
        private decimal _convertedAmount;
        private bool _isLoading;
        private string _statusMessage;

        public event PropertyChangedEventHandler PropertyChanged;

        public DateTime SelectedDate
        {
            get => _selectedDate;
            set
            {
                if (_selectedDate != value.Date)
                {
                    _selectedDate = value.Date;
                    OnPropertyChanged();
                    _ = LoadCurrenciesAsync();
                }
            }
        }
        public DateTime MaxDate => DateTime.Today;
        public DateTime MinDate => new DateTime(1991, 1, 1);

        public List<Currency> Currencies
        {
            get => _currencies;
            set
            {
                _currencies = value;
                OnPropertyChanged();
            }
        }
        public Currency SelectedFromCurrency
        {
            get => _selectedFromCurrency;
            set
            {
                if (_selectedFromCurrency != value)
                {
                    _selectedFromCurrency = value;
                    OnPropertyChanged();
                    ConvertCurrency();
                }
            }
        }
        public Currency SelectedToCurrency
        {
            get => _selectedToCurrency;
            set
            {
                if (_selectedToCurrency != value)
                {
                    _selectedToCurrency = value;
                    OnPropertyChanged();
                    ConvertCurrency();
                }
            }
        }

        public decimal Sum 
        {
            get => _sum;
            set
            {
                if (_sum != value)
                {
                    _sum = value;
                    OnPropertyChanged();
                    ConvertCurrency();
                }
            }
        }
        public decimal ConvertedAmount
        {
            get => _convertedAmount;
            set
            {
                _convertedAmount = value;
                OnPropertyChanged();
            }
        }
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                OnPropertyChanged();
            }
        }
        public string StatusMessage
        {
            get => _statusMessage;
            set
            {
                _statusMessage = value;
                OnPropertyChanged();
            }
        }

        public ICommand LoadDataCommand { get; }
        public ICommand SwapCurrenciesCommand { get; }
        public ICommand DataUpdate { get; }

        public ViewModel(ICurrencyService currencyService)
        {
            _currencyService = currencyService;

            _selectedDate = DateTime.Today;
            _sum = 1; // Инициализация суммы по умолчанию

            LoadDataCommand = new Command(async () => await LoadCurrenciesAsync());
            SwapCurrenciesCommand = new Command(SwapCurrencies);
            DataUpdate = new Command(async () => await LoadCurrenciesAsync());

            _ = LoadCurrenciesAsync(); // первичная загрузка
        }

        private async Task LoadCurrenciesAsync()
        {
            if (IsLoading) return; 

            DateTime currentDate = SelectedDate;
            DateTime minDate = new DateTime(2000, 1, 1); 

            bool dataFound = false;

            while (currentDate >= minDate)
            {
                try
                {
                    IsLoading = true;
                    StatusMessage = $"Загрузка курсов на {currentDate:dd.MM.yyyy}...";

                    var response = await _currencyService.GetExchangeRatesAsync(currentDate);

                    if (response != null && response.Valute != null && response.Valute.Count > 0)
                    {
                        // Данные есть 
                        var currencies = _currencyService.GetCurrenciesFromResponse(response);
                        Currencies = currencies;
                        SelectedDate = response.Date.Date;

                        // Устанавливаем валюты по умолчанию
                        if (SelectedFromCurrency == null)
                            SelectedFromCurrency = Currencies.FirstOrDefault(c => c.CharCode == "RUB") ?? Currencies.FirstOrDefault();

                        if (SelectedToCurrency == null)
                            SelectedToCurrency = Currencies.FirstOrDefault(c => c.CharCode == "USD") ?? Currencies.FirstOrDefault();

                        ConvertCurrency();

                        StatusMessage = $"Курсы на {SelectedDate:dd.MM.yyyy}";
                        dataFound = true;
                        break; 
                    }
                    else
                    {
                        // Нет данных — ищем более раннюю дату
                        currentDate = currentDate.AddDays(-1);
                    }
                }
                catch (Exception ex)
                {
                    // Аналогично при ошибке 
                    currentDate = currentDate.AddDays(-1);
                }
                finally
                {
                    IsLoading = false;
                }
            }

            if (!dataFound)
            {
                StatusMessage = $"Данные за выбранную дату и более ранние не найдены.";
                Currencies = new List<Currency>();
            }
        }

        private void ConvertCurrency()
        {
            if (SelectedFromCurrency == null || SelectedToCurrency == null || Sum <= 0)
                return;

            try
            {
                ConvertedAmount = _currencyService.ConvertWithRates(
                    Sum,
                    SelectedFromCurrency,
                    SelectedToCurrency);
            }
            catch (Exception ex)
            {
                StatusMessage = "Ошибка конвертации";
                ConvertedAmount = 0;
                Console.WriteLine($"Ошибка конвертации: {ex.Message}");
            }
        }

        private void SwapCurrencies()
        {
            (SelectedFromCurrency, SelectedToCurrency) = (SelectedToCurrency, SelectedFromCurrency);
        }

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}