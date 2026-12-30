#if B99_ALL_STANDARD
using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using UnityModManagerNet;

namespace RearrangedS282
{
    // The 2-6-4T wears the S282's own materials, so the game's paints work on it as they are. Skin Manager files
    // skins and material names by vehicle ID, and read this vehicle's before TankVehicle had composed it. Give it
    // the S282's entries under this ID as well. Reflection keeps Skin Manager optional.
    internal static class TankPaint
    {
        private const string Native = "LocoS282A";
        private static FieldInfo skins, madeFor, isDefault;

        internal static void ShareSkins(Harmony harmony)
        {
            if (UnityModManager.FindMod("SkinManagerMod")?.Active != true) return;
            try
            {
                var theme = AccessTools.TypeByName("SkinManagerMod.CustomPaintTheme");
                var provider = theme.Assembly.GetType("SkinManagerMod.SkinProvider", true);
                var data = theme.Assembly.GetType("SkinManagerMod.CarMaterialData", true);
                var skin = theme.Assembly.GetType("SkinManagerMod.Skin", true);
                skins = Need(AccessTools.Field(theme, "_skins"), "_skins");
                madeFor = Need(AccessTools.Field(skin, "LiveryId"), "LiveryId");
                isDefault = Need(AccessTools.Field(skin, "IsDefault"), "IsDefault");

                var materials = (IDictionary)Need(AccessTools.Field(data, "_liveryToMaterialsMap"), "_liveryToMaterialsMap").GetValue(null);
                materials[TankVehicle.Id] = materials[Native] ?? throw new InvalidOperationException("Skin Manager has no S282 materials.");
                // Now that the vehicle has its paint components, the standard paints count for it too.
                Need(AccessTools.Method(provider, "UpdateThemeableLiveries"), "UpdateThemeableLiveries").Invoke(null, null);

                // Skins can be switched on, off or reloaded later.
                var follow = new HarmonyMethod(typeof(TankPaint), nameof(Follow));
                harmony.Patch(Need(AccessTools.Method(theme, "AddSkin"), "AddSkin"), postfix: follow);
                harmony.Patch(Need(AccessTools.Method(theme, "RemoveSkin", new[] { typeof(string) }), "RemoveSkin"), postfix: follow);
                int count = 0;
                foreach (var each in (IEnumerable)Need(AccessTools.Property(provider, "AllThemes"), "AllThemes").GetValue(null))
                    if (Share(each)) count++;
                Main.Logger?.Log($"2-6-4T takes the S282's Skin Manager paints ({count}).");
            }
            catch (Exception error)
            {
                Main.Logger?.Warning("The 2-6-4T cannot use the S282's Skin Manager skins: " + error.GetBaseException().Message);
            }
        }
        private static T Need<T>(T member, string name) where T : class =>
            member ?? throw new MissingMemberException("Skin Manager has no " + name + ".");

        private static void Follow(object __instance) => Share(__instance);

        // A skin made for the 2-6-4T itself keeps its place.
        private static bool Share(object theme)
        {
            var list = (IDictionary)skins.GetValue(theme);
            var own = list[TankVehicle.Id];
            if (own != null && (string)madeFor.GetValue(own) == TankVehicle.Id && !(bool)isDefault.GetValue(own)) return false;
            var stock = list[Native];
            if (stock != null) list[TankVehicle.Id] = stock;
            else if (own != null && (string)madeFor.GetValue(own) == Native) list.Remove(TankVehicle.Id);
            return stock != null;
        }
    }
}
#endif
