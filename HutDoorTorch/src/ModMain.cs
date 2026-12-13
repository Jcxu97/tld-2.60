using System;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(HutDoorTorch.ModMain), "HutDoorTorch", "1.0.1", "user")]
[assembly: MelonGame("Hinterland", "TheLongDark")]
[assembly: MelonAdditionalDependencies("ModSettings", "ModData")]

namespace HutDoorTorch;

public class ModMain : MelonMod
{
    internal static MelonLogger.Instance Log;
    internal static Settings Settings;

    private static bool _inGame;
    private static float _scanAt = -1f;
    private static float _rescanAt = -1f;

    public override void OnInitializeMelon()
    {
        Log = LoggerInstance;
        Settings = new Settings();
        Settings.AddToModSettings("钓鱼小屋门和壁挂火把");
        TldHacksCompat.Install(HarmonyInstance);
        Log.Msg($"HutDoorTorch v{Info.Version} 已加载");
    }

    public override void OnSceneWasLoaded(int buildIndex, string sceneName)
    {
        if (sceneName != null && sceneName.Contains("MainMenu"))
        {
            _inGame = false;
            _rescanAt = -1f;
            Huts.Clear();
            Interact.Reset();
            Store.Forget();
            return;
        }
        _inGame = true;
    }

    public override void OnSceneWasInitialized(int buildIndex, string sceneName)
    {
        if (!_inGame) return;
        _scanAt = Time.realtimeSinceStartup + 1.5f;
    }

    public override void OnSceneWasUnloaded(int buildIndex, string sceneName)
    {
        Interact.Reset();
    }

    public override void OnUpdate()
    {
        if (!_inGame) return;
        try
        {
            if (_scanAt > 0f && Time.realtimeSinceStartup >= _scanAt)
            {
                _scanAt = -1f;
                Gear.EnsureTemplates();
                Torches.EnsureTemplate();
                Patch_Localization.Inject();
                Store.LoadIfNewSession();
                Huts.ScanScene();
                try { Recipes.AddTo(Recipes.Manager); } catch (Exception ex) { Log.Error("加配方失败: " + ex); }
                _rescanAt = Time.realtimeSinceStartup + 10f;
            }
            else if (_rescanAt > 0f && Time.realtimeSinceStartup >= _rescanAt)
            {
                // 远处的小屋进场景时可能还没激活,隔一阵再找一遍
                _rescanAt = Time.realtimeSinceStartup + 10f;
                Huts.ScanScene();
            }
#if HDT_TEST
            if (Input.GetKeyDown(KeyCode.F8))
            {
                Gear.GiveOne(Gear.Door);
                var di = Torches.GiveOne();
                GameManager.GetPlayerManagerComponent().InstantiateItemInPlayerInventory("GEAR_Stick", 2, 1f, PlayerManager.InventoryInstantiateFlags.None);
                Log.Msg($"测试:给了门和火把 {(di != null ? di.name : "null")} 门名 {Localization.Get(Gear.Door.LocName)} 图标 {(Gear.Door.Data.m_IconData != null ? Gear.Door.Data.m_IconData.GetInventoryIcon(1f)?.name : "无")}");
                HUDMessage.AddMessage("测试:给了门和壁挂火把", false, false);
                Log.Msg("测试:背包" + Gear.DumpInventory());
            }
            if (Input.GetKeyDown(KeyCode.F9)) Huts.TeleportToNearest();
#endif
            Huts.Tick(Time.deltaTime);
            Torches.TickFlicker();
            Interact.Tick();
        }
        catch (Exception ex) { Log.Error("OnUpdate: " + ex); }
    }

    public override void OnLateUpdate()
    {
        if (_inGame) Interact.LateTick();
    }
}
