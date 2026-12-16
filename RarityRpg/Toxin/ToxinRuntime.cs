using Il2Cpp;
using Il2CppTLD.IntBackedUnit;
using RarityRpg.Core;
using RarityRpg.Elements;

namespace RarityRpg.Toxin;

internal static class ToxinRuntime
{
    private static float stopCoughAt;
    private static bool killed;
    private static int lastDoseFrame;
    private static IntPtr lastDose;
    internal static Effects Effects => ToxinEngine.Penalties(RpgSaveStore.Active?.ToxinLevel ?? 0);

    internal static void Reset()
    {
        StopCough();
        killed = false;
        lastDose = IntPtr.Zero;
    }

    internal static void Tick(RpgSave s, double now, Condition condition)
    {
        var before = s.ToxinStage;
        ToxinEngine.Advance(s, now);
        if (before != s.ToxinStage && s.ToxinStage == Infection.Secondary)
            Notify(T("二阶寒毒复发，血清需要额外加入秘金碎屑。", "Frostblight has returned. Add mithril to the serum."));
        if (s.ToxinLevel >= 100)
        {
            Kill(condition);
            return;
        }
        if (stopCoughAt > 0 && Time.time >= stopCoughAt) StopCough();
        if (!ToxinEngine.CoughDue(s, Random.Shared)) return;
        var cough = GameManager.GetPlayerCough();
        var fog = GameManager.GetToxicFogComponent();
        if (cough != null && fog != null && !cough.IsActive() && !string.IsNullOrEmpty(fog.m_AudioEvent))
        {
            cough.MaybeStart(fog.m_AudioEvent);
            stopCoughAt = Time.time + 2;
        }
        Notify(T("寒毒让你咳嗽起来，附近的动物听见了。", "Your cough alerts nearby wildlife."));
        var player = GameManager.GetPlayerObject();
        var animals = BaseAiManager.m_BaseAis;
        if (player == null || animals == null) return;
        var pos = player.transform.position;
        for (int i = animals.Count - 1; i >= 0; --i)
        {
            var ai = animals[i];
            if (ai == null || ai.m_AiType == AiType.Human || ai.m_CurrentHP <= 0 ||
                (ai.transform.position - pos).sqrMagnitude > 625) continue;
            ai.ProcessGenericAudioEvent(player, pos);
        }
    }

    private static void StopCough()
    {
        if (stopCoughAt <= 0) return;
        stopCoughAt = 0;
        var cough = GameManager.GetPlayerCough();
        if (cough != null) cough.Stop();
    }

    internal static void Kill(Condition condition)
    {
        if (killed || condition == null || condition.IsConsideredDead()) return;
        if (Blueprints.Equipment.Rescue(condition)) return;
        killed = true;
        condition.KillPlayer(DamageSource.Infection, T("寒毒侵蚀", "Frostblight"));
    }

    internal static void Eat(GearItem gear)
    {
        if (RpgSaveStore.Active is not { } s || gear == null) return;
        var clock = GameManager.GetTimeOfDayComponent();
        if (clock == null || lastDose == gear.Pointer && lastDoseFrame == Time.frameCount) return;
        lastDose = gear.Pointer;
        lastDoseFrame = Time.frameCount;
        ToxinEngine.Advance(s, clock.GetHoursPlayedNotPaused());
        if (ElementRules.Eat(s, GearBridge.Read(gear), GearBridge.IsTea(gear)))
            Notify(Status(s));
    }

    internal static bool NearFire()
    {
        var player = GameManager.GetPlayerTransform();
        var manager = GameManager.GetFireManagerComponent();
        if (manager == null || player == null) return false;
        var fires = new Il2CppSystem.Collections.Generic.List<Fire>();
        manager.GetFiresWithinRangeOfPosition(player.position, 3f, fires);
        for (int i = 0; i < fires.Count; ++i)
            if (fires[i] != null && fires[i].IsBurning()) return true;
        return false;
    }

    internal static bool HasWater(LiquidQuality quality = LiquidQuality.Potable)
    {
        var inv = GameManager.GetInventoryComponent();
        if (inv == null) return false;
        var water = inv.GetWaterSupply(quality);
        return water != null && water.m_WaterSupply != null &&
            water.m_WaterSupply.m_VolumeInLiters >= ItemLiquidVolume.FromLiters(.25f);
    }

    internal static bool UseWater(LiquidQuality quality)
    {
        var player = GameManager.GetPlayerManagerComponent();
        if (player == null || !HasWater(quality)) return false;
        var dose = ItemLiquidVolume.FromLiters(.25f);
        return player.DeductWaterFromInventory(dose, quality) == dose;
    }

    internal static bool Brew(RpgSave s, MaterialId choice)
    {
        var clock = GameManager.GetTimeOfDayComponent();
        if (clock == null) return false;
        ToxinEngine.Advance(s, clock.GetHoursPlayedNotPaused());
        if (!ToxinEngine.Brew(s, choice, NearFire(), () => UseWater(LiquidQuality.Potable))) return false;
        Notify(T("已喝下血清，寒毒已清除。", "You drink the serum. Frostblight cleared."));
        return true;
    }

    internal static void Notify(string text) => HUDMessage.AddMessage(text, true, true);
}
