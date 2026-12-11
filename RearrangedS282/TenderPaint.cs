#if B99_ALL_STANDARD
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using DV.Customization.Paint;
using HarmonyLib;
using UnityEngine;

namespace RearrangedS282
{
    internal static class TenderPaint
    {
        private static bool reportedFailure;
        private static bool matching;
        private static SkinManagerApi skinManager;

        internal static void Register(Harmony harmony)
        {
            harmony.CreateClassProcessor(typeof(CoupledPair)).Patch();
            harmony.CreateClassProcessor(typeof(ExteriorPaintChange)).Patch();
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
            private readonly MethodInfo findSkin, skinsForType, defaultSkin, primerSkin, supports, addSkin, themeType, getBaseTheme, applySkin, updateTheme;
            private readonly FieldInfo textureList, baseTheme;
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
