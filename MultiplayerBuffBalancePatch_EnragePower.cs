using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace MultiplayerBuffBalance
{
    [HarmonyPatch(typeof(EnragePower), "AfterCardPlayed")]
    internal static class MultiplayerBuffBalancePatch_EnragePower_AfterCardPlayed
    {
        internal class CounterData
        {
            public int Count = 0;
        }
        internal static readonly ConditionalWeakTable<EnragePower, CounterData> Counters
            = new();
        private static readonly MethodInfo InvokeDisplayAmountChangedMethod =
            AccessTools.Method(
                typeof(PowerModel),
                "InvokeDisplayAmountChanged");
        internal static CounterData GetCounter(EnragePower power)
        {
            return Counters.GetOrCreateValue(power);
        }
        internal static bool Prefix(
            EnragePower __instance,
            PlayerChoiceContext choiceContext,
            CardPlay cardPlay,
            ref Task __result)
        {
            if (cardPlay.Card.Type != CardType.Skill)
            {
                __result = Task.CompletedTask;
                return false;
            }
            CounterData data = GetCounter(__instance);
            data.Count++;
            InvokeDisplayAmountChangedMethod.Invoke(__instance, null);
            int playerCount =
            __instance.Owner.CombatState.Players.Count;
            if (data.Count >= playerCount)
            {
                data.Count -= playerCount;
                InvokeDisplayAmountChangedMethod.Invoke(__instance, null);
                return true;
            }
            __result = Task.CompletedTask;
            return false;
        }
    }
    [HarmonyPatch(typeof(PowerModel), "get_DisplayAmount")]
    internal static class MultiplayerBuffBalancePatch_EnragePower_DisplayAmount
    {
        internal static void Postfix(
            PowerModel __instance,
            ref int __result)
        {
            if (__instance is not EnragePower enragePower)
                return;
            __result =
                MultiplayerBuffBalancePatch_EnragePower_AfterCardPlayed
                    .GetCounter(enragePower)
                    .Count;
        }
    }
}
