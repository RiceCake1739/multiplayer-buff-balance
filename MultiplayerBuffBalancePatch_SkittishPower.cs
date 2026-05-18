using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands.Builders;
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

namespace MultiplayerBuffBalance
{
    [HarmonyPatch(typeof(AbstractModel), "AfterDamageReceived")]
    internal static class MultiplayerBuffBalancePatch_SkittishPower_AfterDamageReceived
    {
        internal class CounterData
        {
            public int Count = 0;
            public bool IsTriggered = false;
        }
        internal static readonly ConditionalWeakTable<SkittishPower, CounterData> Counters
            = new();
        private static readonly MethodInfo InvokeDisplayAmountChangedMethod =
            AccessTools.Method(
                typeof(PowerModel),
                "InvokeDisplayAmountChanged");
        internal static CounterData GetCounter(SkittishPower power)
        {
            return Counters.GetOrCreateValue(power);
        }
        internal static bool Prefix(
            AbstractModel __instance,
            PlayerChoiceContext choiceContext,
            Creature target,
            DamageResult result,
            ValueProp props,
            Creature? dealer,
            CardModel? cardSource,
            ref Task __result)
        {
            if (__instance is not SkittishPower)
                return true;
            CounterData data = GetCounter((SkittishPower)__instance);
            if (target != ((SkittishPower)__instance).Owner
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
                ((SkittishPower)__instance).Owner.CombatState.Players.Count;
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
    [HarmonyPatch(typeof(SkittishPower), "AfterAttack")]
    internal static class MultiplayerBuffBalancePatch_SkittishPower_AfterAttack
    {
        internal static bool Prefix(
            SkittishPower __instance,
            AttackCommand command,
            ref Task __result)
        {
            bool IsTriggered = MultiplayerBuffBalancePatch_SkittishPower_AfterDamageReceived.GetCounter(__instance).IsTriggered;
            if (!IsTriggered)
            {
                __result = Task.CompletedTask;
                return false;
            }
            return true;
        }
    }
    [HarmonyPatch(typeof(PowerModel), "get_DisplayAmount")]
    internal static class MultiplayerBuffBalancePatch_SkittishPower_DisplayAmount
    {
        internal static void Postfix(
            PowerModel __instance,
            ref int __result)
        {
            if (__instance is not SkittishPower skittishPower)
                return;
            __result =
                MultiplayerBuffBalancePatch_SkittishPower_AfterDamageReceived
                    .GetCounter(skittishPower)
                    .Count;
        }
    }
    [HarmonyPatch(typeof(SkittishPower), "AfterTurnEnd")]
    internal static class MultiplayerBuffBalancePatch_SkittishPower_AfterTurnEnd
    {
        private static readonly MethodInfo InvokeDisplayAmountChangedMethod =
            AccessTools.Method(
                typeof(PowerModel),
                "InvokeDisplayAmountChanged");
        internal static bool Prefix(
            SkittishPower __instance,
            PlayerChoiceContext choiceContext, 
            CombatSide side,
            ref Task __result)
        {
            if (side != __instance.Owner.Side)
            {
                MultiplayerBuffBalancePatch_SkittishPower_AfterDamageReceived.GetCounter(__instance).Count = 0;
                MultiplayerBuffBalancePatch_SkittishPower_AfterDamageReceived.GetCounter(__instance).IsTriggered = false;
                InvokeDisplayAmountChangedMethod.Invoke(__instance, null);
            }
            return true;
        }
    }
}
