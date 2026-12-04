using System.Reflection;
using RarityRework.Utilities;
using ModSettings;

namespace RarityRework.Properties;

// ModSettings looks up a description key only when Localize is off (DescriptionHolder.SetDescription has it reversed),
// so descriptions pass the key without Localize. Names, sections and choices need Localize = true.
internal class Settings : JsonModSettings
{
	[Name("RR_RandomAffixes", Localize = true)]
	[Description("RR_RandomAffixesDesc")]
	public bool randomAffixes;

	[Section("RR_TierChances", Localize = true)]
	[Name("GAMEPLAY_RarityCommon", Localize = true)]
	[Description("RR_WeightFirstDesc")]
	[Slider(0f, 100f, 201)]
	public float weightCommon = 45f;

	[Name("GAMEPLAY_RarityUncommon", Localize = true)]
	[Description("RR_WeightDesc")]
	[Slider(0f, 100f, 201)]
	public float weightUncommon = 28f;

	[Name("GAMEPLAY_RarityRare", Localize = true)]
	[Description("RR_WeightRareDesc")]
	[Slider(0f, 100f, 201)]
	public float weightRare = 15f;

	[Name("GAMEPLAY_RarityEpic", Localize = true)]
	[Description("RR_WeightDesc")]
	[Slider(0f, 100f, 201)]
	public float weightEpic = 8f;

	[Name("GAMEPLAY_RarityLegendary", Localize = true)]
	[Description("RR_WeightDesc")]
	[Slider(0f, 100f, 201)]
	public float weightLegendary = 3.5f;

	[Name("GAMEPLAY_RarityMythic", Localize = true)]
	[Description("RR_WeightDesc")]
	[Slider(0f, 100f, 201)]
	public float weightMythic = 0.5f;

	[Name("GAMEPLAY_RarityUnknown", Localize = true)]
	[Description("RR_WeightUnknownDesc")]
	[Slider(0f, 10f, 101)]
	public float weightUnknown = 0.1f;

	[Name("RR_DescMode", Localize = true)]
	[Description("RR_DescModeDesc")]
	[Choice(new string[] { "RR_DescOff", "RR_DescReplace", "RR_DescAppend" }, Localize = true)]
	public int descMode = 1;

	[Name("RR_CustomColours", Localize = true)]
	[Description("RR_CustomColoursDesc")]
	public bool customColours;

	[Section("GAMEPLAY_RarityCommon", Localize = true)]
	[Name("RR_Red", Localize = true)]
	public float commonRed = 0.6f;

	[Name("RR_Green", Localize = true)]
	public float commonGreen = 0.6f;

	[Name("RR_Blue", Localize = true)]
	public float commonBlue = 0.6f;

	[Section("GAMEPLAY_RarityUncommon", Localize = true)]
	[Name("RR_Red", Localize = true)]
	public float uncommonRed = 0.3f;

	[Name("RR_Green", Localize = true)]
	public float uncommonGreen = 0.7f;

	[Name("RR_Blue", Localize = true)]
	public float uncommonBlue;

	[Section("GAMEPLAY_RarityRare", Localize = true)]
	[Name("RR_Red", Localize = true)]
	public float rareRed;

	[Name("RR_Green", Localize = true)]
	public float rareGreen = 0.6f;

	[Name("RR_Blue", Localize = true)]
	public float rareBlue = 0.9f;

	[Section("GAMEPLAY_RarityEpic", Localize = true)]
	[Name("RR_Red", Localize = true)]
	public float epicRed = 0.7f;

	[Name("RR_Green", Localize = true)]
	public float epicGreen = 0.3f;

	[Name("RR_Blue", Localize = true)]
	public float epicBlue = 0.9f;

	[Section("GAMEPLAY_RarityLegendary", Localize = true)]
	[Name("RR_Red", Localize = true)]
	public float legendaryRed = 0.9f;

	[Name("RR_Green", Localize = true)]
	public float legendaryGreen = 0.5f;

	[Name("RR_Blue", Localize = true)]
	public float legendaryBlue = 0.2f;

	[Section("GAMEPLAY_RarityMythic", Localize = true)]
	[Name("RR_Red", Localize = true)]
	public float mythicRed = 0.9f;

	[Name("RR_Green", Localize = true)]
	public float mythicGreen = 0.15f;

	[Name("RR_Blue", Localize = true)]
	public float mythicBlue = 0.15f;

	internal static Settings Instance { get; }

	protected override void OnChange(FieldInfo field, object oldValue, object newValue)
	{
		RefreshFields();
	}

	internal static void OnLoad()
	{
		Instance.AddToModSettings(I18n.T("物品稀有度重制", "Rarity Rework") + $" v{BuildInfo.Version}");
		Instance.RefreshFields();
		Instance.RefreshGUI();
	}

	private void RefreshFields()
	{
		SettingsUtilities.UpdateFieldVisibilities(customColours);
		foreach (string f in WeightFields)
		{
			SetFieldVisible(f, randomAffixes);
		}
	}

	private static readonly string[] WeightFields = { "weightCommon", "weightUncommon", "weightRare", "weightEpic", "weightLegendary", "weightMythic", "weightUnknown", "descMode" };

	// Index 1..7 matches Rarities.
	internal float[] TierWeights()
	{
		return new[] { 0f, weightCommon, weightUncommon, weightRare, weightEpic, weightLegendary, weightMythic, weightUnknown };
	}

	static Settings()
	{
		Instance = new Settings();
	}
}
