# Changelog

## 1.0.0

- Left Alt + Y sends the tames that follow you after the creature you are looking at. Press it while looking at nothing to call them back
- Added Max Stars, to let tames gain or be born with more than 2 stars. There is no upper limit
- Eggs can get an extra star when they are laid, like other newborns
- The spawn command follows Max Stars, instead of always stopping at 8 stars
- Creatures with more than 2 stars, tame or wild, have a color for each star, except hens. Comes with 10 colors, which you can change or add to with Star Colors
- Dead creatures keep the size and color of their stars
- The stars next to a health bar are now one star and a number, for every creature
- Loot, damage and size stop going up at 2 stars. Can be turned off with Cap Star Loot, Cap Star Damage and Cap Star Size
- Fixed creatures that only last a short time, like summoned roots, lying down again every time they got up. They are no longer protected and disappear when their time is up

## 0.10.0

- Protected tames can't be killed by players without the mod, or while you are away, when the server or host has the mod
- Every tame has an owner: whoever tamed it, or the first player it follows. Only the owner, the host and admins can switch its protection
- Tames can't damage buildings, boats, carts and crops made by players, and boats no longer take damage from running into them. Can be turned off with Tames Damage Buildings
- Tames that follow you don't breed until told to stay. Can be turned off with Breed While Following. They don't eat either, unless they are hurt
- Tames that teleport to you land on the path you just walked instead of in front of you
- While you are on a boat, tames teleport into the water around it instead of onto the deck
- Fixed tames that follow nobody teleporting to a player who died
- Fixed the first teleport doing nothing for a tame near another player
- Fixed the butcher knife not killing a recovering tame, or a protected one near another player
- Fixed stars from kills not counting in multiplayer, and new stars not showing for other players or getting lost
- Fixed tames not eating from chests another player had used
- Fixed followers you left far away not always coming to you when you respawn
- Fixed Left Alt + H doing nothing when Teleport Lost Tames is off
- Fixed tames not coming through portals with you when the TargetPortal mod is installed
- Fixed some tames from other mods, like LetMeTameYou's deer, never getting up after recovering. Ones already stuck get up too

## 0.9.0

- Tames near a portal come through it with you
- Tames follow you into dungeons and back out, with a setting to leave big ones like lox outside

## 0.8.0

- Tames lie down to recover instead of dying, and enemies leave them alone while they're down. A butcher knife still kills
- Switch protection per tame with Left Alt + E. Nameplates turn blue when protected and yellow while recovering
- Following tames teleport to you when they fall behind or when you respawn, or on demand with Left Alt + H
- Follow All and Stay All keys, and follow/stay on any tame
- Tames can gain a star from kills, and newborns can be born a star higher
- Tames and creatures being tamed eat from nearby player-built chests
- Taming, breeding, growth and recovery timers in the hover text
- Tames fight wild creatures of their own kind
- Taming time, growth time, love points, heal speed and crowd limit can be set for every tame
- Server settings sync with ServerSync
