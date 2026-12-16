#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // Articulated live-steam, receiver and exhaust routes (3.2.0, design brief of
    // 2 Dec 2026). Iron sections with separate joint centres: a curve changes the
    // direction of a link or the overlap inside a gland, never the shape of a
    // casting. Pure geometry in the steam body frame (MovingParts_LOD0, +Z
    // pilot, +Y up); inputs are the actual chests at rest, limits are the native
    // ironwork that stays on the boiler in every articulated layout (LMS LOD0).
    internal static class ArticulatedSteamRoute
    {
        internal enum Owner { Body, Rear, Middle, Front }

        internal const float BoardUnderside = 1.91f, BoardEdge = 1.17f;
        internal const float ReservoirOuterX = 1.02f, ReservoirBottom = 1.61f;
        internal const float LubricatorBottom = 1.80f;
        internal const float FrameCrossTop = 1.20f;        // body cross member, centreline z 6.5..7.6
        internal const float AshPanFront = 2.95f;
        internal const float FireboxBracketBottom = 1.27f; // brackets either side of the firebox, z~1-2.5          // firebox/ash pan fills the centre behind this
        internal const float SmokeboxFrontUnderside = 1.754f, SmokeboxRearUnderside = 1.80f, SmokeboxStep = 9.6f;
        internal const float SmokeboxFrontLimit = 10.05f;  // compressor z10.155, front boiler support z10.48
        internal const float NativeChestZ = 9.49695f, NativeGuideYokeFront = 8.92f;
        internal const float BallRatio = 1.42f, ReceiverRatio = 1.3f, ExhaustRatio = 1.0f;
        internal const float HousingRatio = 1.22f, HousingDepth = 1.6f;
        internal const float DefaultChestInnerX = .75f;
        internal const float BoardClearRunX = 1.0f; // clear of the native air-pump pipes (|x| to ~.87) beneath the board
        internal const float NominalLinkM = 2.0f;

        internal sealed class Chest
        {
            internal Owner Owner;
            internal int Side;
            internal Vector3 Top, Face, Outward = Vector3.right, Up = Vector3.up, Forward = Vector3.forward;
            internal float Scale = 1f;
            internal float InnerX = DefaultChestInnerX;
            internal Vector3 ManifoldInlet, ManifoldForward = Vector3.forward;
            internal bool HasManifold;
        }

        internal sealed class Input
        {
            internal int Id;
            internal bool Compound, BoardClear;
            internal float Radius, RockerLeanM, BoilerAdvance;
            internal List<Chest> Chests = new List<Chest>();
            internal Vector3 FrontPin;
            internal Vector3? MiddlePin;
            internal Vector3[] NeckStart = new Vector3[2], NeckDirection = new Vector3[2]; // index 0 left (-X), 1 right
            // Native body z -> presented body z (BodyLengthLayout.MapZ); identity on the stock body.
            // The route's own frame stations (pedestal windows) do not use it: that frame never moves.
            internal Func<float, float> MapZ;
        }

        internal sealed class Run
        {
            internal string Name; internal Owner Owner; internal Vector3[] Points; internal float Radius;
            internal bool CapStart, CapEnd;
        }
        // Lathe casting fixed to an owner: flange, gland follower or branch boss.
        internal sealed class Casting
        {
            internal string Name; internal Owner Owner; internal Vector3 Centre, Axis; internal Vector2[] Stations;
            internal bool OriginalCollar; internal float CollarRadius;
        }
        // Socket housing bolted to its owner. Axis points from the ball centre
        // into the housing (towards the pipe the owner carries).
        internal sealed class Joint
        {
            internal string Name; internal Owner Owner; internal Vector3 Centre, Axis; internal float PipeRadius;
            internal float BallRadius => PipeRadius * BallRatio;
            internal bool Ball = true;
            internal bool Cup; // seat below the ball: the pipe it carries leaves square to the arm
        }
        // Long link and short rocker across one moving boundary: three ball
        // centres (fixed socket S, floating knuckle K, chest C).
        internal sealed class Rocker
        {
            internal string Name; internal int Side; internal Owner Fixed, Chest; internal bool Tee;
            internal Vector3 Socket, Port, RestKnuckle, ChestOutward;
            internal float Link, Arm, Radius;
        }
        // Telescopic span: barrel anchored at A, packed sleeve anchored at B.
        internal sealed class Slip
        {
            internal string Name; internal Owner A, B; internal Vector3 RestA, RestB;
            internal float Radius, SleeveRadius, SleeveLength, BarrelLength;
            internal bool SleeveSwings; // ball at B: sleeve follows the span; otherwise bolted to B's owner
            internal float GlandLength; // swinging sleeve only: >0 keeps a plain tube from B with the gland at its mouth
            internal float RestLength => (RestB - RestA).magnitude;
        }

        internal sealed class Design
        {
            internal string Family;
            internal float FixedX, FixedY, LinkY, ReceiverY, Radius, RockerLeanM;
            internal float FrontPinZ, BoilerAdvance;
            internal readonly List<Run> Runs = new List<Run>();
            internal readonly List<Casting> Castings = new List<Casting>();
            internal readonly List<Joint> Joints = new List<Joint>();
            internal readonly List<Rocker> Rockers = new List<Rocker>();
            internal readonly List<Slip> Slips = new List<Slip>();
            internal readonly List<string> Notes = new List<string>();
            internal readonly List<(int Side, Owner Owner, Vector3 Socket)> Sockets = new List<(int, Owner, Vector3)>();
        }

        internal static float EngineTop(Chest c) => c.Top.y + .035f;

        // James, 2 Dec 2026: the front saddle arms (and, on curves, the exhaust slip and
        // receiver barrels) pass through the native frame box between the frames (s282a_body,
        // x +/-.517, y .852..1.946, z1.82..10.505; its inner walls stand at |x| .219). As on the
        // three-cylinder conversions (ThreeCylinderBodyCut), the box is opened from just behind
        // the first pipe inside it, and the boiler is carried on thin outer plates
        // (x .492..517) everywhere from the cut to short of the air pump except where a pipe
        // crosses them (front-engine pipes with their swing). Values in the route's (car) frame; Open is false when nothing
        // enters the box.
        internal const float FrameBoxHalfWidth = .517f, FrameBoxBottom = .852f, FrameBoxTop = 1.946f, FrameBoxRear = 1.82f, FrameBoxFront = 10.505f;
        internal const float FramePlateInnerX = FrameBoxHalfWidth - .025f, FramePlateFrontLimit = 9.88f; // short of the air pump (ThreeCylinderBodyCut.AirPumpRearZ - .03)
        internal const float FrameOpeningMargin = .10f, FramePlateMargin = .05f, FramePlateSwing = .03f, FramePlateSwingSine = .0523f /* sin 3 deg */, FramePlateShortest = .15f;
        internal struct FrameOpening { internal bool Open; internal float CutZ; internal List<(float Rear, float Front)> Plates; }
        internal static FrameOpening FrameBoxOpening(Design design)
        {
            float cut = float.PositiveInfinity;
            var blocked = new List<(float, float)>();
            // Any pipe inside the box sets the cut (the cut leaves an end face that a static
            // pipe running back through it would cross); only front-engine pipes, which
            // swing, need the plates' sideways allowance, and every pipe crossing the plate
            // band blocks the plates there.
            bool front = false;
            void Point(Vector3 p, float r)
            {
                if (p.y + r < FrameBoxBottom || p.y - r > FrameBoxTop || p.z + r < FrameBoxRear + .6f || p.z - r > FrameBoxFront + design.BoilerAdvance) return;
                float x = Math.Abs(p.x);
                if (x - r >= FrameBoxHalfWidth) return;
                cut = Math.Min(cut, p.z - r - FrameOpeningMargin);
                // Front-engine pipes swing about the front pin: keep the plates clear of them
                // sideways by their sweep at the design curve yaw too.
                float swing = front ? FramePlateSwing + Math.Abs(p.z - design.FrontPinZ) * FramePlateSwingSine : FramePlateSwing;
                if (x + r + swing > FramePlateInnerX) blocked.Add((p.z - r - FramePlateMargin, p.z + r + FramePlateMargin));
            }
            void Segment(Vector3 a, Vector3 b, float r)
            {
                int steps = Math.Max(1, (int)Math.Ceiling((b - a).magnitude / .02f));
                for (int i = 0; i <= steps; i++) Point(a + (b - a) * (i / (float)steps), r);
            }
            bool Moves(Owner o) => o == Owner.Front;
            foreach (var run in design.Runs) { front = Moves(run.Owner); for (int i = 0; i + 1 < run.Points.Length; i++) Segment(run.Points[i], run.Points[i + 1], run.Radius); }
            foreach (var slip in design.Slips) { front = Moves(slip.A) || Moves(slip.B); Segment(slip.RestA, slip.RestB, Math.Max(slip.Radius, slip.SleeveRadius) * 1.15f); }
            foreach (var joint in design.Joints) { front = Moves(joint.Owner); Point(joint.Centre, joint.BallRadius * HousingRatio); }
            foreach (var casting in design.Castings)
            {
                if (casting.Stations == null) continue;
                front = Moves(casting.Owner);
                float r = 0f, half = 0f;
                foreach (var s in casting.Stations) { r = Math.Max(r, s.y); half = Math.Max(half, Math.Abs(s.x)); }
                Segment(casting.Centre - casting.Axis * half, casting.Centre + casting.Axis * half, r);
            }
            foreach (var rocker in design.Rockers)
            {
                front = Moves(rocker.Fixed) || Moves(rocker.Chest);
                Segment(rocker.Socket, rocker.RestKnuckle, rocker.Radius); Segment(rocker.RestKnuckle, rocker.Port, rocker.Radius);
            }
            if (float.IsInfinity(cut)) return new FrameOpening { Plates = new List<(float, float)>() };
            // Plates: [cut, front limit] less the blocked spans.
            var plates = new List<(float Rear, float Front)>();
            float start = cut;
            foreach (var (lo, hi) in blocked.OrderBy(b => b.Item1))
            {
                if (lo > start && Math.Min(lo, FramePlateFrontLimit) - start >= FramePlateShortest) plates.Add((start, Math.Min(lo, FramePlateFrontLimit)));
                start = Math.Max(start, hi);
            }
            if (FramePlateFrontLimit - start >= FramePlateShortest) plates.Add((start, FramePlateFrontLimit));
            return new FrameOpening { Open = true, CutZ = cut, Plates = plates };
        }

        internal static Design Build(Input input)
        {
            if (input == null || input.Chests.Count < 4) throw new ArgumentException("Articulated steam route needs at least two chests per side.");
            float r = input.Radius;
            var design = new Design { Radius = r, FrontPinZ = input.FrontPin.z, RockerLeanM = input.RockerLeanM, BoilerAdvance = input.BoilerAdvance };
            var swinging = input.Chests.Where(c => c.Owner == Owner.Front || c.Owner == Owner.Middle).ToArray();
            var fixedChests = input.Chests.Where(c => c.Owner == Owner.Body || c.Owner == Owner.Rear).ToArray();
            if (swinging.Length == 0 || fixedChests.Length == 0) throw new ArgumentException("Articulated steam route needs fixed and swinging chests.");
            bool triplex = input.Chests.Any(c => c.Owner == Owner.Middle);
            design.Family = input.Compound ? "compound receiver" : triplex ? "simple three-engine feed" : "simple two-engine feed";

            // Corridor. Simple: the link takes the low line just over the
            // swinging chests; the fixed run sits one pipe higher, under the
            // board and outboard of the reservoirs. Compound: the fixed HP feed
            // itself takes the low line over the swinging LP engine.
            float top = swinging.Max(EngineTop);
            float ceiling = BoardUnderside - .02f - r;
            if (input.Compound)
            {
                design.FixedY = Math.Min(ceiling, top + .04f + r);
                design.LinkY = design.FixedY;
            }
            else
            {
                design.LinkY = top + r;
                design.FixedY = design.LinkY + 2f * r + .035f;
                if (design.FixedY > ceiling) { design.FixedY = ceiling; design.LinkY = Math.Max(top + r - .02f, ceiling - 2f * r - .03f); }
            }
            design.FixedX = Math.Max(1.13f, ReservoirOuterX + .025f + r);
            if (design.FixedY + r > LubricatorBottom - .008f) design.FixedX = Math.Max(design.FixedX, BoardEdge + r + .012f);
            // James, 7 Dec 2026: tanks and lubricator raised onto the boards on the
            // multiplex layouts; the whole fixed run (tees and drops too) comes inboard.
            if (input.BoardClear) design.FixedX = BoardClearRunX;

            foreach (int side in new[] { -1, 1 })
            {
                var rear = fixedChests.Where(c => c.Side == side).OrderBy(c => c.Top.z).First();
                var body = BodyRun(input, design, side, rear);
                design.Runs.Add(body);
                design.Sockets.Add((side, rear.Owner, rear.Top));
                if (!input.Compound)
                {
                    var chests = swinging.Where(c => c.Side == side).OrderBy(c => c.Face.z).ToArray();
                    // Body feeds the first swinging engine behind the boiler; a
                    // triplex branches on the middle engine and crosses its pin.
                    // James, 16 Dec 2026 (simple Fat Fellow): the run carrying the first link's tee rides
                    // on the rear engine with the rear chest (SwingFixedRun), so its socket does too.
                    Owner fixedOwner = rear.Owner; Chest previous = null;
                    float earliest = body.Points[body.Points.Length - 3].z + .70f;
                    foreach (var chest in chests)
                    {
                        if (previous != null)
                        {
                            earliest = previous.Face.z + 1.05f;
                            fixedOwner = previous.Owner;
                        }
                        // The span rotates about the pin of the engine carrying the chest.
                        var pivot = chest.Owner == Owner.Middle && input.MiddlePin.HasValue ? input.MiddlePin.Value : input.FrontPin;
                        AddRocker(design, side, chest, fixedOwner, earliest, previous, pivot);
                        design.Sockets.Add((side, chest.Owner, chest.Face));
                        previous = chest;
                    }
                }
                else foreach (var chest in swinging.Where(c => c.Side == side)) design.Sockets.Add((side, chest.Owner, chest.Face));
                if (rear.Owner != Owner.Body)
                {
                    // James, 16 Dec 2026 (simple Fat Fellow): simple layouts part at the rear chest on
                    // tight curves too. Their first link tees off this run, so the swing ends just
                    // ahead of that tee and the run from there aft rides on the rear engine.
                    float? teeZ = null;
                    foreach (var rocker in design.Rockers)
                        if (rocker.Side == side && rocker.Tee) teeZ = Math.Max(teeZ ?? float.MinValue, rocker.Socket.z - RockerTeeBackM);
                    SwingFixedRun(design, side, body, rear.Owner, teeZ);
                }
            }
            if (input.Compound) AddReceiver(input, design);
            AddFrontExhaust(input, design);
            return design;
        }

        // Retained neck, prompt turn under the board into the fixed run, aft to
        // the rear chest's original manifold.
        private static Run BodyRun(Input input, Design design, int side, Chest rear)
        {
            int index = side > 0 ? 1 : 0;
            var start = input.NeckStart[index]; var direction = input.NeckDirection[index];
            float x = side * design.FixedX, y = design.FixedY;
            var low = direction.y < -.3f ? start + direction * ((y - start.y) / direction.y) : new Vector3(start.x, y, start.z);
            var turn = new Vector3(x, y, low.z - .42f);
            if (!rear.HasManifold) throw new ArgumentException("Rear chest manifold inlet is unavailable.");
            var inlet = rear.ManifoldInlet; var forward = Unit(rear.ManifoldForward);
            var points = new List<Vector3> { start, low, turn };
            if (forward.y > .9f)
            {
                // Chest-top seat (no original manifold): the run comes aft just
                // high enough to turn straight down onto a boss on the chest,
                // whose casing top stands ~.05 m above the recorded socket.
                float high = Math.Max(y, inlet.y + 1.6f * design.Radius);
                var descendTop = new Vector3(x, high, inlet.z + .45f);
                if (descendTop.z < turn.z - .05f) points.Add(descendTop);
                points.Add(new Vector3(inlet.x, high, inlet.z)); points.Add(inlet);
                design.Castings.Add(new Casting { Name = (side > 0 ? "right" : "left") + " rear chest feed boss", Owner = rear.Owner, Centre = inlet - Vector3.up * .04f, Axis = Vector3.up, Stations = Boss(design.Radius, .10f) });
            }
            else
            {
                var lead = inlet + forward * .35f;
                var descend = new Vector3(x, y, lead.z + .55f);
                if (descend.z < turn.z - .05f) points.Add(descend);
                points.Add(lead); points.Add(inlet);
            }
            return new Run { Name = (side > 0 ? "right" : "left") + " fixed live-steam run", Owner = Owner.Body, Points = points.ToArray(), Radius = design.Radius };
        }

        // James, 14 Dec 2026 (2-10-10-2 on an extreme curve): since 3.2.2 rail
        // steering yaws and shifts the rear engine root under the boiler, and the
        // rear chest manifold rides on it, so a body-fixed outboard run parts from
        // it. Keep the neck and its turn on the boiler, swing the straight run on a
        // ball just behind the smokebox collar through a packed expansion sleeve
        // between them, to a ball on the rear chest at its manifold inlet. Same
        // swinging slip as the front exhaust. Simple layouts carry their front link
        // tee on this run (AddRocker: socket .66 m aft, boss .24 m long): the run
        // and the swing ends on a ball just ahead of it (teeZ, the foremost tee):
        // the corridor from that ball aft, the tee and the rear chest ride on the
        // rear engine together.
        internal const float GlandSleeveLength = .36f, ChestRiseM = .30f;
        // AddRocker: tee .66 m behind the link socket, boss .24 m long; the ball sits .10 m ahead of the boss.
        internal const float RockerTeeBackM = .66f, TeeClearM = .12f + .10f;
        private static void SwingFixedRun(Design design, int side, Run body, Owner rearOwner, float? teeZ = null)
        {
            var p = body.Points;
            if (p.Length < 5) { design.Notes.Add($"{SideName(side)} outboard run too short to swing; left fixed"); return; }
            float r = body.Radius, ball = r * BallRatio, housing = HousingDepth * ball, elbow = r * 2.25f + .03f;
            // James, 14 Dec 2026: the pipe must not bend along its length. One straight
            // line from the collar turn to a ball on the rear chest itself, at the last
            // bend before the manifold inlet (or the drop onto the chest-top boss); the
            // sleeve only slides on that line.
            var turn = p[2]; var inlet = p[p.Length - 1]; var corner = p[p.Length - 2];
            if (teeZ.HasValue) { SwingToTee(design, side, body, rearOwner, teeZ.Value); return; }
            // A manifold inlet sits above the corridor: rising the whole line to it met a
            // native body bracket at z7.15 on the left (37/41/42/45/52, curve lab). Keep
            // the line level and seat the ball just ahead of the chest, which carries the
            // short rise into the manifold.
            bool rise = Math.Abs(corner.y - turn.y) > .02f && Math.Abs(Unit(inlet - corner).y) < .5f;
            var b = rise ? new Vector3(corner.x, turn.y, corner.z + ChestRiseM) : corner;
            var dir = Unit(b - turn); var stub = rise ? Unit(corner - b) : Unit(inlet - corner);
            var collarEnd = turn + dir * elbow; var a = collarEnd + dir * housing;
            float span = Vector3.Dot(b - a, dir);
            if (span < 1.0f) { design.Notes.Add($"{SideName(side)} outboard run has {span:0.00} m for an expansion sleeve; left fixed"); return; }
            design.Runs.Remove(body);
            design.Runs.Add(new Run { Name = SideName(side) + " live-steam collar run", Owner = Owner.Body, Points = new[] { p[0], p[1], turn, collarEnd }, Radius = r });
            // Short stub from the ball into the chest. Keeps the name that seats the
            // original rear feed collar on the manifold.
            design.Runs.Add(new Run { Name = SideName(side) + " fixed live-steam run", Owner = rearOwner, Points = rise ? new[] { b, corner, inlet } : new[] { b, inlet }, Radius = r });
            design.Joints.Add(new Joint { Name = SideName(side) + " smokebox collar ball", Owner = Owner.Body, Centre = a, Axis = -dir, PipeRadius = r });
            // Cup seat (clear of the pipe on the far side at any angle) unless straight through.
            design.Joints.Add(new Joint { Name = SideName(side) + " rear feed ball", Owner = rearOwner, Centre = b, Axis = stub, PipeRadius = r, Cup = Vector3.Dot(stub, dir) < .97f });
            // Gland a quarter-span from the rear ball: at mid-span its flange met
            // the front engine's lifting-arm supports (z7.0-7.4 on 37/42/45/52).
            float sleeve = Math.Min(span * .5f, Math.Max(GlandSleeveLength + .15f, span * .25f));
            design.Slips.Add(new Slip { Name = SideName(side) + " outboard live-steam slip", A = Owner.Body, B = rearOwner, RestA = a, RestB = b, Radius = r * .92f,
                SleeveRadius = r * .92f * 1.32f, SleeveLength = sleeve, GlandLength = GlandSleeveLength,
                // Half the sleeve inserted at rest: R35 stretches the 2-10-10-2 outer run
                // 319 mm and compresses the inner 65 mm (articulated curve lab).
                BarrelLength = span - sleeve + Math.Max(.6f * GlandSleeveLength, .5f * sleeve), SleeveSwings = true });
        }
        // Simple layouts: the swinging slip runs straight aft along the corridor from the collar ball
        // to a straight-through ball ahead of the link tee; the rest of the run is the rear engine's.
        private static void SwingToTee(Design design, int side, Run body, Owner rearOwner, float teeZ)
        {
            var p = body.Points; var turn = p[2];
            float r = body.Radius, ball = r * BallRatio, housing = HousingDepth * ball, elbow = r * 2.25f + .03f;
            var b = new Vector3(turn.x, turn.y, teeZ + TeeClearM);
            var tail = p.Skip(3).Where(q => q.z < b.z - .05f).ToList();
            if (tail.Count == 0) { design.Notes.Add($"{SideName(side)} link tee leaves no run behind it; left fixed"); KeepTeeOnBoiler(design, side); return; }
            var dir = Unit(b - turn);
            var collarEnd = turn + dir * elbow; var a = collarEnd + dir * housing;
            float span = Vector3.Dot(b - a, dir);
            if (span < 1.0f) { design.Notes.Add($"{SideName(side)} outboard run has {span:0.00} m ahead of the link tee for an expansion sleeve; left fixed"); KeepTeeOnBoiler(design, side); return; }
            design.Runs.Remove(body);
            design.Runs.Add(new Run { Name = SideName(side) + " live-steam collar run", Owner = Owner.Body, Points = new[] { p[0], p[1], turn, collarEnd }, Radius = r });
            // Keeps the name that seats the original rear feed collar on the manifold.
            design.Runs.Add(new Run { Name = SideName(side) + " fixed live-steam run", Owner = rearOwner, Points = new[] { b }.Concat(tail).ToArray(), Radius = r });
            var stub = Unit(tail[0] - b);
            design.Joints.Add(new Joint { Name = SideName(side) + " smokebox collar ball", Owner = Owner.Body, Centre = a, Axis = -dir, PipeRadius = r });
            design.Joints.Add(new Joint { Name = SideName(side) + " rear feed ball", Owner = rearOwner, Centre = b, Axis = stub, PipeRadius = r, Cup = Vector3.Dot(stub, dir) < .97f });
            float sleeve = Math.Min(span * .5f, Math.Max(GlandSleeveLength + .15f, span * .25f));
            design.Slips.Add(new Slip { Name = SideName(side) + " outboard live-steam slip", A = Owner.Body, B = rearOwner, RestA = a, RestB = b, Radius = r * .92f,
                SleeveRadius = r * .92f * 1.32f, SleeveLength = sleeve, GlandLength = GlandSleeveLength,
                BarrelLength = span - sleeve + Math.Max(.6f * GlandSleeveLength, .5f * sleeve), SleeveSwings = true });
        }
        // The run stays on the boiler: so do the tee, its link feed and socket.
        private static void KeepTeeOnBoiler(Design design, int side)
        {
            foreach (var rocker in design.Rockers.Where(k => k.Side == side && k.Tee))
            {
                rocker.Fixed = Owner.Body;
                foreach (var run in design.Runs) if (run.Name == rocker.Name + " link feed") run.Owner = Owner.Body;
                foreach (var casting in design.Castings) if (casting.Name == rocker.Name + " branch boss") casting.Owner = Owner.Body;
                foreach (var joint in design.Joints) if (joint.Name == rocker.Name + " link socket") joint.Owner = Owner.Body;
            }
        }
        private static string SideName(int side) => side > 0 ? "right" : "left";
        // Swinging sleeve with a plain tube from its ball and the packed gland
        // at its mouth (x = length); bore 10% over the barrel as Gland.
        internal static Vector2[] MouthGland(float pipe, float length, float gland)
        {
            float tube = pipe * 1.10f, body = pipe * 1.32f, flange = pipe * 1.56f, g = length - gland;
            return new[] {
                new Vector2(0f, tube), new Vector2(g - .006f, tube), new Vector2(g, flange), new Vector2(g + .03f, flange), new Vector2(g + .036f, body * 1.02f),
                new Vector2(g + .046f, body), new Vector2(length - .05f, body), new Vector2(length - .04f, flange), new Vector2(length - .004f, flange),
                new Vector2(length, tube) };
        }

        internal const float DesignYawDeg = 8f, ReachReserveM = .03f;
        // Distance range between the fixed socket and the chest ball while the
        // chest swings about its pin through the design yaw.
        internal static (float Min, float Max) Sweep(Vector3 socket, Vector3 port, Vector3 pivot)
        {
            float min = float.PositiveInfinity, max = 0f;
            for (int i = -8; i <= 8; i++)
            {
                float a = DesignYawDeg * i / 8f * (float)Math.PI / 180f;
                var d = port - pivot;
                var turned = pivot + new Vector3(d.x * (float)Math.Cos(a) + d.z * (float)Math.Sin(a), d.y, -d.x * (float)Math.Sin(a) + d.z * (float)Math.Cos(a));
                float distance = (turned - socket).magnitude;
                min = Math.Min(min, distance); max = Math.Max(max, distance);
            }
            return (min, max);
        }

        private static void AddRocker(Design design, int side, Chest chest, Owner fixedOwner, float earliest, Chest previous, Vector3 pivot)
        {
            float r = design.Radius, ball = r * BallRatio;
            var outward = Unit(chest.Outward); var up = Unit(chest.Up); var forward = Unit(chest.Forward);
            // Flanged cup square to the chest face seats the ball from inboard;
            // its rim stays inboard of the ball's equator so the rocker leaving
            // upwards clears it.
            var port = chest.Face + outward * (.045f + .9f * ball);
            float rise = Math.Max(.16f, design.LinkY - port.y);
            // Rocker stands slightly outboard (yaw tilts it inboard over the
            // chest) and trails aft, so link and rocker meet at an open angle:
            // two tubes on one ball overlap outside it once folded below ~90°.
            // James, 7 Dec 2026: lean inboard where the casing allows (RockerLeanM), pulling the link in twice as far.
            var knuckle = port + up * rise + outward * (.06f - 2f * design.RockerLeanM) - forward * (.25f * rise);
            knuckle.y = port.y + rise;
            float arm = (knuckle - port).magnitude;
            float sx = side * Math.Max(Math.Abs(knuckle.x) - .04f, design.FixedX + .20f);
            float longest = Math.Max(.9f, Math.Min(knuckle.z - earliest, 2.8f));
            float link = Math.Min(NominalLinkM, longest);
            Vector3 socket = default;
            for (; ; link += .1f)
            {
                socket = new Vector3(sx, knuckle.y, knuckle.z - link);
                var reach = Sweep(socket, port, pivot);
                float actual = (knuckle - socket).magnitude;
                if ((reach.Max <= actual + arm - ReachReserveM && reach.Min >= Math.Abs(actual - arm) + ReachReserveM) || link + .1f > longest + 1e-4f) break;
            }
            link = (knuckle - socket).magnitude;
            var sweep = Sweep(socket, port, pivot);
            if (sweep.Max > link + arm - ReachReserveM)
                design.Notes.Add($"{(side > 0 ? "right" : "left")} {chest.Owner.ToString().ToLowerInvariant()} rocker reaches {DesignYawDeg - (sweep.Max - link - arm + ReachReserveM) / Math.Max(.01f, (port - pivot).magnitude) * 57.3f:0.0}° of {DesignYawDeg:0}° design yaw");
            string name = (side > 0 ? "right " : "left ") + (chest.Owner == Owner.Front ? "front" : "middle");
            design.Rockers.Add(new Rocker { Name = name, Side = side, Fixed = fixedOwner, Chest = chest.Owner, Tee = previous == null, Socket = socket, Port = port,
                RestKnuckle = knuckle, ChestOutward = outward, Link = link, Arm = arm, Radius = r });
            // Chest flange, housing and ball (chest owner).
            design.Castings.Add(new Casting { Name = name + " chest flange", Owner = chest.Owner, Centre = chest.Face + outward * .014f, Axis = outward,
                Stations = Flange(r) });
            design.Joints.Add(new Joint { Name = name + " chest ball", Owner = chest.Owner, Centre = port, Axis = -outward, PipeRadius = r, Cup = true });
            // Fixed socket: housing faces aft, its stub leaves the run that feeds it.
            design.Joints.Add(new Joint { Name = name + " link socket", Owner = fixedOwner, Centre = socket, Axis = -Vector3.forward, PipeRadius = r });
            var housingEnd = socket - Vector3.forward * (HousingDepth * ball);
            if (previous == null)
            {
                // Tee on the outboard run: the boiler's, or the rear engine's once that run swings.
                var tee = new Vector3(side * design.FixedX, design.FixedY, socket.z - RockerTeeBackM);
                var bend = new Vector3(socket.x, socket.y, socket.z - .40f);
                design.Runs.Add(new Run { Name = name + " link feed", Owner = fixedOwner, Points = new[] { tee, bend, housingEnd }, Radius = r });
                design.Castings.Add(new Casting { Name = name + " branch boss", Owner = fixedOwner, Centre = tee, Axis = Vector3.forward,
                    Stations = Boss(r, .24f) });
            }
            else
            {
                // Branch on the previous (swinging) engine: a second flange on its
                // chest face, forward of its own rocker, rising to the link line.
                var pout = Unit(previous.Outward); var pfwd = Unit(previous.Forward);
                var root = previous.Face + pfwd * .24f - pout * .03f;
                var outlet = root + pout * .20f;
                var climb = new Vector3(outlet.x, socket.y, outlet.z + Math.Min(.34f, (housingEnd.z - outlet.z) * .4f));
                design.Runs.Add(new Run { Name = name + " branch feed", Owner = previous.Owner, Points = new[] { root, outlet, climb, housingEnd }, Radius = r });
                design.Castings.Add(new Casting { Name = name + " branch flange", Owner = previous.Owner, Centre = previous.Face + pfwd * .24f + pout * .012f,
                    Axis = pout, OriginalCollar = true, CollarRadius = r });
                design.Castings.Add(new Casting { Name = name + " branch boss", Owner = previous.Owner, Centre = root + pout * .03f, Axis = pout, Stations = Boss(r, .05f) });
            }
        }

        // Native pedestal frame inside the bar frames (s282a_body island, |x| .168..45, z2.48..8.72):
        // solid from the frame bottom to its top
        // rail (y1.55..1.63) at the stock axle pedestals, open below the rail between them. The
        // axle slots inside each pedestal pair carry the native spring hangers, so only the
        // openings between pairs are used. Native car z on every body: body-length layouts keep this
        // island in place (BodyLengthMesh.FixedChassis) or, on girder layouts, drop it
        // (TurbineBodyFit.IsInboardDriverSuspension), so the windows are never mapped. Mapping them
        // moved them up to 2.6 m back on the 2-10-10-2 (James's stretched curve lab, 14 Dec 2026).
        internal static readonly (float Rear, float Front)[] PedestalWindows = { (3.65f, 4.30f), (5.20f, 5.85f), (6.75f, 7.55f) };
        // Axle slots inside each pedestal pair (leg faces measured on the runtime LOD0 body). The
        // native spring hangers in them belong to the relocated suspension parts, so they are
        // open in articulated layouts; narrow, used only when no opening above fits.
        internal static readonly (float Rear, float Front)[] PedestalSlots = { (3.090f, 3.307f), (4.645f, 4.863f), (6.191f, 6.408f), (7.898f, 8.115f) };
        internal const float PedestalRailBottom = 1.55f, PedestalOuterX = .45f, FrontGearClearAhead = .75f;
        // Nearest z to wanted (not before earliest) where a pipe of this half-width crosses the
        // pedestal frame through an opening.
        internal static bool PedestalCrossing(Input input, float wanted, float half, float slotHalf, float earliest, float latest, out float z, out bool slot)
        {
            z = wanted; slot = false;
            foreach (var (openings, h) in new[] { (PedestalWindows, half), (PedestalSlots, slotHalf) })
            {
                float best = float.PositiveInfinity;
                foreach (var (rear, front) in openings)
                {
                    float lo = Math.Max(rear + h, earliest), hi = Math.Min(front - h, latest);
                    if (lo > hi) continue;
                    float c = Math.Max(lo, Math.Min(hi, wanted));
                    if (Math.Abs(c - wanted) < best) { best = Math.Abs(c - wanted); z = c; }
                }
                if (!float.IsInfinity(best)) { slot = openings == PedestalSlots; return true; }
            }
            return false;
        }

        // HP exhaust: fork through the rear saddle to one receiver ball on the
        // pin's vertical axis; barrel forward between the frames into a packed
        // sleeve bolted to the front saddle Y, which divides into the LP chests.
        private static void AddReceiver(Input input, Design design)
        {
            float r = design.Radius * ReceiverRatio, ball = r * BallRatio;
            var rear = input.Chests.Where(c => c.Owner == Owner.Body || c.Owner == Owner.Rear).OrderBy(c => c.Top.z).ToArray();
            var front = input.Chests.Where(c => c.Owner == Owner.Front).ToArray();
            float rearZ = rear.Where(c => c.Side > 0).Min(c => c.Top.z);
            float y = FrameCrossTop + .035f + r;
            design.ReceiverY = y;
            bool ashPan = rearZ < AshPanFront;
            float armX = ashPan ? .64f : .30f;
            float turnZ = ashPan ? AshPanFront + .05f : rearZ + .18f;
            // Under the firebox the fork turns in straight after the ash pan,
            // behind the next engine's spring gear.
            float mergeZ = ashPan ? turnZ + .45f : turnZ + armX + .05f;
            var pin = input.FrontPin;
            // James, 3 Dec 2026: the arms cross the native pedestal frame between the bar
            // frames (PedestalWindows); they turn in square through an opening between the
            // stock axle pedestals, below its top rail, into a cross saddle on the centreline.
            float armR = r * .86f, outerX = PedestalOuterX + .12f;
            float half = Math.Max(armR, r * 1.28f) + .03f;
            float wanted = ashPan ? mergeZ : rearZ + .12f, earliest = ashPan ? turnZ + .12f : float.NegativeInfinity;
            // The fixed arms stay behind the front engine's own spring gear, which begins
            // about a metre ahead of its pin (2-10-10-2: pin z2.65, gear from z3.70).
            float latest = pin.z + FrontGearClearAhead;
            bool through = PedestalCrossing(input, wanted, half, armR + .006f, earliest, latest, out float crossZ, out bool slot);
            if (!through) { crossZ = wanted; design.Notes.Add("HP exhaust crosses the native pedestal frame: no opening fits"); }
            else if (slot) design.Notes.Add($"HP exhaust arms cross the pedestal frame through the axle slot at z{crossZ:0.00}");
            float ballZ = Math.Max(pin.z, crossZ + .10f + HousingDepth * ball);
            var pinBall = new Vector3(0f, y, ballZ);
            if (Math.Abs(ballZ - pin.z) > .01f) design.Notes.Add($"receiver ball {ballZ - pin.z:0.00} m ahead of the pin axis (ash pan/fork room)");
            var merge = new Vector3(0f, y, crossZ);
            design.Runs.Add(new Run { Name = "HP exhaust receiver root", Owner = Owner.Body, Points = new[] { merge, pinBall - Vector3.forward * (HousingDepth * ball) }, Radius = r });
            design.Castings.Add(new Casting { Name = "rear saddle", Owner = Owner.Body, Centre = merge, Axis = Vector3.right, Stations = Boss(r, .30f) });
            foreach (int side in new[] { -1, 1 })
            {
                var chest = rear.First(c => c.Side == side);
                float chestY = chest.Top.y - .12f * chest.Scale / .843f;
                // Under the firebox the arm stays below the firebox-side
                // brackets (|x| .55-.80, y1.27-1.47) and outboard of the ash
                // pan (|x| <= .44) until it is clear forward of the ash pan.
                float armY = ashPan ? Math.Min(y, FireboxBracketBottom - .86f * r - .02f) : y;
                if (ashPan) chestY = Math.Min(chestY, armY);
                var root = new Vector3(side * (chest.InnerX - .035f), chestY, chest.Top.z);
                var points = new List<Vector3> { root };
                if (ashPan)
                {
                    points.Add(new Vector3(side * armX, armY, chest.Top.z + .12f));
                    if (turnZ > chest.Top.z + .20f) points.Add(new Vector3(side * armX, armY, turnZ));
                    // Back up to receiver height before turning in square through the frame.
                    float riseZ = crossZ - (turnZ + .16f) < .10f ? crossZ : turnZ + .16f;
                    if (armY < y - .01f) points.Add(new Vector3(side * armX, y, riseZ));
                    if (crossZ > riseZ + .05f) points.Add(new Vector3(side * armX, y, crossZ));
                }
                else points.Add(new Vector3(side * Math.Min(outerX, Math.Abs(root.x) - .05f), y, crossZ));
                points.Add(new Vector3(side * .10f, y, crossZ));
                design.Runs.Add(new Run { Name = (side > 0 ? "right" : "left") + " HP exhaust to receiver", Owner = chest.Owner, Points = points.ToArray(), Radius = armR });
            }
            design.Joints.Add(new Joint { Name = "receiver pin-axis ball", Owner = Owner.Body, Centre = pinBall, Axis = -Vector3.forward, PipeRadius = r });

            // Packed sleeve bolted to a neck that drops forward into the front
            // saddle casting between the LP chests (the casting carries the
            // LP steam to both chests; see FrontSaddle).
            var saddle = FrontSaddle(input, design);
            // The 2-10-10-2 receiver compresses 140 mm on CP A-03-L.
            // Extend the sleeve aft while retaining the original 110 mm insertion
            // and fixed saddle end. Increasing the insertion would consume travel.
            float sleeve = input.Id == 46 ? .28f : .20f;
            // Gland flange stays behind the boiler saddle shoulders (z9.31) as it swings.
            float sleeveFront = Math.Min(saddle.Z - .32f, SaddlePanelRearZ - .17f);
            var mouth = new Vector3(0f, y, sleeveFront - sleeve);
            design.Runs.Add(new Run { Name = "receiver inlet neck", Owner = Owner.Front, Radius = r,
                Points = new[] { new Vector3(0f, y, sleeveFront - .02f), new Vector3(0f, y, sleeveFront + .10f), new Vector3(0f, saddle.Y, saddle.Z) } });
            design.Castings.Add(new Casting { Name = "receiver packed sleeve", Owner = Owner.Front, Centre = mouth, Axis = Vector3.forward, Stations = Gland(r, sleeve) });
            design.Slips.Add(new Slip { Name = "receiver barrel", A = Owner.Body, B = Owner.Front, RestA = pinBall, RestB = mouth, Radius = r,
                SleeveRadius = r * 1.2f, SleeveLength = sleeve, BarrelLength = (mouth - pinBall).magnitude + .11f, SleeveSwings = false });
        }

        // Native boiler-fixed ironwork between the front cylinders (LMS LOD0,
        // stays on the boiler in every articulated layout): inward-facing
        // saddle panels at |x| .219 whose lower edge falls from (z9.31, y1.466)
        // to (z10.505, y.852); the air-pump delivery pipe running aft at x.57
        // y1.155..1.197 for z9.05..9.95 (dropping from the reservoir at z~9.0);
        // the pump itself from z9.906; frame stays and brackets ending z8.85.
        internal const float SaddlePanelX = .219f, SaddlePanelRearZ = 9.31f, SaddlePanelTopY = 1.466f, SaddlePanelFall = .514f;
        internal const float AirPumpRunBottom = 1.155f, FrontFrameTop = .915f, SmokeboxSaddleUnderside = 1.818f, SmokeboxSaddleRearZ = 9.10f;
        internal const float SaddleWindowRear = 8.95f, SaddleWindowFront = 9.66f;
        internal const float FrontBracketFront = 8.85f, FrontBracketTop = 1.145f;
        // Front saddle centre casting, along the car's x axis; the arms enter its end faces.
        internal const float SaddleBossLength = .34f;
        internal static float SaddlePanelBottom(float z) => SaddlePanelTopY - SaddlePanelFall * (z - SaddlePanelRearZ);

        internal struct Saddle { internal float Z, Y, Radius; }
        // Front engine saddle: one cross casting between the front chests, low
        // between the frame tops and the air-pump pipe, under the boiler
        // saddle panels. It gathers the front exhaust (and on a compound
        // delivers receiver steam to the LP chests).
        internal static Saddle FrontSaddle(Input input, Design design)
        {
            var front = input.Chests.Where(c => c.Owner == Owner.Front).ToArray();
            float rc = Math.Min(design.Radius * ExhaustRatio * 1.1f, (AirPumpRunBottom - .012f - FrontFrameTop - .02f) * .5f);
            // Fat Fellow advances the smokebox farther than the cylinders. Compare
            // measured chest positions with the window in native smokebox space.
            float frontZ = front.Average(c => c.Face.z) - input.BoilerAdvance;
            // Chests well behind the window (Little Boy) keep the saddle at the chests,
            // behind the bracket and air-pump pipe, straddling the frame plates.
            // Keep Fat Fellow in its advanced window even if a resized chest
            // falls just behind the stock Little Boy cutoff.
            float z = input.BoilerAdvance == 0f && frontZ < SaddleWindowRear - .35f
                ? frontZ : Math.Max(SaddleWindowRear, Math.Min(SaddleWindowFront, frontZ));
            float y = FrontFrameTop + .02f + rc;
            return new Saddle { Z = z + input.BoilerAdvance, Y = y, Radius = rc };
        }

        private static void AddFrontExhaust(Input input, Design design)
        {
            var front = input.Chests.Where(c => c.Owner == Owner.Front).ToArray();
            var saddle = FrontSaddle(input, design);
            float r = design.Radius * ExhaustRatio, ball = r * BallRatio, rc = saddle.Radius;
            float advance = input.BoilerAdvance;
            if (saddle.Y + rc > Math.Min(AirPumpRunBottom - .012f, SaddlePanelBottom(Math.Max(SaddlePanelRearZ, saddle.Z - advance)) - .02f) + .001f)
                design.Notes.Add("front saddle casting is tight under the boiler saddle/air-pump pipe");
            var centre = new Vector3(0f, saddle.Y, saddle.Z);
            const float armX = .45f;
            foreach (var chest in front)
            {
                int side = chest.Side;
                float halfLength = .25f * chest.Scale;
                // Never forward of the window: the air-pump delivery pipe drops to y1.01 at z9.8.
                float rootZ = Math.Max(chest.Face.z - 1.6f * halfLength, Math.Min(Math.Min(chest.Face.z + halfLength, SaddleWindowFront + advance), saddle.Z));
                Vector3[] points;
                if (rootZ < FrontBracketFront + advance + .03f)
                {
                    // Chest behind the window: leave the chest high, clear over
                    // the right-hand bracket (x.21-.71, y.92-1.145, z8.69-8.85)
                    // and drop into the saddle just inboard of the air-pump pipe.
                    float high = FrontBracketTop + rc * .92f + .02f;
                    var root = new Vector3(side * (chest.InnerX - .035f), high, rootZ);
                    // James, 16 Dec 2026 (Fat Fellow screenshot): the drop went straight to the
                    // saddle centre and met the boss end face 29 deg down and ~95 mm above its
                    // axis (Little Boy, curve lab), leaving the socket open below the pipe. Come
                    // down just outside the boss and enter it level, on its axis.
                    float entryX = SaddleBossLength * .5f + 1.6f * rc;
                    points = new[] { root, new Vector3(side * (armX - .05f), high, saddle.Z),
                        new Vector3(side * entryX, saddle.Y, saddle.Z), centre };
                }
                else
                {
                    var root = new Vector3(side * (chest.InnerX - .035f), saddle.Y, rootZ);
                    points = Math.Abs(rootZ - saddle.Z) > .05f
                        ? new[] { root, new Vector3(side * armX, saddle.Y, saddle.Z), centre }
                        : new[] { root, centre };
                }
                design.Runs.Add(new Run { Name = (side > 0 ? "right" : "left") + " front saddle arm", Owner = Owner.Front, Radius = rc * .92f, Points = points });
            }
            design.Castings.Add(new Casting { Name = "front saddle centre", Owner = Owner.Front, Centre = centre, Axis = Vector3.right, Stations = Boss(rc, SaddleBossLength) });
            // Riser to the saddle ball; on a compound it leans forward clear of
            // the receiver neck that enters the same casting from behind.
            // The saddle ball sits low, its housing sunk into the casting, so
            // the whole swinging lower end stays under the boiler saddle's
            // shoulders (|x| .22-.32 from y1.47) as the front engine swings.
            // On a compound it moves forward on a short nozzle, clear of the
            // receiver neck entering the same casting from behind.
            float lean = input.Compound ? .20f : 0f;
            float underside = SmokeboxSaddleUnderside;
#if B99_TURBINE_TRIAL
            if (input.Id == 57) underside -= WideBoilerBarrel.RadialGrowth;
#endif
            var upper = new Vector3(0f, underside - .035f - 1.1f * ball, Math.Max(SmokeboxSaddleRearZ + advance, saddle.Z + lean));
            var lower = new Vector3(0f, saddle.Y + rc + .3f * ball, saddle.Z + lean);
            if (upper.y - lower.y < .20f) { design.Notes.Add("front exhaust omitted: no rise below the smokebox"); return; }
            if (lean > 0f)
                design.Runs.Add(new Run { Name = "front exhaust nozzle", Owner = Owner.Front, Radius = r, Points = new[] { centre, new Vector3(0f, saddle.Y, lower.z) } });
            design.Joints.Add(new Joint { Name = "front exhaust saddle ball", Owner = Owner.Front, Centre = lower, Axis = -Vector3.up, PipeRadius = r });
            design.Joints.Add(new Joint { Name = "smokebox exhaust ball", Owner = Owner.Body, Centre = upper, Axis = Vector3.up, PipeRadius = r });
            // Continuous flange against the underside; the housing is buried above it.
            design.Castings.Add(new Casting { Name = "smokebox exhaust boss", Owner = Owner.Body, Centre = new Vector3(0f, underside - .014f, upper.z), Axis = Vector3.up,
                Stations = Flange(r) });
            float span = (upper - lower).magnitude;
            float sleeveLength = Math.Max(.12f, span * .45f);
            design.Slips.Add(new Slip { Name = "front exhaust slip", A = Owner.Front, B = Owner.Body, RestA = lower, RestB = upper, Radius = r * .92f,
                SleeveRadius = r * 1.12f, SleeveLength = sleeveLength, BarrelLength = span - sleeveLength * .25f, SleeveSwings = true });
        }

        // Socket housing with its retaining lip; z measured from the ball centre into the housing.
        internal static Vector2[] Housing(float pipe)
        {
            float b = pipe * BallRatio, h = b * HousingRatio;
            return new[] {
                new Vector2(-.34f * b, b * .78f), new Vector2(-.30f * b, h * 1.02f), new Vector2(-.16f * b, h * 1.04f),
                new Vector2(-.10f * b, h * .96f), new Vector2(.95f * b, h * .96f), new Vector2(1.05f * b, h * 1.03f),
                new Vector2(1.16f * b, h * 1.03f), new Vector2(1.22f * b, h * .90f),
                new Vector2(HousingDepth * b, pipe * 1.02f), new Vector2(HousingDepth * b + .01f, pipe * .98f) };
        }
        // Cup seat gripping the lower part of the ball: the rim stays below the
        // ball's equator so a pipe leaving the ball square to the axis is clear.
        internal static Vector2[] Cup(float pipe)
        {
            // Slim seat round the bottom of the ball, its flange low on the
            // stem: the arm may tilt ~30 degrees under the link before the
            // flange rises to the link's underside.
            float b = pipe * BallRatio, h = b * HousingRatio;
            return new[] {
                new Vector2(.88f * b, b * .50f), new Vector2(.92f * b, b * .70f), new Vector2(1.00f * b, b * .80f),
                new Vector2(1.22f * b, b * .80f), new Vector2(1.28f * b, h * .98f), new Vector2(1.44f * b, h * .98f),
                new Vector2(1.50f * b, b * .86f), new Vector2(HousingDepth * b, pipe * 1.02f), new Vector2(HousingDepth * b + .01f, pipe * .98f) };
        }
        // Flat bolted flange, wider than its ball housing, square to a face.
        internal static Vector2[] Flange(float pipe)
        {
            float outer = pipe * BallRatio * HousingRatio * 1.22f, inner = pipe * BallRatio * HousingRatio * .9f;
            return new[] { new Vector2(-.014f, inner), new Vector2(-.012f, outer), new Vector2(.010f, outer), new Vector2(.014f, inner) };
        }
        internal static Vector2[] Boss(float pipe, float length)
        {
            float h = pipe * 1.28f, half = length * .5f;
            return new[] { new Vector2(-half, pipe * .98f), new Vector2(-half + .012f, h), new Vector2(half - .012f, h), new Vector2(half, pipe * .98f) };
        }
        // Packed gland: follower flange, body, and bolted end; bore receives the
        // barrel with 10% clearance so the two faceted surfaces never cut.
        internal static Vector2[] Gland(float pipe, float length)
        {
            float body = pipe * 1.2f, flange = pipe * 1.42f;
            return new[] {
                new Vector2(0f, pipe * 1.10f), new Vector2(.004f, flange), new Vector2(.034f, flange), new Vector2(.04f, body * 1.02f),
                new Vector2(.05f, body), new Vector2(length - .05f, body), new Vector2(length - .04f, flange), new Vector2(length - .004f, flange),
                new Vector2(length, pipe * 1.10f) };
        }

        // Knuckle on the circle |K-S| = link, |K-C| = arm nearest the chest-carried
        // rest knuckle. Margin is the remaining reach before the span straightens
        // or folds solid; out of reach the span stays aimed and reports its gap.
        internal static Vector3 Knuckle(Vector3 socket, Vector3 port, float link, float arm, Vector3 prefer, out float margin, out float gap)
        {
            var d = port - socket; float distance = d.magnitude;
            if (distance < 1e-5f) { margin = -link; gap = Math.Abs(link - arm); return prefer; }
            var u = d / distance;
            float max = link + arm, min = Math.Abs(link - arm);
            margin = Math.Min(max - distance, distance - min);
            float used = Math.Max(min + 1e-5f, Math.Min(max - 1e-5f, distance));
            gap = Math.Abs(distance - used);
            float along = (used * used + link * link - arm * arm) / (2f * used);
            float h = (float)Math.Sqrt(Math.Max(0f, link * link - along * along));
            var w = prefer - socket; w -= u * Vector3.Dot(w, u);
            if (w.magnitude < 1e-5f) w = Vector3.Cross(u, Math.Abs(u.y) < .9f ? Vector3.up : Vector3.right);
            return socket + u * along + w.normalized * h;
        }

        private static Vector3 Unit(Vector3 v)
        {
            float m = v.magnitude;
            if (m < 1e-6f || float.IsNaN(m) || float.IsInfinity(m)) throw new ArgumentException("Articulated steam direction is singular.");
            return v / m;
        }
    }
}
#endif
