using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using RarityRework;
using BuildInfo = RarityRework.Properties.BuildInfo;
using MelonLoader;

[assembly: MelonInfo(typeof(Mod), "Rarity Rework", BuildInfo.Version, "Jcxu97", null)]
[assembly: MelonGame("Hinterland", "TheLongDark")]
[assembly: MelonPriority(0)]
[assembly: MelonIncompatibleAssemblies(new string[] { "ItemRarities", "DisableBreathEffect", "NonPotableToiletWater", "UnlimitedRockCaches", "ContainerTweaks" })]
[assembly: VerifyLoaderVersion("0.7.2-ci.2388", true)]
[assembly: AssemblyCompany("Jcxu97")]
[assembly: AssemblyConfiguration("Release")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Jcxu97. Started from Item Rarities by Deadman, GPL-3.0")]
[assembly: AssemblyDescription("Shows an item tier that is based on survival value.")]
[assembly: AssemblyFileVersion(BuildInfo.Version + ".0")]
[assembly: AssemblyInformationalVersion(BuildInfo.Version)]
[assembly: AssemblyProduct("Rarity Rework")]
[assembly: AssemblyTitle("RarityRework")]
[assembly: AssemblyMetadata("RepositoryUrl", "https://github.com/Deaadman/item-rarities")]
[assembly: AssemblyVersion(BuildInfo.Version + ".0")]
