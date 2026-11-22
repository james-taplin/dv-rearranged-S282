using System;
using System.Collections.Generic;
using UnityEngine;
namespace RearrangedS282
{
    // Just enough of the real owner for the production hidden-linkage and reverser-link partials.
    internal partial class WheelRearranger : MonoBehaviour
    {
        internal Transform driveL, driveR, lubricator, malletRearL, malletRearR, bigRearL, bigRearR;
        private readonly List<Transform> pacificHudsonReachSupports = new();
        internal static bool IsBigMallet(int id) => id == 41 || id == 42 || id == 45 || id == 46;
        internal Transform CurrentBigMalletRearDrive(bool left) => left ? bigRearL : bigRearR;
        internal void CacheFixture() => CacheHiddenLinkageFrames();
        internal void ApplyFixture(int id) { ApplyHiddenNativeLinkages(id); ApplyReverserLinks(id); }
        internal void SuspendFixture() { SuspendHiddenNativeLinkages(); SuspendReverserLinks(); }
        internal int LinkObjects => reverserLinkObjects.Count;
    }
    internal sealed partial class MeshFinder
    {
        internal static readonly MeshFinder Instance = new();
        internal Mesh ReadableRetargetMesh(Mesh source) => source.isReadable ? UnityEngine.Object.Instantiate(source) : null;
    }
}
