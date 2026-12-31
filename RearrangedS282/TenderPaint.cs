#if B99_ALL_STANDARD
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using DV;
using DV.Customization.Paint;
using DV.ThingTypes;
using HarmonyLib;
using UnityEngine;

namespace RearrangedS282
{
    internal static class TenderPaint
    {
        private static bool reportedFailure, reportedPanel;
        private static bool matching;
        private static SkinManagerApi skinManager;

        internal static void Register(Harmony harmony)
        {
            harmony.CreateClassProcessor(typeof(CoupledPair)).Patch();
            harmony.CreateClassProcessor(typeof(ExteriorPaintChange)).Patch();
        }

        // The stock tender's paint that goes with the locomotive's own, for bodywork made here. Null when the
        // locomotive wears something this theme does not account for (another mod, or the exploded body).
        internal static Material NativePanel(TrainCar loco, Material body) =>
            Stock(loco, out var tender, out var locoBody, out var tenderBody) ? NativePanel(loco, body, tender, locoBody, tenderBody) : null;

        private static bool Stock(TrainCar loco, out TrainCarLivery tender, out Material locoBody, out Material tenderBody)
        {
            tender = null; locoBody = tenderBody = null;
            var types = Globals.G?.Types;
            if (loco == null || loco.isExploded || types == null || !types.TryGetLivery(BodyLengthTender.RegularLivery, out tender)) return false;
            tenderBody = tender.prefab?.transform.Find("LocoS282B_Body/LOD0/s282_tender")?.GetComponent<Renderer>()?.sharedMaterial;
            locoBody = loco.carLivery?.prefab?.transform.Find("LocoS282A_Body/Static_LOD0/s282_locomotive_body")?.GetComponent<Renderer>()?.sharedMaterial;
            return locoBody != null && tenderBody != null;
        }

        private static Material NativePanel(TrainCar loco, Material body, TrainCarLivery tender, Material locoBody, Material tenderBody)
        {
            // Resolve the locomotive's own theme. A mismatched coupled tender,
            // or a skin supplied outside the native theme, must not recolour it.
            var theme = loco.PaintExterior?.CurrentTheme;
            var locoPaint = theme != null && theme.TryGetSubstitute(locoBody, out var own) && own.substitute != null
                ? own.substitute : locoBody;
            if (body != locoPaint) return null;
            if (theme != null && theme.Allows(tender) && theme.TryGetSubstitute(tenderBody, out var paint) && paint.substitute != null)
                return paint.substitute;
            return locoPaint == locoBody ? tenderBody : null;
        }

        // The same, and Skin Manager's skins as well. Skin Manager gives each renderer its own copy of the stock
        // material, so a skin's tender paint is a new material that the caller destroys.
        internal static Material Panel(TrainCar loco, Material body, out bool owned)
        {
            owned = false;
            if (!Stock(loco, out var tender, out var locoBody, out var tenderBody)) return null;
            var native = NativePanel(loco, body, tender, locoBody, tenderBody);
            if (native != null) return native;
            var theme = loco.PaintExterior?.CurrentTheme;
            if (theme == null || body.name.Replace(" (Instance)", "") != locoBody.name ||
                UnityModManagerNet.UnityModManager.FindMod("SkinManagerMod")?.Active != true) return null;
            try
            {
                var custom = AccessTools.TypeByName("SkinManagerMod.CustomPaintTheme");
                var made = custom == null ? null : (skinManager ??= new SkinManagerApi(custom)).Panel(theme, loco.carLivery.id, locoBody, tenderBody);
                owned = made != null;
                return made;
            }
            catch (Exception e)
            {
                if (!reportedPanel) Main.Logger?.Warning($"Tender paint for {loco.ID}'s tanks: {e.GetBaseException().Message}");
                reportedPanel = true;
                return null;
            }
        }

        private static bool IsCustomTender(TrainCar car) =>
            car?.carLivery?.id is BodyLengthTender.ShortLivery or BodyLengthTender.LongLivery;

        private static void Match(TrainCar loco, TrainCar tender)
        {
            var theme = loco.PaintExterior?.CurrentTheme;
            if (matching || theme == null) return;
            matching = true;
            try
            {
                // Skin Manager can assign the tender's own paint after the native
                // coupling. Use the actual locomotive's theme on either callback.
                var previous = tender.PaintExterior?.CurrentTheme;
                if (tender.PaintExterior == null) AddNativePaint(tender);
                if (SkinManagerApi.IsCustomTheme(theme))
                {
                    (skinManager ??= new SkinManagerApi(theme.GetType())).Apply(loco, tender, theme);
                }
                else if (previous != theme) tender.PaintExterior.CurrentTheme = theme;
                var applied = tender.PaintExterior.CurrentTheme;
                if (applied != previous)
                    Main.Logger?.Log($"Matched S282 tender {tender.ID} ({tender.carLivery.id}) to {loco.ID}: '{theme.name}' -> '{applied?.name}'.");
            }
            catch (Exception e)
            {
                if (reportedFailure) return;
                reportedFailure = true;
                Main.Logger?.Warning($"Matching S282 tender {tender.ID} to {loco.ID}: {e.GetBaseException().Message}");
            }
            finally { matching = false; }
        }

        private static void AddNativePaint(TrainCar tender)
        {
            // CCL replaces our placeholders with the stock materials at import.
            // The game applies its own substitutions through these material slots.
            var shipped = new[] { "LocoS282B_Body", "LocoS282A_Interior", "bogie2" };
            var sets = tender.GetComponentsInChildren<MeshRenderer>(true)
                .SelectMany(r => r.sharedMaterials.Select((m, i) => (Material: m, Slot: new TrainCarPaint.RendererMaterialReplacement(r, i))))
                .Where(entry => entry.Material != null && shipped.Contains(entry.Material.name))
                .GroupBy(entry => entry.Material)
                .Select(group =>
                {
                    var set = new TrainCarPaint.MaterialSet { renderers = group.Select(entry => entry.Slot).ToArray() };
                    AccessTools.Field(typeof(TrainCarPaint.MaterialSet), "originalMaterial").SetValue(set, group.Key);
                    return set;
                }).ToArray();
            var paint = tender.gameObject.AddComponent<TrainCarPaint>();
            AccessTools.Field(typeof(TrainCarPaint), "sets").SetValue(paint, sets);
            tender.PaintExterior = paint;
        }

        [HarmonyPatch(typeof(Coupler), nameof(Coupler.CoupleTo))]
        private static class CoupledPair
        {
            private static void Postfix(Coupler __instance, Coupler other, TrainCar __result)
            {
                if (__result == null) return;
                if (BodyLengthTender.IsSupportedTender(other.train)) MatchCoupledTender(__instance.train);
                else if (BodyLengthTender.IsSupportedTender(__instance.train)) MatchCoupledTender(other.train);
            }
        }

        private static void MatchCoupledTender(TrainCar loco)
        {
            if (!S282Target.IsCanonical(loco)) return;
            var rear = loco.rearCoupler;
            var front = rear?.coupledTo;
            if (front != null && front.coupledTo == rear && BodyLengthTender.IsSupportedTender(front.train) &&
                front == front.train.frontCoupler)
                Match(loco, front.train);
        }

        [HarmonyPatch(typeof(TrainCarPaint), nameof(TrainCarPaint.CurrentTheme), MethodType.Setter)]
        private static class ExteriorPaintChange
        {
            private static void Postfix(TrainCarPaint __instance)
            {
                if (matching) return;
                var car = __instance.GetComponent<TrainCar>();
                if (car == null || car.PaintExterior != __instance) return;
                var loco = BodyLengthTender.IsSupportedTender(car) ? car.frontCoupler?.coupledTo?.train : car;
                MatchCoupledTender(loco);
            }
        }

        // Skin packs often name the loco and tender halves differently ("S282BlackClean" /
        // "TenderBlackClean"), and Skin Manager only pairs by exact theme name. Compare names with the
        // vehicle words removed; a single stock-tender skin with the same remainder is the pair.
        private static readonly string[] VehicleWords = { "locos282a", "locos282b", "s282a", "s282b", "s282", "282a", "282b", "282", "locomotive", "loco", "tender", "engine" };
        internal static string SkinStem(string name)
        {
            var stem = new string((name ?? "").ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
            foreach (var word in VehicleWords) stem = stem.Replace(word, "");
            return stem;
        }

        // Skin Manager keys texture sets by livery ID. Reuse the stock tender's
        // coordinates, textures and base theme through its existing skin API.
        // Reflection keeps Skin Manager optional for the standard game themes.
        private sealed class SkinManagerApi
        {
            private readonly MethodInfo findSkin, skinsForType, defaultSkin, primerSkin, supports, addSkin, themeType, getBaseTheme, applySkin, updateTheme, carData, wear, getTheme, hasTexture;
            private readonly FieldInfo textureList, baseTheme, themeSkins;
            private readonly object exterior;

            internal static bool IsCustomTheme(PaintTheme theme) =>
                theme.GetType().FullName == "SkinManagerMod.CustomPaintTheme";

            internal SkinManagerApi(Type customTheme)
            {
                var api = customTheme.Assembly;
                var provider = api.GetType("SkinManagerMod.SkinProvider", true);
                var manager = api.GetType("SkinManagerMod.SkinManager", true);
                var skin = api.GetType("SkinManagerMod.Skin", true);
                var area = api.GetType("SkinManagerMod.PaintArea", true);
                findSkin = provider.GetMethod("FindSkinByName", new[] { typeof(string), typeof(string) });
                themeType = provider.GetMethod("GetThemeTypeByName");
                getBaseTheme = provider.GetMethod("GetBaseTheme");
                skinsForType = provider.GetMethod("GetSkinsForType", new[] { typeof(string), typeof(bool), typeof(bool) });
                defaultSkin = skin.GetMethod("Default");
                primerSkin = skin.GetMethod("Primer");
                baseTheme = skin.GetField("BaseTheme");
                textureList = skin.GetField("SkinTextures");
                supports = customTheme.GetMethod("SupportsVehicle", new[] { typeof(string) });
                addSkin = customTheme.GetMethod("AddSkin");
                applySkin = manager.GetMethod("ApplySkin", new[] { typeof(TrainCar), customTheme, area });
                updateTheme = AccessTools.Method(typeof(TrainCarPaint), "UpdateTheme");
                exterior = Enum.Parse(area, "Exterior");
                themeSkins = AccessTools.Field(customTheme, "_skins");
                hasTexture = skin.GetMethod("ContainsTexture", new[] { typeof(string) });
                getTheme = provider.GetMethod("GetTheme", new[] { typeof(string) });
                carData = AccessTools.Method(api.GetType("SkinManagerMod.CarMaterialData", true), "GetDataForCar");
                wear = AccessTools.Method(api.GetType("SkinManagerMod.TextureUtility", true), "ApplyTexturesToMaterial");
            }

            // The tender half of a skin on a copy of the stock tender material, or null if the skin has none.
            internal Material Panel(PaintTheme theme, string locoLivery, Material locoBody, Material tenderBody)
            {
                if (themeSkins == null || getTheme == null || carData == null || wear == null || hasTexture == null)
                    throw new MissingMethodException("Skin Manager's paint methods have changed.");
                // Each theme lists its skin for every vehicle it paints, the standard paints included.
                object Find(PaintTheme from, string id) => from == null ? null : ((IDictionary)themeSkins.GetValue(from))[id];
                var worn = IsCustomTheme(theme) ? theme : (PaintTheme)getTheme.Invoke(null, new object[] { theme.name });
                var skin = Find(worn, BodyLengthTender.RegularLivery) ?? Find(PairedTenderTheme(theme.name), BodyLengthTender.RegularLivery);
                if (skin == null)
                {
                    // A skin for the cab or gauges alone leaves the body in standard paint; so is the tender's.
                    var own = Find(worn, locoLivery);
                    if (own == null || (bool)hasTexture.Invoke(own, new object[] { locoBody.mainTexture.name })) return null;
                    skin = defaultSkin.Invoke(null, new[] { BodyLengthTender.RegularLivery, baseTheme.GetValue(own) });
                }
                var copy = new Material(tenderBody);
                try { wear.Invoke(null, new[] { copy, skin, carData.Invoke(null, new object[] { BodyLengthTender.RegularLivery }) }); }
                catch { UnityEngine.Object.Destroy(copy); throw; }
                return copy;
            }

            private PaintTheme PairedTenderTheme(string locoSkin)
            {
                string stem = SkinStem(locoSkin);
                if (stem.Length == 0) return null;
                var matches = ((IEnumerable)skinsForType.Invoke(null, new object[] { BodyLengthTender.RegularLivery, false, false }))
                    .Cast<PaintTheme>().Where(t => t.name != locoSkin && SkinStem(t.name) == stem).ToList();
                if (matches.Count != 1) return null;
                return matches[0];
            }

            internal void Apply(TrainCar loco, TrainCar tender, PaintTheme theme)
            {
                string id = tender.carLivery.id;
                bool added = false;
                if (!(bool)supports.Invoke(theme, new object[] { id }))
                {
                    var stock = findSkin.Invoke(null, new object[] { BodyLengthTender.RegularLivery, theme.name });
                    var paired = stock == null ? PairedTenderTheme(theme.name) : null;
                    if (paired != null)
                        stock = findSkin.Invoke(null, new object[] { BodyLengthTender.RegularLivery, paired.name });
                    var source = stock ?? findSkin.Invoke(null, new object[] { loco.carLivery.id, theme.name });
                    var basis = source == null ? themeType.Invoke(null, new object[] { theme.name }) : baseTheme.GetValue(source);
                    if (basis == null)
                    {
                        Main.Logger?.Warning($"S282 tender paint: Skin Manager has no base theme for '{theme.name}'; the tender keeps its current paint.");
                        return;
                    }
                    if (IsCustomTender(tender))
                    {
                        var factory = theme.IsStrippedSurface || basis.ToString() == "Primer" ? primerSkin : defaultSkin;
                        var skin = factory.Invoke(null, new[] { id, basis });
                        if (stock != null)
                        {
                            var textures = (IList)textureList.GetValue(skin);
                            foreach (object texture in (IList)textureList.GetValue(stock)) textures.Add(texture);
                        }
                        addSkin.Invoke(theme, new[] { skin });
                        added = true;
                    }
                    else
                    {
                        theme = paired ?? (PaintTheme)getBaseTheme.Invoke(null, new[] { basis });
                    }
                }
                if (added && tender.PaintExterior.CurrentTheme == theme)
                    updateTheme.Invoke(tender.PaintExterior, null);
                else if (tender.PaintExterior.CurrentTheme != theme)
                    applySkin.Invoke(null, new object[] { tender, theme, exterior });
            }
        }
    }
}
#endif
