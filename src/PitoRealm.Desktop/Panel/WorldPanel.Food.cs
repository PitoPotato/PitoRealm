using System.Windows;
using System.Windows.Controls;
using PitoRealm.Core;

namespace PitoRealm.Desktop.Panel;

internal sealed partial class WorldPanel
{
    private static string Forecast(decimal stock, decimal deficit)
    {
        if (deficit <= 0) return "Self-sufficient";
        decimal h = stock / deficit;
        if (h >= 48) return $"{h / 24:N1} days left";
        return h < 1 ? $"{decimal.Ceiling(h * 60):N0} min left" : $"{h:N1} hours left";
    }

    private void UpdateFood(CitySnapshot city, WorldView world)
    {
        FoodView f = world.Food;
        FoodRule rule = FoodRules.For(world.Era);
        string status = f.Hungry
            ? $"{f.Remaining:hh\\:mm\\:ss} to save {f.AtRisk} of {f.Population}" + (f.Counting ? "" : " · paused")
            : f.Population == 0 ? "Waiting for residents" : Forecast(f.Stored, f.Draw);
        FoodForecast.Text = status;
        FoodForecast.Foreground = Brush(f.HoursLeft is <= 24 ? InvalidInk : ValidInk);
        FoodAlert.Visibility = f.HoursLeft is <= 24 && !IsDrill ? Visibility.Visible : Visibility.Collapsed;
        FoodAlertText.Text = $"Food · {status}    Open market →";
        PopulationFood.Content = $"Food · {f.Demand:N1}/h  →";
        FoodBalance.Text = $"Production  {f.Production:N0}/h      Demand  {f.Demand:N1}/h      Balance  {-f.Draw:+0.0;-0.0;0}/h";
        SetMeter(FoodMeter, (double)f.Stored, f.Pack + f.Capacity, f.HoursLeft is <= 6);
        FoodStock.Text = $"Storage  {f.Warehouse:N1} / {f.Capacity:N0}     Open pack  {f.Direct:N1} / {f.Pack:N0}" +
            (f.Overflow > 0 ? $"   ·   Excess {f.Overflow:N1} retained" : "") +
            (f.Population == 0 ? $"\nProduction resumes at {f.Potential:N0}/h after recruitment." :
             f.Capacity == 0 ? "\nBuild storage to keep surplus harvests." : "");
        BuildFarm.Content = $"{rule.Farm} · +{rule.Output}/h";
        BuildPantry.Content = $"{rule.Store} · +{rule.Capacity:N0} storage";
        BuildFarm.IsEnabled = BuildPantry.IsEnabled = !IsDrill;
        MarketQuote.Text = $"Market   ·   {f.Pack:N0} rations per pack   ·   Room for {Text.Quantity(f.MaxPacks, "pack")}";
        int bulk = (int)Math.Min(f.MaxPacks, city.Wallet.Copper);
        BuyFood.Tag = 1;
        BuyFood.IsEnabled = !IsDrill && bulk > 0;
        ShowOrder(BuyTwo, 2);
        ShowOrder(BuyThree, 3);
        ShowOrder(BuyFour, 4);
        void ShowOrder(Button button, int count)
        {
            button.Tag = count;
            button.Visibility = f.MaxPacks >= count ? Visibility.Visible : Visibility.Collapsed;
            button.IsEnabled = !IsDrill && bulk >= count;
        }
        FoodAdvice.Text = (f.Hungry && f.Population == 1 ? "Your last resident is at risk. " : "") +
            (!f.GrantUsed ? $"First recruitment adds up to one free pack ({f.Gift:N1} now). Buying early may reduce this gift.\n" : "") +
            (f.Hungry ? $"Need {f.MinimumRescue:N1} rations for one hour · {decimal.Ceiling(f.MinimumRescue / f.Pack)} pack(s) at 1 copper each. " :
            f.RescueTicks > 0 ? $"Rescue clock paused at {f.Remaining:hh\\:mm\\:ss}. Keep an hour of food to reset it. " : "") +
            (city.Wallet.Copper < 1 && f.MaxPacks > 0 ? "Need 1 copper. Exchange coins in Wallet. " : "") +
            (f.MaxPacks == 0 ? "No room for a whole pack. " : "") +
            (f.Losses > 0 ? $"Residents lost to hunger · {f.Losses}. " : "") +
            (f.InitialGrant > 0 ? $"City upgrade · {f.InitialGrant:N0} rations granted on {f.StartedAt.LocalDateTime:d}." : "");
        FoodBreakdown.Text = string.Join("\n", WorldRules.ResidentKinds.Where(k => world.ResidentCounts.ContainsKey(k.Id))
            .Select(k => $"{world.ResidentCounts[k.Id]} × {k.Name} · {FoodRules.For(k.Era).Rations:N1}/h each")
            .Concat(city.Districts[0].Buildings.Where(b => Text.Item(b.CatalogId)?.Kind is BuildingKind.Pantry or BuildingKind.Farm)
                .Select(b => $"Lot {b.Lot + 1} · {Text.ItemName(b.CatalogId)} · {UtilityEffect(Text.Item(b.CatalogId)!, b.Condition)}")));
    }

    private void OnFoodAlert(object sender, RoutedEventArgs e)
    {
        ServiceTab.IsSelected = true;
        FoodCard.BringIntoView();
    }

    private void OnFoodSource(object sender, RoutedEventArgs e)
    {
        if (snapshot is not { World: { } w } city || IsDrill) return;
        FoodRule rule = FoodRules.For(w.Era);
        string id = sender == BuildFarm ? rule.FarmId : rule.StoreId;
        ClearSelectionAction();
        StreetTab.IsSelected = true;
        catalogueEra = w.Era;
        int lot = Enumerable.Range(0, w.OwnedPlots).FirstOrDefault(i => BuildingAt(city, i) is null, -1);
        if (lot < 0)
        {
            if (w.OwnedPlots < w.PlotLimit) SelectPlot(w.OwnedPlots);
            SetMessage("Buy or free one lot first. You can also buy food directly in Services.");
            return;
        }
        SelectPlot(lot);
        ChoosePlacement(new(PlacementKind.Build, Text.Item(id)!));
    }

    private async void OnBuyFood(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: int count } && snapshot?.World is { } w && count > 0)
            await Run(new BuyFoodPack(count, w.Era), $"Bought {count * w.Food.Pack:N0} rations for {count} copper.");
    }

    private AdvancementView? displayedGoals;
    private long displayedGold = -1;

    private void ShowGoals(WorldView w, Coins wallet)
    {
        if (displayedGoals == w.Advancement && displayedGold == wallet.Gold) return;
        displayedGoals = w.Advancement;
        displayedGold = wallet.Gold;
        GoalList.Children.Clear();
        if (w.Advancement is not { } a)
        {
            GoldBudget.Text = "Future unlocked · Save 12 gold for Horizon Spire.";
            GoalNotes.Text = "";
            return;
        }
        GoldBudget.Text = $"Keep {a.GoldRemaining} gold for remaining buildings and advances. " +
            $"You have {wallet.Gold}. Exchanges are one-way.";
        var t = a.Target;
        void Goal(string name, decimal actual, int target, string suffix = "")
        {
            string color = actual >= target ? ValidInk : SelectedInk;
            string missing = actual >= target ? "" : $"  ·  {decimal.Ceiling((target - actual) * 10) / 10:0.#}{suffix} left";
            GoalList.Children.Add(new Border
            {
                Background = Brush("#172C35"), Padding = new Thickness(9, 6, 9, 6),
                CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 0, 6, 6),
                Child = Label($"{name}  {decimal.Floor(actual * 10) / 10:0.#} / {target}{suffix}{missing}", color)
            });
        }
        Goal("Focus", a.StudyMinutes / 60m, t.Hours, "h");
        Goal("Lots", a.Plots, t.Plots);
        Goal("Residents", a.Population, t.Population);
        Goal("Shelter", a.Shelter, t.Shelter);
        Goal("Local supply", a.Demand > 0 ? 100m * a.Supply / a.Demand : 100, t.LocalPercent, "%");
        Goal("Reserve", a.Draw > 0 ? a.Stored / a.Draw : t.ReserveHours, t.ReserveHours, "h");
        string notes = a.Capacity < a.Population ? $"Restore space for {a.Population - a.Capacity} more residents. " : "";
        if (w.Era == Era.Modern && (a.Population < t.Population || a.Plots < t.Plots))
            notes += $"Next milestone · {(a.Population < 40 ? 40 : 52)} residents and {(a.Plots < 38 ? 38 : 44)} lots. ";
        if (w.Era >= Era.Medieval)
        {
            var plant = WorldRules.Catalog.First(p => p.Era == w.Era + 1 && p.EnergyGenerationPerHour > 0).Building;
            notes += $"Plan for {plant.Name} · {Text.Price(plant.Price)} and two adjacent lots.";
        }
        else notes += "Focus hours count completed timer sessions. Shelter spaces come from intact shelters.";
        GoalNotes.Text = notes;
    }
}
