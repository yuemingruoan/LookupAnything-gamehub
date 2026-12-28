using GameHub.ModRuntime;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Monsters;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using SObject = StardewValley.Object;

namespace LookupAnything;

internal static class SubjectResolver
{
    public static LookupSubject? ResolveUnderCursor(GhCursorPosition cursor, ModConfig config)
    {
        if (!Game1.hasLoadedGame || Game1.player == null)
            return null;

        // 1. Check active menu hover (Inventory, Social, Crafting, Chest/ItemGrabMenu, ShopMenu)
        if (Game1.activeClickableMenu != null)
        {
            return ResolveFromMenu(Game1.activeClickableMenu, config);
        }

        // 2. Check on-screen HUD Toolbar hover
        Item? toolbarItem = ResolveHoveredToolbarItem();
        if (toolbarItem != null)
            return SubjectBuilder.BuildItem(toolbarItem, config);

        // 3. Check world entities at cursor position
        var location = Game1.currentLocation;
        if (location == null)
            return null;

        int absX = (int)MathF.Round(cursor.AbsoluteX);
        int absY = (int)MathF.Round(cursor.AbsoluteY);
        if (absX == 0 && absY == 0)
        {
            absX = Game1.getMouseX() + Game1.viewport.X;
            absY = Game1.getMouseY() + Game1.viewport.Y;
        }

        Point tilePoint = new(cursor.TileX, cursor.TileY);
        if (tilePoint == Point.Zero && (absX != 0 || absY != 0))
            tilePoint = new Point(absX / Game1.tileSize, absY / Game1.tileSize);

        Vector2 tileVec = new(tilePoint.X, tilePoint.Y);

        // 3a. NPCs & Monsters (expand bounding box upward to cover sprite head)
        foreach (var npc in location.characters)
        {
            if (npc == null)
                continue;

            Rectangle box = npc.GetBoundingBox();
            Rectangle hitBox = new(box.X - 12, box.Y - 64, box.Width + 24, box.Height + 76);
            if (hitBox.Contains(absX, absY) || npc.TilePoint == tilePoint)
            {
                return npc is Monster monster
                    ? SubjectBuilder.BuildMonster(monster)
                    : SubjectBuilder.BuildNpc(npc);
            }
        }

        // 3b. Farm Animals
        foreach (var animal in location.Animals.Values)
        {
            if (animal == null)
                continue;

            Rectangle box = animal.GetBoundingBox();
            Rectangle hitBox = new(box.X - 12, box.Y - 40, box.Width + 24, box.Height + 52);
            if (hitBox.Contains(absX, absY) || animal.TilePoint == tilePoint)
                return SubjectBuilder.BuildFarmAnimal(animal);
        }

        // 3c. World Objects & Machines (check tile and 1 tile below for tall big craftables)
        if (TryGetObjectAt(location, tileVec, out var worldObj) && worldObj != null)
        {
            if (worldObj is IndoorPot pot && pot.hoeDirt.Value?.crop != null)
                return SubjectBuilder.BuildCrop(pot.hoeDirt.Value, pot.hoeDirt.Value.crop, ModI18n.Get("crop.container.garden_pot", "Garden Pot"));

            return SubjectBuilder.BuildWorldObject(worldObj, config);
        }

        // 3d. Crops (HoeDirt) & Trees
        if (location.terrainFeatures.TryGetValue(tileVec, out var tf))
        {
            if (tf is HoeDirt dirt && dirt.crop != null)
                return SubjectBuilder.BuildCrop(dirt, dirt.crop);

            if (tf is FruitTree fruitTree)
                return SubjectBuilder.BuildFruitTree(fruitTree);

            if (tf is Tree wildTree)
                return SubjectBuilder.BuildWildTree(wildTree);
        }

        // 3e. Fallback: check player's held item if clicking on the player
        Rectangle playerBox = Game1.player.GetBoundingBox();
        Rectangle playerHit = new(playerBox.X - 12, playerBox.Y - 64, playerBox.Width + 24, playerBox.Height + 76);
        if (playerHit.Contains(absX, absY) && Game1.player.CurrentItem != null)
            return SubjectBuilder.BuildItem(Game1.player.CurrentItem, config);

        return null;
    }

    private static bool TryGetObjectAt(GameLocation location, Vector2 tile, out SObject? obj)
    {
        if (location.Objects.TryGetValue(tile, out obj) && obj != null)
            return true;

        // Tall big craftables (Kegs, Furnaces, Preserves Jars, etc.) extend upward into the tile above.
        Vector2 below = new(tile.X, tile.Y + 1);
        if (location.Objects.TryGetValue(below, out var belowObj) && belowObj != null && belowObj.bigCraftable.Value)
        {
            obj = belowObj;
            return true;
        }

        obj = null;
        return false;
    }

    private static LookupSubject? ResolveFromMenu(IClickableMenu menu, ModConfig config)
    {
        int mx = Game1.getMouseX(true);
        int my = Game1.getMouseY(true);

        if (menu is GameMenu gameMenu)
        {
            var page = gameMenu.GetCurrentPage();
            if (page is InventoryPage invPage)
            {
                Item? item = invPage.hoveredItem ?? invPage.inventory?.getItemAt(mx, my);
                if (item != null)
                    return SubjectBuilder.BuildItem(item, config);
            }
            else if (page is SocialPage socialPage)
            {
                for (int i = 0; i < socialPage.characterSlots.Count; i++)
                {
                    if (socialPage.characterSlots[i].containsPoint(mx, my))
                    {
                        int entryIndex = socialPage.slotPosition + i;
                        if (entryIndex >= 0 && entryIndex < socialPage.SocialEntries.Count)
                        {
                            var entry = socialPage.SocialEntries[entryIndex];
                            if (entry.Character is NPC socialNpc)
                                return SubjectBuilder.BuildNpc(socialNpc);
                        }
                    }
                }
            }
            else if (page is CraftingPage craftPage)
            {
                Item? hovered = craftPage.hoverItem ?? craftPage.lastCookingHover ?? craftPage.hoverRecipe?.createItem();
                if (hovered != null)
                    return SubjectBuilder.BuildItem(hovered, config);
            }
            return null;
        }

        if (menu is ItemGrabMenu grabMenu)
        {
            Item? item = grabMenu.hoveredItem
                ?? grabMenu.ItemsToGrabMenu?.getItemAt(mx, my)
                ?? grabMenu.inventory?.getItemAt(mx, my);
            if (item != null)
                return SubjectBuilder.BuildItem(item, config);
            return null;
        }

        if (menu is ShopMenu shopMenu)
        {
            Item? item = shopMenu.hoveredItem as Item ?? shopMenu.inventory?.getItemAt(mx, my);
            if (item != null)
                return SubjectBuilder.BuildItem(item, config);
            return null;
        }

        if (menu is MenuWithInventory menuWithInv)
        {
            Item? item = menuWithInv.hoveredItem ?? menuWithInv.inventory?.getItemAt(mx, my);
            if (item != null)
                return SubjectBuilder.BuildItem(item, config);
        }

        return null;
    }

    private static Item? ResolveHoveredToolbarItem()
    {
        if (Game1.onScreenMenus == null)
            return null;

        int mx = Game1.getMouseX(true);
        int my = Game1.getMouseY(true);

        foreach (var hudMenu in Game1.onScreenMenus)
        {
            if (hudMenu is Toolbar toolbar)
            {
                if (toolbar.hoverItem != null)
                    return toolbar.hoverItem;

                for (int i = 0; i < toolbar.buttons.Count; i++)
                {
                    if (toolbar.buttons[i].containsPoint(mx, my) && i < Game1.player.Items.Count)
                        return Game1.player.Items[i];
                }
            }
        }

        return null;
    }
}
