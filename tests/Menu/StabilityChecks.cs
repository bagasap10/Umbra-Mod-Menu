using System;
using System.Linq;
using UmbraMenu;
using RoR2;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Root = UmbraMenu.UmbraMenu;

partial class Checks
{
    private static void CheckIconFailures()
    {
        var item = new ItemDef { IconReference = new AssetReferenceT<Sprite> { RuntimeKey = "Failing icon" } };
        int initial = Addressables.IconLoadCalls;
        Assert(CatalogIcons.Get(item) == null, "An unfinished icon must use the normal fallback.");
        var stale = Addressables.IconOperations["Failing icon"];
        stale.Status = AsyncOperationStatus.Failed;
        Assert(CatalogIcons.Get(item) == null && Addressables.IconLoadCalls == initial + 1,
            "A completed failed handle must be reused as a cached fallback.");
        stale.Valid = false;
        int released = Addressables.ReleaseCount;
        Assert(CatalogIcons.Get(item) == null && Addressables.IconLoadCalls == initial + 2 && Addressables.ReleaseCount == released,
            "An invalidated handle must be reacquired without releasing someone else's stale handle.");
        var current = Addressables.IconOperations["Failing icon"];
        current.Status = AsyncOperationStatus.Succeeded;
        current.Result = new Sprite();
        Assert(ReferenceEquals(CatalogIcons.Get(item), current.Result), "The replacement handle must provide the recovered sprite.");
        CatalogIcons.Release();
        CatalogIcons.Release();
        Assert(Addressables.ReleaseCount == released + 1, "A recovered icon handle must be released exactly once.");

        Addressables.ThrowNextIconLoad = true;
        Assert(CatalogIcons.Get(item) == null && CatalogIcons.Get(item) == null && Addressables.IconLoadCalls == initial + 3,
            "An icon that fails to start must not be requested again each paint.");
        CatalogIcons.Release();
        CatalogIcons.Get(item);
        Assert(Addressables.IconLoadCalls == initial + 4, "Reconstruction must retry a failed icon.");
        CatalogIcons.Release();
    }

    private static void CheckVisibleStats()
    {
        var oldParent = Root.menus[8];
        var oldPanel = Root.menus[9];
        CharacterBody oldBody = Root.LocalPlayerBody;
        bool oldCharacter = Root.characterCollected, oldOpen = Root.mainMenu.IsEnabled();
        var parent = PlainMenu(8);
        parent.AddButtons(new System.Collections.Generic.List<Button>
        {
            new Button(new NormalButton(parent, 7, "Live stats", () => { }))
        });
        Root.menus[8] = parent;
        Root.characterCollected = true;
        Root.LocalPlayerBody = new CharacterBody { damage = 11, killCountServer = 2 };
        Root.menus[9] = Root.viewStatsMenu = new UmbraMenu.Menus.ViewStats();
        Root.mainMenu.SetEnabled(true);
        MenuUI.NavigateTo(9);
        Event.current = new Event { type = EventType.Repaint };
        MenuUI.Draw();

        var damage = Row(UmbraMenu.Menus.ViewStats.damageStat);
        var kills = Row(UmbraMenu.Menus.ViewStats.killsStat);
        string firstDamage = damage.Text, firstKills = kills.Text;
        Assert(firstDamage == "DAMAGE : 11" && firstKills == "KILLS: 2", "The visible stats page must display the current body.");
        Time.unscaledTime += 1;
        MenuUI.Draw();
        Assert(ReferenceEquals(damage.Text, firstDamage) && ReferenceEquals(kills.Text, firstKills),
            "Unchanged stats must reuse their formatted labels.");
        Root.mainMenu.SetEnabled(false);
        MenuUI.Draw();
        Root.LocalPlayerBody.damage = 19;
        MenuUI.Draw();
        Assert(ReferenceEquals(damage.Text, firstDamage), "A closed menu must not update a hidden stats label.");
        Root.mainMenu.SetEnabled(true);
        MenuUI.Draw();
        Assert(damage.Text == "DAMAGE : 19" && ReferenceEquals(kills.Text, firstKills),
            "Reopening must refresh only changed stats immediately inside the normal refresh interval.");

        MenuUI.NavigateTo(0);
        Root.menus[8] = oldParent;
        Root.menus[9] = Root.viewStatsMenu = oldPanel;
        Root.LocalPlayerBody = oldBody;
        Root.characterCollected = oldCharacter;
        Root.mainMenu.SetEnabled(oldOpen);
    }

    static void StabilityChecks()
    {
        CatalogIcons.Release();
        int initial = Addressables.IconLoadCalls;
        var defs = Enumerable.Range(0, CatalogIcons.MaximumLoads).Select(i => new ItemDef { IconReference = new AssetReferenceT<Sprite> { RuntimeKey = "Bounded" + i } }).ToArray();
        foreach (var def in defs) CatalogIcons.Get(def);
        Assert(Addressables.IconLoadCalls == initial + CatalogIcons.MaximumLoads, "The icon cache must fill only to its bound.");
        var extra = new ItemDef { IconReference = new AssetReferenceT<Sprite> { RuntimeKey = "Extra" } };
        CatalogIcons.Get(extra);
        Assert(Addressables.IconLoadCalls == initial + CatalogIcons.MaximumLoads, "Pending loads must neither be evicted nor allow an unbounded queue.");
        Addressables.IconOperations["Bounded0"].Status = AsyncOperationStatus.Succeeded;
        Addressables.IconOperations["Bounded0"].Result = new Sprite();
        int released = Addressables.ReleaseCount;
        CatalogIcons.Get(extra);
        Assert(Addressables.ReleaseCount == released + 1 && Addressables.IconLoadCalls == initial + CatalogIcons.MaximumLoads + 1, "A full cache must release the least recently used completed handle before loading another.");
        released = Addressables.ReleaseCount; CatalogIcons.Release();
        Assert(Addressables.ReleaseCount == released + CatalogIcons.MaximumLoads, "Unload must release every remaining owned icon, including pending loads.");
        CatalogIcons.Release(); Assert(Addressables.ReleaseCount == released + CatalogIcons.MaximumLoads, "Repeated cleanup must be idempotent.");

        CheckIconFailures();
        CheckVisibleStats();

        var crit = ItemCatalog.FindItemIndex("CritGlasses");
        Root.InGame = true; Root.LocalPlayerInv = new Inventory(); Root.LocalPlayerInv.Counts[crit] = int.MaxValue - 9;
        Assert(!ItemPacks.Give(ItemPacks.All.Single(p => p.Name == "Crits"), out _) && Root.LocalPlayerInv.Counts.Count == 1 && Root.LocalPlayerInv.Counts[crit] == int.MaxValue - 9,
            "An overflowing pack must reject all ingredients before inventory mutation.");
        Root.LocalPlayerInv.Counts[crit] = int.MaxValue - 1;
        var duplicate = new ItemPack("Repeated ingredients", new PackPickup("CritGlasses", "Glasses"), new PackPickup("CritGlasses", "Glasses"));
        Assert(!ItemPacks.Give(duplicate, out _) && Root.LocalPlayerInv.Counts[crit] == int.MaxValue - 1, "Repeated ingredients must be validated together before either grant can overflow.");
        Root.LocalPlayerInv.Counts[crit] = 0;
        Assert(!ItemPacks.Give(new ItemPack("Invalid quantity", new PackPickup("CritGlasses", "Glasses", 0)), out _) && Root.LocalPlayerInv.Counts[crit] == 0, "An invalid ingredient quantity must reject the whole pack.");
        Assert(InventorySafety.CanAdd(int.MaxValue - 10, 10) && !InventorySafety.CanAdd(int.MaxValue - 9, 10), "Stack validation must support the integer boundary without overflowing arithmetic.");
        Assert(!InventorySafety.CanAdd(-1, 1) && !InventorySafety.CanAdd(0, 0) && !InventorySafety.CanAdd(0, -1), "Invalid counts must never be treated as safe grants.");
        Assert(InventorySafety.RollCount(int.MaxValue) == 500 && InventorySafety.BulkQuantity(int.MaxValue) == 1000, "One click must have a bounded amount of work.");
        var items = (UmbraMenu.Menus.Items)Root.menus[3];
        items.ItemsToRoll = int.MaxValue; items.AllItemsQuantity = int.MaxValue;
        Assert(items.ItemsToRoll == 500 && items.AllItemsQuantity == 1000, "The production quantity properties must clamp the values displayed by the menu.");
        items.ItemsToRoll = int.MinValue; items.AllItemsQuantity = int.MinValue;
        Assert(items.ItemsToRoll == 5 && items.AllItemsQuantity == 1, "Production quantity properties must restore positive minimums after invalid inputs.");

        RoR2.Run.instance = new RoR2.Run(); Root.characterCollected = Root.InGame = true;
        Root.LocalPlayerBody = new RoR2.CharacterBody(); UnityEngine.Networking.NetworkServer.active = true;
        Root.mainMenu.AddButtons(new System.Collections.Generic.List<Button> { new Button(new NormalButton(Root.mainMenu, 5, "TELEPORTER", () => { })) });
        var menu = new UmbraMenu.Menus.Teleporter(); Root.menus[5] = menu;
        UmbraMenu.Menus.Teleporter.ReleaseAssets();
        var portal = PortalCatalog.Find("anima"); Time.unscaledTime += 10;
        int spawned = UnityEngine.Networking.NetworkServer.Spawned.Count;
        menu.SpawnPortals("anima"); menu.SpawnPortals("anima");
        UmbraMenu.Menus.Teleporter.ReleaseAssets(); Addressables.Complete(portal.Address, Prefab("Late"));
        Assert(UnityEngine.Networking.NetworkServer.Spawned.Count == spawned, "A load finishing after menu unload must not create a portal.");
        Time.unscaledTime += 2; menu.SpawnPortals("anima"); Addressables.Complete(portal.Address, Prefab("Current"));
        Assert(UnityEngine.Networking.NetworkServer.Spawned.Count == spawned + 1, "A later generation must still be able to spawn its own portal.");
        menu.SpawnPortals("anima"); Assert(UnityEngine.Networking.NetworkServer.Spawned.Count == spawned + 1, "Rapid repeat clicks must not create duplicate portals.");
        UmbraMenu.Menus.Teleporter.ReleaseAssets();

        var actionMenu = new Menu(new NormalMenu(98, new Rect(), "Actions"));
        var failing = new Button(new TogglableButton(actionMenu, 1, "OFF", "ON", () => { }, () => { throw new InvalidOperationException("broken feature"); }));
        failing.Activate(); Assert(!failing.IsEnabled(), "A failing button must restore its state and contain the managed exception.");
        var exit = new Button(new NormalButton(actionMenu, 2, "Exit GUI", () => { throw new ExitGUIException(); }));
        bool propagated = false; try { exit.Activate(); } catch (ExitGUIException) { propagated = true; }
        Assert(propagated, "Unity's ExitGUI signal must never be swallowed as a feature failure.");
    }
}
