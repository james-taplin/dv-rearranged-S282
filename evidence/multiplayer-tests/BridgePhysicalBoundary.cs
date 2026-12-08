// Explicit no-op boundary for RearrangedS282.Multiplayer/Bridge.Physical.cs.
// That partial is native integration (Harmony prefixes on native MP spawn,
// reflection into NetworkedCarSpawner, coroutines). It is exercised against the
// actual compiled bridge and archived native Multiplayer by
// Validate.MultiplayerPhysical.ps1, not by this managed transport/policy suite.
// Signatures and the spawnAcks type mirror the production partial so Bridge.cs
// and Packets.cs compile unchanged; BridgeProgram assertions are unchanged.
using System.Collections.Generic;
namespace RearrangedS282.Multiplayer
{
    public static partial class Bridge
    {
        private static readonly Dictionary<byte,Dictionary<string,long>> spawnAcks=new Dictionary<byte,Dictionary<string,long>>();
        private static void InitializePhysicalBridge(){}
        internal static void RemovePhysicalPatches(){}
        private static void StartPhysicalHost(){}
        private static void ClearNativeSpawns(){}
        private static void SendSpawnProfiles(MPAPI.Interfaces.IPlayer player){}
        private static void ReceiveSpawnProfile(SpawnProfilePacket packet){}
        private static void ReceiveRebuildIntent(BodyRebuildPacket packet){}
        private static void TickNativeSpawns(){}
    }
}
