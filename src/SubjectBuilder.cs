using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.GameData.Crops;
using StardewValley.GameData.FarmAnimals;
using StardewValley.Monsters;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using SObject = StardewValley.Object;

namespace LookupAnything;

internal static class SubjectBuilder
{
    private static readonly Dictionary<int, string> CategoryNames = new()
    {
        [-2] = "All Gems",
        [-4] = "All Fish",
        [-5] = "All Eggs",
        [-6] = "All Milk",
        [-7] = "All Cooking",
        [-12] = "All Minerals",
        [-15] = "All Metal Resources",
        [-16] = "All Building Resources",
        [-20] = "Trash",
        [-21] = "Bait",
        [-22] = "Fishing Tackle",
        [-25] = "Ingredients",
        [-26] = "All Artisan Goods",
        [-27] = "All Syrups",
        [-28] = "All Monster Loot",
        [-74] = "All Seeds",
        [-75] = "All Vegetables",
        [-79] = "All Fruits",
        [-80] = "All Flowers",
        [-81] = "All Forage"
    };

    public static LookupSubject BuildNpc(NPC npc)
    {
        string displayName = string.IsNullOrWhiteSpace(npc.displayName) ? npc.Name : npc.displayName;
        var player = Game1.player;
        bool isMet = player != null && player.friendshipData.TryGetValue(npc.Name, out var friendship);
        friendship = isMet ? player!.friendshipData[npc.Name] : null;

        string role = "Villager";
        if (friendship != null && friendship.IsMarried())
            role = "Spouse";
        else if (friendship != null && friendship.IsRoommate())
            role = "Roommate";
        else if (friendship != null && friendship.IsDating())
            role = "Dating";
        else if (npc.datable.Value)
            role = "Villager (Romanceable)";

        var subject = new LookupSubject(displayName, role)
        {
            PreviewNpc = npc
        };

        // Birthday
        if (!string.IsNullOrWhiteSpace(npc.Birthday_Season) && npc.Birthday_Day > 0)
        {
            string season = Capitalize(npc.Birthday_Season);
            string bdayText = npc.isBirthday()
                ? $"{season} {npc.Birthday_Day} (TODAY!)"
                : $"{season} {npc.Birthday_Day}";
            subject.AddField("Birthday", bdayText, npc.isBirthday() ? new Color(185, 36, 98) : null);
        }

        // Friendship
        if (friendship != null)
        {
            int hearts = friendship.Points / NPC.friendshipPointsPerHeartLevel;
            int maxHearts = friendship.IsMarried() ? 14 : 10;
            int remainder = friendship.Points % NPC.friendshipPointsPerHeartLevel;
            int needed = NPC.friendshipPointsPerHeartLevel - remainder;
            string nextInfo = hearts < maxHearts ? $" ({needed} pts to next heart)" : " (Max)";
            subject.AddField("Friendship", $"{hearts} / {maxHearts} Hearts [{friendship.Points} pts]{nextInfo}", new Color(172, 42, 62));

            string talkStatus = friendship.TalkedToToday ? "Talked today" : "Not talked today";
            string giftStatus = $"Gifts today: {friendship.GiftsToday}/1, this week: {friendship.GiftsThisWeek}/{NPC.maxGiftsPerWeek}";
            subject.AddField("Interaction", $"{talkStatus}  |  {giftStatus}");
        }
        else
        {
            subject.AddField("Friendship", "Not yet met (0 Hearts)");
        }

        // Current Location & Tile
        if (npc.currentLocation != null)
        {
            string locName = GetLocationDisplayName(npc.currentLocation);
            Point tile = npc.TilePoint;
            subject.AddField("Location", $"{locName} (Tile {tile.X}, {tile.Y})");
        }

        // Schedule hint
        string scheduleSummary = BuildScheduleHint(npc);
        if (!string.IsNullOrWhiteSpace(scheduleSummary))
            subject.AddField("Schedule", scheduleSummary);

        // Loved & Liked Gifts from Game1.NPCGiftTastes
        if (Game1.NPCGiftTastes != null && Game1.NPCGiftTastes.TryGetValue(npc.Name, out string? tasteData) && !string.IsNullOrWhiteSpace(tasteData))
        {
            string[] parts = tasteData.Split('/');
            if (parts.Length > 1)
            {
                string loved = ResolveGiftTasteList(parts[1]);
                if (!string.IsNullOrWhiteSpace(loved))
                    subject.AddField("Loved Gifts", loved, new Color(28, 118, 42));
            }
            if (parts.Length > 3)
            {
                string liked = ResolveGiftTasteList(parts[3]);
                if (!string.IsNullOrWhiteSpace(liked))
                    subject.AddField("Liked Gifts", liked);
            }
            if (parts.Length > 7)
            {
                string hated = ResolveGiftTasteList(parts[7]);
                if (!string.IsNullOrWhiteSpace(hated))
                    subject.AddField("Hated Gifts", hated, new Color(155, 45, 35));
            }
        }

        return subject;
    }

    public static LookupSubject BuildCrop(HoeDirt dirt, Crop crop, string? containerNote = null)
    {
        string harvestId = crop.indexOfHarvest.Value ?? "";
        var harvestData = !string.IsNullOrWhiteSpace(harvestId) ? ItemRegistry.GetData(harvestId) : null;
        string cropName = harvestData?.DisplayName
            ?? (crop.forageCrop.Value ? GetForageCropName(crop.whichForageCrop.Value) : "Unknown Crop");

        string subtitle = string.IsNullOrWhiteSpace(containerNote) ? "Crop" : $"Crop ({containerNote})";
        var subject = new LookupSubject(cropName, subtitle, harvestData?.Description);

        if (harvestData != null)
        {
            subject.PreviewTexture = harvestData.GetTexture();
            subject.PreviewSourceRect = harvestData.GetSourceRect();
        }

        if (crop.dead.Value)
        {
            subject.AddField("Status", "Dead (withered)", new Color(160, 35, 35));
            return subject;
        }

        bool ready = dirt.readyForHarvest();
        int totalPhases = Math.Max(1, crop.phaseDays.Count - 1);
        int currentPhase = Math.Min(crop.currentPhase.Value + 1, totalPhases);
        int daysLeft = CalculateDaysToHarvest(crop, ready);

        if (ready)
        {
            subject.AddField("Growth", "READY TO HARVEST!", new Color(24, 128, 38));
        }
        else
        {
            subject.AddField("Growth", $"Phase {currentPhase} / {totalPhases}  |  {daysLeft} day(s) remaining");
        }

        CropData? cropData = crop.GetData();
        if (cropData != null)
        {
            if (cropData.RegrowDays > 0)
                subject.AddField("Regrowth", $"Regrows every {cropData.RegrowDays} day(s) after harvest");

            if (cropData.Seasons != null && cropData.Seasons.Count > 0)
                subject.AddField("Seasons", string.Join(", ", cropData.Seasons.Select(s => s.ToString())));
        }

        bool watered = dirt.state.Value == HoeDirt.watered;
        subject.AddField("Watered Today", watered ? "Yes" : "No (needs watering)", watered ? new Color(26, 102, 168) : new Color(168, 72, 24));

        string fertName = ResolveFertilizerName(dirt.fertilizer.Value);
        subject.AddField("Fertilizer", fertName);

        if (!string.IsNullOrWhiteSpace(harvestId))
        {
            Item? sample = ItemRegistry.Create(harvestId, allowNull: true);
            if (sample != null)
            {
                int price = sample.sellToStorePrice();
                if (price > 0)
                    subject.AddField("Base Sell Price", $"{price:N0}g");
            }
        }

        return subject;
    }

    public static LookupSubject BuildWorldObject(SObject obj, ModConfig config)
    {
        string category = obj.getCategoryName();
        if (string.IsNullOrWhiteSpace(category))
            category = obj.bigCraftable.Value ? "Craftable / Machine" : "World Object";

        var subject = new LookupSubject(obj.DisplayName, category, obj.getDescription())
        {
            PreviewItem = obj
        };

        // Machine / Held Object status
        SObject? held = obj.heldObject.Value;
        if (held != null || obj.MinutesUntilReady > 0 || obj.readyForHarvest.Value)
        {
            if (held != null)
            {
                string heldQuality = FormatQuality(held.Quality);
                int heldPrice = held.sellToStorePrice();
                string priceSuffix = heldPrice > 0 ? $" ({heldPrice:N0}g)" : "";
                subject.AddField("Producing / Holding", $"{held.DisplayName} x{held.Stack} [{heldQuality}]{priceSuffix}", new Color(36, 98, 148));
            }

            if (obj.readyForHarvest.Value || obj.MinutesUntilReady <= 0)
            {
                subject.AddField("Machine Status", "READY TO COLLECT!", new Color(24, 128, 38));
            }
            else
            {
                subject.AddField("Time Remaining", FormatMinutes(obj.MinutesUntilReady), new Color(158, 92, 16));
            }
        }

        AppendCommonItemFields(subject, obj, config);
        return subject;
    }

    public static LookupSubject BuildItem(Item item, ModConfig config)
    {
        string category = item.getCategoryName();
        if (string.IsNullOrWhiteSpace(category))
            category = "Item";

        var subject = new LookupSubject(item.DisplayName, category, item.getDescription())
        {
            PreviewItem = item
        };

        AppendCommonItemFields(subject, item, config);
        return subject;
    }

    public static LookupSubject BuildFarmAnimal(FarmAnimal animal)
    {
        string name = string.IsNullOrWhiteSpace(animal.displayName) ? animal.Name : animal.displayName;
        string type = string.IsNullOrWhiteSpace(animal.displayType) ? animal.type.Value : animal.displayType;

        var subject = new LookupSubject(name, $"Farm Animal ({type})");
        if (animal.Sprite?.Texture != null)
        {
            subject.PreviewTexture = animal.Sprite.Texture;
            subject.PreviewSourceRect = animal.Sprite.SourceRect;
        }

        int hearts = animal.friendshipTowardFarmer.Value / 200;
        subject.AddField("Friendship", $"{hearts} / 5 Hearts ({animal.friendshipTowardFarmer.Value} / 1000 pts)", new Color(172, 42, 62));
        subject.AddField("Happiness", $"{animal.happiness.Value} / 255");
        subject.AddField("Maturity", animal.isBaby() ? $"Baby ({animal.age.Value} days old)" : $"Adult ({animal.age.Value} days old)");
        subject.AddField("Care Today", $"Petted: {(animal.wasPet.Value ? "Yes" : "No")}  |  Fed: {(animal.fullness.Value > 0 ? "Yes" : "No")}");

        string mood = animal.getMoodMessage();
        if (!string.IsNullOrWhiteSpace(mood))
            subject.AddField("Mood", mood);

        if (!string.IsNullOrWhiteSpace(animal.currentProduce.Value))
        {
            var prod = ItemRegistry.GetData(animal.currentProduce.Value);
            subject.AddField("Ready Produce", $"{prod?.DisplayName ?? animal.currentProduce.Value} ({FormatQuality(animal.produceQuality.Value)})", new Color(24, 128, 38));
        }

        FarmAnimalData? data = animal.GetAnimalData();
        if (data != null)
        {
            var produces = new List<string>();
            if (data.ProduceItemIds != null)
            {
                foreach (var p in data.ProduceItemIds)
                {
                    if (!string.IsNullOrWhiteSpace(p.ItemId))
                    {
                        var pd = ItemRegistry.GetData(p.ItemId);
                        produces.Add(pd?.DisplayName ?? p.ItemId);
                    }
                }
            }
            if (data.DeluxeProduceItemIds != null)
            {
                foreach (var p in data.DeluxeProduceItemIds)
                {
                    if (!string.IsNullOrWhiteSpace(p.ItemId))
                    {
                        var pd = ItemRegistry.GetData(p.ItemId);
                        produces.Add($"{pd?.DisplayName ?? p.ItemId} (Deluxe)");
                    }
                }
            }
            if (produces.Count > 0)
                subject.AddField("Possible Produce", string.Join(", ", produces.Distinct()));
        }

        int sellPrice = animal.getSellPrice();
        if (sellPrice > 0)
            subject.AddField("Sell Value", $"{sellPrice:N0}g");

        return subject;
    }

    public static LookupSubject BuildMonster(Monster monster)
    {
        string name = string.IsNullOrWhiteSpace(monster.displayName) ? monster.Name : monster.displayName;
        var subject = new LookupSubject(name, "Monster");
        if (monster.Sprite?.Texture != null)
        {
            subject.PreviewTexture = monster.Sprite.Texture;
            subject.PreviewSourceRect = monster.Sprite.SourceRect;
        }

        subject.AddField("Health", $"{monster.Health} / {monster.MaxHealth} HP", new Color(175, 36, 36));
        subject.AddField("Damage", $"{monster.DamageToFarmer} contact damage");
        subject.AddField("XP Reward", $"{monster.ExperienceGained} Combat XP");

        var dropCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (string itemId in monster.objectsToDrop)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                continue;
            var data = ItemRegistry.GetData(itemId) ?? ItemRegistry.GetData("(O)" + itemId);
            string label = data?.DisplayName ?? itemId;
            dropCounts[label] = dropCounts.GetValueOrDefault(label) + 1;
        }

        var extraDrops = monster.getExtraDropItems();
        if (extraDrops != null)
        {
            foreach (var extra in extraDrops)
            {
                if (extra == null) continue;
                dropCounts[extra.DisplayName] = dropCounts.GetValueOrDefault(extra.DisplayName) + Math.Max(1, extra.Stack);
            }
        }

        if (dropCounts.Count > 0)
        {
            string drops = string.Join(", ", dropCounts.Select(kv => kv.Value > 1 ? $"{kv.Key} x{kv.Value}" : kv.Key));
            subject.AddField("Potential Drops", drops);
        }
        else
        {
            subject.AddField("Potential Drops", "None");
        }

        return subject;
    }

    public static LookupSubject BuildFruitTree(FruitTree tree)
    {
        var data = tree.GetData();
        string title = "Fruit Tree";
        if (data?.Fruit != null && data.Fruit.Count > 0)
        {
            var fruitData = ItemRegistry.GetData(data.Fruit[0].ItemId);
            if (fruitData != null)
                title = $"{fruitData.DisplayName} Tree";
        }

        var subject = new LookupSubject(title, "Fruit Tree");
        if (tree.daysUntilMature.Value > 0)
            subject.AddField("Maturity", $"Growing ({tree.daysUntilMature.Value} days until mature)");
        else
            subject.AddField("Maturity", "Mature", new Color(24, 128, 38));

        subject.AddField("Fruit On Tree", $"{tree.fruit.Count} / {FruitTree.maxFruitsOnTrees}");
        subject.AddField("In Season Here", tree.IsInSeasonHere() ? "Yes" : "No");
        return subject;
    }

    public static LookupSubject BuildWildTree(Tree tree)
    {
        string stage = tree.stump.Value
            ? "Stump"
            : tree.growthStage.Value >= Tree.treeStage
                ? "Fully Grown"
                : $"Stage {tree.growthStage.Value} / {Tree.treeStage}";

        var subject = new LookupSubject($"Wild Tree ({tree.treeType.Value})", "Tree");
        subject.AddField("Growth", stage);
        subject.AddField("Status", $"Fertilized: {(tree.fertilized.Value ? "Yes" : "No")}  |  Tapped: {(tree.tapped.Value ? "Yes" : "No")}  |  Moss: {(tree.hasMoss.Value ? "Yes" : "No")}");
        return subject;
    }

    private static void AppendCommonItemFields(LookupSubject subject, Item item, ModConfig config)
    {
        subject.AddField("Quality", FormatQuality(item.Quality));

        int unitPrice = item.sellToStorePrice();
        if (unitPrice > 0)
        {
            if (item.Stack > 1)
                subject.AddField("Sell Value", $"{unitPrice:N0}g each  |  {unitPrice * item.Stack:N0}g stack ({item.Stack})", new Color(138, 92, 12));
            else
                subject.AddField("Sell Value", $"{unitPrice:N0}g", new Color(138, 92, 12));
        }

        if (item is SObject sObj && sObj.Edibility != SObject.inedible)
        {
            int stamina = sObj.staminaRecoveredOnConsumption();
            int health = sObj.healthRecoveredOnConsumption();
            subject.AddField("Edibility", $"Energy: {(stamina >= 0 ? "+" : "")}{stamina}  |  Health: {(health >= 0 ? "+" : "")}{health}");
        }

        if (config.ShowGiftTastesOnItems && item.canBeGivenAsGift())
        {
            var lovers = new List<string>();
            Utility.ForEachVillager(npc =>
            {
                if (npc != null && npc.CanReceiveGifts())
                {
                    try
                    {
                        if (npc.getGiftTasteForThisItem(item) == NPC.gift_taste_love)
                            lovers.Add(string.IsNullOrWhiteSpace(npc.displayName) ? npc.Name : npc.displayName);
                    }
                    catch
                    {
                        // Ignore custom NPCs with malformed gift tastes.
                    }
                }
                return true;
            }, includeEventActors: false);

            if (lovers.Count > 0)
            {
                lovers.Sort(StringComparer.OrdinalIgnoreCase);
                string summary = lovers.Count > 12
                    ? string.Join(", ", lovers.Take(12)) + $" (+{lovers.Count - 12} more)"
                    : string.Join(", ", lovers);
                subject.AddField("Loved By", summary, new Color(28, 118, 42));
            }
        }
    }

    private static int CalculateDaysToHarvest(Crop crop, bool ready)
    {
        if (ready)
            return 0;

        if (crop.fullyGrown.Value)
            return Math.Max(0, crop.dayOfCurrentPhase.Value);

        int days = 0;
        int phase = crop.currentPhase.Value;
        for (int i = phase; i < crop.phaseDays.Count; i++)
        {
            int phaseLen = crop.phaseDays[i];
            if (phaseLen >= Crop.finalPhaseLength)
                break;

            if (i == phase)
                days += Math.Max(0, phaseLen - crop.dayOfCurrentPhase.Value);
            else
                days += phaseLen;
        }
        return days;
    }

    private static string ResolveFertilizerName(string? fertId)
    {
        if (string.IsNullOrWhiteSpace(fertId))
            return "None";

        var data = ItemRegistry.GetData(fertId) ?? ItemRegistry.GetData("(O)" + fertId);
        return data?.DisplayName ?? fertId;
    }

    private static string ResolveGiftTasteList(string rawTokens)
    {
        if (string.IsNullOrWhiteSpace(rawTokens))
            return "";

        var names = new List<string>();
        foreach (string token in rawTokens.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (int.TryParse(token, out int catId) && catId < 0)
            {
                if (CategoryNames.TryGetValue(catId, out string? catName))
                    names.Add(catName);
                continue;
            }

            var data = ItemRegistry.GetData(token) ?? ItemRegistry.GetData("(O)" + token);
            if (data != null && !data.IsErrorItem)
                names.Add(data.DisplayName);
        }

        return string.Join(", ", names.Distinct());
    }

    private static string BuildScheduleHint(NPC npc)
    {
        var schedule = npc.Schedule;
        if (schedule == null || schedule.Count == 0)
            return "";

        var entries = schedule
            .OrderBy(kv => kv.Key)
            .ToList();

        var upcoming = entries
            .Where(kv => kv.Key >= Game1.timeOfDay)
            .Take(3)
            .ToList();

        if (upcoming.Count == 0)
            upcoming = entries.TakeLast(2).ToList();

        var parts = new List<string>();
        foreach (var kv in upcoming)
        {
            var desc = kv.Value;
            string locName = desc.targetLocationName;
            var loc = Game1.getLocationFromName(locName);
            if (loc != null)
                locName = GetLocationDisplayName(loc);
            parts.Add($"{Game1.getTimeOfDayString(kv.Key)} -> {locName}");
        }

        return string.Join("  |  ", parts);
    }

    private static string GetLocationDisplayName(GameLocation loc)
    {
        if (!string.IsNullOrWhiteSpace(loc.DisplayName))
            return loc.DisplayName;
        string? d = loc.GetDisplayName();
        return !string.IsNullOrWhiteSpace(d) ? d : loc.NameOrUniqueName ?? loc.Name ?? "Unknown";
    }

    private static string GetForageCropName(string? which) => which switch
    {
        "1" => "Spring Onion",
        "2" => "Ginger",
        _ => "Forage Crop"
    };

    private static string FormatQuality(int quality) => quality switch
    {
        SObject.medQuality => "Silver",
        SObject.highQuality => "Gold",
        SObject.bestQuality => "Iridium",
        _ => "Normal"
    };

    private static string FormatMinutes(int totalMinutes)
    {
        if (totalMinutes <= 0)
            return "Ready";

        int days = totalMinutes / 1440;
        int hours = (totalMinutes % 1440) / 60;
        int mins = totalMinutes % 60;

        if (days > 0)
            return $"{totalMinutes:N0} min ({days}d {hours}h {mins}m)";
        if (hours > 0)
            return $"{totalMinutes:N0} min ({hours}h {mins}m)";
        return $"{mins} min";
    }

    private static string Capitalize(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        return char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
