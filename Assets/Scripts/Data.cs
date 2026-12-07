using UnityEngine;

namespace Greyvine
{
    /// <summary>
    /// Couleurs du jeu, à un seul endroit pour les changer facilement.
    /// Direction artistique : ville morte reprise par la végétation, palette désaturée, brume et cendres.
    /// </summary>
    public static class Palette
    {
        public static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        public static readonly Color Sky = Hex(0x8b938a);          // brume gris-vert
        public static readonly Color Grass = Hex(0x4d5440);
        public static readonly Color Road = Hex(0x4a4d4a);
        public static readonly Color Sidewalk = Hex(0x66635c);
        public static readonly Color Curb = Hex(0x7a776f);
        public static readonly Color RoadLine = Hex(0x9a8e62);     // marquage effacé
        public static readonly Color Crack = Hex(0x232524);
        public static readonly Color Moss = Hex(0x3e5530);
        public static readonly Color[] Vines = { Hex(0x3f5a2e), Hex(0x4c6b34), Hex(0x35502c) };
        public static readonly Color Trunk = Hex(0x4a3a2a);
        public static readonly Color[] CarColors = { Hex(0x7a4a32), Hex(0x5b6468), Hex(0x6b5a3a), Hex(0x4a4f45) };
        public static readonly Color Rust = Hex(0x8a4a2a);
        public static readonly Color Tire = Hex(0x1e1e1e);
        public static readonly Color Glass = Hex(0x1c1f1e);
        public static readonly Color Concrete = Hex(0x6e6b64);
        public static readonly Color Roof = Hex(0x4a4945);
        public static readonly Color Rubble = Hex(0x7a776f);
        public static readonly Color RubbleDark = Hex(0x5a5852);
        public static readonly Color Metal = Hex(0x4a4d4c);
        public static readonly Color Wood = Hex(0x6a5236);
        public static readonly Color Sandbag = Hex(0x8a7a5a);
        public static readonly Color Barrel = Hex(0x6b3a22);
        public static readonly Color Fire = Hex(0xff8a2a);
        public static readonly Color FireCore = Hex(0xffd27a);
        public static readonly Color Ash = Hex(0xd8d4c8);
        public static readonly Color Halo = Hex(0xe8b54a);
        public static readonly Color PlayerBullet = Hex(0xfff27a);
        public static readonly Color Acid = Hex(0x9cff3a);
        public static readonly Color Mine = Hex(0x4b2a44);
        public static readonly Color MineSpike = Hex(0x6d3d62);
        public static readonly Color MineLight = Hex(0xff3030);
        public static readonly Color MineLightOff = Hex(0x551010);
        public static readonly Color Heart = Hex(0xd9534f);
        public static readonly Color Shield = Hex(0x9ad8ff);
        public static readonly Color Gun = Hex(0x333840);
        public static readonly Color Backpack = Hex(0x5a4630);
        public static readonly Color Pants = Hex(0x3d4a5c);
        public static readonly Color Boss = Hex(0x7e4a5c);
        public static readonly Color BossSac = Hex(0xb07a86);
        public static readonly Color BossEye = Hex(0xffe14d);
        public static readonly Color Mouth = Hex(0x3a1424);
        public static readonly Color Ink = Hex(0xece6d8);           // blanc os de l'interface
        public static readonly Color Title = Hex(0xc8553d);         // rouille
        public static readonly Color Score = Hex(0xe8b54a);         // ambre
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
                Body = Palette.Hex(0x3f7f72), Skin = Palette.Hex(0xf2c6a0), Hair = Palette.Hex(0x5a3422) },
            new CharacterDef { Name = "Jonas", Description = "Robuste · 6 PV", Health = 6, Speed = 1.0f, FireDelay = 0.19f,
                Body = Palette.Hex(0xa8622c), Skin = Palette.Hex(0xc98f6c), Hair = Palette.Hex(0x2a2a2a) },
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
            Body = Palette.Hex(0x8e3c44), Eye = Palette.Hex(0xf2ff7a) };
        static readonly EnemyDef Cracheur = new EnemyDef { Health = 3, Score = 25, Radius = 0.50f,
            Body = Palette.Hex(0x75833a), Eye = Palette.Hex(0xffe45c) };
        static readonly EnemyDef Brute = new EnemyDef { Health = 8, Score = 60, Radius = 0.66f,
            Body = Palette.Hex(0x524660), Eye = Palette.Hex(0xff8a3d) };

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
                case BonusType.Vitesse: return Palette.Hex(0x5fc0dc);
                case BonusType.Soin: return Palette.Heart;
                case BonusType.MultiTir: return Palette.Hex(0xe0b040);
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
