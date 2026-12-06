using System.Collections.Generic;
using UnityEngine;

namespace LastRedemption
{
    /// <summary>
    /// Base commune : un GameObject racine, une position logique, et la liste des sprites
    /// du corps pour le flash blanc quand on touche l'entité.
    /// </summary>
    public abstract class Entity
    {
        public Transform Root;
        public Vector2 Pos;
        public bool Dead;
        protected float hitFlash;
        readonly List<SpriteRenderer> flashParts = new List<SpriteRenderer>();
        readonly List<Color> flashColors = new List<Color>();

        protected SpriteRenderer Part(SpriteRenderer sr, bool flashes = true)
        {
            if (flashes)
            {
                flashParts.Add(sr);
                flashColors.Add(sr.color);
            }
            return sr;
        }

        protected static Transform NewRoot(string name, Vector2 pos, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            return go.transform;
        }

        public void Flash() => hitFlash = 0.08f;

        protected void SyncFlash(float dt)
        {
            bool was = hitFlash > 0f;
            hitFlash -= dt;
            bool now = hitFlash > 0f;
            if (was == now && !now) return;
            for (int i = 0; i < flashParts.Count; i++)
                flashParts[i].color = now ? Color.white : flashColors[i];
        }

        public void Destroy()
        {
            Dead = true;
            if (Root) Object.Destroy(Root.gameObject);
        }
    }

    // ================================================================= Joueur
    public class Player : Entity
    {
        public const float Radius = 0.34f;

        public CharacterDef Def;
        public int Health, MaxHealth;
        public float Invulnerable, SpeedTimer, MultiShotTimer, ShieldTimer, FireTimer, Tilt;

        Transform visual;
        SpriteRenderer shield;
        GameObject body;

        public static Player Create(CharacterDef def, Vector2 pos, int health, Transform parent)
        {
            var p = new Player { Def = def, Pos = pos, Health = health, MaxHealth = def.Health };
            p.Root = NewRoot("Player", pos, parent);
            p.visual = new GameObject("Visual").transform;
            p.visual.SetParent(p.Root, false);
            p.body = p.visual.gameObject;
            BuildSurvivor(def, p.visual, 20);
            p.shield = SpriteFactory.Create("Shield", SpriteFactory.Ring, Palette.Shield, Vector2.zero, 1.25f, 27, p.Root);
            p.shield.enabled = false;
            return p;
        }

        /// <summary>Survivant vu de dessus, arme pointée vers le haut. Réutilisé par l'écran titre.</summary>
        public static void BuildSurvivor(CharacterDef def, Transform parent, int order)
        {
            SpriteFactory.Create("Shadow", SpriteFactory.Circle, Palette.Shadow, new Vector2(0.06f, -0.12f), 0.8f, order - 1, parent);
            SpriteFactory.CreateScaled("Backpack", SpriteFactory.Square, Palette.Backpack, new Vector2(0f, -0.2f), new Vector2(0.44f, 0.3f), order, parent);
            SpriteFactory.Create("Body", SpriteFactory.Circle, def.Body, Vector2.zero, 0.68f, order + 1, parent);
            SpriteFactory.CreateScaled("Gun", SpriteFactory.Square, Palette.Gun, new Vector2(0f, 0.47f), new Vector2(0.1f, 0.55f), order + 2, parent);
            SpriteFactory.Create("HandR", SpriteFactory.Circle, def.Skin, new Vector2(0.07f, 0.42f), 0.14f, order + 3, parent);
            SpriteFactory.Create("HandL", SpriteFactory.Circle, def.Skin, new Vector2(-0.07f, 0.30f), 0.14f, order + 3, parent);
            SpriteFactory.Create("Head", SpriteFactory.Circle, def.Skin, new Vector2(0f, 0.02f), 0.38f, order + 4, parent);
            SpriteFactory.Create("Hair", SpriteFactory.Circle, def.Hair, new Vector2(0f, -0.06f), 0.32f, order + 5, parent);
            if (def.Name == "Mara")
                SpriteFactory.CreateScaled("Ponytail", SpriteFactory.Square, def.Hair, new Vector2(0f, -0.26f), new Vector2(0.08f, 0.2f), order + 5, parent);
        }

        public void Sync(float time)
        {
            Root.localPosition = Pos;
            visual.localRotation = Quaternion.Euler(0f, 0f, -Tilt * Mathf.Rad2Deg);
            // clignote pendant l'invincibilité
            body.SetActive(Invulnerable <= 0f || Mathf.FloorToInt(Invulnerable * 12f) % 2 == 1);
            shield.enabled = ShieldTimer > 0f;
            if (shield.enabled)
                shield.color = new Color(Palette.Shield.r, Palette.Shield.g, Palette.Shield.b, 0.55f + Mathf.Sin(time * 10f) * 0.2f);
        }
    }

    // ================================================================= Ennemis
    public class Enemy : Entity
    {
        public EnemyType Type;
        public EnemyDef Def;
        public int Health;
        public float T, ShootTimer, TargetY, Phase;

        Transform visual;

        public float Radius => Def.Radius;

        public static Enemy Create(EnemyType type, Vector2 pos, float targetY, Transform parent)
        {
            var def = GameData.Enemy(type);
            var e = new Enemy
            {
                Type = type, Def = def, Pos = pos, Health = def.Health, TargetY = targetY,
                ShootTimer = Random.Range(0.8f, 1.6f), Phase = Random.Range(0f, 6f)
            };
            e.Root = NewRoot(type.ToString(), pos, parent);
            float r = def.Radius;
            SpriteFactory.Create("Shadow", SpriteFactory.Circle, Palette.Shadow, new Vector2(0.08f, -0.12f), r * 2f, 9, e.Root);
            e.visual = new GameObject("Visual").transform;
            e.visual.SetParent(e.Root, false);
            var v = e.visual;

            switch (type)
            {
                case EnemyType.Rodeur:
                    // silhouette nerveuse : deux carrés tournés forment des pointes
                    e.Part(SpriteFactory.CreateScaled("Spikes", SpriteFactory.Square, def.Body, Vector2.zero, Vector2.one * r * 1.75f, 10, v, 0f));
                    e.Part(SpriteFactory.CreateScaled("Spikes2", SpriteFactory.Square, def.Body, Vector2.zero, Vector2.one * r * 1.75f, 10, v, 45f));
                    e.Part(SpriteFactory.Create("Body", SpriteFactory.Circle, def.Body, Vector2.zero, r * 1.9f, 11, v));
                    break;
                case EnemyType.Cracheur:
                    var pustule = new Color(0.53f, 0.72f, 0.29f);
                    e.Part(SpriteFactory.Create("Body", SpriteFactory.Circle, def.Body, Vector2.zero, r * 2f, 10, v));
                    e.Part(SpriteFactory.Create("Pustule", SpriteFactory.Circle, pustule, new Vector2(-0.2f, 0.15f), 0.34f, 11, v));
                    e.Part(SpriteFactory.Create("Pustule", SpriteFactory.Circle, pustule, new Vector2(0.22f, -0.05f), 0.28f, 11, v));
                    SpriteFactory.CreateScaled("Mouth", SpriteFactory.Circle, Palette.Mouth, new Vector2(0f, -0.22f), new Vector2(0.32f, 0.16f), 12, v);
                    break;
                default:
                    var plate = new Color(0.24f, 0.16f, 0.30f);
                    e.Part(SpriteFactory.Create("ShoulderL", SpriteFactory.Circle, def.Body, new Vector2(-r - 0.05f, -0.1f), 0.44f, 10, v));
                    e.Part(SpriteFactory.Create("ShoulderR", SpriteFactory.Circle, def.Body, new Vector2(r + 0.05f, -0.1f), 0.44f, 10, v));
                    e.Part(SpriteFactory.CreateScaled("Body", SpriteFactory.Square, def.Body, Vector2.zero, new Vector2(r * 2f, r * 1.7f), 11, v));
                    e.Part(SpriteFactory.CreateScaled("PlateL", SpriteFactory.Square, plate, new Vector2(-r * 0.5f, r * 0.35f), new Vector2(r * 0.6f, r * 0.5f), 12, v));
                    e.Part(SpriteFactory.CreateScaled("PlateR", SpriteFactory.Square, plate, new Vector2(r * 0.5f, r * 0.35f), new Vector2(r * 0.6f, r * 0.5f), 12, v));
                    break;
            }
            // les yeux regardent vers le bas, vers le joueur
            SpriteFactory.Create("EyeL", SpriteFactory.Circle, def.Eye, new Vector2(-r * 0.35f, -r * 0.15f), 0.14f, 13, v);
            SpriteFactory.Create("EyeR", SpriteFactory.Circle, def.Eye, new Vector2(r * 0.35f, -r * 0.15f), 0.14f, 13, v);
            return e;
        }

        public void Sync(float dt)
        {
            Root.localPosition = Pos;
            float wobble = 1f + Mathf.Sin(T * 10f + Phase) * 0.06f;
            visual.localScale = new Vector3(wobble, 2f - wobble, 1f);
            if (Type == EnemyType.Rodeur) visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(T * 8f + Phase) * 12f);
            SyncFlash(dt);
        }
    }

    // ================================================================= Boss
    public class Boss : Entity
    {
        public const string Name = "La Matriarche";
        public static readonly Vector2 HalfSize = new Vector2(1.5f, 1.05f);

        public int Health, MaxHealth;
        public float T, ShootTimer = 2f, MineTimer = 3f, BurstTimer;
        public int Pattern, BurstLeft;

        Transform visual;

        public bool Enraged => Health < MaxHealth * 0.4f;

        public static Boss Create(int health, Vector2 pos, Transform parent)
        {
            var b = new Boss { Health = health, MaxHealth = health, Pos = pos };
            b.Root = NewRoot("Boss", pos, parent);
            SpriteFactory.CreateScaled("Shadow", SpriteFactory.Circle, Palette.Shadow, new Vector2(0.15f, -0.25f), new Vector2(3.2f, 2.3f), 9, b.Root);
            b.visual = new GameObject("Visual").transform;
            b.visual.SetParent(b.Root, false);
            b.Part(SpriteFactory.CreateScaled("Body", SpriteFactory.Circle, Palette.Boss, Vector2.zero, HalfSize * 2f, 10, b.visual));
            Vector3[] sacs = { new Vector3(-0.9f, 0.4f, 0.76f), new Vector3(0.85f, 0.35f, 0.84f), new Vector3(-0.3f, 0.75f, 0.6f),
                               new Vector3(0.4f, -0.55f, 0.6f), new Vector3(-0.75f, -0.45f, 0.52f) };
            foreach (var s in sacs)
                b.Part(SpriteFactory.Create("Sac", SpriteFactory.Circle, Palette.BossSac, new Vector2(s.x, s.y), s.z, 11, b.visual));
            SpriteFactory.CreateScaled("Mouth", SpriteFactory.Circle, Palette.Mouth, new Vector2(0f, -0.25f), new Vector2(0.9f, 0.45f), 12, b.visual);
            var eye = new Color(1f, 0.87f, 0.33f);
            SpriteFactory.Create("Eye", SpriteFactory.Circle, eye, new Vector2(-0.35f, 0.15f), 0.2f, 13, b.visual);
            SpriteFactory.Create("Eye", SpriteFactory.Circle, eye, new Vector2(0.35f, 0.15f), 0.2f, 13, b.visual);
            SpriteFactory.Create("Eye", SpriteFactory.Circle, eye, new Vector2(0f, 0.35f), 0.16f, 13, b.visual);
            return b;
        }

        public void Sync(float dt)
        {
            Root.localPosition = Pos;
            float pulse = 1f + Mathf.Sin(T * 4f) * 0.05f;
            visual.localScale = new Vector3(pulse, pulse, 1f);
            SyncFlash(dt);
        }
    }

    // ================================================================= Mine (posée par le boss)
    public class Mine : Entity
    {
        public const float ArmDelay = 0.8f, Lifetime = 9f, TriggerRadius = 0.55f;
        public Vector2 From;
        public float T;
        SpriteRenderer light, ring, shadow;
        Transform body;

        public bool Armed => T > ArmDelay;

        public static Mine Create(Vector2 from, Vector2 target, Transform parent)
        {
            var m = new Mine { Pos = target, From = from };
            m.Root = NewRoot("Mine", from, parent);
            m.shadow = SpriteFactory.Create("Shadow", SpriteFactory.Circle, Palette.Shadow, Vector2.zero, 0.6f, 7, parent);
            m.shadow.transform.localPosition = target + new Vector2(0.05f, -0.08f);
            m.body = m.Root;
            SpriteFactory.Create("Pod", SpriteFactory.Circle, Palette.Mine, Vector2.zero, 0.6f, 8, m.Root);
            var spot = new Color(0.35f, 0.20f, 0.28f);
            SpriteFactory.Create("Spot", SpriteFactory.Circle, spot, new Vector2(-0.1f, 0.08f), 0.2f, 9, m.Root);
            SpriteFactory.Create("Spot", SpriteFactory.Circle, spot, new Vector2(0.12f, -0.06f), 0.16f, 9, m.Root);
            m.light = SpriteFactory.Create("Light", SpriteFactory.Circle, Palette.MineLight, Vector2.zero, 0.16f, 10, m.Root);
            m.ring = SpriteFactory.Create("Range", SpriteFactory.Ring, new Color(1f, 0.25f, 0.25f, 0.25f), Vector2.zero, TriggerRadius * 2f, 7, m.Root);
            return m;
        }

        public void Sync()
        {
            // vol en cloche depuis le boss jusqu'à sa cible
            float k = Mathf.Clamp01(T / 0.6f);
            Vector2 p = Vector2.Lerp(From, Pos, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 1.5f;
            Root.localPosition = p;
            shadow.transform.localScale = Vector3.one * 0.6f * k;
            bool blink = Mathf.FloorToInt(T * (T > 7f ? 10f : 4f)) % 2 == 1;
            light.color = Armed && blink ? Palette.MineLight : new Color(0.35f, 0.06f, 0.06f);
            ring.enabled = Armed;
        }

        public void Remove()
        {
            if (shadow) Object.Destroy(shadow.gameObject);
            Destroy();
        }
    }

    // ================================================================= Bonus
    public class BonusPickup : Entity
    {
        public BonusType Type;
        public float T;
        Transform visual;

        public static BonusPickup Create(BonusType type, Vector2 pos, Transform parent)
        {
            var b = new BonusPickup { Type = type, Pos = pos };
            b.Root = NewRoot("Bonus_" + type, pos, parent);
            b.visual = b.Root;
            var ink = new Color(0.09f, 0.13f, 0.11f);
            SpriteFactory.Create("Glow", SpriteFactory.Circle, new Color(1f, 1f, 1f, 0.15f), Vector2.zero, 0.9f, 15, b.Root);
            SpriteFactory.Create("Box", SpriteFactory.Square, GameData.BonusColor(type), Vector2.zero, 0.56f, 16, b.Root);
            switch (type)
            {
                case BonusType.Soin:
                    SpriteFactory.CreateScaled("Cross", SpriteFactory.Square, ink, Vector2.zero, new Vector2(0.1f, 0.36f), 17, b.Root);
                    SpriteFactory.CreateScaled("Cross", SpriteFactory.Square, ink, Vector2.zero, new Vector2(0.36f, 0.1f), 17, b.Root);
                    break;
                case BonusType.Vitesse:
                    SpriteFactory.CreateScaled("Bolt", SpriteFactory.Square, ink, new Vector2(0.03f, 0.08f), new Vector2(0.08f, 0.24f), 17, b.Root, -25f);
                    SpriteFactory.CreateScaled("Bolt", SpriteFactory.Square, ink, new Vector2(-0.03f, -0.08f), new Vector2(0.08f, 0.24f), 17, b.Root, -25f);
                    SpriteFactory.CreateScaled("Bolt", SpriteFactory.Square, ink, Vector2.zero, new Vector2(0.2f, 0.07f), 17, b.Root);
                    break;
                case BonusType.MultiTir:
                    for (int i = -1; i <= 1; i++)
                        SpriteFactory.CreateScaled("Shot", SpriteFactory.Square, ink, new Vector2(i * 0.12f, 0f), new Vector2(0.06f, 0.34f), 17, b.Root, i * -15f);
                    break;
                default:
                    SpriteFactory.Create("Shield", SpriteFactory.Ring, ink, Vector2.zero, 0.36f, 17, b.Root);
                    SpriteFactory.Create("Core", SpriteFactory.Circle, ink, Vector2.zero, 0.14f, 17, b.Root);
                    break;
            }
            return b;
        }

        public void Sync()
        {
            Root.localPosition = Pos;
            visual.localScale = Vector3.one * (1f + Mathf.Sin(T * 6f) * 0.08f);
        }
    }

    // ================================================================= Projectiles
    public class Bullet
    {
        public Vector2 Pos, Vel;
        public float Radius;
        public bool Dead;
        public SpriteRenderer Sprite;
        public SpriteRenderer Glow;
    }

    /// <summary>Projectiles du joueur et des ennemis, avec un recyclage simple des sprites.</summary>
    public class BulletSystem
    {
        public readonly List<Bullet> Player = new List<Bullet>();
        public readonly List<Bullet> Enemy = new List<Bullet>();
        readonly Stack<Bullet> poolPlayer = new Stack<Bullet>();
        readonly Stack<Bullet> poolEnemy = new Stack<Bullet>();
        readonly Transform root;

        public BulletSystem(Transform parent)
        {
            root = new GameObject("Bullets").transform;
            root.SetParent(parent, false);
        }

        public void FirePlayer(Vector2 pos, Vector2 vel)
        {
            Bullet b;
            if (poolPlayer.Count > 0) b = poolPlayer.Pop();
            else
            {
                b = new Bullet { Radius = 0.1f };
                b.Sprite = SpriteFactory.CreateScaled("PlayerBullet", SpriteFactory.Square, Palette.PlayerBullet, Vector2.zero, new Vector2(0.1f, 0.5f), 30, root);
            }
            b.Pos = pos; b.Vel = vel; b.Dead = false;
            b.Sprite.gameObject.SetActive(true);
            b.Sprite.transform.localPosition = pos;
            b.Sprite.transform.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(vel.x, vel.y) * Mathf.Rad2Deg);
            Player.Add(b);
        }

        public void FireEnemy(Vector2 pos, Vector2 vel, float radius = 0.14f)
        {
            Bullet b;
            if (poolEnemy.Count > 0) b = poolEnemy.Pop();
            else
            {
                b = new Bullet();
                b.Sprite = SpriteFactory.Create("Acid", SpriteFactory.Circle, Palette.Acid, Vector2.zero, 1f, 32, root);
                b.Glow = SpriteFactory.Create("Glow", SpriteFactory.Circle, Palette.AcidGlow, Vector2.zero, 1.8f, -1, b.Sprite.transform);
                b.Glow.sortingOrder = 31;
            }
            b.Pos = pos; b.Vel = vel; b.Radius = radius; b.Dead = false;
            b.Sprite.gameObject.SetActive(true);
            b.Sprite.transform.localScale = Vector3.one * radius * 2f;
            b.Sprite.transform.localPosition = pos;
            Enemy.Add(b);
        }

        public void Tick(float dt, Rect bounds)
        {
            Move(Player, poolPlayer, dt, bounds);
            Move(Enemy, poolEnemy, dt, bounds);
        }

        static void Move(List<Bullet> list, Stack<Bullet> pool, float dt, Rect bounds)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var b = list[i];
                b.Pos += b.Vel * dt;
                if (b.Dead || !bounds.Contains(b.Pos))
                {
                    b.Sprite.gameObject.SetActive(false);
                    pool.Push(b);
                    list.RemoveAt(i);
                    continue;
                }
                b.Sprite.transform.localPosition = b.Pos;
            }
        }

        public void ClearEnemy()
        {
            foreach (var b in Enemy) b.Dead = true;
        }
    }

    // ================================================================= Particules
    public class ParticleSystem2D
    {
        class Particle { public SpriteRenderer Sprite; public Vector2 Pos, Vel; public float Life, Max, Size; public Color Color; }

        readonly List<Particle> alive = new List<Particle>();
        readonly Stack<Particle> pool = new Stack<Particle>();
        readonly Transform root;

        public ParticleSystem2D(Transform parent)
        {
            root = new GameObject("Particles").transform;
            root.SetParent(parent, false);
        }

        public void Burst(Vector2 pos, Color color, int count, float speed = 4f, float life = 0.5f)
        {
            for (int i = 0; i < count; i++)
            {
                var p = pool.Count > 0 ? pool.Pop() : new Particle
                {
                    Sprite = SpriteFactory.Create("Particle", SpriteFactory.Circle, Color.white, Vector2.zero, 1f, 40, root)
                };
                float a = Random.Range(0f, Mathf.PI * 2f);
                p.Pos = pos;
                p.Vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(0.3f, 1f) * speed;
                p.Life = p.Max = life;
                p.Size = Random.Range(0.1f, 0.26f);
                p.Color = color;
                p.Sprite.gameObject.SetActive(true);
                alive.Add(p);
            }
        }

        public void Tick(float dt)
        {
            float drag = Mathf.Pow(0.92f, dt * 60f);
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                var p = alive[i];
                p.Life -= dt;
                if (p.Life <= 0f)
                {
                    p.Sprite.gameObject.SetActive(false);
                    pool.Push(p);
                    alive.RemoveAt(i);
                    continue;
                }
                p.Pos += p.Vel * dt;
                p.Vel *= drag;
                p.Sprite.transform.localPosition = p.Pos;
                p.Sprite.transform.localScale = Vector3.one * p.Size;
                p.Sprite.color = new Color(p.Color.r, p.Color.g, p.Color.b, p.Life / p.Max);
            }
        }
    }
}
