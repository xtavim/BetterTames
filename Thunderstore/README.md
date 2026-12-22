# BetterTames

A taming overhaul. Tames recover instead of dying, come with you through portals and into dungeons, teleport back to you when they get lost, gain stars from kills and eat from your chests. Adds follow/stay all keys, taming, breeding and growth timers, and settings for taming time, growth time and breeding. Works with tameable creatures, including most modded ones, and syncs with ServerSync.

## Features

### 🛡️ Protection

- A tame that would die lies down and recovers instead **[Configurable]**
- It gets up at full health after 60 seconds **[Configurable]**
- While recovering it takes no damage, enemies ignore it, and it doesn't eat or breed
- A butcher knife still kills it, and finishes off a recovering tame in one hit
- Creatures that only last a short time, like summoned roots, aren't protected and disappear as usual
- **Left Alt + E** turns protection on or off for the tame you are looking at **[Configurable]**
- With the mod on the server, protected tames can't be killed by players without the mod, or while no one with the mod is around
- Every tame has an owner: whoever tamed it, or the first player it follows. Only the owner, the host and server admins can switch its protection
- The name above its health bar is blue when protected, yellow while recovering

### 🏠 Harmless

- Tames can't damage what players built: buildings, boats, carts and crops **[Configurable]**
- Boats no longer take damage from running into a tame, or hurt it

### ❤️ Healing

- Tames heal from empty to full in 1 hour **[Configurable]**

### 🌀 Teleport

- A following tame teleports to you when it falls 30m behind **[Configurable]**. It lands on the path you just walked, not in your way
- While you are on a boat, tames land in the water beside or behind it, not on the deck. In the burning sea around the Ashlands they still land on deck
- When you die, every tame that was following you teleports to where you respawn
- **Left Alt + H** teleports every follower to you **[Configurable]**
- Following tames come with you into dungeons and back out. Big tames, like lox, wait outside **[Configurable]**
- Tames near you come through portals with you, also with the TargetPortal mod **[Configurable]**

### 🐺 Commands

- **Left Alt + F**: tames within 30m follow you **[Configurable]**
- **Left Alt + G**: tames following you stay **[Configurable]**
- **Left Alt + Y**: tames following you attack the creature you are looking at, up to 50m away. Look at nothing and press it again to call them back **[Configurable]**
- Any tame can be told to follow or stay, not only the ones the game allows **[Configurable]**

### 🥩 Taming

- Every creature takes 30 minutes to tame, modded ones included **[Configurable]**

### 🐣 Breeding

- A tame gets pregnant after 3 love points **[Configurable]**
- Breeding stops when 6 of the same kind are within 10m **[Configurable]**
- Offspring grow up in 30 minutes **[Configurable]**
- A newborn or an egg has a 25% chance to be one star above its parent, up to 2 stars **[Configurable]**
- A recovering tame doesn't breed, and doesn't count as a partner
- Tames that are following someone don't breed until told to stay **[Configurable]**. They don't eat either, unless they are hurt, since a hungry tame doesn't heal

### ⭐ Stars

- A tame that kills an enemy has a 10% chance to gain a star, up to 2 stars **[Configurable]**
- +5% for each star the enemy has over the tame **[Configurable]**
- A tame that gains a star is healed to full **[Configurable]**
- Raise **Max Stars** as high as you like. From 3 stars up, each star has its own color, on wild creatures too, except hens **[Configurable]**
- The stars next to a health bar show as one star and a number
- Above 2 stars, tames get more health, but don't drop more loot, deal more damage or grow bigger **[Configurable]**

### 🍖 Feeding

- Hungry tames eat from player-built chests within 10m when there is no food on the ground **[Configurable]**
- Creatures you are taming do the same **[Configurable]**
- Only eat from chests that hold nothing but food they eat **[Configurable]**
- Dungeon and world chests are never touched, nor a chest another player has open

### ⏱️ Timers

- Time left to tame, shown as paused while the creature is hungry or frightened **[Configurable]**
- Time left in a pregnancy, or the tame's love points **[Configurable]**
- Time left before offspring grow up **[Configurable]**
- Time left for a recovering tame

### ⚔️ Tames fight their own kind

- A tamed wolf fights wild wolves that are attacking. The game normally keeps them on the same side **[Configurable]**
- Calm wild ones, and ones you are taming, are left alone

## Installation

Install with your mod manager, or drop `BetterTames.dll` into `BepInEx/plugins`.

## Configuration

Everything below can be changed in-game with Configuration Manager, or in `BepInEx/config/xtav1m.BetterTames.cfg`.

### General

| Setting | Default | What it does |
| --- | --- | --- |
| Lock Configuration | On | Only server admins can change the settings |
| Tames Fight Their Own Kind | On | Tames fight wild creatures of their own kind that are attacking |
| Tames Damage Buildings | Off | Tames can damage buildings, boats, carts and crops made by players |

### Timers

| Setting | Default | What it does |
| --- | --- | --- |
| Show Taming Timer | On | Time left to tame |
| Show Breeding Timer | On | Time left in a pregnancy, or love points |
| Show Growth Timer | On | Time left to grow up |

### Taming

| Setting | Default | What it does |
| --- | --- | --- |
| Taming Time | 30 | Minutes of feeding to tame a creature |

### Breeding

| Setting | Default | What it does |
| --- | --- | --- |
| Love Points Needed | 3 | Love points before a tame gets pregnant |
| Growth Time | 30 | Minutes for offspring to grow up |
| Crowd Limit | 6 | Breeding stops when this many of the same kind are nearby |
| Crowd Range | 10 | Meters the crowd limit counts |
| Offspring Star Chance | 25 | Percent chance a newborn or an egg gets an extra star |
| Breed While Following | **Off** | On lets tames breed while they follow someone |

### Commands

| Setting | Default | What it does |
| --- | --- | --- |
| Command Any Tame | On | Any tame can follow or stay |
| Follow All Key | Left Alt + F | Tames near you follow you |
| Stay All Key | Left Alt + G | Tames following you stay |
| Attack Key | Left Alt + Y | Tames following you attack what you are looking at |
| Follow/Stay All Range | 30 | Meters those keys reach your tames |

### Teleport

| Setting | Default | What it does |
| --- | --- | --- |
| Teleport Lost Tames | On | Followers teleport to you when they fall behind or you respawn |
| Teleport Distance | 30 | Meters a follower can fall behind |
| Teleport Tames Key | Left Alt + H | Teleport every follower to you |
| Big Tames Enter Dungeons | **Off** | On lets big tames into dungeons too, where they can get stuck |
| Tames Follow Through Portals | On | Followers near a portal come through it with you |

### Leveling

| Setting | Default | What it does |
| --- | --- | --- |
| Max Stars | 2 | Most stars a tame can gain or be born with, and the most the `spawn` command gives. No upper limit |
| Star Colors | 10 colors | Color for each number of stars, see below |
| Cap Star Loot | On | Off doubles the loot with every star above 2 too |
| Cap Star Damage | On | Off makes tames deal more damage with every star above 2 too |
| Cap Star Size | On | Off makes creatures bigger with every star above 2 too |
| Gain Stars From Kills | On | Tames can gain a star from kills |
| Star Chance | 10 | Percent chance per kill |
| Bonus Chance Per Star | 5 | Percent added per star the enemy has over the tame |
| Heal On New Star | On | Heal to full on a new star |

**Star Colors** is a list of `stars:color`. The default is:

```
1:vanilla
2:vanilla
3:#F0B038
4:#FF4740
5:#9850FF
6:#3F7BFF
7:#4CD94C
8:#3FE0E0
9:#FF6EC0
10:#FFFFFF
11:#FF7A1F
12:#2A2A2A
```

- Colors are hex codes. `vanilla` keeps the game's own look
- Change any of them, or add more, like `13:#00FF00`. Stars that aren't listed use the one before them
- Configuration Manager shows one per line. In the config file they are separated by spaces: `1:vanilla 2:vanilla 3:#F0B038`

### Health

| Setting | Default | What it does |
| --- | --- | --- |
| Full Heal Time | 3600 | Seconds to heal from empty to full |
| Protect All Tames | On | Tames recover instead of dying |
| Recovery Time | 60 | Seconds a tame recovers before getting up |
| Protection Key | Left Alt + E | Turn protection on or off for one tame |
| Show Recovering Tames | On | Show a recovering tame's name and health bar when you look at it |

### Feeding

| Setting | Default | What it does |
| --- | --- | --- |
| Wild Creatures Eat From Chests | On | Creatures you are taming eat from chests |
| Tames Eat From Chests | On | Tames eat from chests |
| Chest Range | 10 | Meters a creature reaches for a chest |
| Only Food Chests | Off | Only eat from chests that hold nothing but food it eats |

## Compatibility

- Requires **BepInExPack Valheim 5.4.2360** or newer.
- In multiplayer, every player should install it. Each creature is run by one nearby player's game, and only gets these features if that player has the mod.
- When someone with the mod is near a tame, their game takes it over from players without the mod and it gets all the mod's features, unless someone without the mod is riding it. The same goes for an enemy their tame is fighting, so the kill can count for a star.
- **Install it on the server too.** With the mod on the server, or on the player hosting, a protected tame can't die in the game of a player without the mod. To them it is a normal tame with a full health bar that never goes down and can't be butchered. Without it on the server, a tame can die for good when only players without the mod are near it.
- If the server has the mod, its settings count for everyone. If it doesn't, each tame follows its owner's **Protect All Tames** and **Recovery Time**.
- Works on tames from before the mod was installed.
- Works with most mods that add or change creatures, as long as they follow Valheim's normal mechanics. Mods that replace how creatures behave, such as their AI, taming, breeding or damage, can break some features for those creatures.
- Install it on the server to sync settings with ServerSync. The server's values win while **Lock Configuration** is on.
- Safe to remove at any time. Tames keep their stars, and everything else goes back to vanilla the next time the world loads.

## Changelog

See [CHANGELOG.md](changelog) for version history.

## Credits

- **ServerSync** - server-authoritative configuration syncing, merged into the plugin DLL.

## License

This mod is provided as-is for the Valheim community.
