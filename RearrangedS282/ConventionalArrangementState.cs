#if B99_ALL_STANDARD
using System;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace RearrangedS282
{
    // Identity and selection policy is separate from Unity initialization. A
    // pending choice survives saving, while an explicit radio choice replaces it.
    internal sealed class ConventionalArrangementState
    {
        internal const string SaveKey = "RearrangedS282";
        internal const int SaveVersion = 1;
        private JToken unrecognizedPayload;
        private JToken retainedPhysicalPayload;
        internal string Guid { get; private set; }
        internal bool HasSelection { get; private set; }
        internal bool Randomized { get; private set; }
        // James, 16 Dec 2026: a newly spawned normal S282 (not a save, pool restore or unique car),
        // random arrangement or not. Fresh spawns take the tender chosen for their arrangement.
        internal bool Fresh { get; private set; }
        internal int? PendingId { get; private set; }
        internal int AppliedId { get; private set; } = (int)WheelArrangementType.s282;
        internal bool ManagedStockOverride {get;private set;}
        // A saved locomotive reset to the native 2-8-2 while loading: it also takes the native tender.
        internal bool NativeReset { get; private set; }

        internal bool BeginIdentity(string guid)
        {
            if (string.IsNullOrEmpty(guid) || string.Equals(Guid, guid, StringComparison.Ordinal)) return false;
            Reset();
            Guid = guid;
            return true;
        }

        internal void Reset()
        {
            Guid = null;
            HasSelection = false;
            Randomized = false;
            Fresh = false;
            NativeReset = false;
            ManagedStockOverride=false;
            PendingId = null;
            AppliedId = (int)WheelArrangementType.s282;
            unrecognizedPayload = null;
            retainedPhysicalPayload = null;
        }

        internal void SelectInitial(Settings settings, Random random, bool allowRandom = true)
        {
            if (HasSelection) return;
            Randomized = allowRandom && settings?.spawnRandomWA == true;
            Fresh = allowRandom;
            PendingId = Randomized ? settings.PickRandomArrangement(random) : (int)WheelArrangementType.s282;
            HasSelection = true;
            ManagedStockOverride=PendingId==10&&allowRandom&&settings!=null&&settings.spawnRandomWA&&settings.RemoveTrailingTruck(10);
        }

        // Unknown/corrupt future data is retained verbatim until the player
        // explicitly chooses a supported arrangement.
        internal bool LoadPayload(JToken payload)
        {
            retainedPhysicalPayload=null;
            ManagedStockOverride=false;
            NativeReset = false;
            HasSelection = true;
            Randomized = false;
            Fresh = false;
            if (payload == null)
            {
                // A save predating this extension is an existing stock car,
                // not a new spawn to randomize retroactively.
                PendingId = (int)WheelArrangementType.s282;
                unrecognizedPayload = null;
                return true;
            }
            var data = payload as JObject;
            var version = data?["version"];
            var arrangement = data?["arrangement"];
            if (version?.Type == JTokenType.Integer && arrangement?.Type == JTokenType.Integer &&
                int.TryParse(version.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int format) &&
                int.TryParse(arrangement.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) &&
                format == SaveVersion && WheelArrangement.IsSupportedId(id))
            {
                PendingId = id;
                retainedPhysicalPayload=data["bodyLength"]?.DeepClone();
                ManagedStockOverride=id==10&&data["managedStock"]?.Type==JTokenType.Boolean&&(bool)data["managedStock"];
                unrecognizedPayload = null;
                return true;
            }
            PendingId = null;
            unrecognizedPayload = payload.DeepClone();
            return false;
        }

        internal void SelectNativeReset() { LoadPayload(null); NativeReset = true; }

        internal void RecordApplied(int id,bool managedStockOverride=false)
        {
            if (!WheelArrangement.IsSupportedId(id)) throw new ArgumentOutOfRangeException(nameof(id));
            AppliedId = id;
            ManagedStockOverride=id==10&&managedStockOverride;
            HasSelection = true;
            Randomized = false;
            Fresh = false;
            NativeReset = false;
            PendingId = null;
            unrecognizedPayload = null;
            retainedPhysicalPayload = null;
        }

        internal JToken SavePayload()
        {
            if(unrecognizedPayload!=null)return unrecognizedPayload.DeepClone();
            var data=new JObject
            {
                ["version"] = SaveVersion,
                ["arrangement"] = PendingId ?? AppliedId
            };
            if(ManagedStockOverride)data["managedStock"]=true;
            if(retainedPhysicalPayload!=null)data["bodyLength"]=retainedPhysicalPayload.DeepClone();
            return data;
        }
    }
}
#endif
