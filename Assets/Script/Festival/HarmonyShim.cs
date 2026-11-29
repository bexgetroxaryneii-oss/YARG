using System;
using System.Linq;
using System.Reflection;

// The Festival skin was written as a Harmony mod. In the iOS port its hooks are direct calls,
// so these attributes only mark the code, and AccessTools is plain reflection (no runtime code
// generation, which IL2CPP does not have).
namespace HarmonyLib
{
    public enum MethodType
    {
        Normal,
        Getter,
        Setter,
        Constructor,
        StaticConstructor,
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    internal sealed class HarmonyPatch : Attribute
    {
        public HarmonyPatch() { }
        public HarmonyPatch(Type type, string method) { }
        public HarmonyPatch(Type type, string method, Type[] arguments) { }
        public HarmonyPatch(Type type, string method, MethodType methodType) { }
    }

    [AttributeUsage(AttributeTargets.Method)]
    internal sealed class HarmonyPrefix : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    internal sealed class HarmonyPostfix : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    internal sealed class HarmonyFinalizer : Attribute { }

    /// <summary>Reads a private field (a by-value stand-in for Harmony's ref accessor).</summary>
    internal delegate TField FieldRef<in TObject, out TField>(TObject instance);

    internal static class AccessTools
    {
        private const BindingFlags ALL = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;

        public static FieldInfo Field(Type type, string name)
        {
            for (var t = type; t != null; t = t.BaseType)
            {
                var field = t.GetField(name, ALL | BindingFlags.DeclaredOnly);
                if (field != null)
                {
                    return field;
                }
            }
            return null;
        }

        public static MethodInfo Method(Type type, string name, Type[] parameters = null, Type[] generics = null)
        {
            for (var t = type; t != null; t = t.BaseType)
            {
                var methods = t.GetMethods(ALL | BindingFlags.DeclaredOnly).Where(m => m.Name == name);
                if (parameters != null)
                {
                    methods = methods.Where(m => m.GetParameters().Select(p => p.ParameterType).SequenceEqual(parameters));
                }
                var method = methods.FirstOrDefault();
                if (method != null)
                {
                    return method;
                }
            }
            return null;
        }

        public static MethodInfo PropertyGetter(Type type, string name)
        {
            for (var t = type; t != null; t = t.BaseType)
            {
                var property = t.GetProperty(name, ALL | BindingFlags.DeclaredOnly);
                if (property != null)
                {
                    return property.GetGetMethod(true);
                }
            }
            return null;
        }

        public static Type TypeByName(string name)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = assembly.GetType(name, false);
                if (type != null)
                {
                    return type;
                }
            }
            return null;
        }

        public static FieldRef<TObject, TField> FieldRefAccess<TObject, TField>(string name)
        {
            var field = Field(typeof(TObject), name);
            return instance => field == null ? default : (TField) field.GetValue(instance);
        }
    }
}
