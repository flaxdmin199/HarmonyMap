// Minimal stand-in for HarmonyX / BepInEx attributes.
// Only attribute shapes matter: HarmonyMap reads metadata with Mono.Cecil and never loads the real libraries.

namespace HarmonyLib
{
    public enum MethodType { Normal, Getter, Setter, Constructor, StaticConstructor }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class HarmonyPatch : Attribute
    {
        public HarmonyPatch() { }
        public HarmonyPatch(Type declaringType) => DeclaringType = declaringType;
        public HarmonyPatch(string methodName) => MethodName = methodName;
        public HarmonyPatch(Type declaringType, string methodName)
        {
            DeclaringType = declaringType;
            MethodName = methodName;
        }
        public HarmonyPatch(Type declaringType, string methodName, params Type[] argumentTypes)
        {
            DeclaringType = declaringType;
            MethodName = methodName;
            ArgumentTypes = argumentTypes;
        }
        public HarmonyPatch(Type declaringType, MethodType methodType)
        {
            DeclaringType = declaringType;
            MethodType = methodType;
        }

        public Type? DeclaringType { get; }
        public string? MethodName { get; }
        public Type[]? ArgumentTypes { get; }
        public MethodType MethodType { get; }
    }

    [AttributeUsage(AttributeTargets.Method)] public sealed class HarmonyPrefix : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public sealed class HarmonyPostfix : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public sealed class HarmonyTranspiler : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public sealed class HarmonyFinalizer : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public sealed class HarmonyReversePatch : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public sealed class HarmonyTargetMethod : Attribute { }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class HarmonyBefore : Attribute
    {
        public HarmonyBefore(params string[] before) => Before = before;
        public string[] Before { get; }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class HarmonyAfter : Attribute
    {
        public HarmonyAfter(params string[] after) => After = after;
        public string[] After { get; }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class HarmonyPriority : Attribute
    {
        public HarmonyPriority(int priority) => Priority = priority;
        public int Priority { get; }
    }
}

namespace BepInEx
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Assembly)]
    public sealed class BepInPlugin : Attribute
    {
        public BepInPlugin(string guid, string name, string version)
        {
            GUID = guid;
            Name = name;
            Version = version;
        }

        public string GUID { get; }
        public string Name { get; }
        public string Version { get; }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Assembly, AllowMultiple = true)]
    public sealed class BepInDependency : Attribute
    {
        public BepInDependency(string dependencyGuid, string? minimumVersion = null)
        {
            DependencyGUID = dependencyGuid;
            MinimumVersion = minimumVersion;
        }

        public string DependencyGUID { get; }
        public string? MinimumVersion { get; }
    }
}
