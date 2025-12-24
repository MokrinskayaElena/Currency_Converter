using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace CurrencyConverter2
{
    public interface ICurrencyService
    {
        Task<ListСurrencies> GetExchangeRatesAsync(DateTime date);
        Task<List<Currency>> GetAvailableCurrenciesAsync(DateTime date);
        List<Currency> GetCurrenciesFromResponse(ListСurrencies response);
        decimal ConvertWithRates(decimal amount, Currency fromCurrency, Currency toCurrency);
    }

    public class CurrencyService : ICurrencyService
    {
        private readonly HttpClient _httpClient;
        private readonly JsonSerializerOptions _jsonOptions;

        public CurrencyService()
        {
            var handler = new HttpClientHandler
            {
                AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate
            };

            _httpClient = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(15)
            };

            _httpClient.DefaultRequestHeaders.Add("User-Agent", "CurrencyConverter/1.0");
            _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");

            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
        }

        public async Task<ListСurrencies> GetExchangeRatesAsync(DateTime date)
        {
            string url;

            if (date.Date == DateTime.Today.Date)
            {
                url = "https://www.cbr-xml-daily.ru/daily_json.js";
            }
            else
            {
                url = $"https://www.cbr-xml-daily.ru/archive/{date.Year}/{date.Month:D2}/{date.Day:D2}/daily_json.js";
            }

            Console.WriteLine($"Запрос к API: {url}");

            try
            {
                var response = await _httpClient.GetStringAsync(url);

                if (string.IsNullOrWhiteSpace(response))
                    return null; // данных нет

                var data = JsonSerializer.Deserialize<ListСurrencies>(response, _jsonOptions);
                return data;
            }
            catch (HttpRequestException ex)
            {
                // Логируем ошибку и возвращаем null, чтобы в вызове можно было проверить
                Console.WriteLine($"Ошибка при запросе к API: {ex.Message}");
                return null;
            }
            catch (JsonException ex)
            {
                // Ошибка десериализации
                Console.WriteLine($"Ошибка десериализации: {ex.Message}");
                return null;
            }
            catch (Exception ex)
            {
                // Общая обработка
                Console.WriteLine($"Общая ошибка: {ex.Message}");
                return null;
            }
        }

        public async Task<List<Currency>> GetAvailableCurrenciesAsync(DateTime date)
        {
            var response = await GetExchangeRatesAsync(date);
            return GetCurrenciesFromResponse(response);
        }

        public List<Currency> GetCurrenciesFromResponse(ListСurrencies response)
        {
            if (response?.Valute == null)
                return new List<Currency>();

            var currencies = response.Valute.Values.ToList();

            currencies.Add(new Currency
            {
                ID = "R00000",
                NumCode = "643",
                CharCode = "RUB",
                Nominal = 1,
                Name = "Российский рубль",
                Value = 1,
                Previous = 1
            });

            return currencies.OrderBy(c => c.CharCode).ToList();
        }

        public decimal ConvertWithRates(decimal sum, Currency fromCurrency, Currency toCurrency)
        {
            if (fromCurrency == null || toCurrency == null)
                throw new ArgumentNullException("Валюты не могут быть null");

            decimal fromRate = fromCurrency.CharCode == "RUB" ? 1 : fromCurrency.Value / fromCurrency.Nominal;
            decimal toRate = toCurrency.CharCode == "RUB" ? 1 : toCurrency.Value / toCurrency.Nominal;

            decimal amountInRub = sum * fromRate;
            return amountInRub / toRate;
        }
    }
}