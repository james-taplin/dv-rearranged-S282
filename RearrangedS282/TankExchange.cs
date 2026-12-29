#if B99_ALL_STANDARD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DV.CabControls;
using DV.Customization.Gadgets;
using DV.ServicePenalty;
using DV.ThingTypes;
using DV.Utils;
using HarmonyLib;
using LocoMeshSplitter.MeshLoaders;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // The radio converts an S282 in place (tested, and it takes the tender's coal and water). A locomotive whose
    // arrangement and vehicle then disagree is re-created from its own native save data as the other vehicle:
    // same number, position, damage, fire, supplies and paint. Every entry loaded from a save passes the same rule.
    //
    // On disk the tank engine keeps the S282's type beside its Custom Car Loader id. Without this mod, without
    // Custom Car Loader or in multiplayer it therefore loads as an ordinary S282 and is never lost.
    internal static class TankExchange
    {
        internal static void Register(Harmony harmony)
        {
            harmony.CreateClassProcessor(typeof(Saving)).Patch();
            harmony.CreateClassProcessor(typeof(Creating)).Patch();
        }

        [HarmonyPatch(typeof(CarsSaveManager), nameof(CarsSaveManager.GetCarSaveData))]
        private static class Saving
        {
            [HarmonyPriority(Priority.Last)]
            private static void Postfix(TrainCar car, JObject __result)
            {
                if (__result != null && TankVehicle.Is(car)) __result["type"] = (int)TrainCarType.LocoSteamHeavy;
            }
        }
        [HarmonyPatch(typeof(CarsSaveManager), "InstantiateCarFromSavegame")]
        private static class Creating
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix(JObject carData)
            {
                try
                {
                    if (Identify(carData, TankVehicle.Available)) TankVehicle.Number();
                }
                catch (Exception error) { Main.Logger.LogException("The vehicle of a saved S282 could not be chosen", error); }
            }
        }

        // Which vehicle a saved S282 is created as. A garage locomotive keeps its own identity.
        internal static bool Identify(JObject data, bool available)
        {
            if (data == null) return false;
            bool ours = (string)data["customcar"] == TankVehicle.Id;
            if (!ours && data["customcar"]?.Type == JTokenType.String) return false;
            if (!ours && !(data["type"]?.Type == JTokenType.Integer && (int)data["type"] == (int)TrainCarType.LocoSteamHeavy)) return false;
            var arrangement = (data["simCarState"] as JObject)?[ConventionalArrangementState.SaveKey]?["arrangement"];
            bool tank = arrangement?.Type == JTokenType.Integer && (int)arrangement == TankSupplies.Id;
            if (available && tank && (bool?)data["unique"] != true)
            {
                data["type"] = (int)TrainCarType.NotSet;
                data["customcar"] = TankVehicle.Id;
                return true;
            }
            else
            {
                data["type"] = (int)TrainCarType.LocoSteamHeavy;
                if (ours) data.Remove("customcar");
                return false;
            }
        }

        private static bool Needed(TrainCar car, int id) =>
            TankVehicle.Available && !car.uniqueCar && (id == TankSupplies.Id) != TankVehicle.Is(car);

        // Asked before the conversion starts, so a refusal changes nothing.
        internal static string Refusal(TrainCar car, int id)
        {
            if (id == TankSupplies.Id && (!TankVehicle.Available || car.uniqueCar))
                return "The 2-6-4T needs its CCL vehicle and a regular S282 in single player.";
            if (!Needed(car, id)) return null;
            if (PlayerManager.Car == car) return "Step off the locomotive first.";
            var front = car.frontCoupler;
            return front.IsCoupled() || front.hoseAndCock?.IsHoseConnected == true ? "Uncouple the front of the locomotive first." : null;
        }
        // A frame later: the radio and settings panel still hold the converted car in this one.
        internal static void Request(TrainCar car, int id)
        {
            if (Needed(car, id)) SingletonBehaviour<CoroutineManager>.Instance.Run(Later(car, id, car.CarGUID));
        }
        private static IEnumerator Later(TrainCar car, int id, string guid)
        {
            yield return null;
            if (car == null || car.logicCar == null || car.CarGUID != guid || ConventionalSpawn.SelectedId(car) != id || !Needed(car, id)) yield break;
            if (Refusal(car, id) != null || !BodyLengthDimensions.IsUncoupled(car) || car.derailed || car.isExploded)
            {
                Main.Logger.Warning($"{car.ID} keeps its present vehicle: it was coupled, boarded or damaged during the change. Reloading the save completes it.");
                yield break;
            }
            try { Exchange(car); }
            catch (Exception error) { Main.Logger.LogException("The 2-6-4T vehicle exchange failed", error); }
        }

        private static TrainCar Create(JObject data)
        {
            using (var restore = new BodyLengthLoad.SingleRestore(data))
            {
                TrainCar made = null;
                try
                {
                    made = (TrainCar)AccessTools.Method(typeof(CarsSaveManager), "InstantiateCarFromSavegame")
                        .Invoke(null, new object[] { data, SingletonBehaviour<RailTrackRegistryBase>.Instance.OrderedRailtracks });
                    if (made == null) throw new InvalidOperationException("The game created no locomotive.");
                    restore.Verify();
                    return made;
                }
                catch
                {
                    var partial = made ? made : SingletonBehaviour<TrainCarRegistry>.Instance.GetTrainCarByCarGuid((string)data["carGuid"]);
                    if (partial) CarSpawner.Instance.DeleteCar(partial);
                    throw;
                }
            }
        }

        internal static TrainCar Exchange(TrainCar car)
        {
            string id = car.ID, guid = car.CarGUID;
            var saved = CarsSaveManager.GetCarSaveData(car, SingletonBehaviour<RailTrackRegistryBase>.Instance.OrderedRailtracks);
            // Never remove a vehicle if its pending choice or identity did not reach the native save.
            var state = saved?["simCarState"]?[ConventionalArrangementState.SaveKey] as JObject;
            if (string.IsNullOrEmpty(guid) || (string)saved?["carGuid"] != guid ||
                (int?)state?["arrangement"] != ConventionalSpawn.SelectedId(car) ||
                ((int?)state?["arrangement"] == TankSupplies.Id && state[TankSupplies.Key] == null))
                throw new InvalidOperationException("Incomplete locomotive save before tank exchange.");
            // Anything wrong with the data shows here, while the locomotive still stands.
            new BodyLengthLoad.SingleRestore(saved).Dispose();

            var cabin = car.interior;
            var gadgets = Gadgets(car);
            var items = cabin.GetComponentsInChildren<ItemReparentingBase>(true).Where(i => i.transform.parent == cabin)
                .Select(i => (Item: i, At: i.transform.localPosition, Turn: i.transform.localRotation)).ToArray();
            var debts = SingletonBehaviour<LocoDebtController>.Instance;
            var fee = debts.GetExistingLocosDebtsSaveData().Where(d => (string)d["id"] == id).ToArray();
            var billed = new HashSet<StagedLocoDebt>(debts.destroyedLocosDebts);
            LocoOwnershipCompatibility.KeepOwner(car);

            CarSpawner.Instance.DeleteCar(car);

            TrainCar made;
            try { made = Create((JObject)saved.DeepClone()); }
            catch (Exception error)
            {
                // Never lose the locomotive: put back a native 2-8-2 with everything else it had.
                Main.Logger.LogException(id + " could not be re-created as saved; it returns as the native 2-8-2", error);
                var plain = (JObject)saved.DeepClone();
                (plain["simCarState"] as JObject)?.Remove(ConventionalArrangementState.SaveKey);
                made = Create(plain);
            }

            void Try(string part, Action action)
            {
                try { action(); } catch (Exception error) { Main.Logger.LogException($"{made.ID}: {part} after the vehicle exchange", error); }
            }
            Try("brakes", () => made.SimController?.controlsOverrider?.SetBrakesOnSpawn());
            // The same unpaid fees stand on the new vehicle; the bill for a scrapped locomotive goes.
            Try("fees", () =>
            {
                foreach (var bill in debts.destroyedLocosDebts.Where(d => d.ID == id && !billed.Contains(d)).ToArray())
                {
                    debts.destroyedLocosDebts.Remove(bill);
                    SingletonBehaviour<CareerManagerDebtController>.Instance.UnregisterDebt(bill);
                }
                if (debts.trackedLocosDebts.Any(d => d.ID == id)) debts.LoadExistingLocosDebtsSaveData(fee);
            });
            foreach (var gadget in gadgets) Try("a gadget", () => gadget());
            foreach (var item in items)
                Try("a loose item", () =>
                {
                    if (!item.Item) return;
                    item.Item.ParentItemExternal(made.interior, made.rb);
                    item.Item.transform.localPosition = item.At;
                    item.Item.transform.localRotation = item.Turn;
                });
            Main.Logger.Log($"{made.ID} ({guid}) is now the {(TankVehicle.Is(made) ? "2-6-4T vehicle" : "native S282 vehicle")}.");
            return made;
        }

        // Gadgets belong to the game's own list, not to the car's data, and drop off a deleted car. Take each
        // off with its native save data, and place it from that once the new car carries the same identity.
        private static List<Action> Gadgets(TrainCar car)
        {
            var result = new List<Action>();
            var custom = car.Customization;
            if (custom == null) return result;
            var save = AccessTools.Method(typeof(GadgetItem), "OnItemSaveDataRequestedInternal");
            var load = AccessTools.Method(typeof(GadgetItem), "OnItemSaveDataLoadedInternal");
            var after = AccessTools.Method(typeof(GadgetItem), "OnAfterItemSaveDataLoadedInternal");
            var fitted = custom.Customizers.OfType<GadgetBase>().Where(g => g && g.GadgetItem).ToArray();
            var kept = fitted.Select(g => (Gadget: g, Data: (JObject)((JObject)save.Invoke(g.GadgetItem, new object[] { new JObject() })).DeepClone())).ToArray();
            // Those standing on another gadget first.
            foreach (var gadget in fitted.OrderBy(g => g.MountedOn != null ? 0 : 1)) { gadget.Unlink(); gadget.transform.SetParent(null); }
            foreach (var one in kept) result.Add(() => load.Invoke(one.Gadget.GadgetItem, new object[] { one.Data }));
            foreach (var one in kept) result.Add(() => after.Invoke(one.Gadget.GadgetItem, new object[] { one.Data }));
            return result;
        }

        // Loco Mesh Splitter splits the cars it knows by type when they start. Give this one the same parts.
        internal static void Started(TrainCar car)
        {
            if (!TankVehicle.Is(car) || car.GetComponent<S282AMeshLoader>()) return;
            car.gameObject.AddComponent<S282AMeshLoader>();
            var door = car.transform.Find("LocoS282A_Body/Static_LOD0/s282a_split_smokebox_door(Clone)");
            var explosion = car.GetComponent<ExplosionModelHandler>();
            if (!door || !explosion) return;
            explosion.gameObjectsToDisable = explosion.gameObjectsToDisable.Concat(new[] { door.gameObject }).ToArray();
            explosion.nonExplodedModelGOs.Add(door.gameObject);
        }
    }
}
#endif
