# The Last Redemption · remake mobile

**Shoot'em up 3D hyper-casual pour mobile (format portrait), développé avec Unity 6 (C#).**
Tu choisis un survivant, tu traverses une ville envahie par la végétation et tu repousses des vagues de créatures, avant d'affronter La Matriarche, un boss qui pose des mines.

> Prototype. Des versions jouables dans le navigateur sont dans `WebPreview/3D` (à servir avec un petit serveur local, par ex. `python -m http.server`) et `WebPreview/2D` (première version en 2D).

---

## Gameplay

- **Glisser pour bouger** : le survivant suit le mouvement du doigt, où qu'il soit posé sur l'écran (le doigt ne cache jamais le personnage).
- **Tir automatique** vers le haut.
- **Deux survivants** : Mara (rapide, 4 PV) et Jonas (robuste, 6 PV).
- **Trois types d'ennemis** :
  - les rôdeurs foncent sur toi en zigzag ;
  - les cracheurs restent à distance et tirent de l'acide ;
  - les brutes encaissent, tirent en éventail, puis finissent par charger.
- **Un boss par niveau** : trois motifs de tir (éventail, rafale visée, anneau tournant), des mines qui s'arment après 0,8 s, et une phase enragée sous 40 % de vie.
- **Bonus** (30 % de chance à chaque ennemi abattu) : vitesse, soin, multi-tir 10 s, bouclier 5 s.
- **3 niveaux**, progression et record sauvegardés.

## Points techniques

| Sujet | Implémentation |
|---|---|
| Équilibrage | Toutes les données (personnages, ennemis, vagues, bonus) dans `Data.cs` |
| Vagues | Nombre d'ennemis à abattre et nombre maximum à l'écran par vague, comme dans l'original |
| Entrées | Glisser projeté sur le sol (rayon caméra → sol) pour suivre le doigt en perspective ; nouvel Input System et ancien Input Manager (tactile, souris, clavier) |
| Rendu 3D | Modèles low-poly générés en code (primitives + icosaèdres et cônes à facettes), matériaux partagés par couleur, ombres du soleil, brouillard |
| Caméra | Fixe, en hauteur derrière le joueur ; le champ de vision s'adapte au téléphone pour garder la même largeur de route |
| Logique | Gameplay calculé en 2D sur le sol, affiché en 3D : simple à équilibrer et à tester |
| Performances | Projectiles et particules (petits cubes qui rebondissent) recyclés en pool |
| Interface | uGUI construite en code, prise en compte de la *safe area* (encoche) |
| Feedback | Squash & stretch, flash à l'impact, confettis, recul de l'arme, tremblement de caméra, vibration |
| Outils | Menu éditeur pour générer la scène et produire le build Windows en un clic |

Aucun asset externe : tous les modèles sont générés en code, ce qui permet de prototyper vite et de les remplacer facilement par de vrais modèles.

## Origine du projet

C'est le remake mobile de mon projet C++/SFML de 1re année ([The_Last_Redemption](https://github.com/Okapi-14/The_Last_Redemption)), un shoot'em up horizontal. J'ai gardé les mécaniques d'origine (choix entre deux personnages, trois vagues de types d'ennemis, boss qui pose des mines toutes les 5 secondes, bonus vitesse / soin / multi-tir / bouclier avec 30 % de chance d'apparition) et je les ai adaptées au format vertical, au tactile et à la 3D hyper-casual. L'univers, les personnages et les ennemis sont nouveaux et entièrement originaux.

## Ouvrir le projet

1. Ouvre le dossier avec **Unity 6000.6.12f1** (URP).
2. Menu **The Last Redemption → 1. Créer la scène de jeu**.
3. Mets la vue Game en résolution portrait (par ex. 1080x1920) et clique sur **Play**. Touche la moitié gauche ou droite de l'écran pour choisir ton survivant, puis glisse pour bouger (ZQSD ou flèches au clavier).
4. Pour un build Windows : **The Last Redemption → 3. Créer le .exe Windows**. Pour Android : *Build Profiles → Android*.

## Structure

```
Assets/
├── Scripts/
│   ├── GameManager.cs    états, vagues, boss, collisions, bonus, caméra
│   ├── Data.cs           palette, personnages, ennemis, niveaux (équilibrage)
│   ├── Entities.cs       modèles 3D et état du joueur, ennemis, boss, mines, bonus, projectiles, confettis
│   ├── ModelFactory.cs   maillages low-poly générés et matériaux partagés
│   ├── Background.cs     décor 3D qui défile
│   ├── Hud.cs            interface et écran titre
│   ├── TouchInput.cs     glisser tactile et clavier
│   └── SpriteFactory.cs  sprites de l'interface (cercle, cœur)
└── Editor/
    └── LastRedemptionSetup.cs   menu de création de scène / build
```

---

Antoine Cossardeaux, étudiant en programmation de jeux vidéo (Gaming Campus)
