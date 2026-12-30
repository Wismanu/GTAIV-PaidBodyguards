using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GTA;

namespace PaidBodyguardsMod {

    public partial class PaidBodyguards {


        private void TryStartMedicHeal(bool isAutoEmergency) {
            TryStartMedicHealForTarget(null, isAutoEmergency);
        }

        private void TryStartMedicHealForTarget(GuardEntry forcedTarget, bool isAutoEmergency) {
            CleanupGuards();
            if (reviveVictim != null) {
                ShowMessage(L("Ya hay una reanimacion en curso.", "A stabilization/revive is already in progress."), 2500);
                return;
            }
            if (healStage != HealStage.None) {
                if (!isAutoEmergency) {
                    ShowMessage(L("El medico ya esta atendiendo una curacion...", "The medic is already attending a heal..."), 2000);
                }
                return;
            }

            if (medicCooldownMs > 0.0) {
                if (!isAutoEmergency) {
                    int secsLeft = (int)Math.Ceiling(medicCooldownMs / 1000.0);
                    ShowMessage(L("Medico preparando equipo (" + secsLeft + "s).", "Medic prepping gear (" + secsLeft + "s)."), 2500);
                }
                return;
            }

            List<GuardEntry> medics = new List<GuardEntry>();
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry m = activeGuards[i];
                if (IsGuardAvailableMedic(m)) medics.Add(m);
            }

            if (medics.Count == 0) {
                if (!isAutoEmergency) {
                    ShowMessage(L("No tienes medico o elite disponible para curar.", "No Medic or Elite available to heal."), 3800);
                }
                return;
            }

            // Pick target: forced target, then player, then wounded guard (manual).
            bool targetIsPlayer = false;
            GuardEntry targetGuard = null;
            if (forcedTarget != null && Exists(forcedTarget.Ped) && !forcedTarget.Ped.isDead && !forcedTarget.Downed) {
                targetGuard = forcedTarget;
            } else if (Player.Character.Health < 190) {
                targetIsPlayer = true;
            } else if (!isAutoEmergency && medicCanHealGuards) {
                targetGuard = FindMostWoundedGuard();
            }

            if (!targetIsPlayer && targetGuard == null) {
                if (!isAutoEmergency) {
                    ShowMessage(L("Nadie necesita primeros auxilios ahora.", "Nobody needs first aid right now."), 2500);
                }
                return;
            }

            Ped targetPed = targetIsPlayer ? Player.Character : targetGuard.Ped;
            Vector3 targetPos = targetPed.Position;

            // Find closest medic with medkits within medicMaxDistance
            GuardEntry chosenMedic = null;
            float bestDist = medicMaxDistance + 0.01f;
            bool anyHasMedkit = false;

            for (int i = 0; i < medics.Count; i++) {
                GuardEntry m = medics[i];
                if (m == targetGuard) continue; // Prefer another medic if healing a medic
                if (m.Contact.Medkits <= 0) continue;
                anyHasMedkit = true;
                float d = m.Ped.Position.DistanceTo(targetPos);
                if (d < bestDist) {
                    bestDist = d;
                    chosenMedic = m;
                }
            }

            // Allow a medic to heal himself if no other medic is available
            if (chosenMedic == null && !targetIsPlayer && targetGuard != null && CanDoMedical(targetGuard.Contact) && targetGuard.Contact.Medkits > 0 && !targetGuard.Downed) {
                anyHasMedkit = true;
                chosenMedic = targetGuard;
            }

            if (chosenMedic == null) {
                if (!isAutoEmergency) {
                    if (!anyHasMedkit) {
                        ShowMessage(L("Sin botiquines. Recargalos con un Reclutador en los callejones ($" + costMedkitRefill + " c/u).", "Out of medkits. Refill them at any Recruiter ($" + costMedkitRefill + " each)."), 3800);
                    } else {
                        ShowMessage(L("El medico esta demasiado lejos (max " + (int)medicMaxDistance + "m).", "The medic is too far away (max " + (int)medicMaxDistance + "m)."), 3000);
                    }
                }
                return;
            }

            healMedic = chosenMedic;
            healTargetGuard = targetGuard;
            healTargetIsPlayer = targetIsPlayer;
            healStageElapsedMs = 0.0;
            healMedicWasInGroup = false;

            try {
                healMedicWasInGroup = Player.Group.isMember(chosenMedic.Ped);
            } catch {
            }

            string targetLabel = targetIsPlayer ? "ti" : targetGuard.Contact.Name;
            if (isAutoEmergency) {
                ShowMessage(L("Emergencia! " + chosenMedic.Contact.Name + " viene a curarte!", "Emergency! " + chosenMedic.Contact.Name + " is coming to heal you!"), 3000);
            } else {
                ShowMessage(L(chosenMedic.Contact.Name + " va a atender a " + targetLabel + "...", chosenMedic.Contact.Name + " is heading to heal " + targetLabel + "..."), 2500);
            }

            bool selfHeal = (!targetIsPlayer && chosenMedic == targetGuard);
            bool inVeh = false;
            try {
                inVeh = chosenMedic.Ped.isInVehicle() || targetPed.isInVehicle();
            } catch {
            }

            if (selfHeal || inVeh || chosenMedic.Ped.Position.DistanceTo(targetPos) <= 2.4f) {
                BeginMedicHealAnimation();
            } else {
                healStage = HealStage.Approaching;
                try {
                    if (healMedicWasInGroup) {
                        Player.Group.RemoveMember(chosenMedic.Ped);
                    }
                    chosenMedic.Ped.Task.ClearAll();
                    chosenMedic.Ped.Task.RunTo(targetPos, true);
                } catch {
                    BeginMedicHealAnimation();
                }
            }
        }

        private void BeginMedicHealAnimation() {
            if (healMedic == null || !Exists(healMedic.Ped) || healMedic.Ped.isDead) {
                CancelMedicHeal();
                return;
            }

            Ped patientPed = healTargetIsPlayer ? Player.Character : (healTargetGuard != null ? healTargetGuard.Ped : null);
            if (!Exists(patientPed) || patientPed.isDead || (healTargetGuard != null && healTargetGuard.Downed)) {
                CancelMedicHeal();
                return;
            }

            healStage = HealStage.Animating;
            healStageElapsedMs = 0.0;

            bool selfHeal = (!healTargetIsPlayer && healMedic == healTargetGuard);
            bool medicInVeh = false;
            bool patientInVeh = false;
            try {
                medicInVeh = healMedic.Ped.isInVehicle();
                patientInVeh = patientPed.isInVehicle();
            } catch {
            }

            if (!medicInVeh) {
                try {
                    if (!selfHeal && !patientInVeh) {
                        healMedic.Ped.Task.TurnTo(patientPed);
                    }
                    if (medicAnimSet != null && animMedicClipName.Length > 0) {
                        healMedic.Ped.Task.PlayAnimation(medicAnimSet, animMedicClipName, 4.0f, upperBodyAnimFlags);
                    }
                } catch {
                }
            }

            if (!selfHeal && !patientInVeh) {
                try {
                    if (!medicInVeh) {
                        patientPed.Task.TurnTo(healMedic.Ped);
                    }
                    if (patientAnimSet != null && animPatientClipName.Length > 0) {
                        patientPed.Task.PlayAnimation(patientAnimSet, animPatientClipName, 4.0f, upperBodyAnimFlags);
                    }
                } catch {
                }
            }
        }

        private void UpdateMedicHeal(double deltaMs) {
            if (healMedic == null || !Exists(healMedic.Ped) || healMedic.Ped.isDead) {
                CancelMedicHeal();
                return;
            }

            Ped patientPed = healTargetIsPlayer ? Player.Character : (healTargetGuard != null ? healTargetGuard.Ped : null);
            if (!Exists(patientPed) || patientPed.isDead || (healTargetGuard != null && healTargetGuard.Downed)) {
                CancelMedicHeal();
                return;
            }

            healStageElapsedMs += deltaMs;

            if (healStage == HealStage.Approaching) {
                float dist = healMedic.Ped.Position.DistanceTo(patientPed.Position);
                if (dist <= 2.4f) {
                    BeginMedicHealAnimation();
                    return;
                }
                if (healStageElapsedMs >= 8000.0) {
                    ShowMessage(L(healMedic.Contact.Name + " no pudo alcanzarte a tiempo.", healMedic.Contact.Name + " couldn't reach you in time."), 2500);
                    CancelMedicHeal();
                    return;
                }
                // Update run destination periodically so the medic tracks a moving player
                try {
                    if (((int)healStageElapsedMs % 1000) < 260 && !healMedic.Ped.isInVehicle()) {
                        healMedic.Ped.Task.RunTo(patientPed.Position, true);
                    }
                } catch {
                }
            } else if (healStage == HealStage.Animating) {
                if (healStageElapsedMs >= (healAnimDurationSec * 1000.0)) {
                    CompleteMedicHeal();
                }
            }
        }

        private void CompleteMedicHeal() {
            GuardEntry medic = healMedic;
            GuardEntry targetGuard = healTargetGuard;
            bool targetIsPlayer = healTargetIsPlayer;
            bool restoreGroup = healMedicWasInGroup;

            ResetHealState();

            if (medic == null || !Exists(medic.Ped) || medic.Ped.isDead) return;
            Ped patientPed = targetIsPlayer ? Player.Character : (targetGuard != null ? targetGuard.Ped : null);
            if (!Exists(patientPed) || patientPed.isDead) {
                RestoreMedicAfterHeal(medic, restoreGroup);
                return;
            }

            // Spend 1 medkit
            if (medic.Contact.Medkits <= 0) {
                RestoreMedicAfterHeal(medic, restoreGroup);
                return;
            }
            medic.Contact.Medkits--;
            medicCooldownMs = medicCooldownSec * 1000.0;

            string healedLabel;
            if (targetIsPlayer) {
                try {
                    if (Player.Character.Health < 200) {
                        Player.Character.Health = 200;
                    }
                    if (!Player.Character.isInVehicle()) {
                        Player.Character.Task.ClearAll();
                    }
                } catch {
                }
                healedLabel = "Te ha curado " + medic.Contact.Name;
            } else {
                try {
                    targetGuard.Ped.MaxHealth = targetGuard.Contact.MaxHealth;
                    targetGuard.Ped.Health = targetGuard.Contact.MaxHealth;
                    targetGuard.Contact.Health = targetGuard.Contact.MaxHealth;
                    if (!targetGuard.Ped.isInVehicle()) {
                        targetGuard.Ped.Task.ClearAll();
                    }
                } catch {
                }
                healedLabel = medic.Contact.Name + " curo a " + targetGuard.Contact.Name;
            }

            RestoreMedicAfterHeal(medic, restoreGroup);
            medic.Contact.HealsDone++;
            AwardGuardXp(medic, xpPerMedicHeal);
            SaveRosterIfEnabled();

            string kitInfo = " (botiquines: " + medic.Contact.Medkits + "/" + medic.Contact.MaxMedkits + ")";
            if (medic.Contact.Medkits == 0) {
                kitInfo = " (sin botiquines! Recarga con un Reclutador)";
            }
            ShowMessage(healedLabel + kitInfo, 3800);
            GuardBanter(medic, PickBanter(BanterMedicLines), "GENERIC_HI");
            if (targetGuard != null) {
                GuardBanter(targetGuard, PickBanter(BanterHealedLines), "GENERIC_THANKS");
                AdjustGuardLoyalty(targetGuard, loyaltyDeltaHeal, false);
            }
        }

        private void CancelMedicHeal() {
            GuardEntry medic = healMedic;
            bool restoreGroup = healMedicWasInGroup;
            ResetHealState();
            if (medic != null && Exists(medic.Ped) && !medic.Ped.isDead) {
                RestoreMedicAfterHeal(medic, restoreGroup);
            }
        }

        private void RestoreMedicAfterHeal(GuardEntry medic, bool restoreGroup) {
            try {
                if (!Exists(medic.Ped) || medic.Ped.isDead) return;
                if (!medic.Ped.isInVehicle()) {
                    medic.Ped.Task.ClearAll();
                }
                if (restoreGroup && currentTactic != TacticMode.Hold && !Player.Group.isMember(medic.Ped)) {
                    Player.Group.AddMember(medic.Ped, true);
                }
                ApplyTacticToGuard(medic, currentTactic);
            } catch {
            }
        }

        private void ResetHealState() {
            healStage = HealStage.None;
            healMedic = null;
            healTargetGuard = null;
            healTargetIsPlayer = false;
            healStageElapsedMs = 0.0;
            healMedicWasInGroup = false;
        }

        private GuardEntry FindMostWoundedGuard() {
            GuardEntry worst = null;
            int worstRatio = 101;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!Exists(g.Ped) || g.Ped.isDead || g.Downed || g.EscortState != EscortVehState.None) continue;
                if (g.Ped.Health >= (g.Contact.MaxHealth - 15)) continue;
                int ratio = (g.Contact.MaxHealth > 0) ? (g.Ped.Health * 100 / g.Contact.MaxHealth) : 100;
                if (ratio < worstRatio) {
                    worstRatio = ratio;
                    worst = g;
                }
            }
            return worst;
        }

        private void TryRefillMedkits() {
            CleanupGuards();
            List<GuardEntry> needy = new List<GuardEntry>();
            int totalMissing = 0;

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (CanDoMedical(g.Contact) && g.Contact.Medkits < g.Contact.MaxMedkits) {
                    needy.Add(g);
                    totalMissing += (g.Contact.MaxMedkits - g.Contact.Medkits);
                }
            }

            if (totalMissing == 0) {
                bool hasMedic = false;
                for (int i = 0; i < activeGuards.Count; i++) {
                    if (CanDoMedical(activeGuards[i].Contact)) { hasMedic = true; break; }
                }
                ShowMessage(hasMedic ? L("Botiquines al maximo (sin costo).", "Medkits already full (no charge).") : L("No tienes medico o elite activo.", "No active Medic or Elite."), 2800);
                return;
            }

            int bought = 0;
            int spent = 0;
            for (int i = 0; i < needy.Count; i++) {
                GuardEntry g = needy[i];
                while (g.Contact.Medkits < g.Contact.MaxMedkits && Player.Money >= costMedkitRefill) {
                    Player.Money -= costMedkitRefill;
                    g.Contact.Medkits++;
                    bought++;
                    spent += costMedkitRefill;
                }
            }

            if (bought == 0) {
                ShowMessage(L("Dinero insuficiente ($" + costMedkitRefill + " por botiquin).", "Not enough money ($" + costMedkitRefill + " per medkit)."), 3200);
                return;
            }

            SaveRosterIfEnabled();
            if (bought < totalMissing) {
                ShowMessage(L("Recargados " + bought + "/" + totalMissing + " botiquines (-$" + spent + ", sin mas dinero).", "Refilled " + bought + "/" + totalMissing + " medkits (-$" + spent + ", out of cash)."), 3500);
            } else {
                ShowMessage(L("Recargados " + bought + " botiquin(es) (-$" + spent + ").", "Refilled " + bought + " medkit(s) (-$" + spent + ")."), 3500);
            }
        }



        private void UpdateDownedGuards(double deltaMs) {
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!Exists(g.Ped)) continue;
                if (g.ReviveGraceMs > 0.0) {
                    g.ReviveGraceMs = Math.Max(0.0, g.ReviveGraceMs - deltaMs);
                }
                bool dead = false;
                bool injured = false;
                try {
                    dead = g.Ped.isDead;
                    injured = g.Ped.isInjured;
                } catch {
                    continue;
                }

                if (dead) {
                    if (reviveVictim == g || reviveRescuer == g) CancelRevive(false);
                    if (g.EscortState != EscortVehState.None) CancelGuardEscort(g, false, false);
                    g.Downed = false;
                    g.DownedRemainingMs = -1.0;
                    g.ReviveGraceMs = 0.0;
                    continue;
                }

                if (injured && !g.Downed) {
                    if (g.ReviveGraceMs > 0.0) {
                        continue;
                    }
                    if (g.EscortState != EscortVehState.None) CancelGuardEscort(g, false, false);
                    g.Downed = true;
                    if (activeContract != null) {
                        activeContract.GuardDownedDuringContract = true;
                    }
                    g.DownedRemainingMs = reviveWindowSec * 1000.0;
                    g.Contact.TimesDowned++;
                    try { g.Ped.Task.ClearAll(); } catch {
                    }
                    AdjustGuardLoyalty(g, loyaltyDeltaDowned, false);
                    GuardBanter(g, PickBanter(BanterDownedLines), "PAIN_LOW");
                    ShowMessage(L(g.Contact.Name + " ha caido. Tienes " + reviveWindowSec + "s para estabilizarlo (tecla " + keyRevive + "). Quedara incapacitado 15 min.", g.Contact.Name + " is down! You have " + reviveWindowSec + "s to stabilize them (key " + keyRevive + "). 15 min recovery."), 4500);
                    if (g.Blip != null) {
                        try { g.Blip.Color = BlipColor.Red; } catch {
                        }
                    }
                } else if (!injured && g.Downed) {
                    g.Downed = false;
                    g.DownedRemainingMs = -1.0;
                    if (g.Blip != null) {
                        try { g.Blip.Color = GetBlipColorForGuard(g.Contact, currentTactic); } catch {
                        }
                    }
                }

                if (g.Downed) {
                    g.DownedRemainingMs -= deltaMs;
                    if (g.DownedRemainingMs <= 0.0) {
                        ShowMessage(L(g.Contact.Name + " no pudo ser estabilizado a tiempo.", g.Contact.Name + " could not be stabilized in time."), 3500);
                        g.Downed = false;
                        g.DownedRemainingMs = -1.0;
                        try { g.Ped.Health = -100; } catch {
                        }
                        if (reviveVictim == g || reviveRescuer == g) CancelRevive(false);
                    }
                }
            }

            if (reviveVictim == null && healStage == HealStage.None) {
                for (int i = 0; i < activeGuards.Count; i++) {
                    GuardEntry g = activeGuards[i];
                    if (g.Downed && Exists(g.Ped) && !g.Ped.isDead) {
                        TryStartAutoRevive(g);
                        break;
                    }
                }
            }
        }

        private void TryStartAutoRevive(GuardEntry victim) {
            if (reviveVictim != null || !victim.Downed || !Exists(victim.Ped) || victim.Ped.isDead) return;

            GuardEntry best = null;
            float bestDist = medicMaxDistance + 0.01f;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry c = activeGuards[i];
                if (c == victim || !IsGuardAvailableMedic(c)) continue;
                if (c.Contact.Medkits <= 0) continue;
                if (c.Ped.isInVehicle()) continue;
                if (c.Contact.Name == victim.Contact.Name) continue;
                float d = c.Ped.Position.DistanceTo(victim.Ped.Position);
                if (d < bestDist) {
                    bestDist = d;
                    best = c;
                }
            }
            if (best == null) return;

            reviveVictim = victim;
            reviveRescuer = best;
            reviveByPlayer = false;
            reviveStage = 1;
            reviveStageElapsedMs = 0.0;
            reviveRescuerWasInGroup = false;
            try { reviveRescuerWasInGroup = Player.Group.isMember(best.Ped); } catch {
            }
            try { if (reviveRescuerWasInGroup) Player.Group.RemoveMember(best.Ped); } catch {
            }
            try {
                if (!best.Ped.isInVehicle()) {
                    best.Ped.Task.ClearAll();
                    best.Ped.Task.RunTo(victim.Ped.Position, true);
                } else {
                    best.Ped.Task.ClearAll();
                }
            } catch {
            }
            ShowMessage(L(best.Contact.Name + " va a reanimar a " + victim.Contact.Name + "...", best.Contact.Name + " is moving to stabilize " + victim.Contact.Name + "..."), 2500);
        }

        private Ped ReviveMoverPed() {
            if (reviveByPlayer) return Player.Character;
            if (reviveRescuer != null && Exists(reviveRescuer.Ped)) return reviveRescuer.Ped;
            return null;
        }

        private void PlayReviveClip(Ped p, string clip) {
            if (reviveAnimSet == null || string.IsNullOrEmpty(clip) || p == null) return;
            try {
                p.Task.PlayAnimation(reviveAnimSet, clip, 4.0f);
            } catch {
            }
        }

        private void StartCprStage() {
            reviveStage = 2;
            reviveStageElapsedMs = 0.0;
            Ped p = ReviveMoverPed();
            if (p != null) {
                try { p.Task.TurnTo(reviveVictim.Ped); } catch {
                }
                PlayReviveClip(p, reviveCprInClip);
            }
        }

        private void UpdateRevive(double deltaMs) {
            if (reviveVictim == null) return;
            GuardEntry victim = reviveVictim;
            if (!Exists(victim.Ped) || victim.Ped.isDead || !victim.Downed) {
                CancelRevive(false);
                return;
            }
            Ped mover = ReviveMoverPed();
            if (mover == null || (!reviveByPlayer && (reviveRescuer == null || !Exists(reviveRescuer.Ped) || reviveRescuer.Ped.isDead || reviveRescuer.Contact.Medkits <= 0))) {
                CancelRevive(false);
                return;
            }

            reviveStageElapsedMs += deltaMs;
            if (reviveStage == 1) {
                if (mover != null && victim.Ped.Position.DistanceTo(mover.Position) <= 2.4f) {
                    StartCprStage();
                    return;
                }
                if (reviveStageElapsedMs >= 8000.0) {
                    ShowMessage(L("El reanimador no alcanzo al guardia caido.", "Rescuer couldn't reach the downed guard."), 3500);
                    CancelRevive(false);
                    return;
                }
                try {
                    if (((int)reviveStageElapsedMs % 1000) < 260) {
                        mover.Task.RunTo(victim.Ped.Position, true);
                    }
                } catch {
                }
                return;
            }

            if (reviveStage == 2) {
                if (reviveStageElapsedMs >= cprInSec * 1000.0) {
                    reviveStage = 3;
                    reviveStageElapsedMs = 0.0;
                    Ped p = ReviveMoverPed();
                    PlayReviveClip(p, reviveCprLoopClip);
                }
            } else if (reviveStage == 3) {
                if (reviveStageElapsedMs >= cprLoopSec * 1000.0) {
                    reviveStage = 4;
                    reviveStageElapsedMs = 0.0;
                    Ped p = ReviveMoverPed();
                    PlayReviveClip(p, reviveCprOutClip);
                }
            } else if (reviveStage == 4) {
                if (reviveStageElapsedMs >= cprOutSec * 1000.0) {
                    CompleteRevive();
                }
            }
        }

        private void CompleteRevive() {
            GuardEntry victim = reviveVictim;
            GuardEntry rescuer = reviveRescuer;
            bool byPlayer = reviveByPlayer;
            bool restoreGroup = reviveRescuerWasInGroup;
            ResetReviveState();

            if (victim == null) return;

            // Estabilizar: evita la muerte, pero deja incapacitado 15 minutos.
            StabilizeGuard(victim, byPlayer, rescuer, restoreGroup);
        }

        private void StabilizeGuard(GuardEntry victim, bool byPlayer, GuardEntry rescuer, bool restoreGroup) {
            if (victim == null) return;

            GuardContact c = victim.Contact;
            int incapMinutes = 15;
            SetIncapacitated(c, incapMinutes);
            PenalizeGuardXp(c, xpPenaltyDowned);
            c.Health = c.MaxHealth;
            c.Armor = c.MaxArmor;

            try { SafeDeleteBlip(victim.Blip); } catch { }
            victim.Blip = null;
            victim.Downed = false;
            victim.DownedRemainingMs = -1.0;
            victim.ReviveGraceMs = 0.0;

            try {
                if (Exists(victim.Ped)) {
                    if (Player.Group.isMember(victim.Ped)) {
                        Player.Group.RemoveMember(victim.Ped);
                    }
                    victim.Ped.isRequiredForMission = false;
                    victim.Ped.NoLongerNeeded();
                }
            } catch { }

            // Quitar de activos pero mantener en roster (incapacitado).
            activeGuards.Remove(victim);

            if (byPlayer) {
                AdjustContactLoyalty(c, loyaltyDeltaStabilize);
                playerReviveCooldownMs = playerReviveCooldownSec * 1000.0;
                ShowMessage(L("Estabilizaste a " + c.Name + ". Incapacitado por " + incapMinutes + " min (queda en agenda).", "Stabilized " + c.Name + ". Incapacitated for " + incapMinutes + " min (saved in roster)."), 4500);
            } else if (rescuer != null && Exists(rescuer.Ped) && !rescuer.Ped.isDead) {
                AdjustContactLoyalty(c, loyaltyDeltaHeal);
                if (rescuer.Contact.Medkits > 0) rescuer.Contact.Medkits--;
                medicCooldownMs = medicCooldownSec * 1000.0;
                if (restoreGroup) {
                    try {
                        if (!Player.Group.isMember(rescuer.Ped)) Player.Group.AddMember(rescuer.Ped, true);
                    } catch { }
                }
                try { if (!rescuer.Ped.isInVehicle()) rescuer.Ped.Task.ClearAll(); } catch { }
                ApplyTacticToGuard(rescuer, currentTactic);
                rescuer.Contact.HealsDone++;
                AwardGuardXp(rescuer, xpPerStabilize);
                ShowMessage(L(rescuer.Contact.Name + " estabilizo a " + c.Name + ". Incapacitado por " + incapMinutes + " min (botiquin: " + rescuer.Contact.Medkits + "/" + rescuer.Contact.MaxMedkits + ").", rescuer.Contact.Name + " stabilized " + c.Name + ". Incapacitated for " + incapMinutes + " min (medkits: " + rescuer.Contact.Medkits + "/" + rescuer.Contact.MaxMedkits + ")."), 5000);
            } else {
                ShowMessage(L(c.Name + " estabilizado. Incapacitado por " + incapMinutes + " min.", c.Name + " stabilized. Incapacitated for " + incapMinutes + " min."), 4000);
            }

            SaveRosterIfEnabled();
        }

        private void CancelRevive(bool showMessage) {
            GuardEntry rescuer = reviveRescuer;
            bool restoreGroup = reviveRescuerWasInGroup;
            bool byPlayer = reviveByPlayer;
            ResetReviveState();
            if (!byPlayer && rescuer != null && Exists(rescuer.Ped) && !rescuer.Ped.isDead) {
                try { if (!rescuer.Ped.isInVehicle()) rescuer.Ped.Task.ClearAll(); } catch {
                }
                if (restoreGroup) {
                    try {
                        if (!Player.Group.isMember(rescuer.Ped)) Player.Group.AddMember(rescuer.Ped, true);
                    } catch {
                    }
                }
                ApplyTacticToGuard(rescuer, currentTactic);
            }
            if (byPlayer) {
                try { Player.Character.Task.ClearAll(); } catch {
                }
            }
            if (showMessage) ShowMessage(L("Reanimacion cancelada.", "Stabilization canceled."), 2500);
        }

        private void ResetReviveState() {
            reviveVictim = null;
            reviveRescuer = null;
            reviveByPlayer = false;
            reviveStage = 0;
            reviveStageElapsedMs = 0.0;
            reviveRescuerWasInGroup = false;
        }

        private void TryPlayerRevive() {
            CleanupGuards();
            if (reviveVictim != null && reviveByPlayer) {
                ShowMessage(L("Ya estas estabilizando a " + reviveVictim.Contact.Name + "...", "Already stabilizing " + reviveVictim.Contact.Name + "..."), 2000);
                return;
            }
            if (playerReviveCooldownMs > 0.0) {
                int secs = (int)Math.Ceiling(playerReviveCooldownMs / 1000.0);
                ShowMessage(L("Debes esperar " + secs + "s para la proxima estabilizacion.", "Wait " + secs + "s before next stabilization."), 2500);
                return;
            }
            if (Player.Character.isInVehicle()) {
                ShowMessage(L("Sal del vehiculo para estabilizar.", "Exit the vehicle to stabilize."), 2500);
                return;
            }

            float maxDist = Math.Max(playerReviveDistance, 4.0f);
            GuardEntry target = null;
            float bestDist = maxDist + 0.01f;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!g.Downed || !Exists(g.Ped) || g.Ped.isDead) continue;
                float d = Player.Character.Position.DistanceTo(g.Ped.Position);
                if (d <= bestDist) {
                    bestDist = d;
                    target = g;
                }
            }
            if (target == null) {
                ShowMessage(L("Acercate a un guardia caido (max " + maxDist.ToString("0.0") + " m).", "Get closer to a downed guard (max " + maxDist.ToString("0.0") + " m)."), 2500);
                return;
            }

            // Si un medico IA estaba intentando llegar, el jugador toma el relevo al instante.
            if (reviveVictim != null && !reviveByPlayer) {
                CancelRevive(false);
            }

            // Misma secuencia CPR que usan medicos/elites, pero iniciada por el jugador.
            reviveVictim = target;
            reviveRescuer = null;
            reviveByPlayer = true;
            reviveRescuerWasInGroup = false;
            reviveStage = 2;
            reviveStageElapsedMs = 0.0;
            try {
                Player.Character.Weapons.Select(Weapon.Unarmed);
                Player.Character.Task.ClearAll();
                Player.Character.Task.TurnTo(target.Ped);
            } catch { }
            PlayReviveClip(Player.Character, reviveCprInClip);
            ShowMessage(L("Estabilizando a " + target.Contact.Name + "...", "Stabilizing " + target.Contact.Name + "..."), 2500);
        }



        private void TryHealSquad() {
            CleanupGuards();
            if (activeGuards.Count == 0) {
                ShowMessage(L("No tienes guardaespaldas activos.", "No active bodyguards."), 2500);
                return;
            }

            // Solo Medicos y Elites pueden curar.
            List<GuardEntry> medics = GetAvailableMedicsWithMedkits();
            if (medics.Count == 0) {
                ShowMessage(L("No tienes medico o elite con botiquines disponible para curar.", "No Medic or Elite with medkits available to heal."), 3500);
                return;
            }

            List<GuardEntry> injured = new List<GuardEntry>();
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;
                bool needsHp = g.Ped.Health < (g.Contact.MaxHealth - 15);
                bool needsArmor = g.Contact.MaxArmor > 0 && g.Ped.Armor < (g.Contact.MaxArmor - 10);
                if (needsHp || needsArmor) {
                    injured.Add(g);
                }
            }

            if (injured.Count == 0) {
                ShowMessage(L("Todo tu equipo esta al maximo (sin costo).", "Your whole squad is at full health (no charge)."), 2500);
                return;
            }

            injured.Sort(delegate(GuardEntry a, GuardEntry b) {
                int ratioA = (a.Contact.MaxHealth > 0) ? (a.Ped.Health * 100 / a.Contact.MaxHealth) : 100;
                int ratioB = (b.Contact.MaxHealth > 0) ? (b.Ped.Health * 100 / b.Contact.MaxHealth) : 100;
                return ratioA.CompareTo(ratioB);
            });

            int healed = 0;
            int totalSpent = 0;
            for (int i = 0; i < injured.Count; i++) {
                if (Player.Money < costHealPerGuard) break;
                // consumir 1 botiquin de un medico/elite disponible
                GuardEntry medic = null;
                for (int m = 0; m < medics.Count; m++) {
                    if (medics[m].Contact.Medkits > 0) { medic = medics[m]; break; }
                }
                if (medic == null) break;

                GuardEntry g = injured[i];
                Player.Money -= costHealPerGuard;
                medic.Contact.Medkits = Math.Max(0, medic.Contact.Medkits - 1);
                g.Ped.MaxHealth = g.Contact.MaxHealth;
                g.Ped.Health = g.Contact.MaxHealth;
                g.Ped.Armor = g.Contact.MaxArmor;
                g.Contact.Health = g.Contact.MaxHealth;
                g.Contact.Armor = g.Contact.MaxArmor;
                healed++;
                totalSpent += costHealPerGuard;
            }

            if (healed > 0) {
                SaveRosterIfEnabled();
            }

            if (healed == 0) {
                ShowMessage(L("No se pudo curar (dinero o botiquines insuficientes).", "Could not heal (insufficient cash or medkits)."), 3500);
            } else if (healed < injured.Count) {
                ShowMessage(L("Curados " + healed + "/" + injured.Count + " heridos (-$" + totalSpent + ", botiquines limitados/dinero).", "Healed " + healed + "/" + injured.Count + " wounded (-$" + totalSpent + ", limited medkits/cash)."), 3500);
            } else {
                ShowMessage(L("Equipo curado (" + healed + " guardias, -$" + totalSpent + ").", "Squad healed (" + healed + " guards, -$" + totalSpent + ")."), 3500);
            }
        }


    }
}
