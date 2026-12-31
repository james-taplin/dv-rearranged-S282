#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using DV;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace RearrangedS282
{
    internal sealed class BodyLengthBox
    {
        internal readonly string Path;
        internal readonly Vector3 OriginalCenter, OriginalSize, Center, Size;
        internal BodyLengthBox(string path, Vector3 originalCenter, Vector3 originalSize, Vector3 center, Vector3 size)
        {
            if (string.IsNullOrEmpty(path) || !path.StartsWith("[colliders]/", StringComparison.Ordinal) ||
                !Finite(originalCenter) || !Finite(center) || !Positive(originalSize) || !Positive(size))
                throw new ArgumentException("Invalid body collision-box recipe.");
            Path=path; OriginalCenter=originalCenter; OriginalSize=originalSize; Center=center; Size=size;
        }
        private static bool Finite(Vector3 v) => BodySectionMap.Finite(v.x)&&BodySectionMap.Finite(v.y)&&BodySectionMap.Finite(v.z);
        private static bool Positive(Vector3 v) => Finite(v)&&v.x>0f&&v.y>0f&&v.z>0f;
    }

    // Versioned recipes retain native identity and the true per-car baseline.
    internal sealed class BodyLengthRecipe
    {
        private static readonly Dictionary<string,BodyLengthRecipe> recipes = new Dictionary<string,BodyLengthRecipe>(StringComparer.Ordinal);
        internal const string SaveMember = "bodyLength";
        internal readonly string Key;
        internal readonly int Arrangement, Revision;
        internal readonly float DeltaM;
        internal readonly Vector3 OriginalFront, OriginalRear;
        internal readonly GameObject StockTemplate;
        internal readonly BodyLengthBox[] Boxes;
        internal readonly Action<TrainCar> Presentation;
        internal BodyLengthLayout Layout {get;private set;}

        internal static BodyLengthRecipe Native(int id)
            => recipes.TryGetValue("s282-b99-rear-"+id,out var recipe)?recipe:null;

        internal static void EnsureNative()
        {
            if(Native(36)!=null)return;
            var types=Globals.G?.Types;
            if(types==null||!types.TryGetLivery("LocoS282A",out var normal)||normal.prefab==null)
                throw new InvalidOperationException("The native S282 body template is not available.");
            RegisterNative(normal.prefab);
        }
        internal static void RegisterNative(GameObject template)
        {
            var root=template.transform;
            var front=root.Find("[coupler front]");var rear=root.Find("[coupler rear]");
            if(front==null||rear==null||!Near(front.localPosition,new Vector3(0,1.05f,12.225f))||
                !Near(rear.localPosition,new Vector3(0,1.05f,-1.335f)))
                throw new InvalidOperationException("The measured B99 S282 coupling baseline has changed.");
            var measured=new System.Collections.Generic.List<BodyLengthRecipe>();
            foreach(int id in Enumerable.Range(0,WheelArrangement.SupportedCount).Where(BodyPhysicsProfile.NeedsBody))
            {
                float delta=BodyPhysicsProfile.Delta(id);
                var layout=new BodyLengthLayout(id,delta);
                var boxes=new System.Collections.Generic.List<BodyLengthBox>();
                foreach(string name in new[]{"front","body","cabin"})
                {
                    string path="[colliders]/[collision]/"+name;
                    var box=root.Find(path)?.GetComponent<BoxCollider>();
                    if(box==null)throw new InvalidOperationException("Measured native collision box is missing: "+path);
                    var center=box.center;var size=box.size;
                    var local=box.transform.worldToLocalMatrix*root.localToWorldMatrix;
                    if(name=="cabin")
                    {
                        float extension=layout.RearShift-layout.CouplingShift;
                        center+=local.MultiplyVector(Vector3.forward*(layout.RearShift-extension*.5f));
                        // In the box's own units: the stock cab box is a unit cube scaled by 2 along the car.
                        size.z+=local.MultiplyVector(Vector3.forward*extension).z;
                    }
                    if(name=="body")
                    {
                        var shift=local.MultiplyVector(Vector3.forward*delta);
                        if(Mathf.Abs(shift.x)+Mathf.Abs(shift.y)>.0001f)throw new InvalidOperationException("Native body box axis changed.");
                        center+=local.MultiplyVector(Vector3.forward*layout.BodyAdvance)-shift*.5f;
                        size.z+=shift.z;
                    }
                    if(name=="front" && layout.PilotStretch!=null)
                    {
                        // The stock front box is pitched about 55 degrees, so growing it along its own
                        // axes dropped its lower corner from .253 m to .008 m above the rail and it hit
                        // road crossings (3.3.0 report). Carry the stock box to the new nose instead.
                        center+=local.MultiplyVector(Vector3.forward*layout.PilotOffset);
                    }
                    boxes.Add(new BodyLengthBox(path,box.center,box.size,center,size));
                }
                var recipe=new BodyLengthRecipe("s282-b99-rear-"+id,id,1,template,-layout.CouplingShift,front.localPosition,rear.localPosition,
                    boxes.ToArray(),car=>BodyLengthPresentation.RequireComplete(car,id));
                recipe.Layout=layout;measured.Add(recipe);
            }
            foreach(var recipe in measured)recipes.Add(recipe.Key,recipe);
        }

        internal BodyLengthRecipe(string key,int arrangement,int revision,GameObject template,float delta,
            Vector3 front,Vector3 rear,BodyLengthBox[] boxes,Action<TrainCar> presentation)
        {
            if(string.IsNullOrEmpty(key)||key.Length>128||!WheelArrangement.IsSupportedId(arrangement)||revision<1||
                template==null||!BodySectionMap.Finite(delta)||boxes==null||boxes.Length==0||boxes.Any(b=>b==null)||
                boxes.Select(b=>b.Path).Distinct(StringComparer.Ordinal).Count()!=boxes.Length||presentation==null)
                throw new ArgumentException("Incomplete or unsupported body-length recipe.");
            Key=key; Arrangement=arrangement; Revision=revision; StockTemplate=template; DeltaM=delta;
            OriginalFront=front; OriginalRear=rear; Boxes=(BodyLengthBox[])boxes.Clone(); Presentation=presentation;
            ValidateTemplate();
        }

        internal JObject Save() => new JObject { ["version"]=1,["recipe"]=Key,["revision"]=Revision };
        internal static JToken Payload(JObject arrangement) => arrangement?[SaveMember];
        internal static bool HasPayload(JToken payload) => payload!=null&&payload.Type!=JTokenType.Null;
        internal static BodyLengthRecipe Read(JObject arrangement)
        {
            var raw=Payload(arrangement);
            if(!HasPayload(raw))return null;
            var data=raw as JObject;
            if(data==null||data.Properties().Count()!=3||data["version"]?.Type!=JTokenType.Integer||(int)data["version"]!=1||
                data["recipe"]?.Type!=JTokenType.String||data["revision"]?.Type!=JTokenType.Integer||
                arrangement["version"]?.Type!=JTokenType.Integer||(int)arrangement["version"]!=1||
                arrangement["arrangement"]?.Type!=JTokenType.Integer)
                throw new InvalidOperationException("Unsupported physical body-length payload; original save data retained.");
            string key=(string)data["recipe"];
            if(key!=null&&key.StartsWith("s282-b99-rear-",StringComparison.Ordinal))EnsureNative();
            if(key==null||!recipes.TryGetValue(key,out var recipe)||recipe.Revision!=(int)data["revision"]||
                recipe.Arrangement!=(int)arrangement["arrangement"])
                throw new InvalidOperationException("The saved physical body recipe is unavailable or incompatible: "+key);
            recipe.ValidateTemplate();
            return recipe;
        }

        internal void ValidateTemplate() => Validate(StockTemplate.transform);
        internal void Validate(Transform root)
        {
            var front=root.Find("[coupler front]"); var rear=root.Find("[coupler rear]");
            if(front==null||rear==null||!Near(front.localPosition,OriginalFront)||!Near(rear.localPosition,OriginalRear)||
                !(Vector3.Distance(OriginalFront,OriginalRear)+DeltaM>.001f))
                throw new InvalidOperationException("Native coupling baseline does not match recipe "+Key);
            foreach(var plan in Boxes)
            {
                var box=BodyLengthLayout.Resolve(root,plan.Path)?.GetComponent<BoxCollider>();
                var template=StockTemplate.transform.Find(plan.Path)?.GetComponent<BoxCollider>();
                if(box==null||template==null||!Near(box.center,plan.OriginalCenter)||!Near(box.size,plan.OriginalSize))
                    throw new InvalidOperationException("Native collision baseline does not match recipe: "+plan.Path);
                // Compose local poses up to the root instead of passing through
                // world space: far from the origin the world round trip alone
                // drifts past .0001 (3.0.7.6 run at z~668 m, 1.03e-4 on an
                // untouched box). Local composition stays exact for any pose.
                var actual=RelativePose(root,box.transform);
                var expected=RelativePose(StockTemplate.transform,template.transform);
                float error=0f;for(int i=0;i<16;i++)error=Mathf.Max(error,Mathf.Abs(actual[i]-expected[i]));
                if(error>.0001f)
                    throw new InvalidOperationException("Native collision transform differs from its template: "+plan.Path+" (max element difference "+error.ToString("E2")+")");
            }
        }
        // The live collision group is reparented to the car by native Awake, so
        // the chain differs from the prefab's; both compose to the same pose.
        internal static Matrix4x4 RelativePose(Transform root,Transform part)
        {
            var pose=Matrix4x4.identity;
            for(var t=part;t!=root;t=t.parent)
            {
                if(t==null)return root.worldToLocalMatrix*part.localToWorldMatrix;
                pose=Matrix4x4.TRS(t.localPosition,t.localRotation,t.localScale)*pose;
            }
            return pose;
        }
        internal static bool Near(Vector3 a,Vector3 b) => (a-b).sqrMagnitude<1e-8f;
    }
}
#endif
