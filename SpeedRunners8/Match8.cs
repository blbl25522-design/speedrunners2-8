using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace SpeedRunners8
{
    // Quantum session for local play: room for 8 players (vanilla 4)
    [HarmonyPatch(typeof(StellarSimulationSystem), nameof(StellarSimulationSystem.StartOfflineSimulation))]
    static class Patch_OfflineSim
    {
        static void Prefix()
        {
            var d = StellarManager.Instance?.Data;
            if (d != null && d.LocalPlayerCount < Plugin.MaxPlayers) d.LocalPlayerCount = Plugin.MaxPlayers;
        }
    }

    // In local play every human is "local", so with more than 4 runners the game puts each of them into the single
    // ExtendedLocalPlayerHUD card. While a character is created offline we hide that special case: every runner
    // gets its own card in the 8-card row, like other players do online.
    static class HudFix
    {
        [ThreadStatic] public static bool Active;

        public static bool Want(SpeedRunnersMatchHUD hud)
        {
            var on = StellarManager.Instance?.OnlineSystem;
            if (on != null && on.OnlineActive) return false;
            var ds = StellarManager.Instance?.DataSystem;
            if (ds == null) return false;
            return ds.LocalPlayers.Count + ds.MatchData.MatchNPC.StartNPC.Count > 4 && ds.LocalPlayers.Count > 1;
        }

        public static void Pre(SpeedRunnersMatchHUD hud, ref object state)
        {
            state = null;
            if (!Want(hud)) return;
            var f = AccessTools.Field(hud.GetType(), "ExtendedLocalPlayerHUD");
            if (f == null) return;
            state = f.GetValue(hud);
            f.SetValue(hud, null);
            Active = true;
        }

        public static void Post(SpeedRunnersMatchHUD hud, object state)
        {
            if (!Active) return;
            Active = false;
            var f = AccessTools.Field(hud.GetType(), "ExtendedLocalPlayerHUD");
            f?.SetValue(hud, state);
        }
    }

    [HarmonyPatch(typeof(RaceMatchHUD), "OnCharacterCreation")]
    static class Patch_RaceHudCreate
    {
        static void Prefix(RaceMatchHUD __instance, ref object __state) { HudFix.Pre(__instance, ref __state); }
        static void Postfix(RaceMatchHUD __instance, object __state) { HudFix.Post(__instance, __state); }
    }

    [HarmonyPatch(typeof(CollectorsMatchHUD), "OnCharacterCreation")]
    static class Patch_CollectorsHudCreate
    {
        static void Prefix(CollectorsMatchHUD __instance, ref object __state) { HudFix.Pre(__instance, ref __state); }
        static void Postfix(CollectorsMatchHUD __instance, object __state) { HudFix.Post(__instance, __state); }
    }

    // while HudFix is active, report 4 players so OnCharacterCreation takes the "one card per runner" branch
    [HarmonyPatch(typeof(SpeedRunnersMatchHUD), "GetTotalPlayersInMatch")]
    static class Patch_TotalPlayers
    {
        static bool Prefix(ref int __result)
        {
            if (!HudFix.Active) return true;
            __result = 4;
            return false;
        }
    }

    // after the race HUD picked the 4-card or 8-card row, make sure >4 runners offline uses the 8-card row
    // and the special local-player card stays hidden
    [HarmonyPatch(typeof(RaceMatchHUD), nameof(RaceMatchHUD.Initialize))]
    static class Patch_RaceHudInit
    {
        static void Postfix(RaceMatchHUD __instance)
        {
            try
            {
                if (!HudFix.Want(__instance)) return;
                if (__instance.ExtendedLocalPlayerHUD) __instance.ExtendedLocalPlayerHUD.gameObject.SetActive(false);
            }
            catch (Exception e) { Plugin.Log.LogError(e); }
        }
    }
}
