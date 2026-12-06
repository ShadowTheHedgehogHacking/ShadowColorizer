using System;
using System.IO;
using System.Text;

namespace ShadowColorizer.Classes;

public sealed class Configuration
{
    private const string DolphinUserFolderKey = "dolphin_user_folder";
    private const string SammModsFolderKey = "samm_mods_folder";
    private const string DolphinAuraNoticeShownKey = "dolphin_aura_notice_shown";
    private const string SammLastModNameKey = "samm_last_mod_name";
    private const string OverwriteLastVariantKey = "overwrite_last_variant";

    private static Configuration? instance;

    public static Configuration Instance => instance ??= Load();

    public static string FilePath => Path.Combine(CommonFilePaths.AppStart, "config.toml");

    public string DolphinUserFolder { get; set; } = "";

    public string SammModsFolder { get; set; } = "";

    public bool DolphinAuraNoticeShown { get; set; }

    public string SammLastModName { get; set; } = "";

    public bool OverwriteLastVariant { get; set; }

    private Configuration()
    {
    }

    private static Configuration Load()
    {
        var config = new Configuration();
        if (!File.Exists(FilePath))
        {
            return config;
        }

        try
        {
            foreach (var rawLine in File.ReadAllLines(FilePath))
            {
                var line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith('#'))
                {
                    continue;
                }

                int equals = line.IndexOf('=');
                if (equals <= 0)
                {
                    continue;
                }

                var key = line[..equals].Trim();
                var rawValue = line[(equals + 1)..].Trim();

                switch (key)
                {
                    case DolphinAuraNoticeShownKey:
                        config.DolphinAuraNoticeShown = rawValue.StartsWith("true");
                        continue;
                    case OverwriteLastVariantKey:
                        config.OverwriteLastVariant = rawValue.StartsWith("true");
                        continue;
                }

                var value = ParseTomlString(rawValue);
                if (value == null)
                {
                    continue;
                }

                switch (key)
                {
                    case DolphinUserFolderKey:
                        config.DolphinUserFolder = value;
                        break;
                    case SammModsFolderKey:
                        config.SammModsFolder = value;
                        break;
                    case SammLastModNameKey:
                        config.SammLastModName = value;
                        break;
                }
            }
        }
        catch (IOException)
        {
        }

        return config;
    }

    public void Save()
    {
        var builder = new StringBuilder();
        builder.AppendLine("# ShadowColorizer settings");
        builder.AppendLine($"{DolphinUserFolderKey} = {ToTomlString(DolphinUserFolder)}");
        builder.AppendLine($"{SammModsFolderKey} = {ToTomlString(SammModsFolder)}");
        builder.AppendLine($"{DolphinAuraNoticeShownKey} = {(DolphinAuraNoticeShown ? "true" : "false")}");
        builder.AppendLine($"{SammLastModNameKey} = {ToTomlString(SammLastModName)}");
        builder.AppendLine($"{OverwriteLastVariantKey} = {(OverwriteLastVariant ? "true" : "false")}");
        File.WriteAllText(FilePath, builder.ToString());
    }

    public void Clear()
    {
        DolphinUserFolder = "";
        SammModsFolder = "";
        DolphinAuraNoticeShown = false;
        SammLastModName = "";
        OverwriteLastVariant = false;
        if (File.Exists(FilePath))
        {
            File.Delete(FilePath);
        }
    }

    private static string ToTomlString(string value)
    {
        var escaped = value.Replace("\\", "\\\\").Replace("\"", "\\\"");
        return $"\"{escaped}\"";
    }

    private static string? ParseTomlString(string text)
    {
        if (text.StartsWith('\''))
        {
            int end = text.IndexOf('\'', 1);
            return end < 0 ? null : text[1..end];
        }

        if (!text.StartsWith('"'))
        {
            return null;
        }

        var result = new StringBuilder();
        for (int i = 1; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '"')
            {
                return result.ToString();
            }

            if (c == '\\' && i + 1 < text.Length)
            {
                char next = text[++i];
                result.Append(next switch
                {
                    'n' => '\n',
                    't' => '\t',
                    _ => next,
                });
                continue;
            }

            result.Append(c);
        }

        return null;
    }
}
