using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace Doulong;

internal sealed partial class PetWindow
{
    private static string? _isolatedSmokeData;

    internal static int CheckCommunityIntegration()
    {
        string dir = Path.Combine(Path.GetTempPath(), "Doulong-CommunitySmoke-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        _isolatedSmokeData = dir;
        string save = Path.Combine(dir, "farm.json");
        PetWindow? pet = null;
        try
        {
            var farm = new DoulongFarmCore(save);
            pet = new PetWindow(shopSmoke: true) { _doulongFarm = farm };
            pet._strips["idle"] = LoadStrip("idle");
            if (pet._strips["idle"].Length < 1) return 10;
            (string head, string body)[] outfits =
            [
                ("sailor-hat", "sailor-collar"),
                ("moon-laurel-v1", "moon-laurel-cape-v1"),
                ("postman-v1", "postman-jacket-v1"),
                ("wizard-v3", "wizard-cloak-v3"),
            ];
            var wardrobe = OutfitCatalog.Empty with
            {
                Unlocked = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.SelectMany(outfits, x => new[] { x.head, x.body }))
            };
            if (!farm.Save(farm.State with { Capsules = CapsuleCatalog.Empty with { Wardrobe = wardrobe } })) return 11;
            var naked = pet._strips["idle"][0].Bitmap;
            int index = 0;
            foreach (var (head, body) in outfits)
            {
                if (!farm.TryEquipOutfit(WardrobeSlot.Head, head, out _)) return 20 + index;
                if (farm.Wardrobe.Head != head || farm.Wardrobe.Body != body) return 30 + index;
                if (ReferenceEquals(pet.DressPortrait(naked), naked)) return 40 + index;
                index++;
            }
            int coins = farm.State.Coins;
            Guid id = Guid.NewGuid();
            if (!farm.TryBookTravel(TravelJournal.Find("park"), new DoulongCareSave(90, 90, 90), null,
                    DateTimeOffset.UtcNow, id, out DoulongCareSave _, out _)) return 50;
            var active = farm.State.Travel.Active;
            if (active?.Id != id || active.Outfit != new TravelOutfit("wizard-v3", "wizard-cloak-v3")) return 51;
            if (farm.TryEquipOutfit(WardrobeSlot.Head, null, out _) || pet.TryAbortTravel(Guid.NewGuid(), out _)) return 52;
            var previousVisits = farm.State.Travel.Visits;
            if (!pet.TryAbortTravel(id, out _) || farm.State.Travel.Active != null ||
                farm.State.Coins != coins || !ReferenceEquals(previousVisits, farm.State.Travel.Visits)) return 53;
            if (new DoulongFarmCore(save).State.Travel.Active != null) return 54;

            pet.Opacity = 0; pet.ShowActivated = false; pet.ShowInTaskbar = false; pet.Width = 1; pet.Height = 1; pet.Show(); pet.OpenDoulongWardrobe();
            bool painted = false;
            var timeout = DateTime.UtcNow.AddSeconds(6);
            var dispatcher = pet.Dispatcher;
            while (DateTime.UtcNow < timeout && !painted)
            {
                dispatcher.Invoke(() => { }, DispatcherPriority.Background);
                painted = pet._wardrobeWindow != null && HasWardrobeTiles(pet._wardrobeWindow, outfits.Length);
                if (!painted) System.Threading.Thread.Sleep(15);
            }
            return painted ? 0 : 60;
        }
        finally
        {
            pet?._wardrobeWindow?.Close(); if(pet?.IsVisible == true) pet.Close();
            _isolatedSmokeData = null;
            if (File.Exists(save)) File.Delete(save);
            if (Directory.Exists(dir) && Directory.GetFileSystemEntries(dir).Length == 0) Directory.Delete(dir);
        }
    }

    private static bool HasWardrobeTiles(DependencyObject node, int expected)
    {
        if (node is System.Windows.Controls.Primitives.UniformGrid shelf && shelf.Children.Count == expected)
            return true;
        foreach (object child in LogicalTreeHelper.GetChildren(node))
            if (child is DependencyObject dependency && HasWardrobeTiles(dependency, expected))
                return true;
        return false;
    }
}