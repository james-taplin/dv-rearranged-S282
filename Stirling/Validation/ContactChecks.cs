using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Exact-native inactive fixture check. Triangle intersections inspect the actual
// compiled recipe's output without invoking PhysX gameplay or starting TrainCar.
public static class StirlingContactChecks
{
    public static JObject Check(TrainCar car)
    {
        var colliders = car.GetComponentsInChildren<Collider>(true).AsEnumerable();
        if (car.interior != null) colliders = colliders.Concat(car.interior.GetComponentsInChildren<Collider>(true));
        var all = colliders.Distinct().ToArray();
        var meshes = all.OfType<MeshCollider>().Where(c => c.sharedMesh != null && c.sharedMesh.name.StartsWith("Stirling contacts ", StringComparison.Ordinal)).ToArray();
        if (meshes.Length != 3) throw new Exception("Expected three compiled Stirling player/item/camera contact meshes.");
        var reports = new JArray();
        foreach (var collider in meshes)
        {
            var matrix = car.transform.worldToLocalMatrix * collider.transform.localToWorldMatrix;
            var mesh = collider.sharedMesh; var vertices = mesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray(); var triangles = mesh.triangles;
            var probes = new JObject();
            void Hit(string name, Vector3 start, Vector3 direction, float expected, float tolerance)
            {
                float distance = First(vertices, triangles, start, direction);
                if (float.IsInfinity(distance) || Mathf.Abs(distance - expected) > tolerance)
                    throw new Exception(collider.name + " contact " + name + ": distance=" + distance + ", expected=" + expected);
                probes[name] = distance;
            }
            Hit("driver", new Vector3(2f, 1.6298739f, 5.5260317f), Vector3.left, 2f - .915f, .002f);
            Hit("rearCarrying", new Vector3(2f, .36f, 3.10f), Vector3.left, 2f - .8065f, .002f);
            Hit("frontCarrying", new Vector3(2f, .36f, 10.20f), Vector3.left, 2f - .8065f, .002f);
            Hit("barrel", new Vector3(2f, 2.6096185f, 8.2f), Vector3.left, 2f - .65f, .018f);
            // The imported fender contact must share the visible central notch.
            float notch=First(vertices,triangles,new Vector3(2f,2.23f,5.5260317f),Vector3.left);
            if(notch<1.06f)throw new Exception(collider.name+" blocks the oilcup relief with old fender contact");
            probes["oilcupNotchClear"]=true;
            Hit("solidGuard", new Vector3(2f, 3.05f, 5.5260317f), Vector3.left, 2f - 1.015f, .003f);
            Hit("runningBoard", new Vector3(1.10f, 4f, 3.15f), Vector3.down, 4f - 2.10f, .003f);
            // Z7.45..8.65 now carries the raised reservoir (21 Nov 2026); sample
            // the open board ahead of it, then the reservoir crown standing on it.
            Hit("frontRunningBoard", new Vector3(1.10f, 4f, 9.6f), Vector3.down, 4f - 2.10f, .003f);
            // Native coarse contact crown is Y2.53 (visible crown 2.69); accept
            // any reservoir contact standing clearly on the board (Y2.33..2.73).
            Hit("raisedReservoir", new Vector3(.915f, 4f, 8.05f), Vector3.down, 4f - 2.53f, .20f);
            // Start below the legitimate running board (undersideY2.035).
            Hit("cylinder", new Vector3(1.134f, 2.00f, 9.4f), Vector3.down, 2.00f - (1.6298739f + .24f), .003f);
            float oldWheel = First(vertices, triangles, new Vector3(1f, .20f, 3.8f), Vector3.left);
            if (oldWheel < .35f) throw new Exception(collider.name + " retains old wheel contact behind the driver.");
            probes["oldWheelOuterBandClear"] = true;
            float oldBoard = First(vertices, triangles, new Vector3(1.15f, 4f, 5.5260317f), Vector3.down);
            if (oldBoard < 4f) throw new Exception(collider.name + " retains old board or motion contact in the giant-wheel opening.");
            probes["oldBoardOpeningClear"] = true;
            reports.Add(new JObject { ["name"] = collider.name, ["vertices"] = vertices.Length, ["triangles"] = triangles.Length / 3, ["probes"] = probes });
        }
        var boiler = all.OfType<CapsuleCollider>().Single(c => c.name == "Boiler");
        var centre = car.transform.InverseTransformPoint(boiler.transform.TransformPoint(boiler.center));
        if (Mathf.Abs(centre.y - 2.6096185f) > .0001f || Mathf.Abs(boiler.radius - .65f) > .0001f || Mathf.Abs(boiler.height - 7.5f) > .0001f)
            throw new Exception("Stirling drilling capsule changed its required radius, axis or shortened length.");
        return new JObject { ["scope"] = "Compiled production contact meshes on inactive exact-native Unity fixture; triangle intersections, not gameplay acceptance.",
            ["meshes"] = reports, ["boilerCapsuleRadius"] = boiler.radius, ["boilerCapsuleHeight"] = boiler.height,
            ["boilerCapsuleCentre"] = new JArray(centre.x, centre.y, centre.z), ["passed"] = true };
    }

    private static float First(Vector3[] vertices, int[] triangles, Vector3 origin, Vector3 direction)
    {
        float best = float.PositiveInfinity;
        for (int i = 0; i < triangles.Length; i += 3)
        {
            var a = vertices[triangles[i]]; var edge1 = vertices[triangles[i + 1]] - a; var edge2 = vertices[triangles[i + 2]] - a;
            var h = Vector3.Cross(direction, edge2); float determinant = Vector3.Dot(edge1, h);
            if (Mathf.Abs(determinant) < .0000001f) continue;
            float inverse = 1f / determinant; var s = origin - a; float u = inverse * Vector3.Dot(s, h);
            if (u < -.00001f || u > 1.00001f) continue;
            var q = Vector3.Cross(s, edge1); float v = inverse * Vector3.Dot(direction, q);
            if (v < -.00001f || u + v > 1.00001f) continue;
            float distance = inverse * Vector3.Dot(edge2, q);
            if (distance > .00001f && distance < best) best = distance;
        }
        return best;
    }
}
