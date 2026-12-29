#if B99_ALL_STANDARD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Newtonsoft.Json.Linq;

namespace RearrangedS282
{
    // LO stages its root-save metadata before native Load validates tracks and
    // cars. Keep that existing format/manager, but make its load transactional.
    internal static class LocoOwnershipCompatibility
    {
        private sealed class LoadState
        {
            internal IList Trackers;
            internal IDictionary Pending;
            internal object[] Live;
            internal DictionaryEntry[] Prices;
            internal bool Deleting;
            internal LoadState Previous;
        }
        [ThreadStatic] private static LoadState loading;
        private static Harmony patches;
        private static bool requestPatched, requestFailed, contractWarned;

        internal static void Register(Harmony harmony)
        {
            patches=harmony;
            harmony.CreateClassProcessor(typeof(Loading)).Patch();
            harmony.CreateClassProcessor(typeof(Deleting)).Patch();
        }
        // LO gives an owned locomotive back to its owner by identity when the game re-creates it, as in a load.
        internal static void KeepOwner(TrainCar car)
        {
            var owner=car.GetComponents<UnityEngine.MonoBehaviour>().FirstOrDefault(c=>c&&c.GetType().FullName=="LocoOwnership.OwnershipHandler.LocoOwnershipController");
            var state=owner?Capture():null;
            if(state==null)return;
            state.Pending[car.CarGUID]=AccessTools.Method(owner.GetType(),"GetUnitPurchaseValue").Invoke(owner,null);
            state.Trackers.Remove(owner);
        }
        private static LoadState Capture()
        {
            var type=AccessTools.TypeByName("LocoOwnership.OwnershipHandler.OwnedLocosManager");
            if(type==null)return null;
            PatchRequest();
            // Reading Instance can create a manager for an inactive optional mod.
            // Request patch registration above remains early for first-session use.
            var instance=AccessTools.Field(type,"_instance")?.GetValue(null);
            if(instance==null)return null;
            var trackers=AccessTools.Field(type,"_ownedLocosTrackers")?.GetValue(instance) as IList;
            var pending=AccessTools.Field(type,"ownedLocosGuidsAndValuesTemp")?.GetValue(instance) as IDictionary;
            if(trackers==null||pending==null)
            {
                // LO is optional: without its fields the save loads as LO alone would load it.
                if(!contractWarned)Main.Logger.Warning("Installed LocoOwnership manager has an unsupported load-state contract; owned locomotives load without Rearranged's failed-load rollback.");
                contractWarned=true;return null;
            }
            return new LoadState {Trackers=trackers,Pending=pending,Live=trackers.Cast<object>().ToArray(),
                Prices=pending.Keys.Cast<object>().Select(key=>new DictionaryEntry(key,pending[key])).ToArray(),Previous=loading};
        }
        private static void PatchRequest()
        {
            if(requestPatched||requestFailed)return;
            try
            {
                var type=AccessTools.TypeByName("LocoOwnership.Shared.CarTeleporter");
                var method=AccessTools.Method(type,"TeleportLocomotive");
                if(method==null)throw new InvalidOperationException("Installed LocoOwnership Request lifecycle is unsupported.");
                patches.Patch(AccessTools.EnumeratorMoveNext(method),transpiler:new HarmonyMethod(typeof(LocoOwnershipCompatibility),nameof(RequestSpacing)));
                requestPatched=true;
            }
            catch(Exception ex)
            {
                // Runs inside CarsSaveManager.Load: a different LO build must not stop the save loading.
                requestFailed=true;
                Main.Logger.Warning("LocoOwnership Request spacing was not patched; owned S282 Requests keep LO's fixed 1.4 m gap: "+ex.Message);
            }
        }
        private static IEnumerable<CodeInstruction> RequestSpacing(IEnumerable<CodeInstruction> instructions)
        {
            var code=instructions.ToList();int matches=0;
            foreach(var instruction in code)
            {
                if(instruction.opcode==OpCodes.Ldc_R4&&instruction.operand is float value&&Math.Abs(value-1.4f)<.00001f)
                {
                    matches++;yield return new CodeInstruction(OpCodes.Ldarg_0).WithLabels(instruction.labels);
                    yield return new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(LocoOwnershipCompatibility),nameof(CurrentRequestSpacing)));
                }
                else yield return instruction;
            }
            if(matches!=1)throw new InvalidOperationException("Installed LocoOwnership Request spacing differs from the verified native MoveToTrack path.");
        }
        private static float CurrentRequestSpacing(object iterator)
        {
            // Runs inside LO's teleport coroutine: a throw here would kill that
            // coroutine mid-move, so any failure falls back to LO's own gap.
            try
            {
                var car=AccessTools.Field(iterator.GetType(),"loco")?.GetValue(iterator) as TrainCar;
                var body=car?.GetComponent<BodyLengthRestoration>();
                if(body?.Committed!=true)return 1.4f;
                body.AssertCommitted();var recipe=BodyLengthRecipe.Native(body.Arrangement);
                if(recipe==null)throw new InvalidOperationException("Owned S282 Request has no measured coupling baseline.");
                // Keep LO's calibrated stock placement and its native track/move/
                // coupling coroutine. Replace only its fixed rear-gap assumption.
                return 1.4f+recipe.OriginalRear.z-car.RearCouplerAnchor.localPosition.z;
            }
            catch(Exception ex)
            {
                Main.Logger.Warning("LocoOwnership Request spacing fell back to LO's 1.4 m gap: "+ex.Message);
                return 1.4f;
            }
        }
        [HarmonyPatch(typeof(CarsSaveManager),nameof(CarsSaveManager.Load))]
        private static class Loading
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix(out LoadState __state)
            {
                try{__state=Capture();}
                catch(Exception ex)
                {
                    __state=null;
                    Main.Logger.Warning("LocoOwnership load state could not be captured; this load has no Rearranged rollback: "+ex.Message);
                }
                if(__state!=null)loading=__state;
            }
            [HarmonyPriority(Priority.Last)]
            private static Exception Finalizer(bool __result,Exception __exception,LoadState __state)
            {
                if(__state==null)return __exception;
                try
                {
                    if(__exception!=null||!__result)
                    {
                        __state.Trackers.Clear();__state.Pending.Clear();
                        // Once native teardown starts old controllers cannot be
                        // resurrected. Failed new-world trackers must stay empty.
                        if(!__state.Deleting)
                        {
                            foreach(var tracker in __state.Live)__state.Trackers.Add(tracker);
                            foreach(var price in __state.Prices)__state.Pending.Add(price.Key,price.Value);
                        }
                    }
                    return __exception;
                }
                finally{loading=__state.Previous;}
            }
        }
        [HarmonyPatch(typeof(CarsSaveManager),nameof(CarsSaveManager.DeleteAllExistingCars))]
        private static class Deleting
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix()
            {for(var state=loading;state!=null;state=state.Previous)state.Deleting=true;}
        }
    }
}
#endif
