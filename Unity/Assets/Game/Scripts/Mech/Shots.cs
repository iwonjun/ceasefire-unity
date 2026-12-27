using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>사격 판정. 광선, 베기, 폭발, 날아가는 탄을 모두 여기에서 처리한다.</summary>
    public static class Shots
    {
        static readonly RaycastHit[] hits = new RaycastHit[32];

        public static Vector3 Scatter(Vector3 dir, float degrees)
        {
            if (degrees <= 0) return dir;
            var p = Random.insideUnitCircle * degrees;
            var q = Quaternion.LookRotation(dir);
            return q * Quaternion.Euler(p.y, p.x, 0) * Vector3.forward;
        }
        /// <summary>벽이나 상대에 닿을 때까지 광선을 쏜다. 자기 몸은 지나친다.</summary>
        public static bool Ray(Vector3 from, Vector3 dir, float range, Mech self, out RaycastHit best, out HitArea area, bool sameSide = false, float radius = 0)
        {
            int n = radius > 0 ? Physics.SphereCastNonAlloc(from, radius, dir, hits, range, Layers.HitMask) : Physics.RaycastNonAlloc(from, dir, hits, range, Layers.ShotMask, QueryTriggerInteraction.Collide);
            best = default; area = null; float near = float.MaxValue; bool any = false;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].distance >= near) continue;
                var h = hits[i].collider.GetComponent<HitArea>();
                if (h && (h.Owner == self || !sameSide && self && !Mech.Foes(h.Owner, self))) continue;
                if (!h && hits[i].collider.isTrigger) continue;
                near = hits[i].distance; best = hits[i]; area = h; any = true;
            }
            if (radius > 0 && any && Physics.Raycast(from, dir, out var wall, near, Layers.WorldMask)) { best = wall; area = null; }
            return any;
        }
        public static float Falloff(WeaponSpec w, float distance) => w.FalloffStart <= 0 || distance <= w.FalloffStart ? 1 : Mathf.Lerp(1, w.FalloffMin, Mathf.InverseLerp(w.FalloffStart, w.Range, distance));

        /// <summary>즉시 맞는 한 발. 맞은 부위를 돌려준다.</summary>
        public static HitArea Beam(Mech self, Vector3 muzzle, Vector3 dir, WeaponSpec w, float damage, Fx.Style style, bool heavy, float partScale = 1)
        {
            bool any = Ray(muzzle, dir, w.Range, self, out var hit, out var area);
            var end = any ? hit.point : muzzle + dir * w.Range;
            Fx.Beam(muzzle, end, style); var pl = PlayerPilot.I; if (self && self.Hostile && pl && pl.Mech.Rolling && pl.Mech.Safe && Near(muzzle, end, pl.Mech.Center) < Balance.Of("Dodge.Near")) pl.Mech.Evaded(new Damage { From = self, Dir = dir, Point = end });
            if (!any) return null;
            Fx.Impact(end, hit.normal, style);
            var d = new Damage { Amount = damage * Falloff(w, hit.distance), From = self, Point = end, Dir = dir, Heavy = heavy, PartScale = partScale };
            if (area) area.Owner.Hurt(area.Zone, d);
            else { hit.collider.GetComponentInParent<Ward>()?.Hurt(d); if (Ricochet && heavy) Bounce(self, end, Vector3.Reflect(dir, hit.normal), w, damage, style); }
            return area;
        }
        static float Near(Vector3 a, Vector3 b, Vector3 p) { var d = b - a; float k = Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(0.01f, d.sqrMagnitude)); return Vector3.Distance(a + d * k, p); }
        /// <summary>벽이 두꺼운 곳. 빔이 벽에서 한 번 튕겨 나오고, 쏜 쪽도 맞을 수 있다</summary>
        public static bool Ricochet; public static event System.Action<Mech, bool> Bounced;
        static void Bounce(Mech self, Vector3 at, Vector3 dir, WeaponSpec w, float damage, Fx.Style style)
        {
            at += dir * 0.1f; float far = 45; bool any = Ray(at, dir, far, self, out var hit, out var area, false, 0.25f); if (any) far = hit.distance; var to = self.Center - at; float along = Vector3.Dot(to, dir); bool own = along > 0 && along < far && (to - dir * along).magnitude < 1.3f; if (own) far = along;
            Fx.Beam(at, at + dir * far, style); Fx.Impact(at + dir * far, -dir, style); Sound.At("beam_hit", at, 0.8f, 1.25f); var d = new Damage { Amount = damage * 0.35f, From = self, Point = at + dir * far, Dir = dir, Heavy = true, PartScale = 0.6f }; if (own) { d.From = null; self.Hurt(Zone.Core, d); } else if (area) area.Owner.Hurt(area.Zone, d); Bounced?.Invoke(self, own);
        }
        /// <summary>앞쪽 부채꼴 안의 상대를 벤다.</summary>
        public static bool Slash(Mech self, float range, float arc, float damage, float shake = 0, float freeze = 0, bool knock = false)
        {
            bool any = false;
            foreach (var m in Mech.All.ToArray())
            {
                if (m == self || m.Stopped || !Mech.Foes(m, self)) continue;
                var to = m.transform.position - self.transform.position; float up = Mathf.Abs(to.y); to.y = 0;
                if (m.Rolling && m.Safe && to.magnitude < range + 4 && up < 5) { m.Evaded(new Damage { From = self, Melee = true }); continue; }
                if (to.magnitude > range + 1.2f || up > 4 || Vector3.Angle(self.transform.forward, to) > arc) continue;
                if (Physics.Linecast(self.Center, m.Center, Layers.WorldMask)) continue;
                // 겨눈 높이에 가장 가까운 부위를 벤다. 못 찾으면 몸통이다
                var zone = Ray(self.Center, (self.AimPoint - self.Center).normalized, range + 2, self, out _, out var area, false, 0.7f) && area && area.Owner == m ? area.Zone : Zone.Core;
                var at = Vector3.Lerp(self.Center, m.Center, 0.7f);
                m.Hurt(zone, new Damage { Amount = damage, From = self, Point = at, Dir = to.normalized, Heavy = true, Melee = true, PartScale = 1.3f, Shake = shake, Freeze = freeze, Knock = knock });
                m.BoostBlockedUntil = Time.time + 1f;
                Fx.Impact(at, -to.normalized, Fx.Style.Saber); Fx.Cleave(at, self.transform.right, knock ? 1.5f : 1); Sound.At("saber_hit", at, 1f, knock ? 0.82f : Random.Range(0.94f, 1.1f)); any = true;
            }
            if (self.Hostile) foreach (var g in Ward.All.ToArray())
            {
                var near = g.Touch(self.Center); if (g.Destroyed || Vector3.Distance(near, self.Center) >= range + g.SlashReach || Vector3.Angle(self.transform.forward, near - self.Center) >= 70) continue;
                g.Hurt(new Damage { Amount = damage, From = self, Point = self.Center + self.transform.forward * range, Heavy = true }); Sound.At("saber_hit", near, 0.8f); any = true;
            }
            return any;
        }
        public static void Blast(Vector3 at, float radius, float damage, Mech from, bool hostile)
        {
            foreach (var m in Mech.All.ToArray())
            {
                if (m.Stopped || (from ? !Mech.Foes(m, from) : m.Hostile == hostile)) continue;
                float d = Vector3.Distance(m.Center, at) - 1.2f; if (m.Rolling && m.Safe && d < radius + 2.5f) { m.Evaded(new Damage { From = from }); continue; }
                if (d > radius || Physics.Linecast(at + Vector3.up * 0.4f, m.Center, Layers.WorldMask)) continue;
                m.Hurt(m.Grounded && at.y < m.Center.y - 1 ? Zone.Legs : Zone.Core, new Damage { Amount = damage * Mathf.Lerp(1, 0.4f, Mathf.Clamp01(d / radius)), From = from, Point = m.Center, Dir = (m.Center - at).normalized, Heavy = true, PartScale = 0.6f, Shake = Balance.Of("Poise.Blast") * Mathf.Lerp(1, 0.4f, Mathf.Clamp01(d / radius)) });
            }
            if (hostile) foreach (var g in Ward.All.ToArray())
                if (Vector3.Distance(g.Touch(at), at) < radius + g.BlastReach) g.Hurt(new Damage { Amount = damage * 0.8f, From = from, Point = at });
        }
    }

    /// <summary>유도 미사일과 포탄</summary>
    public sealed class Projectile : MonoBehaviour
    {
        static readonly System.Collections.Generic.List<Projectile> all = new System.Collections.Generic.List<Projectile>(); void OnEnable() => all.Add(this); void OnDisable() => all.Remove(this);
        /// <summary>그 기체를 쫓는 유도탄의 수. near는 가장 가까운 것까지의 거리(없으면 아주 크다), at은 그 자리</summary>
        public static int Chasing(Mech m, out float near, out Vector3 at) { int n = 0; near = float.MaxValue; at = m.Center; foreach (var p in all) if (p.target == m) { n++; float d = Vector3.Distance(p.transform.position, m.Center); if (d < near) { near = d; at = p.transform.position; } } return n; }
        Mech owner, target; Collider part; Vector3 velocity; float turn, life, radius, damage, direct, drop, smoke, age, top, phase; bool hostile, heavy, big, weave; Decoy lure; bool fooled;
        /// <summary>터졌다: 쏜 기체와 바로 맞은 부위(빗나갔으면 null)</summary>
        public static event System.Action<Mech, HitArea> Landed; /// <summary>다연장 미사일 한 발이 터졌다</summary>
        public static event System.Action<Mech, HitArea> Burst;

        public static Projectile Launch(GameObject look, Mech owner, Vector3 at, Vector3 dir, WeaponSpec w, float damage, float splash, Mech target, bool heavy)
        {
            var go = Instantiate(look, at, Quaternion.LookRotation(dir)); go.SetActive(true);
            var p = go.AddComponent<Projectile>();
            p.owner = owner; p.hostile = owner.Hostile; p.velocity = dir * w.Speed; p.turn = w.Turn; p.life = w.Life; p.radius = w.Radius; p.damage = splash; p.direct = damage; p.drop = w.Drop; p.target = target; p.heavy = heavy;
            return p;
        }
        /// <summary>바주카 탄: 크고, 연기를 끌고, 겨눈 부위가 있으면 그 부위로 간다</summary>
        public Projectile Big(float size, Collider at)
        {
            big = true; part = at; transform.localScale *= size; foreach (var t in GetComponentsInChildren<TrailRenderer>()) { t.widthMultiplier *= size; t.time *= 1.3f; } return this;
        }
        /// <summary>다연장 미사일: 느리게 솟았다가 빨라지며, 저마다 휘청이며 쫓아간다. 오래 날수록 더 급히 꺾어 맴돌지 않는다</summary>
        public Projectile Weave(Collider at) { weave = true; part = at; top = velocity.magnitude; phase = Random.value * 6.28f; transform.localScale *= 0.8f; return this; }
        /// <summary>그 기체를 쫓는 유도탄을 플레어로 돌린다. 이미 코앞(keep)까지 온 것은 늦었다. 돌린 수를 준다</summary>
        public static int Divert(Mech m, float keep, float range)
        {
            int n = 0; foreach (var p in all) { if (p.target != m || p.owner == m) continue; float d = Vector3.Distance(p.transform.position, m.Center); if (d < keep || d > range) continue; var to = Decoy.Any(); if (!to) break; p.target = null; p.part = null; p.lure = to; p.fooled = true; p.direct = p.damage = 0; p.turn = Mathf.Max(p.turn, 5); p.life = Mathf.Min(p.life, 2.2f); n++; } return n;
        }
        void Update()
        {
            float dt = Time.deltaTime; life -= dt; age += dt; if (weave) velocity = velocity.normalized * (top * Mathf.Lerp(0.45f, 1, age / 0.55f)); if (big && (smoke -= dt) <= 0) { smoke = 0.025f; Fx.Fume(transform.position - transform.forward * 0.6f, 0.35f); }
            if (target && !target.Stopped && turn > 0)
            {
                var want = ((part && part.enabled ? part.bounds.center : target.Center) - transform.position).normalized;
                float pull = turn; if (weave) { float far = Mathf.Clamp01((Vector3.Distance(transform.position, target.Center) - 7) / 20); want += (transform.right * Mathf.Sin(age * 8 + phase) + transform.up * Mathf.Cos(age * 7 + phase)) * (0.34f * far); pull *= Mathf.Lerp(0.5f, 4, age / 1.1f); }
                velocity = Vector3.RotateTowards(velocity, want.normalized * velocity.magnitude, pull * dt, 0);
            }
            else if (lure) { var to = lure.transform.position - transform.position; velocity = Vector3.RotateTowards(velocity, to.normalized * velocity.magnitude, turn * dt, 0); if (to.magnitude < 1.6f) life = 0; }
            velocity += Vector3.down * drop * dt;
            var step = velocity * dt;
            if (Shots.Ray(transform.position, step.normalized, step.magnitude + 0.2f, owner, out var hit, out var area) || life <= 0)
            {
                var at = hit.collider ? hit.point : transform.position; if (area && part && area.Owner == target && part.enabled) area = part.GetComponent<HitArea>(); if (weave) Burst?.Invoke(owner, area); else Landed?.Invoke(owner, area); // 부위를 겨눠 쏜 탄은 가는 길에 스친 곳이 아니라 겨눈 부위를 부순다
                if (fooled) { } else if (area) area.Owner.Hurt(area.Zone, new Damage { Amount = direct, From = owner, Point = at, Dir = velocity.normalized, Heavy = heavy, PartScale = 1, Shake = big ? Balance.Of("Poise.Blast") * 1.3f : 0 });
                else if (hit.collider) hit.collider.GetComponentInParent<Ward>()?.Hurt(new Damage { Amount = direct, From = owner, Point = at });
                if (damage > 0 && !area) Shots.Blast(at, radius, damage, owner, hostile);
                Fx.Explosion(at, heavy ? 1.5f : weave ? 0.5f : 0.75f); Sound.At("explosion", at, heavy ? 1f : 0.6f, weave ? Random.Range(1.15f, 1.35f) : 0);
                foreach (var t in GetComponentsInChildren<TrailRenderer>()) { t.transform.SetParent(null, true); t.autodestruct = true; }
                Destroy(gameObject); return;
            }
            transform.position += step; transform.rotation = Quaternion.LookRotation(velocity);
        }
    }
}
