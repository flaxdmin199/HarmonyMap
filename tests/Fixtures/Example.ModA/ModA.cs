using BepInEx;
using Game;
using HarmonyLib;

namespace Example.ModA;

[BepInPlugin("example.mod.a", "Example Mod A", "1.0.0")]
public sealed class Plugin { }

// Class-level target, explicit prefix/postfix attributes, priority.
[HarmonyPatch(typeof(Player), nameof(Player.TakeDamage), typeof(int))]
public static class PlayerDamagePatch
{
    [HarmonyPrefix]
    [HarmonyPriority(200)]
    public static bool Prefix(Player __instance, int amount) => true;

    [HarmonyPostfix]
    public static void Postfix(Player __instance, int amount) { }
}

// Method-level target without a class attribute.
public static class WorldPatch
{
    [HarmonyPatch(typeof(World), nameof(World.Tick))]
    [HarmonyPostfix]
    public static void AfterTick() { }
}

// Ordering metadata.
[HarmonyPatch(typeof(World), nameof(World.Save))]
[HarmonyAfter("example.mod.b")]
public static class SavePatch
{
    public static void Prefix(string path) { }
}
