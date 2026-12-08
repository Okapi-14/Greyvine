using System.Collections.Generic;
using UnityEngine;

namespace Greyvine
{
    /// <summary>
    /// Cœur du jeu : états (titre / intro / en jeu / mort / niveau fini / victoire), vagues d'ennemis,
    /// boss, collisions, bonus, caméra. Il suffit de le mettre sur un GameObject vide dans une scène.
    ///
    /// Repère : la logique se fait sur le sol en 2D, 9 unités de large (X de -4.5 à 4.5) et 17 de profondeur
    /// (Y de -8.5 à 8.5, affiché en Z). Les ennemis arrivent du fond, le joueur se tient devant la caméra
    /// et tire automatiquement vers l'avant. Caméra fixe en hauteur derrière le joueur, façon hyper-casual.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Tooltip("Matériau de base des modèles (URP Lit). Créé automatiquement par le menu Greyvine.")]
        public Material litMaterial;

        [Tooltip("Repartir du niveau 1 au lancement (pratique pour tester).")]
        public bool alwaysStartAtLevel1;

        enum State { Title, Intro, Playing, Dead, LevelClear, Victory }

        const string SaveLevel = "tlr_level";
        const string SaveBest = "tlr_best";
        const float HalfWidth = 4.5f;
        const float HalfDepth = 8.5f;
        static readonly Vector3 CameraPos = new Vector3(0f, 12.5f, -14f);
        static readonly Vector3 CameraLook = new Vector3(0f, 0f, 0f);
        const float PlayerBulletSpeed = 15f;
        const float ScrollSpeed = 1.6f;

        readonly DragInput drag = new DragInput();
        readonly List<Enemy> enemies = new List<Enemy>();
        readonly List<Mine> mines = new List<Mine>();
        readonly List<BonusPickup> bonuses = new List<BonusPickup>();

        State state;
        int charIndex, levelIndex, waveIndex, spawned, killed, score, best, unlocked, levelStartScore;
        bool paused, ignoreDrag;
        float stateTimer, shake, scroll, bossWarning, lastAspect;
        bool hasGround;
        Vector2 lastGround;
        readonly List<Transform> titleModels = new List<Transform>();
        Camera cam;
        Hud hud;
        Background background;
        BulletSystem bullets;
        Confetti particles;
        Transform levelRoot, worldRoot;
        Player player;
        Boss boss;

        LevelDef Level => GameData.Levels[levelIndex];
        float Top => HalfDepth;
        float Bottom => -HalfDepth;

        // ------------------------------------------------------------ Initialisation
        void Awake()
        {
            Application.targetFrameRate = 60;
            ModelFactory.BaseMaterial = litMaterial;

            cam = Camera.main;
            if (!cam)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
            }
            cam.orthographic = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Sky;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            SetupLighting();

            worldRoot = new GameObject("World").transform;
            background = new Background(worldRoot);
            particles = new Confetti(worldRoot);
            bullets = new BulletSystem(worldRoot);
            hud = Hud.Create();
            FitCamera();
        }

        void Start()
        {
            best = PlayerPrefs.GetInt(SaveBest, 0);
            unlocked = alwaysStartAtLevel1 ? 0 : PlayerPrefs.GetInt(SaveLevel, 0);
            ShowTitle();
        }

        /// <summary>Ambiance post-apocalyptique : soleil rasant, lumière ambiante désaturée, brume épaisse.</summary>
        void SetupLighting()
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) Destroy(l.gameObject);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            // soleil bas et chaud qui perce la brume, ombres longues des immeubles sur l'avenue
            sun.color = Palette.Hex(0xffd6a0);
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.7f;
            sun.transform.rotation = Quaternion.Euler(62f, 100f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.Hex(0xd3dacd);
            RenderSettings.ambientEquatorColor = Palette.Hex(0x8b938a);
            RenderSettings.ambientGroundColor = Palette.Hex(0x3a4032);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Palette.Sky;
            RenderSettings.fogStartDistance = 13f;
            RenderSettings.fogEndDistance = 40f;
        }

        void ShowTitle()
        {
            ClearLevel();
            HideTitleModels();
            player = null;
            state = State.Title;
            stateTimer = 0f;
            hud.HideOverlay();
            hud.SetPlayingUi(false);
            paused = false;
            hud.HidePause();
            string footer = "";
            if (unlocked > 0) footer += "Reprise au niveau " + (unlocked + 1) + "\n";
            if (best > 0) footer += "Record : " + best + "\n";
            footer += "Glisse pour bouger · tir automatique";
            hud.ShowTitle(true, footer);

            // les deux survivants posés sur la route, au-dessus des cartes de choix
            for (int i = 0; i < GameData.Characters.Length; i++)
            {
                var m = Player.BuildSurvivor(GameData.Characters[i], worldRoot);
                m.localPosition = new Vector3(i == 0 ? -1.9f : 1.9f, 0f, Bottom + 3.5f);
                m.localScale = Vector3.one * 2.2f;
                titleModels.Add(m);
            }
        }

        void HideTitleModels()
        {
            foreach (var m in titleModels) if (m) Destroy(m.gameObject);
            titleModels.Clear();
        }

        void ClearLevel()
        {
            StopAllCoroutines();
            if (levelRoot) Destroy(levelRoot.gameObject);
            levelRoot = new GameObject("Level").transform;
            levelRoot.SetParent(worldRoot, false);
            enemies.Clear();
            mines.Clear();
            bonuses.Clear();
            boss = null;
            bullets.ClearAll();
        }

        void StartLevel(int index)
        {
            levelIndex = Mathf.Clamp(index, 0, GameData.Levels.Length - 1);
            var def = GameData.Characters[charIndex];
            // On garde ses PV d'un niveau à l'autre, avec au moins la moitié du maximum.
            int health = player != null ? Mathf.Max(player.Health, Mathf.CeilToInt(def.Health / 2f)) : def.Health;

            ClearLevel();
            HideTitleModels();
            player = Player.Create(def, new Vector2(0f, Bottom + 2.5f), health, levelRoot);
            waveIndex = spawned = killed = 0;
            levelStartScore = score;
            paused = false;
            hud.HidePause();
            bossWarning = 0f;

            state = State.Intro;
            stateTimer = 0f;
            hud.ShowTitle(false);
            hud.SetPlayingUi(true);
            hud.SetBoss(false, 1f);
            hud.SetDanger(false);
            RefreshHud();
            hud.ShowOverlay("Niveau " + (levelIndex + 1),
                Level.Name + "\n\nGlisse le doigt pour bouger,\nle tir est automatique.\nSurvis aux vagues, abats le boss.",
                "Touche pour commencer");
        }

        // ------------------------------------------------------------ Boucle de jeu
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            drag.Update();
            stateTimer += dt;

            if (paused)
            {
                TickPauseMenu();
                return;
            }

            float speed = state == State.Playing ? ScrollSpeed : ScrollSpeed * 0.4f;
            scroll += speed * dt;
            background.Tick(scroll, dt, speed);
            for (int i = 0; i < titleModels.Count; i++)
                titleModels[i].localRotation = Quaternion.Euler(0f, 180f + Mathf.Sin(stateTimer * 1.5f + i * 2f) * 28f, 0f);
            particles.Tick(dt);

            bool tapped = drag.JustPressed || TouchInput.ConfirmKeyDown();

            switch (state)
            {
                case State.Title:
                    if (drag.JustPressed)
                    {
                        charIndex = drag.Position.x < Screen.width * 0.5f ? 0 : 1;
                        StartLevel(unlocked);
                    }
                    else if (TouchInput.ConfirmKeyDown())
                    {
                        charIndex = 0;
                        StartLevel(unlocked);
                    }
                    break;

                case State.Intro:
                    player.Sync(Time.time);
                    if (stateTimer > 0.3f && tapped)
                    {
                        state = State.Playing;
                        hud.HideOverlay();
                    }
                    break;

                case State.Playing:
                    if (TouchInput.BackKeyDown() || (drag.JustPressed && hud.PauseButtonHit(drag.Position)))
                    {
                        Pause();
                        return;
                    }
                    TickPlaying(dt);
                    break;

                case State.Dead:
                    if (stateTimer > 0.8f && tapped)
                    {
                        player = null;
                        StartLevel(levelIndex);
                    }
                    break;

                case State.LevelClear:
                    if (stateTimer > 0.8f && tapped) StartLevel(levelIndex + 1);
                    break;

                case State.Victory:
                    if (stateTimer > 1f && tapped) ShowTitle();
                    break;
            }

            bullets.Tick(state == State.Playing ? dt : 0f, new Rect(-HalfWidth - 2f, Bottom - 2f, HalfWidth * 2f + 4f, HalfDepth * 2f + 5f));
        }

        void TickPlaying(float dt)
        {
            MovePlayer(dt);
            AutoFire(dt);
            TickWaves(dt);

            foreach (var e in enemies) TickEnemy(e, dt);
            if (boss != null) TickBoss(dt);
            if (state != State.Playing) return;

            HitEnemiesWithBullets();
            enemies.RemoveAll(e =>
            {
                if (e.Dead) return true;
                if (e.Pos.y < Bottom - 1f)   // sorti par le bas : il reviendra plus tard
                {
                    spawned--;
                    e.Destroy();
                    return true;
                }
                return false;
            });

            foreach (var b in bullets.Enemy)
            {
                if (!b.Dead && Vector2.Distance(b.Pos, player.Pos) < Player.Radius + b.Radius)
                {
                    b.Dead = true;
                    Hurt();
                }
            }

            TickMines(dt);
            TickBonuses(dt);

            foreach (var e in enemies) e.Sync(dt, player.Pos);
            if (boss != null) boss.Sync(dt);
            if (player != null && !player.Dead) player.Sync(Time.time);
            RefreshHud();
        }

        void MovePlayer(float dt)
        {
            var p = player;
            float speedMul = p.Def.Speed * (p.SpeedTimer > 0f ? 1.4f : 1f);
            Vector2 move = Vector2.zero;

            // Glisser : le personnage suit le déplacement relatif du doigt, mesuré sur le sol
            // (rayon caméra -> sol), pour que le geste corresponde à ce qu'on voit en perspective.
            if (!drag.Active) ignoreDrag = false;
            if (drag.Active && !ignoreDrag && GroundPoint(drag.Position, out Vector2 ground))
            {
                if (hasGround && !drag.JustPressed) move = (ground - lastGround) * speedMul * 1.15f;
                lastGround = ground;
                hasGround = true;
            }
            else hasGround = false;

            Vector2 keys = TouchInput.GetKeyboard();
            if (keys != Vector2.zero) move = keys * 6f * speedMul * dt;

            p.Pos.x = Mathf.Clamp(p.Pos.x + move.x, -HalfWidth + 0.5f, HalfWidth - 0.5f);
            p.Pos.y = Mathf.Clamp(p.Pos.y + move.y, Bottom + 0.6f, Top - 3f);
            float targetTilt = Mathf.Clamp(move.x * 3f, -0.5f, 0.5f);
            p.Tilt = Mathf.Lerp(p.Tilt, targetTilt, 0.5f) * 0.9f;

            p.Invulnerable -= dt;
            p.SpeedTimer -= dt;
            p.MultiShotTimer -= dt;
            p.ShieldTimer -= dt;
        }

        void AutoFire(float dt)
        {
            player.FireTimer -= dt;
            if (player.FireTimer > 0f) return;
            player.FireTimer = player.Def.FireDelay;
            if (player.MultiShotTimer > 0f)
            {
                for (int i = -1; i <= 1; i++)
                {
                    float a = i * 0.22f;
                    var dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                    bullets.FirePlayer(player.Pos + new Vector2(0.17f + dir.x * 0.3f, 0.6f), dir * PlayerBulletSpeed);
                }
            }
            else bullets.FirePlayer(player.Pos + new Vector2(0.17f, 0.6f), Vector2.up * PlayerBulletSpeed);
            player.Recoil = 1f;
        }

        // ------------------------------------------------------------ Vagues
        void TickWaves(float dt)
        {
            if (waveIndex < Level.Waves.Length)
            {
                var wave = Level.Waves[waveIndex];
                if (enemies.Count < wave.MaxActive && spawned < wave.Count && Random.value < dt * 2.2f)
                {
                    SpawnEnemy(wave.Types[Random.Range(0, wave.Types.Length)]);
                    spawned++;
                }
                if (killed >= wave.Count && enemies.Count == 0)
                {
                    waveIndex++;
                    spawned = killed = 0;
                    if (waveIndex < Level.Waves.Length) hud.Toast("Vague " + (waveIndex + 1) + " / " + Level.Waves.Length);
                    else
                    {
                        bossWarning = 2.2f;
                        hud.SetDanger(true);
                        Vibrate();
                    }
                }
            }
            else if (boss == null)
            {
                bossWarning -= dt;
                if (bossWarning <= 0f)
                {
                    hud.SetDanger(false);
                    boss = Boss.Create(Level.BossHealth, new Vector2(0f, Top + 2f), levelRoot);
                    hud.Toast(Boss.Name + " approche !");
                }
            }
        }

        void SpawnEnemy(EnemyType type)
        {
            float target = type == EnemyType.Rodeur ? 0f : Top - Random.Range(2.8f, type == EnemyType.Brute ? 5f : 7f);
            var pos = new Vector2(Random.Range(-HalfWidth + 0.8f, HalfWidth - 0.8f), Top + 0.8f);
            enemies.Add(Enemy.Create(type, pos, target, levelRoot));
        }

        void TickEnemy(Enemy e, float dt)
        {
            if (e.Dead) return;
            e.T += dt;
            float sp = 1f + levelIndex * 0.15f;

            if (e.Type == EnemyType.Rodeur)
            {
                // fonce vers le joueur en zigzag
                e.Pos.y -= dt * 3.2f * sp;
                e.Pos.x += Mathf.Clamp(player.Pos.x - e.Pos.x, -1f, 1f) * dt * 2.2f * sp + Mathf.Sin(e.T * 6f + e.Phase) * dt * 1.2f;
            }
            else
            {
                bool brute = e.Type == EnemyType.Brute;
                if (e.Pos.y > e.TargetY) e.Pos.y -= dt * (brute ? 1.2f : 2.4f);
                e.Pos.x += Mathf.Sin(e.T * (brute ? 0.7f : 1.3f) + e.Phase) * dt * (brute ? 1f : 2f);
                e.Pos.x = Mathf.Clamp(e.Pos.x, -HalfWidth + 0.6f, HalfWidth - 0.6f);

                e.ShootTimer -= dt;
                if (e.ShootTimer <= 0f && e.Pos.y < Top - 0.5f)
                {
                    e.Squash = 1f;
                    if (!brute)
                    {
                        e.ShootTimer = Random.Range(1.4f, 2f) / sp;
                        AimShot(e.Pos + Vector2.down * 0.4f, 4.5f * sp, 0f);
                    }
                    else
                    {
                        e.ShootTimer = Random.Range(2f, 2.6f) / sp;
                        for (int i = -1; i <= 1; i++) AimShot(e.Pos + Vector2.down * 0.6f, 3.6f * sp, i * 0.35f);
                    }
                }
                // la brute finit par charger
                if (brute && e.T > 9f) e.Pos.y -= dt * 1.5f;
            }

            if (Vector2.Distance(e.Pos, player.Pos) < e.Radius + Player.Radius)
            {
                Hurt();
                if (e.Type == EnemyType.Rodeur)
                {
                    particles.Burst(e.Pos, e.Def.Body, 12);
                    e.Destroy();
                    killed++;
                }
            }
        }

        void AimShot(Vector2 from, float speed, float angleOffset)
        {
            Vector2 d = player.Pos - from;
            float a = Mathf.Atan2(d.y, d.x) + angleOffset;
            bullets.FireEnemy(from, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed);
        }

        void HitEnemiesWithBullets()
        {
            foreach (var b in bullets.Player)
            {
                if (b.Dead) continue;
                foreach (var e in enemies)
                {
                    if (e.Dead || Vector2.Distance(b.Pos, e.Pos) > e.Radius + b.Radius) continue;
                    b.Dead = true;
                    DamageEnemy(e);
                    break;
                }
                if (!b.Dead && boss != null && Mathf.Abs(b.Pos.x - boss.Pos.x) < Boss.HalfSize.x && Mathf.Abs(b.Pos.y - boss.Pos.y) < Boss.HalfSize.y)
                {
                    b.Dead = true;
                    boss.Health--;
                    boss.Flash();
                    particles.Burst(b.Pos, Palette.Hex(0xffb36b), 1, 3f, 0.3f, 1.2f);
                    if (boss.Health <= 0)
                    {
                        KillBoss();
                        return;
                    }
                }
            }
        }

        void DamageEnemy(Enemy e)
        {
            e.Health--;
            e.Flash();
            e.Squash = 0.6f;
            if (e.Health > 0) return;

            killed++;
            score += e.Def.Score;
            particles.Burst(e.Pos, e.Def.Body, 16, 5f, 0.7f);
            particles.Burst(e.Pos, Color.white, 4, 3f, 0.4f);
            shake = Mathf.Max(shake, 0.15f);
            if (Random.value < GameData.BonusDropChance)
                bonuses.Add(BonusPickup.Create((BonusType)Random.Range(0, 4), e.Pos, levelRoot));
            e.Destroy();
        }

        // ------------------------------------------------------------ Boss
        void TickBoss(float dt)
        {
            var b = boss;
            b.T += dt;
            if (b.Pos.y > Top - 3.3f) b.Pos.y -= dt * 1.5f;
            b.Pos.x = Mathf.Sin(b.T * (b.Enraged ? 0.9f : 0.6f)) * 2.6f;
            bool inPlace = b.Pos.y < Top - 2f;

            b.ShootTimer -= dt;
            if (b.ShootTimer <= 0f && inPlace)
            {
                b.Pattern = (b.Pattern + 1) % 3;
                if (b.Pattern == 0)
                {
                    // éventail vers le bas
                    for (int i = -3; i <= 3; i++)
                        bullets.FireEnemy(b.Pos + Vector2.down, new Vector2(Mathf.Sin(i * 0.25f), -Mathf.Cos(i * 0.25f)) * 4f, 0.16f);
                }
                else if (b.Pattern == 1)
                {
                    b.BurstLeft = 3;   // rafale visée
                    b.BurstTimer = 0f;
                }
                else
                {
                    // anneau qui tourne
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i / 12f * Mathf.PI * 2f + b.T;
                        bullets.FireEnemy(b.Pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 3.2f);
                    }
                }
                b.ShootTimer = b.Enraged ? 1.1f : 1.6f;
                b.Squash = 1f;
            }

            if (b.BurstLeft > 0)
            {
                b.BurstTimer -= dt;
                if (b.BurstTimer <= 0f)
                {
                    AimShot(b.Pos + Vector2.down, 6f, 0f);
                    b.BurstLeft--;
                    b.BurstTimer = 0.15f;
                }
            }

            // Pose de mines toutes les 5 secondes, comme le boss de l'original.
            b.MineTimer -= dt;
            if (b.MineTimer <= 0f && inPlace)
            {
                b.MineTimer = b.Enraged ? 3.5f : 5f;
                int n = b.Enraged ? 4 : 3;
                for (int i = 0; i < n; i++)
                {
                    var target = new Vector2(Random.Range(-HalfWidth + 0.8f, HalfWidth - 0.8f), Random.Range(Bottom + 1.2f, Top - 6f));
                    mines.Add(Mine.Create(b.Pos, target, levelRoot));
                }
            }

            if (Mathf.Abs(player.Pos.x - b.Pos.x) < 1.4f && Mathf.Abs(player.Pos.y - b.Pos.y) < 1f) Hurt();
            hud.SetBoss(true, (float)b.Health / b.MaxHealth);
        }

        void KillBoss()
        {
            particles.Burst(boss.Pos, Palette.Boss, 50, 8f, 1.1f, 1.2f);
            particles.Burst(boss.Pos, Palette.BossSac, 30, 6f, 1f, 1.5f);
            particles.Burst(boss.Pos, Palette.BossEye, 16, 5f, 0.9f, 1.5f);
            boss.Destroy();
            boss = null;
            score += 500;
            shake = 1f;
            hud.Flash(new Color(1f, 0.9f, 0.7f, 0.6f));
            hud.SetBoss(false, 0f);
            Vibrate();
            bullets.ClearEnemy();
            foreach (var m in mines) m.Destroy();
            mines.Clear();
            SaveBestScore();

            stateTimer = 0f;
            if (levelIndex + 1 >= GameData.Levels.Length)
            {
                state = State.Victory;
                unlocked = 0;
                hud.ShowOverlay("Rédemption", Boss.Name + " est tombée.\nLe dernier refuge est sauvé.\n\nScore : " + score + "\nRecord : " + best,
                    "Touche pour revenir au menu");
            }
            else
            {
                state = State.LevelClear;
                unlocked = Mathf.Max(unlocked, levelIndex + 1);
                hud.ShowOverlay("Zone sécurisée", Level.Name + " est libérée.\n\nScore : " + score, "Touche pour continuer");
            }
            PlayerPrefs.SetInt(SaveLevel, unlocked);
            PlayerPrefs.Save();
        }

        // ------------------------------------------------------------ Mines et bonus
        void TickMines(float dt)
        {
            for (int i = mines.Count - 1; i >= 0; i--)
            {
                var m = mines[i];
                m.T += dt;
                bool remove = false;
                if (m.Armed && Vector2.Distance(m.Pos, player.Pos) < Mine.TriggerRadius)
                {
                    particles.Burst(m.Pos, Palette.Hex(0xff7a3d), 18, 5f, 0.7f);
                    particles.Burst(m.Pos, Palette.Mine, 8, 4f, 0.6f);
                    Hurt();
                    remove = true;
                }
                else if (m.T > Mine.Lifetime)
                {
                    particles.Burst(m.Pos, Palette.MineSpike, 6, 2f, 0.4f);
                    remove = true;
                }
                if (remove)
                {
                    m.Destroy();
                    mines.RemoveAt(i);
                }
                else m.Sync();
            }
        }

        void TickBonuses(float dt)
        {
            for (int i = bonuses.Count - 1; i >= 0; i--)
            {
                var b = bonuses[i];
                b.T += dt;
                b.Pos.y -= dt * 1.4f;
                if (player != null && Vector2.Distance(b.Pos, player.Pos) < 0.7f)
                {
                    TakeBonus(b.Type);
                    b.Destroy();
                    bonuses.RemoveAt(i);
                }
                else if (b.Pos.y < Bottom - 1f)
                {
                    b.Destroy();
                    bonuses.RemoveAt(i);
                }
                else b.Sync();
            }
        }

        void TakeBonus(BonusType type)
        {
            switch (type)
            {
                case BonusType.Soin: player.Health = Mathf.Min(player.MaxHealth, player.Health + 2); break;
                case BonusType.Vitesse: player.SpeedTimer = GameData.SpeedDuration; break;
                case BonusType.MultiTir: player.MultiShotTimer = GameData.MultiShotDuration; break;
                case BonusType.Bouclier: player.ShieldTimer = GameData.ShieldDuration; break;
            }
            hud.Toast(GameData.BonusLabel(type) + " !");
            particles.Burst(player.Pos, GameData.BonusColor(type), 12, 3f, 0.5f);
        }

        // ------------------------------------------------------------ Dégâts
        void Hurt()
        {
            if (player == null || state != State.Playing || player.Invulnerable > 0f) return;

            if (player.ShieldTimer > 0f)
            {
                player.ShieldTimer = 0f;
                player.Invulnerable = 0.6f;
                particles.Burst(player.Pos, Palette.Shield, 16, 4f);
                hud.Toast("Bouclier brisé");
                return;
            }

            player.Health--;
            player.Invulnerable = 1.2f;
            shake = 0.5f;
            hud.Flash(new Color(1f, 0.15f, 0.15f, 0.45f));
            particles.Burst(player.Pos, Palette.Hex(0xff6b6b), 14, 4f);
            Vibrate();

            if (player.Health <= 0)
            {
                state = State.Dead;
                stateTimer = 0f;
                shake = 1f;
                particles.Burst(player.Pos, player.Def.Body, 30, 6f, 1f);
                player.Destroy();
                SaveBestScore();
                hud.SetBoss(false, 0f);
                hud.ShowOverlay("Tu es tombé…", "Score : " + score + "\nRecord : " + best, "Touche pour réessayer");
            }
        }

        void SaveBestScore()
        {
            if (score <= best) return;
            best = score;
            PlayerPrefs.SetInt(SaveBest, best);
            PlayerPrefs.Save();
        }

        void RefreshHud()
        {
            if (player == null) return;
            hud.SetHealth(Mathf.Max(0, player.Health), player.MaxHealth);
            string wave = waveIndex < Level.Waves.Length ? "Vague " + (waveIndex + 1) + "/" + Level.Waves.Length : "BOSS";
            hud.SetLevelInfo("Niv. " + (levelIndex + 1) + " · " + wave);
            hud.SetScore(score);
            hud.SetBonuses(player.SpeedTimer / GameData.SpeedDuration, player.MultiShotTimer / GameData.MultiShotDuration,
                           player.ShieldTimer / GameData.ShieldDuration);
        }

        static void Vibrate()
        {
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }

        // ------------------------------------------------------------ Caméra
        /// <summary>
        /// Caméra fixe en hauteur derrière le joueur. Le champ de vision s'adapte au téléphone
        /// pour que la route fasse toujours la même largeur à l'écran au niveau du joueur.
        /// </summary>
        void FitCamera()
        {
            float dist = Vector3.Distance(CameraPos, new Vector3(0f, 0f, Bottom + 3f));
            const float visibleHalfWidth = 4.9f;
            float fov = 2f * Mathf.Atan(visibleHalfWidth / dist / Mathf.Max(0.1f, cam.aspect)) * Mathf.Rad2Deg;
            cam.fieldOfView = Mathf.Clamp(fov, 40f, 75f);
            lastAspect = cam.aspect;
        }

        bool GroundPoint(Vector2 screen, out Vector2 ground)
        {
            var ray = cam.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.up, Vector3.zero);
            if (plane.Raycast(ray, out float d))
            {
                Vector3 p = ray.GetPoint(d);
                ground = new Vector2(p.x, p.z);
                return true;
            }
            ground = default;
            return false;
        }

        // ------------------------------------------------------------ Pause
        void Pause()
        {
            if (state != State.Playing || paused) return;
            paused = true;
            shake = 0f;
            hud.ShowPause("Niveau " + (levelIndex + 1) + " · " + Level.Name + " · Score : " + score);
        }

        void Resume()
        {
            paused = false;
            hud.HidePause();
            ignoreDrag = drag.Active;   // le doigt qui a touché « Reprendre » ne doit pas déplacer le survivant
        }

        void TickPauseMenu()
        {
            if (TouchInput.BackKeyDown())
            {
                Resume();
                return;
            }
            if (!drag.JustPressed) return;
            switch (hud.PauseMenuHit(drag.Position))
            {
                case 0:
                    Resume();
                    break;
                case 1:
                    Resume();
                    score = levelStartScore;
                    player = null;
                    StartLevel(levelIndex);
                    break;
                case 2:
                    Resume();
                    ShowTitle();
                    break;
            }
        }

        // Pause automatique quand le jeu passe en arrière-plan (appel, notification, retour à l'accueil).
        void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) Pause();
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) Pause();
        }

        void LateUpdate()
        {
            if (!Mathf.Approximately(cam.aspect, lastAspect)) FitCamera();

            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 2.5f);
            Vector3 offset = shake > 0f ? (Vector3)(Random.insideUnitCircle * shake * 0.35f) : Vector3.zero;
            cam.transform.position = CameraPos + offset;
            cam.transform.LookAt(CameraLook + offset * 0.5f);
        }
    }
}
