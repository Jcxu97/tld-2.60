using Il2Cpp;
using RarityRework.Managers;
using RarityRework.Properties;
using RarityRework.Utilities;
using LocalizationUtilities;
using MelonLoader;

namespace RarityRework;

internal sealed class Mod : MelonMod
{
	public override void OnInitializeMelon()
	{
		LoadLocalizations();
		Settings.OnLoad();
		Patches.AnomalyPatches.Init(HarmonyInstance);
	}

	public override void OnUpdate()
	{
		Patches.AnomalyPatches.Tick();
	}

	public override void OnGUI()
	{
		Patches.AnomalyPatches.OnGUI();
	}

	public override void OnLateInitializeMelon()
	{
		Patches.TldHacksCompat.Apply(HarmonyInstance);
		Patches.ClothingExpandedPatches.Apply(HarmonyInstance);
	}

	public override void OnSceneWasLoaded(int buildIndex, string sceneName)
	{
		Patches.AnomalyPatches.ClearSceneActions();
		if (!RarityManager.isInitialized && GameManager.IsMainMenuActive())
		{
			MelonCoroutines.Start(RarityManager.InitializeRarities());
		}
	}

	public override void OnSceneWasInitialized(int buildIndex, string sceneName)
	{
		Patches.AffixPatches.OnSceneInitialized();
	}

	private static void LoadLocalizations()
	{
		ParsingUtilities.ReadJSON("RarityRework.Resources.Localization.json", out string jsonText);
		LocalizationManager.LoadJsonLocalization(jsonText);
	}
}
