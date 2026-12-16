# Frostblight Era - The Long Dark RPG (Rarity RPG)

A survival RPG expansion for *The Long Dark* built on top of `RarityRework`'s 7-tier rarity framework. It adds an independent 4-tier mod difficulty selector, a fifth status bar for Frostblight infection, all-weather glowing mutant wildlife with head weakpoints, elemental cooking, unlockable blueprints, rule-bending `???` artifacts, a 9-chapter mainland questline, a 3-act Far Territory DLC arc, 12 side quests, 4 hidden easter eggs, and 11 configurable respawning world boss encounters.

**v0.2.0 for Survival Mode on game version 2.61.** Use a fresh slot for your first run. The game saves physical items in your pack and containers. `ModData` saves quests and infection status per slot. Back up the game save and matching `Mods/ModData` file together. Restore both if you remove the mod, or materials may revert to ordinary items.

All 16 materials, 14 finished items and the field note have their own 3D models. Inspect an item when you pick it up, or look for its matching icon in your pack. Clothing on the character and first-person animations still use the game's original assets. The DLL includes all 31 models and 30 inventory icons.

### Getting started

Choose your difficulty, read the medical report and look for the handover note near the Mystery Lake Camp Office. Use the regular interaction button to read it. Open **Journal → Collections → Notes → Frostblight Era · Field Journal** to follow a lead. Read any collected note again from the same list.

Harvest or quarter a mutant to recover its materials. The 16 materials have their own icons, weights and grades. You can split stacks or store them in containers. Only items in your pack count toward a recipe. Boss and quest rewards arrive directly.

Set a pot over a fire and select serum or broth from the cooking list. You drink the serum immediately. Broth goes in your pack. Carry a recipe page to study a pattern in the crafting menu, then use a workbench or forge to craft gear. Cancelling costs no materials. Examine an unidentified artifact in your inventory to identify it.

---

## Key Features

### Independent 4-Tier Mod Difficulty

Starting a new save opens a one-time RPG difficulty selector that locks to that save slot and stacks independently with vanilla game modes.

| Difficulty | Opening Blight | Cure Path | Mutant Rate | HP / Damage | Craft Cost | Drop Rate | `???` Promotion |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| Casual | No | Any rose hip tea, reishi tea, or elemental food cures immediately | 6% | 1.3x / 1.2x | 0.7x | 1.0x | 2% |
| Standard | No (light hit infection) | Any 1 elemental material plus potable water brews a full cure | 12% | 1.8x / 1.4x | 1.0x | 1.0x | 3% |
| Blight | Yes (10-day clock) | Suppress with elemental food or boil Ember + Verdant + Frost serum | 20% | 2.5x / 1.8x | 1.25x | 1.4x | 5% |
| Abyss | Yes (7-day + 15-day relapse) | First cure takes 3 elements; secondary relapse adds Mithril | 30% | 3.5x / 2.2x | 1.5x | 1.8x | 8% |

### Fifth Status Bar: Frostblight

Check your health panel for severity, estimated time left and treatment. Erosion starts at 40, critical symptoms at 75, and 100 is lethal. Immersive mode hides the permanent frostblight gauge and boss bars by default. Turn it off in Mod Settings to display them.

### Glowing Mutant Wildlife & Weakpoint Combat

Wildlife rolls for mutation day and night (doubled during auroras, unlocking prismatic apex bosses). Emission concentrates on the head, eyes, and spine. Torso hits suffer 30% to 50% damage reduction, while shots to the glowing head bypass mitigation for `2.5x` critical damage and a 40% stun chance. Epic+ mutants ignore regular torches and require flare guns, high-tier weapons, or Ember-imbued arms.

### Elements, Blueprints & `???` Artifacts

Extends `RarityRework`'s 7 tiers (`Common` through `Mythic` and `Unknown / ???`) with four elements: Ember, Verdant, Frost, and Mithril.

- **5 Crafted Gear Pieces**: Luminous Deer Boots, Verdant Antitoxin Charm, Aurora Wolf Cloak, Molten Composite Bow, Frostbone Gauntlets.
- **4 Rule-Bending `???` Artifacts**:
  - `???` Resonance Bow (headshots deal +15% target max HP true damage, mutant kills purge 10 Frostblight, 80% lower arrow wear)
  - `???` Frostwalker Coat (stronger warmth in colder air, doubled stats in blizzards, lethal/blight cheat-death shield on a 7-day cooldown)
  - `???` Anomaly Compass (HUD edge indicators for glowing mutants and Epic+ containers within 80 m)
  - `???` Element Purifier Kettle (distills plain water and raw meat beside fire into high-grade antitoxin elixirs)
- On high difficulties, forging `???` artifacts requires an energized workbench or forge during an aurora night. Crafting Legendary+ regular blueprints also rolls a chance to trigger an Element Overload promotion straight into an unidentified `???` relic.

### Quests, Physical Notes & World Bosses

- **9-Chapter Main Chronicle**: Follows a natural Great Bear travel loop from Mystery Lake through Carter Dam, Coastal Highway, Pleasant Valley, Timberwolf Mountain Summit, Forlorn Muskeg, Bleak Inlet, and Forsaken Airfield (with an automatic Blackrock fallback if DLC is absent).
- **3-Act Far Territory DLC Arc**: Links Forsaken Airfield, Zone of Contamination, and Sundered Pass Weather Station. Hidden automatically when DLC is unavailable.
- **12 Side Quests & 4 Easter Eggs**: Triggered via physical glowing notes at landmarks, backed by an in-journal transcription fallback so cluttered rooms never softlock progress.
- **7 Solo & 4 Twin World Bosses**: Includes the Mystery Lake Emerald Rabbit King (45 m leash loop so it never flees forever, immune to stone bare-hand instakill), Dam Arc-Fang Alpha, Jackrabbit Phantom Wolf, Starfall Summit Bear, Bleak Inlet Frost-Eater Moose, Ash Canyon Lumen-Stalker Cougar, Forsaken Airfield Runway Timberwolf Overlord, plus Blackrock Twin Hounds, Muskeg Twin Moose, Valley Twin Bears, and Sundered Pass Twin Cougars. Every solo and twin encounter has an individual enable toggle and 1-30 day respawn slider in `ModSettings`.

---

## Controls & Requirements

- `F8`: Open the unified RPG panel (materials, serum brewing, elemental cooking, workshop, identification, quest journal, world boss tracker).
- `J`: Open the journal's mission page. Use Left/Right or scroll to turn the page. Press `R` to read or transcribe a local note, or Space to pin or unpin a lead. Boss status is available in `F8`.
- **Dependencies**: MelonLoader, `RarityRework` (1.5.0+), `ModData`, `ModSettings`, `ModComponent`. Place `RarityRpg.dll` in your `Mods` folder.
