using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PitoRealm.Core;

namespace PitoRealm.Desktop.Panel;

internal sealed partial class WalletExchange : UserControl
{
    private Coins wallet;
    private bool ready;
    private bool exchanging;

    public WalletExchange()
    {
        InitializeComponent();
        ready = true;
        Refresh();
    }

    internal event Func<ConvertCoins, Task>? ExchangeRequested;

    internal void UseDockLayout()
    {
        Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/PitoRealm.Desktop;component/Panel/StreetTheme.xaml", UriKind.Relative)
        });
        ExchangeHeading.Visibility = Visibility.Collapsed;
        ExchangeCard.Padding = new Thickness(0);
        Routes.Margin = new Thickness(0, 0, 0, 6);
    }

    internal void ApplyWallet(Coins coins)
    {
        if (wallet == coins)
            return;
        wallet = coins;
        Refresh();
    }

    private (Currency From, Currency To, long Available, long Received) Route =>
        GoldRoute.IsChecked == true
            ? (Currency.Gold, Currency.Silver, wallet.Gold, wallet.Silver)
            : (Currency.Silver, Currency.Copper, wallet.Silver, wallet.Copper);

    private long? Count => long.TryParse(Amount.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out long amount) &&
        amount > 0 ? amount : null;

    private long Limit
    {
        get
        {
            var (from, to, stock, targetStock) = Route;
            return Math.Min(stock, (long.MaxValue - targetStock) / Rules.CoinExchangeRate(from, to));
        }
    }

    private void Refresh()
    {
        if (!ready)
            return;
        var (from, to, stock, targetStock) = Route;
        string source = Text.Coin(from);
        string target = Text.Coin(to);
        SourceName.Text = Capitalize(source);
        TargetName.Text = Capitalize(target);
        SourceLetter.Text = CoinLetter(from);
        TargetLetter.Text = CoinLetter(to);
        SourceCoin.Background = CoinBrush(from);
        TargetCoin.Background = CoinBrush(to);
        int rate = Rules.CoinExchangeRate(from, to);
        Rate.Text = $"1 {source} = {rate} {target}";
        long? amount = Count;
        long? received = amount is { } count && count <= long.MaxValue / rate ? count * rate : null;
        Proceeds.Text = received?.ToString("N0") ?? "–";
        long limit = Limit;
        bool canConvert = amount is { } value && value <= limit;
        string message = amount switch
        {
            null => "Enter a positive whole number.",
            _ when amount > stock => $"You have {stock:N0} {source}.",
            _ when !canConvert => $"Your wallet can accept an exchange of up to {limit:N0} {source}.",
            _ => $"After exchange: {stock - amount.Value:N0} {source} and {targetStock + received.GetValueOrDefault():N0} {target}."
        };
        Hint.Text = message;
        Hint.Foreground = (Brush)FindResource(canConvert ? "PanelMuted" : "FieldWarning");
        Confirm.Content = canConvert ? $"Trade {amount:N0} {source} for {received:N0} {target}" : "Exchange coins";
        Confirm.IsEnabled = canConvert && !exchanging;
        Less.IsEnabled = !exchanging && amount > 1;
        More.IsEnabled = !exchanging && amount.GetValueOrDefault() < limit;
        Maximum.IsEnabled = !exchanging && limit > 0 && amount != limit;
    }

    private static string Capitalize(string text) => char.ToUpper(text[0], CultureInfo.CurrentCulture) + text[1..];

    private static string CoinLetter(Currency currency) => currency switch
    {
        Currency.Gold => "V",
        Currency.Silver => "B",
        _ => "C"
    };

    private Brush CoinBrush(Currency currency) => (Brush)FindResource(currency switch
    {
        Currency.Gold => "CoinGold",
        Currency.Silver => "CoinSilver",
        _ => "CoinCopper"
    });

    private void SetCount(long value) => Amount.Text = value.ToString(CultureInfo.InvariantCulture);
    private void OnRouteChanged(object sender, RoutedEventArgs args)
    {
        if (!ready)
            return;
        SetCount(1);
        Refresh();
    }

    private void OnAmountChanged(object sender, TextChangedEventArgs args) => Refresh();
    private void OnLess(object sender, RoutedEventArgs args)
    {
        if (Count is > 1 and var value)
            SetCount(value - 1);
    }

    private void OnMore(object sender, RoutedEventArgs args)
    {
        long value = Count.GetValueOrDefault();
        if (value < Limit)
            SetCount(value + 1);
    }

    private void OnMaximum(object sender, RoutedEventArgs args)
    {
        if (Limit > 0)
            SetCount(Limit);
    }

    private async void OnConfirm(object sender, RoutedEventArgs args)
    {
        if (exchanging || ExchangeRequested is not { } execute || Count is not { } amount || amount > Limit)
            return;
        var (from, to, _, _) = Route;
        exchanging = true;
        Refresh();
        try
        {
            await execute(new ConvertCoins(from, to, amount));
        }
        finally
        {
            exchanging = false;
            Refresh();
        }
    }
}
