using System.Collections.Generic;
using HarmonyLib;

namespace ShopExpansion
{
    // 수족관 전용 급이기 용량 = 게임 급이기(40,000 kcal) x 5 (0.11.27).
    // 수조가 풀업 양식 기계 5대분(480칸, 물 5배)이라 같은 비율로 맞춘다.
    // 게임은 MachineFeedDispenser.MAX_KCAL(상수 40000)을 코드에 그대로 박아 쓰므로,
    // 그 숫자를 읽는 곳(넣기 한도, 툴팁 두 곳, 자동 도축기의 생선살 투입 한도)에서
    // 40000 대신 Cap(급이기)를 부르게 바꾼다. 게임 급이기는 그대로 40000.
    internal static class FeederCapacity
    {
        internal const int AquaMaxKcal = MachineFeedDispenser.MAX_KCAL * 5;

        public static int Cap(GameItem dispenser)
        {
            return dispenser != null && dispenser.identifier == ShopItems.AquaFeeder
                ? AquaMaxKcal : MachineFeedDispenser.MAX_KCAL;
        }

        // ldc.i4 40000 → ldarg.N(급이기) + call Cap
        internal static IEnumerable<CodeInstruction> Swap(IEnumerable<CodeInstruction> code, int argIndex)
        {
            var cap = AccessTools.Method(typeof(FeederCapacity), nameof(Cap));
            foreach (var ci in code)
            {
                if (ci.LoadsConstant(MachineFeedDispenser.MAX_KCAL))
                {
                    var load = CodeInstruction.LoadArgument(argIndex);
                    ci.opcode = load.opcode;   // 같은 명령을 바꿔 써서 라벨·블록을 그대로 둔다
                    ci.operand = load.operand;
                    yield return ci;
                    yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Call, cap);
                }
                else yield return ci;
            }
        }
    }

    // TryBlendItem(GameItem machine, GameItem foodItem): 넣기 한도
    [HarmonyPatch(typeof(MachineFeedDispenser), nameof(MachineFeedDispenser.TryBlendItem))]
    internal static class FeederCapBlendPatch
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code) => FeederCapacity.Swap(code, 0);
    }

    // CreateSlottedTooltip(RichTextBuilder builder, GameItem dispenser): "저장된 칼로리: x/40000"
    [HarmonyPatch(typeof(MachineFeedDispenser), nameof(MachineFeedDispenser.CreateSlottedTooltip))]
    internal static class FeederCapSlottedTooltipPatch
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code) => FeederCapacity.Swap(code, 1);
    }

    // CreateTooltip(RichTextBuilder builder, GameItem item)
    [HarmonyPatch(typeof(MachineFeedDispenser), nameof(MachineFeedDispenser.CreateTooltip))]
    internal static class FeederCapTooltipPatch
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code) => FeederCapacity.Swap(code, 1);
    }

    // MachineAutoButcher.TryButcherFish(GameItem fish, GameGridInventory tray, GameItem dispenser): 생선살을 급이기에 넣을 여유
    [HarmonyPatch(typeof(MachineAutoButcher), "TryButcherFish")]
    internal static class FeederCapButcherPatch
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code) => FeederCapacity.Swap(code, 2);
    }
}
