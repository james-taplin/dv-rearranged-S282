#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // This owner retains the true stock physical baseline independently of the
    // wheel preparation snapshots, which can be taken after early restoration.
    internal sealed class BodyLengthRestoration : MonoBehaviour
    {
        private TrainCar car;
        private object logic;
        private string guid;
        private BodyLengthDimensions dimensions;
        private BodyLengthRecipe applied;
        private Action originalGeometry;
        private Bounds committedBounds;
        private bool stockRestored;
        private BodyLengthPhysical nativePhysical;
        private readonly HashSet<Transform> physicalTransforms=new HashSet<Transform>();
        internal bool PresentationComplete {get;private set;}
        internal bool Committed => applied!=null;
        internal int Arrangement => applied?.Arrangement ?? 10;
        internal BodyLengthLayout Layout => applied?.Layout;

        internal static bool Owns(TrainCar car,Transform part)
        {
            var owner=car!=null?car.GetComponent<BodyLengthRestoration>():null;
            return owner!=null&&part!=null&&(owner.physicalTransforms.Any(t=>t!=null&&(part==t||part.IsChildOf(t)))||BodyLengthCab.Owns(car,part));
        }
        internal static bool OwnsJoint(TrainCar car,Joint joint) => car!=null&&car.GetComponent<BodyLengthRestoration>()!=null&&
            (BodyLengthCab.OwnsJoint(car,joint)||car.couplers!=null&&car.couplers.Any(c=>c!=null&&c.rigidCJ==joint));

        internal static BodyLengthRestoration RestoreEarly(TrainCar car,BodyLengthRecipe recipe)
        {
            if(!S282Target.IsCanonical(car)||car.logicCar==null)
                throw new InvalidOperationException("Physical body restoration requires the canonical initialized S282 identity.");
            var owner=car.GetComponent<BodyLengthRestoration>()??car.gameObject.AddComponent<BodyLengthRestoration>();
            if(owner.applied!=null)
            {
                owner.AssertCommitted();
                if(!ReferenceEquals(owner.applied,recipe))throw new InvalidOperationException("A different body recipe is already committed.");
                return owner;
            }
            CruzBodyCompatibility.Set(car,true);
            recipe.Validate(car.transform);
            owner.car=car;owner.logic=car.logicCar;owner.guid=car.CarGUID;
            owner.dimensions=new BodyLengthDimensions(car);
            owner.dimensions.RequireUncoupled();
            owner.nativePhysical?.Dispose();
            owner.nativePhysical=recipe.Layout==null?null:BodyLengthPhysical.Prepare(car,recipe.Layout);
            owner.originalGeometry=owner.Capture(recipe,true);
            owner.physicalTransforms.Add(car.FrontCouplerAnchor);owner.physicalTransforms.Add(car.RearCouplerAnchor);
            foreach(var plan in recipe.Boxes)owner.physicalTransforms.Add(BodyLengthLayout.Resolve(car.transform,plan.Path));
            if(owner.nativePhysical!=null)foreach(var part in owner.nativePhysical.Owned)owner.physicalTransforms.Add(part);
            try{owner.dimensions.ApplyArrangement(recipe.DeltaM,recipe.Layout?.PilotOffset??0f,()=>owner.ApplyGeometry(recipe),owner.originalGeometry);}
            catch{owner.nativePhysical?.Dispose();owner.nativePhysical=null;throw;}
            owner.committedBounds=car.Bounds;
            owner.applied=recipe;owner.PresentationComplete=false;owner.stockRestored=false;
            if(recipe.Layout!=null)BodyLengthCab.Set(car,recipe.Layout.RearShift,recipe.Layout.BellShift,recipe.Layout.WhistleSectionShift,recipe.Layout.BodyAdvance);
            BodyLengthGadgets.Set(car,recipe.Layout,BodyLengthLoad.Restoring);
            BodyLengthNativePlacement.Refresh(car);
            return owner;
        }
        private Action Capture(BodyLengthRecipe recipe,bool baseline=false)
        {
            var front=car.FrontCouplerAnchor.localPosition;var rear=car.RearCouplerAnchor.localPosition;
            var boxes=recipe.Boxes.Select(p=>BodyLengthLayout.Resolve(car.transform,p.Path).GetComponent<BoxCollider>()).ToArray();
            var centers=boxes.Select(b=>b.center).ToArray();var sizes=boxes.Select(b=>b.size).ToArray();
            var native=baseline?(Action)(()=>nativePhysical?.Restore()):nativePhysical?.Capture();
            return ()=>{
                car.FrontCouplerAnchor.localPosition=front;car.RearCouplerAnchor.localPosition=rear;
                for(int i=0;i<boxes.Length;i++){boxes[i].center=centers[i];boxes[i].size=sizes[i];}
                native?.Invoke();
            };
        }
        internal Action RegeneratingContacts()
        {
            if(applied?.Layout==null)return null;
            HealVisualMounts("regenerating body contacts");AssertCommitted();nativePhysical?.Restore();
            return ()=>
            {
                var previous=nativePhysical;
                nativePhysical=BodyLengthPhysical.Prepare(car,applied.Layout);
                nativePhysical.Apply();
                foreach(var part in nativePhysical.Owned)physicalTransforms.Add(part);
                previous?.Dispose();
            };
        }
        private void ApplyGeometry(BodyLengthRecipe recipe)
        {
            car.FrontCouplerAnchor.localPosition=recipe.OriginalFront+Vector3.forward*(recipe.Layout?.PilotOffset??0f);
            car.RearCouplerAnchor.localPosition=recipe.OriginalRear-Vector3.forward*recipe.DeltaM;
            foreach(var plan in recipe.Boxes)
            {var box=BodyLengthLayout.Resolve(car.transform,plan.Path).GetComponent<BoxCollider>();box.center=plan.Center;box.size=plan.Size;}
            nativePhysical?.Apply();
        }
        private void RequireIdentity()
        {
            if(car==null||!ReferenceEquals(car.logicCar,logic)||car.CarGUID!=guid||applied==null)
                throw new InvalidOperationException("Saved physical body identity is not committed.");
        }
        internal void AssertCommitted()
        {
            RequireIdentity();
            RequireVector("front anchor",applied.OriginalFront+Vector3.forward*(applied.Layout?.PilotOffset??0f),car.FrontCouplerAnchor.localPosition);
            RequireVector("rear anchor",applied.OriginalRear-Vector3.forward*applied.DeltaM,car.RearCouplerAnchor.localPosition);
            RequireScalar("coupling distance",dimensions.OriginalAnchorDistanceM+applied.DeltaM+(applied.Layout?.PilotOffset??0f),car.InterCouplerDistance);
            RequireScalar("logic length",car.InterCouplerDistance,car.logicCar.length);
            RequireVector("bounds centre",committedBounds.center,car.Bounds.center);
            RequireVector("bounds size",committedBounds.size,car.Bounds.size);
            foreach(var p in applied.Boxes)
            {var b=BodyLengthLayout.Resolve(car.transform,p.Path)?.GetComponent<BoxCollider>();if(b==null||!BodyLengthRecipe.Near(b.center,p.Center)||!BodyLengthRecipe.Near(b.size,p.Size))
                throw new InvalidOperationException("Committed collision geometry was changed by a later stage.");}
            nativePhysical?.Assert();
        }
        private static void RequireVector(string field,Vector3 expected,Vector3 actual)
        {
            if(!BodyLengthRecipe.Near(expected,actual))throw new InvalidOperationException(
                "Committed body "+field+" changed: expected "+expected.ToString("F6")+", actual "+actual.ToString("F6")+".");
        }
        private static void RequireScalar(string field,float expected,float actual)
        {
            if(float.IsNaN(actual)||float.IsInfinity(actual)||Mathf.Abs(actual-expected)>.001f)throw new InvalidOperationException(
                "Committed body "+field+" changed: expected "+expected.ToString("F6")+", actual "+actual.ToString("F6")+".");
        }
        internal static void CompletePresentation(TrainCar car,int arrangement)
        {
            var owner=car?.GetComponent<BodyLengthRestoration>();
            if(owner?.applied==null)return;
            owner.AssertCommitted();
            if(owner.applied.Arrangement!=arrangement)throw new InvalidOperationException("Presentation arrangement differs from the applied physical recipe.");
            if(owner.PresentationComplete)return;
            // No geometry transaction, anchor movement, cache restoration or
            // length publication belongs in the delayed presentation stage.
            owner.applied.Presentation(car);
            owner.AssertCommitted();owner.PresentationComplete=true;
        }
        internal void HealVisualMounts(string phase)
        {
            var healed=nativePhysical?.HealMounts();
            if(healed!=null&&healed.Count>0)
                Main.Logger.Warning("Body-length coupler mounts on "+car.ID+" had moved and were put back before "+phase+": "+string.Join("; ",healed)+".");
        }
        // A save stores only the recipe identity (key, revision, arrangement);
        // load rebuilds the body from the recipe. Geometry drift therefore can
        // never be written, and one moved visual mount must not abort the whole
        // world save (3.0.7.9, L-028). Identity still refuses: the payload would
        // describe the wrong car.
        private void PrepareForSave()
        {
            RequireIdentity();
            HealVisualMounts("saving");
            try{AssertCommitted();}
            catch(InvalidOperationException ex)
            {
                Main.Logger.Warning("Saving "+car.ID+" with its "+applied.Key+" body recipe although a committed check failed: "+ex.Message+
                    " The save stores only the recipe; the body is rebuilt from it on load.");
            }
        }
        internal static JToken SaveApplied(TrainCar car,JToken source)
        {
            var owner=car?.GetComponent<BodyLengthRestoration>();
            if(owner==null)return source;
            if(owner.applied==null)
            {
                if(!owner.stockRestored)return source;
                var stock=(JObject)source.DeepClone();stock.Remove(BodyLengthRecipe.SaveMember);return stock;
            }
            owner.PrepareForSave();
            var data=(JObject)source.DeepClone();
            data["arrangement"]=owner.applied.Arrangement;data[BodyLengthRecipe.SaveMember]=owner.applied.Save();
            return data;
        }
        internal static bool BeforeArrangement(TrainCar car,int id,out string reason)
        {
            reason=null;var owner=car?.GetComponent<BodyLengthRestoration>();
            if(owner?.applied==null||owner.applied.Arrangement==id)return true;
            try{owner.RestoreStock();return true;}
            catch(Exception ex)
            {
                reason="Body restoration before arrangement "+id+" failed: "+
                    WheelRearranger.ConversionErrorMessage(ex);
                Main.Logger.LogException(reason,ex);return false;
            }
        }
        internal void RestoreStock()
        {
            if(applied==null)return;
            AssertCommitted();var previous=Capture(applied);
            dimensions.RestoreGeometry(originalGeometry,previous);
            BodyLengthCab.Set(car,0f);
            BodyLengthGadgets.Set(car,null);
            nativePhysical?.Dispose();nativePhysical=null;
            applied=null;PresentationComplete=false;stockRestored=true;
            BodyLengthNativePlacement.Refresh(car);
        }
        // As RestoreStock, but the committed state need not verify: it may be what failed.
        internal void AbandonToStock()
        {
            if(applied==null){CruzBodyCompatibility.Set(car??GetComponent<TrainCar>(),false);return;}
            try{RestoreStock();}
            catch(Exception)
            {
                dimensions.RequireUncoupled();
                originalGeometry();dimensions.Restore();
                BodyLengthCab.Set(car,0f);
                nativePhysical?.Dispose();nativePhysical=null;
                applied=null;PresentationComplete=false;stockRestored=true;
                BodyLengthNativePlacement.Refresh(car);
            }
            CruzBodyCompatibility.Set(car,false);
        }
        private void OnDestroy(){nativePhysical?.DetachForDestroy();nativePhysical?.Dispose();}
        internal static bool ResetForPool(TrainCar car)
        {
            var owner=car?.GetComponent<BodyLengthRestoration>();if(owner==null)return true;
            try
            {
                owner.RestoreStock();owner.applied=null;owner.dimensions=null;owner.originalGeometry=null;
                owner.car=null;owner.logic=null;owner.guid=null;owner.PresentationComplete=false;owner.stockRestored=false;
                // Keep physical transform ownership for already-created wheel
                // snapshots on this pooled GameObject, never the old identity.
                return true;
            }
            catch(Exception ex){Main.Logger.LogException("Physical body restoration before pooling failed",ex);return false;}
        }
    }
}
#endif
