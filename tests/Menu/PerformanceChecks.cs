using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UmbraMenu;
using UnityEngine;
using Root = UmbraMenu.UmbraMenu;

partial class UiChecks
{
    private static void PerformanceChecks()
    {
        CheckDisplayCaches();
        CheckCatalogViewport();
        CheckThemeOwnership();
        CheckDiagnostics();
    }

    private static void CheckDisplayCaches()
    {
        Setup();
        Root.WindowWidth = 680;
        Root.WindowHeight = 560;
        MenuUI.ResetWindow();
        Event.current = new Event { type = EventType.Repaint };
        var page = new ShownPage();
        page.SetActivatingButton(Root.mainMenu.GetButtons()[5]);
        Root.menus[6] = page;
        MenuUI.NavigateTo(6);
        Assert(page.GetActivatingButton().IsEnabled(), "Navigation must synchronize the activating row immediately.");
        MenuUI.Draw();
        MenuUI.Draw();
        Assert(page.Shows == 1, "A steady page must be shown only once.");

        Root.mainMenu.SetEnabled(false);
        Assert(MenuUI.NeedsDraw(EventType.Layout), "The first closed pass must be able to clean up the previous window.");
        MenuUI.Draw();
        Assert(!MenuUI.NeedsDraw(EventType.Layout) && !MenuUI.NeedsDraw(EventType.MouseDown)
            && MenuUI.NeedsDraw(EventType.Repaint), "A steady closed menu must only schedule repaint work.");
        GUI.Labels.Clear();
        Event.current.type = EventType.Layout;
        MenuUI.DrawWatermark();
        Assert(GUI.Labels.Count == 0, "Closed watermark layout must not draw labels.");
        Event.current.type = EventType.Repaint;
        Loader.devBuild = Loader.updateAvailable = false;
        Root.keybindDict["MAIN MENU"].KeyCode = KeyCode.Insert;
        MenuUI.DrawWatermark();
        string original = GUI.Labels.Keys.Single(label => label.EndsWith("Open menu"));
        GUI.Labels.Clear();
        MenuUI.DrawWatermark();
        Assert(ReferenceEquals(original, GUI.Labels.Keys.Single(label => label.EndsWith("Open menu"))),
            "An unchanged binding must reuse the formatted watermark hint.");
        Root.keybindDict["MAIN MENU"].KeyCode = KeyCode.Keypad2;
        Loader.updateAvailable = true;
        GUI.Labels.Clear();
        MenuUI.DrawWatermark();
        Assert(GUI.Labels.ContainsKey("Num 2 / Num 0  |  Open menu")
            && GUI.Labels.ContainsKey("UMBRA / v" + Root.VERSION + " / " + Root.DLC_NAME + " / UPDATE AVAILABLE"),
            "Rebinding and an update-status change must invalidate their respective watermark text.");
        Loader.devBuild = true;
        Root.keybindDict["MAIN MENU"].KeyCode = KeyCode.None;
        Root.mainMenu.SetEnabled(true);
        page.GetActivatingButton().SetEnabled(false);
        GUI.Labels.Clear();
        MenuUI.DrawWatermark();
        MenuUI.Draw();
        Assert(page.Shows == 2 && page.GetActivatingButton().IsEnabled(),
            "Reopening must immediately refresh the visible page and its activating row.");
        Assert(GUI.Labels.ContainsKey("Num 0  |  Close menu") && GUI.Labels.ContainsKey("Num 0  Toggle menu")
            && GUI.Labels.ContainsKey("Development build"), "The open hint, footer and dev badge must use current values.");
        Loader.devBuild = Loader.updateAvailable = false;
        Root.keybindDict["MAIN MENU"].KeyCode = KeyCode.Insert;

        MenuUI.NavigateTo(12);
        GUI.Labels.Clear();
        MenuUI.Draw();
        Assert(GUI.Labels.ContainsKey("Items / Spawn items"), "A child breadcrumb must follow its ancestor.");
        Root.menus[12].SetPrevMenuId(4);
        GUI.Labels.Clear();
        MenuUI.Draw();
        Assert(GUI.Labels.ContainsKey("Spawn / Spawn items"), "A changed parent must invalidate the cached breadcrumb.");

        Root.menus.Add(new Menu(new SearchableListMenu(18, new Rect(), "Packs")));
        Root.menus.Add(new Menu(new ListMenu(19, new Rect(), "First pack")));
        Root.menus[19].AddButtons(new List<Button>());
        MenuUI.NavigateTo(19);
        MenuUI.Draw();
        Root.menus[19].SetTitle("Second pack");
        MenuUI.Draw();
        Assert(GUI.Labels.ContainsKey("First pack") && GUI.Labels.ContainsKey("Second pack"), "Pack titles must stay live.");
    }

    private sealed class ShownPage : Menu
    {
        public int Shows;
        public ShownPage() : base(new NormalMenu(6, new Rect(), "Visuals")) { AddButtons(new List<Button>()); }
        internal override void OnShown() => Shows++;
    }

    private static void CheckCatalogViewport()
    {
        Setup();
        Root.navigationToggle = false;
        var menu = Root.menus[12];
        var catalog = (SearchableListMenu)Model(12);
        int pressed = 0;
        var rows = new List<Button>();
        for (int id = 1; id <= 1000; id++)
        {
            if (id == 2) continue;
            if (id == 8)
            {
                rows.Add(new Button(new DividerButton(menu, id, "Catalog heading", new Color32(255, 255, 255, 255), false)));
                continue;
            }
            int rowId = id;
            rows.Add(new Button(new NormalButton(menu, id, "Row " + id, () => pressed = rowId)));
        }
        menu.AddButtons(rows);
        MenuUI.NavigateTo(12);

        void DrawAt(float y)
        {
            catalog.CurrentScrollPosition = new Vector2(0, y);
            GUI.Labels.Clear();
            GUI.ButtonCalls = 0;
            MenuUI.DrawRows(catalog);
        }

        MenuUI.Draw();
        DrawAt(UITheme.RowHeight);
        Assert(GUI.Labels.ContainsKey("Row 1") && GUI.Labels.ContainsKey("Catalog heading"), "Rows and dividers touching the viewport must be included.");
        Assert(GUI.Labels["Row 3"].y == 2 * UITheme.RowPitch && !GUI.Labels.ContainsKey("Row 1000"),
            "Culling must preserve gaps and leave distant rows undrawn.");
        DrawAt(UITheme.RowHeight + .01f);
        Assert(!GUI.Labels.ContainsKey("Row 1"), "A row just above the viewport must be skipped.");
        float rowTenTop = 9 * UITheme.RowPitch;
        float bottomTouch = rowTenTop - GUI.LastViewport.height;
        DrawAt(bottomTouch - .01f);
        Assert(!GUI.Labels.ContainsKey("Row 10"), "A row just below the viewport must be skipped.");
        DrawAt(bottomTouch);
        Assert(GUI.Labels.ContainsKey("Row 10") && GUI.ButtonCalls <= 3 + GUI.LastViewport.height / UITheme.RowPitch,
            "The bottom boundary must include a touching row and draw only nearby controls.");

        float rowTop = 10 * UITheme.RowPitch;
        GUI.StartRowMousePass(EventType.MouseDown, rowTop);
        DrawAt(rowTop - 100);
        Assert(GUIUtility.hotControl != 0, "A visible catalog button must capture a mouse press.");
        GUI.StartRowMousePass(EventType.MouseUp, rowTop);
        DrawAt(rowTop - 5);
        Assert(pressed == 11 && GUIUtility.hotControl == 0, "Changing the visible range during a click must preserve the pressed row.");
        GUI.StartRowMousePass(EventType.MouseDown, rowTop);
        DrawAt(rowTop - 5);
        var replacement = new List<Button>(rows);
        menu.AddButtons(replacement);
        pressed = 0;
        GUI.StartRowMousePass(EventType.MouseUp, rowTop);
        DrawAt(rowTop - 5);
        Assert(pressed == 0 && GUIUtility.hotControl == 0, "Replacing results must cancel capture on the old controls.");
        GUI.EndRowMousePass();
        Event.current.type = EventType.Repaint;

        menu.AddButtons(new List<Button> { rows[2], rows[0] });
        DrawAt(0);
        Assert(!catalog.HasOrderedRows && GUI.Labels.ContainsKey("Row 1") && GUI.Labels.ContainsKey("Row 4"),
            "Unordered IDs must fall back safely without losing rows.");
        menu.AddButtons(new List<Button> { rows[0], rows[1] });
        DrawAt(0);
        Assert(catalog.HasOrderedRows && GUI.Labels.ContainsKey("Row 3"), "Replacing filtered results must rebuild the viewport index.");
    }

    private static void CheckThemeOwnership()
    {
        UITheme.Release();
        Root.GlassOpacity = .62f;
        var externalSkin = GUI.skin;
        var skin = UITheme.MenuSkin;
        var style = UITheme.BackgroundStyle;
        var panel = UITheme.PanelStyle;
        var rounded = style.normal.background;
        var panelTexture = panel.normal.background;
        var textStyle = UITheme.Label;
        var cursor = UITheme.ResizeCursor(0);
        Assert(ReferenceEquals(rounded, style.hover.background) && ReferenceEquals(panelTexture, UITheme.GroupStyle.hover.background),
            "Identical RGBA colors must share rounded textures.");
        Assert(cursor.IsReadable && !rounded.IsReadable, "Cursor pixels must stay readable while shared rounded textures discard CPU pixels.");
        Root.GlassOpacity = .7f;
        UITheme.Prepare();
        var mutable = style.normal.background;
        byte alpha = mutable.Pixels[528].a;
        int created = Texture2D.Created;
        int uploads = mutable.Uploads;
        Root.GlassOpacity = .7001f;
        UITheme.Prepare();
        Assert(uploads == mutable.Uploads, "Equivalent opacity bytes must not re-upload background pixels.");
        Root.GlassOpacity = .8f;
        UITheme.Prepare();
        Assert(ReferenceEquals(skin, UITheme.MenuSkin) && ReferenceEquals(panel, UITheme.PanelStyle)
            && ReferenceEquals(textStyle, UITheme.Label) && ReferenceEquals(style, UITheme.BackgroundStyle)
            && ReferenceEquals(mutable, style.normal.background) && created == Texture2D.Created
            && mutable.Pixels[528].a > alpha, "Changing opacity must update the existing background only.");
        Root.GlassOpacity = .62f;
        UITheme.Prepare();
        Assert(ReferenceEquals(rounded, style.normal.background) && rounded.Pixels[528].a == UITheme.Background.a,
            "Returning to the default RGBA must reuse the exact shared texture.");
        UITheme.Release();
        UITheme.Release();
        Assert(skin.DestroyCalls == 1 && panelTexture.DestroyCalls == 1 && rounded.DestroyCalls == 1
            && mutable.DestroyCalls == 1 && cursor.DestroyCalls == 1 && externalSkin.DestroyCalls == 0,
            "Repeated release must destroy each owned resource once and preserve the game's skin.");
        Assert(!ReferenceEquals(rounded, UITheme.BackgroundStyle.normal.background)
            && !ReferenceEquals(skin, UITheme.MenuSkin) && UITheme.ResizeCursor(0).IsReadable,
            "Drawing after release must reconstruct a usable theme and readable cursor.");
    }

    private static void CheckDiagnostics()
    {
        var messages = new List<string>();
        Assert(MenuPerformance.ProbeAllocationCounter(typeof(PerformanceChecksPlaceholder)) == null,
            "A missing allocation API must be detected without invoking reflection each frame.");
        Assert(MenuPerformance.ProbeAllocationCounter(typeof(SampleAllocationCounter))() == 512,
            "The detected allocation API must be callable as a cached delegate.");
        int attempted = 0;
        var fallback = new MenuPerformance(messages.Add, () =>
        {
            attempted++;
            throw new PlatformNotSupportedException();
        }, 0);
        fallback.RecordGuiPass(Stopwatch.Frequency / 100);
        fallback.RecordGuiPass(Stopwatch.Frequency / 50);
        fallback.RecordFrame(.016f, Stopwatch.Frequency - 1);
        Assert(messages.Count == 0, "Diagnostics must aggregate without writing per frame or per GUI pass.");
        fallback.RecordFrame(.034f, Stopwatch.Frequency);
        string report = messages.Single();
        Assert(report.Contains("frames=2 frameAvgMs=25.000 frameMaxMs=34.000")
            && report.Contains("menuGuiPasses=2 menuGuiAvgMsPerFrame=15.000 menuGuiMaxMsPerFrame=30.000"),
            "Whole-frame duration and all IMGUI passes must be reported with separate denominators.");
        fallback.RecordFrame(.01f, 2 * Stopwatch.Frequency);
        Assert(messages[1].Contains("frames=1") && messages[1].Contains("menuGuiPasses=0")
            && messages.All(message => message.Contains("mainThreadAllocatedBytes=unavailable")) && attempted == 1,
            "A counter unsupported at runtime must be disabled after one attempt and intervals must reset.");

        messages.Clear();
        long bytes = 10;
        var supported = new MenuPerformance(messages.Add, () => bytes, 0);
        bytes = 266;
        supported.RecordFrame(.02f, Stopwatch.Frequency);
        Assert(messages.Single().Contains("mainThreadAllocatedBytes=256"),
            "A supported allocation counter must report its interval delta.");
    }

    private sealed class PerformanceChecksPlaceholder { }
    private sealed class SampleAllocationCounter
    {
        public static long GetAllocatedBytesForCurrentThread() => 512;
    }
}
