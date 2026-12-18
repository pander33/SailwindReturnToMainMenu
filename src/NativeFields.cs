using System.Reflection;

namespace Sailwind.ReturnToMenu
{
    internal static class NativeFields
    {
        internal static bool WritableStatic<T>(FieldInfo field) =>
            field != null && field.IsStatic && !field.IsInitOnly && !field.IsLiteral &&
            field.FieldType == typeof(T);

        // Sailwind 1.0.4 added a disembark guard. Builds without it need no reset.
        internal static bool CompatibleBedExit(FieldInfo field) => field == null || WritableStatic<bool>(field);

        internal static void ClearBedExit(FieldInfo bedExit) => bedExit?.SetValue(null, false);
    }
}
