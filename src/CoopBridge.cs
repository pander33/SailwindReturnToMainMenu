using System;
using System.Reflection;

namespace Sailwind.ReturnToMenu
{
    internal enum Route { Solo, Cooperative, IncompatibleCoop }
    internal static class CoopBridge
    {
        internal const string Guid = "com.sailwind.coop";
        internal const string Type = "SailwindCoop.Api.ReturnToTitleIntegration";
        internal static Route Select(bool installed, Type bridge)
        {
            if (!installed) return Route.Solo;
            if (bridge == null || !bridge.IsPublic) return Route.IncompatibleCoop;
            var enable=bridge.GetMethod("Enable", BindingFlags.Public|BindingFlags.Static|BindingFlags.DeclaredOnly,
                                        null, System.Type.EmptyTypes, null);
            if (enable == null || enable.ContainsGenericParameters || enable.ReturnType != typeof(bool))
                return Route.IncompatibleCoop;
            try { return (bool)enable.Invoke(null,null) ? Route.Cooperative : Route.IncompatibleCoop; }
            catch (Exception) { return Route.IncompatibleCoop; }
        }
    }
}