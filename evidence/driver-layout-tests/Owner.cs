using System;
using System.Linq;
using UnityEngine;
#pragma warning disable CS0649 // Native fields outside this scoped layout path are deliberately unused.

namespace RearrangedS282
{
    internal partial class WheelRearranger : MonoBehaviour
    {
        internal TrainCar loco;
        internal Transform driveL,driveR,leftSideRod,rightSideRod,leftTwoAxleSideRod,rightTwoAxleSideRod,
            lfThreeAxleSideRod,lrThreeAxleSideRod,rfThreeAxleSideRod,rrThreeAxleSideRod;
        internal Transform firstLeftDriveWheel,secondLeftDriveWheel,thirdLeftDriveWheel,fourthLeftDriveWheel,
            firstRightDriveWheel,secondRightDriveWheel,thirdRightDriveWheel,fourthRightDriveWheel,fifthLeftDriveWheel,fifthRightDriveWheel;
        internal Transform driveAxle1,driveAxle2,driveAxle3,driveAxle4,driveAxle5,driveAxle6;
        internal Transform leftFirstBrakeCaliper,leftSecondBrakeCaliper,leftThirdBrakeCaliper,leftFourthBrakeCaliper,leftFifthBrakeCaliper,leftSixthBrakeCaliper,
            rightFirstBrakeCaliper,rightSecondBrakeCaliper,rightThirdBrakeCaliper,rightFourthBrakeCaliper,rightFifthBrakeCaliper,rightSixthBrakeCaliper;
        internal Transform leftFirstBrakeShoe,leftSecondBrakeShoe,leftThirdBrakeShoe,leftFourthBrakeShoe,
            rightFirstBrakeShoe,rightSecondBrakeShoe,rightThirdBrakeShoe,rightFourthBrakeShoe;
        internal Transform spark1L,spark2L,spark3L,spark4L,spark5L,spark6L,spark1R,spark2R,spark3R,spark4R,spark5R,spark6R;
        internal Mesh flangedDriver;
        private object curveGroups;
        private B99PhysicsState stage2Physics=new();
        internal float LastRadius;
        private void setWheelRadius(float radius)=>LastRadius=radius;
        internal void CachePitch()=>CacheDriverLayouts();
        internal void ApplyPitch(int id)=>ApplyDriverLayout(id);
        internal void SuspendPitch()=>SuspendDriverLayout();
        internal void DisposePitch()=>DisposeDriverLayouts();
        internal void AlignPitch(int id)=>AlignAdditionalPoweredAxles(id);
        internal bool CurveCacheCleared=>curveGroups==null;
        internal void SeedCurveCache()=>curveGroups=new object();
        // Mirrors WheelRearranger.Adriatic.FourthDriverRod: the rear rod again, 4 mm outside.
        private Transform FourthDriverRod(Transform rear)
        {
            var rod=new GameObject("[Rearranged fourth coupling rod]").transform;rod.SetParent(rear.parent,false);
            rod.localPosition=rear.localPosition;rod.localRotation=rear.localRotation;rod.localScale=rear.localScale;
            rod.gameObject.AddComponent<MeshFilter>().sharedMesh=rear.GetComponent<MeshFilter>().sharedMesh;rod.localPosition+=Vector3.right*.004f;return rod;
        }
        internal int CachedPitchMeshCount=>pitchRodMeshes.Count;
    }
    internal enum WheelArrangementType{s440=0,s442=1,s444=2,s460=3,s280Big=12,s282Big=13,s284Big=14,s260=34,s240=35,s222=36,s262=44,s482Big=48,s462Scotch=49,s462Alternate=51,s422=54,s264=58,s264T=59,s282T=60}
    internal static class WheelArrangement
    {
        internal static string[] WheelArrangementNames=Enumerable.Range(0,49).Select(i=>"fixture "+i).ToArray();
        // Mirrors WheelArrangement.IsScotchGliderVariant (81b4188e) for WheelRearranger.Additional.cs.
        internal static bool IsScotchGliderVariant(int id)=>id==(int)WheelArrangementType.s462Scotch||id==(int)WheelArrangementType.s462Alternate;
        // Mirrors WheelArrangement.IsSingleDriver (2-2-2 Super Single and 4-2-2 Stirling Single).
        internal static bool IsSingleDriver(int id)=>id==(int)WheelArrangementType.s222||id==(int)WheelArrangementType.s422;
        // Mirrors WheelArrangement.IsAdriaticDrive (2-6-4, 2-6-4T and 2-8-2T Mikado Tank).
        internal static bool IsAdriaticDrive(int id)=>id>=(int)WheelArrangementType.s264&&id<=(int)WheelArrangementType.s282T;
    }
    internal sealed class B99PhysicsState{internal float DriverRadius=.712f;}
}
internal sealed class TrainCar{internal FixtureLivery carLivery;}
internal sealed class FixtureLivery{internal GameObject prefab;}
