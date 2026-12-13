using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace SpeedRunners8
{
    // SpeedRunners 2: up to 8 local players (lobby, stage select, race HUD). Online play is left untouched.
    [BepInPlugin("sr8.players", "SpeedRunners8", "1.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        public const int MaxPlayers = 8;
        public static ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
            try
            {
                var h = new Harmony("sr8.players");
                h.PatchAll(typeof(Plugin).Assembly);
                Log.LogInfo("SpeedRunners8 loaded");
            }
            catch (Exception e) { Log.LogError(e); }
        }
    }
}
