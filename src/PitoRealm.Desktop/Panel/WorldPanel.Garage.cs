using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using PitoRealm.Core;
using PitoRealm.Desktop.Scene;

namespace PitoRealm.Desktop.Panel;

internal sealed partial class WorldPanel
{
    private int vehicleIndex;
    private string? draggedVehicle;

    private void EnablePinReordering(Button tile, string modelId)
    {
        Point? origin = null;
        tile.ToolTip = "Drag onto another pinned vehicle to reorder the street lineup.";
        tile.PreviewMouseLeftButtonDown += (_, e) => origin = e.GetPosition(tile);
        tile.PreviewMouseLeftButtonUp += (_, _) => origin = null;
        tile.PreviewMouseMove += (_, e) =>
        {
            if (origin is not { } start || e.LeftButton != System.Windows.Input.MouseButtonState.Pressed ||
                draggedVehicle != null || IsDrill) return;
            Vector delta = e.GetPosition(tile) - start;
            if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            origin = null;
            draggedVehicle = modelId;
            try
            {
                DragDrop.DoDragDrop(tile, new DataObject("PitoRealm.StreetVehicle", modelId), DragDropEffects.Move);
            }
            finally { draggedVehicle = null; }
        };
        tile.AllowDrop = true;
        tile.DragOver += (_, e) =>
        {
            e.Effects = draggedVehicle != null && draggedVehicle != modelId ? DragDropEffects.Move : DragDropEffects.None;
            e.Handled = true;
        };
        tile.Drop += async (_, e) =>
        {
            if (draggedVehicle is not { } source || snapshot?.World is not { } current || IsDrill) return;
            var order = current.Garage.DisplayOrder.ToList();
            int destination = order.IndexOf(modelId);
            if (destination < 0 || source == modelId || !order.Remove(source)) return;
            order.Insert(destination, source);
            e.Effects = DragDropEffects.Move;
            e.Handled = true;
            await Run(new SetVehicleDisplay(order.ToArray()), "Street lineup updated.");
        };
    }

    private readonly Dictionary<(Era, int, int), BitmapSource> vehicleFrames = [];

    private Image Portrait(VehicleModel model, int paint, bool animate)
    {
        BitmapSource Frame(int step)
        {
            var key = (model.Era, paint, step);
            if (vehicleFrames.TryGetValue(key, out var existing)) return existing;
            var p = CityPainter.VehiclePortrait(model.Era, paint, step);
            var image = BitmapSource.Create(p.Width, p.Height, 96, 96, PixelFormats.Bgra32, null, p.Pixels, p.Width * 4);
            image.Freeze();
            vehicleFrames.Add(key, image);
            return image;
        }
        var art = new Image { Source = Frame(0), Width = 88, Height = 60 };
        RenderOptions.SetBitmapScalingMode(art, BitmapScalingMode.NearestNeighbor);
        if (animate && SystemParameters.ClientAreaAnimation)
        {
            var loop = new ObjectAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(800), RepeatBehavior = RepeatBehavior.Forever };
            for (int n = 0; n < 4; n++)
                loop.KeyFrames.Add(new DiscreteObjectKeyFrame(Frame(n * 2), KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(200 * n))));
            art.BeginAnimation(Image.SourceProperty, loop);
        }
        return art;
    }

    private void UpdateGarage(CitySnapshot city, WorldView world, CitySnapshot? previous)
    {
        GarageView g = world.Garage;
        int shown = world.Event == null ? Math.Min(g.DisplayOrder.Count, world.OwnedPlots * 26 / 20) : 0;
        GarageStatus.Text = $"Collection  {g.Vehicles.Count}/7     Pinned  {g.DisplayOrder.Count}/4     On street  {shown}" +
            (g.Vehicles.Count == 7 ? "     ·     Complete collection" : "");
        if (previous?.World is { } old && old.Era == world.Era && previous.Wallet == city.Wallet &&
            old.Garage.Vehicles.SequenceEqual(g.Vehicles) && old.Garage.DisplayOrder.SequenceEqual(g.DisplayOrder) &&
            old.Garage.Drivers.SequenceEqual(g.Drivers) && old.Event?.Drill == world.Event?.Drill &&
            old.LastEvent?.Drill == world.LastEvent?.Drill) return;
        GarageStrip.Children.Clear();
        VehicleEditor.Children.Clear();
        foreach (var vehicle in GarageRules.Models)
        {
            int slot = g.DisplayOrder.ToList().IndexOf(vehicle.Id);
            var owned = g.Vehicles.FirstOrDefault(v => v.ModelId == vehicle.Id);
            bool unlocked = world.Era >= vehicle.Era;
            bool selected = (int)vehicle.Era == vehicleIndex;
            var card = new StackPanel();
            card.Children.Add(Portrait(vehicle, owned?.PaletteId ?? 0, selected || g.Vehicles.Count == 7));
            card.Children.Add(Label(vehicle.Name, selected ? SelectedInk : "#EDF4EF", TextAlignment.Center, 11));
            string caption = !unlocked ? WorldRules.For(vehicle.Era).Name : owned == null ? $"{vehicle.CopperCost} copper"
                : slot < 0 ? "In garage" : $"Street · {slot + 1}";
            card.Children.Add(Label(caption, owned == null ? SelectedInk : ValidInk, TextAlignment.Center, 11));
            var tile = new Button { Content = card, Width = 102, Padding = new Thickness(4), Margin = new Thickness(0,0,6,6),
                BorderBrush = Brush(selected ? SelectedInk : "#43575D"), Opacity = unlocked || selected ? 1 : 0.68 };
            AutomationProperties.SetName(tile, $"{vehicle.Name} · {caption}");
            tile.Click += (_, _) =>
            {
                vehicleIndex = (int)vehicle.Era;
                if (snapshot is { World: { } w } latest) UpdateGarage(latest, w, null);
            };
            if (slot >= 0 && g.DisplayOrder.Count > 1 && !IsDrill) EnablePinReordering(tile, vehicle.Id);
            GarageStrip.Children.Add(tile);
        }

        var model = GarageRules.Models[vehicleIndex];
        var car = g.Vehicles.FirstOrDefault(v => v.ModelId == model.Id);
        var pins = g.DisplayOrder.ToList();
        int pos = pins.IndexOf(model.Id);
        VehicleEditor.Children.Add(Label($"{model.Name}  ·  {WorldRules.For(model.Era).Name}", SelectedInk, size: 15));
        if (IsDrill || world.Era < model.Era)
        {
            VehicleEditor.Children.Add(Label(IsDrill ? "Finish the drill to manage vehicles." : $"Unlock {WorldRules.For(model.Era).Name} to purchase."));
            return;
        }
        var actions = new WrapPanel { Margin = new Thickness(0,6,0,4) };
        VehicleEditor.Children.Add(actions);
        var confirmation = new StackPanel();
        void ActionButton(string title, Action action, bool enabled = true)
        {
            var button = new Button { Content = title, IsEnabled = enabled };
            button.Click += (_, _) => { confirmation.Children.Clear(); action(); };
            actions.Children.Add(button);
        }
        void Confirm(string question, GameCommand command, string success)
        {
            confirmation.Children.Clear();
            confirmation.Children.Add(Label(question, SelectedInk));
            var row = new WrapPanel();
            var yes = new Button { Content = "Confirm", Style = (Style)FindResource("PrimaryButton") };
            yes.Click += async (_, _) => { confirmation.Children.Clear(); await Run(command, success); };
            var no = new Button { Content = "Cancel" };
            no.Click += (_, _) => confirmation.Children.Clear();
            row.Children.Add(yes);
            row.Children.Add(no);
            confirmation.Children.Add(row);
            confirmation.BringIntoView();
        }
        if (car == null)
        {
            if (city.Wallet.Copper < model.CopperCost)
            {
                ActionButton("Open wallet", OpenWallet);
                VehicleEditor.Children.Add(Label($"Need {model.CopperCost - city.Wallet.Copper} more copper."));
            }
            else ActionButton($"Buy · {model.CopperCost} copper", () => Confirm(
                $"Buy {model.Name} permanently? You will have {city.Wallet.Copper - model.CopperCost} copper left.",
                new PurchaseVehicle(model.Id), $"{model.Name} added to your garage."));
        }
        else
        {
            async Task Pin(string[] order) => await Run(new SetVehicleDisplay(order), "Street lineup updated.");
            if (pos >= 0)
            {
                ActionButton("Store", async () => await Pin(pins.Where(id => id != model.Id).ToArray()));
                foreach (var delta in new[] { -1, 1 })
                    ActionButton(delta < 0 ? "Move up" : "Move down", async () =>
                    {
                        var order = pins.ToArray();
                        (order[pos], order[pos + delta]) = (order[pos + delta], order[pos]);
                        await Pin(order);
                    }, pos + delta >= 0 && pos + delta < pins.Count);
            }
            else if (pins.Count < 4)
                ActionButton("Pin to street", async () => await Pin([.. pins, model.Id]));
            else
            {
                foreach (string id in pins)
                {
                    var name = GarageRules.Models.First(m => m.Id == id).Name;
                    ActionButton($"Replace {name}", () => Confirm($"Store {name} and pin {model.Name} instead?",
                        new SetVehicleDisplay(pins.Select(p => p == id ? model.Id : p).ToArray()), "Street lineup updated."));
                }
            }

            var settings = new WrapPanel();
            VehicleEditor.Children.Add(settings);
            var palette = new ComboBox { Width = 120, Margin = new Thickness(0,4,8,4),
                ItemsSource = new[] { "Amber", "Mint", "Rose" }, SelectedIndex = car.PaletteId };
            AutomationProperties.SetName(palette,"Vehicle color");
            var drivers = new ComboBox { Width = 188, MaxDropDownHeight = 230, Margin = new Thickness(0,4,8,4) };
            AutomationProperties.SetName(drivers,"Driver");
            drivers.Items.Add("Rotate drivers");
            drivers.Items.Add("Park only");
            foreach (var driver in g.Drivers)
                drivers.Items.Add($"#{driver.Id} · {WorldRules.ResidentKinds.First(k => k.Id == driver.KindId).Name}");
            drivers.SelectedIndex = car.Mode == DriverMode.Preferred ? 2 + g.Drivers.ToList().FindIndex(p => p.Id == car.PreferredResidentId) : (int)car.Mode;
            var save = new Button { Content = "Save settings" };
            palette.SelectionChanged += (_, _) => confirmation.Children.Clear();
            drivers.SelectionChanged += (_, _) => confirmation.Children.Clear();
            save.Click += async (_, _) =>
            {
                int choice = drivers.SelectedIndex;
                int? id = choice < 2 ? null : g.Drivers[choice - 2].Id;
                var source = id is null ? null : g.Vehicles.FirstOrDefault(v => v.ModelId != model.Id && v.PreferredResidentId == id);
                var command = new ConfigureVehicle(model.Id, palette.SelectedIndex, (DriverMode)Math.Min(choice,2), id, source?.ModelId);
                if (source != null)
                    Confirm($"Move resident #{id} from {GarageRules.Models.First(m => m.Id == source.ModelId).Name} and park that vehicle?",
                        command, "Driver reassigned.");
                else await Run(command, "Garage settings saved.");
            };
            settings.Children.Add(palette);
            settings.Children.Add(drivers);
            settings.Children.Add(save);
        }
        VehicleEditor.Children.Add(confirmation);
    }
}
