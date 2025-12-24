namespace CurrencyConverter2
{
    public partial class MainPage : ContentPage
    {

        public MainPage()
        {
            InitializeComponent();
            var currencyService = new CurrencyService();

            BindingContext = new ViewModel(currencyService);
        }

    }

}
