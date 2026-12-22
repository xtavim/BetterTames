using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace BetterTames.Scripts.Protection
{
    public static class Protection
    {
        private static readonly int RecoverUntilKey = "BetterTames_RecoverUntil".GetStableHashCode();

        // 0 = follow the tame's owner's Protect All Tames setting, 1 = protected, -1 = not protected.
        private static readonly int ProtectionKey = "BetterTames_Protection".GetStableHashCode();

        private static readonly AccessTools.FieldRef<Character, ZNetView> NView =
            AccessTools.FieldRefAccess<Character, ZNetView>("m_nview");

        private static readonly AccessTools.FieldRef<Character, HitData> LastHit =
            AccessTools.FieldRefAccess<Character, HitData>("m_lastHit");

        private static readonly AccessTools.FieldRef<Player, Character> HoveringCreature =
            AccessTools.FieldRefAccess<Player, Character>("m_hoveringCreature");

        private static readonly Func<Character, float> GetHealth =
            AccessTools.MethodDelegate<Func<Character, float>>(AccessTools.Method(typeof(Character), "GetHealth"));

        private static readonly Func<Character, float> GetMaxHealth =
            AccessTools.MethodDelegate<Func<Character, float>>(AccessTools.Method(typeof(Character), "GetMaxHealth"));

        private static readonly Action<Character, float> SetHealth =
            AccessTools.MethodDelegate<Action<Character, float>>(AccessTools.Method(typeof(Character), "SetHealth"));

        private static readonly Func<Humanoid, ItemDrop.ItemData> GetCurrentWeapon =
            AccessTools.MethodDelegate<Func<Humanoid, ItemDrop.ItemData>>(AccessTools.Method(typeof(Humanoid), "GetCurrentWeapon"));

        private static readonly Action<MonsterAI> Sleep =
            AccessTools.MethodDelegate<Action<MonsterAI>>(AccessTools.Method(typeof(MonsterAI), "Sleep"));

        private static readonly Action<MonsterAI> Wakeup =
            AccessTools.MethodDelegate<Action<MonsterAI>>(AccessTools.Method(typeof(MonsterAI), "Wakeup"));

        private static readonly Action<BaseAI> StopMoving =
            AccessTools.MethodDelegate<Action<BaseAI>>(AccessTools.Method(typeof(BaseAI), "StopMoving"));

        private static readonly Action<MonsterAI, bool> SetAlerted =
            AccessTools.MethodDelegate<Action<MonsterAI, bool>>(AccessTools.Method(typeof(MonsterAI), "SetAlerted"));

        private static readonly Action<BaseAI, ZDOID> SetTargetInfo =
            AccessTools.MethodDelegate<Action<BaseAI, ZDOID>>(AccessTools.Method(typeof(BaseAI), "SetTargetInfo"));

        private static readonly Func<MonsterAI, bool> IsSleeping =
            AccessTools.MethodDelegate<Func<MonsterAI, bool>>(AccessTools.Method(typeof(MonsterAI), "IsSleeping"));

        private static readonly Action<ZNetView> ClaimOwnership =
            AccessTools.MethodDelegate<Action<ZNetView>>(AccessTools.Method(typeof(ZNetView), "ClaimOwnership"));

        private static readonly Func<Player, bool> TakeInput =
            AccessTools.MethodDelegate<Func<Player, bool>>(AccessTools.Method(typeof(Player), "TakeInput"));

        private const float TameUpdateInterval = 2f;
        private static float lastTameUpdate;

        private static long Now => ZNet.instance.GetTime().Ticks;

        private static readonly AccessTools.FieldRef<Character, Vector3> MoveDir =
            AccessTools.FieldRefAccess<Character, Vector3>("m_moveDir");

        private static readonly AccessTools.FieldRef<Character, Vector3> CurrentVel =
            AccessTools.FieldRefAccess<Character, Vector3>("m_currentVel");

        private static readonly AccessTools.FieldRef<Character, Rigidbody> Body =
            AccessTools.FieldRefAccess<Character, Rigidbody>("m_body");

        private static readonly AccessTools.FieldRef<Character, ZSyncAnimation> ZAnim =
            AccessTools.FieldRefAccess<Character, ZSyncAnimation>("m_zanim");

        private static readonly Action<ZSyncAnimation, int, float> SetAnimFloat =
            AccessTools.MethodDelegate<Action<ZSyncAnimation, int, float>>(
                AccessTools.Method(typeof(ZSyncAnimation), "SetFloat", new[] { typeof(int), typeof(float) }));

        private static readonly int ForwardSpeed = ZSyncAnimation.GetHash("forward_speed");
        private static readonly int SidewaySpeed = ZSyncAnimation.GetHash("sideway_speed");
        private static readonly int TurnSpeed = ZSyncAnimation.GetHash("turn_speed");

        private static readonly AccessTools.FieldRef<Player, int> InteractMask =
            AccessTools.FieldRefAccess<Player, int>("m_interactMask");

        // Downed tames currently loaded, so the extra hover raycast only runs while one is around.
        private static readonly HashSet<Character> Downed = new();
        private static readonly Predicate<Character> IsGone = c => c == null;
        private static readonly RaycastHit[] HoverHits = new RaycastHit[32];

        private static float lastDebugLog;

        private static void DebugLog(Character character, MonsterAI monsterAI, string when)
        {
            if (!Plugin.debugMode.Value) return;

            var animator = character.GetComponentInChildren<Animator>();
            var hasSleep = false;
            if (animator != null)
            {
                foreach (var parameter in animator.parameters)
                {
                    if (parameter.name == "sleeping") hasSleep = true;
                }
            }

            Plugin.Logger.LogInfo(
                $"[Protection] {when} {character.m_name}: sleepParam={hasSleep} sleeping={IsSleeping(monsterAI)} " +
                $"moveDir={MoveDir(character)} currentVel={CurrentVel(character)} " +
                $"forward_speed={(animator != null ? animator.GetFloat("forward_speed") : -1f):0.00} " +
                $"animSleeping={(animator != null && hasSleep && animator.GetBool("sleeping"))}");
        }

        // For Tames Fight Their Own Kind: a wild creature only counts as an enemy of its tamed kin while it is
        // alerted (actually in a fight) and not partway through being tamed, so taming several of the same
        // kind at once doesn't turn the first one tamed against the rest.
        public static bool WildWillFight(Character wild)
        {
            var ai = wild.GetBaseAI();
            if (ai == null || !ai.IsAlerted()) return false;

            if (!wild.TryGetComponent(out Tameable tameable)) return true;
            var nview = NView(wild);
            if (nview == null || !nview.IsValid()) return true;
            return nview.GetZDO().GetFloat(ZDOVars.s_tameTimeLeft, tameable.m_tamingTime) >= tameable.m_tamingTime;
        }

        public static bool IsDowned(Character? character)
        {
            if (character == null || !character.IsTamed()) return false;
            var nview = NView(character);
            return nview != null && nview.IsValid() && nview.GetZDO().GetLong(RecoverUntilKey, 0L) != 0L;
        }

        // Called in place of death. Returns true when the tame was put down to recover instead.
        public static bool TryDown(Character character)
        {
            if (!character.IsTamed() || GetHealth(character) > 0f) return false;
            if (!CanProtect(character) || !character.TryGetComponent(out MonsterAI monsterAI)) return false;

            var nview = NView(character);
            if (nview == null || !nview.IsValid() || !nview.IsOwner()) return false;

            var zdo = nview.GetZDO();
            if (!IsProtected(zdo) || IsButcherKnifeHit(LastHit(character))) return false;

            zdo.Set(RecoverUntilKey, Now + TimeSpan.FromSeconds(Ownership.Ownership.RecoverySeconds(zdo)).Ticks);
            SetHealth(character, 1f);
            Calm(monsterAI, character);
            Sleep(monsterAI);
            Downed.Add(character);
            DebugLog(character, monsterAI, "downed");
            return true;
        }

        // A recovering tame takes no damage, except from a butcher knife, which finishes it off. One hit is enough
        // whatever its size: healing would undo the damage before a second one lands.
        public static bool BlocksDamage(Character character, HitData hit)
        {
            if (!IsDowned(character)) return false;
            if (!IsButcherKnifeHit(hit)) return true;

            var nview = NView(character);
            if (!nview.IsOwner()) return true;

            nview.GetZDO().Set(RecoverUntilKey, 0L);
            SetHealth(character, 1f);
            Downed.Remove(character);
            return false;
        }

        // Runs in place of vanilla's sleep update while recovering, which would otherwise wake the tame
        // as soon as a player comes near or makes noise. Healing is worked out from world time, so a tame
        // left in an unloaded area or through a logout still gets up on schedule.
        public static bool UpdateRecovery(MonsterAI monsterAI)
        {
            if (!monsterAI.TryGetComponent(out Character character)) return false;

            var nview = NView(character);
            if (nview == null || !nview.IsValid()) return false;

            var zdo = nview.GetZDO();
            var until = zdo.GetLong(RecoverUntilKey, 0L);
            if (until == 0L) return false;
            Downed.Add(character);
            if (!nview.IsOwner()) return true;

            Calm(monsterAI, character);
            if (!IsSleeping(monsterAI)) Sleep(monsterAI);

            if (Time.time - lastDebugLog > 2f)
            {
                lastDebugLog = Time.time;
                DebugLog(character, monsterAI, "recovering");
            }

            var now = Now;
            var max = GetMaxHealth(character);
            if (now >= until)
            {
                zdo.Set(RecoverUntilKey, 0L);
                SetHealth(character, max);
                Wakeup(monsterAI);
                Downed.Remove(character);
                return true;
            }

            var total = TimeSpan.FromSeconds(Ownership.Ownership.RecoverySeconds(zdo)).Ticks;
            var healed = max * (1f - (float)(until - now) / total);
            if (healed > GetHealth(character)) SetHealth(character, healed);
            return true;
        }

        // Character.UpdateMotion skips walking entirely while the AI is asleep, and walking is the only place
        // that slows the velocity down and writes the run speed into the animator. Vanilla sleepers are spawned
        // standing still so it never matters; a tame put to sleep mid-run would stay frozen running, so its
        // velocity and animation speeds are zeroed here. The saved "has a target" flag behind the nameplate's
        // warning icon is likewise only ever updated by targeting, which doesn't run while asleep.
        private static void Calm(MonsterAI monsterAI, Character character)
        {
            StopMoving(monsterAI);
            SetAlerted(monsterAI, false);
            SetTargetInfo(monsterAI, ZDOID.None);

            CurrentVel(character) = Vector3.zero;
            var body = Body(character);
            if (body != null) body.linearVelocity = new Vector3(0f, body.linearVelocity.y, 0f);

            var zanim = ZAnim(character);
            if (zanim == null) return;
            SetAnimFloat(zanim, ForwardSpeed, 0f);
            SetAnimFloat(zanim, SidewaySpeed, 0f);
            SetAnimFloat(zanim, TurnSpeed, 0f);
        }

        public static string? HoverLine(Character character, ZDO zdo)
        {
            if (!character.IsTamed() || !character.TryGetComponent(out MonsterAI _)) return null;

            var until = zdo.GetLong(RecoverUntilKey, 0L);
            if (until == 0L) return null;
            return "Recovering " + Mathf.Max(0, Mathf.CeilToInt((until - Now) / (float)TimeSpan.TicksPerSecond)) + "s";
        }

        private const string ProtectedColor = "#4FA3FF";
        private const string RecoveringColor = "#FFD24A";

        // HudData is a nested game type, so it's reached through reflection rather than named in a signature.
        private static readonly FieldInfo HudsField = AccessTools.Field(typeof(EnemyHud), "m_huds");
        private static readonly FieldInfo HudNameField = AccessTools.Field(AccessTools.Inner(typeof(EnemyHud), "HudData"), "m_name");

        // Added after vanilla's own [E] Pet / [Shift + E] Rename prompts, in the same style.
        public static string AddPrompt(Character character, string hoverText)
        {
            if (hoverText.Length == 0 || !character.IsTamed() || !CanProtect(character)) return hoverText;

            var nview = NView(character);
            if (nview == null || !nview.IsValid()) return hoverText;

            var zdo = nview.GetZDO();
            var state = IsProtected(zdo) ? "On" : "Off";
            if (Player.m_localPlayer != null && !Ownership.Ownership.CanManage(zdo, Player.m_localPlayer))
                return hoverText + $"\nProtection: {state} (owner: {Ownership.Ownership.OwnerName(zdo)})";

            return hoverText + $"\n[<color=yellow><b>{KeyText(Plugin.toggleProtectionKey.Value)}</b></color>] Protection: {state}";
        }

        // The nameplate above the health bar: blue when protected, yellow while recovering. Vanilla rewrites
        // the name from GetHoverName every frame, but only while the plate is showing, so a hidden plate is
        // skipped or the color tags would pile up.
        public static void TintNameplates(EnemyHud enemyHud)
        {
            Downed.RemoveWhere(IsGone);
            if (HudsField.GetValue(enemyHud) is not IDictionary huds) return;

            foreach (DictionaryEntry entry in huds)
            {
                if (entry.Key is not Character character || character == null) continue;

                // Checked for every plate, hidden or not, since it also keeps the downed set current.
                var color = NameColor(character);
                if (color == null) continue;

                if (HudNameField.GetValue(entry.Value) is TMP_Text name && name.gameObject.activeInHierarchy)
                    name.text = $"<color={color}>{name.text}</color>";
            }
        }

        private static string? NameColor(Character character)
        {
            if (!character.IsTamed() || !character.TryGetComponent(out MonsterAI _)) return null;

            var nview = NView(character);
            if (nview == null || !nview.IsValid()) return null;

            var zdo = nview.GetZDO();
            if (zdo.GetLong(RecoverUntilKey, 0L) != 0L)
            {
                Downed.Add(character);
                return RecoveringColor;
            }

            Downed.Remove(character);
            return CanProtect(character) && IsProtected(zdo) ? ProtectedColor : null;
        }

        // Vanilla's hover skips sleeping creatures so sleeping monsters don't give themselves away, which
        // also hides a downed tame: no nameplate once its old one is gone (after a logout or a teleport),
        // and the protection toggle can't reach it. When nothing else is under the crosshair, the same 50m
        // raycast is repeated and a downed tame at the front is picked up.
        public static void FindDownedHover(Player player, ref Character hoverCreature)
        {
            if (hoverCreature != null || Downed.Count == 0 || !Plugin.showDownedTames.Value || GameCamera.instance == null) return;

            var camera = GameCamera.instance.transform;
            var count = Physics.RaycastNonAlloc(camera.position, camera.forward, HoverHits, 50f, InteractMask(player));

            Character? closest = null;
            var closestDistance = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                var hit = HoverHits[i];
                var character = hit.collider.attachedRigidbody != null
                    ? hit.collider.attachedRigidbody.GetComponent<Character>()
                    : hit.collider.GetComponent<Character>();
                if (character == null || character == player || hit.distance >= closestDistance) continue;

                closest = character;
                closestDistance = hit.distance;
            }

            if (closest != null && Downed.Contains(closest)) hoverCreature = closest;
        }

        // Holding the toggle's modifiers turns E into our action on a tame, so vanilla must not also
        // pet or command it with the same press.
        public static bool SwallowsInteract(Tameable tameable)
        {
            return Plugin.toggleProtectionKey.Value.IsPressed() &&
                   tameable.TryGetComponent(out Character character) && character.IsTamed();
        }

        // Everything that has to be kept up on the tames around us, whether our game runs them or not.
        private static void UpdateTames(Player? localPlayer)
        {
            if (ZNet.instance == null || Time.time - lastTameUpdate < TameUpdateInterval) return;
            lastTameUpdate = Time.time;

            if (localPlayer != null) Ownership.Ownership.PublishSettings(localPlayer);

            foreach (var character in Character.GetAllCharacters())
            {
                if (character.IsPlayer() || !character.TryGetComponent(out MonsterAI monsterAI)) continue;

                var nview = NView(character);
                if (nview == null || !nview.IsValid()) continue;

                if (!character.IsTamed())
                {
                    if (localPlayer != null && !nview.IsOwner() && Feeding.Feeding.WantsChestFood(monsterAI))
                        ClaimFromUnmodded(character);
                    continue;
                }

                var zdo = nview.GetZDO();
                Leveling.Leveling.SyncLevel(character, zdo);

                if (nview.IsOwner())
                {
                    Ownership.Ownership.Refresh(zdo);
                    Shield.Refresh(character, zdo);

                    // Animals with another mod's AI may never reach the sleep update that normally does this.
                    UpdateRecovery(monsterAI);
                    if (localPlayer != null) Leveling.Leveling.ClaimTarget(character, monsterAI);
                }
                else if (localPlayer != null) TakeOver(character, nview);
            }
        }

        // A tame run by a player without the mod doesn't lie down to recover, gain stars or eat from chests,
        // and if the server doesn't have the mod either it can die there. So with someone who has the mod around,
        // their game runs it.
        private static void TakeOver(Character character, ZNetView nview)
        {
            if (character.TryGetComponent(out Tameable tameable))
            {
                // Taking a mount from under its rider would make it stop and then steer with lag.
                if (tameable.HaveRider()) return;

                // A summon has nothing to gain from the mod but protection.
                if (tameable.m_unsummonDistance > 0f && !IsProtected(nview.GetZDO()) && !IsDowned(character)) return;
            }

            ClaimFromUnmodded(character);
        }

        // Makes our game run a creature that is now run by the game of a player without the mod.
        public static void ClaimFromUnmodded(Character character)
        {
            var nview = NView(character);
            if (nview == null || !nview.IsValid() || nview.IsOwner() || !OwnerLacksMod(nview.GetZDO().GetOwner())) return;
            if (!CanHold(character.transform.position)) return;

            ClaimOwnership(nview);
            if (Plugin.debugMode.Value)
                Plugin.Logger.LogInfo($"[Protection] took over {character.m_name} from a player without the mod");
        }

        // Outside our active area the server would hand whatever we claim straight back.
        public static bool CanHold(Vector3 position) =>
            ZNetScene.InActiveArea(position, ZNet.instance.GetReferencePosition());

        // Only a player we can see and who isn't marked counts: a tame run by the server, or by nobody, is left alone.
        public static bool OwnerLacksMod(long owner)
        {
            foreach (var player in Player.GetAllPlayers())
            {
                if (player != Player.m_localPlayer && player.GetOwner() == owner) return !Ownership.Ownership.HasMod(player);
            }
            return false;
        }

        // The Protection Key switch of one tame, for when it grows up into a new animal.
        public static void CopySwitch(Character from, Character to)
        {
            var fromView = NView(from);
            var toView = NView(to);
            if (fromView == null || !fromView.IsValid() || toView == null || !toView.IsValid()) return;

            var value = fromView.GetZDO().GetInt(ProtectionKey, 0);
            if (value != 0) toView.GetZDO().Set(ProtectionKey, value);
        }

        public static void Tick()
        {
            var player = Player.m_localPlayer;
            UpdateTames(player);
            if (player == null || !TakeInput(player) || !Plugin.toggleProtectionKey.Value.IsDown()) return;

            var target = HoveringCreature(player);
            if (target == null || !target.IsTamed() || !CanProtect(target)) return;

            var nview = NView(target);
            if (nview == null || !nview.IsValid()) return;

            var zdo = nview.GetZDO();
            if (!Ownership.Ownership.CanManage(zdo, player))
            {
                player.Message(MessageHud.MessageType.Center, $"{target.GetHoverName()} belongs to {Ownership.Ownership.OwnerName(zdo)}");
                return;
            }

            ClaimOwnership(nview);
            var protect = !IsProtected(zdo);
            zdo.Set(ProtectionKey, protect ? 1 : -1);
            Shield.Refresh(target, zdo);
            player.Message(MessageHud.MessageType.Center, $"{target.GetHoverName()} {(protect ? "protected" : "not protected")}");
        }

        private static string KeyText(KeyboardShortcut shortcut)
        {
            var text = "";
            foreach (var modifier in shortcut.Modifiers) text += KeyName(modifier) + " + ";
            return text + KeyName(shortcut.MainKey);
        }

        private static string KeyName(KeyCode key) => key switch
        {
            KeyCode.LeftAlt or KeyCode.RightAlt => "Alt",
            KeyCode.LeftShift or KeyCode.RightShift => "Shift",
            KeyCode.LeftControl or KeyCode.RightControl => "Ctrl",
            _ => key.ToString()
        };

        // Creatures that only last a while, like summoned roots, are hit with deadly damage every second once their
        // time is up. Saved from that, they would lie down again each time they got up.
        public static bool CanProtect(Component creature) =>
            creature.TryGetComponent(out MonsterAI _) && !creature.TryGetComponent(out CharacterTimedDestruction _);

        public static bool IsProtected(ZDO zdo) => zdo.GetInt(ProtectionKey, 0) switch
        {
            1 => true,
            -1 => false,
            _ => Ownership.Ownership.ProtectedByDefault(zdo)
        };

        private static bool IsButcherKnifeHit(HitData? hit)
        {
            if (hit?.GetAttacker() is not Humanoid attacker || !attacker.IsPlayer()) return false;
            if (GetCurrentWeapon(attacker)?.m_shared.m_tamedOnly == true) return true;

            // Another player's inventory isn't known here, only the item they are seen holding.
            var nview = NView(attacker);
            if (nview == null || !nview.IsValid() || ObjectDB.instance == null) return false;
            var held = ObjectDB.instance.GetItemPrefab(nview.GetZDO().GetInt(ZDOVars.s_rightItem));
            return held != null && held.TryGetComponent(out ItemDrop item) && item.m_itemData.m_shared.m_tamedOnly;
        }
    }
}
