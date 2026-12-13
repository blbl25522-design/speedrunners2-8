using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Quantum;
using UnityEngine;

namespace SpeedRunners8
{
    // One runner per player in local character select: a runner picked by one player (or CPU)
    // is locked for everyone else until that player goes back to the runner list or leaves.
    public static class Unique8
    {
        static readonly AccessTools.FieldRef<CharacterSelectPanelRunnerSlot, HashString> SlotChar =
            AccessTools.FieldRefAccess<CharacterSelectPanelRunnerSlot, HashString>("characterID");
        static readonly AccessTools.FieldRef<CharacterSelectPanelRunnerSlot, bool> SlotRandom =
            AccessTools.FieldRefAccess<CharacterSelectPanelRunnerSlot, bool>("randomSlot");
        public static bool Active
        {
            get
            {
                try
                {
                    if (StellarManager.Instance.OnlineSystem.OnlineActive) return false;
                    var cs = GameManager.Instance.UIManager.MainMenu.CurrentCharacterSelect;
                    return cs is CharacterSelect;
                }
                catch { return false; }
            }
        }

        static List<CharacterSelector> Selectors()
        {
            try { return GameManager.Instance.UIManager.MainMenu.CurrentCharacterSelect.SelectorsManager.Selectors; }
            catch { return null; }
        }

        // A selector "holds" its runner once picked, i.e. whenever it is not browsing the list / joining.
        static bool Holds(CharacterSelector s)
        {
            if (s == null || !s.Enabled || s.CharacterID.Hash == 0) return false;
            switch (s.Location)
            {
                case CharacterSelectorLocation.Undefined:
                case CharacterSelectorLocation.RunnerMenu:
                case CharacterSelectorLocation.JoinMenu:
                case CharacterSelectorLocation.CPUDifficulty:
                    return false;
            }
            return true;
        }

        public static HashSet<int> TakenBy(CharacterSelector except)
        {
            var set = new HashSet<int>();
            var sel = Selectors();
            if (sel == null) return set;
            foreach (var s in sel)
                if (s != except && Holds(s)) set.Add(s.CharacterID.Hash);
            return set;
        }

        public static bool IsTaken(int hash, CharacterSelector except) => hash != 0 && TakenBy(except).Contains(hash);

        static bool VanillaLocked(int hash)
        {
            var d = StellarManager.Instance.Data.CharactersDetails.GetCharacterDetails(hash);
            return d == null || d.Locked;
        }

        public static List<HashString> FreeCharacters(CharacterSelector except)
        {
            var taken = TakenBy(except);
            return GameManager.Instance.UIManager.MainMenuData.GetActiveCharacters()
                .Where(c => !VanillaLocked(c.Hash) && !taken.Contains(c.Hash)).ToList();
        }

        static bool refreshing;
        public static bool Debug8 = false;

        // Show the lock icon on taken runners in every player's runner list and make them unselectable.
        public static void Refresh()
        {
            if (refreshing) return;
            var sel = Selectors();
            if (sel == null) return;
            bool active = Active;
            refreshing = true;
            try
            {
                foreach (var owner in sel)
                {
                    if (owner == null || owner.Panel == null) continue;
                    HashSet<int> taken = active ? TakenBy(owner) : new HashSet<int>();
                    foreach (var sub in owner.Panel.SubPanels)
                    {
                        var rm = sub as CharacterSelectRunnerMenu;
                        if (rm == null || rm.RunnersSlots == null) continue;
                        int nl = 0;
                        for (int i = 0; i < rm.RunnersSlots.childCount; i++)
                        {
                            var slot = rm.RunnersSlots.GetChild(i).GetComponent<CharacterSelectPanelRunnerSlot>();
                            if (slot == null || SlotRandom(slot)) continue;
                            int h = SlotChar(slot).Hash;
                            if (h == 0) continue;
                            bool locked = VanillaLocked(h) || taken.Contains(h);
                            if (locked) nl++;
                            slot.Enabled = !locked;
                            if (slot.Locked != null && slot.Locked.activeSelf != locked) slot.Locked.SetActive(locked);
                            var cg = slot.CharacterRender;
                            if (cg != null)
                            {
                                var c = cg.color;
                                float a = taken.Contains(h) ? 0.45f : 1f;
                                if (!Mathf.Approximately(c.a, a)) { c.a = a; cg.color = c; }
                            }
                        }
                        if (Debug8 && owner.Enabled) Plugin.Log.LogInfo($"Unique8 sel{owner.SelectorNumber} loc={owner.Location} taken={taken.Count} locked={nl}");
                    }
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("Unique8.Refresh: " + e.Message); }
            finally { refreshing = false; }
        }
    }

    // Block picking a runner someone else holds (the slot is already disabled; this is the safety net).
    [HarmonyPatch(typeof(CharacterSelectPanelRunnerSlot), nameof(CharacterSelectPanelRunnerSlot.ElementSelected), new Type[] { typeof(int) })]
    static class Patch_UniquePick
    {
        static readonly AccessTools.FieldRef<CharacterSelectPanelRunnerSlot, HashString> SlotChar =
            AccessTools.FieldRefAccess<CharacterSelectPanelRunnerSlot, HashString>("characterID");
        static readonly AccessTools.FieldRef<CharacterSelectPanelRunnerSlot, bool> SlotRandom =
            AccessTools.FieldRefAccess<CharacterSelectPanelRunnerSlot, bool>("randomSlot");
        static readonly AccessTools.FieldRef<CharacterSelectPanelUINavigationElement, int> SelNum =
            AccessTools.FieldRefAccess<CharacterSelectPanelUINavigationElement, int>("selectorNumber");

        static bool Prefix(CharacterSelectPanelRunnerSlot __instance)
        {
            try
            {
                if (!Unique8.Active || SlotRandom(__instance)) return true;
                var sel = GameManager.Instance.UIManager.MainMenu.CurrentCharacterSelect.SelectorsManager.Selectors[SelNum(__instance)];
                if (Unique8.IsTaken(SlotChar(__instance).Hash, sel))
                {
                    StellarManager.Instance.AudioSystem.PlaySFX(AudioInstanceCategoryID.UI, "event:/Sound Effects/UI/Back", 0);
                    return false;
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("UniquePick: " + e.Message); }
            return true;
        }
    }

    // "Random" must land on a free runner.
    [HarmonyPatch(typeof(CharacterSelector), nameof(CharacterSelector.SetRandomCharacter))]
    static class Patch_UniqueRandom
    {
        static readonly AccessTools.FieldRef<CharacterSelector, bool> SetByRandom =
            AccessTools.FieldRefAccess<CharacterSelector, bool>("characterSetByRandom");

        static void Postfix(CharacterSelector __instance, bool random)
        {
            try
            {
                if (!random || !Unique8.Active) return;
                if (!Unique8.IsTaken(__instance.CharacterID.Hash, __instance)) return;
                var free = Unique8.FreeCharacters(__instance);
                if (free.Count == 0) return;
                __instance.SetCharacterID(free[UnityEngine.Random.Range(0, free.Count)]);
                SetByRandom(__instance) = true;
                __instance.CharacterSpawner.Disable();
                __instance.CostumeSelector.Disable();
            }
            catch (Exception e) { Plugin.Log.LogWarning("UniqueRandom: " + e.Message); }
        }
    }

    // The runner list opens on a free runner: if a player's current runner is taken, move it to a free one
    // before the list is shown (the list highlights the selector's current runner).
    [HarmonyPatch(typeof(CharacterSelector), nameof(CharacterSelector.SetLocation))]
    static class Patch_UniqueLocation
    {
        static readonly AccessTools.FieldRef<CharacterSelector, bool> SetByRandom =
            AccessTools.FieldRefAccess<CharacterSelector, bool>("characterSetByRandom");

        static void Prefix(CharacterSelector __instance, CharacterSelectorLocation location)
        {
            try
            {
                if (Unique8.Active && location == CharacterSelectorLocation.RunnerMenu &&
                    Unique8.IsTaken(__instance.CharacterID.Hash, __instance))
                {
                    var free = Unique8.FreeCharacters(__instance);
                    if (free.Count > 0)
                    {
                        // only move the list cursor; flag forces the real SetCharacterID on pick to respawn the model
                        __instance.CharacterID = free[0];
                        SetByRandom(__instance) = true;
                    }
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("UniqueLocation: " + e.Message); }
        }

        static void Postfix() => Unique8.Refresh();
    }

    [HarmonyPatch(typeof(CharacterSelector), nameof(CharacterSelector.SetCharacterID))]
    static class Patch_UniqueSetChar { static void Postfix() => Unique8.Refresh(); }

    [HarmonyPatch(typeof(CharacterSelector), nameof(CharacterSelector.Clean))]
    static class Patch_UniqueClean { static void Postfix() => Unique8.Refresh(); }

    [HarmonyPatch(typeof(CharacterSelector), nameof(CharacterSelector.SetEnabled))]
    static class Patch_UniqueEnabled { static void Postfix() => Unique8.Refresh(); }
}
