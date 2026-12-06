using System;
using System.IO;

namespace ShadowColorizer.Classes;

public static class CommonFilePaths
{
    public static string AppStart
    {
        get { return AppContext.BaseDirectory; }
    }

    public static string DolphinShadowTexturesPath(string dolphinUserFolder)
    {
        return Path.Combine(dolphinUserFolder, "Load", "Textures", "GUP", "Shadow");
    }
}
