using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using MsBox.Avalonia;
using RedwestTXD;
using RedwestTXD.Pixels;
using ShadowColorizer.Classes;
using ColorPicker = ShadowColorizer.UserControls.ColorPicker;

namespace ShadowColorizer.Windows;

public partial class ShadowColorAdjuster : Window
{
    private ColorPicker mainColorPicker => GetColorPicker("MainColorPicker");
    private ColorPicker accentColorPicker => GetColorPicker("AccentColorPicker");
    private ColorPicker jumpAuraColorPicker => GetColorPicker("JumpAuraColorPicker");
    private ColorPicker trailAuraColorPicker => GetColorPicker("TrailAuraColorPicker");

    private const string DefaultModName = "Colorized Shadow";
    private const string RepoUrl = "https://github.com/ShadowTheHedgehogHacking/ShadowColorizer";

    private readonly CheckBox syncAuraCheckBox = new() { Content = "Sync Jump/Trail Aura", MinHeight = 0 };
    
    private ColorPicker GetColorPicker(string pickerName)
    {
        var colorPicker = this.FindControl<ColorPicker>(pickerName);
        if (colorPicker == null)
        {
            throw new NotImplementedException();
        }

        return colorPicker;
    }

    private bool _previewAssetsLoaded;
    private int _previewWidth, _previewHeight, _previewLen;
    private Vector _previewDpi;
    private byte[]? _previewBase;
    private byte[]? _previewMainMask;
    private byte[]? _previewAccentMask;

    private bool _auraPreviewAssetsLoaded;
    private int _auraPreviewWidth, _auraPreviewHeight, _auraPreviewLen;
    private Vector _auraPreviewDpi;
    private byte[]? _auraPreviewBase;
    private byte[]? _auraPreviewMask;

    private bool _autoSwitchPreview;

    public ShadowColorAdjuster()
    {
        InitializeComponent();
        SetupDefaults();
    }
    
    private void SetupDefaults()
    {
        mainColorPicker.PickerLabel.Text = "Main Color";
        mainColorPicker.SetRGBColor(Color.FromRgb(49,28,16)); //0x311C10
        mainColorPicker.ColorChanged += (sender, args) => { GeneratePreview(); AutoShowPreview(false); };
        accentColorPicker.PickerLabel.Text = "Accent Color";
        accentColorPicker.SetRGBColor(Color.FromRgb(222,0,0)); //0xDE0000
        accentColorPicker.ColorChanged += (sender, args) => { GeneratePreview(); AutoShowPreview(false); };
        jumpAuraColorPicker.PickerLabel.Text = "Jump Aura";
        jumpAuraColorPicker.SetRGBColor(Color.FromRgb(255,128,0)); //0xFF8000
        trailAuraColorPicker.PickerLabel.Text = "Trail Aura";
        trailAuraColorPicker.SetRGBColor(Color.FromRgb(127,64,0)); //0x7F4000
        SetupAuraSync();
        jumpAuraColorPicker.ColorChanged += (sender, args) => { GenerateAuraPreview(); AutoShowPreview(true); };
        trailAuraColorPicker.ColorChanged += (sender, args) => { GenerateAuraPreview(); AutoShowPreview(true); };
        BodyPreviewButton.Click += (sender, args) => { ShowPreview(false); };
        AuraPreviewButton.Click += (sender, args) => { ShowPreview(true); };
        GeneratePreview();
        GenerateAuraPreview();
        _autoSwitchPreview = true;
        OpenMenuItem.Click += OpenButtonOnClick;
        SaveMenuItem.Click += SaveButtonOnClick;
        ClearConfigMenuItem.Click += ClearConfigOnClick;
        AboutMenuItem.Click += async (sender, args) => { await Launcher.LaunchUriAsync(new Uri(RepoUrl)); };
        ExportDolphinButton.Click += OnExportDolphinButtonPressed;
        ExportRecompButton.Click += OnExportRecompButtonPressed;
        ExportDolphinMenuItem.Click += OnExportDolphinButtonPressed;
        ExportRecompMenuItem.Click += OnExportRecompButtonPressed;
        OverwriteLastVariantCheckBox.IsChecked = Configuration.Instance.OverwriteLastVariant;
        OverwriteLastVariantCheckBox.IsCheckedChanged += (sender, args) =>
        {
            Configuration.Instance.OverwriteLastVariant = OverwriteLastVariantCheckBox.IsChecked == true;
            Configuration.Instance.Save();
        };
    }
    
    private void SetupAuraSync()
    {
        trailAuraColorPicker.HeaderContent.Content = syncAuraCheckBox;

        syncAuraCheckBox.IsCheckedChanged += (sender, args) =>
        {
            trailAuraColorPicker.SetInputsEnabled(syncAuraCheckBox.IsChecked != true);
            SyncTrailAura();
        };
        jumpAuraColorPicker.ColorChanged += (sender, args) => { SyncTrailAura(); };
    }

    // Trails get multiplied by 2
    private void SyncTrailAura()
    {
        if (syncAuraCheckBox.IsChecked != true)
        {
            return;
        }

        var jump = jumpAuraColorPicker.GetColor;
        trailAuraColorPicker.SetRGBColor(Color.FromRgb((byte)(jump.R / 2), (byte)(jump.G / 2), (byte)(jump.B / 2)));
    }

    private async void OpenButtonOnClick(object? sender, RoutedEventArgs e)
    {
        var filePath = await CommonUtils.SetOpenFilePath("Open Saved Colors", new FilePickerFileType("xShadowColorsFile File")
        {
            Patterns = new[] { "*.xShadowColorsFile" }
        }, this);
        if (filePath == null || filePath.Length == 0)
        {
            return;
        }
        var newColors = new xShadowColorsFile();
        newColors.LoadSettings(filePath[0]);
        _autoSwitchPreview = false;
        syncAuraCheckBox.IsChecked = false;
        mainColorPicker.TrySetHexColor(newColors.MainColorHexString);
        accentColorPicker.TrySetHexColor(newColors.AccentColorHexString);
        jumpAuraColorPicker.TrySetHexColor(newColors.JumpAuraColorHexString);
        trailAuraColorPicker.TrySetHexColor(newColors.TrailAuraColorHexString);
        _autoSwitchPreview = true;
    }
    
    private async void ClearConfigOnClick(object? sender, RoutedEventArgs e)
    {
        var config = Configuration.Instance;
        string Describe(string folder) => string.IsNullOrEmpty(folder) ? "(not set)" : folder;
        var choice = await PromptDialogs.AskChoice(this, "Clear Prior Configuration",
            $"Forget the saved export folders?{Environment.NewLine}{Environment.NewLine}" +
            $"Dolphin User folder: {Describe(config.DolphinUserFolder)}{Environment.NewLine}" +
            $"SAMM mods folder: {Describe(config.SammModsFolder)}{Environment.NewLine}" +
            $"Last saved variant: {Describe(config.SammLastModName)}",
            "Clear", "Cancel");
        if (choice == 0)
        {
            OverwriteLastVariantCheckBox.IsChecked = false;
            config.Clear();
        }
    }

    private async void SaveButtonOnClick(object? sender, RoutedEventArgs e)
    {
        var saveFilePath = await CommonUtils.SetSaveFilePath("Save Current Colors", new FilePickerFileType("xShadowColorsFile File")
        {
            Patterns = new[] { "*.xShadowColorsFile" }
        }, this);
        if (string.IsNullOrEmpty(saveFilePath))
        {
            return;
        }
        CreateColorsFile().SaveSettings(saveFilePath);
    }

    private xShadowColorsFile CreateColorsFile()
    {
        var colors = new xShadowColorsFile();
        colors.MainColorHexString = MainColorPicker.PickedColorHexString.Text;
        colors.AccentColorHexString = AccentColorPicker.PickedColorHexString.Text;
        colors.JumpAuraColorHexString = JumpAuraColorPicker.PickedColorHexString.Text;
        colors.TrailAuraColorHexString = TrailAuraColorPicker.PickedColorHexString.Text;
        return colors;
    }

    private sealed record ExportTextures(
        WriteableBitmap PlayableMain,
        WriteableBitmap PlayableEye,
        WriteableBitmap EventMain,
        WriteableBitmap EventAccent,
        WriteableBitmap PlayableSuperMain,
        WriteableBitmap EventSuperMain);

    private static WriteableBitmap LoadReferenceBitmap(string name)
    {
        using var bitmap = new Bitmap(AssetLoader.Open(new Uri($"avares://ShadowColorizer/Assets/ShadowColorReferences/{name}")));
        return bitmapToWriteable(bitmap);
    }

    private ExportTextures BuildExportTextures()
    {
        var base1Image = LoadReferenceBitmap("ShadowColorBase1.png");
        var base2Image = LoadReferenceBitmap("ShadowColorBase2.png");
        var base3Image = LoadReferenceBitmap("ShadowColorBase3.png");
        var base4Image = LoadReferenceBitmap("ShadowColorBase4.png");
        var base5Image = LoadReferenceBitmap("ShadowColorBase5.png");
        var baseSuperImage = LoadReferenceBitmap("ShadowColorBaseSuper.png");

        var mask1Image = LoadReferenceBitmap("ShadowColorMask1.png");
        var mask2Image = LoadReferenceBitmap("ShadowColorMask2.png");
        var mask3Image = LoadReferenceBitmap("ShadowColorMask3.png");
        var mask4Image = LoadReferenceBitmap("ShadowColorMask4.png");
        var mask5Image = LoadReferenceBitmap("ShadowColorMask5.png");
        var mask6Image = LoadReferenceBitmap("ShadowColorMask6.png");
        var maskSuperImage = LoadReferenceBitmap("ShadowColorMaskSuper.png");

        var mainColor = mainColorPicker.GetColor;
        var accentColor = accentColorPicker.GetColor;

        var exportImage1 = ApplyColorMaskToBitmap(base1Image, mask1Image, accentColor, true);
        exportImage1 = ApplyColorMaskToBitmap(exportImage1, mask3Image, mainColor, false);

        var exportImage2 = ApplyColorMaskToBitmap(base2Image, mask2Image, accentColor, true);

        var exportImage3 = ApplyColorMaskToBitmap(base3Image, mask4Image, mainColor, false);
        exportImage3 = ApplyColorMaskToBitmap(exportImage3, mask5Image, accentColor, true);

        var exportImage4 = ApplyColorMaskToBitmap(base4Image, null, accentColor, true);

        var exportImage5 = ApplyColorMaskToBitmap(baseSuperImage, maskSuperImage, accentColor, true);

        var exportImage6 = ApplyColorMaskToBitmap(base5Image, mask6Image, accentColor, true);

        return new ExportTextures(exportImage1, exportImage2, exportImage3, exportImage4, exportImage5, exportImage6);
    }

    private async void OnExportDolphinButtonPressed(object? sender, RoutedEventArgs e)
    {
        string Image1Name = "tex1_128x128_6f6dc295fc576674_6.png";//Playable Shadow Main
        string Image2Name = "tex1_128x128_23470849ed473c96_9bcd3e8f93232964_8.png";//Playable Shadow Eye
        string Image3Name = "tex1_128x128_0a670a23d69f0145_d1f065a85855fcc6_8.png";//Event Shadow Main
        string Image4Name = "tex1_64x64_ad55d92089adb44b_a7fa923a179a8dd1_8.png";//Event Shadow Accent
        string Image5Name = "tex1_128x128_ec9f785c3a033e72_ea84be987812412f_8.png";//Playable Super Shadow Main
        string Image6Name = "tex1_128x128_d690c7dc04b985c8_879d6817d5e22595_9.png";//Event Super Shadow Main

        if (!Configuration.Instance.DolphinAuraNoticeShown)
        {
            await MessageBoxManager.GetMessageBoxStandard("Export for Dolphin", "Note: The Jump/Trail Aura feature only works for Recomp").ShowAsync();
            Configuration.Instance.DolphinAuraNoticeShown = true;
            Configuration.Instance.Save();
        }

        var dolphinUserFolder = await GetRememberedFolder(
            Configuration.Instance.DolphinUserFolder,
            "Select Dolphin User Folder",
            folder => Configuration.Instance.DolphinUserFolder = folder);
        if (dolphinUserFolder == null)
        {
            return;
        }

        var shadowTexturesPath = CommonFilePaths.DolphinShadowTexturesPath(dolphinUserFolder);
        try
        {
            var textures = BuildExportTextures();
            Directory.CreateDirectory(shadowTexturesPath);

            SaveBitmapAsPng(textures.PlayableMain, Path.Combine(shadowTexturesPath, Image1Name));
            SaveBitmapAsPng(textures.PlayableEye, Path.Combine(shadowTexturesPath, Image2Name));
            SaveBitmapAsPng(textures.EventMain, Path.Combine(shadowTexturesPath, Image3Name));
            SaveBitmapAsPng(textures.EventAccent, Path.Combine(shadowTexturesPath, Image4Name));
            SaveBitmapAsPng(textures.PlayableSuperMain, Path.Combine(shadowTexturesPath, Image5Name));
            SaveBitmapAsPng(textures.EventSuperMain, Path.Combine(shadowTexturesPath, Image6Name));
        }
        catch (Exception ex)
        {
            await MessageBoxManager.GetMessageBoxStandard("Export Failed", $"Could not export the Dolphin textures:{Environment.NewLine}{ex.Message}").ShowAsync();
            return;
        }

        await MessageBoxManager.GetMessageBoxStandard("Export Complete", $"Textures exported to:{Environment.NewLine}{shadowTexturesPath}").ShowAsync();
    }

    private async Task<string?> GetRememberedFolder(string remembered, string pickerTitle, Action<string> remember)
    {
        if (!string.IsNullOrEmpty(remembered) && Directory.Exists(remembered))
        {
            return remembered;
        }

        var folder = await CommonUtils.SetFolderPath(pickerTitle, this);
        if (string.IsNullOrEmpty(folder))
        {
            return null;
        }

        remember(folder);
        Configuration.Instance.Save();
        return folder;
    }

    private async void OnExportRecompButtonPressed(object? sender, RoutedEventArgs e)
    {
        var modsFolder = await GetRememberedFolder(
            Configuration.Instance.SammModsFolder,
            "Select ShadowRecomp (SAMM) Mods Folder",
            folder => Configuration.Instance.SammModsFolder = folder);
        if (modsFolder == null)
        {
            return;
        }

        var lastModName = Configuration.Instance.SammLastModName;
        bool quickExport = OverwriteLastVariantCheckBox.IsChecked == true && !string.IsNullOrEmpty(lastModName);

        string modName;
        if (quickExport)
        {
            modName = lastModName;
        }
        else
        {
            var enteredName = await PromptDialogs.AskText(this, "Export for ShadowRecomp", "Mod name:", DefaultModName);
            if (enteredName == null)
            {
                return;
            }
            modName = SanitizeModName(enteredName);
        }

        var modPath = Path.Combine(modsFolder, modName);
        if (!quickExport && Directory.Exists(modPath))
        {
            var choice = await PromptDialogs.AskChoice(this, "Mod Already Exists",
                $"A mod folder named \"{modName}\" already exists in:{Environment.NewLine}{modsFolder}{Environment.NewLine}{Environment.NewLine}Overwrite it, or make a new mod?",
                "Overwrite", "Make New Mod", "Cancel");
            switch (choice)
            {
                case 0:
                    break;
                case 1:
                    modName = UniqueModName(modsFolder, modName);
                    modPath = Path.Combine(modsFolder, modName);
                    break;
                default:
                    return;
            }
        }

        try
        {
            var textures = BuildExportTextures();

            var characterTxd = BuildXboxTxd(
                ("pl_bw04n", textures.PlayableMain),
                ("pl_bw03n", textures.PlayableEye));
            var eventTxd = BuildXboxTxd(
                ("pl_bw01n", textures.EventMain),
                ("pl_bw02n", textures.EventAccent));
            var superShadowTxd = BuildXboxTxd(
                ("pl_spsdw", textures.PlayableSuperMain),
                ("pl_bw03n", textures.PlayableEye));

            var texturesPath = Path.Combine(modPath, "textures");
            Directory.CreateDirectory(texturesPath);
            characterTxd.Save(Path.Combine(texturesPath, "CHARACTERSHADOW.TXD"));
            eventTxd.Save(Path.Combine(texturesPath, "EVSHADOWTEXTURE.TXD"));
            superShadowTxd.Save(Path.Combine(texturesPath, "SUPERSHADOW.TXD"));

            var main = mainColorPicker.GetColor;
            var accent = accentColorPicker.GetColor;
            var jumpAura = jumpAuraColorPicker.GetColor;
            var trailAura = trailAuraColorPicker.GetColor;

            WriteIni(Path.Combine(modPath, "mod.ini"),
                $"Name={modName}",
                "Category=Textures",
                "Author=ShadowColorizer",
                "Version=1.0",
                $"Description=Main #{ToHex(main)}, Accent #{ToHex(accent)}, Jump Aura #{ToHex(jumpAura)}, Trail Aura #{ToHex(trailAura)}",
                $"ModID={ModIdFor(modName)}");

            WriteIni(Path.Combine(modPath, "replace.ini"),
                "[character/shadow.one]",
                "SHADOW.TXD+=textures/CHARACTERSHADOW.TXD",
                "",
                "[character/supershadow.one]",
                "SUPERSHADOW.TXD+=textures/SUPERSHADOW.TXD",
                "",
                "[event/*]",
                "TEXTURE.TXD+=textures/EVSHADOWTEXTURE.TXD");

            WriteIni(Path.Combine(modPath, "colors.ini"),
                "[SpinTrail]",
                $"Shadow={trailAura.R},{trailAura.G},{trailAura.B}",
                "",
                "[JumpBall]",
                $"Shadow={jumpAura.R},{jumpAura.G},{jumpAura.B}");

            CreateColorsFile().SaveSettings(Path.Combine(modPath, modName + ".xShadowColorsFile"));
        }
        catch (Exception ex)
        {
            await MessageBoxManager.GetMessageBoxStandard("Export Failed", $"Could not export the ShadowRecomp mod:{Environment.NewLine}{ex.Message}").ShowAsync();
            return;
        }

        Configuration.Instance.SammLastModName = modName;
        Configuration.Instance.Save();

        if (!quickExport)
        {
            await MessageBoxManager.GetMessageBoxStandard("Export Complete", $"Mod exported to:{Environment.NewLine}{modPath}").ShowAsync();
        }
    }

    private static TextureDictionary BuildXboxTxd(params (string Name, WriteableBitmap Bitmap)[] textures)
    {
        var txd = new TextureDictionary();
        txd.ApplyPreset(GamePreset.ShadowXbox);
        foreach (var (name, bitmap) in textures)
        {
            var texture = Texture.FromImage(TexturePlatform.Xbox, name, ToRgbaImage(bitmap), TextureFormat.Rgba8888);
            texture.Filter = TextureFilterMode.Linear;
            texture.AddressU = TextureAddressMode.Wrap;
            texture.AddressV = TextureAddressMode.Wrap;
            txd.Add(texture);
        }
        return txd;
    }

    private static RgbaImage ToRgbaImage(WriteableBitmap bitmap)
    {
        int width = bitmap.PixelSize.Width;
        int height = bitmap.PixelSize.Height;
        var pixels = new byte[width * height * 4];
        using (var fb = bitmap.Lock())
        {
            for (int y = 0; y < height; y++)
            {
                Marshal.Copy(fb.Address + y * fb.RowBytes, pixels, y * width * 4, width * 4);
            }
        }

        for (int i = 0; i < pixels.Length; i += 4)
        {
            (pixels[i], pixels[i + 2]) = (pixels[i + 2], pixels[i]);
        }
        return new RgbaImage(width, height, pixels);
    }

    private static string ToHex(Color color) => $"{color.R:X2}{color.G:X2}{color.B:X2}";

    private static void WriteIni(string path, params string[] lines)
    {
        File.WriteAllText(path, string.Join("\r\n", lines) + "\r\n");
    }

    private static string SanitizeModName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(name.Where(c => !invalid.Contains(c)).ToArray()).Trim().TrimEnd('.');
        return cleaned.Length == 0 ? DefaultModName : cleaned;
    }

    private static string UniqueModName(string modsFolder, string baseName)
    {
        for (int i = 2; ; i++)
        {
            var candidate = $"{baseName} {i}";
            if (!Directory.Exists(Path.Combine(modsFolder, candidate)))
            {
                return candidate;
            }
        }
    }

    private static string ModIdFor(string modName)
    {
        var id = new string(modName.Where(char.IsAsciiLetterOrDigit).ToArray());
        return "shthr." + (id.Length == 0 ? "ColorizedShadow" : id);
    }

    private void GeneratePreview()
    {
        EnsurePreviewAssetsLoaded();
        PreviewImage.Source = RenderPreview(mainColorPicker.GetColor, accentColorPicker.GetColor);
    }

    private void ShowPreview(bool aura)
    {
        PreviewImage.IsVisible = !aura;
        AuraPreviewImage.IsVisible = aura;
        BodyPreviewButton.IsChecked = !aura;
        AuraPreviewButton.IsChecked = aura;
    }

    private void AutoShowPreview(bool aura)
    {
        if (_autoSwitchPreview)
        {
            ShowPreview(aura);
        }
    }

    private void GenerateAuraPreview()
    {
        if (!_auraPreviewAssetsLoaded)
        {
            using var baseBmp = LoadPreviewBitmap("ShadowAuraPreviewBase.png");
            using var maskBmp = LoadPreviewBitmap("ShadowAuraPreviewMask.png");
            _auraPreviewDpi = baseBmp.Dpi;
            _auraPreviewBase = CopyToBuffer(baseBmp, out _auraPreviewWidth, out _auraPreviewHeight);
            _auraPreviewLen = _auraPreviewWidth * 4 * _auraPreviewHeight;
            _auraPreviewMask = CopyToBuffer(maskBmp, out _, out _);
            _auraPreviewAssetsLoaded = true;
        }

        AuraPreviewImage.Source = RenderAuraPreview(jumpAuraColorPicker.GetColor, trailAuraColorPicker.GetColor);
    }

    private WriteableBitmap RenderAuraPreview(Color jumpColor, Color trailColor)
    {
        var output = new WriteableBitmap(new PixelSize(_auraPreviewWidth, _auraPreviewHeight), _auraPreviewDpi, PixelFormat.Bgra8888);
        var buffer = new byte[_auraPreviewLen];
        var baseImage = _auraPreviewBase!;
        var mask = _auraPreviewMask!;

        static byte Blend(int baseValue, int jump, int jumpColor, int trail, int trailColor)
            => (byte)Math.Min(255, baseValue + jump * jumpColor / 255 + Math.Min(255, 2 * trail * trailColor / 255));

        for (int i = 0; i < _auraPreviewLen; i += 4)
        {
            int jump = mask[i + 2];
            int trail = mask[i + 1];
            buffer[i]     = Blend(baseImage[i],     jump, jumpColor.B, trail, trailColor.B);
            buffer[i + 1] = Blend(baseImage[i + 1], jump, jumpColor.G, trail, trailColor.G);
            buffer[i + 2] = Blend(baseImage[i + 2], jump, jumpColor.R, trail, trailColor.R);
            buffer[i + 3] = 255;
        }

        using (var fb = output.Lock())
        {
            Marshal.Copy(buffer, 0, fb.Address, _auraPreviewLen);
        }
        return output;
    }

    private void EnsurePreviewAssetsLoaded()
    {
        if (_previewAssetsLoaded) return;

        using var baseBmp = LoadPreviewBitmap("ShadowPreviewBase.png");
        using var mainMaskBmp = LoadPreviewBitmap("ShadowPreviewMainMask.png");
        using var accentMaskBmp = LoadPreviewBitmap("ShadowPreviewAccentMask.png");

        _previewDpi = baseBmp.Dpi;
        _previewBase = CopyToBuffer(baseBmp, out _previewWidth, out _previewHeight);
        _previewLen = _previewWidth * 4 * _previewHeight;
        _previewMainMask = CopyToBuffer(mainMaskBmp, out _, out _);
        _previewAccentMask = CopyToBuffer(accentMaskBmp, out _, out _);
        _previewAssetsLoaded = true;
    }

    private static Bitmap LoadPreviewBitmap(string name)
        => new Bitmap(AssetLoader.Open(new Uri($"avares://ShadowColorizer/Assets/ShadowColorReferences/{name}")));

    private static byte[] CopyToBuffer(Bitmap bmp, out int width, out int height)
    {
        width = bmp.PixelSize.Width;
        height = bmp.PixelSize.Height;
        int stride = width * 4;
        var buffer = new byte[stride * height];
        var handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
        try
        {
            bmp.CopyPixels(new PixelRect(new PixelSize(width, height)), handle.AddrOfPinnedObject(), buffer.Length, stride);
        }
        finally
        {
            handle.Free();
        }
        return buffer;
    }

    private WriteableBitmap RenderPreview(Color mainColor, Color accentColor)
    {
        var output = new WriteableBitmap(new PixelSize(_previewWidth, _previewHeight), _previewDpi, PixelFormat.Bgra8888);

        var buffer = new byte[_previewLen];
        Array.Copy(_previewBase!, buffer, _previewLen);

        double mR = mainColor.R / 255.0, mG = mainColor.G / 255.0, mB = mainColor.B / 255.0;
        double aR = accentColor.R / 255.0, aG = accentColor.G / 255.0, aB = accentColor.B / 255.0;
        var mainMask = _previewMainMask!;
        var accentMask = _previewAccentMask!;

        for (int i = 0; i < _previewLen; i += 4)
        {
            bool touched = false;
            if (mainMask[i + 2] > 0)
            {
                buffer[i]     = (byte)(mB * buffer[i]);
                buffer[i + 1] = (byte)(mG * buffer[i + 1]);
                buffer[i + 2] = (byte)(mR * buffer[i + 2]);
                touched = true;
            }
            if (accentMask[i + 2] > 0)
            {
                buffer[i]     = (byte)(aB * buffer[i]);
                buffer[i + 1] = (byte)(aG * buffer[i + 1]);
                buffer[i + 2] = (byte)(aR * buffer[i + 2]);
                touched = true;
            }
            if (touched) buffer[i + 3] = 255;
        }

        using (var fb = output.Lock())
        {
            Marshal.Copy(buffer, 0, fb.Address, _previewLen);
        }
        return output;
    }
    
    public void SaveBitmapAsPng(WriteableBitmap bitmap, string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
            throw new ArgumentException("File path must be specified.", nameof(filePath));

        using (var fileStream = new FileStream(filePath, FileMode.Create))
        {
            bitmap.Save(fileStream);
        }
    }

    private WriteableBitmap ApplyColorMaskToBitmap(WriteableBitmap baseImage, WriteableBitmap? maskImage, Color colorToApply, bool colorizeInsteadOfReplace)
    {
        var newImage  = bitmapToWriteable(baseImage);

        using (var fb = newImage.Lock())
        {
            var buffer = fb.Address;

            for (int y = 0; y < newImage.PixelSize.Height; y++)
            {
                for (int x = 0; x < newImage.PixelSize.Width; x++)
                {
                    var baseColorPixel = GetPixelColor(baseImage, x, y);
                    var newColor = baseColorPixel;
                    var isPixelToColor = (maskImage == null) || GetPixelColor(maskImage, x, y).R > 0;
                    
                    if (isPixelToColor)
                    {
                        newColor = Color.FromRgb((byte)(colorToApply.R * (colorizeInsteadOfReplace ? (baseColorPixel.R / 255.0f) : 1)),
                                                 (byte)(colorToApply.G * (colorizeInsteadOfReplace ? (baseColorPixel.G / 255.0f) : 1)),
                                                 (byte)(colorToApply.B * (colorizeInsteadOfReplace ? (baseColorPixel.B / 255.0f) : 1)));
                    }
                    
                    int pixelIndex = ((y * newImage.PixelSize.Width) + x) * 4;
                    System.Runtime.InteropServices.Marshal.WriteInt32(buffer, pixelIndex, (int)newColor.ToUInt32());
                }
            }
        }

        return newImage;
    }

    private static WriteableBitmap bitmapToWriteable(Bitmap bitmap)
    {
        var writeableBitmap = new WriteableBitmap(bitmap.PixelSize, bitmap.Dpi, PixelFormat.Bgra8888);

        using (var lockedBitmap = writeableBitmap.Lock())
        {
            bitmap.CopyPixels(new PixelRect(bitmap.PixelSize), lockedBitmap.Address, (lockedBitmap.RowBytes * lockedBitmap.Size.Height), lockedBitmap.RowBytes);
        }

        return writeableBitmap;
    }
    
    private Color GetPixelColor(WriteableBitmap bitmap, int x, int y)
    {
        using (var fb = bitmap.Lock())
        {
            var buffer = fb.Address;
            var pixelFormat = bitmap.Format;
            var pixelSize = pixelFormat.Value.BitsPerPixel / 8;
            var stride = fb.RowBytes;
            var offset = (y * stride) + (x * pixelSize);

            unsafe
            {
                byte* ptr = (byte*)buffer.ToPointer() + offset;
                byte b = ptr[0];
                byte g = ptr[1];
                byte r = ptr[2];
                byte a = pixelSize == 4 ? ptr[3] : (byte)255;

                return Color.FromArgb(a, r, g, b);
            }
        }
    }
}