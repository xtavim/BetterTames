using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace BetterTames.Scripts.Leveling
{
    [HarmonyPatch]
    public static class LevelingPatches
    {
        [HarmonyPostfix, HarmonyPatch(typeof(Tameable), "Awake")]
        private static void Tameable_Awake_Postfix(Tameable __instance)
        {
            Leveling.Register(__instance);
        }

        // Before the death, because afterwards the creature's data is gone.
        [HarmonyPrefix, HarmonyPatch(typeof(Character), nameof(Character.OnDeath))]
        private static void Character_OnDeath_Prefix(Character __instance)
        {
            Leveling.OnDeath(__instance);
            CorpseLooks.BeginDeath(__instance);
        }

        [HarmonyFinalizer, HarmonyPatch(typeof(Character), nameof(Character.OnDeath))]
        private static void Character_OnDeath_Finalizer()
        {
            CorpseLooks.EndDeath();
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Ragdoll), "Awake")]
        private static void Ragdoll_Awake_Postfix(Ragdoll __instance)
        {
            CorpseLooks.OnAwake(__instance);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Ragdoll), nameof(Ragdoll.Setup))]
        private static void Ragdoll_Setup_Postfix(Ragdoll __instance)
        {
            CorpseLooks.OnSetup(__instance);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(LevelEffects), nameof(LevelEffects.GetColorChanges))]
        private static void LevelEffects_GetColorChanges_Postfix(LevelEffects __instance, ref float hue, ref float saturation, ref float value)
        {
            StarLooks.OnGetColorChanges(__instance, ref hue, ref saturation, ref value);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Character), "Awake")]
        private static void Character_Awake_Postfix(Character __instance)
        {
            StarLooks.AddTo(__instance);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(LevelEffects), nameof(LevelEffects.SetupLevelVisualization))]
        private static void LevelEffects_SetupLevelVisualization_Prefix(LevelEffects __instance, ref int level)
        {
            StarLooks.BeforeLook(__instance, ref level);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(LevelEffects), nameof(LevelEffects.SetupLevelVisualization))]
        private static void LevelEffects_SetupLevelVisualization_Postfix(LevelEffects __instance)
        {
            StarLooks.AfterLook(__instance);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(EnemyHud), "UpdateHuds")]
        private static void EnemyHud_UpdateHuds_Postfix(EnemyHud __instance)
        {
            StarIcons.Update(__instance);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Attack), "GetLevelDamageFactor")]
        private static void Attack_GetLevelDamageFactor_Postfix(Humanoid ___m_character, ref float __result)
        {
            __result = Leveling.DamageFactor(___m_character, __result);
        }

        // The loot is worked out from the level in the middle of this method, and nothing else there uses it.
        [HarmonyTranspiler, HarmonyPatch(typeof(CharacterDrop), nameof(CharacterDrop.GenerateDropList))]
        private static IEnumerable<CodeInstruction> CharacterDrop_GenerateDropList_Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var getLevel = AccessTools.Method(typeof(Character), nameof(Character.GetLevel));
            foreach (var instruction in instructions)
            {
                if (instruction.Calls(getLevel))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = AccessTools.Method(typeof(Leveling), nameof(Leveling.LootLevel));
                }
                yield return instruction;
            }
        }
    }
}
