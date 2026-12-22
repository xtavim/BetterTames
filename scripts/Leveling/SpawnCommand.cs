using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace BetterTames.Scripts.Leveling
{
    // The spawn command stops at 8 stars whatever is asked for. This makes it stop at Max Stars instead.
    [HarmonyPatch]
    public static class SpawnCommand
    {
        private const int GameMaxLevel = 9;
        private const int GameMaxQuality = 4;

        // It's a function inside the command, so only part of its name is known.
        private static readonly MethodBase? Spawn = typeof(Terminal).GetNestedTypes(AccessTools.all)
            .Append(typeof(Terminal))
            .SelectMany(type => type.GetMethods(AccessTools.all))
            .FirstOrDefault(method => method.Name.Contains("g__spawn|"));

        private static bool Prepare()
        {
            if (Spawn == null) Plugin.Logger.LogWarning("The spawn command has changed, so it won't follow Max Stars");
            return Spawn != null;
        }

        private static MethodBase? TargetMethod() => Spawn;

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var min = AccessTools.Method(typeof(Mathf), nameof(Mathf.Min), new[] { typeof(int), typeof(int) });
            var code = instructions.ToList();
            var limit = code.FindIndex(i => i.LoadsConstant(GameMaxLevel));
            if (limit < 0 || !code[limit + 1].Calls(min)) return code;

            code[limit].opcode = OpCodes.Call;
            code[limit].operand = AccessTools.PropertyGetter(typeof(Leveling), nameof(Leveling.MaxLevel));

            // After the first creature the game lowers the level to the highest an item can have, for the rest of
            // them too. Items were already limited before this.
            var lower = code.FindIndex(limit, i => i.LoadsConstant(GameMaxQuality));
            if (lower >= 0)
            {
                code[lower].opcode = OpCodes.Ldc_I4;
                code[lower].operand = int.MaxValue;
            }
            return code;
        }
    }
}
