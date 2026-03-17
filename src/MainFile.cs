using System.Reflection;
using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Modding;

namespace MainMenuModManager;

[ModInitializer("Initialize")]
public sealed class MainFile
{
    private const string InjectedButtonName = "MainMenuModManagerButton";
    private const string MainMenuButtonHookedMeta = "MainMenuModManagerHooked";
    private const string RestartButtonName = "MainMenuModManagerRestartButton";
    private const string RestartButtonHookedMeta = "MainMenuModManagerRestartHooked";
    private const string ThemeButtonName = "MainMenuModManagerThemeButton";
    private const string ThemeButtonHookedMeta = "MainMenuModManagerThemeHooked";
    private const string ThemeOverlayName = "MainMenuModManagerThemeOverlay";
    private const string OriginalModulateMeta = "MainMenuModManagerOriginalModulate";
    private const string SelfRowLockedMeta = "MainMenuModManagerSelfRowLocked";
    private const string ThemeConfigPath = "user://MainMenuModManager/theme.json";
    private const string SelfModDisplayName = "Main Menu Mod Manager";
    private const string SelfModPckName = "MainMenuModManager";
    internal const string MainMenuTypeName = "MegaCrit.Sts2.Core.Nodes.Screens.MainMenu.NMainMenu";
    private const string ModdingScreenTypeName = "MegaCrit.Sts2.Core.Nodes.Screens.ModdingScreen.NModdingScreen";
    private static SceneTree? _sceneTree;
    private static ulong _lastScanMsec;
    private static bool _hooksInstalled;
    private static ModManagerSkin? _selectedSkin;

    private enum ModManagerSkin
    {
        Vanilla,
        Regent,
        Defect,
        Ironclad
    }

    private readonly record struct ThemePalette(
        Color Overlay,
        Color Panel,
        Color Button,
        Color Text,
        Color Accent,
        Color Highlight);

    private sealed class ThemeConfig
    {
        public string Skin { get; set; } = ModManagerSkin.Vanilla.ToString();
    }

    public static void Initialize()
    {
        try
        {
            if (Engine.GetMainLoop() is not SceneTree tree || tree.Root is null)
            {
                LogError("Could not access SceneTree.Root during initialization.");
                return;
            }

            if (_hooksInstalled)
            {
                return;
            }

            _sceneTree = tree;
            _sceneTree.NodeAdded += OnNodeAdded;
            _sceneTree.ProcessFrame += OnProcessFrame;
            _hooksInstalled = true;

            ScanForMainMenu();
            Log("Installed scene-tree hooks.");
        }
        catch (Exception ex)
        {
            LogError($"Initialization failed: {ex}");
        }
    }

    private static void InjectButton(Node mainMenu)
    {
        if (mainMenu.FindChild(InjectedButtonName, recursive: true, owned: false) is Node existingButton)
        {
            ApplyButtonLabel(existingButton);
            HookButtonPress(existingButton, mainMenu);
            return;
        }

        if (mainMenu.GetNodeOrNull<Node>("%MainMenuTextButtons") is not Node buttonContainer)
        {
            return;
        }

        var settingsButton = TryGetFieldValue(mainMenu, "_settingsButton") as Node;
        if (settingsButton is null)
        {
            return;
        }

        if (settingsButton.Duplicate(14) is not Node duplicate)
        {
            return;
        }

        duplicate.Name = InjectedButtonName;
        buttonContainer.AddChild(duplicate);

        var settingsIndex = settingsButton.GetIndex();
        var targetIndex = Math.Min(settingsIndex + 1, buttonContainer.GetChildCount() - 1);
        buttonContainer.MoveChild(duplicate, targetIndex);

        ApplyButtonLabel(duplicate);
        ApplyButtonLabelNextFrame(duplicate);
        HookButtonPress(duplicate, mainMenu);
        Log("Injected main-menu Mod Manager button.");
    }

    private static void InjectRestartButton(Node moddingScreenNode)
    {
        if (moddingScreenNode is not Control moddingScreen)
        {
            return;
        }

        if (moddingScreen.GetNodeOrNull<Control>("%PendingChangesLabel") is not Control pendingChangesWarning)
        {
            return;
        }

        if (moddingScreen.FindChild(RestartButtonName, recursive: true, owned: false) is Control existingButton)
        {
            ApplyRestartButtonLabel(existingButton);
            PositionRestartButton(existingButton, pendingChangesWarning);
            RefreshRestartButton(existingButton, pendingChangesWarning);
            HookRestartButton(existingButton);
            return;
        }

        if (moddingScreen.GetNodeOrNull<Control>("%GetModsButton") is not Control templateButton)
        {
            return;
        }

        if (templateButton.Duplicate(14) is not Control duplicate)
        {
            return;
        }

        duplicate.Name = RestartButtonName;
        moddingScreen.AddChild(duplicate);
        duplicate.Owner = moddingScreen.Owner;

        ApplyRestartButtonLabel(duplicate);
        PositionRestartButton(duplicate, pendingChangesWarning);
        ApplyControlVisibility(duplicate, pendingChangesWarning.Visible);
        RefreshRestartButtonNextFrame(duplicate, pendingChangesWarning);
        HookRestartButton(duplicate);
        Log("Injected Save & Restart button into modding screen.");
    }

    private static void InjectThemeButton(Node moddingScreenNode)
    {
        if (moddingScreenNode is not Control moddingScreen)
        {
            return;
        }

        if (moddingScreen.GetNodeOrNull<Control>("%MakeModsButton") is not Control templateButton)
        {
            return;
        }

        if (moddingScreen.FindChild(ThemeButtonName, recursive: true, owned: false) is Control existingButton)
        {
            ApplyThemeButtonLabel(existingButton);
            PositionThemeButton(existingButton, moddingScreen);
            HookThemeButton(existingButton, moddingScreen);
            return;
        }

        if (templateButton.Duplicate(14) is not Control duplicate)
        {
            return;
        }

        duplicate.Name = ThemeButtonName;
        moddingScreen.AddChild(duplicate);
        duplicate.Owner = moddingScreen.Owner;

        ApplyThemeButtonLabel(duplicate);
        PositionThemeButton(duplicate, moddingScreen);
        RefreshThemeButtonNextFrame(duplicate, moddingScreen);
        HookThemeButton(duplicate, moddingScreen);
        Log("Injected theme cycle button into modding screen.");
    }

    internal static void TryInjectMainMenu(Node mainMenu)
    {
        try
        {
            InjectButton(mainMenu);
        }
        catch (Exception ex)
        {
            LogError($"Main menu injection failed: {ex}");
        }
    }

    internal static void TryInjectModdingScreen(Node moddingScreen)
    {
        try
        {
            InjectRestartButton(moddingScreen);
            InjectThemeButton(moddingScreen);
            ApplySelectedTheme(moddingScreen);
            ProtectSelfModRow(moddingScreen);
        }
        catch (Exception ex)
        {
            LogError($"Modding screen injection failed: {ex}");
        }
    }

    private static void OnNodeAdded(Node node)
    {
        var typeName = node.GetType().FullName;
        if (typeName == MainMenuTypeName)
        {
            TryInjectMainMenu(node);
        }
        else if (typeName == ModdingScreenTypeName)
        {
            TryInjectModdingScreen(node);
        }
    }

    private static void OnProcessFrame()
    {
        var now = Time.GetTicksMsec();
        if (now - _lastScanMsec < 500)
        {
            return;
        }

        _lastScanMsec = now;
        ScanForMainMenu();
    }

    private static void ScanForMainMenu()
    {
        if (_sceneTree?.Root is null)
        {
            return;
        }

        ScanNode(_sceneTree.Root);
    }

    private static void ScanNode(Node node)
    {
        var typeName = node.GetType().FullName;
        if (typeName == MainMenuTypeName)
        {
            TryInjectMainMenu(node);
        }
        else if (typeName == ModdingScreenTypeName)
        {
            TryInjectModdingScreen(node);
        }

        foreach (var child in node.GetChildren())
        {
            if (child is Node childNode)
            {
                ScanNode(childNode);
            }
        }
    }

    private static void ApplyButtonLabel(Node button)
    {
        var desiredText = IsChineseLocale() ? "Mod管理" : "Mod Manager";
        TrySetFieldValue(button, "_locString", null);
        TrySetText(button, desiredText);
        var labelObject = TryGetFieldValue(button, "label");
        var labelUpdated = TrySetText(labelObject, desiredText);
        if (!labelUpdated)
        {
            var fallbackLabel = FindFirstLabel(button);
            if (fallbackLabel is not null)
            {
                fallbackLabel.Text = desiredText;
                labelUpdated = true;
            }
        }

        if (labelUpdated)
        {
            button.SetMeta("MainMenuModManagerText", desiredText);
        }

        TryInvoke(button, "UpdatePivotOffset");
    }

    private static void HookButtonPress(Node button, Node mainMenu)
    {
        HookReleasedAction(button, MainMenuButtonHookedMeta, () => OpenModdingScreen(mainMenu));
    }

    private static void HookRestartButton(Node button)
    {
        HookReleasedAction(button, RestartButtonHookedMeta, SaveAndRestartGame);
    }

    private static void HookThemeButton(Node button, Control moddingScreen)
    {
        HookReleasedAction(button, ThemeButtonHookedMeta, () => CycleTheme(moddingScreen));
    }

    private static void HookReleasedAction(Node button, string metaName, Action action)
    {
        if (button.HasMeta(metaName))
        {
            return;
        }

        if (button.GetSignalList().Any(signal => signal.ContainsKey("name") && signal["name"].ToString() == "Released"))
        {
            button.Connect("Released", Callable.From<GodotObject>(_ => action()));
            button.SetMeta(metaName, true);
            return;
        }

        var clickableButton = button as BaseButton ?? FindFirstBaseButton(button);
        if (clickableButton is not null)
        {
            clickableButton.Pressed += action;
            button.SetMeta(metaName, true);
        }
    }

    private static void ApplyButtonLabelNextFrame(Node button)
    {
        var sceneTree = _sceneTree;
        if (sceneTree is null)
        {
            return;
        }

        void OnNextFrame()
        {
            sceneTree.ProcessFrame -= OnNextFrame;
            if (GodotObject.IsInstanceValid(button))
            {
                ApplyButtonLabel(button);
            }
        }

        sceneTree.ProcessFrame += OnNextFrame;
    }

    private static void OpenModdingScreen(Node mainMenu)
    {
        try
        {
            var submenuStack =
                TryGetProperty(mainMenu, "SubmenuStack") ??
                TryInvoke(mainMenu, "get_SubmenuStack");

            if (submenuStack is null)
            {
                LogError("Could not resolve submenu stack.");
                return;
            }

            var moddingScreenType = FindType(ModdingScreenTypeName);
            if (moddingScreenType is null)
            {
                LogError("Could not resolve NModdingScreen.");
                return;
            }

            var pushMethod = submenuStack.GetType()
                .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(method =>
                    method.Name == "PushSubmenuType" &&
                    method.GetParameters().Length == 1 &&
                    method.GetParameters()[0].ParameterType == typeof(Type));

            if (pushMethod is null)
            {
                LogError("Could not find PushSubmenuType(Type) on submenu stack.");
                return;
            }

            pushMethod.Invoke(submenuStack, new object[] { moddingScreenType });
            Log("Opened built-in modding screen.");
        }
        catch (Exception ex)
        {
            LogError($"Opening modding screen failed: {ex}");
        }
    }

    private static void SaveAndRestartGame()
    {
        try
        {
            OS.SetRestartOnExit(true);
            if (NGame.Instance is not null)
            {
                Log("Saving changes and restarting game.");
                NGame.Instance.Quit();
                return;
            }

            LogError("Could not find NGame.Instance. Falling back to scene-tree quit.");
            _sceneTree?.Quit();
        }
        catch (Exception ex)
        {
            LogError($"Save and restart failed: {ex}");
        }
    }

    private static void CycleTheme(Control moddingScreen)
    {
        var nextSkin = GetNextSkin(GetSelectedSkin());
        SaveSelectedSkin(nextSkin);
        ApplySelectedTheme(moddingScreen);
        Log($"Switched mod manager skin to {nextSkin}.");
    }

    private static object? TryInvoke(object target, string methodName, params object[] args)
    {
        var method = target.GetType()
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .FirstOrDefault(candidate =>
                candidate.Name == methodName &&
                candidate.GetParameters().Length == args.Length);

        if (method is null)
        {
            return null;
        }

        try
        {
            return method.Invoke(target, args);
        }
        catch
        {
            return null;
        }
    }

    private static object? TryGetProperty(object target, string propertyName)
    {
        return target.GetType()
            .GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?
            .GetValue(target);
    }

    private static object? TryGetFieldValue(object target, string fieldName)
    {
        return target.GetType()
            .GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?
            .GetValue(target);
    }

    private static bool TrySetFieldValue(object target, string fieldName, object? value)
    {
        var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (field is null)
        {
            return false;
        }

        field.SetValue(target, value);
        return true;
    }

    private static Type? FindType(string fullName)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var type = assembly.GetType(fullName, throwOnError: false);
            if (type is not null)
            {
                return type;
            }
        }

        return null;
    }

    private static Label? FindFirstLabel(Node root)
    {
        foreach (var child in root.GetChildren())
        {
            if (child is Label label)
            {
                return label;
            }

            if (child is Node childNode)
            {
                var nested = FindFirstLabel(childNode);
                if (nested is not null)
                {
                    return nested;
                }
            }
        }

        return null;
    }

    private static BaseButton? FindFirstBaseButton(Node root)
    {
        foreach (var child in root.GetChildren())
        {
            if (child is BaseButton baseButton)
            {
                return baseButton;
            }

            if (child is Node childNode)
            {
                var nested = FindFirstBaseButton(childNode);
                if (nested is not null)
                {
                    return nested;
                }
            }
        }

        return null;
    }

    private static IEnumerable<BaseButton> FindBaseButtons(Node root)
    {
        foreach (var child in root.GetChildren())
        {
            if (child is BaseButton baseButton)
            {
                yield return baseButton;
            }

            if (child is Node childNode)
            {
                foreach (var nestedButton in FindBaseButtons(childNode))
                {
                    yield return nestedButton;
                }
            }
        }
    }

    private static void ApplyRestartButtonLabel(Node button)
    {
        var desiredText = IsChineseLocale() ? "保存并重启" : "Save & Restart";
        if (!TryApplyButtonPathText(button, "Visuals/Label", desiredText))
        {
            TryApplyButtonPathText(button, "Label", desiredText);
        }

        TryInvoke(button, "UpdatePivotOffset");
    }

    private static bool TryApplyButtonPathText(Node button, string path, string text)
    {
        var labelNode = button.GetNodeOrNull<Node>(path);
        return TrySetText(labelNode, text);
    }

    private static void PositionRestartButton(Control button, Control pendingChangesWarning)
    {
        var width = button.Size.X > 0f ? button.Size.X : 240f;
        var height = button.Size.Y > 0f ? button.Size.Y : 64f;
        var bottomOffset = pendingChangesWarning.Visible ? 110f : 80f;

        button.AnchorLeft = 0.5f;
        button.AnchorRight = 0.5f;
        button.AnchorTop = 1f;
        button.AnchorBottom = 1f;
        button.OffsetLeft = -width / 2f;
        button.OffsetRight = width / 2f;
        button.OffsetBottom = -bottomOffset;
        button.OffsetTop = button.OffsetBottom - height;
        button.ZIndex = 20;
    }

    private static void RefreshRestartButton(Control button, Control pendingChangesWarning)
    {
        var hasPendingChanges = pendingChangesWarning.Visible;
        PositionRestartButton(button, pendingChangesWarning);
        ApplyControlVisibility(button, hasPendingChanges);
    }

    private static void RefreshRestartButtonNextFrame(Control button, Control pendingChangesWarning)
    {
        var sceneTree = _sceneTree;
        if (sceneTree is null)
        {
            return;
        }

        void OnNextFrame()
        {
            sceneTree.ProcessFrame -= OnNextFrame;
            if (GodotObject.IsInstanceValid(button) && GodotObject.IsInstanceValid(pendingChangesWarning))
            {
                ApplyRestartButtonLabel(button);
                RefreshRestartButton(button, pendingChangesWarning);
            }
        }

        sceneTree.ProcessFrame += OnNextFrame;
    }

    private static void ApplyThemeButtonLabel(Node button)
    {
        var skin = GetSelectedSkin();
        var desiredText = IsChineseLocale()
            ? $"皮肤：{GetSkinDisplayNameZh(skin)}"
            : $"Skin: {GetSkinDisplayNameEn(skin)}";

        if (!TryApplyButtonPathText(button, "Visuals/Label", desiredText))
        {
            TryApplyButtonPathText(button, "Label", desiredText);
        }

        TryInvoke(button, "UpdatePivotOffset");
    }

    private static void PositionThemeButton(Control button, Control moddingScreen)
    {
        var infoPanel = moddingScreen.GetNodeOrNull<Control>("%ModInfoContainer");
        var width = 240f;
        var height = button.Size.Y > 0f ? button.Size.Y : 64f;

        if (infoPanel is not null)
        {
            var screenRect = moddingScreen.GetGlobalRect();
            var infoRect = infoPanel.GetGlobalRect();

            button.AnchorLeft = 0f;
            button.AnchorRight = 0f;
            button.AnchorTop = 0f;
            button.AnchorBottom = 0f;
            button.OffsetLeft = infoRect.Position.X - screenRect.Position.X + infoRect.Size.X - width - 18f;
            button.OffsetTop = infoRect.Position.Y - screenRect.Position.Y + 10f;
            button.OffsetRight = button.OffsetLeft + width;
            button.OffsetBottom = button.OffsetTop + height;
        }
        else
        {
            button.Position = new Vector2(980f, 164f);
            button.Size = new Vector2(width, height);
        }

        button.ZIndex = 20;
    }

    private static void RefreshThemeButtonNextFrame(Control button, Control moddingScreen)
    {
        var sceneTree = _sceneTree;
        if (sceneTree is null)
        {
            return;
        }

        void OnNextFrame()
        {
            sceneTree.ProcessFrame -= OnNextFrame;
            if (GodotObject.IsInstanceValid(button) && GodotObject.IsInstanceValid(moddingScreen))
            {
                ApplyThemeButtonLabel(button);
                PositionThemeButton(button, moddingScreen);
            }
        }

        sceneTree.ProcessFrame += OnNextFrame;
    }

    private static void ApplyControlVisibility(Control control, bool isVisible)
    {
        control.Visible = isVisible;
        control.MouseFilter = isVisible ? Control.MouseFilterEnum.Stop : Control.MouseFilterEnum.Ignore;
    }

    private static void ApplySelectedTheme(Node moddingScreenNode)
    {
        if (moddingScreenNode is not Control moddingScreen)
        {
            return;
        }

        RestoreOriginalModulates(moddingScreen);
        HideThemeOverlay(moddingScreen);

        if (moddingScreen.FindChild(ThemeButtonName, recursive: true, owned: false) is Node themeButton)
        {
            ApplyThemeButtonLabel(themeButton);
        }

        var skin = GetSelectedSkin();
        if (skin == ModManagerSkin.Vanilla)
        {
            return;
        }

        var palette = GetThemePalette(skin);
        var overlay = EnsureThemeOverlay(moddingScreen);
        overlay.Color = palette.Overlay;
        overlay.Visible = true;

        TintNode(moddingScreen.GetNodeOrNull<CanvasItem>("%InstalledModsTitle"), palette.Text);
        TintNode(moddingScreen.GetNodeOrNull<CanvasItem>("%PendingChangesLabel"), palette.Accent);
        TintNode(moddingScreen.GetNodeOrNull<CanvasItem>("%ModsScrollContainer"), palette.Panel);
        TintNode(moddingScreen.GetNodeOrNull<CanvasItem>("%ModInfoContainer"), palette.Panel);
        TintNode(moddingScreen.GetNodeOrNull<CanvasItem>("%GetModsButton"), palette.Button);
        TintNode(moddingScreen.GetNodeOrNull<CanvasItem>("%MakeModsButton"), palette.Button);

        if (moddingScreen.FindChild(RestartButtonName, recursive: true, owned: false) is CanvasItem restartButton)
        {
            TintNode(restartButton, palette.Button);
        }

        if (moddingScreen.FindChild(ThemeButtonName, recursive: true, owned: false) is CanvasItem themeButtonCanvas)
        {
            TintNode(themeButtonCanvas, palette.Button);
        }

        if (moddingScreen.GetNodeOrNull<CanvasItem>("BackButton") is CanvasItem backButton)
        {
            TintNode(backButton, palette.Button);
        }

        ApplyThemeToRowContent(moddingScreen, palette);
        ApplyThemeToInfoPanel(moddingScreen, palette);
    }

    private static void ApplyThemeToInfoPanel(Control moddingScreen, ThemePalette palette)
    {
        if (moddingScreen.GetNodeOrNull<Node>("%ModInfoContainer") is not Node modInfo)
        {
            return;
        }

        TintNode(modInfo.GetNodeOrNull<CanvasItem>("ModTitle"), palette.Text);
        TintNode(modInfo.GetNodeOrNull<CanvasItem>("ModDescription"), palette.Text);
        TintNode(modInfo.GetNodeOrNull<CanvasItem>("ModImage"), Colors.White);
    }

    private static void ApplyThemeToRowContent(Control moddingScreen, ThemePalette palette)
    {
        if (moddingScreen.GetNodeOrNull<Node>("%ModsScrollContainer/Mask/Content") is not Node rowContent)
        {
            return;
        }

        foreach (var child in rowContent.GetChildren())
        {
            if (child is not Node rowNode)
            {
                continue;
            }

            TintNode(rowNode.GetNodeOrNull<CanvasItem>("Title"), palette.Text);
            TintNode(rowNode.GetNodeOrNull<CanvasItem>("PlatformIcon"), palette.Accent);
            TintNode(rowNode.GetNodeOrNull<CanvasItem>("Tickbox"), palette.Accent);
            TintNode(rowNode.GetNodeOrNull<CanvasItem>("SelectionHighlight"), palette.Highlight);
        }
    }

    private static void ProtectSelfModRow(Node moddingScreenNode)
    {
        if (moddingScreenNode.GetNodeOrNull<Node>("%ModsScrollContainer/Mask/Content") is not Node rowContent)
        {
            return;
        }

        foreach (var child in rowContent.GetChildren())
        {
            if (child is not Node rowNode || rowNode.HasMeta(SelfRowLockedMeta) || !IsSelfModRow(rowNode))
            {
                continue;
            }

            if (rowNode.GetNodeOrNull<Control>("Tickbox") is Control tickbox)
            {
                tickbox.MouseFilter = Control.MouseFilterEnum.Ignore;

                if (tickbox is BaseButton tickboxButton)
                {
                    tickboxButton.Disabled = true;
                }

                foreach (var nestedButton in FindBaseButtons(tickbox))
                {
                    nestedButton.Disabled = true;
                    nestedButton.MouseFilter = Control.MouseFilterEnum.Ignore;
                }
            }

            if (rowNode.GetNodeOrNull<Label>("Title") is Label titleLabel)
            {
                var suffix = IsChineseLocale() ? " [固定]" : " [Locked]";
                if (!titleLabel.Text.EndsWith(suffix, StringComparison.Ordinal))
                {
                    titleLabel.Text += suffix;
                }
            }

            rowNode.SetMeta(SelfRowLockedMeta, true);
            Log("Locked self mod row to prevent accidental disable.");
        }
    }

    private static void TintNode(CanvasItem? item, Color color)
    {
        if (item is null)
        {
            return;
        }

        if (!item.HasMeta(OriginalModulateMeta))
        {
            item.SetMeta(OriginalModulateMeta, item.Modulate);
        }

        item.Modulate = color;
    }

    private static void RestoreOriginalModulates(Node node)
    {
        if (node is CanvasItem item && item.HasMeta(OriginalModulateMeta))
        {
            item.Modulate = item.GetMeta(OriginalModulateMeta).AsColor();
        }

        foreach (var child in node.GetChildren())
        {
            if (child is Node childNode)
            {
                RestoreOriginalModulates(childNode);
            }
        }
    }

    private static ColorRect EnsureThemeOverlay(Control moddingScreen)
    {
        if (moddingScreen.FindChild(ThemeOverlayName, recursive: false, owned: false) is ColorRect existingOverlay)
        {
            return existingOverlay;
        }

        var overlay = new ColorRect
        {
            Name = ThemeOverlayName,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorLeft = 0f,
            AnchorTop = 0f,
            AnchorRight = 1f,
            AnchorBottom = 1f,
            OffsetLeft = 0f,
            OffsetTop = 0f,
            OffsetRight = 0f,
            OffsetBottom = 0f,
            Color = Colors.Transparent,
            ZIndex = -10,
            Visible = false
        };

        moddingScreen.AddChild(overlay);
        moddingScreen.MoveChild(overlay, 0);
        overlay.Owner = moddingScreen.Owner;
        return overlay;
    }

    private static void HideThemeOverlay(Control moddingScreen)
    {
        if (moddingScreen.FindChild(ThemeOverlayName, recursive: false, owned: false) is ColorRect overlay)
        {
            overlay.Visible = false;
        }
    }

    private static ThemePalette GetThemePalette(ModManagerSkin skin)
    {
        return skin switch
        {
            ModManagerSkin.Regent => new ThemePalette(
                Overlay: new Color(0.16f, 0.11f, 0.26f, 0.20f),
                Panel: new Color(0.92f, 0.84f, 0.70f, 1f),
                Button: new Color(0.96f, 0.86f, 0.66f, 1f),
                Text: new Color(0.98f, 0.94f, 0.82f, 1f),
                Accent: new Color(0.95f, 0.79f, 0.42f, 1f),
                Highlight: new Color(0.66f, 0.56f, 0.84f, 0.70f)),
            ModManagerSkin.Defect => new ThemePalette(
                Overlay: new Color(0.08f, 0.16f, 0.25f, 0.18f),
                Panel: new Color(0.78f, 0.86f, 0.92f, 1f),
                Button: new Color(0.74f, 0.86f, 0.93f, 1f),
                Text: new Color(0.86f, 0.95f, 1f, 1f),
                Accent: new Color(0.43f, 0.86f, 0.94f, 1f),
                Highlight: new Color(0.36f, 0.70f, 0.82f, 0.65f)),
            ModManagerSkin.Ironclad => new ThemePalette(
                Overlay: new Color(0.26f, 0.10f, 0.06f, 0.18f),
                Panel: new Color(0.92f, 0.80f, 0.67f, 1f),
                Button: new Color(0.95f, 0.72f, 0.48f, 1f),
                Text: new Color(0.98f, 0.90f, 0.78f, 1f),
                Accent: new Color(0.94f, 0.52f, 0.28f, 1f),
                Highlight: new Color(0.82f, 0.36f, 0.24f, 0.70f)),
            _ => new ThemePalette(Colors.Transparent, Colors.White, Colors.White, Colors.White, Colors.White, Colors.White)
        };
    }

    private static ModManagerSkin GetSelectedSkin()
    {
        if (_selectedSkin.HasValue)
        {
            return _selectedSkin.Value;
        }

        try
        {
            var absolutePath = ProjectSettings.GlobalizePath(ThemeConfigPath);
            if (File.Exists(absolutePath))
            {
                var config = JsonSerializer.Deserialize<ThemeConfig>(File.ReadAllText(absolutePath));
                if (TryParseSkin(config?.Skin, out var parsedSkin))
                {
                    _selectedSkin = parsedSkin;
                    return parsedSkin;
                }
            }
        }
        catch (Exception ex)
        {
            LogError($"Failed to load selected skin: {ex.Message}");
        }

        _selectedSkin = ModManagerSkin.Vanilla;
        return _selectedSkin.Value;
    }

    private static void SaveSelectedSkin(ModManagerSkin skin)
    {
        _selectedSkin = skin;

        try
        {
            var absolutePath = ProjectSettings.GlobalizePath(ThemeConfigPath);
            var directory = Path.GetDirectoryName(absolutePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var payload = JsonSerializer.Serialize(new ThemeConfig { Skin = skin.ToString() });
            File.WriteAllText(absolutePath, payload);
        }
        catch (Exception ex)
        {
            LogError($"Failed to save selected skin: {ex.Message}");
        }
    }

    private static ModManagerSkin GetNextSkin(ModManagerSkin skin)
    {
        return skin switch
        {
            ModManagerSkin.Vanilla => ModManagerSkin.Regent,
            ModManagerSkin.Regent => ModManagerSkin.Defect,
            ModManagerSkin.Defect => ModManagerSkin.Ironclad,
            _ => ModManagerSkin.Vanilla
        };
    }

    private static bool TryParseSkin(string? rawSkin, out ModManagerSkin skin)
    {
        if (Enum.TryParse(rawSkin, ignoreCase: true, out skin))
        {
            return true;
        }

        skin = ModManagerSkin.Vanilla;
        return false;
    }

    private static string GetSkinDisplayNameZh(ModManagerSkin skin)
    {
        return skin switch
        {
            ModManagerSkin.Regent => "摄政",
            ModManagerSkin.Defect => "秘械",
            ModManagerSkin.Ironclad => "锻炉",
            _ => "原版"
        };
    }

    private static string GetSkinDisplayNameEn(ModManagerSkin skin)
    {
        return skin switch
        {
            ModManagerSkin.Regent => "Regent",
            ModManagerSkin.Defect => "Arcane",
            ModManagerSkin.Ironclad => "Forge",
            _ => "Vanilla"
        };
    }

    private static bool IsChineseLocale()
    {
        return TranslationServer.GetLocale().StartsWith("zh", StringComparison.OrdinalIgnoreCase);
    }

    private static bool TrySetText(object? target, string text)
    {
        if (target is null)
        {
            return false;
        }

        try
        {
            var textProperty = target.GetType().GetProperty("Text", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (textProperty is not null && textProperty.CanWrite)
            {
                textProperty.SetValue(target, text);
                return true;
            }

            var autoSizeMethod = target.GetType().GetMethod("SetTextAutoSize", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(string) }, null);
            if (autoSizeMethod is not null)
            {
                autoSizeMethod.Invoke(target, new object[] { text });
                return true;
            }
        }
        catch
        {
        }

        return false;
    }

    private static bool IsSelfModRow(Node rowNode)
    {
        if (rowNode.GetNodeOrNull<Label>("Title") is Label titleLabel)
        {
            var title = titleLabel.Text.Trim();
            if (title.Equals(SelfModDisplayName, StringComparison.OrdinalIgnoreCase) ||
                title.StartsWith(SelfModDisplayName + " ", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return rowNode.Name.ToString().Contains(SelfModPckName, StringComparison.OrdinalIgnoreCase);
    }

    private static void Log(string message)
    {
        GD.Print($"[MainMenuModManager] {message}");
    }

    private static void LogError(string message)
    {
        GD.PrintErr($"[MainMenuModManager] {message}");
    }
}
