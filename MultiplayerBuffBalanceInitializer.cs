using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;


namespace MultiplayerBuffBalance
{
    [ModInitializer(nameof(Initialize))]
    public static class MultiplayerBuffBalanceInitializer
    {
        public static void Initialize()
        {
            new Harmony("MultiplayerBuffBalance").PatchAll();
            Log.Info("MultiplayerBuffBalanceMod Loaded");
        }
    }
}
