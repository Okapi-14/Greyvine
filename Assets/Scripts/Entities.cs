using System.Collections.Generic;
using UnityEngine;
using Shape = Greyvine.ModelFactory.Shape;

namespace Greyvine
{
    /// <summary>
    /// Base commune. La logique du jeu se fait sur le sol, en 2D : Pos.x = gauche/droite, Pos.y = profondeur.
    /// L'affichage place le modèle 3D en (x, 0, y).
    /// </summary>
    public abstract class Entity
    {
        public Transform Root;
        public Vector2 Pos;
        public bool Dead;
        protected float hitFlash;
        readonly List<MeshRenderer> flashParts = new List<MeshRenderer>();
        readonly List<Material> flashMaterials = new List<Material>();

        public static Vector3 World(Vector2 p, float height = 0f) => new Vector3(p.x, height, p.y);

        /// <summary>Ajoute une pièce qui deviendra blanche quand l'entité est touchée.</summary>
        protected MeshRenderer Flashing(MeshRenderer mr)
        {
            flashParts.Add(mr);
            flashMaterials.Add(mr.sharedMaterial);
            return mr;
        }

        protected static Transform NewRoot(string name, Vector2 pos, Transform parent)
        {
            var t = ModelFactory.Group(name, parent);
            t.localPosition = World(pos);
            return t;
        }

        public void Flash() => hitFlash = 0.08f;

        protected void SyncFlash(float dt, Color flashColor)
        {
            bool was = hitFlash > 0f;
            hitFlash -= dt;
            bool now = hitFlash > 0f;
            if (was == now && !now) return;
            var white = ModelFactory.Lit(flashColor);
            for (int i = 0; i < flashParts.Count; i++)
                flashParts[i].sharedMaterial = now ? white : flashMaterials[i];
        }

        public void Destroy()
        {
            Dead = true;
            if (Root) Object.Destroy(Root.gameObject);
        }

        protected static void Eyes(Transform parent, Color color, float y, float z, float spread, float size)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                ModelFactory.Part(parent, Shape.Sphere, Color.white, new Vector3(s * spread, y, z), new Vector3(size, size, size * 0.6f), false);
                ModelFactory.Part(parent, Shape.Sphere, color, new Vector3(s * spread, y, z + size * 0.25f), new Vector3(size, size, size * 0.7f) * 0.55f, false);
            }
        }
    }

    // ================================================================= Joueur
    public class Player : Entity
    {
        public const float Radius = 0.36f;
        const float ModelScale = 1.45f;

        public CharacterDef Def;
        public int Health, MaxHealth;
        public float Invulnerable, SpeedTimer, MultiShotTimer, ShieldTimer, FireTimer, Tilt, Recoil;

        Transform visual, shield;

        public static Player Create(CharacterDef def, Vector2 pos, int health, Transform parent)
        {
            var p = new Player { Def = def, Pos = pos, Health = health, MaxHealth = def.Health };
            p.Root = NewRoot("Player", pos, parent);
            p.visual = BuildSurvivor(def, p.Root);
            p.visual.localScale = Vector3.one * ModelScale;

            // bouclier : six petites sphères qui tournent autour du survivant
            p.shield = ModelFactory.Group("Shield", p.Root);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                ModelFactory.Part(p.shield, Shape.Ico, Palette.Shield, new Vector3(Mathf.Cos(a), 0.8f, Mathf.Sin(a)) * 0.95f, 0.28f, false);
            }
            p.shield.gameObject.SetActive(false);

            // anneau ambre au sol : on repère son survivant d'un coup d'œil
            var halo = ModelFactory.Group("Halo", p.Root);
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f;
                var dash = ModelFactory.Part(halo, Shape.Cube, Palette.Halo, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.1f,
                                             new Vector3(0.08f, 0.02f, 0.36f), false);
                dash.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
            }
            halo.localPosition = new Vector3(0f, 0.03f, 0f);
            return p;
        }

        /// <summary>Survivant low-poly, arme pointée vers l'avant (+Z). Réutilisé par l'écran titre.</summary>
        public static Transform BuildSurvivor(CharacterDef def, Transform parent)
        {
            var g = ModelFactory.Group("Survivor_" + def.Name, parent);
            ModelFactory.Part(g, Shape.Capsule, def.Body, new Vector3(0f, 0.55f, 0f), new Vector3(0.55f, 0.4f, 0.5f));
            ModelFactory.Part(g, Shape.Cube, Palette.Backpack, new Vector3(0f, 0.65f, -0.3f), new Vector3(0.45f, 0.5f, 0.25f));
            ModelFactory.Part(g, Shape.Sphere, def.Skin, new Vector3(0f, 1.22f, 0f), 0.5f);
            ModelFactory.Part(g, Shape.Sphere, def.Hair, new Vector3(0f, 1.32f, -0.06f), new Vector3(0.52f, 0.38f, 0.5f));
            if (def.Name == "Mara")
                ModelFactory.Part(g, Shape.Capsule, def.Hair, new Vector3(0f, 1.1f, -0.3f), new Vector3(0.12f, 0.25f, 0.12f));
            ModelFactory.Part(g, Shape.Cube, Palette.Gun, new Vector3(0.12f, 0.72f, 0.45f), new Vector3(0.12f, 0.14f, 0.7f));
            ModelFactory.Part(g, Shape.Sphere, def.Skin, new Vector3(0.12f, 0.7f, 0.25f), 0.16f);
            ModelFactory.Part(g, Shape.Sphere, def.Skin, new Vector3(-0.1f, 0.7f, 0.15f), 0.16f);
            for (int s = -1; s <= 1; s += 2)
                ModelFactory.Part(g, Shape.Capsule, Palette.Pants, new Vector3(s * 0.14f, 0.14f, 0f), new Vector3(0.16f, 0.12f, 0.16f));
            return g;
        }

        public void Sync(float time)
        {
            Root.localPosition = World(Pos);
            Root.localRotation = Quaternion.Euler(0f, Tilt * 0.4f * Mathf.Rad2Deg, -Tilt * 0.6f * Mathf.Rad2Deg);
            Recoil = Mathf.Max(0f, Recoil - 0.2f);
            visual.localScale = new Vector3(1f + Recoil * 0.04f, 1f - Recoil * 0.05f, 1f) * ModelScale;
            // clignote pendant l'invincibilité
            visual.gameObject.SetActive(Invulnerable <= 0f || Mathf.FloorToInt(Invulnerable * 12f) % 2 == 1);
            shield.gameObject.SetActive(ShieldTimer > 0f);
            if (ShieldTimer > 0f) shield.localRotation = Quaternion.Euler(0f, time * 180f, 0f);
        }
    }

    // ================================================================= Ennemis
    public class Enemy : Entity
    {
        const float ModelScale = 1.35f;

        public EnemyType Type;
        public EnemyDef Def;
        public int Health;
        public float T, ShootTimer, TargetY, Phase, Squash;

        Transform body;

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
            e.body = ModelFactory.Group("Body", e.Root);
            e.body.localScale = Vector3.one * ModelScale;
            var b = e.body;

            switch (type)
            {
                case EnemyType.Rodeur:
                    e.Flashing(ModelFactory.Part(b, Shape.Ico, def.Body, new Vector3(0f, 0.45f, 0f), 0.8f));
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3f;
                        var spike = e.Flashing(ModelFactory.Part(b, Shape.Cone, def.Body,
                            new Vector3(Mathf.Cos(a) * 0.35f, 0.55f + (i % 2) * 0.1f, Mathf.Sin(a) * 0.35f), new Vector3(0.18f, 0.4f, 0.18f)));
                        // la pointe sort vers l'extérieur
                        spike.transform.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(Mathf.Cos(a), 0.6f, Mathf.Sin(a)));
                    }
                    Eyes(b, def.Eye, 0.55f, 0.33f, 0.13f, 0.16f);
                    break;

                case EnemyType.Cracheur:
                    e.Flashing(ModelFactory.Part(b, Shape.IcoSmooth, def.Body, new Vector3(0f, 0.5f, 0f), new Vector3(1f, 0.9f, 1f)));
                    var pus = Palette.Hex(0xa3b04e);
                    e.Flashing(ModelFactory.Part(b, Shape.Sphere, pus, new Vector3(-0.3f, 0.85f, -0.1f), 0.32f));
                    e.Flashing(ModelFactory.Part(b, Shape.Sphere, pus, new Vector3(0.32f, 0.7f, -0.2f), 0.26f));
                    e.Flashing(ModelFactory.Part(b, Shape.Sphere, pus, new Vector3(0.05f, 0.95f, 0.15f), 0.22f));
                    ModelFactory.Part(b, Shape.Sphere, Palette.Mouth, new Vector3(0f, 0.38f, 0.42f), new Vector3(0.34f, 0.2f, 0.15f), false);
                    Eyes(b, def.Eye, 0.62f, 0.4f, 0.17f, 0.17f);
                    break;

                default:
                    e.Flashing(ModelFactory.Part(b, Shape.Cube, def.Body, new Vector3(0f, 0.7f, 0f), new Vector3(1.2f, 1f, 0.95f)));
                    e.Flashing(ModelFactory.Part(b, Shape.Cube, def.Body, new Vector3(0f, 1.32f, 0.05f), new Vector3(0.55f, 0.35f, 0.5f)));
                    var plate = Palette.Hex(0x3a3244);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        e.Flashing(ModelFactory.Part(b, Shape.Sphere, def.Body, new Vector3(s * 0.72f, 1f, 0f), 0.55f));
                        e.Flashing(ModelFactory.Part(b, Shape.Capsule, def.Body, new Vector3(s * 0.75f, 0.45f, 0.05f), new Vector3(0.3f, 0.35f, 0.3f)));
                        e.Flashing(ModelFactory.Part(b, Shape.Capsule, def.Body, new Vector3(s * 0.25f, 0.15f, 0f), new Vector3(0.3f, 0.15f, 0.3f)));
                        ModelFactory.Part(b, Shape.Cube, plate, new Vector3(s * 0.3f, 0.85f, 0.48f), new Vector3(0.42f, 0.35f, 0.05f), false);
                    }
                    Eyes(b, def.Eye, 1.35f, 0.27f, 0.12f, 0.12f);
                    break;
            }
            return e;
        }

        public void Sync(float dt, Vector2 lookAt)
        {
            Root.localPosition = World(Pos);
            Vector2 d = lookAt - Pos;
            Root.localRotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 0f);
            Squash = Mathf.Max(0f, Squash - 0.12f);
            float hop = Type == EnemyType.Rodeur ? Mathf.Abs(Mathf.Sin(T * 9f + Phase)) * 0.35f : 0f;
            float wob = Mathf.Sin(T * 8f + Phase) * 0.05f;
            body.localPosition = new Vector3(0f, hop, 0f);
            body.localScale = new Vector3(1f + wob + Squash * 0.25f, 1f - wob - Squash * 0.25f, 1f + wob + Squash * 0.25f) * ModelScale;
            SyncFlash(dt, Palette.Hex(0xffe6e6));
        }
    }

    // ================================================================= Boss
    public class Boss : Entity
    {
        public const string Name = "La Matriarche";
        public static readonly Vector2 HalfSize = new Vector2(1.5f, 1.1f);
        const float ModelScale = 1.15f;

        public int Health, MaxHealth;
        public float T, ShootTimer = 2f, MineTimer = 3f, BurstTimer, Squash;
        public int Pattern, BurstLeft;

        Transform body;

        public bool Enraged => Health < MaxHealth * 0.4f;

        public static Boss Create(int health, Vector2 pos, Transform parent)
        {
            var b = new Boss { Health = health, MaxHealth = health, Pos = pos };
            b.Root = NewRoot("Boss", pos, parent);
            b.Root.localRotation = Quaternion.Euler(0f, 180f, 0f);   // regarde vers le joueur
            b.body = ModelFactory.Group("Body", b.Root);
            b.body.localScale = Vector3.one * ModelScale;
            var g = b.body;
            b.Flashing(ModelFactory.Part(g, Shape.IcoSmooth, Palette.Boss, new Vector3(0f, 1.2f, 0f), new Vector3(3f, 2.2f, 2.1f)));
            float[,] sacs = { { -1.1f, 1.8f, -0.2f, 0.9f }, { 1.05f, 1.7f, -0.1f, 1f }, { -0.3f, 2.3f, -0.3f, 0.75f },
                              { 0.6f, 2.2f, 0.2f, 0.6f }, { -0.9f, 0.8f, 0.6f, 0.6f }, { 1f, 0.9f, 0.5f, 0.55f } };
            for (int i = 0; i < sacs.GetLength(0); i++)
                b.Flashing(ModelFactory.Part(g, Shape.IcoSmooth, Palette.BossSac, new Vector3(sacs[i, 0], sacs[i, 1], sacs[i, 2]), sacs[i, 3]));
            ModelFactory.Part(g, Shape.Sphere, Palette.Mouth, new Vector3(0f, 0.9f, 1f), new Vector3(1f, 0.45f, 0.3f), false);
            for (int s = -1; s <= 1; s++)
            {
                var tooth = ModelFactory.Part(g, Shape.Cone, Color.white, new Vector3(s * 0.25f, 1.05f, 1.05f), new Vector3(0.12f, 0.2f, 0.12f), false);
                tooth.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            }
            Eyes(g, Palette.BossEye, 1.55f, 0.95f, 0.4f, 0.26f);
            ModelFactory.Part(g, Shape.Sphere, Palette.BossEye, new Vector3(0f, 1.95f, 0.85f), new Vector3(0.22f, 0.22f, 0.15f), false);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Flashing(ModelFactory.Part(g, Shape.Capsule, Palette.Boss, new Vector3(s * 1.2f, 0.25f, -0.5f), new Vector3(0.4f, 0.35f, 0.4f)));
                b.Flashing(ModelFactory.Part(g, Shape.Capsule, Palette.Boss, new Vector3(s * 1.2f, 0.25f, 0.4f), new Vector3(0.4f, 0.35f, 0.4f)));
            }
            return b;
        }

        public void Sync(float dt)
        {
            Root.localPosition = World(Pos);
            Squash = Mathf.Max(0f, Squash - 0.08f);
            float p = Mathf.Sin(T * 4f) * 0.04f;
            body.localScale = new Vector3(1f + p + Squash * 0.12f, 1f - p - Squash * 0.12f, 1f + p) * ModelScale;
            SyncFlash(dt, Palette.Hex(0xffd0e4));
        }
    }

    // ================================================================= Mine (posée par le boss)
    public class Mine : Entity
    {
        public const float ArmDelay = 0.8f, Lifetime = 9f, TriggerRadius = 0.6f;
        public Vector2 From;
        public float T;
        MeshRenderer lightRenderer;
        Transform pod, ring;

        public bool Armed => T > ArmDelay;

        public static Mine Create(Vector2 from, Vector2 target, Transform parent)
        {
            var m = new Mine { Pos = target, From = from };
            m.Root = NewRoot("Mine", target, parent);
            m.pod = ModelFactory.Group("Pod", m.Root);
            ModelFactory.Part(m.pod, Shape.Ico, Palette.Mine, Vector3.zero, 0.6f);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                var dir = new Vector3(Mathf.Cos(a), 0.3f, Mathf.Sin(a));
                var spike = ModelFactory.Part(m.pod, Shape.Cone, Palette.MineSpike, dir.normalized * 0.28f, new Vector3(0.12f, 0.25f, 0.12f));
                spike.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
            }
            m.lightRenderer = ModelFactory.Part(m.pod, Shape.Sphere, Palette.MineLightOff, new Vector3(0f, 0.3f, 0f), 0.18f, false);
            // zone de déclenchement dessinée au sol
            m.ring = ModelFactory.Group("Range", m.Root);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                var dash = ModelFactory.Part(m.ring, Shape.Cube, Palette.MineLight, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * TriggerRadius * 1.1f,
                                             new Vector3(0.06f, 0.02f, 0.22f), false);
                dash.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
            }
            m.ring.localPosition = new Vector3(0f, 0.03f, 0f);
            m.ring.gameObject.SetActive(false);
            return m;
        }

        public void Sync()
        {
            // vol en cloche depuis le boss jusqu'à sa cible
            float k = Mathf.Clamp01(T / 0.6f);
            Vector2 p = Vector2.Lerp(From, Pos, k);
            pod.position = Root.parent.TransformPoint(World(p, 0.3f + Mathf.Sin(k * Mathf.PI) * 4f));
            pod.Rotate(0f, 1.2f, 0f);
            bool blink = Mathf.FloorToInt(T * (T > 7f ? 10f : 4f)) % 2 == 1;
            lightRenderer.sharedMaterial = ModelFactory.Lit(Armed && blink ? Palette.MineLight : Palette.MineLightOff);
            ring.gameObject.SetActive(Armed);
        }
    }

    // ================================================================= Bonus
    public class BonusPickup : Entity
    {
        public BonusType Type;
        public float T;

        public static BonusPickup Create(BonusType type, Vector2 pos, Transform parent)
        {
            var b = new BonusPickup { Type = type, Pos = pos };
            b.Root = NewRoot("Bonus_" + type, pos, parent);
            var g = ModelFactory.Group("Crate", b.Root);
            g.localScale = Vector3.one * 1.3f;
            var c = GameData.BonusColor(type);
            // caisse en bois avec une bande de couleur pour reconnaître le bonus
            ModelFactory.Part(g, Shape.Cube, Palette.Wood, Vector3.zero, 0.6f);
            ModelFactory.Part(g, Shape.Cube, c, Vector3.zero, new Vector3(0.62f, 0.18f, 0.62f), false);
            if (type == BonusType.Soin)
            {
                ModelFactory.Part(g, Shape.Cube, Color.white, new Vector3(0f, 0.45f, 0f), new Vector3(0.12f, 0.35f, 0.12f));
                ModelFactory.Part(g, Shape.Cube, Color.white, new Vector3(0f, 0.45f, 0f), new Vector3(0.35f, 0.12f, 0.12f));
            }
            return b;
        }

        public void Sync()
        {
            Root.localPosition = World(Pos, 0.6f + Mathf.Sin(T * 4f) * 0.15f);
            Root.localRotation = Quaternion.Euler(0f, T * 145f, 0f);
        }
    }

    // ================================================================= Projectiles
    public class Bullet
    {
        public Vector2 Pos, Vel;
        public float Radius;
        public bool Dead;
        public Transform Model;
    }

    /// <summary>Projectiles du joueur et des ennemis, avec un recyclage simple des modèles.</summary>
    public class BulletSystem
    {
        public readonly List<Bullet> Player = new List<Bullet>();
        public readonly List<Bullet> Enemy = new List<Bullet>();
        readonly Stack<Bullet> poolPlayer = new Stack<Bullet>();
        readonly Stack<Bullet> poolEnemy = new Stack<Bullet>();
        readonly Transform root;

        public BulletSystem(Transform parent)
        {
            root = ModelFactory.Group("Bullets", parent);
        }

        public void FirePlayer(Vector2 pos, Vector2 vel)
        {
            Bullet b;
            if (poolPlayer.Count > 0) b = poolPlayer.Pop();
            else
            {
                b = new Bullet { Radius = 0.12f };
                b.Model = ModelFactory.Part(root, Shape.Capsule, Palette.PlayerBullet, Vector3.zero, new Vector3(0.22f, 0.38f, 0.22f), false).transform;
            }
            b.Pos = pos; b.Vel = vel; b.Dead = false;
            b.Model.gameObject.SetActive(true);
            b.Model.localPosition = Entity.World(pos, 1f);
            // la capsule est verticale : on la couche dans le sens du tir
            b.Model.localRotation = Quaternion.LookRotation(new Vector3(vel.x, 0f, vel.y)) * Quaternion.Euler(90f, 0f, 0f);
            Player.Add(b);
        }

        public void FireEnemy(Vector2 pos, Vector2 vel, float radius = 0.16f)
        {
            Bullet b;
            if (poolEnemy.Count > 0) b = poolEnemy.Pop();
            else
            {
                b = new Bullet();
                b.Model = ModelFactory.Part(root, Shape.IcoSmooth, Palette.Acid, Vector3.zero, 1f, false).transform;
            }
            b.Pos = pos; b.Vel = vel; b.Radius = radius; b.Dead = false;
            b.Model.gameObject.SetActive(true);
            b.Model.localScale = Vector3.one * radius * 2.4f;
            b.Model.localPosition = Entity.World(pos, 0.6f);
            Enemy.Add(b);
        }

        public void Tick(float dt, Rect bounds)
        {
            Move(Player, poolPlayer, dt, bounds, 1f);
            Move(Enemy, poolEnemy, dt, bounds, 0.6f);
        }

        static void Move(List<Bullet> list, Stack<Bullet> pool, float dt, Rect bounds, float height)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var b = list[i];
                b.Pos += b.Vel * dt;
                if (b.Dead || !bounds.Contains(b.Pos))
                {
                    b.Model.gameObject.SetActive(false);
                    pool.Push(b);
                    list.RemoveAt(i);
                    continue;
                }
                b.Model.localPosition = Entity.World(b.Pos, height);
            }
        }

        public void ClearAll()
        {
            foreach (var b in Player) b.Dead = true;
            foreach (var b in Enemy) b.Dead = true;
        }

        public void ClearEnemy()
        {
            foreach (var b in Enemy) b.Dead = true;
        }
    }

    // ================================================================= Particules (petits cubes qui rebondissent)
    public class Confetti
    {
        class Piece { public MeshRenderer Renderer; public Vector3 Pos, Vel; public float Life, Max, Size, Spin; }

        readonly List<Piece> alive = new List<Piece>();
        readonly Stack<Piece> pool = new Stack<Piece>();
        readonly Transform root;

        public Confetti(Transform parent)
        {
            root = ModelFactory.Group("Confetti", parent);
        }

        public void Burst(Vector2 pos, Color color, int count, float speed = 4f, float life = 0.6f, float height = 0.6f)
        {
            var material = ModelFactory.Lit(color);
            for (int i = 0; i < count; i++)
            {
                var p = pool.Count > 0 ? pool.Pop() : new Piece
                {
                    Renderer = ModelFactory.Part(root, Shape.Cube, color, Vector3.zero, 1f)
                };
                float a = Random.Range(0f, Mathf.PI * 2f), s = Random.Range(0.3f, 1f) * speed;
                p.Pos = Entity.World(pos, height);
                p.Vel = new Vector3(Mathf.Cos(a) * s, Random.Range(2f, 6f), Mathf.Sin(a) * s);
                p.Life = p.Max = life;
                p.Size = Random.Range(0.1f, 0.22f);
                p.Spin = Random.Range(-460f, 460f);
                p.Renderer.sharedMaterial = material;
                p.Renderer.gameObject.SetActive(true);
                alive.Add(p);
            }
        }

        public void Tick(float dt)
        {
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                var p = alive[i];
                p.Life -= dt;
                if (p.Life <= 0f)
                {
                    p.Renderer.gameObject.SetActive(false);
                    pool.Push(p);
                    alive.RemoveAt(i);
                    continue;
                }
                p.Vel.y -= 18f * dt;
                p.Pos += p.Vel * dt;
                if (p.Pos.y < p.Size * 0.5f)
                {
                    p.Pos.y = p.Size * 0.5f;
                    p.Vel = new Vector3(p.Vel.x * 0.7f, -p.Vel.y * 0.35f, p.Vel.z * 0.7f);
                }
                var t = p.Renderer.transform;
                t.localPosition = p.Pos;
                t.localScale = Vector3.one * p.Size * Mathf.Min(1f, p.Life / p.Max * 2f);
                t.Rotate(p.Spin * dt, 0f, p.Spin * dt);
            }
        }
    }
}
