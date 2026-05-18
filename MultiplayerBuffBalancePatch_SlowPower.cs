using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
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
    [HarmonyPatch(typeof(SlowPower), "AfterCardPlayed")]
    internal static class MultiplayerBuffBalancePatch_SlowPower_AfterCardPlayed
    {
        internal class CounterData
        {
            public int Count = 0;
        }
        internal static readonly ConditionalWeakTable<SlowPower, CounterData> Counters
            = new();
        internal static CounterData GetCounter(SlowPower power)
        {
            return Counters.GetOrCreateValue(power);
        }
        internal static bool Prefix(
            SlowPower __instance,
            PlayerChoiceContext choiceContext,
            CardPlay cardPlay,
            ref Task __result)
        {
            CounterData data = GetCounter(__instance);
            data.Count++;
            int playerCount =
            __instance.Owner.CombatState.Players.Count;
            if (data.Count >= playerCount)
            {
                data.Count -= playerCount;
                return true;
            }
            __result = Task.CompletedTask;
            return false;
        }
    }
    [HarmonyPatch(typeof(SlowPower), "AfterSideTurnStart")]
    internal static class MultiplayerBuffBalancePatch_SlowPower_AfterSideTurnStart
    {
        internal static bool Prefix(
            SlowPower __instance,
            CombatSide side, 
            CombatState combatState,
            ref Task __result)
        {
            if (side == __instance.Owner.Side)
            {
                MultiplayerBuffBalancePatch_SlowPower_AfterCardPlayed.GetCounter(__instance).Count = 0;
            }
            return true;
        }
    }
}