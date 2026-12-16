using UnityEngine;
using Il2Cpp;

namespace TldHacks;

internal static class CheatStateESP
{
    public static float RecoilScale = 1f;
    public static bool MagicBullet;
}

// 直接用游戏自己的动物名单。原来每 0.5s FindObjectsOfType<BaseAi> 扫全场景,
//   大地图一次 17~19ms(PerfProbe 10-31 实测),魔法子弹开着就每半秒顿一下
internal static class AiCache
{
    public static Il2CppSystem.Collections.Generic.List<BaseAi> Get() => BaseAiManager.m_BaseAis;
}

// 动画回调只记录视角，等原版处理完这次射击再从当前场景找目标。
internal static class MagicBulletSystem
{
    private static readonly System.Collections.Generic.Queue<(int Frame, Vector3 Origin, Vector3 Forward)> Pending = new();
    private static BaseAi _previewTarget;
    private static float _lastPreview = -999f;
    public static BaseAi PreviewTarget => _previewTarget;

    public static void Reset()
    {
        Pending.Clear();
        _previewTarget = null;
        _lastPreview = -999f;
    }

    public static void UpdatePreview()
    {
        float t = Time.time;
        if (Pending.Count == 0 && t - _lastPreview < 0.25f) return;
        if (GameManager.IsMainMenuActive() || GameManager.IsEmptySceneActive() ||
            InterfaceManager.IsPanelEnabled<Panel_Loading>())
        {
            Reset();
            return;
        }
        while (Pending.TryPeek(out var shot) && shot.Frame != Time.frameCount)
        {
            Pending.Dequeue();
            var target = FindNearest(shot.Origin, shot.Forward);
            if (target == null) continue;
            float dmg = CheatState.InstantKillAnimals ? target.m_MaxHP + 100f : 80f;
            target.ApplyDamage(dmg, DamageSource.Player, "");
            _previewTarget = null;
            _lastPreview = -999f;
        }
        if (t - _lastPreview < 0.25f) return;
        _lastPreview = t;
        var cam = GameManager.GetVpFPSCamera();
        _previewTarget = cam == null ? null : FindNearest(cam.transform.position, cam.transform.forward);
    }

    public static void OnFired(GunItem gun)
    {
        if (!CheatStateESP.MagicBullet || gun == null) return;
#if !STORY_EDITION
        if (gun.m_GunType == GunType.Camera) return;
#endif
        var cam = GameManager.GetVpFPSCamera();
        if (cam == null) return;
        var view = cam.transform;
        Pending.Enqueue((Time.frameCount, view.position, view.forward));
    }

    private static BaseAi FindNearest(Vector3 camPos, Vector3 camFwd)
    {
        var ais = AiCache.Get();
        if (ais == null) return null;
        BaseAi best = null;
        float bestDist = 200f;
        for (int i = 0; i < ais.Count; i++)
        {
            var ai = ais[i];
            if (ai == null || !ai.isActiveAndEnabled || !ai.m_StartHasBeenCalled || ai.m_Imposter
                || ai.m_AiType == AiType.Human || !(ai.m_CurrentHP > 0f)
                || ai.m_CurrentMode is AiMode.None or AiMode.Disabled or AiMode.Dead or AiMode.Struggle or AiMode.ScriptedSequence)
                continue;
            var toTarget = ai.transform.position - camPos;
            float dist = toTarget.magnitude;
            if (!float.IsFinite(dist) || dist < 0.01f || dist > bestDist) continue;
            if (Vector3.Dot(camFwd, toTarget / dist) < 0.5f) continue;
            bestDist = dist;
            best = ai;
        }
        return best;
    }
}

// 魔法子弹锁定目标的紫色准星预览(仅在开关开启且有目标时绘制)
internal static class MagicBulletOverlay
{
    private static GUIStyle _labelStyle;
    private static Texture2D _whiteTex;
    private static readonly Color MagicColor = new Color(0.9f, 0.3f, 1f, 0.9f);

    public static void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (!CheatStateESP.MagicBullet) return;
        var target = MagicBulletSystem.PreviewTarget;
        if (target == null) return;
        var cam = Camera.main;
        if (cam == null) return;
        EnsureResources();
        try
        {
            var go = target.gameObject;
            if (go == null || !go.activeSelf) return;
            var pos = go.transform.position + Vector3.up * 0.8f;
            var sp = cam.WorldToScreenPoint(pos);
            if (sp.z <= 0) return;
            float sx = sp.x, sy = Screen.height - sp.y;
            float sz = 12f;
            FillRect(sx - sz, sy - 1f, sz * 2, 2f, MagicColor);
            FillRect(sx - 1f, sy - sz, 2f, sz * 2, MagicColor);
            float d = sz * 0.7f;
            FillRect(sx - d, sy - d, 2f, d * 0.6f, MagicColor);
            FillRect(sx - d, sy - d, d * 0.6f, 2f, MagicColor);
            FillRect(sx + d - 2f, sy - d, 2f, d * 0.6f, MagicColor);
            FillRect(sx + d - d * 0.6f, sy - d, d * 0.6f, 2f, MagicColor);
            FillRect(sx - d, sy + d - 2f, d * 0.6f, 2f, MagicColor);
            FillRect(sx - d, sy + d - d * 0.6f, 2f, d * 0.6f, MagicColor);
            FillRect(sx + d - d * 0.6f, sy + d - 2f, d * 0.6f, 2f, MagicColor);
            FillRect(sx + d - 2f, sy + d - d * 0.6f, 2f, d * 0.6f, MagicColor);
            GUI.Label(new Rect(sx + sz + 4, sy - 8, 120, 16), "[MAGIC]", _labelStyle);
        }
        catch { }
        GUI.color = Color.white;
    }

    private static void EnsureResources()
    {
        if (_labelStyle == null)
        {
            _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 12 };
            _labelStyle.normal.textColor = Color.white;
        }
        if (_whiteTex == null)
        {
            _whiteTex = new Texture2D(1, 1);
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();
        }
    }

    private static void FillRect(float x, float y, float w, float h, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y, w, h), _whiteTex);
    }
}
