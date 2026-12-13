using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

internal sealed partial class CityPainter
{
    private readonly List<StreetVehicle> personal = [];
    private StreetLife.Walker? riding;
    private StreetVehicle? activeCar;
    private int nextRide, nextCar, ridePhase, rideTime;
    private double departure, destination;
    private int garageWidth;
    private sealed class StreetVehicle(OwnedVehicle settings, int x)
    {
        public readonly OwnedVehicle Settings = settings;
        public readonly Era Era = GarageRules.Models.First(m => m.Id == settings.ModelId).Era;
        public double X = x;
        public bool Right = true;
    }

    private void ResetRide()
    {
        if (riding != null) riding.InTransit = riding.Seated = false;
        riding = null;
        activeCar = null;
    }

    private void ArrangeGarage(WorldView world, WorldStreet street, TimeSpan elapsed)
    {
        int width = Math.Min(canvas.Width - street.Left, street.Pitch * world.OwnedPlots);
        GarageView g = world.Garage;
        int slots = world.Event == null ? Math.Clamp(width / 20, 0, 4) : 0;
        int count = Math.Min(slots, g.DisplayOrder.Count);
        if (elapsed == TimeSpan.Zero || world.Population == 0) ResetRide();
        bool refresh = width != garageWidth || count != personal.Count;
        for (int i = 0; !refresh && i < count; i++)
            refresh = personal[i].Settings.ModelId != g.DisplayOrder[i] || !g.Vehicles.Contains(personal[i].Settings);
        if (!refresh) return;
        ResetRide();
        garageWidth = width;
        personal.Clear();
        nextCar = 0;
        nextRide = socialTick + 15;
        for (int i = 0; i < count; i++)
        {
            var car = g.Vehicles.First(v => v.ModelId == g.DisplayOrder[i]);
            int offset = width < 34 ? 0 : (width - 18) * (2 * i + 1) / (2 * count);
            personal.Add(new(car, street.Left + 9 + offset));
        }
    }

    // A trip is visual only. Keep one driver reserved throughout approach, boarding,
    // travel and exit. Coordinates and cooldowns never enter the save or event RNG.
    private void RideStep(StreetLife life, int now, int left)
    {
        if (personal.Count == 0 || garageWidth < 26) return;
        if (activeCar == null)
        {
            if (now < nextRide) return;
            nextRide = now + 8;
            for (int k = 0; k < personal.Count; k++)
            {
                var car = personal[nextCar++ % personal.Count];
                if (car.Settings.Mode == DriverMode.Parked) continue;
                var person = life.People.Where(p => p != life.Current?.Lead && p != life.Current?.Other &&
                    (car.Settings.Mode == DriverMode.Preferred ? p.Id == car.Settings.PreferredResidentId :
                    personal.All(c => c.Settings.PreferredResidentId != p.Id)))
                    .OrderBy(p => p.LastRide).ThenBy(p => Math.Abs(p.X - car.X)).FirstOrDefault();
                if (person == null) continue;
                int lo = left + 9, hi = left + garageWidth - 9;
                int best = -1;
                double score = 0;
                for (int x = Math.Max(lo, (int)car.X - 80); x <= Math.Min(hi, car.X + 80); x++)
                {
                    double distance = Math.Abs(x - car.X);
                    if (distance < 8) continue;
                    double gap = personal.Where(c => c != car).Select(c => Math.Abs(x - c.X)).DefaultIfEmpty(25).Min();
                    if (gap < 16) continue;
                    double rank = Math.Min(24, gap) * 2 + distance;
                    if (rank > score) { score = rank; best = x; }
                }
                if (best < 0) continue;
                activeCar = car;
                riding = person;
                person.InTransit = true;
                departure = car.X;
                destination = best;
                car.Right = destination > departure;
                ridePhase = -1;
                rideTime = (int)Math.Ceiling(Math.Abs(destination - departure) / (1.1 + (int)car.Era * 0.075));
                break;
            }
        }
        if (activeCar is not { } v || riding is not { } driver) return;
        if (ridePhase < 0)
        {
            driver.StepTo(v.X, 1.25);
            if (Math.Abs(driver.X - v.X) < 0.1) ridePhase = 0;
            return;
        }
        driver.Moving = false;
        driver.Facing = v.Right ? 1 : -1;
        driver.Seated = ridePhase >= 3 && ridePhase < rideTime + 9;
        double t = Math.Clamp((ridePhase - 6) / (double)rideTime, 0, 1);
        v.X = departure + (destination - departure) * (t * t * (3 - 2 * t));
        driver.X = v.X;
        if (++ridePhase > rideTime + 12)
        {
            driver.LastRide = now;
            driver.AvailableAt = now + 16;
            ResetRide();
            nextRide = now + 80 + driver.Id % 41;
        }
    }

    private void PaintGarage()
    {
        foreach (var v in personal)
        {
            if (v == activeCar && riding?.Seated == true) continue;
            DrawPersonal(canvas, v.Era, v.Settings.PaletteId, (int)v.X, WorldGround, v.Right, 0, null);
        }
        if (activeCar is { } car && riding is { Seated: true } driver)
            DrawPersonal(canvas, car.Era, car.Settings.PaletteId, (int)Math.Round(car.X), WorldGround + 2,
                car.Right, ridePhase, driver);
    }

    internal static PixelCanvas VehiclePortrait(Era era, int palette, int frame)
    {
        var tile = new PixelCanvas(22, 15);
        DrawPersonal(tile, era, palette, 11, 13, true, frame, new(1, 0, 1, WorldRules.StandardResident(era).Id));
        return tile;
    }

    private static void DrawPersonal(PixelCanvas tile, Era era, int palette, int x, int y, bool right,
        int frame, StreetLife.Walker? rider)
    {
        const uint rim = 0xFF1C2532, chrome = 0xFFD4E3DF, wood = 0xFFB2784B, sun = 0xFFFFCD73;
        uint paint = palette switch { 1 => 0xFF65DCC8, 2 => 0xFFEB86B1, _ => 0xFFF39850 };
        int dir = right ? 1 : -1, step = frame / 2 % 4;
        void Rect(int u,int v,int w,int h,uint c) => tile.Fill(x + (right ? u : 1-u-w), y + v, w, h, c);
        void Wheel(int a,int size = 3)
        {
            int radius = size / 2;
            Rect(a-radius, -size+2, size, size-2, rim);
            Rect(a-radius+1, -size+1, size-2, size, rim);
            if (size == 5)
            {
                Rect(a - 1, -radius - 1, 3, 3, 0xFF778B9A);
                Rect(a + (step is 0 or 1 ? 1 : -1), -radius + (step is 0 or 3 ? 1 : -1), 1, 1, sun);
            }
            else Rect(a - 1, -radius, 3, 1, 0xFF667787);
            Rect(a, -radius, 1, 1, chrome);
        }
        Rect(-6,0,13,1,0xFF394150);
        int bob = rider != null && step == 1 ? 1 : 0;
        if (rider != null)
        {
            int seat = era switch { Era.Medieval => -4, Era.Future => 0, Era.Primitive => 0, _ => -1 };
            int height = era switch { Era.Primitive => 8, Era.Modern => 7, Era.Medieval or Era.Future => 10, _ => 9 };
            PaintResident(tile, x + seat*dir - 2, y-height-bob, rider.Id, right, step, rider.Kind,
                era is Era.Industrial or Era.Primitive ? ResidentActivity.Walking : ResidentActivity.Resting);
        }
        switch (era)
        {
            case Era.Primitive:
                Rect(-6,-2,12,2,rim); Rect(-5,-2,11,1,paint); Rect(6,-3,1,2,sun);
                Rect(-4,0,2,1,chrome); Rect(3,0,2,1,chrome);
                break;
            case Era.Stone:
                Rect(-5,-3,10,2,wood); Rect(3,-7,1,5,rim); Rect(2,-7,3,1,paint);
                Rect(-5,-4,10,1,paint); Wheel(-4,5); Wheel(4);
                break;
            case Era.Bronze:
                Rect(-6,-5,10,3,rim); Rect(-5,-5,8,2,paint); Rect(2,-6,1,3,sun);
                Rect(2 + bob,-7,2,1,wood); Wheel(-3,5); Wheel(4);
                break;
            case Era.Medieval:
                Rect(-7,-10-bob,7,2,paint); Rect(-6,-11-bob,5,1,sun); Rect(-7,-8,1,4,rim);
                Rect(-7,-5,8,3,wood); Rect(-6,-5,7,1,paint); Wheel(-4,5);
                Rect(0,-4,5,1,sun); Rect(2,-6,5,4,wood); Rect(5,-8,2,4,wood); Rect(5,-9,1,2,rim);
                Rect(6,-8,2,2,wood); Rect(6,-8,1,1,rim); Rect(2+bob,-2,1,3,rim); Rect(6-bob,-2,1,3,rim);
                break;
            case Era.Industrial:
                Wheel(-5,5); Wheel(5,5); Rect(-4,-3,8,1,paint); Rect(-3,-5,6,1,paint);
                Rect(3,-7,1,5,chrome); Rect(2,-7,3,1,rim); Rect(-3,-6,3,1,rim);
                Rect(bob,-3,1,2,sun);
                break;
            case Era.Modern:
                Rect(-6,-6,1,3,rim); Rect(-5,-8,8,1,paint); Rect(-5,-7,1,3,paint);
                Rect(3,-7,1,3,chrome); Rect(4,-6,1,3,chrome);
                Rect(-7,-4,15,3,rim); Rect(-6,-4,13,2,paint); Rect(-6,-3,1,1,0xFFFF595C);
                Rect(6,-4,2,1,sun); Wheel(-4); Wheel(4);
                break;
            case Era.Future:
                int lift = rider == null ? 0 : 1 + bob;
                Rect(-7,-4-lift,15,2,rim); Rect(-6,-4-lift,13,1,chrome);
                Rect(-5,-3-lift,11,2,paint); Rect(-4,-1-lift,9,1,0xFF7BE6FF);
                Rect(-7,-6-lift,2,3,paint); Rect(4,-6-lift,1,2,0xFF7BE6FF);
                break;
        }
    }
}
