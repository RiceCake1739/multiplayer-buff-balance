using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace MultiplayerBuffBalance
{
    [HarmonyPatch(typeof(CurlUpPower), "AfterDamageReceived")]
    internal static class MultiplayerBuffBalancePatch_CurlUpPower_AfterDamageReceived
    {
        internal class CounterData
        {
            public int Count = 0;
            public bool IsTriggered = false;
        }
        internal static readonly ConditionalWeakTable<CurlUpPower, CounterData> Counters
            = new();
        private static readonly MethodInfo InvokeDisplayAmountChangedMethod =
            AccessTools.Method(
                typeof(PowerModel),
                "InvokeDisplayAmountChanged");
        internal static CounterData GetCounter(CurlUpPower power)
        {
            return Counters.GetOrCreateValue(power);
        }
        internal static bool Prefix(
            CurlUpPower __instance,
            PlayerChoiceContext choiceContext,
            Creature target,
            DamageResult _,
            ValueProp props,
            Creature? dealer,
            CardModel? cardSource,
            ref Task __result)
        {
            CounterData data = GetCounter(__instance);
            if (target != __instance.Owner
                || !props.IsPoweredAttack()
                || cardSource == null)
            {
                __result = Task.CompletedTask;
                return false;
            }
            if (data.IsTriggered == false)
            {
                data.Count++;
                InvokeDisplayAmountChangedMethod.Invoke(__instance, null);
                int playerCount =
                __instance.Owner.CombatState.Players.Count;
                if (data.Count >= playerCount)
                {
                    data.Count -= playerCount;
                    InvokeDisplayAmountChangedMethod.Invoke(__instance, null);
                    data.IsTriggered = true;
                    return true;
                }
            }
            __result = Task.CompletedTask;
            return false;
        }
    }
    [HarmonyPatch(typeof(PowerModel), "get_DisplayAmount")]
    internal static class MultiplayerBuffBalancePatch_CurlUpPower_DisplayAmount
    {
        internal static void Postfix(
            PowerModel __instance,
            ref int __result)
        {
            if (__instance is not CurlUpPower curlUpPower)
                return;
            __result =
                MultiplayerBuffBalancePatch_CurlUpPower_AfterDamageReceived
                    .GetCounter(curlUpPower)
                    .Count;
        }
    }
}
