#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using DV.PointSet;
using UnityEngine;
namespace RearrangedS282
{
    // Synchronous manual-only scope. Save restoration still runs detached,
    // before native saved connections, and never moves the saved tender twice.
    internal sealed class BodyLengthTender : IDisposable
    {
        [ThreadStatic] private static BodyLengthTender active;
        private readonly TrainCar loco,tender;
        private readonly Coupler near;
        private readonly Vector3 originalRear;
        private readonly RigidbodyPose root;
        private readonly BogiePose[] bogies;
        private readonly JointPose[] joints;
        private readonly Dictionary<float,Plan> plans=new Dictionary<float,Plan>();
        private readonly bool hose;
        private readonly ChainCouplerInteraction.State locoState,nearState;
        private readonly bool locoCock,nearCock;
        private bool placed;
        private sealed class RigidbodyPose
        {
            internal Rigidbody Body;internal Vector3 Position,Velocity,Angular;internal Quaternion Rotation;
            internal RigidbodyPose(Rigidbody body){Body=body;Position=body.position;Rotation=body.rotation;Velocity=body.velocity;Angular=body.angularVelocity;}
            internal void Restore(){Body.position=Position;Body.rotation=Rotation;Body.velocity=Velocity;Body.angularVelocity=Angular;}
        }
        private sealed class BogiePose
        {
            internal Bogie Bogie;internal RigidbodyPose Pose;internal double Span;internal int Direction;internal Vector3 Rail;
        }
        private sealed class JointPose
        {internal ConfigurableJoint Joint;internal Vector3 Anchor,Connected;internal bool Auto;}
        private sealed class Plan
        {internal float Shift;internal Vector3 Position;internal Quaternion Rotation;internal Vector3[] Rail;internal Quaternion Turn;internal Vector3 Forward;}
        // 21 Nov 2026: James saw these refusals on straight, clear track. Each now
        // reports what it measured so the next log shows which part misjudges.
        private static string TrackOf(Bogie b)=>b?.track==null?"no track":b.track.name+" @ "+(b.traveller?.Span??double.NaN).ToString("F2")+
            "/"+(b.traveller?.pointSet?.span??double.NaN).ToString("F2")+" m";
        private static string PathOf(Transform t)
        {var parts=new List<string>();for(int i=0;t!=null&&i<5;i++,t=t.parent)parts.Insert(0,t.name);return string.Join("/",parts);}
        internal const string RegularLivery = "LocoS282B";
        internal const string ShortLivery = "RearrangedS282_ShortenedTender";
        internal const string LongLivery = "RearrangedS282_ExtendedTender";
        internal static bool IsSupportedTender(TrainCar car) =>
            car?.carLivery?.id is RegularLivery or ShortLivery or LongLivery;
        // James, 8 Dec 2026: a loco and its own tender can be coupled with no air hose between them, which
        // the player cannot reconnect and the save then keeps. Join it as native CoupleTo does. Only the
        // pair coupled to each other, only when both hose ends are free; joints and positions are untouched.
        private static void RepairTenderHose(TrainCar loco,Coupler near)
        {
            var rear=loco.rearCoupler;
            if(MultiplayerSync.IsClient||rear.coupledTo!=near||near.coupledTo!=rear||
                rear.hoseAndCock==null||near.hoseAndCock==null||
                rear.hoseAndCock.IsHoseConnected||near.hoseAndCock.IsHoseConnected)return;
            rear.ConnectAirHose(near,false);
            rear.IsCockOpen=true;near.IsCockOpen=true;
            Main.Logger?.Log("Reconnected the missing air hose between "+loco.ID+" and its tender "+near.train.ID+".");
        }
        // James, 4 Dec 2026 (3.1.2): random spawns now take the manual body conversion. A spawned S282
        // stands in a siding with only its tender; this is the constructor's attachment, hose and rest
        // test without building the scope, so the spawn can wait for the native coupling to settle.
        internal static string SpawnReadiness(TrainCar loco)
        {
            var near=loco?.rearCoupler?.coupledTo;var tender=near?.train;
            if(!IsSupportedTender(tender)||near!=tender.frontCoupler)return "no S282 tender attached behind the locomotive";
            RepairTenderHose(loco,near);
            var far=tender.rearCoupler;
            if(far==null||far.IsCoupled()||far.rigidCJ!=null||far.IsJointAdaptationActive||far.hoseAndCock?.IsHoseConnected==true||
                loco.rearCoupler.IsJointAdaptationActive||near.IsJointAdaptationActive)return "the tender's rear end is coupled or the coupling is still settling";
            if(loco.rearCoupler.GetAirHoseConnectedTo()!=near||near.GetAirHoseConnectedTo()!=loco.rearCoupler)return "the locomotive-tender air hoses are not connected";
            return ReadinessError(loco);
        }
        internal static bool Allows(TrainCar car)
        {if(active==null||active.loco!=car)return false;active.RequireConnections();return true;}
        internal static BodyLengthTender Begin(TrainCar loco,float targetDelta)
        {
            if(active!=null)throw new InvalidOperationException("A body-length conversion is already in progress.");
            var scope=new BodyLengthTender(loco,targetDelta);active=scope;return scope;
        }
        // Native coupler joint adaptation runs briefly after a coupling is made (e.g. a freshly swapped tender).
        internal static bool CouplingSettling(TrainCar loco)=>loco?.rearCoupler!=null&&
            (loco.rearCoupler.IsJointAdaptationActive||loco.rearCoupler.coupledTo?.IsJointAdaptationActive==true);
        internal static string ReadinessError(TrainCar loco)
        {
            var tender=loco?.rearCoupler?.coupledTo?.train;
            if(loco?.rb==null||tender?.rb==null)return "Locomotive or tender rigidbody is unavailable.";
            float locoSpeed=loco.GetForwardSpeed(),tenderSpeed=tender.GetForwardSpeed(),angular=tender.rb.angularVelocity.magnitude;
            if(!loco.derailed&&!tender.derailed&&!loco.isExploded&&!tender.isExploded&&
                Mathf.Abs(locoSpeed)<=.01f&&Mathf.Abs(tenderSpeed)<=.01f&&angular<=.01f)return null;
            return $"Stop and repair the locomotive and tender before conversion. Locomotive {loco.ID}: speed={locoSpeed:F5} m/s, derailed={loco.derailed}, exploded={loco.isExploded}; "+
                $"tender {tender.ID}: speed={tenderSpeed:F5} m/s, angular speed={angular:F5} rad/s, derailed={tender.derailed}, exploded={tender.isExploded}. Speed/angular limits: 0.01 m/s and 0.01 rad/s.";
        }
        private BodyLengthTender(TrainCar locomotive,float targetDelta)
        {
            loco=locomotive;near=loco.rearCoupler?.coupledTo;tender=near?.train;
            if(!IsSupportedTender(tender)||near!=tender.frontCoupler)
                throw new InvalidOperationException("Attach an S282 tender behind the locomotive before converting body length.");
            RepairTenderHose(loco,near);
            RequireConnections();
            hose=loco.rearCoupler.hoseAndCock?.IsHoseConnected==true;
            if(!hose||near.hoseAndCock?.IsHoseConnected!=true)
                throw new InvalidOperationException("Connect the locomotive and tender air hoses before conversion.");
            locoState=loco.rearCoupler.state;nearState=near.state;locoCock=loco.rearCoupler.IsCockOpen;nearCock=near.IsCockOpen;
            string readiness=ReadinessError(loco);
            if(readiness!=null)throw new InvalidOperationException(readiness);
            originalRear=loco.RearCouplerAnchor.localPosition;root=new RigidbodyPose(tender.rb);
            bogies=tender.Bogies.Select(b=>new BogiePose{Bogie=b,Pose=new RigidbodyPose(b.rb),Span=b.traveller?.Span??double.NaN,
                Direction=(int)b.TrackDirectionSign,Rail=b.traveller==null?Vector3.zero:(Vector3)b.traveller.worldPosition+WorldMover.currentMove}).ToArray();
            if(bogies.Length!=2||bogies.Any(b=>!b.Bogie.fullyInitialized||b.Bogie.track==null||double.IsNaN(b.Span))||
                bogies.Any(b=>b.Bogie.track!=bogies[0].Bogie.track)||bogies[0].Direction!=bogies[1].Direction)
                throw new InvalidOperationException("The tender must be fully on one clear track segment, away from junctions and track ends. (tender bogies: "+
                    string.Join("; ",bogies.Select(b=>(b.Bogie.isFrontBogie?"front ":"rear ")+TrackOf(b.Bogie)+" dir "+b.Direction+(b.Bogie.fullyInitialized?"":" not initialised")))+")");
            joints=new[]{loco.rearCoupler.rigidCJ,near.rigidCJ}.Where(j=>j!=null).Distinct()
                .Select(j=>new JointPose{Joint=j,Anchor=j.anchor,Connected=j.connectedAnchor,Auto=j.autoConfigureConnectedAnchor}).ToArray();
            if(joints.Length==0||joints.Any(j=>CouplingMotion(j.Joint,loco.transform.forward)==ConfigurableJointMotion.Free))
            {
                string settings=joints.Length==0?"no coupling joint":string.Join("; ",joints.Select(j=>Describe(j.Joint)));
                Main.Logger?.Log("Tender conversion refused for "+loco.ID+". Coupling joints: "+settings);
                throw new InvalidOperationException("The locomotive–tender connection must have an intact joint that limits movement along the coupling. ("+settings+")");
            }
            float current=-(loco.GetComponent<BodyLengthRestoration>()?.Layout?.CouplingShift??0f);
            PrepareFor(current-targetDelta,"move to the new body"); // Rear anchor/tender shift, not length delta.
            PrepareFor(current,"return to stock if the change fails"); // Existing conversion failure policy restores stock.
            PrepareFor(0f,"stay put");
        }
        private void PrepareFor(float shift,string purpose)
        {
            try{Prepare(shift);}
            catch(InvalidOperationException ex)
            {throw new InvalidOperationException(ex.Message+" [checked: "+purpose+", tender move "+shift.ToString("F2")+" m]",ex);}
        }
        // Only the joint axis nearest the coupling direction matters: the bogies
        // hold the tender sideways and vertically on the rails, and replacement
        // couplers (ZCouplers) may leave those joint axes free.
        private static ConfigurableJointMotion CouplingMotion(ConfigurableJoint j,Vector3 forward)
        {
            Vector3 x=j.axis,y=j.secondaryAxis;Vector3.OrthoNormalize(ref x,ref y);
            var along=j.configuredInWorldSpace?forward:j.transform.InverseTransformDirection(forward);
            float ax=Mathf.Abs(Vector3.Dot(along,x)),ay=Mathf.Abs(Vector3.Dot(along,y)),az=Mathf.Abs(Vector3.Dot(along,Vector3.Cross(x,y)));
            return ax>=ay&&ax>=az?j.xMotion:ay>=az?j.yMotion:j.zMotion;
        }
        private static string Describe(ConfigurableJoint j)=>PathOf(j.transform)+": linear x/y/z "+j.xMotion+"/"+j.yMotion+"/"+j.zMotion+
            ", angular x/y/z "+j.angularXMotion+"/"+j.angularYMotion+"/"+j.angularZMotion+", axis "+j.axis.ToString("F3")+
            ", secondary "+j.secondaryAxis.ToString("F3")+", world space "+j.configuredInWorldSpace+", anchor "+j.anchor.ToString("F3")+
            ", connected anchor "+j.connectedAnchor.ToString("F3")+", auto anchor "+j.autoConfigureConnectedAnchor+
            ", limit "+j.linearLimit.limit.ToString("F3")+", connected to "+(j.connectedBody!=null?j.connectedBody.name:"none");
        private void RequireConnections()
        {
            var far=tender?.rearCoupler;
            if(loco==null||tender==null||near==null||loco.rearCoupler.coupledTo!=near||near.coupledTo!=loco.rearCoupler||
                far==null||far.IsCoupled()||far.rigidCJ!=null||far.IsJointAdaptationActive||far.hoseAndCock?.IsHoseConnected==true)
                throw new InvalidOperationException("Keep the locomotive and tender attached, with the tender's rear end disconnected and clear.");
            if(CouplingSettling(loco))
                throw new InvalidOperationException("The locomotive–tender coupling is still settling. Wait a few seconds and try again.");
            if(loco.rearCoupler.GetAirHoseConnectedTo()!=near||near.GetAirHoseConnectedTo()!=loco.rearCoupler)
                throw new InvalidOperationException("Connect the air hoses directly between this locomotive and its attached tender.");
        }
        private Plan At(float shift)
        {
            var positions=new Vector3[bogies.Length];
            for(int i=0;i<bogies.Length;i++)
            {
                var b=bogies[i];var points=b.Bogie.traveller.pointSet;double span=b.Span+shift*b.Direction;
                // Include body/coupling overhang, not merely the two bogies.
                float localZ=tender.transform.InverseTransformPoint(b.Pose.Position).z;
                float frontOverhang=tender.Bounds.max.z-localZ+.25f,rearOverhang=localZ-tender.Bounds.min.z+.25f;
                double low=span-(b.Direction>0?rearOverhang:frontOverhang),high=span+(b.Direction>0?frontOverhang:rearOverhang);
                if(low<0d||high>points.span)
                    throw new InvalidOperationException("Insufficient clear track beyond the tender; conversion cannot cross a track end or junction. ("+
                        (b.Bogie.isFrontBogie?"front":"rear")+" tender bogie on "+(b.Bogie.track?.name??"no track")+": piece "+points.span.ToString("F2")+
                        " m long, bogie at "+b.Span.ToString("F2")+" m, needs "+low.ToString("F2")+".."+high.ToString("F2")+" m, short by "+
                        (low<0d?-low:high-points.span).ToString("F2")+" m at its "+(low<0d?"start":"end")+")");
                var traveller=new PointSetTraveller(points);traveller.MoveToSpan(span);
                positions[i]=(Vector3)traveller.worldPosition+WorldMover.currentMove;
            }
            var front=Array.FindIndex(bogies,b=>b.Bogie.isFrontBogie);var rear=1-front;
            if(front<0)throw new InvalidOperationException("Native tender front bogie is unavailable.");
            var turn=Quaternion.LookRotation(positions[front]-positions[rear])*Quaternion.Inverse(Quaternion.LookRotation(bogies[front].Rail-bogies[rear].Rail));
            var oldMid=(bogies[0].Rail+bogies[1].Rail)*.5f;var mid=(positions[0]+positions[1])*.5f;
            return new Plan{Shift=shift,Position=mid+turn*(root.Position-oldMid),Rotation=turn*root.Rotation,Rail=positions,Turn=turn,
                Forward=(positions[front]-positions[rear]).normalized};
        }
        // A rigid body-length change extends the loco's coupling straight back
        // while the tender follows the rails, so even a gentle curve leaves a
        // drift that grows with the move: a 5 m move on a ~700 m radius measured
        // just over 5 cm (3.0.7.8, 2-2-2 -> 4-14-4). Keep the original 5 cm for
        // short moves; allow 2 cm per metre (about 1.1 degrees) on longer ones.
        internal float MaximumDriftM{get;private set;}
        internal static float CouplingDriftLimit(float shift)=>Mathf.Max(.05f,.02f*Mathf.Abs(shift));
        private void Prepare(float shift)
        {
            if(plans.ContainsKey(shift))return;
            var plan=At(shift);int steps=Mathf.Max(1,Mathf.CeilToInt(Mathf.Abs(shift)/.20f));
            for(int sample=0;sample<=steps;sample++)CheckSpace(At(shift*sample/steps));
            // Native couplings can remain Limited after adaptation; the tender
            // strengthener may instead lock them. Preserve either form. Refuse a curve where an
            // along-track move cannot retain their attachment (CouplingDriftLimit).
            foreach(var joint in joints)
            {
                var j=joint.Joint;
                var body=j.GetComponent<Rigidbody>();
                if(!((body==loco.rb&&j.connectedBody==tender.rb)||(body==tender.rb&&j.connectedBody==loco.rb)))
                    throw new InvalidOperationException("The native tender joint does not connect the expected locomotive.");
                Vector3 local=j.GetComponent<Rigidbody>()==loco.rb?joint.Connected:joint.Anchor;
                var old=tender.transform.TransformPoint(local);
                var moved=plan.Position+plan.Rotation*(Quaternion.Inverse(root.Rotation)*(old-root.Position));
                float drift=(moved-old-loco.transform.TransformVector(Vector3.forward*shift)).magnitude,limit=CouplingDriftLimit(shift);
                MaximumDriftM=Mathf.Max(MaximumDriftM,drift);
                if(drift>limit)
                {
                    var forward=loco.transform.forward;var error=loco.transform.InverseTransformVector(moved-old-loco.transform.TransformVector(Vector3.forward*shift));
                    float yaw=Vector3.SignedAngle(Vector3.ProjectOnPlane(forward,Vector3.up),Vector3.ProjectOnPlane(plan.Forward,Vector3.up),Vector3.up);
                    float pitch=(Mathf.Asin(Mathf.Clamp(plan.Forward.y,-1f,1f))-Mathf.Asin(Mathf.Clamp(forward.y,-1f,1f)))*Mathf.Rad2Deg;
                    throw new InvalidOperationException("This curve is too tight for an attached body-length conversion; use a straighter clear section. "+
                        "(coupling drift "+(drift*100f).ToString("F1")+" cm over a "+Mathf.Abs(shift).ToString("F2")+" m tender move; limit "+(limit*100f).ToString("F1")+" cm; "+
                        "drift in loco axes x "+(error.x*100f).ToString("F1")+" y "+(error.y*100f).ToString("F1")+" z "+(error.z*100f).ToString("F1")+" cm; "+
                        "tender rails vs loco: yaw "+yaw.ToString("F2")+" deg, pitch "+pitch.ToString("F2")+" deg; "+
                        "loco bogies "+string.Join(", ",loco.Bogies.Select(TrackOf))+"; tender bogies "+string.Join(", ",bogies.Select(b=>TrackOf(b.Bogie)))+")");
                }
            }
            plans.Add(shift,plan);
        }
        private void CheckSpace(Plan plan)
            => CheckClearance(loco,tender,tender.Bounds,plan.Position,plan.Rotation,plan.Shift);

        internal static void CheckClearance(TrainCar loco, TrainCar tender, Bounds bounds,
                                            Vector3 position, Quaternion rotation, float shift)
        {
            // Keep the rail bed/wheels below the body out of the solid-volume
            // query; check the complete upper body, buffers and swept sides.
            float minY=Mathf.Max(.5f,bounds.min.y);float maxY=bounds.max.y;
            var center=new Vector3(bounds.center.x,(minY+maxY)*.5f,bounds.center.z);
            var half=new Vector3(bounds.extents.x+.10f,(maxY-minY)*.5f,bounds.extents.z+.15f);
            // Post-processing volumes can use non-trigger mesh colliders to define
            // their visual bounds, including inside the Machine Factory roundhouse.
            int clearanceLayers=~LayerMask.GetMask("PostProcessing");
            foreach(var collider in Physics.OverlapBox(position+rotation*center,half,rotation,clearanceLayers,QueryTriggerInteraction.Ignore))
            {
                if((tender.interior!=null&&collider.transform.IsChildOf(tender.interior))||
                    (loco.interior!=null&&collider.transform.IsChildOf(loco.interior)))continue;
                var owner=TrainCar.Resolve(collider.gameObject);
                if(owner==loco||owner==tender||collider is TerrainCollider)continue;
                throw new InvalidOperationException("Clear the space around and behind the tender before converting body length. (blocked by "+
                    PathOf(collider.transform)+", layer "+LayerMask.LayerToName(collider.gameObject.layer)+", "+collider.GetType().Name+
                    ", car "+(owner!=null?owner.ID:"none")+", at tender move "+shift.ToString("F2")+" m)");
            }
        }
        internal (Vector3 Position, Quaternion Rotation, float Shift) PlannedTenderPose(float targetDelta)
        {
            float shift=-(loco.GetComponent<BodyLengthRestoration>()?.Layout?.CouplingShift??0f)-targetDelta;
            var plan=plans[shift];
            return (plan.Position,plan.Rotation,plan.Shift);
        }

        internal void RestoreRearAnchorForRecoupling()
        {
            var anchor = loco.RearCouplerAnchor;
            var previous = anchor.position;
            anchor.localPosition = originalRear;
            ZCouplersCompatibility.AnchorMoved(loco.rearCoupler, previous);
        }
        internal void Commit()
        {
            RequireConnections();float shift=loco.RearCouplerAnchor.localPosition.z-originalRear.z;
            if(Mathf.Abs(shift)<.00001f)return;
            if(!plans.TryGetValue(shift,out var plan))
            {var match=plans.Where(p=>Mathf.Abs(p.Key-shift)<.001f).ToArray();if(match.Length!=1)throw new InvalidOperationException("Unexpected rear-coupling change during conversion.");plan=match[0].Value;}
            CheckSpace(plan);placed=true;
            foreach(var entry in joints)if(entry.Joint.autoConfigureConnectedAnchor)entry.Joint.autoConfigureConnectedAnchor=false;
            foreach(var b in bogies)b.Bogie.PreventSlopePositionHolding();
            tender.SetTrack(bogies[0].Bogie.track,plan.Position+plan.Rotation*tender.Bounds.center,plan.Rotation*Vector3.forward);
            // SetTrack uses nearest discrete pointset samples. Retain its native
            // track setup, then publish exact interpolated spans and poses.
            tender.transform.SetPositionAndRotation(plan.Position,plan.Rotation);tender.rb.position=plan.Position;tender.rb.rotation=plan.Rotation;
            for(int i=0;i<bogies.Length;i++)
            {
                var b=bogies[i];b.Bogie.SetTrack(b.Bogie.track,b.Span+shift*b.Direction,b.Direction);
                b.Bogie.rb.position=plan.Rail[i]+plan.Turn*(b.Pose.Position-b.Rail);b.Bogie.rb.rotation=plan.Turn*b.Pose.Rotation;
                b.Bogie.rb.velocity=Vector3.zero;b.Bogie.rb.angularVelocity=Vector3.zero;
            }
            foreach(var entry in joints)
            {
                var j=entry.Joint;
                if(j.GetComponent<Rigidbody>()==loco.rb)j.anchor=entry.Anchor+Vector3.forward*shift;
                else j.connectedAnchor=entry.Connected+Vector3.forward*shift;
                if(j.autoConfigureConnectedAnchor!=entry.Auto)j.autoConfigureConnectedAnchor=entry.Auto;
            }
            tender.StopMovement();tender.rb.angularVelocity=Vector3.zero;tender.ForceOptimizationState(false);
            Physics.SyncTransforms();RequireConnections();
            if(loco.rearCoupler.hoseAndCock?.IsHoseConnected!=hose||near.hoseAndCock?.IsHoseConnected!=hose)
                throw new InvalidOperationException("Native tender hose connection changed during conversion.");
            if(loco.rearCoupler.state!=locoState||near.state!=nearState||loco.rearCoupler.IsCockOpen!=locoCock||near.IsCockOpen!=nearCock)
                throw new InvalidOperationException("Native tender chain/cock state changed during conversion.");
            Main.Logger.Log("Tender moved "+shift.ToString("F2")+" m for "+loco.ID+"'s body conversion; largest checked coupling drift "+(MaximumDriftM*100f).ToString("F1")+
                " cm; tender bogies "+string.Join(", ",bogies.Select(b=>TrackOf(b.Bogie)))+".");
        }
        internal void Rollback()
        {
            if(!placed)return;
            foreach(var entry in joints)if(entry.Joint!=null&&entry.Joint.autoConfigureConnectedAnchor)entry.Joint.autoConfigureConnectedAnchor=false;
            tender.transform.SetPositionAndRotation(root.Position,root.Rotation);root.Restore();
            foreach(var b in bogies){b.Bogie.PreventSlopePositionHolding();b.Bogie.SetTrack(b.Bogie.track,b.Span,b.Direction);b.Pose.Restore();}
            foreach(var entry in joints)if(entry.Joint!=null)
            {JointAnchorRestoration.Restore(entry.Joint,entry.Anchor,entry.Connected,entry.Auto);}
            Physics.SyncTransforms();placed=false;
        }
        public void Dispose(){if(active==this)active=null;}
    }
}
#endif
