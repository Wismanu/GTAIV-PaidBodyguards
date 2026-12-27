using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GTA;

namespace PaidBodyguardsMod {

    public partial class PaidBodyguards {

        private bool IsFirearmType(Weapon w) {
            return GetWeaponFamily(w) != WeaponFamily.None;
        }

        private bool IsArmedWithGun(Ped p) {
            if (!Exists(p)) return false;
            try { return IsFirearmType(p.Weapons.CurrentType); } catch { }
            return false;
        }

        private void UpdateFireDiscipline() {
            bool shouldHold = false;
            bool busy = playerMeleeActive || (currentTactic == TacticMode.Hold) || (currentTactic == TacticMode.Passive);
            try {
                if (Player.Character.isInCombat || Player.Character.isShooting || Player.Character.isInVehicle()) busy = true;
                if (Player.WantedLevel > 0) busy = true;
            } catch { }
            if (!busy && activeContract != null && activeContract.EnemiesAlerted) {
                busy = true;
            }
            if (!busy) {
                for (int i = 0; i < activeGuards.Count; i++) {
                    GuardEntry g = activeGuards[i];
                    if (!IsGuardAvailable(g)) continue;
                    try {
                        if (g.Ped.isInCombat || g.Ped.isShooting) { busy = true; break; }
                    } catch { }
                }
            }
            if (!busy && fireDisciplineEnabled) {
                try {
                    if (IsFirearmType(Player.Character.Weapons.CurrentType)) {
                        Ped t = Player.GetTargetedPed();
                        if (t != null && Exists(t) && !t.isDead && !t.isInCombat && !Player.Group.isMember(t) && !IsArmedWithGun(t)) {
                            bool isHostile = false;
                            if (activeContract != null && activeContract.Enemies != null && activeContract.Enemies.Contains(t)) isHostile = true;
                            if (!isHostile) {
                                try {
                                    if (t.RelationshipGroup == RelationshipGroup.Criminal) isHostile = true;
                                } catch { }
                            }
                            if (!isHostile && FindHostilePedNear(Player.Character.Position, 30.0f, false) == null) {
                                shouldHold = true;
                            }
                        }
                    }
                } catch { }
            }

            if (shouldHold == fireDisciplineActive) return;
            fireDisciplineActive = shouldHold;

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g) || g.DrivingToWaypoint || g.EscortState != EscortVehState.None || g.IndividualHold || g.ScavengeActive || g.RangedNoGunHoldActive || IsGuardRepairing(g)) continue;
                if (shouldHold) {
                    try { g.Ped.Task.ClearAll(); } catch { }
                    try { g.Ped.BlockPermanentEvents = true; } catch { }
                } else {
                    try { g.Ped.BlockPermanentEvents = false; } catch { }
                    ApplyTacticToGuard(g, currentTactic);
                }
            }

            if (shouldHold) ShowMessage(L("Disciplina de fuego: guardias en espera.", "Fire discipline: guards holding fire."), 1800);
        }

        private void GuardBanter(GuardEntry g, string text, string speech) {
            if (!banterEnabled || g == null || !Exists(g.Ped)) return;
            if (!string.IsNullOrEmpty(text)) {
                g.FloatingDialogue = text;
                g.FloatingDialogueMs = 3500.0;
            }
            if (banterCooldownMs > 0.0) return;
            banterCooldownMs = 9000.0;
            if (!showGuardHud && !string.IsNullOrEmpty(text)) ShowMessage(g.Contact.Name + ": " + text, 2400);
            try { if (!string.IsNullOrEmpty(speech)) g.Ped.SayAmbientSpeech(speech); } catch { }
        }

        private string PickBanter(string[] lines) {
            if (lines == null || lines.Length == 0) return "";
            if (useEnglish) lines = GetEnglishBanterPool(lines);
            if (lines.Length == 1) return lines[0];

            // Evitar repetir cualquiera de las ultimas frases usadas.
            List<string> fresh = new List<string>();
            for (int i = 0; i < lines.Length; i++) {
                if (!recentBanterLines.Contains(lines[i])) {
                    fresh.Add(lines[i]);
                }
            }
            string picked = (fresh.Count > 0) ? fresh[rng.Next(fresh.Count)] : lines[rng.Next(lines.Length)];
            recentBanterLines.Add(picked);
            if (recentBanterLines.Count > 10) {
                recentBanterLines.RemoveAt(0);
            }
            return picked;
        }

        private void UpdateGuardBanter(double deltaMs) {
            if (banterCooldownMs > 0.0) banterCooldownMs = Math.Max(0.0, banterCooldownMs - deltaMs);

            bool anyCombat = false;
            GuardEntry fighter = null;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (g.FloatingDialogueMs > 0.0) {
                    g.FloatingDialogueMs -= deltaMs;
                    if (g.FloatingDialogueMs <= 0.0) {
                        g.FloatingDialogueMs = 0.0;
                        g.FloatingDialogue = null;
                    }
                }
                if (g.HudSpawnGraceMs > 0.0) {
                    g.HudSpawnGraceMs = Math.Max(0.0, g.HudSpawnGraceMs - deltaMs);
                }
                if (!Exists(g.Ped) || g.Ped.isDead) continue;
                bool inCombat = false;
                try { inCombat = g.Ped.isInCombat; } catch { }
                if (inCombat) { anyCombat = true; if (fighter == null) fighter = g; }
            }
            if (anyCombat && !lastGuardsInCombat && fighter != null) {
                bool isMeleeFight = (combatStyle == CombatStyleMode.Melee) || playerMeleeActive || fighter.MeleeWeaponHidden;
                if (!isMeleeFight) {
                    try {
                        if (!IsFirearmType(fighter.Ped.Weapons.CurrentType)) isMeleeFight = true;
                        else if (FindArmedHostileNear(fighter.Ped.Position, 25.0f) == null) isMeleeFight = true;
                    } catch { }
                }
                string[] pool = isMeleeFight ? BanterMeleeCombatLines : BanterCombatLines;
                GuardBanter(fighter, PickBanter(pool), "GENERIC_INSULT");
            }
            lastGuardsInCombat = anyCombat;

            // Comentarios ambientales variados cuando no hay combate (patrulla, coche o poca vida).
            if (!banterEnabled || activeGuards.Count == 0 || anyCombat) return;
            ambientBanterCooldownMs -= deltaMs;
            if (ambientBanterCooldownMs > 0.0) return;
            ambientBanterCooldownMs = 45000.0 + rng.Next(35000); // 45-80s

            List<GuardEntry> candidates = new List<GuardEntry>();
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;
                if (g.FloatingDialogueMs > 0.0) continue;
                try {
                    if (g.Ped.Position.DistanceTo(Player.Character.Position) <= guardHudMaxDistance) {
                        candidates.Add(g);
                    }
                } catch { }
            }
            if (candidates.Count == 0) return;

            GuardEntry speaker = candidates[rng.Next(candidates.Count)];
            int hp = speaker.Contact.Health;
            int maxHp = Math.Max(1, speaker.Contact.MaxHealth);
            try { hp = speaker.Ped.Health; } catch { }
            bool inVeh = false;
            try { inVeh = speaker.Ped.isInVehicle(); } catch { }

            if (hp > 100 && (float)(hp - 100) / Math.Max(1.0f, (float)(maxHp - 100)) <= 0.4f) {
                GuardBanter(speaker, PickBanter(BanterLowHealthLines), "PAIN_LOW");
            } else if (enableLoyalty && speaker.Contact.Loyalty < loyaltyLowThreshold) {
                GuardBanter(speaker, PickBanter(BanterLowLoyaltyLines), "GENERIC_CURSE");
            } else if (enableLoyalty && speaker.Contact.Loyalty >= loyaltyHighThreshold && rng.Next(100) < 45) {
                GuardBanter(speaker, PickBanter(BanterLoyalLines), "GENERIC_HI");
            } else if (inVeh) {
                Vehicle v = null;
                try { v = speaker.Ped.CurrentVehicle; } catch { }
                bool isBike = false;
                bool isBoatOrHeli = false;
                if (v != null && Exists(v)) {
                    try { isBike = v.Model.isBike; } catch { }
                    try { isBoatOrHeli = v.Model.isBoat || v.Model.isHelicopter; } catch { }
                }
                if (isBike) {
                    GuardBanter(speaker, PickBanter(BanterBikeIdleLines), "GENERIC_HI");
                } else if (isBoatOrHeli) {
                    GuardBanter(speaker, PickBanter(BanterBoatHeliIdleLines), "GENERIC_HI");
                } else {
                    GuardBanter(speaker, PickBanter(BanterVehicleIdleLines), "GENERIC_HI");
                }
            } else {
                GuardBanter(speaker, PickBanter(BanterIdleLines), "GENERIC_HI");
            }
        }

        private int GetEffectiveAccuracy(GuardContact c) {
            if (c == null) return 50;
            int acc = ClampInt(c.Accuracy, 0, 100);
            if (enableLoyalty && c.Loyalty >= loyaltyHighThreshold) {
                acc = ClampInt(acc + loyaltyHighAccuracyBonus, 0, 100);
            }
            return acc;
        }

        private void SyncGuardAccuracy(GuardEntry g) {
            if (g == null || g.Contact == null || !Exists(g.Ped) || g.Ped.isDead) return;
            try { g.Ped.Accuracy = GetEffectiveAccuracy(g.Contact); } catch { }
        }

        private string GetLoyaltyLabel(int loyalty) {
            if (loyalty >= loyaltyHighThreshold) return L("Alta (+" + loyaltyHighAccuracyBonus + " Prec)", "High (+" + loyaltyHighAccuracyBonus + " Acc)");
            if (loyalty < loyaltyLowThreshold) return L("Baja", "Low");
            return "Normal";
        }

        private void AdjustGuardLoyalty(GuardEntry g, int delta, bool allowDesert) {
            if (!enableLoyalty || g == null || g.Contact == null || delta == 0) return;
            int prev = ClampInt(g.Contact.Loyalty, 0, 100);
            int next = ClampInt(prev + delta, 0, 100);
            g.Contact.Loyalty = next;

            bool prevHigh = (prev >= loyaltyHighThreshold);
            bool nextHigh = (next >= loyaltyHighThreshold);
            if (prevHigh != nextHigh) {
                SyncGuardAccuracy(g);
                if (nextHigh) {
                    ShowMessage(g.Contact.Name + " alcanzo Lealtad Alta (" + next + "% | +" + loyaltyHighAccuracyBonus + " precision).", 3500);
                    GuardBanter(g, PickBanter(BanterLoyalLines), "GENERIC_THANKS");
                }
            }

            if (allowDesert && next <= 0) {
                DesertGuard(g);
            }
        }

        private void AdjustContactLoyalty(GuardContact c, int delta) {
            if (!enableLoyalty || c == null || delta == 0) return;
            c.Loyalty = ClampInt(c.Loyalty + delta, 0, 100);
        }

        private void DesertGuard(GuardEntry g) {
            if (g == null) return;
            if (healMedic == g || healTargetGuard == g) CancelMedicHeal();
            if (reviveVictim == g || reviveRescuer == g) CancelRevive(false);

            string name = g.Contact.Name;
            GuardBanter(g, PickBanter(BanterDesertLines), "GENERIC_CURSE");
            ReleaseGuardPed(g);
            activeGuards.Remove(g);
            roster.Remove(g.Contact);
            if (selectedGuardIndex >= activeGuards.Count) selectedGuardIndex = activeGuards.Count - 1;
            ShowMessage(name + " perdio toda lealtad (0%) y abandono tu equipo para siempre.", 4500);
        }

        private void UpdateGuardLoyalty(double deltaMs) {
            if (!enableLoyalty || activeGuards.Count == 0) return;

            bool playerShooting = false;
            Ped targeted = null;
            try { playerShooting = Player.Character.isShooting; } catch { }
            if (playerShooting) {
                try { targeted = Player.GetTargetedPed(); } catch { }
            }

            for (int i = activeGuards.Count - 1; i >= 0; i--) {
                if (i >= activeGuards.Count) continue;
                GuardEntry g = activeGuards[i];
                if (g.FriendlyFireCooldownMs > 0.0) {
                    g.FriendlyFireCooldownMs = Math.Max(0.0, g.FriendlyFireCooldownMs - deltaMs);
                }

                // Fuego amigo: el jugador dispara apuntando directamente a su propio guardia.
                if (playerShooting && g.FriendlyFireCooldownMs <= 0.0 && IsGuardAvailable(g) && targeted != null && IsSamePed(targeted, g.Ped)) {
                    g.FriendlyFireCooldownMs = 4000.0;
                    GuardBanter(g, PickBanter(BanterFriendlyFireLines), "GENERIC_CURSE");
                    AdjustGuardLoyalty(g, loyaltyDeltaFriendlyFire, true);
                }
            }
        }


        private void ToggleMissionEconomy() {
            enableMissionEconomy = !enableMissionEconomy;
            try { lastObservedMoney = Player.Money; } catch { lastObservedMoney = -1; }
            ShowMessage("Economia misiones (progresiva): " + (enableMissionEconomy ? "ON" : "OFF"), 2500);
            PersistIniSetting("Economia", "ReducirPagaMisiones", enableMissionEconomy ? "true" : "false");
            BuildMenuEntries();
        }

        private int ComputeProgressiveMissionCut(int payout) {
            if (payout <= economyFreeTierMax) return 0;

            double cut = 0.0;
            int b1 = Math.Min(payout, economyMidTierMax) - economyFreeTierMax;
            if (b1 > 0) cut += b1 * (economyMidTierCutPct / 100.0);

            int b2 = Math.Min(payout, economyHighTierMax) - economyMidTierMax;
            if (b2 > 0) cut += b2 * (economyHighTierCutPct / 100.0);

            int b3 = payout - economyHighTierMax;
            if (b3 > 0) cut += b3 * (economyTopTierCutPct / 100.0);

            int totalCut = (int)Math.Round(cut);
            int maxAllowedCut = Math.Max(0, payout - economyFreeTierMax);
            if (totalCut > maxAllowedCut) totalCut = maxAllowedCut;
            return Math.Max(0, totalCut);
        }

        private void UpdateMissionEconomy(double deltaMs) {
            int curMoney;
            try { curMoney = Player.Money; } catch { return; }

            // Esperar 3s tras carga/reaparicion antes de vigilar ingresos para no reaccionar a cargas de partida.
            if (economyWarmupMs < 3000.0) {
                economyWarmupMs += deltaMs;
                lastObservedMoney = curMoney;
                return;
            }

            if (lastObservedMoney < 0) {
                lastObservedMoney = curMoney;
                return;
            }

            if (!enableMissionEconomy) {
                lastObservedMoney = curMoney;
                return;
            }

            int delta = curMoney - lastObservedMoney;
            if (delta > economyFreeTierMax) {
                int cut = ComputeProgressiveMissionCut(delta);
                if (cut > 0 && cut < delta) {
                    int adjusted = curMoney - cut;
                    int net = delta - cut;
                    try {
                        Player.Money = adjusted;
                        lastObservedMoney = adjusted;

                        int rewardedGuards = 0;
                        if (enableLoyalty && economyLoyaltyBonus > 0 && activeGuards.Count > 0) {
                            for (int i = 0; i < activeGuards.Count; i++) {
                                GuardEntry g = activeGuards[i];
                                if (!IsGuardAvailable(g)) continue;
                                AdjustGuardLoyalty(g, economyLoyaltyBonus, false);
                                rewardedGuards++;
                            }
                        }

                        if (rewardedGuards > 0) {
                            ShowMessage("Reparto botin/gastos: -$" + cut + " (neto $" + net + ") | Equipo +" + economyLoyaltyBonus + " lealtad.", 4200);
                        } else {
                            ShowMessage("Economia progresiva: ajuste -$" + cut + " (neto $" + net + ").", 3800);
                        }
                        return;
                    } catch { }
                }
            }

            lastObservedMoney = curMoney;
        }

        private void UpdateCombatWeaponSwitch(double deltaMs) {
            if (!enableLimitedAmmo || activeGuards.Count == 0 || playerMeleeActive) {
                weaponSwitchScanMs = 0.0;
                return;
            }

            for (int i = 0; i < activeGuards.Count; i++) {
                if (activeGuards[i].OutOfAmmoBanterMs > 0.0) {
                    activeGuards[i].OutOfAmmoBanterMs = Math.Max(0.0, activeGuards[i].OutOfAmmoBanterMs - deltaMs);
                }
            }

            weaponSwitchScanMs += deltaMs;
            if (weaponSwitchScanMs < 800.0) return;
            weaponSwitchScanMs = 0.0;

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g) || g.MeleeWeaponHidden || g.DrivingToWaypoint || g.EscortState != EscortVehState.None) continue;

                try {
                    SyncGuardAmmoFromPed(g);
                    Weapon cur = g.Ped.Weapons.Current;
                    if (!IsEquippableWeapon(cur)) continue;

                    int curAmmo = ReadWeaponAmmo(g.Ped, cur);
                    if (curAmmo != 0) continue;

                    // Buscar otra arma de fuego en su arsenal que aun tenga municion.
                    Weapon nextWeapon = Weapon.Unarmed;
                    int nextAmmo = 0;
                    for (int ai = 0; ai < g.Contact.Arsenal.Count; ai++) {
                        GuardWeapon gw = g.Contact.Arsenal[ai];
                        if (gw == null || gw.Type == cur || !IsEquippableWeapon(gw.Type)) continue;
                        if (gw.Ammo > 0) {
                            nextWeapon = gw.Type;
                            nextAmmo = gw.Ammo;
                            break;
                        }
                    }

                    if (nextWeapon != Weapon.Unarmed) {
                        g.Ped.Weapons.Select(nextWeapon);
                        g.Contact.PrimaryWeapon = nextWeapon;
                        g.Contact.Ammo = nextAmmo;
                        if (g.OutOfAmmoBanterMs <= 0.0) {
                            g.OutOfAmmoBanterMs = 10000.0;
                            GuardBanter(g, PickBanter(BanterWeaponSwitchLines), "GENERIC_CURSE");
                            ShowMessage(g.Contact.Name + " se quedo sin balas en " + GetShortWeaponName(cur) + " -> cambia a " + GetShortWeaponName(nextWeapon) + ".", 2800);
                        }
                    } else {
                        // Sin municion en ninguna arma de fuego: en 'A distancia' guardar el arma (sin cargar a melee); en 'Ambos' pasar a melee o punos.
                        Weapon fallback = Weapon.Unarmed;
                        if (combatStyle != CombatStyleMode.Ranged && g.Contact.MeleeWeapon != Weapon.Unarmed && g.Contact.MeleeWeapon.ToString().StartsWith("Melee_")) {
                            fallback = g.Contact.MeleeWeapon;
                        }
                        g.Ped.Weapons.Select(fallback);
                        if (g.OutOfAmmoBanterMs <= 0.0) {
                            g.OutOfAmmoBanterMs = 15000.0;
                            GuardBanter(g, PickBanter(BanterOutOfAmmoLines), "GENERIC_CURSE");
                            ShowMessage(g.Contact.Name + L(" sin municion! Buscara armas en el suelo (o cede con ", " out of ammo! Will scavenge the ground (or share with ") + keyShareAmmo + ").", 3200);
                        }
                    }
                } catch { }
            }
        }

        private bool HasAnyFirearmAmmo(GuardEntry g) {
            if (g == null || g.Contact == null) return false;
            EnsureArsenalFromLegacy(g.Contact);
            for (int i = 0; i < g.Contact.Arsenal.Count; i++) {
                GuardWeapon gw = g.Contact.Arsenal[i];
                if (gw != null && IsFirearmType(gw.Type) && gw.Ammo > 0) return true;
            }
            return false;
        }

        private bool HasAnyEmptyFirearm(GuardEntry g) {
            if (g == null || g.Contact == null) return false;
            EnsureArsenalFromLegacy(g.Contact);
            for (int i = 0; i < g.Contact.Arsenal.Count; i++) {
                GuardWeapon gw = g.Contact.Arsenal[i];
                if (gw != null && IsFirearmType(gw.Type) && gw.Ammo <= 0) return true;
            }
            return false;
        }

        private bool IsPedAlreadyLooted(Ped dp) {
            if (!Exists(dp)) return true;
            for (int i = lootedDeadPeds.Count - 1; i >= 0; i--) {
                Ped lp = lootedDeadPeds[i];
                if (!Exists(lp)) {
                    lootedDeadPeds.RemoveAt(i);
                    continue;
                }
                if (IsSamePed(lp, dp)) return true;
            }
            return false;
        }

        private void MarkPedLooted(Ped dp) {
            if (!Exists(dp)) return;
            lootedDeadPeds.Add(dp);
            while (lootedDeadPeds.Count > 45) {
                lootedDeadPeds.RemoveAt(0);
            }
        }

        private void RegisterGroundWeaponModel(string modelName, Weapon weapon) {
            try {
                Model m = new Model(modelName);
                int h = m.Hash;
                if (h != 0 && !groundWeaponModelHashes.ContainsKey(h)) {
                    groundWeaponModelHashes[h] = weapon;
                }
            } catch { }
        }

        private void EnsureGroundWeaponModelHashes() {
            if (groundWeaponModelHashes != null) return;
            groundWeaponModelHashes = new Dictionary<int, Weapon>();
            RegisterGroundWeaponModel("w_glock", Weapon.Handgun_Glock);
            RegisterGroundWeaponModel("w_eagle", Weapon.Handgun_DesertEagle);
            RegisterGroundWeaponModel("w_uzi", Weapon.SMG_Uzi);
            RegisterGroundWeaponModel("w_mp5", Weapon.SMG_MP5);
            RegisterGroundWeaponModel("w_shotgun", Weapon.Shotgun_Basic);
            RegisterGroundWeaponModel("w_pumpshot", Weapon.Shotgun_Baretta);
            RegisterGroundWeaponModel("w_ak47", Weapon.Rifle_AK47);
            RegisterGroundWeaponModel("w_m4", Weapon.Rifle_M4);
            RegisterGroundWeaponModel("w_rifle", Weapon.SniperRifle_Basic);
            RegisterGroundWeaponModel("w_psg1", Weapon.SniperRifle_M40A1);
        }

        private void RecordNearbyArmedPeds(Ped[] nearPeds) {
            if (nearPeds == null || nearPeds.Length == 0) return;
            for (int i = 0; i < nearPeds.Length; i++) {
                Ped p = nearPeds[i];
                if (!Exists(p) || p.isDead) continue;
                if (IsSamePed(p, Player.Character) || IsActiveGuardPed(p)) continue;
                try {
                    Weapon cur = p.Weapons.Current;
                    if (!IsFirearmType(cur)) continue;
                    int h = p.GetHashCode();
                    if (!lastKnownPedWeapon.ContainsKey(h)) {
                        lastKnownPedWeaponOrder.Add(h);
                        while (lastKnownPedWeaponOrder.Count > 120) {
                            int oldest = lastKnownPedWeaponOrder[0];
                            lastKnownPedWeaponOrder.RemoveAt(0);
                            lastKnownPedWeapon.Remove(oldest);
                        }
                    }
                    lastKnownPedWeapon[h] = cur;
                } catch { }
            }
        }

        private Weapon DetectDroppedFirearmFromDeadPed(Ped dp) {
            if (!Exists(dp)) return Weapon.Unarmed;
            try {
                Weapon cur = dp.Weapons.Current;
                if (IsFirearmType(cur)) return cur;
            } catch { }

            Weapon[] probe = new Weapon[] {
                Weapon.Rifle_M4, Weapon.Rifle_AK47, Weapon.Shotgun_Baretta, Weapon.Shotgun_Basic,
                Weapon.SMG_MP5, Weapon.SMG_Uzi, Weapon.Handgun_DesertEagle, Weapon.Handgun_Glock,
                Weapon.SniperRifle_M40A1, Weapon.SniperRifle_Basic
            };
            for (int i = 0; i < probe.Length; i++) {
                try {
                    if (dp.Weapons[probe[i]].isPresent) return probe[i];
                } catch { }
            }

            try {
                Weapon remembered;
                if (lastKnownPedWeapon.TryGetValue(dp.GetHashCode(), out remembered) && IsFirearmType(remembered)) {
                    return remembered;
                }
            } catch { }
            return Weapon.Unarmed;
        }

        private bool TryGetFirearmFromGroundObject(GTA.Object obj, Ped[] nearPeds, GuardEntry searcher, out Weapon weapon) {
            weapon = Weapon.Unarmed;
            if (obj == null) return false;
            try {
                if (!obj.Exists()) return false;
                if (obj.isAttachedSomewhere) return false;
                int hash = obj.Model.Hash;
                if (!groundWeaponModelHashes.TryGetValue(hash, out weapon) || !IsFirearmType(weapon)) return false;

                Vector3 oPos = obj.Position;
                if (nearPeds != null) {
                    for (int i = 0; i < nearPeds.Length; i++) {
                        Ped p = nearPeds[i];
                        if (!Exists(p) || p.isDead) continue;
                        if (searcher != null && Exists(searcher.Ped) && IsSamePed(p, searcher.Ped)) continue;
                        try {
                            if (p.Position.DistanceTo(oPos) <= 0.85f && p.Weapons.Current == weapon) {
                                return false;
                            }
                        } catch { }
                    }
                }
                return true;
            } catch {
                return false;
            }
        }

        private bool DoesScavengeWeaponHelpGuard(GuardEntry g, bool completelyDry, Weapon w) {
            if (!IsFirearmType(w)) return false;
            if (completelyDry) return true;
            GuardWeapon own = FindArsenalWeapon(g.Contact, w);
            if (own != null && own.Ammo <= 0) return true;
            WeaponFamily fam = GetWeaponFamily(w);
            for (int ai = 0; ai < g.Contact.Arsenal.Count; ai++) {
                GuardWeapon gw = g.Contact.Arsenal[ai];
                if (gw != null && gw.Ammo <= 0 && GetWeaponFamily(gw.Type) == fam) return true;
            }
            return false;
        }

        private void CleanupDroppedWeaponAt(GTA.Object groundObj, Ped deadPed, Vector3 pickupPos, Weapon dropped) {
            if (groundObj != null) {
                try { if (groundObj.Exists()) groundObj.Delete(); } catch { }
            } else {
                // Si el saqueo vino por cadaver, eliminar tambien el objeto fisico de arma cercano si existe en el suelo.
                try {
                    EnsureGroundWeaponModelHashes();
                    GTA.Object[] objs = World.GetAllObjects();
                    if (objs != null) {
                        for (int i = 0; i < objs.Length; i++) {
                            GTA.Object o = objs[i];
                            if (o == null) continue;
                            try {
                                if (!o.Exists() || o.isAttachedSomewhere) continue;
                                Weapon ow;
                                if (!groundWeaponModelHashes.TryGetValue(o.Model.Hash, out ow)) continue;
                                if (ow != dropped && GetWeaponFamily(ow) != GetWeaponFamily(dropped)) continue;
                                if (o.Position.DistanceTo(pickupPos) <= 3.5f) {
                                    o.Delete();
                                    break;
                                }
                            } catch { }
                        }
                    }
                } catch { }
            }

            if (Exists(deadPed)) {
                MarkPedLooted(deadPed);
                try { deadPed.Weapons.RemoveAll(); } catch { }
                try { lastKnownPedWeapon.Remove(deadPed.GetHashCode()); } catch { }
            }

            // Marcar cualquier cadaver pegado al arma fisica recogida para evitar doble saqueo.
            try {
                Ped[] nearDead = World.GetPeds(pickupPos, 3.5f);
                if (nearDead != null) {
                    for (int i = 0; i < nearDead.Length; i++) {
                        Ped dp = nearDead[i];
                        if (!Exists(dp) || !dp.isDead || IsActiveGuardPed(dp) || IsSamePed(dp, Player.Character)) continue;
                        if (!IsPedAlreadyLooted(dp)) {
                            MarkPedLooted(dp);
                            try { lastKnownPedWeapon.Remove(dp.GetHashCode()); } catch { }
                        }
                    }
                }
            } catch { }
        }

        private void StartGuardScavenge(GuardEntry g, GTA.Object targetObj, Ped targetDead, Vector3 targetPos, Weapon targetWeapon) {
            if (g == null || !Exists(g.Ped)) return;
            g.ScavengeActive = true;
            g.ScavengeTargetObject = targetObj;
            g.ScavengeTargetPed = targetDead;
            g.ScavengeTargetPos = targetPos;
            g.ScavengeTargetWeapon = targetWeapon;
            g.ScavengeTimerMs = 0.0;
            g.RangedNoGunHoldActive = false;

            RemoveGuardFromPlayerGroup(g);
            try {
                g.Ped.BlockPermanentEvents = true;
                g.Ped.Task.ClearAll();
                g.Ped.Task.RunTo(targetPos, true);
            } catch { }
        }

        private void CancelGuardScavenge(GuardEntry g, double cooldownMs, bool restoreTactic) {
            if (g == null) return;
            bool wasActive = g.ScavengeActive;
            g.ScavengeActive = false;
            g.ScavengeTargetObject = null;
            g.ScavengeTargetPed = null;
            g.ScavengeTargetPos = Vector3.Zero;
            g.ScavengeTimerMs = 0.0;
            if (cooldownMs > g.ScavengeCooldownMs) g.ScavengeCooldownMs = cooldownMs;

            if (wasActive && Exists(g.Ped) && !g.Ped.isDead && !g.Downed && !g.RangedNoGunHoldActive) {
                try { g.Ped.BlockPermanentEvents = false; } catch { }
                if (!g.IndividualHold && currentTactic != TacticMode.Hold) {
                    EnsureGuardInPlayerGroup(g, 6);
                }
                if (restoreTactic) {
                    ApplyTacticToGuard(g, g.IndividualHold ? TacticMode.Hold : currentTactic);
                }
            }
        }

        private int GetScavengedAmmoGain(Weapon w) {
            switch (GetWeaponFamily(w)) {
                case WeaponFamily.Rifle:
                case WeaponFamily.SMG: return 35 + rng.Next(31);
                case WeaponFamily.Shotgun: return 10 + rng.Next(9);
                case WeaponFamily.Sniper: return 6 + rng.Next(7);
                default: return 20 + rng.Next(17);
            }
        }

        private bool IsActiveGuardPed(Ped p) {
            if (!Exists(p)) return false;
            for (int i = 0; i < activeGuards.Count; i++) {
                if (Exists(activeGuards[i].Ped) && IsSamePed(activeGuards[i].Ped, p)) return true;
            }
            return false;
        }

        private void CompleteGuardScavengePickup(GuardEntry g, GTA.Object groundObj, Ped deadPed, Vector3 pickupPos, Weapon dropped) {
            if (g == null || !Exists(g.Ped) || !IsFirearmType(dropped)) return;

            CleanupDroppedWeaponAt(groundObj, deadPed, pickupPos, dropped);

            int gain = GetScavengedAmmoGain(dropped);
            EnsureArsenalFromLegacy(g.Contact);
            MigrateMeleeOutOfArsenal(g.Contact);
            bool wasDry = !HasAnyFirearmAmmo(g);
            Weapon equipped = Weapon.Unarmed;
            int finalAmmo = 0;
            bool pickedNewWeapon = false;

            GuardWeapon exact = FindArsenalWeapon(g.Contact, dropped);
            if (exact != null) {
                int before = exact.Ammo;
                exact.Ammo = ClampInt(exact.Ammo + gain, 0, GetMaxAmmoForWeapon(dropped));
                int added = Math.Max(0, exact.Ammo - before);
                GiveWeaponWithAmmo(g.Ped, dropped, wasDry, exact.Ammo);
                equipped = dropped;
                finalAmmo = exact.Ammo;
                gain = added;
            } else {
                WeaponFamily fam = GetWeaponFamily(dropped);
                GuardWeapon sameFam = null;
                for (int i = 0; i < g.Contact.Arsenal.Count; i++) {
                    GuardWeapon gw = g.Contact.Arsenal[i];
                    if (gw != null && GetWeaponFamily(gw.Type) == fam && gw.Ammo < GetMaxAmmoForWeapon(gw.Type)) {
                        sameFam = gw;
                        if (gw.Ammo <= 0) break;
                    }
                }

                if (g.Contact.Arsenal.Count < maxArsenal && (wasDry || sameFam == null)) {
                    AddWeaponToArsenal(g.Contact, dropped, gain);
                    GuardWeapon addedGw = FindArsenalWeapon(g.Contact, dropped);
                    finalAmmo = (addedGw != null) ? addedGw.Ammo : gain;
                    GiveWeaponWithAmmo(g.Ped, dropped, wasDry, finalAmmo);
                    equipped = dropped;
                    pickedNewWeapon = true;
                } else if (sameFam != null) {
                    int before = sameFam.Ammo;
                    sameFam.Ammo = ClampInt(sameFam.Ammo + gain, 0, GetMaxAmmoForWeapon(sameFam.Type));
                    int added = Math.Max(0, sameFam.Ammo - before);
                    GiveWeaponWithAmmo(g.Ped, sameFam.Type, wasDry, sameFam.Ammo);
                    equipped = sameFam.Type;
                    finalAmmo = sameFam.Ammo;
                    gain = added;
                } else if (wasDry && g.Contact.Arsenal.Count > 0) {
                    GuardWeapon weakestEmpty = null;
                    int lowestRank = 999;
                    for (int i = 0; i < g.Contact.Arsenal.Count; i++) {
                        GuardWeapon gw = g.Contact.Arsenal[i];
                        if (gw != null && gw.Ammo <= 0) {
                            int rk = GetWeaponRank(gw.Type);
                            if (rk < lowestRank) { lowestRank = rk; weakestEmpty = gw; }
                        }
                    }
                    if (weakestEmpty != null) {
                        RemoveWeaponFromArsenal(g.Contact, weakestEmpty.Type);
                    }
                    AddWeaponToArsenal(g.Contact, dropped, gain);
                    GuardWeapon addedGw = FindArsenalWeapon(g.Contact, dropped);
                    finalAmmo = (addedGw != null) ? addedGw.Ammo : gain;
                    GiveWeaponWithAmmo(g.Ped, dropped, true, finalAmmo);
                    equipped = dropped;
                    pickedNewWeapon = true;
                }
            }

            if (equipped != Weapon.Unarmed) {
                SyncPrimarySecondary(g.Contact);
                g.RangedNoGunHoldActive = false;
                try { g.Ped.BlockPermanentEvents = false; } catch { }
                if (!g.IndividualHold && currentTactic != TacticMode.Hold) {
                    EnsureGuardInPlayerGroup(g, 6);
                }
                if (wasDry) {
                    g.Contact.PrimaryWeapon = equipped;
                    g.Contact.Ammo = finalAmmo;
                    try { g.Ped.Weapons.Select(equipped); } catch { }
                }
                PlayUpperBodyGiveAnim(g.Ped);

                GuardBanter(g, PickBanter(BanterScavengeLines), "GENERIC_YES");
                string msg = pickedNewWeapon
                    ? (g.Contact.Name + L(" recogio ", " picked up ") + GetShortWeaponName(equipped) + " (+" + finalAmmo + L(" balas) del suelo.", " ammo) off the ground."))
                    : (g.Contact.Name + L(" recogio +", " scavenged +") + gain + L(" balas de ", " ") + GetShortWeaponName(equipped) + L(" del suelo.", " ammo off the ground."));
                ShowMessage(msg, 3000);
            }
        }

        private void UpdateGuardGroundScavenge(double deltaMs) {
            if (activeGuards.Count == 0 || playerMeleeActive || combatStyle == CombatStyleMode.Melee || menuOpen || isCinematicActive) {
                scavengeScanMs = 0.0;
                for (int i = 0; i < activeGuards.Count; i++) {
                    if (activeGuards[i].ScavengeActive) CancelGuardScavenge(activeGuards[i], 1500.0, true);
                }
                return;
            }

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (g.ScavengeCooldownMs > 0.0) {
                    g.ScavengeCooldownMs = Math.Max(0.0, g.ScavengeCooldownMs - deltaMs);
                }
            }

            scavengeScanMs += deltaMs;
            if (scavengeScanMs < 650.0) return;
            double stepMs = scavengeScanMs;
            scavengeScanMs = 0.0;

            EnsureGroundWeaponModelHashes();

            // Compartir 1 escaneo de peds para memorizar armas de enemigos vivos antes de que caigan.
            Ped[] sharedNearPeds = null;
            try { sharedNearPeds = World.GetPeds(Player.Character.Position, 38.0f); } catch { sharedNearPeds = null; }
            RecordNearbyArmedPeds(sharedNearPeds);

            GTA.Object[] allWorldObjects = null;
            bool objectsFetched = false;

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g) || g.MeleeWeaponHidden || g.DrivingToWaypoint || g.EscortState != EscortVehState.None || g.Ped.isInVehicle() || IsGuardRepairing(g)) {
                    if (g.ScavengeActive) CancelGuardScavenge(g, 1500.0, false);
                    continue;
                }

                if (g.ScavengeActive) {
                    g.ScavengeTimerMs += stepMs;
                    GTA.Object objTarget = g.ScavengeTargetObject;
                    Ped pedTarget = g.ScavengeTargetPed;
                    bool objValid = (objTarget != null && objTarget.Exists() && !objTarget.isAttachedSomewhere);
                    bool pedValid = (Exists(pedTarget) && pedTarget.isDead && !IsPedAlreadyLooted(pedTarget));

                    if ((!objValid && !pedValid) || g.ScavengeTimerMs >= 7500.0) {
                        CancelGuardScavenge(g, 2500.0, true);
                        continue;
                    }

                    Vector3 targetPos = g.ScavengeTargetPos;
                    try {
                        if (objValid) targetPos = objTarget.Position;
                        else if (pedValid) targetPos = pedTarget.Position;
                        g.ScavengeTargetPos = targetPos;
                    } catch { }

                    float dist = 999f;
                    try { dist = g.Ped.Position.DistanceTo(targetPos); } catch { }
                    if (dist <= 2.4f) {
                        Weapon dropped = g.ScavengeTargetWeapon;
                        g.ScavengeActive = false;
                        g.ScavengeTargetObject = null;
                        g.ScavengeTargetPed = null;
                        g.ScavengeTargetPos = Vector3.Zero;
                        g.ScavengeCooldownMs = 2000.0;
                        CompleteGuardScavengePickup(g, objValid ? objTarget : null, pedValid ? pedTarget : null, targetPos, dropped);
                        ApplyTacticToGuard(g, g.IndividualHold ? TacticMode.Hold : currentTactic);
                    } else if (dist > 34.0f) {
                        CancelGuardScavenge(g, 2500.0, true);
                    } else {
                        try {
                            g.Ped.BlockPermanentEvents = true;
                            g.Ped.Task.RunTo(targetPos, true);
                        } catch { }
                    }
                    continue;
                }

                if (g.ScavengeCooldownMs > 0.0) continue;
                try { SyncGuardAmmoFromPed(g); } catch { }

                bool completelyDry = !HasAnyFirearmAmmo(g);
                bool hasEmptyGun = enableLimitedAmmo && !completelyDry && HasAnyEmptyFirearm(g);
                if (!completelyDry && !hasEmptyGun) continue;

                if (!objectsFetched) {
                    objectsFetched = true;
                    try { allWorldObjects = World.GetAllObjects(); } catch { allWorldObjects = null; }
                }

                bool inHold = g.IndividualHold || (currentTactic == TacticMode.Hold);
                float searchRadius = completelyDry ? (inHold ? 10.0f : 28.0f) : (inHold ? 5.0f : 11.0f);

                GTA.Object bestObj;
                Ped bestDead;
                Vector3 bestPos;
                Weapon bestWeapon;
                float bestDist;
                if (FindBestGroundScavengeTarget(g, i, completelyDry, searchRadius, sharedNearPeds, allWorldObjects, out bestObj, out bestDead, out bestPos, out bestWeapon, out bestDist)) {
                    if (bestDist <= 2.4f) {
                        g.ScavengeCooldownMs = 2000.0;
                        CompleteGuardScavengePickup(g, bestObj, bestDead, bestPos, bestWeapon);
                        ApplyTacticToGuard(g, g.IndividualHold ? TacticMode.Hold : currentTactic);
                    } else {
                        StartGuardScavenge(g, bestObj, bestDead, bestPos, bestWeapon);
                    }
                }
            }
        }

        private bool FindBestGroundScavengeTarget(GuardEntry g, int guardIndex, bool completelyDry, float searchRadius, Ped[] sharedNearPeds, GTA.Object[] allObjects, out GTA.Object bestObj, out Ped bestDead, out Vector3 bestPos, out Weapon bestWeapon, out float bestDist) {
            bestObj = null;
            bestDead = null;
            bestPos = Vector3.Zero;
            bestWeapon = Weapon.Unarmed;
            bestDist = searchRadius + 1.0f;

            Vector3 guardPos = Vector3.Zero;
            try { guardPos = g.Ped.Position; } catch { return false; }

            // Capa 1 (principal): objetos fisicos de armas tirados en el suelo (w_glock..w_psg1).
            if (allObjects != null && allObjects.Length > 0) {
                for (int oi = 0; oi < allObjects.Length; oi++) {
                    GTA.Object o = allObjects[oi];
                    Weapon ow;
                    if (!TryGetFirearmFromGroundObject(o, sharedNearPeds, g, out ow)) continue;
                    if (!DoesScavengeWeaponHelpGuard(g, completelyDry, ow)) continue;

                    bool claimedByMate = false;
                    for (int m = 0; m < activeGuards.Count; m++) {
                        if (m != guardIndex && activeGuards[m].ScavengeActive && activeGuards[m].ScavengeTargetObject != null) {
                            try {
                                if (activeGuards[m].ScavengeTargetObject.Equals(o)) { claimedByMate = true; break; }
                            } catch { }
                        }
                    }
                    if (claimedByMate) continue;

                    Vector3 oPos = Vector3.Zero;
                    float d = 999f;
                    try {
                        oPos = o.Position;
                        d = guardPos.DistanceTo(oPos);
                    } catch { continue; }
                    if (d <= searchRadius && d < bestDist) {
                        bestDist = d;
                        bestObj = o;
                        bestDead = null;
                        bestPos = oPos;
                        bestWeapon = ow;
                    }
                }
            }

            // Capa 2 (respaldo): cadaveres cercanos no saqueados (usando dp.Weapons o memoria pre-muerte).
            Ped[] nearPeds = sharedNearPeds;
            if (nearPeds == null || nearPeds.Length == 0) {
                try { nearPeds = World.GetPeds(guardPos, searchRadius); } catch { nearPeds = null; }
            }
            if (nearPeds != null && nearPeds.Length > 0) {
                for (int pi = 0; pi < nearPeds.Length; pi++) {
                    Ped dp = nearPeds[pi];
                    if (!Exists(dp) || !dp.isDead) continue;
                    if (IsSamePed(dp, Player.Character) || IsActiveGuardPed(dp)) continue;
                    if (IsPedAlreadyLooted(dp)) continue;

                    bool claimedByMate = false;
                    for (int m = 0; m < activeGuards.Count; m++) {
                        if (m != guardIndex && activeGuards[m].ScavengeActive && Exists(activeGuards[m].ScavengeTargetPed) && IsSamePed(activeGuards[m].ScavengeTargetPed, dp)) {
                            claimedByMate = true;
                            break;
                        }
                    }
                    if (claimedByMate) continue;

                    Weapon w = DetectDroppedFirearmFromDeadPed(dp);
                    if (!DoesScavengeWeaponHelpGuard(g, completelyDry, w)) continue;

                    Vector3 dpPos = Vector3.Zero;
                    float d = 999f;
                    try {
                        dpPos = dp.Position;
                        d = guardPos.DistanceTo(dpPos);
                    } catch { continue; }

                    // Si ya encontramos un objeto fisico justo al lado de este cadaver, preferir correr al objeto fisico.
                    if (bestObj != null && dpPos.DistanceTo(bestPos) <= 4.0f) continue;

                    if (d <= searchRadius && d < bestDist) {
                        bestDist = d;
                        bestObj = null;
                        bestDead = dp;
                        bestPos = dpPos;
                        bestWeapon = w;
                    }
                }
            }

            return (bestObj != null || bestDead != null) && IsFirearmType(bestWeapon);
        }

        private void UpdateRangedNoGunBehavior(double deltaMs) {
            if (activeGuards.Count == 0) {
                rangedHoldScanMs = 0.0;
                return;
            }

            rangedHoldScanMs += deltaMs;
            if (rangedHoldScanMs < 300.0) return;
            double stepMs = rangedHoldScanMs;
            rangedHoldScanMs = 0.0;

            bool globalSuspend = menuOpen || isCinematicActive;
            bool playerInVeh = false;
            Vector3 playerPos = Vector3.Zero;
            Vector3 playerForward = Vector3.Zero;
            try {
                playerInVeh = Player.Character.isInVehicle();
                playerPos = Player.Character.Position;
                double rad = Player.Character.Heading * (Math.PI / 180.0);
                playerForward = new Vector3((float)(-Math.Sin(rad)), (float)Math.Cos(rad), 0.0f);
            } catch { }

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) {
                    g.RangedNoGunHoldActive = false;
                    continue;
                }

                bool inVeh = false;
                try { inVeh = g.Ped.isInVehicle(); } catch { }

                bool shouldHoldBack = !globalSuspend
                    && !playerInVeh
                    && combatStyle == CombatStyleMode.Ranged
                    && !inVeh
                    && !g.ScavengeActive
                    && !IsGuardRepairing(g)
                    && !g.DrivingToWaypoint
                    && g.EscortState == EscortVehState.None
                    && !g.MeleeWeaponHidden
                    && !HasAnyFirearmAmmo(g);

                if (shouldHoldBack) {
                    if (!g.RangedNoGunHoldActive) {
                        g.RangedNoGunHoldActive = true;
                        g.RangedHoldFollowRefreshMs = 0.0;
                        try {
                            g.Ped.Weapons.Select(Weapon.Unarmed);
                            g.Ped.BlockPermanentEvents = true;
                            g.Ped.Task.ClearAll();
                        } catch { }
                    } else {
                        try {
                            if (g.Ped.Weapons.Current != Weapon.Unarmed) {
                                g.Ped.Weapons.Select(Weapon.Unarmed);
                            }
                            g.Ped.BlockPermanentEvents = true;
                        } catch { }
                    }

                    g.RangedHoldFollowRefreshMs += stepMs;
                    if (g.RangedHoldFollowRefreshMs >= 1100.0) {
                        g.RangedHoldFollowRefreshMs = 0.0;
                        bool inHold = g.IndividualHold || (currentTactic == TacticMode.Hold);
                        try {
                            if (inHold) {
                                if (g.HoldPosition != Vector3.Zero && g.Ped.Position.DistanceTo(g.HoldPosition) > 3.5f) {
                                    g.Ped.Task.RunTo(g.HoldPosition, false);
                                }
                            } else if (playerPos != Vector3.Zero) {
                                float sideOffset = (i - 1) * 1.4f;
                                Vector3 right = new Vector3(playerForward.Y, -playerForward.X, 0.0f);
                                Vector3 anchor = playerPos - playerForward * 2.8f + right * sideOffset;
                                float dist = g.Ped.Position.DistanceTo(playerPos);
                                if (dist > 5.0f && dist < 45.0f) {
                                    g.Ped.Task.RunTo(anchor, false);
                                }
                            }
                        } catch { }
                    }
                } else if (g.RangedNoGunHoldActive) {
                    g.RangedNoGunHoldActive = false;
                    g.RangedHoldFollowRefreshMs = 0.0;
                    if (!g.ScavengeActive) {
                        try { g.Ped.BlockPermanentEvents = false; } catch { }
                        if (!g.IndividualHold && currentTactic != TacticMode.Hold) {
                            EnsureGuardInPlayerGroup(g, 6);
                        }
                        if (HasAnyFirearmAmmo(g) && IsFirearmType(g.Contact.PrimaryWeapon)) {
                            try { g.Ped.Weapons.Select(g.Contact.PrimaryWeapon); } catch { }
                        }
                        ApplyTacticToGuard(g, g.IndividualHold ? TacticMode.Hold : currentTactic);
                    }
                }
            }
        }


        private int GetXpForNextLevel(int level) {
            if (level >= maxLevel) return 0;
            return Math.Max(50, xpBasePerLevel * Math.Max(1, level));
        }

        private string GetGuardRankTitle(int level) {
            if (level >= 9) return L("Leyenda", "Legend");
            if (level >= 6) return L("Experto", "Expert");
            if (level >= 3) return L("Veterano", "Veteran");
            return L("Novato", "Rookie");
        }

        private string BuildLevelXpText(GuardContact c) {
            if (c == null) return "Lv.1 Novato";
            int lv = ClampInt(c.Level, 1, maxLevel);
            string rank = GetGuardRankTitle(lv);
            if (lv >= maxLevel) return "Lv." + lv + " " + rank + " (MAX)";
            int needed = GetXpForNextLevel(lv);
            return "Lv." + lv + " " + rank + " (" + Math.Max(0, c.XP) + "/" + needed + " XP)";
        }

        private int GetEffectiveSalary(GuardContact c) {
            if (c == null) return 0;
            int baseSal = Math.Max(0, c.Salary);
            if (enableLevels && salaryDiscountLevel5Pct > 0 && c.Level >= 5) {
                return Math.Max(0, (int)Math.Round(baseSal * (100 - salaryDiscountLevel5Pct) / 100.0));
            }
            return baseSal;
        }

        private void AwardGuardXp(GuardEntry g, int amount) {
            if (!enableLevels || g == null || g.Contact == null || amount <= 0) return;
            GuardContact c = g.Contact;
            if (c.Level < 1) c.Level = 1;
            if (c.Level >= maxLevel) {
                c.XP = 0;
                return;
            }

            c.XP = Math.Max(0, c.XP) + amount;
            bool leveledUp = false;
            int startLevel = c.Level;

            while (c.Level < maxLevel) {
                int needed = GetXpForNextLevel(c.Level);
                if (c.XP < needed) break;
                c.XP -= needed;
                c.Level++;
                leveledUp = true;

                c.MaxHealth = ClampInt(c.MaxHealth + levelBonusHealth, 130, 2000);
                c.Health = Math.Min(c.MaxHealth, Math.Max(105, c.Health) + levelBonusHealth);
                c.MaxArmor = ClampInt(c.MaxArmor + levelBonusArmor, 0, 100);
                c.Armor = Math.Min(c.MaxArmor, Math.Max(0, c.Armor) + levelBonusArmor);
                c.Accuracy = ClampInt(c.Accuracy + levelBonusAccuracy, 0, 100);

                if (Exists(g.Ped) && !g.Ped.isDead) {
                    try {
                        g.Ped.MaxHealth = c.MaxHealth;
                        if (g.Ped.Health > 100) {
                            g.Ped.Health = Math.Min(c.MaxHealth, g.Ped.Health + levelBonusHealth);
                        }
                        g.Ped.Armor = Math.Min(c.MaxArmor, Math.Max(0, g.Ped.Armor) + levelBonusArmor);
                        g.Ped.Accuracy = GetEffectiveAccuracy(c);
                    } catch { }
                }
            }

            if (c.Level >= maxLevel) {
                c.XP = 0;
            }

            if (leveledUp) {
                string discountNote = (startLevel < 5 && c.Level >= 5 && salaryDiscountLevel5Pct > 0)
                    ? (" | -" + salaryDiscountLevel5Pct + "% sueldo")
                    : "";
                ShowMessage(c.Name + " subio a Nivel " + c.Level + "! (+" + levelBonusHealth + " HP, +" + levelBonusAccuracy + " Prec, +" + levelBonusArmor + " Chal" + discountNote + ")", 4500);
                GuardBanter(g, "Lv." + c.Level + "! " + PickBanter(BanterLevelUpLines), "GENERIC_CHEER");
                AdjustGuardLoyalty(g, loyaltyDeltaLevelUp, false);
            }
        }

        private void PenalizeGuardXp(GuardContact c, int penalty) {
            if (!enableLevels || c == null || penalty <= 0) return;
            c.XP = Math.Max(0, c.XP - penalty);
        }

        private void UpdateGuardProgression(double deltaMs) {
            if (!enableLevels || activeGuards.Count == 0) {
                killScanElapsedMs = 0.0;
                return;
            }

            bool anyCombat = false;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;

                // XP pasiva minima por minuto de servicio activo
                if (xpPerMinuteService > 0) {
                    g.ServiceXpMs += deltaMs;
                    if (g.ServiceXpMs >= 60000.0) {
                        g.ServiceXpMs -= 60000.0;
                        AwardGuardXp(g, xpPerMinuteService);
                    }
                }

                // XP por combate activo (cada 15s en tiroteo o pelea melee real)
                bool inCombat = false;
                try { inCombat = g.Ped.isInCombat || g.Ped.isShooting || g.Ped.isInMeleeCombat || g.MeleeTaskAssigned; } catch { }
                if (inCombat) {
                    anyCombat = true;
                    if (xpPerCombatInterval > 0) {
                        g.CombatXpMs += deltaMs;
                        if (g.CombatXpMs >= 15000.0) {
                            g.CombatXpMs -= 15000.0;
                            AwardGuardXp(g, xpPerCombatInterval);
                        }
                    }
                }
            }

            // Deteccion ligera de bajas e incapacitaciones (tiroteo o melee) con cola de 4s tras terminar el combate.
            if (xpPerNearbyKill <= 0) return;
            bool playerCombat = false;
            try { playerCombat = Player.Character.isInCombat || Player.Character.isInMeleeCombat; } catch { }
            if (anyCombat || playerCombat) {
                recentCombatTailMs = 4000.0;
            } else if (recentCombatTailMs > 0.0) {
                recentCombatTailMs = Math.Max(0.0, recentCombatTailMs - deltaMs);
            } else {
                killScanElapsedMs = 0.0;
                return;
            }

            killScanElapsedMs += deltaMs;
            if (killScanElapsedMs < 1000.0) return;
            killScanElapsedMs = 0.0;

            try {
                Ped[] nearby = World.GetPeds(Player.Character.Position, 35.0f);
                if (nearby == null) return;
                for (int i = 0; i < nearby.Length; i++) {
                    Ped p = nearby[i];
                    if (!Exists(p) || p == Player.Character || IsGuardActive(p)) continue;
                    bool isDead = false;
                    bool isInjured = false;
                    try {
                        isDead = p.isDead;
                        if (!isDead) isInjured = p.isInjured;
                    } catch { }
                    if (!isDead && !isInjured) continue;

                    int handle = p.GetHashCode();
                    if (isDead && countedDeadPeds.Contains(handle)) continue;
                    if (isInjured && (countedKnockdownPeds.Contains(handle) || countedDeadPeds.Contains(handle))) continue;

                    // Atribucion exacta e independiente: comprobar primero que guardia le hizo dano o lo derribo en melee.
                    GuardEntry bestGuard = null;
                    float bestDist = 30.0f;
                    Vector3 deadPos = p.Position;
                    for (int gi = 0; gi < activeGuards.Count; gi++) {
                        GuardEntry g = activeGuards[gi];
                        if (!IsGuardAvailable(g)) continue;
                        bool damagedByGuard = false;
                        try {
                            damagedByGuard = GTA.Native.Function.Call<bool>("HAS_CHAR_BEEN_DAMAGED_BY_CHAR", p, g.Ped, false);
                        } catch { }
                        if (!damagedByGuard && g.MeleeTarget != null && IsSamePed(g.MeleeTarget, p)) {
                            damagedByGuard = true;
                        }
                        if (!damagedByGuard) continue;
                        float d = g.Ped.Position.DistanceTo(deadPos);
                        if (d < bestDist) {
                            bestDist = d;
                            bestGuard = g;
                        }
                    }

                    // Si ningun guardia figura directamente como atacante, verificar si es combatiente (ignorar civiles random muertos por Niko).
                    if (bestGuard == null) {
                        bool isCombatant = false;
                        try {
                            PedType pt = p.PedType;
                            if (pt == PedType.Cop || pt == PedType.AlbanianGang || pt == PedType.AngelsOfDeath || pt == PedType.TheLost
                                || pt == PedType.ItalianMafia || pt == PedType.RussianMob || pt == PedType.Gang_RussianGang
                                || pt == PedType.Gang_IrishGang || pt == PedType.Gang_Jamaican || pt == PedType.Gang_AfricanAmerican
                                || pt == PedType.Gang_Korean || pt == PedType.Gang_ChineseJapanese || pt == PedType.Gang_PuertoRican
                                || pt == PedType.Dealer || pt == PedType.Criminal) {
                                isCombatant = true;
                            } else if (p.Weapons.Current != Weapon.Unarmed) {
                                isCombatant = true;
                            }
                        } catch { }

                        bool damagedByPlayer = false;
                        try {
                            damagedByPlayer = GTA.Native.Function.Call<bool>("HAS_CHAR_BEEN_DAMAGED_BY_CHAR", p, Player.Character, false);
                        } catch { }

                        if (isCombatant && !damagedByPlayer) {
                            for (int gi = 0; gi < activeGuards.Count; gi++) {
                                GuardEntry g = activeGuards[gi];
                                if (!IsGuardAvailable(g)) continue;
                                bool gCombat = false;
                                try { gCombat = g.Ped.isInCombat || g.Ped.isShooting || g.Ped.isInMeleeCombat; } catch { }
                                if (!gCombat) continue;
                                float d = g.Ped.Position.DistanceTo(deadPos);
                                if (d < bestDist) {
                                    bestDist = d;
                                    bestGuard = g;
                                }
                            }
                        }
                    }

                    bool alreadyGotKnockdownXp = countedKnockdownPeds.Contains(handle);
                    if (isDead) {
                        countedDeadPeds.Add(handle);
                        if (countedDeadPeds.Count > 120) countedDeadPeds.RemoveRange(0, 60);
                    } else {
                        countedKnockdownPeds.Add(handle);
                        if (countedKnockdownPeds.Count > 120) countedKnockdownPeds.RemoveRange(0, 60);
                    }

                    if (bestGuard != null) {
                        if (isDead) {
                            bestGuard.Contact.Kills++;
                        } else {
                            bestGuard.Contact.Knockdowns++;
                        }
                        if (!alreadyGotKnockdownXp) {
                            AwardGuardXp(bestGuard, xpPerNearbyKill);
                        }
                        if (bestGuard.FloatingDialogueMs <= 0.0) {
                            bool meleeKill = !isDead || (combatStyle == CombatStyleMode.Melee) || bestGuard.MeleeWeaponHidden;
                            if (!meleeKill) {
                                try {
                                    if (!IsFirearmType(bestGuard.Ped.Weapons.CurrentType)) meleeKill = true;
                                } catch { }
                            }
                            string[] killPool = meleeKill ? BanterMeleeKillLines : BanterKillLines;
                            GuardBanter(bestGuard, PickBanter(killPool), "GENERIC_INSULT");
                        }
                    }
                }
            } catch { }
        }

        private void ApplyGroupFormation() {
            if (groupFormation < 0) return;
            try {
                Player.Group.Formation = groupFormation;
                Player.Group.FormationSpacing = Math.Max(0.5f, groupFormationSpacing);
            } catch { }
        }

        private string GetFormationLabel() {
            return groupFormation < 0 ? "Auto" : groupFormation.ToString();
        }

        private void CycleGroupFormation() {
            groupFormation++;
            if (groupFormation > 4) groupFormation = -1;
            ApplyGroupFormation();
            if (groupFormation >= 0) {
                for (int i = 0; i < activeGuards.Count; i++) ApplyTacticToGuard(activeGuards[i], currentTactic);
            }
            ShowMessage("Formacion de equipo: " + GetFormationLabel() + (groupFormation < 0 ? "" : " (espaciado " + groupFormationSpacing + ")"), 2200);
            PersistIniSetting("Equipo", "FormacionEquipo", groupFormation.ToString());
            BuildMenuEntries();
        }

        private void ToggleFireDiscipline() {
            fireDisciplineEnabled = !fireDisciplineEnabled;
            if (!fireDisciplineEnabled && fireDisciplineActive) UpdateFireDiscipline();
            ShowMessage("Disciplina de fuego: " + (fireDisciplineEnabled ? "ON" : "OFF"), 1800);
            PersistIniSetting("Equipo", "DisciplinaDeFuego", fireDisciplineEnabled ? "true" : "false");
            BuildMenuEntries();
        }

        private void ToggleBanter() {
            banterEnabled = !banterEnabled;
            ShowMessage("Comentarios de guardias: " + (banterEnabled ? "ON" : "OFF"), 1800);
            PersistIniSetting("Equipo", "BanterGuardias", banterEnabled ? "true" : "false");
            BuildMenuEntries();
        }


        private bool IsGuardAvailable(GuardEntry g) {
            return g != null && Exists(g.Ped) && !g.Ped.isDead && !g.Downed;
        }

        private bool IsGuardAvailableMedic(GuardEntry g) {
            return IsGuardAvailable(g) && CanDoMedical(g.Contact);
        }

        private List<GuardEntry> GetAvailableMedicsWithMedkits() {
            List<GuardEntry> medics = new List<GuardEntry>();
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (IsGuardAvailableMedic(g) && g.Contact.Medkits > 0) medics.Add(g);
            }
            return medics;
        }

        private void EnsureSelectedGuardValid() {
            CleanupGuards();
            if (activeGuards.Count == 0) { selectedGuardIndex = -1; return; }
            if (selectedGuardIndex < 0 || selectedGuardIndex >= activeGuards.Count) selectedGuardIndex = 0;
            if (!Exists(activeGuards[selectedGuardIndex].Ped) || activeGuards[selectedGuardIndex].Ped.isDead) {
                int start = selectedGuardIndex;
                for (int i = 0; i < activeGuards.Count; i++) {
                    int idx = (start + i + 1) % activeGuards.Count;
                    if (Exists(activeGuards[idx].Ped) && !activeGuards[idx].Ped.isDead) { selectedGuardIndex = idx; return; }
                }
                selectedGuardIndex = -1;
            }
        }

        private GuardEntry GetSelectedGuard() {
            EnsureSelectedGuardValid();
            if (selectedGuardIndex < 0 || selectedGuardIndex >= activeGuards.Count) return null;
            return activeGuards[selectedGuardIndex];
        }

        private void CycleSelectedGuard() {
            CleanupGuards();
            if (activeGuards.Count == 0) {
                selectedGuardIndex = -1;
                ShowMessage("No hay guardias activos para seleccionar.", 2000);
                return;
            }
            EnsureSelectedGuardValid();
            if (selectedGuardIndex < 0) selectedGuardIndex = 0;
            else selectedGuardIndex = (selectedGuardIndex + 1) % activeGuards.Count;
            GuardEntry g = GetSelectedGuard();
            if (g != null) {
                vehSelectHeadHudMs = 3500.0;
                ShowMessage("Seleccionado: " + g.Contact.Name + " (" + g.Contact.RoleName + ")", 1800);
            }
        }

        private void CycleSelectedGuardTactic() {
            GuardEntry g = GetSelectedGuard();
            if (g == null) {
                ShowMessage("No hay guardia seleccionado.", 2000);
                return;
            }
            if (!Exists(g.Ped) || g.Ped.isDead || g.Downed) {
                ShowMessage("El guardia seleccionado no puede recibir ordenes ahora.", 2200);
                return;
            }

            TacticMode next = TacticMode.Follow;
            // Ciclo individual: Follow -> Hold -> Aggressive -> Passive -> Follow
            TacticMode current = g.IndividualHold ? TacticMode.Hold : currentTactic;
            if (current == TacticMode.Follow) next = TacticMode.Hold;
            else if (current == TacticMode.Hold) next = TacticMode.Aggressive;
            else if (current == TacticMode.Aggressive) next = TacticMode.Passive;
            else next = TacticMode.Follow;

            g.IndividualHold = (next == TacticMode.Hold);
            ApplyTacticToGuard(g, next);
            RestoreGlobalGroupSettingsIfNotHold();
            ShowMessage(g.Contact.Name + " -> " + GetTacticLabel(next) + " (individual)", 2200);
        }

        private void RestoreGlobalGroupSettingsIfNotHold() {
            if (currentTactic == TacticMode.Hold) return;
            try { SetGroupFollowNever(false); } catch { }
            try {
                if (currentTactic == TacticMode.Follow) { Player.Group.SeparationRange = 40.0f; Player.Group.FormationSpacing = 2.0f; }
                else if (currentTactic == TacticMode.Aggressive) { Player.Group.SeparationRange = 65.0f; Player.Group.FormationSpacing = 3.0f; }
                else { Player.Group.SeparationRange = 35.0f; Player.Group.FormationSpacing = 2.0f; }
            } catch { }
        }

        private static float ComputeHeadingFromDelta(float dx, float dy) {
            return (float)(Math.Atan2(-dx, dy) * (180.0 / Math.PI));
        }

        private void CycleTactic() {
            CleanupGuards();
            CancelMedicHeal();
            if (currentTactic == TacticMode.Follow) {
                currentTactic = TacticMode.Hold;
            } else if (currentTactic == TacticMode.Hold) {
                currentTactic = TacticMode.Aggressive;
            } else if (currentTactic == TacticMode.Aggressive) {
                currentTactic = TacticMode.Passive;
            } else {
                currentTactic = TacticMode.Follow;
            }

            if (currentTactic == TacticMode.Follow) {
                Player.Group.SeparationRange = 40.0f;
                Player.Group.FormationSpacing = 2.0f;
            } else if (currentTactic == TacticMode.Hold) {
                Player.Group.SeparationRange = 1000.0f;
                Player.Group.FormationSpacing = 4.0f;
            } else if (currentTactic == TacticMode.Aggressive) {
                Player.Group.SeparationRange = 65.0f;
                Player.Group.FormationSpacing = 3.0f;
            } else {
                Player.Group.SeparationRange = 35.0f;
                Player.Group.FormationSpacing = 2.0f;
            }

            for (int i = 0; i < activeGuards.Count; i++) {
                activeGuards[i].IndividualHold = false;
                ApplyTacticToGuard(activeGuards[i], currentTactic);
            }

            if (activeGuards.Count > 0) {
                GuardEntry speaker = GetSelectedGuard() ?? activeGuards[0];
                string[] tLines = BanterFollowLines;
                if (currentTactic == TacticMode.Hold) tLines = BanterHoldLines;
                else if (currentTactic == TacticMode.Aggressive) tLines = BanterAggressiveLines;
                else if (currentTactic == TacticMode.Passive) tLines = BanterPassiveLines;
                GuardBanter(speaker, PickBanter(tLines), "GENERIC_YES");
            }

            ShowMessage("Orden: " + GetTacticLabel(currentTactic) + " (" + activeGuards.Count + " guardias)", 3000);
        }

        private string GetCombatStyleLabel(CombatStyleMode style) {
            if (style == CombatStyleMode.Ranged) return L("A distancia", "Ranged");
            if (style == CombatStyleMode.Melee) return "Melee";
            return L("Ambos", "Both");
        }

        private void CycleCombatStyle() {
            if (combatStyle == CombatStyleMode.Both) {
                combatStyle = CombatStyleMode.Ranged;
            } else if (combatStyle == CombatStyleMode.Ranged) {
                combatStyle = CombatStyleMode.Melee;
            } else {
                combatStyle = CombatStyleMode.Both;
            }

            if (combatStyle == CombatStyleMode.Ranged || combatStyle == CombatStyleMode.Both) {
                ExitMeleeMode();
            } else if (combatStyle == CombatStyleMode.Melee) {
                for (int i = 0; i < activeGuards.Count; i++) {
                    GuardEntry g = activeGuards[i];
                    if (!IsGuardAvailable(g)) continue;
                    if (!g.MeleeWeaponHidden) {
                        SaveGuardArsenalAmmo(g);
                        g.MeleeWeaponHidden = true;
                        g.MeleeTaskAssigned = false;
                        try {
                            g.Ped.BlockWeaponSwitching = true;
                            g.Ped.Weapons.RemoveAll();
                        } catch { }
                        EquipMeleeLoadout(g);
                    }
                }
            }

            string label = GetCombatStyleLabel(combatStyle);
            ShowMessage("Estilo de combate: " + label + " (" + activeGuards.Count + " guardias)", 2800);
            if (activeGuards.Count > 0) {
                GuardEntry speaker = GetSelectedGuard() ?? activeGuards[0];
                if (IsGuardAvailable(speaker)) {
                    string line = (combatStyle == CombatStyleMode.Melee)
                        ? "A punos y cuerpo a cuerpo, jefe."
                        : (combatStyle == CombatStyleMode.Ranged ? "Solo fuego a distancia, entendido." : "Combate mixto, como haga falta.");
                    GuardBanter(speaker, line, "GENERIC_YES");
                }
            }
        }

        private void UpdateMeleeCombat(double deltaMs) {
            bool playerInMelee = false;
            try {
                playerInMelee = Player.Character.isInMeleeCombat;
            } catch {
                playerInMelee = false;
            }
            playerMeleeActive = playerInMelee;

            // Escaneo cada 250 ms para no saturar el script con World.GetPeds cada frame.
            meleeScanMs += deltaMs;
            if (meleeScanMs < 250.0) return;
            meleeScanMs = 0.0;

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!Exists(g.Ped) || g.Ped.isDead || g.Downed || g.EscortState != EscortVehState.None || g.ScavengeActive) continue;

                if (combatStyle == CombatStyleMode.Ranged) {
                    if (g.MeleeWeaponHidden) ExitGuardMelee(g);
                    continue;
                }

                if (combatStyle == CombatStyleMode.Melee) {
                    if (!g.MeleeWeaponHidden) {
                        SaveGuardArsenalAmmo(g);
                        g.MeleeWeaponHidden = true;
                        g.MeleeTaskAssigned = false;
                        try {
                            g.Ped.BlockWeaponSwitching = true;
                            g.Ped.Weapons.RemoveAll();
                        } catch { }
                        EquipMeleeLoadout(g);
                    }
                    Ped meleeTarget = FindHostilePedNear(g.Ped.Position, 16.0f, false);
                    if (meleeTarget == null) meleeTarget = FindHostilePedNear(Player.Character.Position, 16.0f, true);
                    if (meleeTarget != null) {
                        UpdateGuardMelee(g, meleeTarget);
                    } else {
                        // Mantener arma melee equipada sin devolver armas de fuego.
                        g.MeleeTarget = null;
                        g.MeleeTaskAssigned = false;
                        try {
                            g.Ped.BlockPermanentEvents = false;
                            if (IsFirearmType(g.Ped.Weapons.CurrentType)) {
                                g.Ped.Weapons.RemoveAll();
                                EquipMeleeLoadout(g);
                            }
                        } catch { }
                    }
                    continue;
                }

                Ped target = FindMeleeTargetForGuard(g, playerInMelee);
                if (target != null) {
                    UpdateGuardMelee(g, target);
                } else {
                    ExitGuardMelee(g);
                }
            }
        }

        private Ped FindMeleeTargetForGuard(GuardEntry g, bool playerInMelee) {
            Ped target = null;
            try {
                Ped near = FindHostilePedNear(g.Ped.Position, 12.0f, false);
                if (near != null && !IsArmedWithGun(near)) target = near;
            } catch {
            }

            if (target == null && playerInMelee) {
                try {
                    Ped t = FindHostilePedNear(Player.Character.Position, 12.0f, true);
                    if (t != null && !IsArmedWithGun(t)) target = t;
                } catch {
                }
            }

            // No pelear a melee si hay un enemigo armado cerca: prioriza sobrevivir.
            if (target != null && FindArmedHostileNear(g.Ped.Position, 25.0f) != null) return null;
            return target;
        }

        private Ped FindArmedHostileNear(Vector3 origin, float radius) {
            try {
                Ped[] nearby = World.GetPeds(origin, radius);
                if (nearby == null) return null;
                for (int i = 0; i < nearby.Length; i++) {
                    Ped p = nearby[i];
                    if (!IsHostileCandidate(p)) continue;
                    if (IsArmedWithGun(p)) return p;
                }
            } catch {
            }
            return null;
        }

        private void EquipMeleeLoadout(GuardEntry g) {
            try {
                if (IsEquippableWeapon(g.Contact.MeleeWeapon)) {
                    GiveWeaponWithAmmo(g.Ped, g.Contact.MeleeWeapon, true, 1);
                } else {
                    g.Ped.Weapons.Select(Weapon.Unarmed);
                }
            } catch {
            }
        }

        private void UpdateGuardMelee(GuardEntry g, Ped target) {
            bool entering = !g.MeleeWeaponHidden;
            if (entering) {
                SaveGuardArsenalAmmo(g);
                g.MeleeWeaponHidden = true;
                g.MeleeTaskAssigned = false;
                try {
                    g.Ped.BlockWeaponSwitching = true;
                    g.Ped.BlockPermanentEvents = true;
                    g.Ped.Weapons.RemoveAll();
                } catch {
                }
                EquipMeleeLoadout(g);
                if (g.FloatingDialogueMs <= 0.0) {
                    GuardBanter(g, PickBanter(BanterMeleeCombatLines), "GENERIC_INSULT");
                }
            } else {
                // Evitar que reaparezca un arma de fuego mientras esta en melee.
                try {
                    Weapon current = g.Ped.Weapons.CurrentType;
                    if (IsFirearmType(current)) {
                        g.Ped.Weapons.RemoveAll();
                        EquipMeleeLoadout(g);
                    }
                } catch {
                }
            }

            bool currentTargetGone = g.MeleeTarget != null && (!Exists(g.MeleeTarget) || g.MeleeTarget.isDead);
            bool targetChanged = false;
            if (g.MeleeTarget == null && target != null) {
                targetChanged = true;
            } else if (g.MeleeTarget != null && target != null) {
                targetChanged = !IsSamePed(g.MeleeTarget, target);
            } else if (g.MeleeTarget != null && target == null) {
                targetChanged = true;
            }

            if (entering || !g.MeleeTaskAssigned || currentTargetGone || targetChanged) {
                g.MeleeTarget = target;
                g.MeleeTaskAssigned = true;
                try { g.Ped.Task.ClearAll(); } catch { }
                try {
                    g.Ped.Task.FightAgainst(target);
                } catch {
                    try { g.Ped.Task.FightAgainstHatedTargets(10.0f); } catch { }
                }
            }
        }

        private void ExitGuardMelee(GuardEntry g) {
            if (g == null || !g.MeleeWeaponHidden || !Exists(g.Ped)) return;
            try {
                g.Ped.BlockWeaponSwitching = false;
                g.Ped.BlockPermanentEvents = false;
            } catch {
            }
            GiveGuardArsenal(g.Ped, g.Contact, true);
            g.MeleeTarget = null;
            g.MeleeTaskAssigned = false;
            g.MeleeWeaponHidden = false;
            ApplyTacticToGuard(g, currentTactic);
        }

        private void ExitMeleeMode() {
            playerMeleeActive = false;
            for (int i = 0; i < activeGuards.Count; i++) {
                ExitGuardMelee(activeGuards[i]);
            }
        }

        private Ped FindHostilePedNear(Vector3 origin, float radius, bool preferTargeted) {
            if (preferTargeted) {
                try {
                    Ped targeted = Player.GetTargetedPed();
                    if (IsHostileCandidate(targeted) && targeted.Position.DistanceTo(origin) <= Math.Max(radius, 15.0f)) {
                        return targeted;
                    }
                } catch {
                }
            }

            Ped[] nearby = null;
            try {
                nearby = World.GetPeds(origin, radius);
            } catch {
                return null;
            }
            if (nearby == null) return null;

            Ped best = null;
            float bestDist = radius + 0.01f;
            for (int i = 0; i < nearby.Length; i++) {
                Ped p = nearby[i];
                if (!IsHostileCandidate(p)) continue;
                float d = p.Position.DistanceTo(origin);
                if (d < bestDist) {
                    bestDist = d;
                    best = p;
                }
            }
            return best;
        }

        private bool IsHostileCandidate(Ped p) {
            if (!Exists(p) || p.isDead) return false;
            try {
                if (p.Equals(Player.Character)) return false;
            } catch {
                return false;
            }
            if (IsGuardActive(p)) return false;
            try {
                if (Player.Group.isMember(p)) return false;
            } catch {
            }
            try {
                if (p.RelationshipGroup == RelationshipGroup.Player) return false;
            } catch {
            }
            try {
                if (p.isInCombat) return true;
            } catch { }
            try {
                if (p.isShooting) return true;
            } catch { }
            try {
                if (p.isInMeleeCombat) return true;
            } catch { }
            return false;
        }

        private void UpdateDefensiveMode(double deltaMs) {
            bool anyHold = (currentTactic == TacticMode.Hold);
            if (!anyHold) {
                for (int i = 0; i < activeGuards.Count; i++) {
                    if (activeGuards[i].IndividualHold) { anyHold = true; break; }
                }
            }
            if (!anyHold) {
                defensiveRefreshElapsedMs = 0.0;
                return;
            }

            defensiveRefreshElapsedMs += deltaMs;
            bool refresh = defensiveRefreshElapsedMs >= 1200.0;
            if (refresh) {
                defensiveRefreshElapsedMs = 0.0;
            }

            if (currentTactic == TacticMode.Hold) {
                try {
                    SetGroupFollowNever(true);
                    Player.Group.SeparationRange = 1000.0f;
                } catch {
                }
            }

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!Exists(g.Ped) || g.Ped.isDead || g.Downed || g.EscortState != EscortVehState.None || g.ScavengeActive) continue;
                bool hold = (currentTactic == TacticMode.Hold) || g.IndividualHold;
                if (!hold) continue;

                try {
                    // Mientras este en Defender (global o individual), sacarlo temporalmente de Player.Group
                    // para que la IA de grupo de GTA IV nunca lo haga correr hacia Niko al terminar una animacion.
                    if (Player.Group.isMember(g.Ped)) {
                        Player.Group.RemoveMember(g.Ped);
                    }
                } catch {
                }

                if (g.HoldPosition == Vector3.Zero) {
                    g.HoldPosition = g.Ped.Position;
                }

                try {
                    g.Ped.SetDefensiveArea(g.HoldPosition, 15.0f);
                    if (refresh) {
                        OrderDefensiveCover(g);
                    }
                } catch {
                }
            }
        }

        private void StopHoldIdleAnim(GuardEntry g) {
            if (g == null) return;
            bool wasIdle = g.HoldIdleAnimActive;
            g.HoldIdleAnimActive = false;
            g.HoldIdleTimerMs = 0.0;
            g.HoldIdleNextChangeMs = 0.0;
            if (!wasIdle || !Exists(g.Ped) || g.Ped.isDead) return;
            try {
                if (!g.Ped.isInVehicle()) {
                    g.Ped.Task.ClearAll();
                }
                if (combatStyle != CombatStyleMode.Melee && !g.MeleeWeaponHidden && IsEquippableWeapon(g.Contact.PrimaryWeapon)) {
                    g.Ped.Weapons.Select(g.Contact.PrimaryWeapon);
                }
            } catch { }
        }

        private bool TryFindNearbyWallOrCarHeading(Vector3 origin, out float faceAwayHeading) {
            faceAwayHeading = 0.0f;
            // 1) Coche aparcado muy cerca (<= 2.2m)
            try {
                Vehicle nearVeh = World.GetClosestVehicle(origin, 2.2f);
                if (nearVeh != null && Exists(nearVeh) && nearVeh.Speed < 0.4f) {
                    Vector3 away = origin - nearVeh.Position;
                    if (away.Length() > 0.1f) {
                        faceAwayHeading = ComputeHeadingFromDelta(away.X, away.Y);
                        return true;
                    }
                }
            } catch { }

            // 2) Pared o columna real a <= 1.35m usando IS_LINE_OF_SIGHT_CLEAR en 8 direcciones a altura del pecho.
            try {
                float z = origin.Z + 0.45f;
                for (int k = 0; k < 8; k++) {
                    double angle = k * (Math.PI / 4.0);
                    float dx = (float)Math.Cos(angle);
                    float dy = (float)Math.Sin(angle);
                    bool wallDirClear = GTA.Native.Function.Call<bool>(
                        "IS_LINE_OF_SIGHT_CLEAR",
                        origin.X, origin.Y, z,
                        origin.X + dx * 1.35f, origin.Y + dy * 1.35f, z,
                        true, true, false, true, false);
                    if (wallDirClear) continue;

                    // Comprobar que el lado opuesto esta despejado para no recostarse contra nada raro.
                    bool frontDirClear = GTA.Native.Function.Call<bool>(
                        "IS_LINE_OF_SIGHT_CLEAR",
                        origin.X, origin.Y, z,
                        origin.X - dx * 1.35f, origin.Y - dy * 1.35f, z,
                        true, false, false, false, false);
                    if (!frontDirClear) continue;

                    // Mirar en direccion opuesta a la pared (-dx, -dy) -> espalda apoyada en la pared.
                    faceAwayHeading = ComputeHeadingFromDelta(-dx, -dy);
                    return true;
                }
            } catch { }

            return false;
        }

        private void StartHoldIdleAnim(GuardEntry g) {
            if (g == null || !Exists(g.Ped) || g.Ped.isDead || g.Ped.isInVehicle()) return;
            g.HoldIdleAnimActive = true;
            g.HoldIdleNextChangeMs = 14000.0 + rng.Next(12000);

            // Solo recostarse si hay una pared, columna o coche aparcado real justo al lado.
            float leanHeading;
            bool canLean = TryFindNearbyWallOrCarHeading(g.Ped.Position, out leanHeading);

            int choice = rng.Next(canLean ? 4 : 3); // 0 telefono, 1 fumar, 2 postura relajada de pie, 3 recostado (pared/columna/coche)
            if (canLean && rng.Next(100) < 45) choice = 3; // Priorizar recostarse cuando realmente esta junto a pared/coche.
            try {
                g.Ped.Task.ClearAll();
                if (choice == 0) {
                    // Usar telefono movil (prop real de GTA IV)
                    g.Ped.Weapons.Select(Weapon.Unarmed);
                    g.Ped.Task.UseMobilePhone(14000);
                } else if (choice == 1) {
                    // Fumar / liar cigarro (natural de pie en cualquier sitio)
                    g.Ped.Weapons.Select(Weapon.Unarmed);
                    if (medicAnimSet == null) {
                        medicAnimSet = new AnimationSet(string.IsNullOrEmpty(animMedicSetName) ? "amb@smoking_spliff" : animMedicSetName);
                    }
                    string clip = string.IsNullOrEmpty(animMedicClipName) ? "create_spliff" : animMedicClipName;
                    g.Ped.Task.PlayAnimation(medicAnimSet, clip, 4.0f, AnimationFlags.Unknown05);
                } else if (choice == 2) {
                    // Postura relajada de pie (nunca recostado en el aire)
                    g.Ped.Weapons.Select(Weapon.Unarmed);
                    if (patientAnimSet == null) {
                        patientAnimSet = new AnimationSet(string.IsNullOrEmpty(animPatientSetName) ? "amb@drugd_def" : animPatientSetName);
                    }
                    string rClip = string.IsNullOrEmpty(animPatientClipName) ? "DrugD_Default" : animPatientClipName;
                    g.Ped.Task.PlayAnimation(patientAnimSet, rClip, 4.0f, AnimationFlags.Unknown05);
                } else {
                    // Recostarse con la espalda apoyada en la pared/columna/coche detectado
                    g.Ped.Weapons.Select(Weapon.Unarmed);
                    try { g.Ped.Heading = leanHeading; } catch { }
                    if (leanAnimSet == null) leanAnimSet = new AnimationSet("amb@lean_idles");
                    g.Ped.Task.PlayAnimation(leanAnimSet, "lean_idle_a", 4.0f, AnimationFlags.Unknown05);
                }
            } catch {
                try { g.Ped.Task.GuardCurrentPosition(); } catch { }
            }
        }

        private void OrderDefensiveCover(GuardEntry g) {
            if (!Exists(g.Ped)) return;
            if (ammoAnimGuard == g) return;
            try {
                bool inCombat = false;
                try { inCombat = g.Ped.isInCombat || Player.Character.isInCombat; } catch { }
                Ped hostile = FindHostilePedNear(g.Ped.Position, 30.0f, false);
                if (hostile == null) {
                    hostile = FindHostilePedNear(Player.Character.Position, 20.0f, false);
                }
                if (hostile != null || inCombat) {
                    StopHoldIdleAnim(g);
                    if (hostile != null) {
                        // Defender: mantiene posicion pero responde a amenazas cercanas (quien te ataque o los ataque).
                        g.Ped.Task.ClearAll();
                        g.Ped.Task.FightAgainst(hostile, 10000);
                    }
                } else if (!g.Ped.isInVehicle() && healStage == HealStage.None && reviveStage == 0) {
                    // Si alguien lo empujo o se alejo de su punto de defensa, volver a HoldPosition antes de animar.
                    float distFromHold = (g.HoldPosition != Vector3.Zero) ? g.Ped.Position.DistanceTo(g.HoldPosition) : 0.0f;
                    if (distFromHold > 1.8f && distFromHold < 25.0f) {
                        g.HoldIdleAnimActive = false;
                        g.HoldIdleTimerMs = 0.0;
                        try {
                            g.Ped.Task.ClearAll();
                            g.Ped.Task.GoTo(g.HoldPosition);
                        } catch { }
                        return;
                    }

                    // Sin combate en modo Defender: alternar animaciones ambientales en su punto asignado.
                    if (!g.HoldIdleAnimActive) {
                        g.HoldIdleTimerMs += 1200.0;
                        if (g.HoldIdleTimerMs >= 3600.0) {
                            StartHoldIdleAnim(g);
                        } else {
                            g.Ped.Task.GuardCurrentPosition();
                        }
                    } else {
                        g.HoldIdleNextChangeMs -= 1200.0;
                        if (g.HoldIdleNextChangeMs <= 0.0) {
                            StartHoldIdleAnim(g);
                        }
                    }
                } else {
                    StopHoldIdleAnim(g);
                    g.Ped.Task.GuardCurrentPosition();
                }
            } catch {
            }
        }

        private void SetGroupFollowNever(bool never) {
            try {
                GTA.Native.Function.Call("SET_PLAYER_GROUP_TO_FOLLOW_NEVER", 0, never);
            } catch {
            }
        }

        private void ApplyTacticToGuard(GuardEntry g, TacticMode mode) {
            if (!Exists(g.Ped)) return;
            if (g.DrivingToWaypoint) return;
            if (g.ScavengeActive) {
                if (mode == TacticMode.Hold || mode == TacticMode.Passive) {
                    CancelGuardScavenge(g, 1500.0, false);
                } else {
                    return;
                }
            }
            if (g.EscortState != EscortVehState.None) {
                if (mode == TacticMode.Hold) {
                    CancelGuardEscort(g, true, false);
                } else {
                    return;
                }
            }
            if (mode != TacticMode.Hold) {
                StopHoldIdleAnim(g);
            }
            try {
                if (g.Blip != null && g.Blip.Exists()) {
                    g.Blip.Color = GetBlipColorForGuard(g.Contact, mode);
                }
            } catch {
            }

            if (g.RangedNoGunHoldActive) {
                try {
                    if (mode == TacticMode.Hold) {
                        g.HoldPosition = g.Ped.Position;
                    }
                    g.Ped.Weapons.Select(Weapon.Unarmed);
                    g.Ped.BlockPermanentEvents = true;
                    g.Ped.Task.ClearAll();
                } catch { }
                return;
            }

            try {
                if (mode == TacticMode.Follow) {
                    if (!Player.Group.isMember(g.Ped)) {
                        Player.Group.AddMember(g.Ped, true);
                    }
                    SetGroupFollowNever(false);
                    Player.Group.SeparationRange = 40.0f;
                    ApplyGroupFormation();
                    g.Ped.BlockPermanentEvents = false;
                    g.Ped.Task.ClearAll();
                    try {
                        GTA.Native.Function.Call("SET_CHAR_WILL_USE_COVER", g.Ped, false);
                    } catch {
                    }
                } else if (mode == TacticMode.Hold) {
                    // Mantener al guardia en el grupo evita que el jugador pueda apuntarlo/agarrarlo.
                    if (!Player.Group.isMember(g.Ped)) {
                        Player.Group.AddMember(g.Ped, true);
                    }
                    SetGroupFollowNever(true);
                    Player.Group.SeparationRange = 1000.0f;
                    g.HoldPosition = g.Ped.Position;
                    g.Ped.BlockPermanentEvents = false;
                    g.Ped.Task.ClearAll();
                    g.Ped.SetDefensiveArea(g.HoldPosition, 15.0f);
                    try {
                        GTA.Native.Function.Call("SET_CHAR_WILL_USE_COVER", g.Ped, true);
                    } catch {
                    }
                    g.Ped.Task.GuardCurrentPosition();
                    OrderDefensiveCover(g);
                } else if (mode == TacticMode.Aggressive) {
                    if (!Player.Group.isMember(g.Ped)) {
                        Player.Group.AddMember(g.Ped, true);
                    }
                    SetGroupFollowNever(false);
                    Player.Group.SeparationRange = 65.0f;
                    g.Ped.BlockPermanentEvents = false;
                    g.Ped.Task.ClearAll();
                    g.Ped.Task.FightAgainstHatedTargets(50.0f);
                    try {
                        GTA.Native.Function.Call("SET_CHAR_WILL_USE_COVER", g.Ped, false);
                    } catch {
                    }
                } else {
                    // Pasivo/Discreto: siguen al jugador pero no inician peleas.
                    if (!Player.Group.isMember(g.Ped)) {
                        Player.Group.AddMember(g.Ped, true);
                    }
                    SetGroupFollowNever(false);
                    Player.Group.SeparationRange = 35.0f;
                    g.Ped.BlockPermanentEvents = true;
                    g.Ped.Task.ClearAll();
                    try {
                        GTA.Native.Function.Call("SET_CHAR_WILL_USE_COVER", g.Ped, false);
                    } catch {
                    }
                }
            } catch {
            }
        }

        private int CountGuardsNeedingAmmo() {
            if (!enableLimitedAmmo) return 0;
            int n = 0;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;
                bool needsPrimary = IsEquippableWeapon(g.Contact.PrimaryWeapon) && g.Contact.Ammo < ammoMax;
                bool needsSecondary = IsEquippableWeapon(g.Contact.SecondaryWeapon) && g.Contact.SecondaryAmmo < ammoMax;
                if (needsPrimary || needsSecondary) n++;
            }
            return n;
        }

        private int CountMissingMedkits() {
            int missing = 0;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!CanDoMedical(g.Contact)) continue;
                if (g.Contact.MaxMedkits > g.Contact.Medkits) missing += (g.Contact.MaxMedkits - g.Contact.Medkits);
            }
            return missing;
        }

        private int GetAmmoPackCostForWeapon(Weapon w) {
            if (w == Weapon.Handgun_Glock) return ammoCostPistol;
            if (w == Weapon.Handgun_DesertEagle) return ammoCostDeagle;
            if (w == Weapon.SMG_Uzi || w == Weapon.SMG_MP5) return ammoCostSMG;
            if (w == Weapon.Shotgun_Basic || w == Weapon.Shotgun_Baretta) return ammoCostShotgun;
            if (w == Weapon.Rifle_AK47) return ammoCostAK47;
            if (w == Weapon.Rifle_M4) return ammoCostM4;
            return costAmmoPack;
        }

        private int GetTotalAmmoPackCost() {
            if (!enableLimitedAmmo) return 0;
            int total = 0;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;
                bool needsPrimary = IsEquippableWeapon(g.Contact.PrimaryWeapon) && g.Contact.Ammo < ammoMax;
                bool needsSecondary = IsEquippableWeapon(g.Contact.SecondaryWeapon) && g.Contact.SecondaryAmmo < ammoMax;
                if (needsPrimary || needsSecondary) total += GetAmmoPackCostForWeapon(g.Contact.PrimaryWeapon);
            }
            return total;
        }

        private void TryBuyAmmo() {
            CleanupGuards();
            if (playerMeleeActive) {
                ShowMessage("Termina la pelea cuerpo a cuerpo antes de comprar municion.", 3000);
                return;
            }
            if (!enableLimitedAmmo) {
                ShowMessage("La municion limitada esta desactivada en el INI.", 3000);
                return;
            }
            if (activeGuards.Count == 0) {
                ShowMessage("No tienes guardaespaldas a los que recargar.", 2500);
                return;
            }

            SyncActiveContacts();
            List<GuardEntry> needy = new List<GuardEntry>();
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                bool needsPrimary = IsEquippableWeapon(g.Contact.PrimaryWeapon) && g.Contact.Ammo < GetMaxAmmoForWeapon(g.Contact.PrimaryWeapon);
                bool needsSecondary = IsEquippableWeapon(g.Contact.SecondaryWeapon) && g.Contact.SecondaryAmmo < GetMaxAmmoForWeapon(g.Contact.SecondaryWeapon);
                if (needsPrimary || needsSecondary) {
                    needy.Add(g);
                }
            }

            if (needy.Count == 0) {
                ShowMessage("Todo el equipo tiene la municion llena.", 3000);
                return;
            }

            int totalCost = 0;
            for (int i = 0; i < needy.Count; i++) totalCost += GetAmmoPackCostForWeapon(needy[i].Contact.PrimaryWeapon);
            if (!CanAfford(totalCost)) return;

            Player.Money -= totalCost;
            for (int i = 0; i < needy.Count; i++) {
                GuardContact c = needy[i].Contact;
                c.Ammo = ClampInt(c.Ammo + GetPackAmmoForWeapon(c.PrimaryWeapon), 0, GetMaxAmmoForWeapon(c.PrimaryWeapon));
                c.SecondaryAmmo = ClampInt(c.SecondaryAmmo + GetPackAmmoForWeapon(c.SecondaryWeapon), 0, GetMaxAmmoForWeapon(c.SecondaryWeapon));
                GuardWeapon packPrimary = FindArsenalWeapon(c, c.PrimaryWeapon);
                if (packPrimary != null) packPrimary.Ammo = c.Ammo;
                GuardWeapon packSecondary = FindArsenalWeapon(c, c.SecondaryWeapon);
                if (packSecondary != null) packSecondary.Ammo = c.SecondaryAmmo;
                ApplyWeaponAmmo(needy[i].Ped, c.PrimaryWeapon, c.Ammo);
                ApplyWeaponAmmo(needy[i].Ped, c.SecondaryWeapon, c.SecondaryAmmo);
            }
            SaveRosterIfEnabled();
            ShowMessage("Municion repuesta a " + needy.Count + " guardia(s) (-$" + totalCost + ").", 3500);
        }

        private void TryShareAmmo() {
            CleanupGuards();
            if (playerMeleeActive) {
                ShowMessage("Termina la pelea cuerpo a cuerpo antes de ceder municion.", 3000);
                return;
            }
            if (!enableLimitedAmmo) {
                ShowMessage("La municion limitada esta desactivada en el INI.", 3000);
                return;
            }
            if (activeGuards.Count == 0) {
                ShowMessage("No tienes guardaespaldas activos a los que ceder municion.", 2500);
                return;
            }

            Weapon weapon = Weapon.Unarmed;
            try {
                weapon = Player.Character.Weapons.CurrentType;
            } catch {
            }
            if (!IsAmmoWeapon(weapon)) {
                ShowMessage("Equipa un arma que use municion para ceder balas.", 3000);
                return;
            }

            GTA.value.Weapon playerSlot = null;
            try {
                playerSlot = Player.Character.Weapons.FromType(weapon);
            } catch {
            }
            if (playerSlot == null || !playerSlot.isPresent) {
                ShowMessage("No tienes esa arma equipada.", 3000);
                return;
            }

            int playerAmmo = Math.Max(0, playerSlot.Ammo);
            if (playerAmmo <= 0) {
                ShowMessage("No te queda municion de " + GetShortWeaponName(weapon) + ".", 3000);
                return;
            }

            int requested = ammoShareMax;
            if (requested < 1) {
                ShowMessage("La cantidad de balas a ceder esta desactivada en el INI.", 3000);
                return;
            }

            GuardEntry g = GetSelectedGuard();
            if (g == null) {
                if (activeGuards.Count == 1) {
                    selectedGuardIndex = 0;
                    g = activeGuards[0];
                } else {
                    ShowMessage("Selecciona primero al companero con " + keySelectGuard + " para cederle municion.", 3200);
                    return;
                }
            }
            if (!IsGuardAvailable(g)) {
                ShowMessage("No puedes ceder municion a " + g.Contact.Name + " en este momento.", 3000);
                return;
            }

            int guardAmmo = ReadWeaponAmmoRaw(g.Ped, weapon);
            if (guardAmmo < 0) {
                ShowMessage(g.Contact.Name + " no tiene " + GetShortWeaponName(weapon) + ". Cambia de companero con " + keySelectGuard + " o dale el arma en Equipo > Arsenal.", 3800);
                return;
            }

            int currentAmmo = guardAmmo;
            int capacity = Math.Max(0, GetMaxAmmoForWeapon(weapon) - currentAmmo);
            int give = Math.Min(requested, Math.Min(capacity, playerAmmo));
            if (give <= 0) {
                ShowMessage(g.Contact.Name + " ya tiene la municion llena.", 3000);
                return;
            }

            try {
                playerSlot.Ammo = playerAmmo - give;
            } catch {
                ShowMessage("No se pudo descontar la municion del jugador.", 3000);
                return;
            }

            int finalAmmo = currentAmmo + give;
            ApplyWeaponAmmo(g.Ped, weapon, finalAmmo);

            GuardWeapon shared = FindArsenalWeapon(g.Contact, weapon);
            if (shared != null) shared.Ammo = finalAmmo;
            if (g.Contact.PrimaryWeapon == weapon) {
                g.Contact.Ammo = finalAmmo;
            }
            if (g.Contact.SecondaryWeapon == weapon) {
                g.Contact.SecondaryAmmo = finalAmmo;
            }

            // Animacion de entrega: guarda armas 1.6s para que la postura de disparo no bloquee la animacion.
            PlayAmmoTransferAnim(g, weapon);
            AdjustGuardLoyalty(g, loyaltyDeltaAmmo, false);
            GuardBanter(g, PickBanter(BanterAmmoLines), "GENERIC_THANKS");

            SaveRosterIfEnabled();
            ShowMessage("Cediste " + give + " balas de " + GetShortWeaponName(weapon) + " a " + g.Contact.Name + " | Te quedan " + (playerAmmo - give) + ".", 4200);
        }

        private void PlayAmmoTransferAnim(GuardEntry g, Weapon sharedWeapon) {
            if (g == null || !Exists(g.Ped) || g.Ped.isDead) return;
            if (g.Ped.isInVehicle() || Player.Character.isInVehicle()) return;

            // Si habia una animacion previa activa, cerrarla limpiamente antes de iniciar esta.
            if (ammoAnimRemainingMs > 0.0 || ammoAnimGuard != null) {
                FinishAmmoTransferAnimationNow();
            }

            StopHoldIdleAnim(g);
            ammoAnimPlayerWeapon = sharedWeapon;
            try { ammoAnimGuardWeapon = g.Ped.Weapons.CurrentType; } catch { ammoAnimGuardWeapon = g.Contact.PrimaryWeapon; }

            // Evitar que otros companeros cercanos del grupo imiten a Niko guardando su arma al mismo tiempo.
            ReleaseAmmoAnimLockedBystanders();
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry other = activeGuards[i];
                if (other == null || other == g || !Exists(other.Ped) || other.Ped.isDead) continue;
                try {
                    other.Ped.BlockWeaponSwitching = true;
                    ammoAnimLockedBystanders.Add(other);
                } catch { }
            }

            string giverSetName = string.IsNullOrEmpty(animGiveSetName) ? "amb@atm" : animGiveSetName;
            string giverClip = string.IsNullOrEmpty(animGiveClipName) ? "m_putwalletaway_pocket" : animGiveClipName;

            try {
                GTA.Native.Function.Call("REQUEST_ANIMS", giverSetName);
            } catch { }

            try {
                if (giveAnimSet == null) giveAnimSet = new AnimationSet(giverSetName);
            } catch {
                giveAnimSet = null;
            }

            try {
                // Guardar brevemente el arma de Niko, orientarlo hacia el guardia seleccionado y hacer gesto de entrega.
                Player.Character.Weapons.Select(Weapon.Unarmed);
                try {
                    Vector3 toGuard = g.Ped.Position - Player.Character.Position;
                    if (toGuard.Length() > 0.1f) {
                        Player.Character.Heading = ComputeHeadingFromDelta(toGuard.X, toGuard.Y);
                    }
                } catch { }
                if (giveAnimSet != null) {
                    Player.Character.Task.PlayAnimation(giveAnimSet, giverClip, 4.0f, upperBodyAnimFlags);
                }
            } catch { }

            try {
                // Solo el guardia seleccionado guarda brevemente su arma, se orienta hacia Niko y ejecuta la animacion.
                g.Ped.BlockPermanentEvents = true;
                g.Ped.Task.ClearAll();
                g.Ped.Weapons.Select(Weapon.Unarmed);
                try {
                    Vector3 toPlayer = Player.Character.Position - g.Ped.Position;
                    if (toPlayer.Length() > 0.1f) {
                        g.Ped.Heading = ComputeHeadingFromDelta(toPlayer.X, toPlayer.Y);
                    }
                } catch { }
                if (giveAnimSet != null) {
                    g.Ped.Task.PlayAnimation(giveAnimSet, giverClip, 4.0f, upperBodyAnimFlags);
                }
                ammoAnimGuard = g;
                ammoAnimRemainingMs = 1800.0;
            } catch {
                ReleaseAmmoAnimLockedBystanders();
                ammoAnimGuard = null;
                ammoAnimRemainingMs = 0.0;
            }
        }

        private void DismissAllGuards() {
            CleanupGuards();
            CancelMedicHeal();
            if (activeGuards.Count == 0) {
                ShowMessage("No tienes guardaespaldas que despedir.", 2500);
                return;
            }

            SyncActiveContacts();
            int count = activeGuards.Count;
            for (int i = activeGuards.Count - 1; i >= 0; i--) {
                ReleaseGuardPed(activeGuards[i]);
            }
            activeGuards.Clear();
            SaveRosterIfEnabled();

            if (enablePersistence) {
                ShowMessage(count + " guardia(s) en reserva. Usa " + keyCall + " o " + keyMenu + " > Agenda para llamarlos.", 3500);
            } else {
                ShowMessage("Has despedido a " + count + " guardaespaldas.", 3000);
            }
        }

        private void DismissClosestGuard() {
            CleanupGuards();
            if (activeGuards.Count == 0) {
                ShowMessage("No tienes guardaespaldas que despedir.", 2500);
                return;
            }

            EnsureSelectedGuardValid();
            if (selectedGuardIndex >= 0 && selectedGuardIndex < activeGuards.Count) {
                DismissSpecificGuard(selectedGuardIndex);
                return;
            }

            int bestIdx = -1;
            float bestDist = float.MaxValue;
            Vector3 playerPos = Player.Character.Position;
            for (int i = 0; i < activeGuards.Count; i++) {
                float d = activeGuards[i].Ped.Position.DistanceTo(playerPos);
                if (d < bestDist) {
                    bestDist = d;
                    bestIdx = i;
                }
            }

            if (bestIdx >= 0) {
                DismissSpecificGuard(bestIdx);
            }
        }

        private void DismissSpecificGuard(int index) {
            CleanupGuards();
            if (index < 0 || index >= activeGuards.Count) {
                ShowMessage("Ese guardia ya no esta activo.", 2500);
                return;
            }
            GuardEntry g = activeGuards[index];
            if (healMedic == g || healTargetGuard == g) {
                CancelMedicHeal();
            }
            if (reviveVictim == g || reviveRescuer == g) {
                CancelRevive(false);
            }
            SyncActiveContacts();
            if (IsGuardWounded(g.Contact.Health, g.Contact.MaxHealth)) {
                AdjustContactLoyalty(g.Contact, -6);
            }
            string name = g.Contact.Name;
            ReleaseGuardPed(g);
            activeGuards.RemoveAt(index);
            SaveRosterIfEnabled();
            if (menuSelectedGuardIndex >= activeGuards.Count) menuSelectedGuardIndex = activeGuards.Count - 1;
            if (selectedGuardIndex >= activeGuards.Count) selectedGuardIndex = activeGuards.Count - 1;
            if (selectedGuardIndex < 0 && activeGuards.Count > 0) selectedGuardIndex = 0;
            if (enablePersistence) {
                ShowMessage(name + " en reserva (" + keyMenu + " > Agenda / " + keyCall + " para llamar) | Activos: " + activeGuards.Count + "/" + maxGuards, 3500);
            } else {
                ShowMessage(name + " despedido | Activos: " + activeGuards.Count + "/" + maxGuards, 3000);
            }
            if (menuOpen && menuView == "guard_actions") {
                menuView = "equipo";
                menuSelectedIndex = Math.Max(0, menuSelectedGuardIndex);
                BuildMenuEntries();
            }
        }

        private void OrderGuardComeToPlayer(int index) {
            CleanupGuards();
            if (index < 0 || index >= activeGuards.Count) return;
            GuardEntry g = activeGuards[index];
            if (!Exists(g.Ped) || g.Ped.isDead || g.Downed) {
                ShowMessage("No puedes dar orden a ese guardia ahora.", 2500);
                return;
            }
            g.IndividualHold = false;
            try {
                if (!Player.Group.isMember(g.Ped)) Player.Group.AddMember(g.Ped, true);
                g.Ped.BlockPermanentEvents = false;
                g.Ped.Task.ClearAll();
                g.Ped.Task.RunTo(Player.Character.Position, true);
            } catch { }
            ShowMessage(g.Contact.Name + " va hacia ti.", 2000);
            BuildMenuEntries();
        }

        private void OrderGuardHoldHere(int index) {
            CleanupGuards();
            if (index < 0 || index >= activeGuards.Count) return;
            GuardEntry g = activeGuards[index];
            if (!Exists(g.Ped) || g.Ped.isDead || g.Downed) {
                ShowMessage("No puedes dar orden a ese guardia ahora.", 2500);
                return;
            }
            g.IndividualHold = true;
            ApplyTacticToGuard(g, TacticMode.Hold);
            RestoreGlobalGroupSettingsIfNotHold();
            ShowMessage(g.Contact.Name + " mantiene esta posicion.", 2500);
            BuildMenuEntries();
        }

        private void OrderGuardResumeGlobal(int index) {
            CleanupGuards();
            if (index < 0 || index >= activeGuards.Count) return;
            GuardEntry g = activeGuards[index];
            if (!Exists(g.Ped) || g.Ped.isDead || g.Downed) {
                ShowMessage("No puedes dar orden a ese guardia ahora.", 2500);
                return;
            }
            g.IndividualHold = false;
            ApplyTacticToGuard(g, currentTactic);
            ShowMessage(g.Contact.Name + " vuelve a la tactica global (" + GetTacticLabel(currentTactic) + ").", 2500);
            BuildMenuEntries();
        }

        private void OrderHealSpecificGuard(int index) {
            CleanupGuards();
            if (index < 0 || index >= activeGuards.Count) return;
            GuardEntry target = activeGuards[index];
            if (!Exists(target.Ped) || target.Ped.isDead || target.Downed) {
                ShowMessage("Ese guardia no puede ser curado ahora.", 2500);
                return;
            }
            if (target.Ped.Health >= target.Contact.MaxHealth) {
                ShowMessage(target.Contact.Name + " ya esta al maximo de vida.", 2500);
                return;
            }
            TryStartMedicHealForTarget(target, false);
            BuildMenuEntries();
        }

        private void ReleaseGuardPed(GuardEntry g) {
            if (g != null && g.EscortState != EscortVehState.None) {
                CancelGuardEscort(g, false, false);
            }
            SafeDeleteBlip(g.Blip);
            if (!Exists(g.Ped)) return;
            try {
                if (Player.Group.isMember(g.Ped)) {
                    Player.Group.RemoveMember(g.Ped);
                }
                g.Ped.LeaveGroup();
                g.Ped.ChangeRelationship(RelationshipGroup.Player, Relationship.Like);
                g.Ped.CantBeDamagedByRelationshipGroup(RelationshipGroup.Player, false);
                g.Ped.PriorityTargetForEnemies = false;
                g.Ped.isRequiredForMission = false;
                g.Ped.Task.ClearAll();
                g.Ped.Task.WanderAround();
                g.Ped.NoLongerNeeded();
            } catch {
            }
        }


    }
}
