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
    private static readonly Dictionary<int, string> CategoryDefaults = new()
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

        string role = ModI18n.Get("npc.role.villager", "Villager");
        if (friendship != null && friendship.IsMarried())
            role = ModI18n.Get("npc.role.spouse", "Spouse");
        else if (friendship != null && friendship.IsRoommate())
            role = ModI18n.Get("npc.role.roommate", "Roommate");
        else if (friendship != null && friendship.IsDating())
            role = ModI18n.Get("npc.role.dating", "Dating");
        else if (npc.datable.Value)
            role = ModI18n.Get("npc.role.romanceable", "Villager (Romanceable)");

        var subject = new LookupSubject(displayName, role)
        {
            PreviewNpc = npc
        };

        // Birthday
        if (!string.IsNullOrWhiteSpace(npc.Birthday_Season) && npc.Birthday_Day > 0)
        {
            string season = FormatSeasonName(npc.Birthday_Season);
            string bdayText = npc.isBirthday()
                ? ModI18n.Format("npc.birthday.today", "{0} {1} (TODAY!)", season, npc.Birthday_Day)
                : ModI18n.Format("npc.birthday.normal", "{0} {1}", season, npc.Birthday_Day);
            subject.AddField(ModI18n.Get("npc.field.birthday", "Birthday"), bdayText, npc.isBirthday() ? new Color(185, 36, 98) : null);
        }

        // Friendship
        if (friendship != null)
        {
            int hearts = friendship.Points / NPC.friendshipPointsPerHeartLevel;
            int maxHearts = friendship.IsMarried() ? 14 : 10;
            int remainder = friendship.Points % NPC.friendshipPointsPerHeartLevel;
            int needed = NPC.friendshipPointsPerHeartLevel - remainder;
            string nextInfo = hearts < maxHearts
                ? ModI18n.Format("npc.friendship.next", " ({0} pts to next heart)", needed)
                : ModI18n.Get("npc.friendship.max", " (Max)");
            subject.AddField(
                ModI18n.Get("npc.field.friendship", "Friendship"),
                ModI18n.Format("npc.friendship.value", "{0} / {1} Hearts [{2} pts]{3}", hearts, maxHearts, friendship.Points, nextInfo),
                new Color(172, 42, 62));

            string talkStatus = friendship.TalkedToToday
                ? ModI18n.Get("npc.talk.yes", "Talked today")
                : ModI18n.Get("npc.talk.no", "Not talked today");
            string giftStatus = ModI18n.Format("npc.gifts.status", "Gifts today: {0}/1, this week: {1}/{2}", friendship.GiftsToday, friendship.GiftsThisWeek, NPC.maxGiftsPerWeek);
            subject.AddField(ModI18n.Get("npc.field.interaction", "Interaction"), $"{talkStatus}  |  {giftStatus}");
        }
        else
        {
            subject.AddField(ModI18n.Get("npc.field.friendship", "Friendship"), ModI18n.Get("npc.friendship.not_met", "Not yet met (0 Hearts)"));
        }

        // Current Location & Tile
        if (npc.currentLocation != null)
        {
            string locName = GetLocationDisplayName(npc.currentLocation);
            Point tile = npc.TilePoint;
            subject.AddField(
                ModI18n.Get("npc.field.location", "Location"),
                ModI18n.Format("npc.location.value", "{0} (Tile {1}, {2})", locName, tile.X, tile.Y));
        }

        // Schedule hint
        string scheduleSummary = BuildScheduleHint(npc);
        if (!string.IsNullOrWhiteSpace(scheduleSummary))
            subject.AddField(ModI18n.Get("npc.field.schedule", "Schedule"), scheduleSummary);

        // Loved & Liked Gifts from Game1.NPCGiftTastes
        if (Game1.NPCGiftTastes != null && Game1.NPCGiftTastes.TryGetValue(npc.Name, out string? tasteData) && !string.IsNullOrWhiteSpace(tasteData))
        {
            string[] parts = tasteData.Split('/');
            if (parts.Length > 1)
            {
                string loved = ResolveGiftTasteList(parts[1]);
                if (!string.IsNullOrWhiteSpace(loved))
                    subject.AddField(ModI18n.Get("npc.field.loved_gifts", "Loved Gifts"), loved, new Color(28, 118, 42));
            }
            if (parts.Length > 3)
            {
                string liked = ResolveGiftTasteList(parts[3]);
                if (!string.IsNullOrWhiteSpace(liked))
                    subject.AddField(ModI18n.Get("npc.field.liked_gifts", "Liked Gifts"), liked);
            }
            if (parts.Length > 7)
            {
                string hated = ResolveGiftTasteList(parts[7]);
                if (!string.IsNullOrWhiteSpace(hated))
                    subject.AddField(ModI18n.Get("npc.field.hated_gifts", "Hated Gifts"), hated, new Color(155, 45, 35));
            }
        }

        return subject;
    }

    public static LookupSubject BuildCrop(HoeDirt dirt, Crop crop, string? containerNote = null)
    {
        string harvestId = crop.indexOfHarvest.Value ?? "";
        var harvestData = !string.IsNullOrWhiteSpace(harvestId) ? ItemRegistry.GetData(harvestId) : null;
        string cropName = harvestData?.DisplayName
            ?? (crop.forageCrop.Value ? GetForageCropName(crop.whichForageCrop.Value) : ModI18n.Get("crop.unknown", "Unknown Crop"));

        string subtitle = string.IsNullOrWhiteSpace(containerNote)
            ? ModI18n.Get("crop.subtitle", "Crop")
            : ModI18n.Format("crop.subtitle_container", "Crop ({0})", containerNote);
        var subject = new LookupSubject(cropName, subtitle, harvestData?.Description);

        if (harvestData != null)
        {
            subject.PreviewTexture = harvestData.GetTexture();
            subject.PreviewSourceRect = harvestData.GetSourceRect();
        }

        if (crop.dead.Value)
        {
            subject.AddField(ModI18n.Get("crop.field.status", "Status"), ModI18n.Get("crop.status.dead", "Dead (withered)"), new Color(160, 35, 35));
            return subject;
        }

        bool ready = dirt.readyForHarvest();
        int totalPhases = Math.Max(1, crop.phaseDays.Count - 1);
        int currentPhase = Math.Min(crop.currentPhase.Value + 1, totalPhases);
        int daysLeft = CalculateDaysToHarvest(crop, ready);

        if (ready)
        {
            subject.AddField(ModI18n.Get("crop.field.growth", "Growth"), ModI18n.Get("crop.growth.ready", "READY TO HARVEST!"), new Color(24, 128, 38));
        }
        else
        {
            subject.AddField(
                ModI18n.Get("crop.field.growth", "Growth"),
                ModI18n.Format("crop.growth.progress", "Phase {0} / {1}  |  {2} day(s) remaining", currentPhase, totalPhases, daysLeft));
        }

        CropData? cropData = crop.GetData();
        if (cropData != null)
        {
            if (cropData.RegrowDays > 0)
                subject.AddField(
                    ModI18n.Get("crop.field.regrowth", "Regrowth"),
                    ModI18n.Format("crop.regrowth.value", "Regrows every {0} day(s) after harvest", cropData.RegrowDays));

            if (cropData.Seasons != null && cropData.Seasons.Count > 0)
                subject.AddField(
                    ModI18n.Get("crop.field.seasons", "Seasons"),
                    string.Join(", ", cropData.Seasons.Select(s => FormatSeasonName(s.ToString()))));
        }

        bool watered = dirt.state.Value == HoeDirt.watered;
        subject.AddField(
            ModI18n.Get("crop.field.watered", "Watered Today"),
            watered ? ModI18n.Get("common.yes", "Yes") : ModI18n.Get("crop.watered.no", "No (needs watering)"),
            watered ? new Color(26, 102, 168) : new Color(168, 72, 24));

        string fertName = ResolveFertilizerName(dirt.fertilizer.Value);
        subject.AddField(ModI18n.Get("crop.field.fertilizer", "Fertilizer"), fertName);

        if (!string.IsNullOrWhiteSpace(harvestId))
        {
            Item? sample = ItemRegistry.Create(harvestId, allowNull: true);
            if (sample != null)
            {
                int price = sample.sellToStorePrice();
                if (price > 0)
                    subject.AddField(ModI18n.Get("crop.field.base_price", "Base Sell Price"), $"{price:N0}g");
            }
        }

        return subject;
    }

    public static LookupSubject BuildWorldObject(SObject obj, ModConfig config)
    {
        string category = obj.getCategoryName();
        if (string.IsNullOrWhiteSpace(category))
            category = obj.bigCraftable.Value
                ? ModI18n.Get("object.category.craftable", "Craftable / Machine")
                : ModI18n.Get("object.category.world", "World Object");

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
                subject.AddField(
                    ModI18n.Get("object.field.producing", "Producing / Holding"),
                    $"{held.DisplayName} x{held.Stack} [{heldQuality}]{priceSuffix}",
                    new Color(36, 98, 148));
            }

            if (obj.readyForHarvest.Value || obj.MinutesUntilReady <= 0)
            {
                subject.AddField(
                    ModI18n.Get("object.field.machine_status", "Machine Status"),
                    ModI18n.Get("object.machine.ready", "READY TO COLLECT!"),
                    new Color(24, 128, 38));
            }
            else
            {
                subject.AddField(
                    ModI18n.Get("object.field.time_remaining", "Time Remaining"),
                    FormatMinutes(obj.MinutesUntilReady),
                    new Color(158, 92, 16));
            }
        }

        AppendCommonItemFields(subject, obj, config);
        return subject;
    }

    public static LookupSubject BuildItem(Item item, ModConfig config)
    {
        string category = item.getCategoryName();
        if (string.IsNullOrWhiteSpace(category))
            category = ModI18n.Get("object.category.item", "Item");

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

        var subject = new LookupSubject(name, ModI18n.Format("animal.subtitle", "Farm Animal ({0})", type));
        if (animal.Sprite?.Texture != null)
        {
            subject.PreviewTexture = animal.Sprite.Texture;
            subject.PreviewSourceRect = animal.Sprite.SourceRect;
        }

        int hearts = animal.friendshipTowardFarmer.Value / 200;
        subject.AddField(
            ModI18n.Get("animal.field.friendship", "Friendship"),
            ModI18n.Format("animal.friendship.value", "{0} / 5 Hearts ({1} / 1000 pts)", hearts, animal.friendshipTowardFarmer.Value),
            new Color(172, 42, 62));
        subject.AddField(ModI18n.Get("animal.field.happiness", "Happiness"), $"{animal.happiness.Value} / 255");
        subject.AddField(
            ModI18n.Get("animal.field.maturity", "Maturity"),
            animal.isBaby()
                ? ModI18n.Format("animal.maturity.baby", "Baby ({0} days old)", animal.age.Value)
                : ModI18n.Format("animal.maturity.adult", "Adult ({0} days old)", animal.age.Value));
        subject.AddField(
            ModI18n.Get("animal.field.care", "Care Today"),
            ModI18n.Format(
                "animal.care.value",
                "Petted: {0}  |  Fed: {1}",
                animal.wasPet.Value ? ModI18n.Get("common.yes", "Yes") : ModI18n.Get("common.no", "No"),
                animal.fullness.Value > 0 ? ModI18n.Get("common.yes", "Yes") : ModI18n.Get("common.no", "No")));

        string mood = animal.getMoodMessage();
        if (!string.IsNullOrWhiteSpace(mood))
            subject.AddField(ModI18n.Get("animal.field.mood", "Mood"), mood);

        if (!string.IsNullOrWhiteSpace(animal.currentProduce.Value))
        {
            var prod = ItemRegistry.GetData(animal.currentProduce.Value);
            subject.AddField(
                ModI18n.Get("animal.field.ready_produce", "Ready Produce"),
                $"{prod?.DisplayName ?? animal.currentProduce.Value} ({FormatQuality(animal.produceQuality.Value)})",
                new Color(24, 128, 38));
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
                        produces.Add(ModI18n.Format("animal.produce.deluxe", "{0} (Deluxe)", pd?.DisplayName ?? p.ItemId));
                    }
                }
            }
            if (produces.Count > 0)
                subject.AddField(ModI18n.Get("animal.field.possible_produce", "Possible Produce"), string.Join(", ", produces.Distinct()));
        }

        int sellPrice = animal.getSellPrice();
        if (sellPrice > 0)
            subject.AddField(ModI18n.Get("animal.field.sell_value", "Sell Value"), $"{sellPrice:N0}g");

        return subject;
    }

    public static LookupSubject BuildMonster(Monster monster)
    {
        string name = string.IsNullOrWhiteSpace(monster.displayName) ? monster.Name : monster.displayName;
        var subject = new LookupSubject(name, ModI18n.Get("monster.subtitle", "Monster"));
        if (monster.Sprite?.Texture != null)
        {
            subject.PreviewTexture = monster.Sprite.Texture;
            subject.PreviewSourceRect = monster.Sprite.SourceRect;
        }

        subject.AddField(ModI18n.Get("monster.field.health", "Health"), $"{monster.Health} / {monster.MaxHealth} HP", new Color(175, 36, 36));
        subject.AddField(ModI18n.Get("monster.field.damage", "Damage"), ModI18n.Format("monster.damage.value", "{0} contact damage", monster.DamageToFarmer));
        subject.AddField(ModI18n.Get("monster.field.xp", "XP Reward"), ModI18n.Format("monster.xp.value", "{0} Combat XP", monster.ExperienceGained));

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
            subject.AddField(ModI18n.Get("monster.field.drops", "Potential Drops"), drops);
        }
        else
        {
            subject.AddField(ModI18n.Get("monster.field.drops", "Potential Drops"), ModI18n.Get("common.none", "None"));
        }

        return subject;
    }

    public static LookupSubject BuildFruitTree(FruitTree tree)
    {
        var data = tree.GetData();
        string title = ModI18n.Get("tree.fruit.title_generic", "Fruit Tree");
        if (data?.Fruit != null && data.Fruit.Count > 0)
        {
            var fruitData = ItemRegistry.GetData(data.Fruit[0].ItemId);
            if (fruitData != null)
                title = ModI18n.Format("tree.fruit.title_named", "{0} Tree", fruitData.DisplayName);
        }

        var subject = new LookupSubject(title, ModI18n.Get("tree.fruit.subtitle", "Fruit Tree"));
        if (tree.daysUntilMature.Value > 0)
            subject.AddField(
                ModI18n.Get("tree.fruit.field.maturity", "Maturity"),
                ModI18n.Format("tree.fruit.growing", "Growing ({0} days until mature)", tree.daysUntilMature.Value));
        else
            subject.AddField(
                ModI18n.Get("tree.fruit.field.maturity", "Maturity"),
                ModI18n.Get("tree.fruit.mature", "Mature"),
                new Color(24, 128, 38));

        subject.AddField(ModI18n.Get("tree.fruit.field.count", "Fruit On Tree"), $"{tree.fruit.Count} / {FruitTree.maxFruitsOnTrees}");
        subject.AddField(
            ModI18n.Get("tree.fruit.field.in_season", "In Season Here"),
            tree.IsInSeasonHere() ? ModI18n.Get("common.yes", "Yes") : ModI18n.Get("common.no", "No"));
        return subject;
    }

    public static LookupSubject BuildWildTree(Tree tree)
    {
        string stage = tree.stump.Value
            ? ModI18n.Get("tree.wild.stump", "Stump")
            : tree.growthStage.Value >= Tree.treeStage
                ? ModI18n.Get("tree.wild.full", "Fully Grown")
                : ModI18n.Format("tree.wild.stage", "Stage {0} / {1}", tree.growthStage.Value, Tree.treeStage);

        var subject = new LookupSubject(
            ModI18n.Format("tree.wild.title", "Wild Tree ({0})", tree.treeType.Value),
            ModI18n.Get("tree.wild.subtitle", "Tree"));
        subject.AddField(ModI18n.Get("tree.wild.field.growth", "Growth"), stage);
        subject.AddField(
            ModI18n.Get("tree.wild.field.status", "Status"),
            ModI18n.Format(
                "tree.wild.status.value",
                "Fertilized: {0}  |  Tapped: {1}  |  Moss: {2}",
                tree.fertilized.Value ? ModI18n.Get("common.yes", "Yes") : ModI18n.Get("common.no", "No"),
                tree.tapped.Value ? ModI18n.Get("common.yes", "Yes") : ModI18n.Get("common.no", "No"),
                tree.hasMoss.Value ? ModI18n.Get("common.yes", "Yes") : ModI18n.Get("common.no", "No")));
        return subject;
    }

    private static void AppendCommonItemFields(LookupSubject subject, Item item, ModConfig config)
    {
        subject.AddField(ModI18n.Get("item.field.quality", "Quality"), FormatQuality(item.Quality));

        int unitPrice = item.sellToStorePrice();
        if (unitPrice > 0)
        {
            if (item.Stack > 1)
                subject.AddField(
                    ModI18n.Get("item.field.sell_value", "Sell Value"),
                    ModI18n.Format("item.sell_value.stack", "{0:N0}g each  |  {1:N0}g stack ({2})", unitPrice, unitPrice * item.Stack, item.Stack),
                    new Color(138, 92, 12));
            else
                subject.AddField(ModI18n.Get("item.field.sell_value", "Sell Value"), $"{unitPrice:N0}g", new Color(138, 92, 12));
        }

        if (item is SObject sObj && sObj.Edibility != SObject.inedible)
        {
            int stamina = sObj.staminaRecoveredOnConsumption();
            int health = sObj.healthRecoveredOnConsumption();
            string staminaText = (stamina >= 0 ? "+" : "") + stamina;
            string healthText = (health >= 0 ? "+" : "") + health;
            subject.AddField(
                ModI18n.Get("item.field.edibility", "Edibility"),
                ModI18n.Format("item.edibility.value", "Energy: {0}  |  Health: {1}", staminaText, healthText));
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
                    ? string.Join(", ", lovers.Take(12)) + ModI18n.Format("item.loved_by.more", " (+{0} more)", lovers.Count - 12)
                    : string.Join(", ", lovers);
                subject.AddField(ModI18n.Get("item.field.loved_by", "Loved By"), summary, new Color(28, 118, 42));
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
            return ModI18n.Get("common.none", "None");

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
                if (CategoryDefaults.TryGetValue(catId, out string? catDefault))
                    names.Add(ModI18n.Get($"category.{catId}", catDefault));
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
        return !string.IsNullOrWhiteSpace(d) ? d : loc.NameOrUniqueName ?? loc.Name ?? ModI18n.Get("common.unknown", "Unknown");
    }

    private static string GetForageCropName(string? which) => which switch
    {
        "1" => ModI18n.Get("crop.forage.spring_onion", "Spring Onion"),
        "2" => ModI18n.Get("crop.forage.ginger", "Ginger"),
        _ => ModI18n.Get("crop.forage.generic", "Forage Crop")
    };

    private static string FormatQuality(int quality) => quality switch
    {
        SObject.medQuality => ModI18n.Get("quality.silver", "Silver"),
        SObject.highQuality => ModI18n.Get("quality.gold", "Gold"),
        SObject.bestQuality => ModI18n.Get("quality.iridium", "Iridium"),
        _ => ModI18n.Get("quality.normal", "Normal")
    };

    private static string FormatMinutes(int totalMinutes)
    {
        if (totalMinutes <= 0)
            return ModI18n.Get("common.ready", "Ready");

        int days = totalMinutes / 1440;
        int hours = (totalMinutes % 1440) / 60;
        int mins = totalMinutes % 60;

        if (days > 0)
            return ModI18n.Format("duration.days", "{0:N0} min ({1}d {2}h {3}m)", totalMinutes, days, hours, mins);
        if (hours > 0)
            return ModI18n.Format("duration.hours", "{0:N0} min ({1}h {2}m)", totalMinutes, hours, mins);
        return ModI18n.Format("duration.minutes", "{0} min", mins);
    }

    private static string FormatSeasonName(string? season)
    {
        if (string.IsNullOrWhiteSpace(season))
            return "";

        return season.Trim().ToLowerInvariant() switch
        {
            "spring" => ModI18n.Get("season.spring", "Spring"),
            "summer" => ModI18n.Get("season.summer", "Summer"),
            "fall" => ModI18n.Get("season.fall", "Fall"),
            "winter" => ModI18n.Get("season.winter", "Winter"),
            _ => Capitalize(season)
        };
    }

    private static string Capitalize(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        return char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
