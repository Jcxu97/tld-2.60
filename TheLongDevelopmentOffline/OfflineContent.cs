using System.IO;
using HarmonyLib;
using MelonLoader;
using MelonLoader.Utils;

[assembly: MelonInfo(typeof(TheLongDevelopmentOffline.OfflineContent), "TheLongDevelopment Offline", "1.0.0", "Jcxu97")]
[assembly: MelonGame("Hinterland", "TheLongDark")]
[assembly: MelonPriority(-100)]

namespace TheLongDevelopmentOffline;

public sealed class OfflineContent : MelonMod
{
    public override void OnInitializeMelon()
    {
        var update = AccessTools.DeclaredMethod("TheLongDevelopment.Updater:Run");
        if (update == null)
        {
            LoggerInstance.Error("TheLongDevelopment.dll is missing from this installation.");
            return;
        }

        HarmonyInstance.Patch(update, prefix: new HarmonyMethod(typeof(OfflineContent), nameof(UseLocalContent)));
    }

    private static bool UseLocalContent()
    {
        string catalog = Path.Combine(MelonEnvironment.ModsDirectory, "TLDev", "TheLongDevelopment.json");
        if (File.Exists(catalog))
        {
            MelonLogger.Msg("[TheLongDevelopment Offline] Using the bundled content.");
        }
        else
        {
            MelonLogger.Error("[TheLongDevelopment Offline] Game content is missing. Run the pack installer again.");
        }
        return false;
    }
}
