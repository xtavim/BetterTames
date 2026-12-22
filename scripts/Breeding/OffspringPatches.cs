using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace BetterTames.Scripts.Breeding
{
    [HarmonyPatch]
    public static class OffspringPatches
    {
        // Skips births as well as love points, so a tame that was already pregnant waits until it stays.
        [HarmonyPrefix, HarmonyPatch(typeof(Procreation), "Procreate")]
        private static bool Procreation_Procreate_FollowingPrefix(Procreation __instance)
        {
            return !Offspring.PausedByFollowing(__instance);
        }

        // A paused follower doesn't count as a partner for the tames it walks past either.
        [HarmonyPostfix, HarmonyPatch(typeof(Procreation), "ReadyForProcreation")]
        private static void Procreation_ReadyForProcreation_Postfix(Procreation __instance, ref bool __result)
        {
            if (__result && Offspring.PausedByFollowing(__instance)) __result = false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Procreation), "Procreate")]
        private static void Procreation_Procreate_Prefix(Procreation __instance)
        {
            Offspring.BeginProcreate(__instance);
        }

        // A finalizer, not a postfix, so the marker is cleared even if Procreate throws.
        [HarmonyFinalizer, HarmonyPatch(typeof(Procreation), "Procreate")]
        private static void Procreation_Procreate_Finalizer()
        {
            Offspring.EndProcreate();
        }

        // The only quality this sets is that of the egg. Patching SetQuality itself would also catch the egg loading.
        [HarmonyTranspiler, HarmonyPatch(typeof(Procreation), "Procreate")]
        private static IEnumerable<CodeInstruction> Procreation_Procreate_Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var setQuality = AccessTools.Method(typeof(ItemDrop), nameof(ItemDrop.SetQuality));
            foreach (var instruction in instructions)
            {
                if (instruction.Calls(setQuality))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = AccessTools.Method(typeof(Offspring), nameof(Offspring.LayEgg));
                }
                yield return instruction;
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Character), "SetLevel")]
        private static void Character_SetLevel_Prefix(Character __instance, ref int level)
        {
            Offspring.AdjustNewbornLevel(__instance, ref level);
        }
    }
}
