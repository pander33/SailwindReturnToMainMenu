using System;
using System.Reflection;

namespace Sailwind.ReturnToMenu
{
    internal static class SteamBuilds
    {
        private static readonly Guid Steam103 = new Guid("4faf6eb3-f8f7-4713-af9c-79463d20a494");
        private static readonly Guid Steam104 = new Guid("29728ed1-14bb-4b0b-b0e3-692350a8edfd");

        // Test the assembly identity, not a marketing version. 1.0.4 added a disembark
        // guard which belongs to the old world, not to the next voyage.
        internal static bool Supports(Guid assemblyId, FieldInfo bedExit)
        {
            if (assemblyId == Steam103) return bedExit == null;
            return assemblyId == Steam104 && bedExit != null && bedExit.IsStatic &&
                   !bedExit.IsInitOnly && !bedExit.IsLiteral && bedExit.FieldType == typeof(bool);
        }

        // Do not statically reference the new field: the same DLL also runs on 1.0.3.
        internal static void ClearBedExit(FieldInfo bedExit) => bedExit?.SetValue(null, false);
    }
}
