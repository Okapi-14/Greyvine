using UnityEngine;

namespace LastRedemption
{
    /// <summary>Couleurs du jeu, à un seul endroit pour les changer facilement.</summary>
    public static class Palette
    {
        public static readonly Color Void = new Color(0.04f, 0.06f, 0.055f);
        public static readonly Color Grass = new Color(0.18f, 0.29f, 0.17f);
        public static readonly Color GrassDark = new Color(0.24f, 0.39f, 0.20f);
        public static readonly Color Vine = new Color(0.31f, 0.48f, 0.23f);
        public static readonly Color Road = new Color(0.17f, 0.20f, 0.19f);
        public static readonly Color RoadEdge = new Color(0.14f, 0.16f, 0.16f);
        public static readonly Color RoadLine = new Color(0.79f, 0.71f, 0.35f);
        public static readonly Color Rubble = new Color(0.29f, 0.29f, 0.27f);
        public static readonly Color Shadow = new Color(0f, 0f, 0f, 0.3f);
        public static readonly Color PlayerBullet = new Color(1f, 0.89f, 0.48f);
        public static readonly Color Acid = new Color(0.61f, 1f, 0.34f);
        public static readonly Color AcidGlow = new Color(0.61f, 1f, 0.34f, 0.25f);
        public static readonly Color Mine = new Color(0.23f, 0.12f, 0.18f);
        public static readonly Color MineLight = new Color(1f, 0.25f, 0.25f);
        public static readonly Color Heart = new Color(1f, 0.30f, 0.37f);
        public static readonly Color Shield = new Color(0.50f, 0.84f, 1f);
        public static readonly Color Gun = new Color(0.16f, 0.16f, 0.16f);
        public static readonly Color Backpack = new Color(0.35f, 0.29f, 0.20f);
        public static readonly Color Boss = new Color(0.48f, 0.23f, 0.37f);
        public static readonly Color BossSac = new Color(0.72f, 0.38f, 0.48f);
        public static readonly Color Mouth = new Color(0.17f, 0.06f, 0.11f);
        public static readonly Color Title = new Color(0.91f, 0.34f, 0.31f);
        public static readonly Color Score = new Color(1f, 0.89f, 0.48f);
        public static readonly Color[] CarColors =
        {
            new Color(0.36f, 0.27f, 0.21f), new Color(0.29f, 0.33f, 0.38f), new Color(0.42f, 0.23f, 0.20f)
        };
    }

    // ------------------------------------------------------------ Personnages
    public class CharacterDef
    {
        public string Name, Description;
        public int Health;
        public float Speed, FireDelay;
        public Color Body, Skin, Hair;
    }

    // ------------------------------------------------------------ Ennemis
    public enum EnemyType { Rodeur, Cracheur, Brute }

    public class EnemyDef
    {
        public int Health, Score;
        public float Radius;
        public Color Body, Eye;
    }

    // ------------------------------------------------------------ Niveaux
    public class WaveDef
    {
        public EnemyType[] Types;
        public int Count;      // ennemis à abattre pour finir la vague
        public int MaxActive;  // ennemis à l'écran en même temps
    }

    public class LevelDef
    {
        public string Name;
        public int BossHealth;
        public WaveDef[] Waves;
    }

    public enum BonusType { Vitesse, Soin, MultiTir, Bouclier }

    /// <summary>
    /// Toutes les données d'équilibrage. Reprend la structure de l'original SFML :
    /// des vagues de trois types d'ennemis, puis un boss qui pose des mines.
    /// </summary>
    public static class GameData
    {
        public static readonly CharacterDef[] Characters =
        {
            new CharacterDef { Name = "Mara", Description = "Rapide · 4 PV", Health = 4, Speed = 1.3f, FireDelay = 0.16f,
                Body = new Color(0.25f, 0.72f, 0.65f), Skin = new Color(0.91f, 0.76f, 0.63f), Hair = new Color(0.23f, 0.16f, 0.13f) },
            new CharacterDef { Name = "Jonas", Description = "Robuste · 6 PV", Health = 6, Speed = 1.0f, FireDelay = 0.19f,
                Body = new Color(0.85f, 0.53f, 0.23f), Skin = new Color(0.79f, 0.58f, 0.45f), Hair = new Color(0.11f, 0.11f, 0.11f) },
        };

        public static EnemyDef Enemy(EnemyType type)
        {
            switch (type)
            {
                case EnemyType.Rodeur: return Rodeur;
                case EnemyType.Cracheur: return Cracheur;
                default: return Brute;
            }
        }

        static readonly EnemyDef Rodeur = new EnemyDef { Health = 1, Score = 10, Radius = 0.36f,
            Body = new Color(0.77f, 0.30f, 0.42f), Eye = new Color(0.85f, 1f, 0.36f) };
        static readonly EnemyDef Cracheur = new EnemyDef { Health = 3, Score = 25, Radius = 0.46f,
            Body = new Color(0.43f, 0.61f, 0.23f), Eye = new Color(1f, 0.94f, 0.36f) };
        static readonly EnemyDef Brute = new EnemyDef { Health = 8, Score = 60, Radius = 0.62f,
            Body = new Color(0.35f, 0.24f, 0.43f), Eye = new Color(1f, 0.54f, 0.24f) };

        public static readonly LevelDef[] Levels =
        {
            new LevelDef { Name = "Les faubourgs", BossHealth = 90, Waves = new[]
            {
                new WaveDef { Types = new[] { EnemyType.Rodeur }, Count = 8, MaxActive = 3 },
                new WaveDef { Types = new[] { EnemyType.Cracheur }, Count = 5, MaxActive = 2 },
                new WaveDef { Types = new[] { EnemyType.Brute }, Count = 2, MaxActive = 1 },
            }},
            new LevelDef { Name = "Le centre-ville", BossHealth = 130, Waves = new[]
            {
                new WaveDef { Types = new[] { EnemyType.Rodeur }, Count = 12, MaxActive = 4 },
                new WaveDef { Types = new[] { EnemyType.Rodeur, EnemyType.Cracheur }, Count = 9, MaxActive = 3 },
                new WaveDef { Types = new[] { EnemyType.Brute, EnemyType.Cracheur }, Count = 5, MaxActive = 2 },
            }},
            new LevelDef { Name = "L'hôpital abandonné", BossHealth = 170, Waves = new[]
            {
                new WaveDef { Types = new[] { EnemyType.Rodeur, EnemyType.Cracheur }, Count = 14, MaxActive = 4 },
                new WaveDef { Types = new[] { EnemyType.Cracheur, EnemyType.Brute }, Count = 8, MaxActive = 3 },
                new WaveDef { Types = new[] { EnemyType.Rodeur, EnemyType.Brute }, Count = 10, MaxActive = 4 },
            }},
        };

        public const float BonusDropChance = 0.3f;   // comme dans l'original
        public const float SpeedDuration = 6f;
        public const float MultiShotDuration = 10f;  // comme dans l'original
        public const float ShieldDuration = 5f;      // comme dans l'original

        public static Color BonusColor(BonusType t)
        {
            switch (t)
            {
                case BonusType.Vitesse: return new Color(0.36f, 0.88f, 1f);
                case BonusType.Soin: return Palette.Heart;
                case BonusType.MultiTir: return new Color(1f, 0.82f, 0.30f);
                default: return Palette.Shield;
            }
        }

        public static string BonusLabel(BonusType t)
        {
            switch (t)
            {
                case BonusType.Vitesse: return "Vitesse";
                case BonusType.Soin: return "Soin";
                case BonusType.MultiTir: return "Multi-tir";
                default: return "Bouclier";
            }
        }
    }
}
