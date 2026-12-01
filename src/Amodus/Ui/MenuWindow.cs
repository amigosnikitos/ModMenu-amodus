using System;
using System.Collections.Generic;
using Amodus.Features;
using UnityEngine;

namespace Amodus.Ui;

/// <summary>
/// The Amodus window: a dark, flat window with a title bar, tabs on the left and one row per feature on the right.
/// A tab with more rows than fit is scrolled (mouse wheel, or the bar at the right edge of the window).
/// It is split in two on purpose: <see cref="Update"/> reads the mouse and the keyboard from Unity's Input
/// (clicks, dragging, scrolling, picking a new hotkey), <see cref="Draw"/> only draws, through <see cref="Painter"/>.
/// All sizes are in "layout units"; <see cref="Scale"/> turns them into pixels.
/// The rows of the Players tab (they have buttons and grids of their own) are in MenuWindow.Players.cs.
/// </summary>
internal static partial class MenuWindow
{
    public static bool Visible { get; private set; }

    /// <summary>True while the menu waits for the player to press a new key.</summary>
    public static bool IsRebinding => _rebindFeature != null || _rebindMenuKey;

    // ---- size ----
    private const float BaseScale = 1.25f;      // layout unit -> pixels on a 1080p screen, at the normal menu size
    private const float WindowWidth = 560f;
    private const float TitleHeight = 34f;
    private const float FooterHeight = 26f;
    private const float SidebarWidth = 132f;
    private const float Pad = 10f;
    private const float RowHeight = 50f;
    private const float RowGap = 6f;
    private const float TabHeight = 34f;
    private const float TabGap = 2f;
    private const float ChipWidth = 66f;
    private const float ChipHeight = 24f;

    // The rows are shown in an area as high as BodyRows normal rows (less on a small screen, but never less than MinBodyRows);
    // a tab with more rows than fit is scrolled, one row at a time.
    private const int BodyRows = 8;
    private const int MinBodyRows = 4;
    private const float BodyHeightMax = BodyRows * RowHeight + (BodyRows - 1) * RowGap;
    private const float BodyHeightMin = MinBodyRows * RowHeight + (MinBodyRows - 1) * RowGap;
    private const float ScreenMargin = 8f;

    // The scroll bar sits in the free space at the right edge of the window.
    private const float ScrollbarWidth = 4f;
    private const float ScrollbarRight = 7f;
    private const float ScrollbarHitWidth = 10f;

    // A palette row (see PaletteFeature) is a normal row with a grid of colour swatches under it.
    private const int SwatchColumns = 6;
    private const float SwatchHeight = 34f;
    private const float SwatchGap = 8f;
    private const float SwatchSide = 14f;       // free space left and right of the grid
    private const float SwatchBottom = 12f;     // free space under the grid

    // A stepper row ([-] value [+]): a held button repeats after RepeatDelay, then every RepeatInterval seconds.
    private const float RepeatDelay = 0.45f;
    private const float RepeatInterval = 0.1f;
    private const float StepButtonWidth = 28f;
    private const float StepValueWidth = 64f;

    private const float TitleFont = 17f;
    private const float BodyFont = 15f;
    private const float SmallFont = 12.5f;
    private const float ChipFont = 13f;

    private const string DefaultHint = "Click a row: on / off or run     Right-click a row or click its key: new key";

    // ---- colours ----
    private static readonly Color Panel = Rgb(0.067f, 0.067f, 0.078f);
    private static readonly Color TitleBar = Rgb(0.043f, 0.043f, 0.051f);
    private static readonly Color Sidebar = Rgb(0.055f, 0.055f, 0.065f);
    private static readonly Color SidebarHover = Rgb(0.082f, 0.082f, 0.097f);
    private static readonly Color Row = Rgb(0.105f, 0.105f, 0.122f);
    private static readonly Color RowHover = Rgb(0.135f, 0.135f, 0.157f);
    private static readonly Color Chip = Rgb(0.17f, 0.17f, 0.2f);
    private static readonly Color ChipHover = Rgb(0.23f, 0.23f, 0.27f);
    private static readonly Color TrackOff = Rgb(0.22f, 0.22f, 0.26f);
    private static readonly Color KnobOff = Rgb(0.62f, 0.62f, 0.68f);
    private static readonly Color Accent = Rgb(0.58f, 0.43f, 1f);
    private static readonly Color CloseHover = Rgb(0.78f, 0.22f, 0.27f);
    private static readonly Color White = Rgb(1f, 1f, 1f);
    private static readonly Color TextBright = Rgb(0.95f, 0.95f, 0.97f);
    private static readonly Color TextMid = Rgb(0.78f, 0.78f, 0.84f);
    private static readonly Color TextDim = Rgb(0.56f, 0.56f, 0.64f);

    // ---- state ----
    private static bool _built;
    private static string[] _tabs;
    private static Feature[][] _tabFeatures;
    private static int[] _scroll;               // for each tab: the number of the first row that is shown
    private static float _bodyHeight = BodyHeightMax;
    private static float _height;
    private static int _tab;

    // The rows of the open tab that are listed now (a row can hide itself, see Feature.IsShown), and which of them are on the screen:
    // the rows _first up to (not including) _end. Worked out again every frame, see RefreshView.
    private static readonly List<Feature> _view = new List<Feature>();
    private static int _first;
    private static int _end;
    private static int _maxFirst;               // the highest number the first row can have: from it to the last row everything fits
    private static bool _overflow;              // true when there are more rows than fit
    private static bool _dragBar;
    private static bool _wheelBroken;
    private static Feature _reveal;            // a row that has to be shown whole (the next time the rows are laid out)

    private static bool _placed;
    private static float _x;
    private static float _y;
    private static bool _dragging;
    private static float _dragDx;
    private static float _dragDy;
    private static float _mx = -10000f;
    private static float _my = -10000f;

    private static Feature _rebindFeature;
    private static bool _rebindMenuKey;
    private static KeyCode[] _bindableKeys;

    // The - or + button of a stepper row that is held down.
    private static StepperFeature _holdStepper;
    private static int _holdDirection;
    private static float _holdNext;

    public static void Toggle()
    {
        Visible = !Visible;

        if (!Visible)
        {
            CancelBinding();
            _dragging = false;
            _dragBar = false;
            _holdStepper = null;
        }
    }

    private static Color Rgb(float r, float g, float b)
    {
        return new Color(r, g, b, 1f);
    }

    // ------------------------------------------------------------------ layout

    /// <summary>Layout units to pixels. Follows the screen height, so the menu looks the same on 1080p, 1440p and 4K.</summary>
    private static float Scale()
    {
        float s = Screen.height / 1080f;
        if (s < 0.5f)
            s = 0.5f;
        else if (s > 3f)
            s = 3f;

        return s * BaseScale * AmodusPlugin.UiScale.Value;
    }

    /// <summary>Groups the features into tabs (in the order in which a tab is met first). Done once.</summary>
    private static void Build()
    {
        if (_built)
            return;

        _built = true;

        var names = new List<string>();
        foreach (var feature in FeatureRegistry.All)
        {
            if (!names.Contains(feature.Category))
                names.Add(feature.Category);
        }

        _tabs = names.ToArray();
        _tabFeatures = new Feature[_tabs.Length][];
        _scroll = new int[_tabs.Length];

        for (int i = 0; i < _tabs.Length; i++)
        {
            var list = new List<Feature>();
            foreach (var feature in FeatureRegistry.All)
            {
                if (feature.Category == _tabs[i])
                    list.Add(feature);
            }

            _tabFeatures[i] = list.ToArray();
        }
    }

    /// <summary>
    /// Works out the height of the window: the area of the rows is BodyRows rows high, or less when the screen is small
    /// (the menu can be made bigger in the settings). The tab buttons have to fit in the sidebar too.
    /// </summary>
    private static void UpdateSize(float scale)
    {
        float chrome = TitleHeight + 1f + 2f * Pad + FooterHeight;
        float body = Math.Min(BodyHeightMax, Screen.height / scale - chrome - ScreenMargin);

        float sidebar = _tabs.Length * (TabHeight + TabGap) - TabGap;
        body = Math.Max(body, Math.Max(BodyHeightMin, sidebar));

        _bodyHeight = body;
        _height = chrome + body;
    }

    /// <summary>Puts the window in the middle of the screen the first time, and keeps it on the screen after that.</summary>
    private static void KeepOnScreen(float scale)
    {
        float maxX = Math.Max(0f, Screen.width / scale - WindowWidth);
        float maxY = Math.Max(0f, Screen.height / scale - _height);

        if (!_placed)
        {
            _x = maxX * 0.5f;
            _y = maxY * 0.5f;
            _placed = true;
        }

        _x = Math.Min(Math.Max(_x, 0f), maxX);
        _y = Math.Min(Math.Max(_y, 0f), maxY);
    }

    private static Rect WindowRect() => new Rect(_x, _y, WindowWidth, _height);

    private static Rect TitleRect(Rect w) => new Rect(w.x, w.y, WindowWidth, TitleHeight);

    private static Rect CloseRect(Rect w) => new Rect(w.x + WindowWidth - TitleHeight, w.y, TitleHeight, TitleHeight);

    private static float BodyTop(Rect w) => w.y + TitleHeight + 1f + Pad;

    private static Rect TabRect(Rect w, int index)
    {
        return new Rect(w.x, BodyTop(w) + index * (TabHeight + TabGap), SidebarWidth, TabHeight);
    }

    /// <summary>The height of the row of a feature: a normal row, or a row with a grid under it (swatches, or the grid of a player).</summary>
    private static float HeightOf(Feature feature)
    {
        var player = feature as PlayerRowFeature;
        if (player != null)
            return PlayerRowHeight(player);

        var palette = feature as PaletteFeature;
        if (palette == null)
            return RowHeight;

        int rows = (palette.Count + SwatchColumns - 1) / SwatchColumns;
        return rows <= 0 ? RowHeight : RowHeight + rows * SwatchHeight + (rows - 1) * SwatchGap + SwatchBottom;
    }

    /// <summary>The place of the row with this number in the list of the open tab (only rows that are on the screen have one).</summary>
    private static Rect RowRect(Rect w, int index)
    {
        float y = 0f;
        for (int i = _first; i < index; i++)
            y += HeightOf(_view[i]) + RowGap;

        return new Rect(w.x + SidebarWidth + Pad, BodyTop(w) + y, WindowWidth - SidebarWidth - 2f * Pad, HeightOf(_view[index]));
    }

    /// <summary>The swatch with this number, inside the palette row <paramref name="row"/> (the grid starts under the title line).</summary>
    private static Rect SwatchRect(Rect row, int index)
    {
        float width = (row.width - 2f * SwatchSide - (SwatchColumns - 1) * SwatchGap) / SwatchColumns;
        int column = index % SwatchColumns;
        int line = index / SwatchColumns;

        return new Rect(
            row.x + SwatchSide + column * (width + SwatchGap),
            row.y + RowHeight + line * (SwatchHeight + SwatchGap),
            width,
            SwatchHeight);
    }

    /// <summary>The number of the swatch under the point, or -1.</summary>
    private static int SwatchAt(Rect row, PaletteFeature palette, float x, float y)
    {
        int count = palette.Count;
        for (int i = 0; i < count; i++)
        {
            if (Hit(SwatchRect(row, i), x, y))
                return i;
        }

        return -1;
    }

    private static Rect ChipRect(Rect row)
    {
        return new Rect(row.x + row.width - ChipWidth - 12f, row.y + (RowHeight - ChipHeight) * 0.5f, ChipWidth, ChipHeight);
    }

    private static Rect SwitchRect(Rect row)
    {
        return new Rect(row.x + 14f, row.y + (RowHeight - 18f) * 0.5f, 34f, 18f);
    }

    // The three small controls of a stepper row: [-] 100% [+]
    private static Rect PlusRect(Rect row)
    {
        return new Rect(row.x + row.width - 12f - StepButtonWidth, row.y + (RowHeight - ChipHeight) * 0.5f, StepButtonWidth, ChipHeight);
    }

    private static Rect ValueRect(Rect row)
    {
        return new Rect(row.x + row.width - 12f - StepButtonWidth - 4f - StepValueWidth, row.y + (RowHeight - ChipHeight) * 0.5f, StepValueWidth, ChipHeight);
    }

    private static Rect MinusRect(Rect row)
    {
        return new Rect(row.x + row.width - 12f - StepButtonWidth - 4f - StepValueWidth - 4f - StepButtonWidth, row.y + (RowHeight - ChipHeight) * 0.5f, StepButtonWidth, ChipHeight);
    }

    private static bool Hit(Rect r, float x, float y)
    {
        return x >= r.x && x < r.x + r.width && y >= r.y && y < r.y + r.height;
    }

    // ------------------------------------------------------------------ rows and scrolling

    /// <summary>
    /// Lists the rows of the open tab that are shown (a row of a player who has left, or of a role the game does not have, is not),
    /// and works out which of them are on the screen.
    /// </summary>
    private static void RefreshView()
    {
        _view.Clear();

        var all = _tabFeatures[_tab];
        for (int i = 0; i < all.Length; i++)
        {
            bool shown;
            try
            {
                shown = all[i].IsShown;
            }
            catch (Exception e)
            {
                ErrorOnce.Log(all[i].Id + ".IsShown", e);
                shown = false;
            }

            if (shown)
                _view.Add(all[i]);
        }

        Layout();
    }

    /// <summary>Decides which rows are on the screen: from the row the tab is scrolled to, as many as fit whole.</summary>
    private static void Layout()
    {
        int count = _view.Count;

        float total = 0f;
        for (int i = 0; i < count; i++)
            total += HeightOf(_view[i]) + (i > 0 ? RowGap : 0f);

        _overflow = total > _bodyHeight + 0.5f;

        // The last row that can be the first one on the screen: from it to the end everything still fits.
        int maxFirst = 0;
        if (_overflow)
        {
            float used = 0f;
            int i = count;
            while (i > 0)
            {
                float h = HeightOf(_view[i - 1]) + (used > 0f ? RowGap : 0f);
                if (used + h > _bodyHeight + 0.5f)
                    break;

                used += h;
                i--;
            }

            maxFirst = i;
        }

        _maxFirst = maxFirst;

        int first = Math.Min(Math.Max(_scroll[_tab], 0), maxFirst);

        // A row that was just opened (the grid of a player) has to be seen whole: scroll down until it is.
        if (_reveal != null)
        {
            int target = _view.IndexOf(_reveal);
            _reveal = null;

            if (target >= 0)
            {
                if (target < first)
                    first = target;

                while (first < target && EndFor(first) <= target)
                    first++;

                first = Math.Min(first, maxFirst);
            }
        }

        _scroll[_tab] = first;
        _first = first;
        _end = EndFor(first);
    }

    /// <summary>The number after the last row that fits whole in the area when the rows start at <paramref name="first"/>.</summary>
    private static int EndFor(int first)
    {
        float used = 0f;
        int end = first;

        while (end < _view.Count)
        {
            float h = HeightOf(_view[end]) + (end > first ? RowGap : 0f);
            if (used + h > _bodyHeight + 0.5f)
                break;

            used += h;
            end++;
        }

        // A row that is higher than the whole area is shown anyway.
        if (end == first && first < _view.Count)
            end = first + 1;

        return end;
    }

    private static void Scroll(int rows)
    {
        _scroll[_tab] = Math.Min(Math.Max(_scroll[_tab] + rows, 0), _maxFirst);
        Layout();
    }

    private static Rect ScrollbarHit(Rect w)
    {
        return new Rect(w.x + WindowWidth - ScrollbarHitWidth, BodyTop(w), ScrollbarHitWidth, _bodyHeight);
    }

    private static Rect ScrollThumb(Rect w)
    {
        float track = _bodyHeight;
        float rows = Math.Max(1, _view.Count);
        float thumb = Math.Min(track, Math.Max(24f, track * (_end - _first) / rows));
        float t = _maxFirst > 0 ? (float)_first / _maxFirst : 0f;

        return new Rect(w.x + WindowWidth - ScrollbarRight, BodyTop(w) + t * (track - thumb), ScrollbarWidth, thumb);
    }

    /// <summary>The thumb of the scroll bar follows the mouse (the middle of the thumb is under it).</summary>
    private static void DragScrollbar(Rect w)
    {
        var thumb = ScrollThumb(w);
        float range = _bodyHeight - thumb.height;
        if (range <= 0f || _maxFirst <= 0)
            return;

        float t = (_my - BodyTop(w) - thumb.height * 0.5f) / range;
        t = Math.Min(Math.Max(t, 0f), 1f);

        _scroll[_tab] = (int)Math.Round(t * _maxFirst);
        Layout();
    }

    // ------------------------------------------------------------------ input

    /// <summary>Called every frame from <see cref="AmodusBehaviour.Update"/>.</summary>
    public static void Update()
    {
        if (!Visible)
            return;

        Build();
        float s = Scale();
        UpdateSize(s);
        KeepOnScreen(s);

        // Unity's mouse position starts in the bottom left corner, the menu's in the top left one.
        var mouse = Input.mousePosition;
        _mx = mouse.x / s;
        _my = (Screen.height - mouse.y) / s;

        if (IsRebinding)
            PollKeyForBinding();

        RefreshView();
        PreparePlayers();

        // A palette reads the game (which colour is chosen, which are taken) while it is on the screen.
        for (int i = _first; i < _end; i++)
        {
            if (_view[i] is PaletteFeature palette)
                palette.Refresh();
        }

        var window = WindowRect();

        if (_dragging)
        {
            if (Input.GetMouseButton(0))
            {
                _x = _mx - _dragDx;
                _y = _my - _dragDy;
                KeepOnScreen(s);
                window = WindowRect();
            }
            else
            {
                _dragging = false;
            }
        }

        if (_dragBar)
        {
            if (Input.GetMouseButton(0))
                DragScrollbar(window);
            else
                _dragBar = false;
        }

        if (_holdStepper != null)
            RepeatStepper(window);

        // The mouse wheel scrolls the rows while the mouse is over the window.
        if (_overflow && Hit(window, _mx, _my))
        {
            float wheel = WheelDelta();
            if (wheel > 0.05f)
                Scroll(-1);
            else if (wheel < -0.05f)
                Scroll(1);
        }

        bool left = Input.GetMouseButtonDown(0);
        bool right = Input.GetMouseButtonDown(1);
        if (!left && !right)
            return;

        if (!Hit(window, _mx, _my))
            return;

        if (left)
        {
            if (Hit(CloseRect(window), _mx, _my))
            {
                Toggle();
                return;
            }

            // The window can be dragged by its title bar.
            if (Hit(TitleRect(window), _mx, _my))
            {
                _dragging = true;
                _dragDx = _mx - _x;
                _dragDy = _my - _y;
                return;
            }

            for (int i = 0; i < _tabs.Length; i++)
            {
                if (Hit(TabRect(window, i), _mx, _my))
                {
                    _tab = i;
                    _holdStepper = null;
                    _dragBar = false;
                    CancelBinding();
                    RefreshView();
                    return;
                }
            }

            // The scroll bar: a click on it (or on the track) moves it there, and the mouse can drag it.
            if (_overflow && Hit(ScrollbarHit(window), _mx, _my))
            {
                _dragBar = true;
                DragScrollbar(window);
                return;
            }
        }

        ClickRows(window, left, right);

        // A click may have changed the height of a row (a grid was opened or closed): the rows on the screen are worked out again now.
        Layout();
    }

    /// <summary>
    /// How far the mouse wheel was turned this frame (up is positive). If this part of Unity is missing in some version of the game,
    /// the wheel is switched off for good, one line goes to the log, and the scroll bar still works.
    /// </summary>
    private static float WheelDelta()
    {
        if (_wheelBroken)
            return 0f;

        try
        {
            return Input.mouseScrollDelta.y;
        }
        catch (Exception e)
        {
            _wheelBroken = true;
            ErrorOnce.Log("Input.mouseScrollDelta", e);
            return 0f;
        }
    }

    private static void ClickRows(Rect window, bool left, bool right)
    {
        for (int i = _first; i < _end; i++)
        {
            var row = RowRect(window, i);
            if (!Hit(row, _mx, _my))
                continue;

            var feature = _view[i];

            // A stepper row has no hotkey and no switch: only its - and + buttons react.
            if (feature is StepperFeature stepper)
            {
                if (IsRebinding)
                    CancelBinding();
                else if (left)
                    ClickStepper(row, stepper);

                return;
            }

            // A player's row has buttons and a grid of its own (MenuWindow.Players.cs).
            if (feature is PlayerRowFeature player)
            {
                if (IsRebinding)
                    CancelBinding();
                else
                    ClickPlayerRow(row, player, left);

                // Whatever was opened by the click has to be seen whole.
                _reveal = player;
                return;
            }

            // The row of the menu key: a click waits for a new key.
            if (feature is MenuKeyFeature)
            {
                if (left || right)
                {
                    if (_rebindMenuKey)
                        CancelBinding();
                    else
                        StartMenuKeyBinding();
                }

                return;
            }

            ClickPlainRow(row, feature, left, right);
            return;
        }
    }

    /// <summary>A row with a switch or a button, and perhaps a hotkey (or a palette, which also has a hotkey).</summary>
    private static void ClickPlainRow(Rect row, Feature feature, bool left, bool right)
    {
        // A click on a colour of a palette chooses it.
        var palette = feature as PaletteFeature;
        if (palette != null && left && !IsRebinding)
        {
            int swatch = SwatchAt(row, palette, _mx, _my);
            if (swatch >= 0)
            {
                palette.Pick(swatch);
                return;
            }
        }

        bool onKey = feature.HasHotkey && Hit(ChipRect(row), _mx, _my);
        bool inTitleLine = _my < row.y + RowHeight;

        if (feature.HasHotkey && (right || (left && onKey)))
        {
            // Right click on the row, or a click on the key: choose a new hotkey.
            if (_rebindFeature == feature)
                CancelBinding();
            else
                StartBinding(feature);
        }
        else if (IsRebinding)
        {
            CancelBinding();
        }
        else if (left && (inTitleLine || palette == null))
        {
            feature.Use();
        }

        // (A click between the swatches of a palette does nothing.)
    }

    /// <summary>A click on - or + of a stepper row: one step now, and more while the button stays down.</summary>
    private static void ClickStepper(Rect row, StepperFeature stepper)
    {
        int direction = 0;
        if (Hit(MinusRect(row), _mx, _my))
            direction = -1;
        else if (Hit(PlusRect(row), _mx, _my))
            direction = 1;

        if (direction == 0)
            return;

        stepper.Step(direction);

        _holdStepper = stepper;
        _holdDirection = direction;
        _holdNext = Time.unscaledTime + RepeatDelay;
    }

    /// <summary>While the mouse button is held on - or +, the step repeats. Letting go or moving off the button stops it.</summary>
    private static void RepeatStepper(Rect window)
    {
        if (!Input.GetMouseButton(0))
        {
            _holdStepper = null;
            return;
        }

        // The row may have been scrolled out of the screen.
        int index = _view.IndexOf(_holdStepper);
        if (index < _first || index >= _end)
        {
            _holdStepper = null;
            return;
        }

        var row = RowRect(window, index);
        var button = _holdDirection < 0 ? MinusRect(row) : PlusRect(row);
        if (!Hit(button, _mx, _my))
        {
            _holdStepper = null;
            return;
        }

        float now = Time.unscaledTime;
        if (now < _holdNext)
            return;

        _holdStepper.Step(_holdDirection);
        _holdNext = now + RepeatInterval;
    }

    // ------------------------------------------------------------------ drawing

    /// <summary>Called from OnGUI. Draws the window; does nothing while the menu is hidden.</summary>
    public static void Draw()
    {
        if (!Visible || !_built || _height <= 0f)
            return;

        Painter.Begin(Scale());

        try
        {
            DrawWindow();
        }
        finally
        {
            Painter.End();
        }
    }

    private static void DrawWindow()
    {
        var w = WindowRect();

        // background, title bar, a thin accent line under it, sidebar, footer
        Painter.Fill(w, Panel);
        Painter.Fill(TitleRect(w), TitleBar);
        Painter.Fill(new Rect(w.x, w.y + TitleHeight, WindowWidth, 1f), Accent);
        Painter.Fill(new Rect(w.x, w.y + TitleHeight + 1f, SidebarWidth, _height - TitleHeight - 1f - FooterHeight), Sidebar);
        Painter.Fill(new Rect(w.x, w.y + _height - FooterHeight, WindowWidth, FooterHeight), TitleBar);

        Painter.Text(new Rect(w.x + 14f, w.y, 90f, TitleHeight), "AMODUS", Accent, TitleFont, Painter.Align.Left);
        Painter.Text(new Rect(w.x + 102f, w.y + 2f, 120f, TitleHeight), "v" + ModInfo.Version, TextDim, SmallFont, Painter.Align.Left);

        var close = CloseRect(w);
        bool closeHover = Hit(close, _mx, _my);
        if (closeHover)
            Painter.Fill(close, CloseHover);

        Painter.Text(close, "X", closeHover ? White : TextDim, BodyFont, Painter.Align.Center);

        DrawTabs(w);
        DrawRows(w);
        DrawFooter(w);
    }

    private static void DrawTabs(Rect w)
    {
        for (int i = 0; i < _tabs.Length; i++)
        {
            var r = TabRect(w, i);
            bool selected = i == _tab;

            if (selected)
            {
                Painter.Fill(r, Row);
                Painter.Fill(new Rect(r.x, r.y, 3f, r.height), Accent);
            }
            else if (Hit(r, _mx, _my))
            {
                Painter.Fill(r, SidebarHover);
            }

            Painter.Text(new Rect(r.x + 16f, r.y, r.width - 20f, r.height), _tabs[i], selected ? TextBright : TextDim, BodyFont, Painter.Align.Left);
        }
    }

    private static void DrawRows(Rect w)
    {
        int end = Math.Min(_end, _view.Count);
        for (int i = _first; i < end; i++)
            DrawFeatureRow(RowRect(w, i), _view[i]);

        DrawScrollbar(w);
    }

    /// <summary>A thin bar at the right edge, only when there are more rows than fit: the track, and the thumb that shows where the rows are.</summary>
    private static void DrawScrollbar(Rect w)
    {
        if (!_overflow)
            return;

        Painter.Fill(new Rect(w.x + WindowWidth - ScrollbarRight, BodyTop(w), ScrollbarWidth, _bodyHeight), TrackOff);

        var thumb = ScrollThumb(w);
        bool lit = _dragBar || Hit(ScrollbarHit(w), _mx, _my);
        Painter.Fill(thumb, lit ? Accent : KnobOff);
    }

    private static void DrawFeatureRow(Rect row, Feature feature)
    {
        if (feature is PaletteFeature palette)
        {
            DrawPaletteRow(row, palette);
            return;
        }

        if (feature is StepperFeature stepper)
        {
            DrawStepperRow(row, stepper);
            return;
        }

        if (feature is PlayerRowFeature player)
        {
            DrawPlayerRow(row, player);
            return;
        }

        if (feature is MenuKeyFeature)
        {
            DrawMenuKeyRow(row);
            return;
        }

        bool active = feature.IsActive;
        Painter.Fill(row, active && Hit(row, _mx, _my) ? RowHover : Row);

        // A switch row (or a game rule that is on or off) has a switch; a button has a small arrow.
        if (feature.ShowsSwitch)
            DrawSwitch(SwitchRect(row), active && feature.IsOn);
        else
            DrawPlay(SwitchRect(row));

        float textX = row.x + 62f;
        float textWidth = row.width - 62f - (feature.HasHotkey ? ChipWidth + 24f : 12f);
        bool bright = active && (!feature.ShowsSwitch || feature.IsOn);
        Painter.Text(new Rect(textX, row.y + 5f, textWidth, 22f), feature.Title, bright ? TextBright : TextMid, BodyFont, Painter.Align.Left);
        Painter.Text(new Rect(textX, row.y + 27f, textWidth, 18f), feature.Description, TextDim, SmallFont, Painter.Align.Left);

        if (feature.HasHotkey)
        {
            bool listening = _rebindFeature == feature;
            DrawChip(ChipRect(row), listening ? "..." : PrettyKey(feature.Key), listening);
        }
    }

    /// <summary>A palette row: the usual title line (with the chosen colour as its mark), and the grid of swatches under it.</summary>
    private static void DrawPaletteRow(Rect row, PaletteFeature palette)
    {
        var titleLine = new Rect(row.x, row.y, row.width, RowHeight);
        Painter.Fill(row, Row);
        if (Hit(titleLine, _mx, _my))
            Painter.Fill(titleLine, RowHover);

        int count = palette.Count;
        int selected = palette.Selected;
        int hover = SwatchAt(row, palette, _mx, _my);

        // The mark at the left (a switch in other rows) shows the colour that is chosen now.
        Painter.Fill(SwitchRect(row), selected >= 0 && selected < count ? palette.ColorOf(selected) : Accent);

        float textX = row.x + 62f;
        float textWidth = row.width - 62f - ChipWidth - 24f;
        Painter.Text(new Rect(textX, row.y + 5f, textWidth, 22f), palette.Title, TextBright, BodyFont, Painter.Align.Left);
        Painter.Text(new Rect(textX, row.y + 27f, textWidth, 18f), hover >= 0 ? palette.HintFor(hover) : palette.Description, TextDim, SmallFont, Painter.Align.Left);

        bool listening = _rebindFeature == palette;
        DrawChip(ChipRect(row), listening ? "..." : PrettyKey(palette.Key), listening);

        for (int i = 0; i < count; i++)
            DrawSwatch(SwatchRect(row, i), palette, i, i == selected, i == hover);
    }

    private static void DrawSwatch(Rect r, PaletteFeature palette, int index, bool selected, bool hover)
    {
        bool free = palette.IsAvailable(index);
        var color = palette.ColorOf(index);

        // A ring around the swatch: the accent colour for the chosen one, a light one under the mouse.
        if (selected)
            Painter.Fill(Inflate(r, 2f), Accent);
        else if (hover && free)
            Painter.Fill(Inflate(r, 2f), TextMid);

        if (free)
        {
            Painter.Fill(r, color);
            return;
        }

        // Somebody else wears this colour: it is faded into the background and crossed.
        Painter.Fill(r, Fade(color));
        Painter.Text(r, "x", TextDim, BodyFont, Painter.Align.Center);
    }

    private static Rect Inflate(Rect r, float by)
    {
        return new Rect(r.x - by, r.y - by, r.width + 2f * by, r.height + 2f * by);
    }

    /// <summary>The colour, mostly blended into the colour of a row.</summary>
    private static Color Fade(Color c)
    {
        return new Color(c.r * 0.25f + Row.r * 0.75f, c.g * 0.25f + Row.g * 0.75f, c.b * 0.25f + Row.b * 0.75f, 1f);
    }

    /// <summary>A stepper row: the title and the hint at the left, [-] value [+] at the right. A row that cannot be changed now is dimmed.</summary>
    private static void DrawStepperRow(Rect row, StepperFeature stepper)
    {
        bool active = stepper.IsActive;
        Painter.Fill(row, Row);

        float textWidth = row.width - 164f;
        Painter.Text(new Rect(row.x + 16f, row.y + 5f, textWidth, 22f), stepper.Title, active ? TextBright : TextDim, BodyFont, Painter.Align.Left);
        Painter.Text(new Rect(row.x + 16f, row.y + 27f, textWidth, 18f), stepper.Description, TextDim, SmallFont, Painter.Align.Left);

        DrawStepButton(MinusRect(row), "-", active);
        Painter.Text(ValueRect(row), stepper.ValueText, active ? TextBright : TextDim, ChipFont, Painter.Align.Center);
        DrawStepButton(PlusRect(row), "+", active);
    }

    private static void DrawStepButton(Rect r, string text, bool active)
    {
        if (active)
        {
            DrawChip(r, text, false);
            return;
        }

        Painter.Fill(r, TrackOff);
        Painter.Text(r, text, TextDim, ChipFont, Painter.Align.Center);
    }

    private static void DrawMenuKeyRow(Rect row)
    {
        Painter.Fill(row, Hit(row, _mx, _my) ? RowHover : Row);

        Painter.Text(new Rect(row.x + 16f, row.y + 5f, row.width - 120f, 22f), "Menu key", TextBright, BodyFont, Painter.Align.Left);
        Painter.Text(new Rect(row.x + 16f, row.y + 27f, row.width - 120f, 18f), "Shows and hides this menu", TextDim, SmallFont, Painter.Align.Left);

        DrawChip(ChipRect(row), _rebindMenuKey ? "..." : PrettyKey(AmodusPlugin.MenuKey.Value), _rebindMenuKey);
    }

    private static void DrawSwitch(Rect track, bool on)
    {
        Painter.Fill(track, on ? Accent : TrackOff);

        float knob = track.height - 6f;
        float x = on ? track.x + track.width - knob - 3f : track.x + 3f;
        Painter.Fill(new Rect(x, track.y + 3f, knob, knob), on ? White : KnobOff);
    }

    /// <summary>The mark of a button row (a switch row has a switch here): a small accent square with an arrow.</summary>
    private static void DrawPlay(Rect track)
    {
        Painter.Fill(track, Accent);
        Painter.Text(track, ">", White, ChipFont, Painter.Align.Center);
    }

    private static void DrawChip(Rect r, string text, bool active)
    {
        Painter.Fill(r, active ? Accent : (Hit(r, _mx, _my) ? ChipHover : Chip));
        Painter.Text(r, text, active ? White : TextMid, ChipFont, Painter.Align.Center);
    }

    private static void DrawFooter(Rect w)
    {
        string text;
        var color = TextDim;
        string notice = Notice.Current;

        if (_rebindFeature != null)
        {
            text = "Press a key for " + _rebindFeature.Title + "     Esc: cancel     Backspace: no key";
            color = Accent;
        }
        else if (_rebindMenuKey)
        {
            text = "Press the new key for the menu     Esc: cancel";
            color = Accent;
        }
        else if (notice != null)
        {
            text = notice;
            color = Accent;
        }
        else
        {
            text = TabHint();
        }

        Painter.Text(new Rect(w.x + 14f, w.y + _height - FooterHeight, WindowWidth - 28f, FooterHeight), text, color, SmallFont, Painter.Align.Left);
    }

    /// <summary>The footer line of the open tab: the first row that has a hint of its own decides, otherwise the usual one.</summary>
    private static string TabHint()
    {
        var shown = _tabFeatures[_tab];
        for (int i = 0; i < shown.Length; i++)
        {
            string hint = shown[i].TabHint;
            if (hint != null)
                return hint;
        }

        return DefaultHint;
    }

    // ------------------------------------------------------------ rebinding

    private static void StartBinding(Feature feature)
    {
        _rebindFeature = feature;
        _rebindMenuKey = false;
        Notice.Clear();
    }

    private static void StartMenuKeyBinding()
    {
        _rebindFeature = null;
        _rebindMenuKey = true;
        Notice.Clear();
    }

    private static void CancelBinding()
    {
        _rebindFeature = null;
        _rebindMenuKey = false;
    }

    /// <summary>Looks for a key that was pressed this frame while the menu waits for a new key.</summary>
    private static void PollKeyForBinding()
    {
        if (_bindableKeys == null)
            _bindableKeys = ListBindableKeys();

        for (int i = 0; i < _bindableKeys.Length; i++)
        {
            if (Input.GetKeyDown(_bindableKeys[i]))
            {
                OnKeyWhileBinding(_bindableKeys[i]);
                return;
            }
        }
    }

    // Every keyboard key; mouse buttons and gamepad buttons are not offered as hotkeys.
    private static KeyCode[] ListBindableKeys()
    {
        var keys = new List<KeyCode>();

        foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
        {
            string name = key.ToString();
            if (key == KeyCode.None || name.StartsWith("Mouse") || name.StartsWith("Joystick"))
                continue;

            keys.Add(key);
        }

        return keys.ToArray();
    }

    private static void OnKeyWhileBinding(KeyCode key)
    {
        if (key == KeyCode.Escape)
        {
            CancelBinding();
            return;
        }

        var feature = _rebindFeature;

        if (_rebindMenuKey)
        {
            if (key == KeyCode.Backspace)
            {
                Notice.Say("The menu needs a key");
                return;
            }

            var owner = FeatureWithHotkey(key, null);
            if (owner != null)
            {
                Notice.Say(PrettyKey(key) + " is used by " + owner.Title);
                return;
            }

            AmodusPlugin.MenuKey.Value = key;
            FinishBinding("Menu key: " + PrettyKey(key));
            return;
        }

        if (feature == null)
            return;

        if (key == KeyCode.Backspace)
        {
            feature.Hotkey.Value = KeyCode.None;
            FinishBinding(feature.Title + ": no hotkey");
            return;
        }

        // The menu key and the hotkeys of other features are taken; keep waiting for another key.
        if (key == AmodusPlugin.MenuKey.Value)
        {
            Notice.Say(PrettyKey(key) + " opens the menu - pick another key");
            return;
        }

        var other = FeatureWithHotkey(key, feature);
        if (other != null)
        {
            Notice.Say(PrettyKey(key) + " is used by " + other.Title);
            return;
        }

        feature.Hotkey.Value = key;
        FinishBinding(feature.Title + ": " + PrettyKey(key));
    }

    private static Feature FeatureWithHotkey(KeyCode key, Feature except)
    {
        var all = FeatureRegistry.All;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != except && all[i].Key == key)
                return all[i];
        }

        return null;
    }

    private static void FinishBinding(string message)
    {
        CancelBinding();
        Notice.Say(message);

        // The key that was just pressed must not also switch a feature.
        Hotkeys.SuppressFor(2);
    }

    /// <summary>A short, readable name for a key: "F1", "LShift", "5", "Num1"...</summary>
    internal static string PrettyKey(KeyCode key)
    {
        switch (key)
        {
            case KeyCode.None:
                return "none";
            case KeyCode.LeftControl:
                return "LCtrl";
            case KeyCode.RightControl:
                return "RCtrl";
            case KeyCode.LeftShift:
                return "LShift";
            case KeyCode.RightShift:
                return "RShift";
            case KeyCode.LeftAlt:
                return "LAlt";
            case KeyCode.RightAlt:
                return "RAlt";
            default:
                string name = key.ToString();
                if (name.StartsWith("Alpha"))
                    return name.Substring(5);
                if (name.StartsWith("Keypad"))
                    return "Num" + name.Substring(6);
                return name;
        }
    }
}
