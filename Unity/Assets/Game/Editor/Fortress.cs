using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ceasefire.EditorTools
{
    /// <summary>요새기 R-7의 프리팹. 다른 기체와 뼈대가 달라 따로 조립한다</summary>
    public static partial class ContentBuilder
    {
        static readonly string[] FortressOrder = { "Hips:", "LegR:Hips", "LegL:Hips", "LegR_Knee:LegR", "LegL_Knee:LegL", "LegR_Foot:LegR_Knee", "LegL_Foot:LegL_Knee", "Torso:Hips", "Rack:Torso", "Bridge:Torso", "Bridge_Neon:Bridge", "Laser:Torso", "Laser_Neon:Laser", "CoreR:Torso", "CoreR_Neon:CoreR", "CoreL:Torso", "CoreL_Neon:CoreL", "ShutterR_U:Torso", "ShutterR_D:Torso", "ShutterL_U:Torso", "ShutterL_D:Torso", "ArmR:Torso", "ArmR_Fore:ArmR", "Barrels:ArmR_Fore", "ArmL:Torso", "ArmL_Fore:ArmL", "Fist:ArmL_Fore" };
        static void BuildFortress()
        {
            var by = LoadMech("R7").ToDictionary(p => p.Name); var go = new GameObject("R7") { layer = Layers.Mech }; var at = new Dictionary<string, Transform>(); var world = new Dictionary<string, Vector3>();
            foreach (var row in FortressOrder)
            {
                var s = row.Split(':'); var p = by["R7_" + s[0]]; var g = new GameObject(p.Name); g.transform.SetParent(s[1] == "" ? go.transform : at[s[1]], false); g.transform.localPosition = p.Pivot - (s[1] == "" ? Vector3.zero : world[s[1]]); g.AddComponent<MeshFilter>().sharedMesh = p.Mesh; g.AddComponent<MeshRenderer>().sharedMaterials = p.Materials; Levels(g, p); g.GetComponent<LODGroup>().size = 15; at[s[0]] = g.transform; world[s[0]] = p.Pivot;
            }
            if (by.Count != FortressOrder.Length) throw new System.Exception("R-7에서 쓰지 않은 부품: " + string.Join(", ", by.Keys.Where(k => !at.ContainsKey(k.Substring(3)))));
            var f = go.AddComponent<Fortress>(); Transform[] Both(string n) => new[] { at[string.Format(n, "R")], at[string.Format(n, "L")] };
            f.Hips = at["Hips"]; f.Torso = at["Torso"]; f.Rack = at["Rack"]; f.Barrels = at["Barrels"]; f.Leg = Both("Leg{0}"); f.Knee = Both("Leg{0}_Knee"); f.Foot = Both("Leg{0}_Foot"); f.Arm = Both("Arm{0}"); f.Fore = Both("Arm{0}_Fore"); f.Core = Both("Core{0}"); f.Up = Both("Shutter{0}_U"); f.Down = Both("Shutter{0}_D"); f.Glow = Both("Core{0}_Neon").Select(t => t.gameObject).ToArray();
            f.Muzzle = Point("Muzzle", at["Barrels"], Tip(by["R7_Barrels"].Mesh, Vector3.forward, 0.1f)); f.Eye = Point("Eye", at["Laser"], Tip(by["R7_Laser"].Mesh, Vector3.forward, 0.1f));
            var areas = new List<MechRig.Area>(); BoxCollider Hit(string n, Zone z, float grow = 1) { var h = new GameObject("Hit_" + n) { layer = Layers.HitZone }; h.transform.SetParent(at[n], false); var b = by["R7_" + n].Mesh.bounds; var c = h.AddComponent<BoxCollider>(); c.center = b.center; c.size = b.size * grow; areas.Add(new MechRig.Area { Zone = z, Box = c }); return c; }
            // 덧문이 열리면 코어 상자가 몸통보다 앞으로 나와 있어야 맞는다
            f.Heart = new Collider[] { Hit("CoreR", Zone.ArmR, 1.15f), Hit("CoreL", Zone.ArmL, 1.15f) }; float face = new[] { "Torso", "ShutterR_U", "ShutterR_D" }.Max(n => world[n].z + by["R7_" + n].Mesh.bounds.max.z) + 0.12f; for (int i = 0; i < 2; i++) { var c = (BoxCollider)f.Heart[i]; float back = c.center.z - c.size.z / 2, front = face - world[i == 0 ? "CoreR" : "CoreL"].z; c.center = new Vector3(c.center.x, c.center.y, (back + front) / 2); c.size = new Vector3(c.size.x, c.size.y, front - back); c.enabled = false; Debug.Log($"[CF] R-7 코어 상자 {c.size} 앞 {front:0.00}"); } Hit("Bridge", Zone.Head); foreach (var n in new[] { "ShutterR_U", "ShutterR_D", "ShutterL_U", "ShutterL_D", "Torso", "Hips", "Rack", "Laser", "ArmR", "ArmR_Fore", "Barrels", "ArmL", "ArmL_Fore", "Fist" }) Hit(n, Zone.Core); foreach (var n in new[] { "LegR", "LegL", "LegR_Knee", "LegL_Knee", "LegR_Foot", "LegL_Foot" }) Hit(n, Zone.Legs);
            var rig = go.AddComponent<MechRig>(); rig.Areas = areas.ToArray(); rig.Joints = at.Select(j => new MechRig.Joint { Name = j.Key, At = j.Value }).ToArray(); rig.Muzzle = f.Muzzle; var cc = go.AddComponent<CharacterController>(); cc.radius = 3.9f; cc.height = 15; cc.center = new Vector3(0, 7.7f, 0); cc.skinWidth = 0.06f; Save(go, "R7");
        }
    }
}
