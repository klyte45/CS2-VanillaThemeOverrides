using BridgeWE;
using System;
using System.Reflection;

namespace VanillaThemeOverride.Psl
{
    public static class PslRegistration
    {
        public static void Register()
        {
            try
            {
                var asm = typeof(Mod).Assembly;
                if (!WEUpdateGroupBridge.RegisterUpdateGroupNamespace(asm, VtoUpdateGroups.Namespace))
                {
                    Mod.log.Warn($"PSL: failed to claim namespace 0x{VtoUpdateGroups.Namespace:X4}");
                    return;
                }

                WEUpdateGroupBridge.RegisterUpdateGroup(asm, VtoUpdateGroups.StreetPlateGeometry, VtoUpdateGroups.HexKey(VtoUpdateGroups.StreetPlateGeometry));
                WEUpdateGroupBridge.RegisterUpdateGroup(asm, VtoUpdateGroups.StreetAddressRange, VtoUpdateGroups.HexKey(VtoUpdateGroups.StreetAddressRange));
                WEUpdateGroupBridge.RegisterUpdateGroup(asm, VtoUpdateGroups.AbbreviationRules, VtoUpdateGroups.HexKey(VtoUpdateGroups.AbbreviationRules));

                RegisterFormulas(asm);
            }
            catch (NotImplementedException)
            {
                Mod.log.Warn("PSL: UpdateGroupBridge not patched (Write Everywhere too old?); skipping registration.");
            }
            catch (Exception ex)
            {
                Mod.log.Warn($"PSL: registration failed: {ex.Message}");
            }
        }

        public static void Refresh(params uint[] groups)
        {
            try { WEUpdateGroupBridge.RefreshGroup(groups); }
            catch (NotImplementedException) { /* WE too old */ }
        }

        private static void RegisterFormulas(Assembly assembly)
        {
            foreach (var type in assembly.GetTypes())
            {
                var cat = type.GetCustomAttribute<ModFormulaCategoryAttribute>();
                if (cat == null) continue;
                if (!WEUpdateGroupBridge.RegisterFormulaUtilityClass(type, cat.Category)) continue;

                foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    var formula = method.GetCustomAttribute<ModFormulaAttribute>();
                    if (formula == null) continue;
                    WEUpdateGroupBridge.RegisterFormulaRequiredUpdateGroups(method, formula.RequiredUpdateGroups ?? Array.Empty<uint>());
                }
            }
        }
    }
}
