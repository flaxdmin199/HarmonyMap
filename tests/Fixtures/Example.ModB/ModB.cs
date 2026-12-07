using System.Reflection;
using BepInEx;
using Game;
using HarmonyLib;

namespace Example.ModB;

[BepInPlugin("example.mod.b", "Example Mod B", "2.1.0")]
public sealed class Plugin { }

// Transpiler on the same overload as Mod A -> conflict.
[HarmonyPatch(typeof(Player), nameof(Player.TakeDamage), typeof(int))]
public static class PlayerDamageTranspiler
{
    [HarmonyTranspiler]
    public static IEnumerable<object> Transpiler(IEnumerable<object> instructions) => instructions;
}

// Split attributes: type on one, method name on another; patch kind inferred from method name.
[HarmonyPatch(typeof(Player))]
[HarmonyPatch(nameof(Player.Heal))]
public static class HealPatch
{
    public static void Prefix(Player __instance, int amount) { }
}

// Shared target with Mod A, but a plain postfix -> info only.
[HarmonyPatch(typeof(World), nameof(World.Save))]
public static class SavePostfix
{
    public static void Postfix(string path) { }
}

// Runtime target resolution.
[HarmonyPatch]
public static class DynamicPatch
{
    [HarmonyTargetMethod]
    public static MethodBase TargetMethod() => typeof(World).GetMethod(nameof(World.Tick))!;

    public static void Prefix() { }
}
