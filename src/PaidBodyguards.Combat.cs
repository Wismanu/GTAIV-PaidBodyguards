using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GTA;

namespace PaidBodyguardsMod {

    public partial class PaidBodyguards {

        private void ApplyGuardCoverProfile(Ped ped, bool useCover, bool allowDuck, bool coveringFire, bool blockCowering) {
            if (!Exists(ped)) return;
            try { GTA.Native.Function.Call("SET_CHAR_WILL_USE_COVER", ped, useCover); } catch { }
            try { GTA.Native.Function.Call("SET_CHAR_ALLOWED_TO_DUCK", ped, allowDuck); } catch { }
            try { GTA.Native.Function.Call("SET_CHAR_PROVIDE_COVERING_FIRE", ped, coveringFire); } catch { }
            try { GTA.Native.Function.Call("BLOCK_COWERING_IN_COVER", ped, blockCowering); } catch { }
        }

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
                if (!IsGuardAvailable(g) || g.DrivingToWaypoint || g.EscortState != EscortVehState.None || g.IndividualHold || g.ScavengeActive || g.RangedNoGunHoldActive || g.MeleeWeaponHidden || IsGuardRepairing(g)) continue;
                TacticMode eff = GetEffectiveTactic(g);
                if (eff != TacticMode.Follow) continue;
                if (shouldHold) {
                    try { g.Ped.Task.ClearAll(); } catch { }
                    try { g.Ped.BlockPermanentEvents = true; } catch { }
                } else if (!g.FollowFireLocked && !g.VehDisciplineLocked) {
                    try { g.Ped.BlockPermanentEvents = false; } catch { }
                    ApplyTacticToGuard(g, eff);
                }
            }

            if (shouldHold) ShowMessage(L("Disciplina de fuego: guardias en espera.", "Fire discipline: guards holding fire."), 1800);
        }

        private bool IsProtectedSpecialPed(Ped p) {
            if (!Exists(p)) return true;
            try { if (IsSamePed(p, Player.Character)) return true; } catch { return true; }
            if (IsActiveGuardPed(p)) return true;
            try { if (Player.Group.isMember(p)) return true; } catch { }
            try { if (p.RelationshipGroup == RelationshipGroup.Cop) return true; } catch { }
            if (activeContract != null) {
                if (activeContract.Enemies != null && activeContract.Enemies.Contains(p)) return true;
                if (activeContract.BuyerEscorts != null && activeContract.BuyerEscorts.Contains(p)) return true;
                if (Exists(activeContract.BuyerPed) && IsSamePed(p, activeContract.BuyerPed)) return true;
                if (Exists(activeContract.VipPed) && IsSamePed(p, activeContract.VipPed)) return true;
            }
            for (int i = 0; i < fixerZones.Count; i++) {
                FixerZone z = fixerZones[i];
                if (z == null || !z.Spawned) continue;
                if (Exists(z.FixerPed) && IsSamePed(p, z.FixerPed)) return true;
                if (Exists(z.Escort1) && IsSamePed(p, z.Escort1)) return true;
                if (Exists(z.Escort2) && IsSamePed(p, z.Escort2)) return true;
            }
            return false;
        }

        private bool HasRealVehicleCombatThreat(Vector3 playerPos) {
            try { if (Player.WantedLevel > 0) return true; } catch { }
            try { if (Player.Character.isShooting || hideGuardHudForVehicleAim) return true; } catch { }
            if (activeContract != null && (activeContract.EnemiesAlerted || activeContract.PursuitVehicles.Count > 0)) return true;

            try {
                Ped[] nearby = World.GetPeds(playerPos, 45.0f, 16);
                if (nearby != null) {
                    for (int i = 0; i < nearby.Length; i++) {
                        Ped p = nearby[i];
                        if (!Exists(p) || p.isDead) continue;
                        if (IsSamePed(p, Player.Character) || IsActiveGuardPed(p)) continue;
                        try { if (Player.Group.isMember(p)) continue; } catch { }
                        if (!IsArmedWithGun(p)) continue;
                        if (p.isShooting || p.isInCombat) return true;
                    }
                }
            } catch { }
            return false;
        }

        private void IntimidateUnarmedCivilianAggressors(Vector3 playerPos) {
            try {
                Ped[] nearby = World.GetPeds(playerPos, 14.0f, 12);
                if (nearby == null) return;
                for (int i = 0; i < nearby.Length; i++) {
                    Ped p = nearby[i];
                    if (!Exists(p) || p.isDead || p.isInVehicle()) continue;
                    if (IsProtectedSpecialPed(p)) continue;
                    if (IsArmedWithGun(p)) continue;

                    bool tryingToFightOrPullOut = false;
                    try {
                        tryingToFightOrPullOut = p.isInCombat || p.isInMeleeCombat || p.isGettingIntoAVehicle;
                    } catch { }
                    if (!tryingToFightOrPullOut) continue;

                    try {
                        p.Task.ClearAll();
                        p.Task.FleeFromChar(Player.Character);
                        p.SayAmbientSpeech("GENERIC_FRIGHTENED_HIGH");
                    } catch { }
                }
            } catch { }
        }

        private void ReleaseVehicleDisciplineLocks(bool playerOnFoot) {
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (g == null || !g.VehDisciplineLocked) continue;
                g.VehDisciplineLocked = false;
                if (!IsGuardAvailable(g)) continue;
                TacticMode eff = GetEffectiveTactic(g);
                try {
                    if (!g.DrivingToWaypoint && g.EscortState == EscortVehState.None && !g.ScavengeActive && !g.RangedNoGunHoldActive && !g.MeleeWeaponHidden && !IsGuardRepairing(g)) {
                        g.Ped.BlockPermanentEvents = (eff == TacticMode.Passive) || fireDisciplineActive || g.FollowFireLocked;
                    }
                    bool allowDriveby = (eff != TacticMode.Passive) && !g.FollowFireLocked;
                    g.Ped.WillDoDrivebys = allowDriveby;
                    GTA.Native.Function.Call("SET_CHAR_WILL_DO_DRIVEBYS", g.Ped, allowDriveby);
                    if (playerOnFoot && !g.DrivingToWaypoint && g.EscortState == EscortVehState.None && !g.ScavengeActive && !g.RangedNoGunHoldActive && !g.MeleeWeaponHidden && !IsGuardRepairing(g)) {
                        ApplyTacticToGuard(g, eff);
                    }
                } catch { }
            }
        }

        private void UpdateVehicleCombatDiscipline(double deltaMs) {
            if (activeGuards.Count == 0) {
                vehicleThreatGraceMs = 0.0;
                return;
            }

            if (vehicleThreatGraceMs > 0.0) {
                vehicleThreatGraceMs = Math.Max(0.0, vehicleThreatGraceMs - deltaMs);
            }

            vehDisciplineScanMs += deltaMs;
            if (vehDisciplineScanMs < 250.0) return;
            vehDisciplineScanMs = 0.0;

            bool bypass = !vehicleDisciplineEnabled
                || currentTactic == TacticMode.Aggressive
                || currentTactic == TacticMode.Passive
                || currentTactic == TacticMode.Hold
                || healStage != HealStage.None
                || reviveStage != 0;

            bool playerInVeh = false;
            bool playerEnteringVeh = false;
            Vehicle playerVeh = null;
            float playerSpeed = 0.0f;
            Vector3 playerPos = Vector3.Zero;
            try {
                playerPos = Player.Character.Position;
                playerInVeh = Player.Character.isInVehicle();
                playerEnteringVeh = Player.Character.isGettingIntoAVehicle;
                if (playerInVeh) {
                    playerVeh = Player.Character.CurrentVehicle;
                    if (Exists(playerVeh)) playerSpeed = playerVeh.Speed;
                }
            } catch { return; }

            if (bypass || (!playerInVeh && !playerEnteringVeh)) {
                ReleaseVehicleDisciplineLocks(!playerInVeh && !playerEnteringVeh);
                return;
            }

            if (HasRealVehicleCombatThreat(playerPos)) {
                vehicleThreatGraceMs = 8000.0;
            }
            if (vehicleThreatGraceMs > 0.0) {
                ReleaseVehicleDisciplineLocks(false);
                return;
            }

            // 1) Intimidar duenos civiles desarmados que intenten pelear o bajar a Niko del coche robado.
            IntimidateUnarmedCivilianAggressors(playerPos);

            // 2) Mantener tranquilos a los guardias dentro del coche de Niko (y en coche escolta) sin drive-bys ni bajadas por choques.
            // 3) Si un guardia fuera se distrajo peleando con un civil mientras Niko espera para subir, darle prioridad absoluta a subir.
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g) || g.IndividualHold || g.DrivingToWaypoint || g.VehicleYieldMs > 0.0 || g.ScavengeActive || IsGuardRepairing(g)) continue;

                bool inAnyCar = false;
                bool inPlayerCar = false;
                try {
                    inAnyCar = g.Ped.isInVehicle();
                    if (inAnyCar && Exists(playerVeh)) inPlayerCar = g.Ped.isInVehicle(playerVeh);
                } catch { continue; }

                if (inPlayerCar || (g.EscortState == EscortVehState.Following && inAnyCar)) {
                    try {
                        g.Ped.BlockPermanentEvents = true;
                        GTA.Native.Function.Call("SET_CHAR_WILL_DO_DRIVEBYS", g.Ped, false);
                        g.VehDisciplineLocked = true;
                    } catch { }
                } else if (!inAnyCar && g.EscortState == EscortVehState.None && playerInVeh && Exists(playerVeh) && playerSpeed < 5.0f) {
                    bool distractedFighting = false;
                    float distToPlayer = 999f;
                    try {
                        distToPlayer = g.Ped.Position.DistanceTo(playerPos);
                        distractedFighting = g.Ped.isInCombat || g.Ped.isInMeleeCombat;
                    } catch { }
                    if (distractedFighting && distToPlayer <= 22.0f) {
                        VehicleSeat freeSeat = FindFreePassengerSeat(playerVeh);
                        if (freeSeat != VehicleSeat.None) {
                            try {
                                g.Ped.BlockPermanentEvents = true;
                                g.VehDisciplineLocked = true;
                                g.Ped.Task.ClearAll();
                                GTA.Native.Function.Call("TASK_ENTER_CAR_AS_PASSENGER", g.Ped, playerVeh, 10000, (int)freeSeat);
                            } catch { }
                        }
                    }
                }
            }
        }

        private TacticMode GetEffectiveTactic(GuardEntry g) {
            if (g == null) return currentTactic;
            if (g.IndividualHold) return TacticMode.Hold;
            if (g.HasIndividualTactic) return g.IndividualTactic;
            return currentTactic;
        }

        private string GetTacticShortRoleHint(TacticMode mode) {
            if (mode == TacticMode.Hold) return L("perimetro fijo", "fixed perimeter");
            if (mode == TacticMode.Aggressive) return L("ofensiva proactiva", "proactive offense");
            if (mode == TacticMode.Passive) return L("sin disparos", "hold fire");
            return L("escolta reactiva", "reactive escort");
        }

        private bool HasPedDamagedSquad(Ped attacker) {
            if (!Exists(attacker)) return false;
            try {
                if (GTA.Native.Function.Call<bool>("HAS_CHAR_BEEN_DAMAGED_BY_CHAR", Player.Character, attacker, false)) return true;
            } catch { }
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;
                try {
                    if (GTA.Native.Function.Call<bool>("HAS_CHAR_BEEN_DAMAGED_BY_CHAR", g.Ped, attacker, false)) return true;
                } catch { }
            }
            return false;
        }

        private ThreatLevel ClassifyPedThreat(Ped p, Vector3 playerPos, int wantedLevel) {
            if (!Exists(p) || p.isDead) return ThreatLevel.None;
            try { if (IsSamePed(p, Player.Character)) return ThreatLevel.None; } catch { return ThreatLevel.None; }
            if (IsActiveGuardPed(p)) return ThreatLevel.None;
            try { if (Player.Group.isMember(p)) return ThreatLevel.None; } catch { }
            try { if (p.RelationshipGroup == RelationshipGroup.Player) return ThreatLevel.None; } catch { }

            // Nunca marcar reclutadores, sus escoltas, VIP ni compradores pacificos como amenaza.
            if (activeContract != null) {
                if (Exists(activeContract.VipPed) && IsSamePed(p, activeContract.VipPed)) return ThreatLevel.None;
                if (!activeContract.DealBlown) {
                    if (Exists(activeContract.BuyerPed) && IsSamePed(p, activeContract.BuyerPed)) return ThreatLevel.None;
                    if (activeContract.BuyerEscorts != null && activeContract.BuyerEscorts.Contains(p)) return ThreatLevel.None;
                }
                if (activeContract.Enemies != null && activeContract.Enemies.Contains(p)) {
                    if (activeContract.EnemiesAlerted || activeContract.Type == ContractType.ConvoyIntercept || activeContract.PursuitVehicles.Count > 0) {
                        return ThreatLevel.Lethal;
                    }
                    return ThreatLevel.None;
                }
            }
            for (int i = 0; i < fixerZones.Count; i++) {
                FixerZone z = fixerZones[i];
                if (z == null || !z.Spawned) continue;
                if (Exists(z.FixerPed) && IsSamePed(p, z.FixerPed)) return ThreatLevel.None;
                if (Exists(z.Escort1) && IsSamePed(p, z.Escort1)) return ThreatLevel.None;
                if (Exists(z.Escort2) && IsSamePed(p, z.Escort2)) return ThreatLevel.None;
            }

            bool isCop = false;
            bool isCriminal = false;
            try {
                RelationshipGroup rg = p.RelationshipGroup;
                isCop = (rg == RelationshipGroup.Cop);
                isCriminal = (rg == RelationshipGroup.Criminal);
            } catch { }

            if (isCop) {
                if (wantedLevel >= 2) return ThreatLevel.Lethal;
                return ThreatLevel.None;
            }

            bool armed = IsArmedWithGun(p);
            bool shooting = false;
            bool inCombat = false;
            bool inMelee = false;
            try {
                shooting = p.isShooting;
                inCombat = p.isInCombat;
                inMelee = p.isInMeleeCombat;
            } catch { }

            if (armed) {
                if (shooting || inCombat || isCriminal || HasPedDamagedSquad(p)) {
                    return ThreatLevel.Lethal;
                }
            }

            // Si Niko disparo/hirio con arma de fuego a este objetivo, se considera amenaza letal activa.
            try {
                if (IsArmedWithGun(Player.Character) && GTA.Native.Function.Call<bool>("HAS_CHAR_BEEN_DAMAGED_BY_CHAR", p, Player.Character, false)) {
                    return ThreatLevel.Lethal;
                }
            } catch { }

            // Agresor desarmado: solo si realmente ataca cerca de Niko o del equipo (nunca peleas ajenas entre civiles).
            if (!armed && (inMelee || inCombat || HasPedDamagedSquad(p))) {
                float dPlayer = 999f;
                try { dPlayer = p.Position.DistanceTo(playerPos); } catch { }
                bool hitSquad = HasPedDamagedSquad(p);
                bool nearSquad = (dPlayer <= 9.5f);
                if (!nearSquad) {
                    for (int i = 0; i < activeGuards.Count; i++) {
                        GuardEntry g = activeGuards[i];
                        if (!IsGuardAvailable(g)) continue;
                        try {
                            if (p.Position.DistanceTo(g.Ped.Position) <= 8.5f) { nearSquad = true; break; }
                        } catch { }
                    }
                }
                if (hitSquad || (nearSquad && (playerMeleeActive || inMelee || inCombat))) {
                    return ThreatLevel.UnarmedAggressor;
                }
            }

            return ThreatLevel.None;
        }

        private Ped FindBestLethalThreatNear(Vector3 origin, float radius, int wantedLevel, Vector3 playerPos) {
            Ped[] nearby = null;
            try { nearby = World.GetPeds(origin, radius); } catch { return null; }
            if (nearby == null) return null;

            Ped best = null;
            float bestDist = radius + 0.01f;
            for (int i = 0; i < nearby.Length; i++) {
                Ped p = nearby[i];
                if (ClassifyPedThreat(p, playerPos, wantedLevel) != ThreatLevel.Lethal) continue;
                try {
                    float d = p.Position.DistanceTo(origin);
                    if (d < bestDist) {
                        bestDist = d;
                        best = p;
                    }
                } catch { }
            }
            return best;
        }

        private void IntimidateSingleUnarmedPed(Ped p) {
            if (!Exists(p) || p.isDead || p.isInVehicle()) return;
            if (IsProtectedSpecialPed(p) || IsArmedWithGun(p)) return;
            try {
                p.Task.ClearAll();
                p.Task.FleeFromChar(Player.Character);
                p.SayAmbientSpeech("GENERIC_FRIGHTENED_HIGH");
            } catch { }
        }

        private void ClearCharDamageMemoryGta4(Ped p) {
            if (!Exists(p)) return;
            try { GTA.Native.Function.Call("CLEAR_CHAR_LAST_DAMAGE_ENTITY", p); } catch { }
            try { GTA.Native.Function.Call("CLEAR_CHAR_LAST_WEAPON_DAMAGE", p); } catch { }
        }

        private bool WasSquadHitByCivilianCar(Vector3 playerPos) {
            try {
                Vehicle[] cars = World.GetVehicles(playerPos, 16.0f);
                if (cars == null) return false;
                for (int i = 0; i < cars.Length; i++) {
                    Vehicle car = cars[i];
                    if (!Exists(car) || !car.isAlive) continue;
                    // Ignorar coches de encargos/persecuciones activas
                    if (activeContract != null) {
                        if (IsSameVehicle(car, activeContract.TargetVehicle) || IsSameVehicle(car, activeContract.EscortVehicle)) continue;
                        if (activeContract.PursuitVehicles.Contains(car) || activeContract.ConvoyEscortVehicles.Contains(car)) continue;
                    }
                    bool hit = false;
                    try {
                        if (GTA.Native.Function.Call<bool>("HAS_CHAR_BEEN_DAMAGED_BY_CAR", Player.Character, car)) hit = true;
                    } catch { }
                    if (!hit) {
                        for (int gi = 0; gi < activeGuards.Count; gi++) {
                            GuardEntry g = activeGuards[gi];
                            if (!IsGuardAvailable(g)) continue;
                            try {
                                if (GTA.Native.Function.Call<bool>("HAS_CHAR_BEEN_DAMAGED_BY_CAR", g.Ped, car)) { hit = true; break; }
                            } catch { }
                        }
                    }
                    if (hit) return true;
                }
            } catch { }
            return false;
        }

        private void UpdateTacticalCombatBrain(double deltaMs) {
            if (lethalCombatGraceMs > 0.0) {
                lethalCombatGraceMs = Math.Max(0.0, lethalCombatGraceMs - deltaMs);
            }
            for (int i = 0; i < activeGuards.Count; i++) {
                if (activeGuards[i].FollowFireLockMs > 0.0) {
                    activeGuards[i].FollowFireLockMs = Math.Max(0.0, activeGuards[i].FollowFireLockMs - deltaMs);
                }
            }

            tacticCombatScanMs += deltaMs;
            if (tacticCombatScanMs < 180.0) return;
            tacticCombatScanMs = 0.0;

            if (activeGuards.Count == 0) return;

            Vector3 playerPos = Vector3.Zero;
            int wanted = 0;
            bool playerShootingGun = false;
            bool playerInOrEnteringVeh = false;
            Ped playerTargeted = null;
            try {
                playerPos = Player.Character.Position;
                wanted = Player.WantedLevel;
                playerShootingGun = IsArmedWithGun(Player.Character) && Player.Character.isShooting;
                playerInOrEnteringVeh = Player.Character.isInVehicle() || Player.Character.isGettingIntoAVehicle;
                playerTargeted = Player.GetTargetedPed();
            } catch { return; }

            List<Ped> lethalTargets = new List<Ped>();
            List<Ped> unarmedAggressors = new List<Ped>();
            try {
                Ped[] peds = World.GetPeds(playerPos, 58.0f);
                if (peds != null) {
                    for (int i = 0; i < peds.Length; i++) {
                        Ped p = peds[i];
                        ThreatLevel tl = ClassifyPedThreat(p, playerPos, wanted);
                        if (tl == ThreatLevel.Lethal) lethalTargets.Add(p);
                        else if (tl == ThreatLevel.UnarmedAggressor) unarmedAggressors.Add(p);
                    }
                }
            } catch { }

            bool contractHot = (activeContract != null && (activeContract.EnemiesAlerted || activeContract.PursuitVehicles.Count > 0));
            bool hasLethalThreat = playerShootingGun || wanted >= 2 || contractHot || lethalTargets.Count > 0;
            if (hasLethalThreat) {
                lethalCombatGraceMs = 7500.0;
            }
            bool lethalWindowActive = (lethalCombatGraceMs > 0.0);

            // Detectar atropello accidental de trafico cuando NO hay ninguna amenaza letal activa.
            bool civilianCarHitSquad = (!lethalWindowActive && fireDisciplineEnabled) ? WasSquadHitByCivilianCar(playerPos) : false;
            if (civilianCarHitSquad) {
                ClearCharDamageMemoryGta4(Player.Character);
            }

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;
                if (g.DrivingToWaypoint || g.ScavengeActive || g.RangedNoGunHoldActive || IsGuardRepairing(g) || ammoAnimGuard == g) continue;

                TacticMode eff = GetEffectiveTactic(g);
                bool inVeh = false;
                try { inVeh = g.Ped.isInVehicle(); } catch { }

                if (eff == TacticMode.Passive) {
                    // Pasivo: alto el fuego total (incluso con 2+ estrellas), arma enfundada a pie y cobertura bajo tiroteo.
                    g.FollowFireLocked = false;
                    g.FollowFireLockMs = 0.0;
                    try {
                        g.Ped.ChangeRelationship(RelationshipGroup.Cop, Relationship.Neutral);
                        g.Ped.BlockPermanentEvents = true;
                        g.Ped.WillDoDrivebys = false;
                        GTA.Native.Function.Call("SET_CHAR_WILL_DO_DRIVEBYS", g.Ped, false);
                        if (!inVeh) {
                            if (g.Ped.Weapons.CurrentType != Weapon.Unarmed) {
                                g.Ped.Weapons.Select(Weapon.Unarmed);
                            }
                            g.PassiveHolstered = true;
                            ApplyGuardCoverProfile(g.Ped, lethalWindowActive && !playerInOrEnteringVeh, true, false, false);
                        }
                    } catch { }
                    continue;
                }

                // Si venia de Pasivo y ahora tiene otra orden, restaurar su arma primaria.
                if (g.PassiveHolstered && !g.MeleeWeaponHidden) {
                    g.PassiveHolstered = false;
                    if (combatStyle != CombatStyleMode.Melee && IsEquippableWeapon(g.Contact.PrimaryWeapon)) {
                        try { g.Ped.Weapons.Select(g.Contact.PrimaryWeapon); } catch { }
                    }
                }

                if (g.EscortState != EscortVehState.None && g.EscortIsDriver) continue;

                if (eff == TacticMode.Follow || eff == TacticMode.Hold) {
                    if (lethalWindowActive) {
                        g.FollowFireLockMs = 0.0;
                        if (g.FollowFireLocked) {
                            g.FollowFireLocked = false;
                            if (!g.VehDisciplineLocked && !fireDisciplineActive) {
                                try {
                                    g.Ped.BlockPermanentEvents = false;
                                    g.Ped.WillDoDrivebys = true;
                                    GTA.Native.Function.Call("SET_CHAR_WILL_DO_DRIVEBYS", g.Ped, true);
                                } catch { }
                            }
                        }
                        // Escolta reactiva (Seguir): si hay una amenaza letal disparando cerca, activar cobertura tactica y responder fuego si esta inactivo.
                        if (eff == TacticMode.Follow && lethalTargets.Count > 0 && !g.MeleeWeaponHidden && !g.VehDisciplineLocked) {
                            ApplyGuardCoverProfile(g.Ped, true, true, true, true);
                            bool busyFighting = false;
                            Vector3 gPos = Vector3.Zero;
                            try {
                                gPos = g.Ped.Position;
                                busyFighting = g.Ped.isShooting || g.Ped.isInCombat || GTA.Native.Function.Call<bool>("IS_PED_IN_COVER", g.Ped);
                            } catch { continue; }
                            if (!busyFighting) {
                                Ped bestLethal = null;
                                float bestD = 45.0f;
                                for (int li = 0; li < lethalTargets.Count; li++) {
                                    Ped lt = lethalTargets[li];
                                    if (!Exists(lt) || lt.isDead) continue;
                                    try {
                                        float d = lt.Position.DistanceTo(gPos);
                                        if (d < bestD) { bestD = d; bestLethal = lt; }
                                    } catch { }
                                }
                                if (Exists(bestLethal)) {
                                    try { g.Ped.Task.FightAgainst(bestLethal); } catch { }
                                }
                            }
                        }
                    } else {
                        // Sin amenaza letal: cortar al instante cualquier disparo a conductores que atropellaron o a civiles desarmados.
                        bool guardUnjustifiedFire = false;
                        if (fireDisciplineEnabled && !g.MeleeWeaponHidden) {
                            try {
                                bool shootingOrGunCombat = g.Ped.isShooting || (g.Ped.isInCombat && IsFirearmType(g.Ped.Weapons.CurrentType));
                                if (shootingOrGunCombat) guardUnjustifiedFire = true;
                            } catch { }
                        }

                        bool shouldLockFire = fireDisciplineEnabled && !g.MeleeWeaponHidden
                            && (civilianCarHitSquad || guardUnjustifiedFire || unarmedAggressors.Count > 0 || g.FollowFireLockMs > 0.0);

                        if (shouldLockFire) {
                            if (civilianCarHitSquad || guardUnjustifiedFire) {
                                g.FollowFireLockMs = 4500.0;
                                ClearCharDamageMemoryGta4(g.Ped);
                                ClearCharDamageMemoryGta4(Player.Character);
                            }
                            if (combatStyle == CombatStyleMode.Ranged && unarmedAggressors.Count > 0) {
                                for (int ui = 0; ui < unarmedAggressors.Count; ui++) {
                                    IntimidateSingleUnarmedPed(unarmedAggressors[ui]);
                                }
                            }
                            if (!g.FollowFireLocked || guardUnjustifiedFire || civilianCarHitSquad) {
                                g.FollowFireLocked = true;
                                try {
                                    g.Ped.BlockPermanentEvents = true;
                                    g.Ped.WillDoDrivebys = false;
                                    GTA.Native.Function.Call("SET_CHAR_WILL_DO_DRIVEBYS", g.Ped, false);
                                    if (!inVeh) {
                                        g.Ped.Task.ClearAll();
                                        if (eff == TacticMode.Hold) g.Ped.Task.GuardCurrentPosition();
                                    }
                                } catch { }
                            }
                        } else if (g.FollowFireLocked) {
                            g.FollowFireLocked = false;
                            if (!g.VehDisciplineLocked && !fireDisciplineActive && !g.MeleeWeaponHidden) {
                                try {
                                    g.Ped.BlockPermanentEvents = false;
                                    g.Ped.WillDoDrivebys = true;
                                    GTA.Native.Function.Call("SET_CHAR_WILL_DO_DRIVEBYS", g.Ped, true);
                                } catch { }
                            }
                        }
                    }
                    continue;
                }

                if (eff == TacticMode.Aggressive) {
                    // Agresivo: ofensiva proactiva con cobertura tactica (apuntado por Niko -> amenazas letales -> agresores cercanos).
                    g.FollowFireLocked = false;
                    try {
                        g.Ped.BlockPermanentEvents = false;
                        g.Ped.WillDoDrivebys = true;
                        GTA.Native.Function.Call("SET_CHAR_WILL_DO_DRIVEBYS", g.Ped, true);
                        ApplyGuardCoverProfile(g.Ped, true, true, false, true);
                    } catch { }

                    bool alreadyFighting = false;
                    Vector3 gPos = Vector3.Zero;
                    try {
                        gPos = g.Ped.Position;
                        alreadyFighting = g.Ped.isShooting || g.Ped.isInCombat || GTA.Native.Function.Call<bool>("IS_PED_IN_COVER", g.Ped);
                    } catch { continue; }
                    if (alreadyFighting) continue;

                    Ped aggTarget = null;
                    if (Exists(playerTargeted) && !playerTargeted.isDead && !IsProtectedSpecialPed(playerTargeted)) {
                        try {
                            if (playerTargeted.Position.DistanceTo(gPos) <= 55.0f) aggTarget = playerTargeted;
                        } catch { }
                    }
                    if (!Exists(aggTarget) && lethalTargets.Count > 0) {
                        float bestD = 55.0f;
                        for (int li = 0; li < lethalTargets.Count; li++) {
                            Ped lt = lethalTargets[li];
                            if (!Exists(lt) || lt.isDead) continue;
                            try {
                                float d = lt.Position.DistanceTo(gPos);
                                if (d < bestD) { bestD = d; aggTarget = lt; }
                            } catch { }
                        }
                    }
                    if (!Exists(aggTarget) && unarmedAggressors.Count > 0) {
                        float bestD = 30.0f;
                        for (int ui = 0; ui < unarmedAggressors.Count; ui++) {
                            Ped ua = unarmedAggressors[ui];
                            if (!Exists(ua) || ua.isDead) continue;
                            try {
                                float d = ua.Position.DistanceTo(gPos);
                                if (d < bestD) { bestD = d; aggTarget = ua; }
                            } catch { }
                        }
                    }
                    if (Exists(aggTarget)) {
                        try { g.Ped.Task.FightAgainst(aggTarget); } catch { }
                    }
                }
            }
        }

        private void UpdateWantedPoliceCombat(double deltaMs) {
            policeCombatScanMs += deltaMs;
            if (policeCombatScanMs < 600.0) return;
            policeCombatScanMs = 0.0;

            if (activeGuards.Count == 0) {
                policeHateActive = false;
                return;
            }

            int wanted = 0;
            try { wanted = Player.WantedLevel; } catch { }
            bool shouldHateCops = (wanted >= 2);

            if (!shouldHateCops) {
                if (policeHateActive) {
                    policeHateActive = false;
                    for (int i = 0; i < activeGuards.Count; i++) {
                        GuardEntry g = activeGuards[i];
                        if (!IsGuardAvailable(g)) continue;
                        try { g.Ped.ChangeRelationship(RelationshipGroup.Cop, Relationship.Neutral); } catch { }
                        if (!g.DrivingToWaypoint && g.EscortState == EscortVehState.None && !g.ScavengeActive && !g.RangedNoGunHoldActive && !IsGuardRepairing(g)) {
                            ApplyTacticToGuard(g, GetEffectiveTactic(g));
                        }
                    }
                }
                return;
            }

            policeHateActive = true;

            // Recolectar policias vivos cercanos una sola vez para toda la escuadra.
            Vector3 playerPos = Vector3.Zero;
            try { playerPos = Player.Character.Position; } catch { return; }
            List<Ped> nearbyCops = new List<Ped>();
            try {
                Ped[] peds = World.GetPeds(playerPos, 65.0f);
                if (peds != null) {
                    for (int i = 0; i < peds.Length; i++) {
                        Ped p = peds[i];
                        if (!Exists(p) || p.isDead || IsActiveGuardPed(p)) continue;
                        try {
                            if (p.RelationshipGroup == RelationshipGroup.Cop) {
                                nearbyCops.Add(p);
                            }
                        } catch { }
                    }
                }
            } catch { }

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;

                TacticMode eff = GetEffectiveTactic(g);
                if (eff == TacticMode.Passive) {
                    // Respetar alto el fuego total en modo Pasivo incluso con 2+ estrellas.
                    try {
                        g.Ped.ChangeRelationship(RelationshipGroup.Cop, Relationship.Neutral);
                        g.Ped.WillDoDrivebys = false;
                        GTA.Native.Function.Call("SET_CHAR_WILL_DO_DRIVEBYS", g.Ped, false);
                    } catch { }
                    continue;
                }

                // Garantizar hostilidad total hacia policias (2+ estrellas) en Seguir, Defender y Agresivo.
                try {
                    g.Ped.ChangeRelationship(RelationshipGroup.Cop, Relationship.Hate);
                    g.Ped.WillDoDrivebys = true;
                    GTA.Native.Function.Call("SET_CHAR_WILL_DO_DRIVEBYS", g.Ped, true);
                } catch { }

                if (g.DrivingToWaypoint || g.ScavengeActive || g.RangedNoGunHoldActive || IsGuardRepairing(g)) continue;
                if (g.EscortState != EscortVehState.None && g.EscortIsDriver) continue;

                try {
                    g.Ped.BlockPermanentEvents = false;
                } catch { }

                if (nearbyCops.Count == 0) continue;

                Vector3 gPos = Vector3.Zero;
                bool inVeh = false;
                bool alreadyShooting = false;
                bool alreadyInCombat = false;
                try {
                    gPos = g.Ped.Position;
                    inVeh = g.Ped.isInVehicle();
                    alreadyShooting = g.Ped.isShooting;
                    alreadyInCombat = g.Ped.isInCombat;
                } catch { continue; }

                // En modo Defender (Hold), respetar el perimetro de 38m alrededor de HoldPosition.
                Vector3 anchorPos = (eff == TacticMode.Hold && g.HoldPosition != Vector3.Zero) ? g.HoldPosition : gPos;
                float maxRange = (eff == TacticMode.Hold) ? 38.0f : 55.0f;

                Ped nearestCop = null;
                float bestDist = maxRange;
                for (int ci = 0; ci < nearbyCops.Count; ci++) {
                    Ped cop = nearbyCops[ci];
                    if (!Exists(cop) || cop.isDead) continue;
                    try {
                        float d = cop.Position.DistanceTo(anchorPos);
                        if (d < bestDist) {
                            bestDist = d;
                            nearestCop = cop;
                        }
                    } catch { }
                }

                if (!Exists(nearestCop)) continue;

                if (inVeh) {
                    if (!alreadyShooting) {
                        try { g.Ped.Task.FightAgainst(nearestCop); } catch { }
                    }
                } else if (!alreadyShooting && !alreadyInCombat) {
                    try { g.Ped.Task.FightAgainst(nearestCop); } catch { }
                }
            }
        }

        private void ToggleVehicleDiscipline() {
            vehicleDisciplineEnabled = !vehicleDisciplineEnabled;
            if (!vehicleDisciplineEnabled) {
                ReleaseVehicleDisciplineLocks(false);
            }
            ShowMessage(L("Disciplina en vehiculos: ", "Vehicle discipline: ") + (vehicleDisciplineEnabled ? "ON" : "OFF"), 2400);
            BuildMenuEntries();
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
                        else if (FindBestLethalThreatNear(fighter.Ped.Position, 25.0f, Player.WantedLevel, Player.Character.Position) == null) isMeleeFight = true;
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
                    ShowMessage(L(g.Contact.Name + " alcanzo Lealtad Alta (" + next + "% | +" + loyaltyHighAccuracyBonus + " precision).", g.Contact.Name + " reached High Loyalty (" + next + "% | +" + loyaltyHighAccuracyBonus + " accuracy)."), 3500);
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
            ShowMessage(L(name + " perdio toda lealtad (0%) y abandono tu equipo para siempre.", name + " lost all loyalty (0%) and left your squad forever."), 4500);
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
            ShowMessage(L("Economia misiones (progresiva): ", "Mission economy (progressive): ") + (enableMissionEconomy ? "ON" : "OFF"), 2500);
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
                            ShowMessage(L("Reparto botin/gastos: -$" + cut + " (neto $" + net + ") | Equipo +" + economyLoyaltyBonus + " lealtad.", "Crew cut/expenses: -$" + cut + " (net $" + net + ") | Squad +" + economyLoyaltyBonus + " loyalty."), 4200);
                        } else {
                            ShowMessage(L("Economia progresiva: ajuste -$" + cut + " (neto $" + net + ").", "Progressive economy: cut -$" + cut + " (net $" + net + ")."), 3800);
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
                if (activeGuards[i].JustEmptiedWeaponMs > 0.0) {
                    activeGuards[i].JustEmptiedWeaponMs = Math.Max(0.0, activeGuards[i].JustEmptiedWeaponMs - deltaMs);
                    if (activeGuards[i].JustEmptiedWeaponMs <= 0.0) {
                        activeGuards[i].JustEmptiedWeapon = Weapon.Unarmed;
                    }
                }
            }

            weaponSwitchScanMs += deltaMs;
            if (weaponSwitchScanMs < 400.0) return;
            weaponSwitchScanMs = 0.0;

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g) || g.MeleeWeaponHidden || g.DrivingToWaypoint || g.EscortState != EscortVehState.None) continue;

                try {
                    EnsureArsenalFromLegacy(g.Contact);
                    // Memorizar que armas tenian >0 balas antes de sincronizar para detectar de inmediato si GTA IV acaba de soltar alguna vacia.
                    List<Weapon> hadAmmoBefore = new List<Weapon>();
                    for (int ai = 0; ai < g.Contact.Arsenal.Count; ai++) {
                        GuardWeapon gw = g.Contact.Arsenal[ai];
                        if (gw != null && IsFirearmType(gw.Type) && gw.Ammo > 0) hadAmmoBefore.Add(gw.Type);
                    }

                    SyncGuardAmmoFromPed(g);

                    for (int hi = 0; hi < hadAmmoBefore.Count; hi++) {
                        Weapon hw = hadAmmoBefore[hi];
                        GuardWeapon afterGw = FindArsenalWeapon(g.Contact, hw);
                        if (afterGw != null && afterGw.Ammo <= 0) {
                            g.JustEmptiedWeapon = hw;
                            g.JustEmptiedWeaponMs = 8000.0;
                            CleanupGuardDroppedEmptyWeapon(g, hw);
                        }
                    }

                    Weapon cur = g.Ped.Weapons.Current;
                    if (!IsEquippableWeapon(cur)) continue;

                    int curAmmo = ReadWeaponAmmo(g.Ped, cur);
                    if (curAmmo != 0) continue;

                    // Si GTA IV solto fisicamente el arma vacia a los pies del guardia, limpiarla/ignorarla para evitar bucle de municion infinita.
                    g.JustEmptiedWeapon = cur;
                    g.JustEmptiedWeaponMs = 8000.0;
                    CleanupGuardDroppedEmptyWeapon(g, cur);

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
                            ShowMessage(L(g.Contact.Name + " se quedo sin balas en " + GetShortWeaponName(cur) + " -> cambia a " + GetShortWeaponName(nextWeapon) + ".", g.Contact.Name + " ran out of ammo for " + GetShortWeaponName(cur) + " -> switched to " + GetShortWeaponName(nextWeapon) + "."), 2800);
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

        private void MarkIgnoredEmptyWeaponObject(GTA.Object obj) {
            if (obj == null) return;
            try {
                int h = obj.GetHashCode();
                if (!ignoredEmptyWeaponObjHandles.Contains(h)) {
                    ignoredEmptyWeaponObjHandles.Add(h);
                    while (ignoredEmptyWeaponObjHandles.Count > 60) {
                        ignoredEmptyWeaponObjHandles.RemoveAt(0);
                    }
                }
            } catch { }
        }

        private bool IsGroundSpotAlreadyLooted(Vector3 pos, float radius) {
            if (pos == Vector3.Zero) return false;
            for (int i = 0; i < lootedGroundWeaponPositions.Count; i++) {
                if (lootedGroundWeaponPositions[i].DistanceTo(pos) <= radius) return true;
            }
            return false;
        }

        private void MarkGroundSpotLooted(Vector3 pos) {
            if (pos == Vector3.Zero) return;
            lootedGroundWeaponPositions.Add(pos);
            while (lootedGroundWeaponPositions.Count > 50) {
                lootedGroundWeaponPositions.RemoveAt(0);
            }
        }

        private void RemoveGroundWeaponObject(GTA.Object o, bool markSpotLooted) {
            if (o == null) return;
            MarkIgnoredEmptyWeaponObject(o);
            try {
                if (!o.Exists()) return;
                Vector3 pos = o.Position;
                if (markSpotLooted) MarkGroundSpotLooted(pos);
                // Ocultar y hundir bajo el mapa antes de Delete(): GTA IV a veces ignora Delete() en pickups ambientales de armas.
                try { GTA.Native.Function.Call("SET_OBJECT_VISIBLE", o, false); } catch { }
                try { GTA.Native.Function.Call("SET_OBJECT_COORDINATES", o, pos.X, pos.Y, pos.Z - 120.0f); } catch { }
                try { o.Delete(); } catch { }
            } catch { }
        }

        private void CleanupGuardDroppedEmptyWeapon(GuardEntry g, Weapon emptyWeapon) {
            if (g == null || !Exists(g.Ped) || !IsFirearmType(emptyWeapon)) return;
            try {
                EnsureGroundWeaponModelHashes();
                Vector3 gPos = g.Ped.Position;
                Ped[] nearDead = World.GetPeds(gPos, 4.5f);

                GTA.Object[] objs = World.GetAllObjects();
                if (objs == null) return;
                for (int i = 0; i < objs.Length; i++) {
                    GTA.Object o = objs[i];
                    if (o == null) continue;
                    try {
                        if (!o.Exists() || o.isAttachedSomewhere) continue;
                        Weapon ow;
                        if (!groundWeaponModelHashes.TryGetValue(o.Model.Hash, out ow)) continue;
                        if (ow != emptyWeapon) continue;
                        Vector3 oPos = o.Position;
                        float dGuard = oPos.DistanceTo(gPos);
                        if (dGuard > 2.8f) continue;

                        // Solo preservar el objeto si realmente pertenece a un cadaver enemigo mas cerca que el guardia (<= 1.4m).
                        bool belongsToDeadEnemy = false;
                        if (nearDead != null) {
                            for (int di = 0; di < nearDead.Length; di++) {
                                Ped dp = nearDead[di];
                                if (!Exists(dp) || !dp.isDead || IsActiveGuardPed(dp) || IsSamePed(dp, Player.Character) || IsPedAlreadyLooted(dp)) continue;
                                float dDead = dp.Position.DistanceTo(oPos);
                                if (dDead <= 1.4f && dDead < dGuard) {
                                    belongsToDeadEnemy = true;
                                    break;
                                }
                            }
                        }
                        if (belongsToDeadEnemy) continue;

                        RemoveGroundWeaponObject(o, false);
                        break;
                    } catch { }
                }
            } catch { }
        }

        private bool TryGetFirearmFromGroundObject(GTA.Object obj, Ped[] nearPeds, GuardEntry searcher, out Weapon weapon, out Ped matchedDead) {
            weapon = Weapon.Unarmed;
            matchedDead = null;
            if (obj == null) return false;
            try {
                if (!obj.Exists()) return false;
                if (obj.isAttachedSomewhere) return false;
                if (ignoredEmptyWeaponObjHandles.Contains(obj.GetHashCode())) return false;
                int hash = obj.Model.Hash;
                if (!groundWeaponModelHashes.TryGetValue(hash, out weapon) || !IsFirearmType(weapon)) return false;

                Vector3 oPos = obj.Position;
                if (IsGroundSpotAlreadyLooted(oPos, 1.8f)) return false;

                // 1) Bloqueo estricto contra armas vacias soltadas por cualquier guardia propio.
                for (int gi = 0; gi < activeGuards.Count; gi++) {
                    GuardEntry ag = activeGuards[gi];
                    if (ag == null || !Exists(ag.Ped) || ag.Ped.isDead) continue;
                    try {
                        float dGuard = ag.Ped.Position.DistanceTo(oPos);
                        if (ag.JustEmptiedWeaponMs > 0.0 && ag.JustEmptiedWeapon == weapon && dGuard <= 3.8f) {
                            RemoveGroundWeaponObject(obj, false);
                            return false;
                        }
                        if (dGuard <= 1.8f) {
                            GuardWeapon ownGw = FindArsenalWeapon(ag.Contact, weapon);
                            if (ownGw != null && ownGw.Ammo <= 0) {
                                RemoveGroundWeaponObject(obj, false);
                                return false;
                            }
                        }
                    } catch { }
                }

                // 2) Exigir un cadaver enemigo real y no saqueado pegado al arma (<= 2.6m) y compatible con esa arma.
                float bestDeadDist = 2.61f;
                if (nearPeds != null) {
                    for (int i = 0; i < nearPeds.Length; i++) {
                        Ped p = nearPeds[i];
                        if (!Exists(p)) continue;
                        if (p.isDead) {
                            if (!IsActiveGuardPed(p) && !IsSamePed(p, Player.Character) && !IsPedAlreadyLooted(p)) {
                                try {
                                    float dd = p.Position.DistanceTo(oPos);
                                    if (dd < bestDeadDist) {
                                        Weapon deadW = DetectDroppedFirearmFromDeadPed(p);
                                        if (deadW == Weapon.Unarmed || deadW == weapon || GetWeaponFamily(deadW) == GetWeaponFamily(weapon)) {
                                            bestDeadDist = dd;
                                            matchedDead = p;
                                        }
                                    }
                                } catch { }
                            }
                            continue;
                        }
                        if (searcher != null && Exists(searcher.Ped) && IsSamePed(p, searcher.Ped)) continue;
                        try {
                            if (p.Position.DistanceTo(oPos) <= 0.85f && p.Weapons.Current == weapon) {
                                return false;
                            }
                        } catch { }
                    }
                }

                if (!Exists(matchedDead)) {
                    for (int gi = 0; gi < activeGuards.Count; gi++) {
                        GuardEntry ag = activeGuards[gi];
                        if (ag != null && Exists(ag.Ped) && !ag.Ped.isDead) {
                            try {
                                if (ag.Ped.Position.DistanceTo(oPos) <= 3.0f) {
                                    MarkIgnoredEmptyWeaponObject(obj);
                                    break;
                                }
                            } catch { }
                        }
                    }
                    return false;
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
            MarkGroundSpotLooted(pickupPos);

            if (groundObj != null) {
                RemoveGroundWeaponObject(groundObj, true);
            }

            // Eliminar/ocultar tambien cualquier objeto fisico de arma del mismo tipo/familia en el punto saqueado.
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
                                RemoveGroundWeaponObject(o, true);
                                break;
                            }
                        } catch { }
                    }
                }
            } catch { }

            if (Exists(deadPed)) {
                MarkPedLooted(deadPed);
                try { MarkGroundSpotLooted(deadPed.Position); } catch { }
                try { deadPed.Weapons.RemoveAll(); } catch { }
                try { lastKnownPedWeapon.Remove(deadPed.GetHashCode()); } catch { }
            }

            // Marcar cualquier cadaver pegado al arma fisica recogida para evitar doble saqueo.
            try {
                Ped[] nearDead = World.GetPeds(pickupPos, 4.5f);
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
                // Animacion realista de agacharse + recoger del suelo (nativas oficiales de GTA IV).
                try { GTA.Native.Function.Call("SET_CHAR_DUCKING_TIMED", g.Ped, 900); } catch { }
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

            if (scavengeObjectsCooldownMs > 0.0) {
                scavengeObjectsCooldownMs = Math.Max(0.0, scavengeObjectsCooldownMs - deltaMs);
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

            bool hasNearbyUnlootedDead = false;
            if (sharedNearPeds != null) {
                for (int pi = 0; pi < sharedNearPeds.Length; pi++) {
                    Ped sp = sharedNearPeds[pi];
                    if (Exists(sp) && sp.isDead && !IsSamePed(sp, Player.Character) && !IsActiveGuardPed(sp) && !IsPedAlreadyLooted(sp)) {
                        hasNearbyUnlootedDead = true;
                        break;
                    }
                }
            }

            GTA.Object[] allWorldObjects = null;
            bool objectsFetched = false;

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g) || g.MeleeWeaponHidden || g.DrivingToWaypoint || g.EscortState != EscortVehState.None || g.Ped.isInVehicle() || IsGuardRepairing(g) || GetEffectiveTactic(g) == TacticMode.Passive) {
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
                        g.ScavengeCooldownMs = 4000.0;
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

                if (!objectsFetched && scavengeObjectsCooldownMs <= 0.0 && (hasNearbyUnlootedDead || completelyDry)) {
                    objectsFetched = true;
                    scavengeObjectsCooldownMs = 2500.0;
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
                        g.ScavengeCooldownMs = 4000.0;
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

            // Capa 1 (principal): objetos fisicos de armas tirados en el suelo (w_glock..w_psg1) asociados a un cadaver enemigo real.
            if (allObjects != null && allObjects.Length > 0) {
                for (int oi = 0; oi < allObjects.Length; oi++) {
                    GTA.Object o = allObjects[oi];
                    Weapon ow;
                    Ped matchedDead;
                    if (!TryGetFirearmFromGroundObject(o, sharedNearPeds, g, out ow, out matchedDead)) continue;
                    if (!DoesScavengeWeaponHelpGuard(g, completelyDry, ow)) continue;

                    bool claimedByMate = false;
                    for (int m = 0; m < activeGuards.Count; m++) {
                        if (m != guardIndex && activeGuards[m].ScavengeActive) {
                            try {
                                if (activeGuards[m].ScavengeTargetObject != null && activeGuards[m].ScavengeTargetObject.Equals(o)) { claimedByMate = true; break; }
                                if (Exists(matchedDead) && Exists(activeGuards[m].ScavengeTargetPed) && IsSamePed(activeGuards[m].ScavengeTargetPed, matchedDead)) { claimedByMate = true; break; }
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
                        bestDead = matchedDead;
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
                    if (IsGroundSpotAlreadyLooted(dpPos, 1.8f)) continue;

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
                ShowMessage(L(c.Name + " subio a Nivel " + c.Level + "! (+" + levelBonusHealth + " HP, +" + levelBonusAccuracy + " Prec, +" + levelBonusArmor + " Chal" + discountNote + ")", c.Name + " leveled up to Lv." + c.Level + "! (+" + levelBonusHealth + " HP, +" + levelBonusAccuracy + " Acc, +" + levelBonusArmor + " Armor" + discountNote + ")"), 4500);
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

        private float GetEffectiveFormationSpacing() {
            if (groupFormation == 0) return 1.5f;
            if (groupFormation == 1) return Math.Max(1.5f, groupFormationSpacing);
            if (groupFormation >= 2) return 5.0f;
            return 2.0f;
        }

        private float GetEffectiveFormationSeparation() {
            if (groupFormation == 0) return 28.0f;
            if (groupFormation == 1) return 45.0f;
            if (groupFormation >= 2) return 65.0f;
            return 40.0f;
        }

        private void ApplyGroupFormation() {
            if (groupFormation < 0) return;
            // NOTA: No llamar a Player.Group.Formation (SET_GROUP_FORMATION lanza AccessViolationException en GTA IV 1.2.0.59 con ScriptHookDotNet).
            // En su lugar aplicamos presets seguros mediante FormationSpacing y SeparationRange.
            try {
                if (!Player.isPlaying || !Exists(Player.Character)) return;
                Player.Group.FormationSpacing = GetEffectiveFormationSpacing();
                if (currentTactic == TacticMode.Follow) {
                    Player.Group.SeparationRange = GetEffectiveFormationSeparation();
                }
            } catch { }
        }

        private string GetFormationLabel() {
            if (groupFormation < 0) return "Auto";
            if (groupFormation == 0) return L("Cerrada (1.5m)", "Tight (1.5m)");
            if (groupFormation == 1) return L("Normal (" + GetEffectiveFormationSpacing().ToString("0.0", CultureInfo.InvariantCulture) + "m)", "Normal (" + GetEffectiveFormationSpacing().ToString("0.0", CultureInfo.InvariantCulture) + "m)");
            return L("Abierta (5.0m)", "Wide (5.0m)");
        }

        private void CycleGroupFormation() {
            groupFormation++;
            if (groupFormation > 2) groupFormation = -1;
            ApplyGroupFormation();
            if (groupFormation >= 0) {
                for (int i = 0; i < activeGuards.Count; i++) ApplyTacticToGuard(activeGuards[i], currentTactic);
            }
            ShowMessage(L("Formacion de equipo: ", "Squad spacing: ") + GetFormationLabel(), 2200);
            PersistIniSetting("Equipo", "FormacionEquipo", groupFormation.ToString());
            BuildMenuEntries();
        }

        private void ToggleFireDiscipline() {
            fireDisciplineEnabled = !fireDisciplineEnabled;
            if (!fireDisciplineEnabled && fireDisciplineActive) UpdateFireDiscipline();
            ShowMessage(L("Disciplina de fuego: ", "Fire discipline: ") + (fireDisciplineEnabled ? "ON" : "OFF"), 1800);
            PersistIniSetting("Equipo", "DisciplinaDeFuego", fireDisciplineEnabled ? "true" : "false");
            BuildMenuEntries();
        }

        private void ToggleBanter() {
            banterEnabled = !banterEnabled;
            ShowMessage(L("Comentarios de guardias: ", "Guard banter: ") + (banterEnabled ? "ON" : "OFF"), 1800);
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
                ShowMessage(L("No hay guardias activos para seleccionar.", "No active guards to select."), 2000);
                return;
            }
            EnsureSelectedGuardValid();
            if (selectedGuardIndex < 0) selectedGuardIndex = 0;
            else selectedGuardIndex = (selectedGuardIndex + 1) % activeGuards.Count;
            GuardEntry g = GetSelectedGuard();
            if (g != null) {
                vehSelectHeadHudMs = 3500.0;
                ShowMessage(L("Seleccionado: ", "Selected: ") + g.Contact.Name + " (" + g.Contact.RoleName + ")", 1800);
            }
        }

        private void CycleSelectedGuardTactic() {
            GuardEntry g = GetSelectedGuard();
            if (g == null) {
                ShowMessage(L("No hay guardia seleccionado.", "No guard selected."), 2000);
                return;
            }
            if (!Exists(g.Ped) || g.Ped.isDead || g.Downed) {
                ShowMessage(L("El guardia seleccionado no puede recibir ordenes ahora.", "Selected guard cannot take orders right now."), 2200);
                return;
            }

            TacticMode next = TacticMode.Follow;
            // Ciclo individual: Follow -> Hold -> Aggressive -> Passive -> Follow
            TacticMode current = GetEffectiveTactic(g);
            if (current == TacticMode.Follow) next = TacticMode.Hold;
            else if (current == TacticMode.Hold) next = TacticMode.Aggressive;
            else if (current == TacticMode.Aggressive) next = TacticMode.Passive;
            else next = TacticMode.Follow;

            g.HasIndividualTactic = (next != currentTactic);
            g.IndividualTactic = next;
            g.IndividualHold = (next == TacticMode.Hold);
            ApplyTacticToGuard(g, next);
            RestoreGlobalGroupSettingsIfNotHold();
            ShowMessage(g.Contact.Name + " -> " + GetTacticLabel(next) + " (" + GetTacticShortRoleHint(next) + ")", 2400);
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
                activeGuards[i].HasIndividualTactic = false;
                activeGuards[i].IndividualTactic = currentTactic;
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

            ShowMessage(L("Orden: ", "Order: ") + GetTacticLabel(currentTactic) + " (" + GetTacticShortRoleHint(currentTactic) + " | " + activeGuards.Count + ")", 3000);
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
            ShowMessage(L("Estilo de combate: ", "Combat style: ") + label + " (" + activeGuards.Count + L(" guardias)", " guards)"), 2800);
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
            double stepMs = meleeScanMs;
            meleeScanMs = 0.0;

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!Exists(g.Ped) || g.Ped.isDead || g.Downed || g.EscortState != EscortVehState.None || g.ScavengeActive || IsGuardRepairing(g)) continue;

                TacticMode eff = GetEffectiveTactic(g);
                if (eff == TacticMode.Passive) {
                    if (g.MeleeWeaponHidden) ExitGuardMelee(g);
                    continue;
                }

                if (combatStyle == CombatStyleMode.Ranged) {
                    if (g.MeleeWeaponHidden) ExitGuardMelee(g);
                    continue;
                }

                if (combatStyle == CombatStyleMode.Melee) {
                    if (!g.MeleeWeaponHidden) {
                        SaveGuardArsenalAmmo(g);
                        g.MeleeWeaponHidden = true;
                        g.MeleeTaskAssigned = false;
                        g.MeleeRetaskTimerMs = 0.0;
                        g.FollowFireLocked = false;
                        g.FollowFireLockMs = 0.0;
                        try {
                            g.MeleeLastHealth = g.Ped.Health;
                            g.Ped.BlockWeaponSwitching = true;
                            g.Ped.BlockPermanentEvents = false;
                            g.Ped.Weapons.RemoveAll();
                        } catch { }
                        EquipMeleeLoadout(g);
                    }
                    Ped meleeTarget = FindHostilePedNear(g.Ped.Position, 16.0f, false);
                    if (meleeTarget == null) meleeTarget = FindHostilePedNear(Player.Character.Position, 16.0f, true);
                    if (meleeTarget != null) {
                        UpdateGuardMelee(g, meleeTarget, stepMs);
                    } else {
                        // Mantener arma melee equipada sin devolver armas de fuego.
                        g.MeleeTarget = null;
                        g.MeleeTaskAssigned = false;
                        g.MeleeRetaskTimerMs = 0.0;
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

                // En Agresivo (estilo Ambos) pueden usar sus armas libremente sin forzar cambio a punos.
                if (eff == TacticMode.Aggressive) {
                    if (g.MeleeWeaponHidden) ExitGuardMelee(g);
                    continue;
                }

                Ped target = FindMeleeTargetForGuard(g, playerInMelee);
                if (target != null) {
                    UpdateGuardMelee(g, target, stepMs);
                } else {
                    ExitGuardMelee(g);
                }
            }
        }

        private Ped FindMeleeTargetForGuard(GuardEntry g, bool playerInMelee) {
            Vector3 playerPos = Vector3.Zero;
            int wanted = 0;
            try {
                playerPos = Player.Character.Position;
                wanted = Player.WantedLevel;
            } catch { return null; }

            // No pelear a melee si hay un enemigo letal armado cerca o policia 2+ estrellas: prioriza armas de fuego.
            if (wanted >= 2 || FindBestLethalThreatNear(g.Ped.Position, 26.0f, wanted, playerPos) != null) return null;

            TacticMode eff = GetEffectiveTactic(g);
            Vector3 anchor = (eff == TacticMode.Hold && g.HoldPosition != Vector3.Zero) ? g.HoldPosition : g.Ped.Position;
            float maxDist = (eff == TacticMode.Hold) ? 6.5f : 12.0f;

            Ped target = null;
            try {
                Ped[] nearby = World.GetPeds(anchor, maxDist);
                if (nearby != null) {
                    float bestScore = float.MaxValue;
                    for (int i = 0; i < nearby.Length; i++) {
                        Ped cand = nearby[i];
                        if (ClassifyPedThreat(cand, playerPos, wanted) != ThreatLevel.UnarmedAggressor) continue;
                        float d = cand.Position.DistanceTo(anchor);
                        if (d > maxDist) continue;

                        // Prioridad 1: quien acaba de golpear a este guardia concreto (contraataque directo).
                        bool hitThisGuard = false;
                        try {
                            hitThisGuard = GTA.Native.Function.Call<bool>("HAS_CHAR_BEEN_DAMAGED_BY_CHAR", g.Ped, cand, false);
                        } catch { }

                        // Prioridad 2: repartir rivales entre companeros para evitar el limite de atacantes melee de GTA IV.
                        int otherGuardsOnCand = 0;
                        for (int oi = 0; oi < activeGuards.Count; oi++) {
                            GuardEntry other = activeGuards[oi];
                            if (other == g || !IsGuardAvailable(other) || !other.MeleeWeaponHidden) continue;
                            if (other.MeleeTarget != null && Exists(other.MeleeTarget) && IsSamePed(other.MeleeTarget, cand)) {
                                otherGuardsOnCand++;
                            }
                        }

                        float score = d;
                        if (hitThisGuard) score -= 10.0f;
                        else score += otherGuardsOnCand * 5.0f;

                        if (score < bestScore) { bestScore = score; target = cand; }
                    }
                }
            } catch { }

            if (target == null && playerInMelee && eff != TacticMode.Hold) {
                try {
                    Ped targeted = Player.GetTargetedPed();
                    if (Exists(targeted) && ClassifyPedThreat(targeted, playerPos, wanted) == ThreatLevel.UnarmedAggressor && targeted.Position.DistanceTo(playerPos) <= 12.0f) {
                        target = targeted;
                    }
                } catch { }
            }

            return target;
        }

        private void EquipMeleeLoadout(GuardEntry g) {
            try {
                if (IsEquippableWeapon(g.Contact.MeleeWeapon)) {
                    GiveWeaponWithAmmo(g.Ped, g.Contact.MeleeWeapon, true, 1);
                } else {
                    g.Ped.Weapons.Select(Weapon.Unarmed);
                    GTA.Native.Function.Call("SET_CURRENT_CHAR_WEAPON", g.Ped, 0, true);
                }
            } catch {
            }
        }

        private void UpdateGuardMelee(GuardEntry g, Ped target, double stepMs) {
            bool entering = !g.MeleeWeaponHidden;
            int curHp = 0;
            try { curHp = g.Ped.Health; } catch { }

            if (entering) {
                SaveGuardArsenalAmmo(g);
                g.MeleeWeaponHidden = true;
                g.MeleeTaskAssigned = false;
                g.MeleeRetaskTimerMs = 0.0;
                g.MeleeLastHealth = curHp;
                g.FollowFireLocked = false;
                g.FollowFireLockMs = 0.0;
                try {
                    g.Ped.BlockWeaponSwitching = true;
                    // BlockPermanentEvents DEBE ser false en melee: con Weapons.RemoveAll() ya no puede sacar armas de fuego,
                    // y permitir eventos evita que la IA melee de GTA IV se quede bloqueada en guardia recibiendo golpes.
                    g.Ped.BlockPermanentEvents = false;
                    g.Ped.Weapons.RemoveAll();
                } catch {
                }
                EquipMeleeLoadout(g);
                if (g.FloatingDialogueMs <= 0.0) {
                    GuardBanter(g, PickBanter(BanterMeleeCombatLines), "GENERIC_INSULT");
                }
            } else {
                // Evitar que reaparezca un arma de fuego mientras esta en melee y asegurar eventos activos.
                try {
                    g.Ped.BlockPermanentEvents = false;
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

            g.MeleeRetaskTimerMs += stepMs;
            bool lostMeleeTask = false;
            bool tookDamageWhilePassive = false;
            if (!entering && g.MeleeTaskAssigned && !currentTargetGone && !targetChanged) {
                bool inAnyCombat = false;
                try { inAnyCombat = g.Ped.isInMeleeCombat || g.Ped.isInCombat; } catch { }
                if (!inAnyCombat && g.MeleeRetaskTimerMs >= 1000.0) {
                    lostMeleeTask = true;
                } else if (curHp > 0 && g.MeleeLastHealth > 0 && curHp < g.MeleeLastHealth && g.MeleeRetaskTimerMs >= 2200.0) {
                    // Si lleva >2.2s recibiendo golpes (por ejemplo atascado en guardia esperando turno melee), re-forzar ataque.
                    tookDamageWhilePassive = true;
                }
            }
            if (curHp > 0) g.MeleeLastHealth = curHp;

            if (entering || !g.MeleeTaskAssigned || currentTargetGone || targetChanged || lostMeleeTask || tookDamageWhilePassive) {
                g.MeleeTarget = target;
                g.MeleeTaskAssigned = true;
                g.MeleeRetaskTimerMs = 0.0;
                if (tookDamageWhilePassive) {
                    ClearCharDamageMemoryGta4(g.Ped);
                    EquipMeleeLoadout(g);
                }
                try { g.Ped.BlockPermanentEvents = false; } catch { }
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
            g.MeleeRetaskTimerMs = 0.0;
            g.MeleeLastHealth = 0;
            g.MeleeWeaponHidden = false;
            ApplyTacticToGuard(g, GetEffectiveTactic(g));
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

            // 2) Pared o columna real a <= 1.25m usando nativa oficial de GTA IV IS_AREA_OCCUPIED (0x5BE1238D) a altura del pecho.
            try {
                float minZ = origin.Z + 0.65f;
                float maxZ = origin.Z + 1.65f;
                for (int k = 0; k < 8; k++) {
                    double angle = k * (Math.PI / 4.0);
                    float dx = (float)Math.Cos(angle);
                    float dy = (float)Math.Sin(angle);
                    float wx = origin.X + dx * 1.05f;
                    float wy = origin.Y + dy * 1.05f;
                    bool wallHit = GTA.Native.Function.Call<bool>(
                        "IS_AREA_OCCUPIED",
                        wx - 0.30f, wy - 0.30f, minZ,
                        wx + 0.30f, wy + 0.30f, maxZ,
                        true, true, false, true, false);
                    if (!wallHit) continue;

                    // Comprobar que el lado opuesto esta despejado para no recostarse contra nada raro.
                    float fx = origin.X - dx * 1.05f;
                    float fy = origin.Y - dy * 1.05f;
                    bool frontBlocked = GTA.Native.Function.Call<bool>(
                        "IS_AREA_OCCUPIED",
                        fx - 0.30f, fy - 0.30f, minZ,
                        fx + 0.30f, fy + 0.30f, maxZ,
                        true, false, false, false, false);
                    if (frontBlocked) continue;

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
            if (ammoAnimGuard == g || g.MeleeWeaponHidden || IsGuardRepairing(g)) return;
            try {
                Vector3 playerPos = Player.Character.Position;
                int wanted = 0;
                try { wanted = Player.WantedLevel; } catch { }
                Vector3 holdPos = (g.HoldPosition != Vector3.Zero) ? g.HoldPosition : g.Ped.Position;
                float distFromHold = g.Ped.Position.DistanceTo(holdPos);

                // Control estricto de perimetro: si el guardia se alejo >12m de su puesto, regresa de inmediato.
                if (!g.Ped.isInVehicle() && distFromHold > 12.0f && distFromHold < 35.0f) {
                    StopHoldIdleAnim(g);
                    g.Ped.Task.ClearAll();
                    g.Ped.Task.RunTo(holdPos, true);
                    return;
                }

                // Defender solo dispara a amenazas LETALES dentro de su perimetro (nunca a civiles desarmados).
                Ped lethal = FindBestLethalThreatNear(holdPos, 32.0f, wanted, playerPos);
                if (lethal == null && playerPos.DistanceTo(holdPos) <= 22.0f) {
                    lethal = FindBestLethalThreatNear(playerPos, 22.0f, wanted, playerPos);
                }

                if (lethal != null) {
                    StopHoldIdleAnim(g);
                    g.Ped.BlockPermanentEvents = false;
                    ApplyGuardCoverProfile(g.Ped, true, true, true, true);
                    g.Ped.SetDefensiveArea(holdPos, 14.0f);
                    bool alreadyEngaged = false;
                    try {
                        alreadyEngaged = g.Ped.isShooting || g.Ped.isInCombat || GTA.Native.Function.Call<bool>("IS_PED_IN_COVER", g.Ped);
                    } catch { }
                    if (!alreadyEngaged) {
                        g.Ped.Task.ClearAll();
                        g.Ped.Task.FightAgainst(lethal, 10000);
                    }
                } else if (!g.Ped.isInVehicle() && healStage == HealStage.None && reviveStage == 0) {
                    // Si un civil desarmado se acerca justo al puesto en estilo A distancia, intimidarlo sin disparar.
                    if (combatStyle == CombatStyleMode.Ranged && fireDisciplineEnabled) {
                        try {
                            Ped[] closePeds = World.GetPeds(holdPos, 6.5f);
                            if (closePeds != null) {
                                for (int ci = 0; ci < closePeds.Length; ci++) {
                                    if (ClassifyPedThreat(closePeds[ci], playerPos, wanted) == ThreatLevel.UnarmedAggressor) {
                                        IntimidateSingleUnarmedPed(closePeds[ci]);
                                    }
                                }
                            }
                        } catch { }
                    }

                    // Si alguien lo empujo o se alejo de su punto de defensa, volver a HoldPosition antes de animar.
                    if (distFromHold > 1.8f && distFromHold < 25.0f) {
                        g.HoldIdleAnimActive = false;
                        g.HoldIdleTimerMs = 0.0;
                        try {
                            g.Ped.Task.ClearAll();
                            g.Ped.Task.GoTo(holdPos);
                        } catch { }
                        return;
                    }

                    // Sin combate en modo Defender: mantener calma y alternar animaciones ambientales en su punto asignado.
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
            if (mode == TacticMode.Aggressive || mode == TacticMode.Hold || mode == TacticMode.Passive) {
                g.VehDisciplineLocked = false;
            }
            g.FollowFireLocked = false;
            if (mode != TacticMode.Passive && g.PassiveHolstered) {
                g.PassiveHolstered = false;
                if (!g.MeleeWeaponHidden && combatStyle != CombatStyleMode.Melee && IsEquippableWeapon(g.Contact.PrimaryWeapon)) {
                    try { g.Ped.Weapons.Select(g.Contact.PrimaryWeapon); } catch { }
                }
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
                    g.Ped.WillDoDrivebys = true;
                    if (!g.MeleeWeaponHidden) {
                        g.Ped.Task.ClearAll();
                    } else {
                        g.MeleeTaskAssigned = false;
                    }
                    try {
                        GTA.Native.Function.Call("REMOVE_CHAR_DEFENSIVE_AREA", g.Ped);
                        GTA.Native.Function.Call("SET_CHAR_WILL_DO_DRIVEBYS", g.Ped, true);
                        ApplyGuardCoverProfile(g.Ped, true, true, true, true);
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
                    g.Ped.WillDoDrivebys = true;
                    if (!g.MeleeWeaponHidden) {
                        g.Ped.Task.ClearAll();
                    } else {
                        g.MeleeTaskAssigned = false;
                    }
                    g.Ped.SetDefensiveArea(g.HoldPosition, 14.0f);
                    try {
                        GTA.Native.Function.Call("SET_CHAR_WILL_DO_DRIVEBYS", g.Ped, true);
                        ApplyGuardCoverProfile(g.Ped, true, true, true, true);
                    } catch {
                    }
                    if (!g.MeleeWeaponHidden) {
                        g.Ped.Task.GuardCurrentPosition();
                        OrderDefensiveCover(g);
                    }
                } else if (mode == TacticMode.Aggressive) {
                    if (!Player.Group.isMember(g.Ped)) {
                        Player.Group.AddMember(g.Ped, true);
                    }
                    SetGroupFollowNever(false);
                    Player.Group.SeparationRange = 65.0f;
                    g.Ped.BlockPermanentEvents = false;
                    g.Ped.WillDoDrivebys = true;
                    if (!g.MeleeWeaponHidden) {
                        g.Ped.Task.ClearAll();
                    } else {
                        g.MeleeTaskAssigned = false;
                    }
                    try {
                        GTA.Native.Function.Call("REMOVE_CHAR_DEFENSIVE_AREA", g.Ped);
                        GTA.Native.Function.Call("SET_CHAR_WILL_DO_DRIVEBYS", g.Ped, true);
                        ApplyGuardCoverProfile(g.Ped, true, true, false, true);
                    } catch {
                    }
                    if (!g.MeleeWeaponHidden) {
                        g.Ped.Task.FightAgainstHatedTargets(55.0f);
                    }
                } else {
                    // Pasivo: alto el fuego total, arma enfundada, cero ataques (ni con 2+ estrellas), siguen y se cubren.
                    if (g.MeleeWeaponHidden) ExitGuardMelee(g);
                    if (!Player.Group.isMember(g.Ped)) {
                        Player.Group.AddMember(g.Ped, true);
                    }
                    SetGroupFollowNever(false);
                    Player.Group.SeparationRange = 35.0f;
                    g.Ped.BlockPermanentEvents = true;
                    g.Ped.WillDoDrivebys = false;
                    g.Ped.ChangeRelationship(RelationshipGroup.Cop, Relationship.Neutral);
                    g.Ped.Task.ClearAll();
                    try {
                        GTA.Native.Function.Call("REMOVE_CHAR_DEFENSIVE_AREA", g.Ped);
                        if (!g.Ped.isInVehicle()) {
                            g.Ped.Weapons.Select(Weapon.Unarmed);
                            g.PassiveHolstered = true;
                        }
                        GTA.Native.Function.Call("SET_CHAR_WILL_DO_DRIVEBYS", g.Ped, false);
                        ApplyGuardCoverProfile(g.Ped, true, true, false, false);
                    } catch {
                    }
                }
            } catch {
            }
        }

        private void ComputeWeaponAmmoPurchase(Weapon w, int currentAmmo, out int addAmmo, out int cost) {
            addAmmo = 0;
            cost = 0;
            if (!IsFirearmType(w)) return;
            int max = GetMaxAmmoForWeapon(w);
            int missing = max - Math.Max(0, currentAmmo);
            if (missing <= 0) return;
            int pack = GetPackAmmoForWeapon(w);
            addAmmo = Math.Min(pack, missing);
            int fullCost = GetAmmoPackCostForWeapon(w);
            if (fullCost <= 0) {
                cost = 0;
            } else if (addAmmo >= pack) {
                cost = fullCost;
            } else {
                cost = Math.Max(15, (int)Math.Ceiling(fullCost * ((double)addAmmo / (double)Math.Max(1, pack))));
            }
        }

        private int ComputeGuardAmmoRefillCost(GuardContact c, out int weaponsNeeding) {
            weaponsNeeding = 0;
            if (c == null) return 0;
            EnsureArsenalFromLegacy(c);
            int total = 0;
            for (int i = 0; i < c.Arsenal.Count; i++) {
                GuardWeapon gw = c.Arsenal[i];
                if (gw == null || !IsFirearmType(gw.Type)) continue;
                int add, cost;
                ComputeWeaponAmmoPurchase(gw.Type, gw.Ammo, out add, out cost);
                if (add > 0) {
                    weaponsNeeding++;
                    total += cost;
                }
            }
            return total;
        }

        private string BuildAmmoRefillBreakdown() {
            if (!enableLimitedAmmo || activeGuards.Count == 0) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;
                EnsureArsenalFromLegacy(g.Contact);
                StringBuilder line = new StringBuilder();
                for (int ai = 0; ai < g.Contact.Arsenal.Count; ai++) {
                    GuardWeapon gw = g.Contact.Arsenal[ai];
                    if (gw == null || !IsFirearmType(gw.Type)) continue;
                    int add, cost;
                    ComputeWeaponAmmoPurchase(gw.Type, gw.Ammo, out add, out cost);
                    if (add <= 0) continue;
                    if (line.Length > 0) line.Append(", ");
                    line.Append(GetShortWeaponName(gw.Type)).Append(" +").Append(add).Append(" ($").Append(cost).Append(")");
                }
                if (line.Length > 0) {
                    if (sb.Length > 0) sb.Append("\n");
                    sb.Append(g.Contact.Name).Append(": ").Append(line.ToString());
                }
            }
            return sb.ToString();
        }

        private int CountGuardsNeedingAmmo() {
            if (!enableLimitedAmmo) return 0;
            int n = 0;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;
                int wNeed;
                ComputeGuardAmmoRefillCost(g.Contact, out wNeed);
                if (wNeed > 0) n++;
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
            if (w == Weapon.SMG_Uzi) return ammoCostUzi;
            if (w == Weapon.SMG_MP5) return ammoCostSMG;
            if (w == Weapon.Shotgun_Basic) return ammoCostShotgun;
            if (w == Weapon.Shotgun_Baretta) return ammoCostCombatShotgun;
            if (w == Weapon.Rifle_AK47) return ammoCostAK47;
            if (w == Weapon.Rifle_M4) return ammoCostM4;
            if (w == Weapon.SniperRifle_M40A1) return ammoCostSniper;
            if (w == Weapon.SniperRifle_Basic) return ammoCostCombatSniper;
            return costAmmoPack;
        }

        private int GetTotalAmmoPackCost() {
            if (!enableLimitedAmmo) return 0;
            int total = 0;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;
                int wNeed;
                total += ComputeGuardAmmoRefillCost(g.Contact, out wNeed);
            }
            return total;
        }

        private void TryBuyAmmo() {
            CleanupGuards();
            if (playerMeleeActive) {
                ShowMessage(L("Termina la pelea cuerpo a cuerpo antes de comprar municion.", "Finish the melee fight before buying ammo."), 3000);
                return;
            }
            if (!enableLimitedAmmo) {
                ShowMessage(L("La municion limitada esta desactivada en el INI.", "Limited ammo is disabled in the INI."), 3000);
                return;
            }
            if (activeGuards.Count == 0) {
                ShowMessage(L("No tienes guardaespaldas a los que recargar.", "You have no bodyguards to refill."), 2500);
                return;
            }

            SyncActiveContacts();
            List<GuardEntry> needy = new List<GuardEntry>();
            int totalCost = 0;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;
                int wNeed;
                int gCost = ComputeGuardAmmoRefillCost(g.Contact, out wNeed);
                if (wNeed > 0) {
                    needy.Add(g);
                    totalCost += gCost;
                }
            }

            if (needy.Count == 0) {
                ShowMessage(L("Todo el equipo tiene la municion llena.", "Your whole squad already has full ammo."), 3000);
                return;
            }

            if (!CanAfford(totalCost)) return;

            Player.Money -= totalCost;
            int refilledWeapons = 0;
            for (int i = 0; i < needy.Count; i++) {
                GuardEntry g = needy[i];
                GuardContact c = g.Contact;
                EnsureArsenalFromLegacy(c);
                for (int ai = 0; ai < c.Arsenal.Count; ai++) {
                    GuardWeapon gw = c.Arsenal[ai];
                    if (gw == null || !IsFirearmType(gw.Type)) continue;
                    int add, wCost;
                    ComputeWeaponAmmoPurchase(gw.Type, gw.Ammo, out add, out wCost);
                    if (add <= 0) continue;
                    gw.Ammo = ClampInt(gw.Ammo + add, 0, GetMaxAmmoForWeapon(gw.Type));
                    ApplyWeaponAmmo(g.Ped, gw.Type, gw.Ammo);
                    refilledWeapons++;
                }
                SyncPrimarySecondary(c);
            }
            SaveRosterIfEnabled();
            ShowMessage(L("Municion repuesta (" + refilledWeapons + " arma(s) / " + needy.Count + " guardia(s)): -$" + totalCost + ".", "Ammo refilled (" + refilledWeapons + " weapon(s) / " + needy.Count + " guard(s)): -$" + totalCost + "."), 3500);
        }

        private void TryShareAmmo() {
            CleanupGuards();
            if (playerMeleeActive) {
                ShowMessage(L("Termina la pelea cuerpo a cuerpo antes de ceder municion.", "Finish the melee fight before sharing ammo."), 3000);
                return;
            }
            if (!enableLimitedAmmo) {
                ShowMessage(L("La municion limitada esta desactivada en el INI.", "Limited ammo is disabled in the INI."), 3000);
                return;
            }
            if (activeGuards.Count == 0) {
                ShowMessage(L("No tienes guardaespaldas activos a los que ceder municion.", "No active bodyguards to share ammo with."), 2500);
                return;
            }

            Weapon weapon = Weapon.Unarmed;
            try {
                weapon = Player.Character.Weapons.CurrentType;
            } catch {
            }
            if (!IsAmmoWeapon(weapon)) {
                ShowMessage(L("Equipa un arma que use municion para ceder balas.", "Equip a firearm to share ammo."), 3000);
                return;
            }

            GTA.value.Weapon playerSlot = null;
            try {
                playerSlot = Player.Character.Weapons.FromType(weapon);
            } catch {
            }
            if (playerSlot == null || !playerSlot.isPresent) {
                ShowMessage(L("No tienes esa arma equipada.", "You don't have that weapon equipped."), 3000);
                return;
            }

            int playerAmmo = Math.Max(0, playerSlot.Ammo);
            if (playerAmmo <= 0) {
                ShowMessage(L("No te queda municion de " + GetShortWeaponName(weapon) + ".", "You have no " + GetShortWeaponName(weapon) + " ammo left."), 3000);
                return;
            }

            int requested = ammoShareMax;
            if (requested < 1) {
                ShowMessage(L("La cantidad de balas a ceder esta desactivada en el INI.", "Ammo sharing amount is disabled in the INI."), 3000);
                return;
            }

            GuardEntry g = GetSelectedGuard();
            if (g == null) {
                if (activeGuards.Count == 1) {
                    selectedGuardIndex = 0;
                    g = activeGuards[0];
                } else {
                    ShowMessage(L("Selecciona primero al companero con " + keySelectGuard + " para cederle municion.", "Select a guard first with " + keySelectGuard + " to share ammo."), 3200);
                    return;
                }
            }
            if (!IsGuardAvailable(g)) {
                ShowMessage(L("No puedes ceder municion a " + g.Contact.Name + " en este momento.", "Cannot share ammo with " + g.Contact.Name + " right now."), 3000);
                return;
            }

            int guardAmmo = ReadWeaponAmmoRaw(g.Ped, weapon);
            if (guardAmmo < 0) {
                ShowMessage(L(g.Contact.Name + " no tiene " + GetShortWeaponName(weapon) + ". Cambia de companero con " + keySelectGuard + " o dale el arma en Equipo > Arsenal.", g.Contact.Name + " doesn't have " + GetShortWeaponName(weapon) + ". Switch guard with " + keySelectGuard + " or give it in Squad > Loadout."), 3800);
                return;
            }

            int currentAmmo = guardAmmo;
            int capacity = Math.Max(0, GetMaxAmmoForWeapon(weapon) - currentAmmo);
            int give = Math.Min(requested, Math.Min(capacity, playerAmmo));
            if (give <= 0) {
                ShowMessage(L(g.Contact.Name + " ya tiene la municion llena.", g.Contact.Name + " already has full ammo."), 3000);
                return;
            }

            try {
                playerSlot.Ammo = playerAmmo - give;
            } catch {
                ShowMessage(L("No se pudo descontar la municion del jugador.", "Could not deduct player ammo."), 3000);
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
            ShowMessage(L("Cediste " + give + " balas de " + GetShortWeaponName(weapon) + " a " + g.Contact.Name + " | Te quedan " + (playerAmmo - give) + ".", "Shared " + give + " " + GetShortWeaponName(weapon) + " rounds with " + g.Contact.Name + " | Left: " + (playerAmmo - give) + "."), 4200);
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
                ShowMessage(L("No tienes guardaespaldas que despedir.", "You have no bodyguards to dismiss."), 2500);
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
                ShowMessage(L(count + " guardia(s) en reserva. Usa " + keyCall + " o " + keyMenu + " > Agenda para llamarlos.", count + " guard(s) moved to reserve. Press " + keyCall + " or " + keyMenu + " > Roster to call them."), 3500);
            } else {
                ShowMessage(L("Has despedido a " + count + " guardaespaldas.", "Dismissed " + count + " bodyguard(s)."), 3000);
            }
        }

        private void DismissClosestGuard() {
            CleanupGuards();
            if (activeGuards.Count == 0) {
                ShowMessage(L("No tienes guardaespaldas que despedir.", "You have no bodyguards to dismiss."), 2500);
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
                ShowMessage(L("Ese guardia ya no esta activo.", "That guard is no longer active."), 2500);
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
                ShowMessage(L(name + " en reserva (" + keyMenu + " > Agenda / " + keyCall + " para llamar) | Activos: " + activeGuards.Count + "/" + maxGuards, name + " moved to reserve (" + keyMenu + " > Roster / " + keyCall + " to call) | Active: " + activeGuards.Count + "/" + maxGuards), 3500);
            } else {
                ShowMessage(L(name + " despedido | Activos: " + activeGuards.Count + "/" + maxGuards, name + " dismissed | Active: " + activeGuards.Count + "/" + maxGuards), 3000);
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
                ShowMessage(L("No puedes dar orden a ese guardia ahora.", "Cannot give orders to that guard right now."), 2500);
                return;
            }
            g.IndividualHold = false;
            try {
                if (!Player.Group.isMember(g.Ped)) Player.Group.AddMember(g.Ped, true);
                g.Ped.BlockPermanentEvents = false;
                g.Ped.Task.ClearAll();
                g.Ped.Task.RunTo(Player.Character.Position, true);
            } catch { }
            ShowMessage(L(g.Contact.Name + " va hacia ti.", g.Contact.Name + " is moving to you."), 2000);
            BuildMenuEntries();
        }

        private void OrderGuardHoldHere(int index) {
            CleanupGuards();
            if (index < 0 || index >= activeGuards.Count) return;
            GuardEntry g = activeGuards[index];
            if (!Exists(g.Ped) || g.Ped.isDead || g.Downed) {
                ShowMessage(L("No puedes dar orden a ese guardia ahora.", "Cannot give orders to that guard right now."), 2500);
                return;
            }
            g.IndividualHold = true;
            g.HasIndividualTactic = true;
            g.IndividualTactic = TacticMode.Hold;
            ApplyTacticToGuard(g, TacticMode.Hold);
            RestoreGlobalGroupSettingsIfNotHold();
            ShowMessage(L(g.Contact.Name + " mantiene esta posicion.", g.Contact.Name + " is holding this position."), 2500);
            BuildMenuEntries();
        }

        private void OrderGuardResumeGlobal(int index) {
            CleanupGuards();
            if (index < 0 || index >= activeGuards.Count) return;
            GuardEntry g = activeGuards[index];
            if (!Exists(g.Ped) || g.Ped.isDead || g.Downed) {
                ShowMessage(L("No puedes dar orden a ese guardia ahora.", "Cannot give orders to that guard right now."), 2500);
                return;
            }
            g.IndividualHold = false;
            g.HasIndividualTactic = false;
            g.IndividualTactic = currentTactic;
            ApplyTacticToGuard(g, currentTactic);
            ShowMessage(L(g.Contact.Name + " vuelve a la tactica global (" + GetTacticLabel(currentTactic) + ").", g.Contact.Name + " returned to global tactic (" + GetTacticLabel(currentTactic) + ")."), 2500);
            BuildMenuEntries();
        }

        private void OrderHealSpecificGuard(int index) {
            CleanupGuards();
            if (index < 0 || index >= activeGuards.Count) return;
            GuardEntry target = activeGuards[index];
            if (!Exists(target.Ped) || target.Ped.isDead || target.Downed) {
                ShowMessage(L("Ese guardia no puede ser curado ahora.", "That guard cannot be healed right now."), 2500);
                return;
            }
            if (target.Ped.Health >= target.Contact.MaxHealth) {
                ShowMessage(L(target.Contact.Name + " ya esta al maximo de vida.", target.Contact.Name + " is already at full health."), 2500);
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
