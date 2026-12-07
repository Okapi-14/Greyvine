using UnityEngine;

namespace LastRedemption
{
    /// <summary>Couleurs du jeu, à un seul endroit pour les changer facilement. Style hyper-casual : vif et saturé.</summary>
    public static class Palette
    {
        public static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        public static readonly Color Sky = Hex(0xffc9a3);
        public static readonly Color Grass = Hex(0x86d45e);
        public static readonly Color Road = Hex(0x55606b);
        public static readonly Color Curb = Hex(0xd8d2c4);
        public static readonly Color RoadLine = Hex(0xffe066);
        public static readonly Color Trunk = Hex(0x8a5a36);
        public static readonly Color[] Leaves = { Hex(0x4fbf4a), Hex(0x3aa86b), Hex(0x6ccf3c) };
        public static readonly Color[] CarColors = { Hex(0x4aa3df), Hex(0xe8505b), Hex(0xf2c14e), Hex(0xeeeeee) };
        public static readonly Color Tire = Hex(0x222222);
        public static readonly Color Glass = Hex(0x2b3a4a);
        public static readonly Color Rubble = Hex(0xb9b2a6);
        public static readonly Color RubbleDark = Hex(0x9d968a);
        public static readonly Color PlayerBullet = Hex(0xfff27a);
        public static readonly Color Acid = Hex(0x9cff3a);
        public static readonly Color Mine = Hex(0x4b2a44);
        public static readonly Color MineSpike = Hex(0x6d3d62);
        public static readonly Color MineLight = Hex(0xff3030);
        public static readonly Color MineLightOff = Hex(0x551010);
        public static readonly Color Heart = Hex(0xff5a5f);
        public static readonly Color Shield = Hex(0x9ad8ff);
        public static readonly Color Gun = Hex(0x333840);
        public static readonly Color Backpack = Hex(0x7a5a3a);
        public static readonly Color Pants = Hex(0x3d4a5c);
        public static readonly Color Boss = Hex(0xd9488c);
        public static readonly Color BossSac = Hex(0xff9ac0);
        public static readonly Color BossEye = Hex(0xffe14d);
        public static readonly Color Mouth = Hex(0x3a1424);
        public static readonly Color Title = Hex(0xff5a5f);
        public static readonly Color Score = Hex(0xffd23f);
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
                Body = Palette.Hex(0x20b4a0), Skin = Palette.Hex(0xf2c6a0), Hair = Palette.Hex(0x5a3422) },
            new CharacterDef { Name = "Jonas", Description = "Robuste · 6 PV", Health = 6, Speed = 1.0f, FireDelay = 0.19f,
                Body = Palette.Hex(0xf08a24), Skin = Palette.Hex(0xc98f6c), Hair = Palette.Hex(0x2a2a2a) },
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

        static readonly EnemyDef Rodeur = new EnemyDef { Health = 1, Score = 10, Radius = 0.40f,
            Body = Palette.Hex(0xff4f6d), Eye = Palette.Hex(0xeaff5c) };
        static readonly EnemyDef Cracheur = new EnemyDef { Health = 3, Score = 25, Radius = 0.50f,
            Body = Palette.Hex(0x7bd136), Eye = Palette.Hex(0xfff25c) };
        static readonly EnemyDef Brute = new EnemyDef { Health = 8, Score = 60, Radius = 0.66f,
            Body = Palette.Hex(0x8c5cd6), Eye = Palette.Hex(0xff8a3d) };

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
                case BonusType.Vitesse: return Palette.Hex(0x36d6ff);
                case BonusType.Soin: return Palette.Heart;
                case BonusType.MultiTir: return Palette.Hex(0xffd23f);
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
