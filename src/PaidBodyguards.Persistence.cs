using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GTA;

namespace PaidBodyguardsMod {

    public partial class PaidBodyguards {


        private int GetRemainingGuardSlots() {
            CleanupGuards();
            int pending = pendingCallContacts.Count + recruiterCallingContacts.Count + GetActiveVehicleDeliveryCrewCount();
            int byMax = maxGuards - (activeGuards.Count + pending);
            int byGroup = 7;
            if (currentTactic != TacticMode.Hold) {
                try { byGroup = Math.Max(0, 7 - Player.Group.MemberCount - pending); } catch { byGroup = byMax; }
            }
            return Math.Max(0, Math.Min(byMax, byGroup));
        }

        private bool HasFreeSlot() {
            CleanupGuards();
            int pending = pendingCallContacts.Count + recruiterCallingContacts.Count + GetActiveVehicleDeliveryCrewCount();
            int effectiveCount = activeGuards.Count + pending;
            if (effectiveCount >= maxGuards) {
                ShowMessage(L("Equipo lleno (" + activeGuards.Count + "/" + maxGuards + "). Despide uno desde " + keyMenu + " > Equipo.", "Squad full (" + activeGuards.Count + "/" + maxGuards + "). Dismiss one via " + keyMenu + " > Squad."), 3500);
                return false;
            }
            if (currentTactic != TacticMode.Hold && (Player.Group.MemberCount + pending) >= 7) {
                ShowMessage(L("El grupo de GTA IV alcanzo su limite de 7 miembros.", "GTA IV group reached its 7-member limit."), 3500);
                return false;
            }
            return true;
        }

        private bool CanAfford(int amount) {
            if (Player.Money < amount) {
                ShowMessage(L("Dinero insuficiente ($" + Player.Money + " / necesitas $" + amount + ")", "Not enough money ($" + Player.Money + " / need $" + amount + ")"), 3500);
                return false;
            }
            return true;
        }


        private Ped SpawnPedWithFallback(Model model, Vector3 pos) {
            Ped spawned = null;
            if (model.isValid) {
                try {
                    spawned = World.CreatePed(model, pos, RelationshipGroup.Player);
                } catch {
                    spawned = null;
                }
            }

            if (!Exists(spawned)) {
                Model fallback = new Model("M_Y_BOUNCER_02");
                if (fallback.Hash != model.Hash) {
                    try {
                        spawned = World.CreatePed(fallback, pos, RelationshipGroup.Player);
                    } catch {
                        spawned = null;
                    }
                }
            }
            return spawned;
        }

        private GuardEntry ActivateGuardPed(Ped p, GuardContact contact, bool isFreshContract) {
            if (!Exists(p)) return null;

            p.isRequiredForMission = true;
            p.MaxHealth = contact.MaxHealth;

            if (isFreshContract) {
                p.Health = contact.MaxHealth;
                p.Armor = contact.MaxArmor;
                int actualMaxHp = p.Health;
                if (actualMaxHp >= 130) {
                    contact.MaxHealth = actualMaxHp;
                    contact.Health = actualMaxHp;
                } else {
                    contact.Health = contact.MaxHealth;
                }
                int actualMaxArm = p.Armor;
                if (actualMaxArm < 0) actualMaxArm = 0;
                contact.MaxArmor = actualMaxArm;
                contact.Armor = actualMaxArm;
            } else {
                int targetHp = ClampInt(contact.Health, 105, contact.MaxHealth);
                int targetArm = ClampInt(contact.Armor, 0, Math.Max(0, contact.MaxArmor));
                p.Health = targetHp;
                p.Armor = targetArm;
            }

            p.Money = 0;
            p.Accuracy = GetEffectiveAccuracy(contact);
            if (!string.IsNullOrEmpty(contact.AppearanceData)) {
                ApplyPedAppearanceString(p, contact.AppearanceData);
            }
            p.ForceHelmet(contact.Helmet);
            p.WillDoDrivebys = true;
            p.PriorityTargetForEnemies = true;
            p.DuckWhenAimedAtByGroupMember = false;
            p.CanSwitchWeapons = true;
            p.SetPathfinding(true, true, true);
            p.RelationshipGroup = RelationshipGroup.Player;
            p.ChangeRelationship(RelationshipGroup.Player, Relationship.Companion);
            try {
                if (Player.WantedLevel >= 2) p.ChangeRelationship(RelationshipGroup.Cop, Relationship.Hate);
            } catch { }
            p.CantBeDamagedByRelationshipGroup(RelationshipGroup.Player, true);
            p.AlwaysDiesOnLowHealth = false;
            ApplyGuardCoverProfile(p, true, true, true, true);
            try {
                GTA.Native.Function.Call("SET_CHAR_WILL_MOVE_WHEN_INJURED", p, false);
            } catch {
            }

            if (contact.Tier == GuardTier.Fireman) {
                try {
                    p.FireDamageMultiplier = 0.0f;
                    p.MakeProofTo(false, true, false, false, false);
                } catch {
                }
            }

            Blip b = null;
            try {
                b = p.AttachBlip();
                b.Friendly = true;
                b.Scale = 0.65f;
                b.Color = GetBlipColorForGuard(contact, currentTactic);
                SafeSetBlipName(b, contact.Name);
            } catch {
                b = null;
            }

            GuardEntry entry = new GuardEntry();
            entry.Contact = contact;
            entry.Ped = p;
            entry.Blip = b;
            activeGuards.Add(entry);

            ApplyTacticToGuard(entry, currentTactic);
            return entry;
        }

        private int GetMaxAmmoForWeapon(Weapon w) {
            switch (GetWeaponFamily(w)) {
                case WeaponFamily.Handgun: return ammoMaxPistol;
                case WeaponFamily.SMG: return ammoMaxSMG;
                case WeaponFamily.Shotgun: return ammoMaxShotgun;
                case WeaponFamily.Sniper: return ammoMaxSniper;
                case WeaponFamily.Rifle: return ammoMaxRifle;
                default: return ammoMax;
            }
        }

        private int GetInitialAmmoForWeapon(Weapon w) {
            int max = GetMaxAmmoForWeapon(w);
            return ClampInt((int)(max * 0.35f), 1, max);
        }

        private int GetPackAmmoForWeapon(Weapon w) {
            int max = GetMaxAmmoForWeapon(w);
            int pack;
            // Tamano exacto de cargador en WeaponInfo.xml y tiendas clandestinas de GTA IV:
            if (w == Weapon.Handgun_Glock) pack = 17;
            else if (w == Weapon.Handgun_DesertEagle) pack = 9;
            else if (w == Weapon.SMG_Uzi) pack = 50;
            else if (w == Weapon.SMG_MP5) pack = 30;
            else if (w == Weapon.Shotgun_Basic) pack = 8;
            else if (w == Weapon.Shotgun_Baretta) pack = 10;
            else if (w == Weapon.Rifle_AK47) pack = 30;
            else if (w == Weapon.Rifle_M4) pack = 30;
            else if (w == Weapon.SniperRifle_M40A1) pack = 5;
            else if (w == Weapon.SniperRifle_Basic) pack = 10;
            else pack = ammoPerPurchase;
            return ClampInt(pack, 1, max);
        }

        private int GetWeaponRank(Weapon w) {
            switch (GetWeaponFamily(w)) {
                case WeaponFamily.Rifle: return 5;
                case WeaponFamily.Sniper: return 4;
                case WeaponFamily.Shotgun: return 3;
                case WeaponFamily.SMG: return 2;
                case WeaponFamily.Handgun: return 1;
                default: return 0;
            }
        }

        private void EnsureArsenalFromLegacy(GuardContact c) {
            if (c == null) return;
            if (c.Arsenal == null) c.Arsenal = new List<GuardWeapon>();
            if (c.Arsenal.Count > 0) return;
            if (IsEquippableWeapon(c.PrimaryWeapon)) c.Arsenal.Add(new GuardWeapon(c.PrimaryWeapon, c.Ammo));
            if (IsEquippableWeapon(c.SecondaryWeapon) && c.SecondaryWeapon != c.PrimaryWeapon) c.Arsenal.Add(new GuardWeapon(c.SecondaryWeapon, c.SecondaryAmmo));
        }

        private GuardWeapon FindArsenalWeapon(GuardContact c, Weapon w) {
            if (c == null || c.Arsenal == null) return null;
            for (int i = 0; i < c.Arsenal.Count; i++) {
                if (c.Arsenal[i] != null && c.Arsenal[i].Type == w) return c.Arsenal[i];
            }
            return null;
        }

        private void SyncPrimarySecondary(GuardContact c) {
            if (c == null) return;
            EnsureArsenalFromLegacy(c);
            Weapon best = Weapon.Unarmed;
            Weapon second = Weapon.Unarmed;
            int bestRank = -1;
            int secondRank = -1;
            GuardWeapon bestGw = null;
            GuardWeapon secondGw = null;
            for (int i = 0; i < c.Arsenal.Count; i++) {
                GuardWeapon gw = c.Arsenal[i];
                if (gw == null || !IsEquippableWeapon(gw.Type)) continue;
                int rank = GetWeaponRank(gw.Type);
                if (rank > bestRank) {
                    second = best; secondRank = bestRank; secondGw = bestGw;
                    best = gw.Type; bestRank = rank; bestGw = gw;
                } else if (rank > secondRank && gw.Type != best) {
                    second = gw.Type; secondRank = rank; secondGw = gw;
                }
            }
            c.PrimaryWeapon = best;
            c.SecondaryWeapon = second;
            if (bestGw != null) c.Ammo = bestGw.Ammo;
            if (secondGw != null) c.SecondaryAmmo = secondGw.Ammo;
        }

        private void MigrateMeleeOutOfArsenal(GuardContact c) {
            if (c == null || c.Arsenal == null) return;
            for (int i = c.Arsenal.Count - 1; i >= 0; i--) {
                GuardWeapon gw = c.Arsenal[i];
                if (gw == null) { c.Arsenal.RemoveAt(i); continue; }
                if (!IsAmmoWeapon(gw.Type) && IsEquippableWeapon(gw.Type)) {
                    if (!IsEquippableWeapon(c.MeleeWeapon)) {
                        c.MeleeWeapon = gw.Type;
                    }
                    c.Arsenal.RemoveAt(i);
                }
            }
        }

        private bool AddWeaponToArsenal(GuardContact c, Weapon w, int ammo) {
            if (c == null || !IsEquippableWeapon(w)) return false;
            EnsureArsenalFromLegacy(c);
            if (IsAmmoWeapon(w)) {
                MigrateMeleeOutOfArsenal(c);
            }
            GuardWeapon existing = FindArsenalWeapon(c, w);
            if (existing != null) {
                existing.Ammo = ClampInt(existing.Ammo + ammo, 0, GetMaxAmmoForWeapon(w));
                SyncPrimarySecondary(c);
                return true;
            }
            if (c.Arsenal.Count >= maxArsenal) return false;
            c.Arsenal.Add(new GuardWeapon(w, ClampInt(ammo, 0, GetMaxAmmoForWeapon(w))));
            SyncPrimarySecondary(c);
            return true;
        }

        private int RemoveWeaponFromArsenal(GuardContact c, Weapon w) {
            if (c == null || c.Arsenal == null) return 0;
            int ammo = 0;
            for (int i = c.Arsenal.Count - 1; i >= 0; i--) {
                if (c.Arsenal[i] != null && c.Arsenal[i].Type == w) {
                    ammo = c.Arsenal[i].Ammo;
                    c.Arsenal.RemoveAt(i);
                }
            }
            SyncPrimarySecondary(c);
            return ammo;
        }

        private void GiveGuardArsenal(Ped p, GuardContact c, bool selectPrimary) {
            if (!Exists(p) || c == null) return;
            EnsureArsenalFromLegacy(c);
            bool selected = false;
            for (int i = 0; i < c.Arsenal.Count; i++) {
                GuardWeapon gw = c.Arsenal[i];
                if (gw == null || !IsEquippableWeapon(gw.Type)) continue;
                bool sel = selectPrimary && !selected && gw.Type == c.PrimaryWeapon;
                GiveWeaponWithAmmo(p, gw.Type, sel, gw.Ammo);
                if (sel) selected = true;
            }
            if (IsEquippableWeapon(c.MeleeWeapon)) {
                GiveWeaponWithAmmo(p, c.MeleeWeapon, false, 1);
            }
            if (selectPrimary && !selected) {
                try { if (IsEquippableWeapon(c.PrimaryWeapon)) p.Weapons.Select(c.PrimaryWeapon); } catch { }
            }
        }

        private void SaveGuardArsenalAmmo(GuardEntry g) {
            if (g == null || g.Contact == null) return;
            EnsureArsenalFromLegacy(g.Contact);
            for (int i = 0; i < g.Contact.Arsenal.Count; i++) {
                GuardWeapon gw = g.Contact.Arsenal[i];
                if (gw == null) continue;
                int a = ReadWeaponAmmoRaw(g.Ped, gw.Type);
                if (a >= 0) gw.Ammo = a;
            }
            SyncPrimarySecondary(g.Contact);
        }

        private string BuildArsenalSummary(GuardContact c) {
            if (c == null) return "-";
            EnsureArsenalFromLegacy(c);
            List<string> parts = new List<string>();
            for (int i = 0; i < c.Arsenal.Count; i++) {
                if (c.Arsenal[i] == null) continue;
                parts.Add(GetShortWeaponName(c.Arsenal[i].Type));
            }
            if (IsEquippableWeapon(c.MeleeWeapon)) parts.Add(GetShortWeaponName(c.MeleeWeapon));
            return parts.Count == 0 ? "-" : string.Join(", ", parts.ToArray());
        }

        private string BuildArsenalString(GuardContact c) {
            if (c == null || c.Arsenal == null) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < c.Arsenal.Count; i++) {
                GuardWeapon gw = c.Arsenal[i];
                if (gw == null || !IsEquippableWeapon(gw.Type)) continue;
                if (sb.Length > 0) sb.Append("|");
                sb.Append(gw.Type.ToString()).Append(":").Append(gw.Ammo);
            }
            return sb.ToString();
        }

        private List<GuardWeapon> ParseArsenal(string val) {
            List<GuardWeapon> list = new List<GuardWeapon>();
            if (string.IsNullOrEmpty(val)) return list;
            string[] parts = val.Split(new char[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length && list.Count < 7; i++) {
                string[] kv = parts[i].Split(':');
                if (kv.Length < 1) continue;
                Weapon w = ParseWeapon(kv[0].Trim(), Weapon.Unarmed);
                if (!IsEquippableWeapon(w)) continue;
                int ammo = 0;
                if (kv.Length > 1) int.TryParse(kv[1].Trim(), out ammo);
                list.Add(new GuardWeapon(w, ClampInt(ammo, 0, GetMaxAmmoForWeapon(w))));
            }
            return list;
        }

        private void GiveWeaponWithAmmo(Ped p, Weapon w, bool select) {
            GiveWeaponWithAmmo(p, w, select, enableLimitedAmmo ? GetInitialAmmoForWeapon(w) : 30000);
        }

        private void GiveWeaponWithAmmo(Ped p, Weapon w, bool select, int ammo) {
            if (!Exists(p)) return;
            if (!IsEquippableWeapon(w)) return;
            try {
                GTA.value.Weapon slot = p.Weapons.FromType(w);
                if (slot == null) return;
                slot.Ammo = enableLimitedAmmo ? ClampInt(ammo, 0, GetMaxAmmoForWeapon(w)) : 30000;
                if (select) {
                    p.Weapons.Select(w);
                }
            } catch {
            }
        }

        private void ApplyWeaponAmmo(Ped p, Weapon w, int ammo) {
            if (!enableLimitedAmmo || !Exists(p)) return;
            if (!IsEquippableWeapon(w)) return;
            try {
                GTA.value.Weapon slot = p.Weapons.FromType(w);
                if (slot != null && slot.isPresent) {
                    slot.Ammo = ClampInt(ammo, 0, GetMaxAmmoForWeapon(w));
                }
            } catch {
            }
        }

        private int ReadWeaponAmmo(Ped p, Weapon w) {
            if (!enableLimitedAmmo) return -1;
            return ReadWeaponAmmoRaw(p, w);
        }

        private int ReadWeaponAmmoRaw(Ped p, Weapon w) {
            if (!Exists(p)) return -1;
            if (!IsEquippableWeapon(w)) return -1;
            try {
                GTA.value.Weapon slot = p.Weapons.FromType(w);
                if (slot == null || !slot.isPresent) return -1;
                return Math.Max(0, slot.Ammo);
            } catch {
                return -1;
            }
        }

        private GuardEntry FindGuardByPed(Ped p) {
            if (!Exists(p)) return null;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (g != null && Exists(g.Ped) && IsSamePed(g.Ped, p)) return g;
            }
            return null;
        }

        private bool IsGuardActive(Ped p) {
            return FindGuardByPed(p) != null;
        }

        private bool IsContactActive(GuardContact c) {
            for (int i = 0; i < activeGuards.Count; i++) {
                if (activeGuards[i].Contact == c) return true;
            }
            return false;
        }



        private bool IsIncapacitated(GuardContact c) {
            if (c == null) return false;
            return c.IncapacitatedUntilUtcTicks > DateTime.UtcNow.Ticks;
        }

        private TimeSpan GetIncapacitatedRemaining(GuardContact c) {
            if (c == null) return TimeSpan.Zero;
            long ticks = c.IncapacitatedUntilUtcTicks - DateTime.UtcNow.Ticks;
            if (ticks <= 0) return TimeSpan.Zero;
            return new TimeSpan(ticks);
        }

        private string FormatRemaining(TimeSpan ts) {
            if (ts.TotalSeconds < 0) ts = TimeSpan.Zero;
            int totalMinutes = (int)Math.Floor(ts.TotalMinutes);
            int seconds = ts.Seconds;
            return totalMinutes.ToString("00") + ":" + seconds.ToString("00");
        }

        private void UpdateIncapacitatedRecoveries() {
            if (roster == null || roster.Count == 0) return;
            long now = DateTime.UtcNow.Ticks;
            for (int i = 0; i < roster.Count; i++) {
                GuardContact c = roster[i];
                if (c == null) continue;
                if (c.IncapacitatedUntilUtcTicks > 0 && c.IncapacitatedUntilUtcTicks <= now) {
                    c.IncapacitatedUntilUtcTicks = 0;
                    ShowMessage(L(c.Name + " ya esta disponible para llamar.", c.Name + " is now recovered and available to call."), 3500);
                }
            }
        }

        private void SetIncapacitated(GuardContact c, int minutes) {
            if (c == null) return;
            if (minutes <= 0) {
                c.IncapacitatedUntilUtcTicks = 0;
                return;
            }
            c.IncapacitatedUntilUtcTicks = DateTime.UtcNow.AddMinutes(minutes).Ticks;
        }

        private void ShowIncapacitatedMessage(GuardContact c) {
            if (c == null) return;
            ShowMessage(L(c.Name + " esta incapacitado. Disponible en " + FormatRemaining(GetIncapacitatedRemaining(c)) + ".", c.Name + " is incapacitated. Available in " + FormatRemaining(GetIncapacitatedRemaining(c)) + "."), 3500);
        }

        private string BuildContactWeaponsText(GuardContact c) {
            if (c == null) return "Sin arma";
            string armas = BuildArsenalSummary(c);
            return armas == "-" ? "Sin arma" : armas;
        }

        private List<GuardContact> GetReserveContacts() {
            List<GuardContact> res = new List<GuardContact>();
            for (int i = 0; i < roster.Count; i++) {
                GuardContact rc = roster[i];
                if (!IsContactActive(rc) && !pendingCallContacts.Contains(rc) && !recruiterCallingContacts.Contains(rc) && !IsContactInActiveVehicleDelivery(rc)) {
                    res.Add(rc);
                }
            }
            return res;
        }

        private void AddContactToRosterIfFits(GuardContact c) {
            if (!enablePersistence) return;
            if (roster.Contains(c)) return;
            if (roster.Count >= maxContacts) {
                for (int i = 0; i < roster.Count; i++) {
                    if (!IsContactActive(roster[i])) {
                        roster.RemoveAt(i);
                        break;
                    }
                }
            }
            if (roster.Count < maxContacts) {
                roster.Add(c);
            }
        }

        private void RemoveSelectedReserveContact() {
            List<GuardContact> res = GetReserveContacts();
            if (res.Count == 0) {
                ShowMessage(L("No hay contactos en reserva para borrar.", "No reserve contacts to remove."), 2500);
                return;
            }
            if (selectedReserveIndex >= res.Count) selectedReserveIndex = 0;
            GuardContact c = res[selectedReserveIndex];
            roster.Remove(c);
            SaveRosterIfEnabled();
            selectedReserveIndex = 0;
            ShowMessage(L(c.Name + " eliminado de tu agenda.", c.Name + " removed from your roster."), 3000);
        }

        private void StartCallContactBatch(List<GuardContact> batch) {
            if (!enablePersistence) {
                ShowMessage(L("La agenda de sobrevivientes esta desactivada en el INI.", "Survivor roster is disabled in the INI."), 3000);
                return;
            }
            if (callPending) {
                ShowMessage(L("Ya hay una llamada en curso...", "A call is already in progress..."), 2000);
                return;
            }
            if (batch == null || batch.Count == 0) return;
            if (IsPlayerInInterior()) {
                ShowMessage(L("Sal al exterior para llamar a tus contactos.", "Go outside to call your contacts."), 3200);
                return;
            }
            int freeSlots = GetRemainingGuardSlots();
            if (freeSlots <= 0) {
                HasFreeSlot();
                return;
            }

            List<GuardContact> valid = new List<GuardContact>();
            int cap = Math.Min(freeSlots, 3);
            for (int i = 0; i < batch.Count && valid.Count < cap; i++) {
                GuardContact c = batch[i];
                if (c != null && !IsContactActive(c) && !IsIncapacitated(c) && !valid.Contains(c)) {
                    valid.Add(c);
                }
            }
            if (valid.Count == 0) return;

            int totalCost = costRecall * valid.Count;
            if (totalCost > 0 && !CanAfford(totalCost)) return;

            pendingCallContacts.Clear();
            for (int i = 0; i < valid.Count; i++) pendingCallContacts.Add(valid[i]);
            callPending = true;
            callRemainingMs = 2000.0;

            try {
                if (!Player.Character.isInVehicle()) {
                    Player.Character.Task.UseMobilePhone(2000);
                }
            } catch { }

            string names = JoinContactNames(valid);
            ShowMessage(L("Llamando a ", "Calling ") + names + (valid.Count > 1 ? L(" (mismo taxi)...", " (shared taxi)...") : "..."), 2400);
        }

        private void StartCallSelectedContact() {
            if (!enablePersistence) {
                ShowMessage(L("La agenda de sobrevivientes esta desactivada en el INI.", "Survivor roster is disabled in the INI."), 3000);
                return;
            }
            if (IsPlayerInInterior()) {
                ShowMessage(L("Sal al exterior para llamar a un contacto.", "Go outside to call a contact."), 3200);
                return;
            }

            if (callPending) {
                int freeLeft = GetRemainingGuardSlots();
                if (freeLeft <= 0 || pendingCallContacts.Count >= 3) {
                    ShowMessage(L("Taxi lleno (" + pendingCallContacts.Count + "/3): despachando a " + JoinContactNames(pendingCallContacts) + "...", "Taxi full (" + pendingCallContacts.Count + "/3): dispatching " + JoinContactNames(pendingCallContacts) + "..."), 2000);
                    callRemainingMs = Math.Min(callRemainingMs, 600.0);
                    return;
                }
                List<GuardContact> moreRes = GetReserveContacts();
                GuardContact nextAvail = null;
                for (int i = 0; i < moreRes.Count; i++) {
                    if (!IsIncapacitated(moreRes[i])) { nextAvail = moreRes[i]; break; }
                }
                if (nextAvail == null) {
                    ShowMessage(L("No quedan mas contactos disponibles en reserva.", "No more available contacts in reserve."), 2000);
                    return;
                }
                int nextCost = costRecall * (pendingCallContacts.Count + 1);
                if (nextCost > 0 && !CanAfford(nextCost)) return;

                pendingCallContacts.Add(nextAvail);
                int maxCap = Math.Min(3, pendingCallContacts.Count + GetRemainingGuardSlots());
                if (pendingCallContacts.Count >= 3 || GetRemainingGuardSlots() <= 0) {
                    callRemainingMs = 1000.0;
                } else {
                    callRemainingMs = 2200.0;
                }
                ShowMessage(L("Taxi compartido (", "Shared taxi (") + pendingCallContacts.Count + "/" + maxCap + "): " + JoinContactNames(pendingCallContacts) + "...", 2400);
                return;
            }

            if (!HasFreeSlot()) return;

            List<GuardContact> res = GetReserveContacts();
            if (res.Count == 0) {
                ShowMessage(L("No tienes contactos sobrevivientes en reserva.", "No surviving contacts in reserve."), 3000);
                return;
            }

            if (costRecall > 0 && !CanAfford(costRecall)) return;

            if (selectedReserveIndex >= res.Count) selectedReserveIndex = 0;
            GuardContact selected = res[selectedReserveIndex];
            if (IsIncapacitated(selected)) {
                GuardContact fallbackAvail = null;
                for (int i = 0; i < res.Count; i++) {
                    if (!IsIncapacitated(res[i])) { fallbackAvail = res[i]; break; }
                }
                if (fallbackAvail == null) {
                    ShowIncapacitatedMessage(selected);
                    return;
                }
                selected = fallbackAvail;
            }

            pendingCallContacts.Clear();
            pendingCallContacts.Add(selected);
            callPending = true;
            bool canAddMore = (GetRemainingGuardSlots() > 0 && res.Count > 1);
            callRemainingMs = canAddMore ? 3000.0 : 2000.0;

            try {
                if (!Player.Character.isInVehicle()) {
                    Player.Character.Task.UseMobilePhone((int)callRemainingMs);
                }
            } catch {
            }

            string multiHint = canAddMore ? L(" (" + keyCall + " otra vez = sumar otro al taxi)", " (" + keyCall + " again = add another to taxi)") : "";
            ShowMessage(L("Llamando a ", "Calling ") + selected.Name + " (" + selected.RoleName + ")..." + multiHint, 2800);
        }

        private void CompletePendingCall() {
            List<GuardContact> batch = new List<GuardContact>();
            for (int i = 0; i < pendingCallContacts.Count; i++) batch.Add(pendingCallContacts[i]);
            callPending = false;
            callRemainingMs = 0.0;
            pendingCallContacts.Clear();

            if (batch.Count == 0) return;
            if (!Player.isPlaying || !Exists(Player.Character) || !Player.Character.isAlive) return;
            int freeSlots = GetRemainingGuardSlots();
            if (freeSlots <= 0) return;
            if (IsPlayerInInterior()) {
                ShowMessage(L("Llamada cancelada: sal al exterior para recibir a tu equipo.", "Call cancelled: go outside to meet your squad."), 3500);
                return;
            }
            if (batch.Count > freeSlots) {
                batch.RemoveRange(freeSlots, batch.Count - freeSlots);
            }
            int totalCost = costRecall * batch.Count;
            if (totalCost > 0 && !CanAfford(totalCost)) return;

            Vector3 playerPos = Player.Character.Position;
            if (TrySpawnContactsInTaxi(batch, playerPos, true, false)) {
                selectedReserveIndex = 0;
                return;
            }

            int arrived = 0;
            GuardEntry firstEntry = null;
            for (int i = 0; i < batch.Count; i++) {
                GuardContact c = batch[i];
                Vector3 spawnPos = FindRecallSpawnPosition(playerPos);
                Model model = new Model(c.ModelHash);
                Ped spawned = SpawnPedWithFallback(model, spawnPos);
                if (!Exists(spawned)) continue;
                try { spawned.CurrentRoom = Player.Character.CurrentRoom; } catch { }
                GiveGuardArsenal(spawned, c, true);
                GuardEntry entry = ActivateGuardPed(spawned, c, false);
                if (entry == null) {
                    SafeDeletePed(spawned);
                    continue;
                }
                entry.HudSpawnGraceMs = 500.0;
                if (costRecall > 0) Player.Money = Math.Max(0, Player.Money - costRecall);
                if (firstEntry == null) firstEntry = entry;
                arrived++;
            }

            if (arrived > 0) {
                selectedReserveIndex = 0;
                ShowMessage(JoinContactNames(batch) + L(" llego y se unio a tu equipo.", " arrived and joined your squad."), 3800);
                if (firstEntry != null) GuardBanter(firstEntry, PickBanter(BanterHiredLines), "GENERIC_HI");
            } else {
                ShowMessage(L("No se pudo llamar al equipo (intenta en otro sitio).", "Could not call squad (try another spot)."), 3000);
            }
        }

        private bool IsOpenStreetForVehicle(Vector3 pos, bool checkNearbyVehicles) {
            try {
                if (checkNearbyVehicles) {
                    Vehicle nearV = World.GetClosestVehicle(pos, 7.0f);
                    if (nearV != null && Exists(nearV)) return false;
                }

                // 1) Comprobar area despejada con nativa oficial de GTA IV IS_AREA_OCCUPIED (0x5BE1238D).
                bool blocked = GTA.Native.Function.Call<bool>(
                    "IS_AREA_OCCUPIED",
                    pos.X - 2.6f, pos.Y - 2.6f, pos.Z + 0.55f,
                    pos.X + 2.6f, pos.Y + 2.6f, pos.Z + 2.25f,
                    false, checkNearbyVehicles, false, true, false);
                if (blocked) return false;

                // 2) Comprobar suelo continuo y nivelado en 4 direcciones a 4.5m (descarta patios cerrados o muros pegados).
                float[] dxs = new float[] { 4.5f, -4.5f, 0.0f, 0.0f };
                float[] dys = new float[] { 0.0f, 0.0f, 4.5f, -4.5f };
                int flatDirs = 0;
                for (int k = 0; k < 4; k++) {
                    float gz = World.GetGroundZ(new Vector3(pos.X + dxs[k], pos.Y + dys[k], pos.Z + 2.2f));
                    if (gz > -50.0f && Math.Abs(gz - pos.Z) <= 1.35f) flatDirs++;
                }
                return flatDirs == 4;
            } catch {
                return false;
            }
        }

        private bool TryFindOpenRoadNode(Vector3 refPos, float minDist, float maxDist, bool checkVehicles, out Vector3 nodePos, out float nodeHeading) {
            nodePos = Vector3.Zero;
            nodeHeading = 0.0f;
            int attempts = (minDist <= 1.0f) ? 8 : 14;
            for (int attempt = 0; attempt < attempts; attempt++) {
                Vector3 probe;
                if (minDist <= 1.0f && attempt == 0) {
                    probe = refPos;
                } else {
                    float span = Math.Max(2.0f, maxDist - minDist);
                    float radius;
                    if (minDist <= 1.0f) {
                        radius = Math.Min(maxDist, 6.0f + attempt * Math.Max(2.5f, span / Math.Max(1, attempts)));
                    } else if (maxDist < 42.0f) {
                        radius = minDist + ((attempt % 5) / 4.0f) * (span * 0.85f);
                    } else {
                        radius = Math.Min(maxDist, Math.Max(minDist + 8.0f, 42.0f) + (attempt % 5) * 9.0f);
                    }
                    double ang = (attempt * (Math.PI * 2.0 / Math.Max(4, attempts))) + (rng.NextDouble() * 0.6);
                    probe = new Vector3(
                        refPos.X + (float)(Math.Cos(ang) * radius),
                        refPos.Y + (float)(Math.Sin(ang) * radius),
                        refPos.Z);
                }

                Vector3 candidate = Vector3.Zero;
                float heading = 0.0f;
                try {
                    GTA.Native.Pointer px = typeof(float);
                    GTA.Native.Pointer py = typeof(float);
                    GTA.Native.Pointer pz = typeof(float);
                    GTA.Native.Pointer ph = typeof(float);
                    bool ok = GTA.Native.Function.Call<bool>(
                        "GET_CLOSEST_CAR_NODE_WITH_HEADING",
                        probe.X, probe.Y, probe.Z, px, py, pz, ph);
                    if (ok) {
                        candidate = new Vector3((float)px, (float)py, (float)pz);
                        heading = (float)ph;
                    }
                } catch { }

                if (candidate == Vector3.Zero) {
                    try { candidate = World.GetNextPositionOnStreet(probe); } catch { }
                }
                if (candidate == Vector3.Zero) continue;

                float d = candidate.DistanceTo(refPos);
                if (d < minDist || d > maxDist) continue;
                if (Math.Abs(candidate.Z - refPos.Z) > 5.0f) continue;
                if (!IsOpenStreetForVehicle(candidate, checkVehicles)) continue;

                nodePos = candidate;
                nodeHeading = heading;
                return true;
            }
            return false;
        }

        private bool TryFindOpenRoadNodeFacingTarget(Vector3 refPos, float minDist, float maxDist, bool checkVehicles, Vector3 targetPos, out Vector3 nodePos, out float nodeHeading) {
            nodePos = Vector3.Zero;
            nodeHeading = 0.0f;

            Vector3 fallbackPos = Vector3.Zero;
            float fallbackHeading = 0.0f;
            float bestAngleErr = 999.0f;

            int attempts = 16;
            for (int attempt = 0; attempt < attempts; attempt++) {
                float radius = Math.Max(minDist + 6.0f, 36.0f) + (attempt % 5) * 10.0f;
                double ang = (attempt * (Math.PI * 2.0 / attempts)) + (rng.NextDouble() * 0.45);
                Vector3 probe = new Vector3(
                    refPos.X + (float)(Math.Cos(ang) * radius),
                    refPos.Y + (float)(Math.Sin(ang) * radius),
                    refPos.Z);

                Vector3 candidate = Vector3.Zero;
                float laneHeading = 0.0f;
                bool hasLaneH = false;
                try {
                    GTA.Native.Pointer px = typeof(float);
                    GTA.Native.Pointer py = typeof(float);
                    GTA.Native.Pointer pz = typeof(float);
                    GTA.Native.Pointer ph = typeof(float);
                    bool ok = GTA.Native.Function.Call<bool>(
                        "GET_CLOSEST_CAR_NODE_WITH_HEADING",
                        probe.X, probe.Y, probe.Z, px, py, pz, ph);
                    if (ok) {
                        candidate = new Vector3((float)px, (float)py, (float)pz);
                        laneHeading = (float)ph;
                        hasLaneH = true;
                    }
                } catch { }

                if (candidate == Vector3.Zero) {
                    try { candidate = World.GetNextPositionOnStreet(probe); } catch { }
                }
                if (candidate == Vector3.Zero) continue;

                float d = candidate.DistanceTo(refPos);
                if (d < minDist || d > maxDist) continue;
                if (Math.Abs(candidate.Z - refPos.Z) > 5.0f) continue;
                if (!IsOpenStreetForVehicle(candidate, checkVehicles)) continue;

                float hToTarget = ComputeHeadingFromDelta(targetPos.X - candidate.X, targetPos.Y - candidate.Y);
                if (hToTarget < 0.0f) hToTarget += 360.0f;

                if (hasLaneH) {
                    float err = AbsAngleDelta(laneHeading, hToTarget);
                    // Preferir un carril cuyo sentido nativo ya venga directo hacia Niko (<= 75 grados).
                    if (err <= 75.0f) {
                        nodePos = candidate;
                        nodeHeading = laneHeading;
                        return true;
                    }
                    // Si el carril iba en direccion opuesta, orientarlo paralelo a la calle pero apuntando hacia Niko.
                    float alignedH = (err > 95.0f) ? ((laneHeading + 180.0f) % 360.0f) : laneHeading;
                    float alignedErr = AbsAngleDelta(alignedH, hToTarget);
                    if (alignedErr < bestAngleErr) {
                        bestAngleErr = alignedErr;
                        fallbackPos = candidate;
                        fallbackHeading = alignedH;
                    }
                } else if (fallbackPos == Vector3.Zero) {
                    fallbackPos = candidate;
                    fallbackHeading = hToTarget;
                }
            }

            if (fallbackPos != Vector3.Zero) {
                nodePos = fallbackPos;
                nodeHeading = fallbackHeading;
                return true;
            }
            return false;
        }

        private string JoinContactNames(List<GuardContact> contacts) {
            if (contacts == null || contacts.Count == 0) return "";
            if (contacts.Count == 1) return contacts[0].Name;
            if (contacts.Count == 2) return contacts[0].Name + L(" y ", " & ") + contacts[1].Name;
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < contacts.Count; i++) {
                if (i > 0) sb.Append((i == contacts.Count - 1) ? L(" y ", " & ") : ", ");
                sb.Append(contacts[i].Name);
            }
            return sb.ToString();
        }

        private string JoinGuardNames(List<GuardEntry> guards) {
            if (guards == null || guards.Count == 0) return "";
            if (guards.Count == 1) return guards[0].Contact.Name;
            if (guards.Count == 2) return guards[0].Contact.Name + L(" y ", " & ") + guards[1].Contact.Name;
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < guards.Count; i++) {
                if (i > 0) sb.Append((i == guards.Count - 1) ? L(" y ", " & ") : ", ");
                sb.Append(guards[i].Contact.Name);
            }
            return sb.ToString();
        }

        private bool TrySpawnContactsInTaxi(List<GuardContact> contacts, Vector3 playerPos, bool chargeRecallCost, bool isFreshContract) {
            if (contacts == null || contacts.Count == 0) return false;

            // Si alguien pidio mas de 3 guardias a la vez (MaximoGuardias > 3), dividir en tandas de hasta 3 por taxi.
            if (contacts.Count > 3) {
                bool anyOk = false;
                for (int offset = 0; offset < contacts.Count; offset += 3) {
                    List<GuardContact> chunk = new List<GuardContact>();
                    for (int k = offset; k < contacts.Count && k < offset + 3; k++) chunk.Add(contacts[k]);
                    if (TrySpawnContactsInTaxi(chunk, playerPos, chargeRecallCost, isFreshContract)) anyOk = true;
                }
                return anyOk;
            }

            Vehicle taxi = null;
            Ped driver = null;
            List<GuardEntry> spawnedEntries = new List<GuardEntry>();
            List<GuardContact> spawnedContacts = new List<GuardContact>();
            try {
                Vector3 streetPos;
                float streetHeading;
                if (!TryFindOpenRoadNodeFacingTarget(playerPos, 30.0f, 95.0f, true, playerPos, out streetPos, out streetHeading)) {
                    return false;
                }

                Model taxiModel = new Model("TAXI");
                if (!taxiModel.isValid) taxiModel = new Model("CABBY");
                if (!taxiModel.isValid) return false;

                taxi = World.CreateVehicle(taxiModel, streetPos);
                if (!Exists(taxi)) return false;

                try {
                    // Alinear el taxi con el sentido real del carril (evita quedar atravesado contra muros).
                    taxi.Heading = streetHeading;
                    GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", taxi);
                } catch { }

                Model driverModel = new Model("M_M_Taxidriver");
                if (!driverModel.isValid) driverModel = new Model("M_Y_GenStreet_11");
                driver = World.CreatePed(driverModel, streetPos.Around(2.0f));
                if (!Exists(driver)) {
                    try { taxi.Delete(); } catch { }
                    return false;
                }
                driver.WarpIntoVehicle(taxi, VehicleSeat.Driver);
                driver.BlockPermanentEvents = true;

                VehicleSeat[] taxiSeats = new VehicleSeat[] { VehicleSeat.RightRear, VehicleSeat.LeftRear, VehicleSeat.RightFront };
                for (int i = 0; i < contacts.Count && i < taxiSeats.Length; i++) {
                    GuardContact c = contacts[i];
                    if (c == null) continue;
                    Model guardModel = new Model(c.ModelHash);
                    Ped guardPed = SpawnPedWithFallback(guardModel, streetPos.Around(2.5f + i * 0.6f));
                    if (!Exists(guardPed)) continue;

                    GiveGuardArsenal(guardPed, c, true);
                    GuardEntry entry = ActivateGuardPed(guardPed, c, isFreshContract);
                    if (entry == null) {
                        SafeDeletePed(guardPed);
                        continue;
                    }
                    entry.HudSpawnGraceMs = 600.0;
                    entry.VehicleYieldMs = 25000.0; // Mantenerlo tranquilo dentro del taxi hasta que llegue

                    try {
                        if (Player.Group.isMember(guardPed)) Player.Group.RemoveMember(guardPed);
                        guardPed.BlockPermanentEvents = true;
                        guardPed.WarpIntoVehicle(taxi, taxiSeats[i]);
                    } catch { }

                    spawnedEntries.Add(entry);
                    spawnedContacts.Add(c);
                }

                if (spawnedEntries.Count == 0) {
                    SafeDeletePed(driver);
                    try { taxi.Delete(); } catch { }
                    return false;
                }

                Vector3 dropOff;
                float dropHeading;
                if (!TryFindOpenRoadNode(playerPos, 0.0f, 45.0f, false, out dropOff, out dropHeading)) {
                    dropOff = World.GetNextPositionOnStreet(playerPos);
                    if (dropOff == Vector3.Zero || dropOff.DistanceTo(playerPos) > 45.0f) {
                        dropOff = playerPos;
                    }
                }

                try {
                    driver.Task.DriveTo(taxi, dropOff, 24.0f, true);
                } catch {
                    try {
                        GTA.Native.Function.Call("TASK_CAR_DRIVE_TO_COORD", driver, taxi, dropOff.X, dropOff.Y, dropOff.Z, 24.0f, 0, 0, 1, 8.0f, -1.0f);
                    } catch { }
                }

                int totalRecallCost = (chargeRecallCost && costRecall > 0) ? (costRecall * spawnedEntries.Count) : 0;
                if (totalRecallCost > 0) {
                    Player.Money = Math.Max(0, Player.Money - totalRecallCost);
                }

                TaxiArrival arr = new TaxiArrival();
                arr.Guards = spawnedEntries;
                arr.Taxi = taxi;
                arr.Driver = driver;
                arr.TargetPos = dropOff;
                arr.ElapsedMs = 0.0;
                arr.StuckMs = 0.0;
                arr.Exiting = false;
                arr.ExitWaitMs = 0.0;
                taxiArrivals.Add(arr);

                string costText = (totalRecallCost > 0) ? (" (-$" + totalRecallCost + ")") : "";
                string names = JoinContactNames(spawnedContacts);
                string verb = (spawnedContacts.Count == 1) ? L(" viene en taxi hacia ti", " is coming by taxi") : L(" vienen en taxi hacia ti", " are coming together in a taxi");
                ShowMessage(names + verb + costText + "...", 4000);
                return true;
            } catch {
                for (int i = 0; i < spawnedEntries.Count; i++) {
                    try { ReleaseGuardPed(spawnedEntries[i]); activeGuards.Remove(spawnedEntries[i]); } catch { }
                }
                SafeDeletePed(driver);
                try { if (Exists(taxi)) taxi.Delete(); } catch { }
                return false;
            }
        }

        private void UpdateTaxiArrivals(double deltaMs) {
            if (taxiArrivals.Count == 0) return;

            Vector3 playerPos;
            try { playerPos = Player.Character.Position; } catch { return; }

            for (int i = taxiArrivals.Count - 1; i >= 0; i--) {
                TaxiArrival arr = taxiArrivals[i];
                if (arr == null || arr.Guards == null) {
                    ReleaseTaxiResources(arr);
                    taxiArrivals.RemoveAt(i);
                    continue;
                }

                // Filtrar guardias que sigan vivos
                for (int k = arr.Guards.Count - 1; k >= 0; k--) {
                    GuardEntry ge = arr.Guards[k];
                    if (ge == null || !Exists(ge.Ped) || ge.Ped.isDead) {
                        arr.Guards.RemoveAt(k);
                    }
                }
                if (arr.Guards.Count == 0) {
                    ReleaseTaxiResources(arr);
                    taxiArrivals.RemoveAt(i);
                    continue;
                }

                arr.ElapsedMs += deltaMs;

                if (!arr.Exiting) {
                    bool taxiValid = Exists(arr.Taxi) && Exists(arr.Driver) && !arr.Driver.isDead;
                    bool anyInTaxi = false;
                    if (taxiValid) {
                        for (int k = 0; k < arr.Guards.Count; k++) {
                            try { if (arr.Guards[k].Ped.isInVehicle(arr.Taxi)) { anyInTaxi = true; break; } } catch { }
                        }
                    }

                    Vector3 refPos = arr.Guards[0].Ped.Position;
                    try { if (taxiValid) refPos = arr.Taxi.Position; } catch { }
                    float distToPlayer = 999f;
                    float distToDrop = 999f;
                    try { distToPlayer = refPos.DistanceTo(playerPos); } catch { }
                    try { distToDrop = refPos.DistanceTo(arr.TargetPos); } catch { }

                    // Detectar si el taxi quedo atascado en trafico/obstaculo para bajar rapido en vez de esperar 20s.
                    if (taxiValid && arr.ElapsedMs > 2500.0) {
                        float spd = 0.0f;
                        try { spd = arr.Taxi.Speed; } catch { }
                        if (spd < 0.8f) arr.StuckMs += deltaMs;
                        else arr.StuckMs = 0.0;
                    }

                    if (!taxiValid || !anyInTaxi || distToPlayer <= 14.0f || distToDrop <= 11.0f || arr.StuckMs >= 3500.0 || arr.ElapsedMs >= 20000.0) {
                        arr.Exiting = true;
                        arr.ExitWaitMs = 0.0;
                        try {
                            if (Exists(arr.Driver) && !arr.Driver.isDead && Exists(arr.Taxi)) {
                                GTA.Native.Function.Call("TASK_CAR_TEMP_ACTION", arr.Driver, arr.Taxi, 1, 900);
                                arr.Driver.Task.ClearAll();
                            }
                        } catch { }
                        for (int k = 0; k < arr.Guards.Count; k++) {
                            GuardEntry ge = arr.Guards[k];
                            ge.VehicleYieldMs = 0.0;
                            try {
                                ge.Ped.BlockPermanentEvents = false;
                                if (Exists(arr.Taxi) && ge.Ped.isInVehicle(arr.Taxi)) {
                                    ge.Ped.Task.LeaveVehicle(arr.Taxi, true);
                                }
                            } catch { }
                        }
                    }
                } else {
                    arr.ExitWaitMs += deltaMs;
                    bool anyStillInTaxi = false;
                    if (Exists(arr.Taxi)) {
                        for (int k = 0; k < arr.Guards.Count; k++) {
                            try { if (arr.Guards[k].Ped.isInVehicle(arr.Taxi)) { anyStillInTaxi = true; break; } } catch { }
                        }
                    }

                    if (!anyStillInTaxi || arr.ExitWaitMs >= 3200.0) {
                        for (int k = 0; k < arr.Guards.Count; k++) {
                            GuardEntry ge = arr.Guards[k];
                            bool stillIn = false;
                            try { stillIn = Exists(arr.Taxi) && ge.Ped.isInVehicle(arr.Taxi); } catch { }
                            if (stillIn && Exists(arr.Taxi)) {
                                try {
                                    float sideX = (k % 2 == 0) ? 2.4f : -2.4f;
                                    float backY = -0.4f - (k * 0.9f);
                                    Vector3 outPos = arr.Taxi.GetOffsetPosition(new Vector3(sideX, backY, 0.1f));
                                    GTA.Native.Function.Call("WARP_CHAR_FROM_CAR_TO_COORD", ge.Ped, outPos.X, outPos.Y, outPos.Z);
                                } catch { }
                            }

                            ge.VehicleYieldMs = 0.0;
                            try {
                                ge.Ped.BlockPermanentEvents = false;
                                if (currentTactic != TacticMode.Hold && Player.Group.MemberCount < 6 && !Player.Group.isMember(ge.Ped)) {
                                    Player.Group.AddMember(ge.Ped, true);
                                }
                            } catch { }
                            ApplyTacticToGuard(ge, currentTactic);
                        }

                        GuardBanter(arr.Guards[0], PickBanter(BanterHiredLines), "GENERIC_HI");
                        string names = JoinGuardNames(arr.Guards);
                        string msg = (arr.Guards.Count == 1)
                            ? (names + L(" bajo del taxi y se unio a ti.", " stepped out of the taxi and joined you."))
                            : (names + L(" bajaron del taxi y se unieron a ti.", " stepped out of the taxi and joined you."));
                        ShowMessage(msg, 3400);

                        ReleaseTaxiResources(arr);
                        taxiArrivals.RemoveAt(i);
                    }
                }
            }
        }

        private void ReleaseTaxiResources(TaxiArrival arr) {
            if (arr == null) return;
            try {
                if (Exists(arr.Driver) && !arr.Driver.isDead) {
                    arr.Driver.BlockPermanentEvents = false;
                    if (Exists(arr.Taxi) && arr.Driver.isInVehicle(arr.Taxi)) {
                        arr.Driver.Task.CruiseWithVehicle(arr.Taxi, 16.0f, true);
                    }
                    arr.Driver.NoLongerNeeded();
                }
            } catch { }
            try {
                if (Exists(arr.Taxi)) {
                    arr.Taxi.NoLongerNeeded();
                }
            } catch { }
        }

        private void CancelPendingCall() {
            callPending = false;
            callRemainingMs = 0.0;
            pendingCallContacts.Clear();
            recruiterCallPending = false;
            recruiterCallRemainingMs = 0.0;
            recruiterCallingContacts.Clear();
            recruiterCallingZone = null;
        }

        private Vector3 FindRecallSpawnPosition(Vector3 playerPos) {
            try {
                Vector3 candidate = playerPos.Around(14.0f);
                Vector3 pavement = World.GetNextPositionOnPavement(candidate);
                float d = pavement.DistanceTo(playerPos);
                if (d >= 5.0f && d <= 26.0f && Math.Abs(pavement.Z - playerPos.Z) <= 5.0f) {
                    return pavement;
                }
            } catch {
            }
            return playerPos.Around(4.0f);
        }

        private void SyncGuardAmmoFromPed(GuardEntry g) {
            if (!enableLimitedAmmo || g == null || !Exists(g.Ped) || g.Ped.isDead) return;
            try {
                EnsureArsenalFromLegacy(g.Contact);
                for (int i = 0; i < g.Contact.Arsenal.Count; i++) {
                    GuardWeapon gw = g.Contact.Arsenal[i];
                    if (gw == null) continue;
                    int a = ReadWeaponAmmo(g.Ped, gw.Type);
                    if (a >= 0) gw.Ammo = Math.Min(a, GetMaxAmmoForWeapon(gw.Type));
                }
                SyncPrimarySecondary(g.Contact);
            } catch { }
        }

        private void SyncActiveContacts() {
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!Exists(g.Ped) || g.Ped.isDead) continue;
                try {
                    int hp = g.Ped.Health;
                    if (hp >= 105) {
                        g.Contact.Health = Math.Min(hp, g.Contact.MaxHealth);
                    }
                    int arm = g.Ped.Armor;
                    if (arm >= 0) {
                        g.Contact.Armor = Math.Min(arm, Math.Max(0, g.Contact.MaxArmor));
                    }
                    SyncGuardAmmoFromPed(g);
                } catch {
                }
            }
        }

        private void SaveRosterIfEnabled() {
            // Persistencia en disco solo cuando el juego guarda partida (autosave/casa).
            // Aqui solo sincronizamos datos en memoria.
            if (!enablePersistence) return;
            SyncActiveContacts();
        }

        private void InitSaveMonitor() {
            saveWatchDirs.Clear();
            try {
                // Ruta OneDrive indicada por el usuario
                saveWatchDirs.Add(@"C:\Users\luism\OneDrive\Documents\Rockstar Games\GTA IV");

                string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (!string.IsNullOrEmpty(docs)) {
                    saveWatchDirs.Add(Path.Combine(docs, @"Rockstar Games\GTA IV"));
                }

                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (!string.IsNullOrEmpty(localApp)) {
                    saveWatchDirs.Add(Path.Combine(localApp, @"Rockstar Games\GTA IV"));
                }

                // Expandir a subcarpetas hasta 2 niveles (incluyendo Profiles\<ProfileID>\SGTA4xx y savegames).
                List<string> expanded = new List<string>();
                for (int i = 0; i < saveWatchDirs.Count; i++) {
                    string baseDir = saveWatchDirs[i];
                    AddSaveWatchDir(expanded, baseDir);
                    AddSaveWatchDir(expanded, Path.Combine(baseDir, "savegames"));
                    AddSaveWatchDir(expanded, Path.Combine(baseDir, "Profiles"));

                    try {
                        if (Directory.Exists(baseDir)) {
                            string[] subs = Directory.GetDirectories(baseDir);
                            for (int s = 0; s < subs.Length; s++) {
                                string sub = subs[s];
                                AddSaveWatchDir(expanded, sub);
                                AddSaveWatchDir(expanded, Path.Combine(sub, "savegames"));
                                try {
                                    string[] sub2 = Directory.GetDirectories(sub);
                                    for (int s2 = 0; s2 < sub2.Length; s2++) {
                                        AddSaveWatchDir(expanded, sub2[s2]);
                                    }
                                } catch {
                                }
                            }
                        }
                    } catch {
                    }
                }
                saveWatchDirs = expanded;

                string initSlot;
                lastKnownGameSaveWriteUtc = GetLatestGameSaveWriteUtc(out initSlot);
                saveMonitorInitialized = true;
            } catch {
                saveMonitorInitialized = true;
            }
        }

        private void AddSaveWatchDir(List<string> list, string dir) {
            try {
                if (string.IsNullOrEmpty(dir)) return;
                string full = Path.GetFullPath(dir);
                if (!Directory.Exists(full)) return;
                for (int i = 0; i < list.Count; i++) {
                    if (string.Equals(list[i], full, StringComparison.OrdinalIgnoreCase)) return;
                }
                list.Add(full);
            } catch {
            }
        }

        private DateTime GetLatestGameSaveWriteUtc(out string latestSlotName) {
            DateTime latest = DateTime.MinValue;
            latestSlotName = "";
            for (int i = 0; i < saveWatchDirs.Count; i++) {
                string dir = saveWatchDirs[i];
                try {
                    if (!Directory.Exists(dir)) continue;
                    string[] files = Directory.GetFiles(dir);
                    for (int f = 0; f < files.Length; f++) {
                        string name = Path.GetFileName(files[f]);
                        // GTA IV save files suelen llamarse SGTA4xx; aceptamos tambien otros por si acaso.
                        bool looksSave = (name != null && name.ToUpperInvariant().StartsWith("SGTA"));
                        if (!looksSave) continue;
                        DateTime wt = File.GetLastWriteTimeUtc(files[f]);
                        if (wt > latest) {
                            latest = wt;
                            latestSlotName = Path.GetFileNameWithoutExtension(name).ToUpperInvariant();
                        }
                    }
                } catch {
                }
            }
            return latest;
        }

        private string GetSlotFilePath(string slotName) {
            if (string.IsNullOrEmpty(slotName) || slotName == "Default") return rosterPath;
            string safe = SanitizeValue(slotName).Replace("\\", "").Replace("/", "").Replace(":", "");
            if (safe.Length == 0) return rosterPath;
            return Path.Combine(rosterSlotsDir, safe + ".ini");
        }

        private bool ReadSlotMetadata(string filePath, out string slotName, out int savedMoney, out Vector3 savedPos, out bool hasPos, out string savedAt, out int contactCount) {
            slotName = Path.GetFileNameWithoutExtension(filePath);
            savedMoney = -1;
            savedPos = Vector3.Zero;
            hasPos = false;
            savedAt = "";
            contactCount = 0;
            if (!File.Exists(filePath)) return false;
            try {
                string[] lines = File.ReadAllText(filePath, Encoding.ASCII).Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None);
                bool inMeta = false;
                float px = 0f, py = 0f, pz = 0f;
                bool hasX = false, hasY = false, hasZ = false;
                for (int i = 0; i < lines.Length; i++) {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line.StartsWith(";")) continue;
                    if (line.StartsWith("[") && line.EndsWith("]")) {
                        string sec = line.Substring(1, line.Length - 2).Trim();
                        inMeta = (sec == "Meta");
                        if (sec.StartsWith("Contacto_")) contactCount++;
                        continue;
                    }
                    if (!inMeta) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();
                    if (key == "SlotName" && val.Length > 0) slotName = val;
                    else if (key == "SavedMoney") int.TryParse(val, out savedMoney);
                    else if (key == "SavedPosX") hasX = float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out px);
                    else if (key == "SavedPosY") hasY = float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out py);
                    else if (key == "SavedPosZ") hasZ = float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out pz);
                    else if (key == "SavedAt") savedAt = val;
                }
                if (hasX && hasY && hasZ) {
                    savedPos = new Vector3(px, py, pz);
                    hasPos = true;
                }
                return true;
            } catch {
                return false;
            }
        }

        private void ClearAllSlotState(string slotLabel) {
            CleanupPersonalVehicleTransientEntities();
            roster.Clear();
            fallenRoster.Clear();
            agendaQueuedContactIds.Clear();
            deliveryQueuedContactIds.Clear();
            contractsCompleted = 0;
            contractStreak = 0;
            personalVehicles = new PersonalVehicleData[] { new PersonalVehicleData(), new PersonalVehicleData() };
            activeRosterSlot = string.IsNullOrEmpty(slotLabel) ? L("Sin guardar", "Unsaved") : slotLabel;
        }

        private void TryAutoSelectRosterSlotByFingerprint() {
            if (!enablePersistence || activeGuards.Count > 0) return;

            int curMoney = -1;
            Vector3 curPos = Vector3.Zero;
            try {
                curMoney = Player.Money;
                curPos = Player.Character.Position;
            } catch { return; }

            string[] files = null;
            if (!string.IsNullOrEmpty(rosterSlotsDir) && Directory.Exists(rosterSlotsDir)) {
                try { files = Directory.GetFiles(rosterSlotsDir, "*.ini"); } catch { files = null; }
            }

            if (files == null || files.Length == 0) {
                // Sin archivos por ranura aun: verificar huella estricta del archivo legado si existe, si no iniciar vacio.
                if (File.Exists(rosterPath)) {
                    string sName, sAt;
                    int sMoney, sContacts;
                    Vector3 sPos;
                    bool hasPos;
                    if (ReadSlotMetadata(rosterPath, out sName, out sMoney, out sPos, out hasPos, out sAt, out sContacts)
                        && sMoney >= 0 && sMoney == curMoney
                        && (curMoney > 0 || (hasPos && curPos.DistanceTo(sPos) <= 35.0f))) {
                        LoadRosterFromFile(rosterPath, string.IsNullOrEmpty(sName) ? "Default" : sName);
                        return;
                    }
                }
                ClearAllSlotState(L("Sin guardar", "Unsaved"));
                return;
            }

            string bestFile = null;
            string bestSlot = null;
            int bestScore = 0;

            for (int i = 0; i < files.Length; i++) {
                string sName, sAt;
                int sMoney, sContacts;
                Vector3 sPos;
                bool hasPos;
                if (!ReadSlotMetadata(files[i], out sName, out sMoney, out sPos, out hasPos, out sAt, out sContacts)) continue;

                // Huella estricta: exigir coincidencia exacta de dinero para evitar falsos positivos
                // cuando una partida antigua y una nueva empiezan en el mismo piso franco (ej. Hove Beach).
                if (sMoney < 0 || sMoney != curMoney) continue;
                if (curMoney == 0 && (!hasPos || curPos.DistanceTo(sPos) > 35.0f)) continue;

                int score = 100;
                if (hasPos) {
                    float d = curPos.DistanceTo(sPos);
                    if (d <= 28.0f) score += 50;
                    else if (d <= 120.0f) score += 20;
                }

                if (score > bestScore) {
                    bestScore = score;
                    bestFile = files[i];
                    bestSlot = sName;
                }
            }

            if (bestFile != null && bestScore >= 100) {
                LoadRosterFromFile(bestFile, bestSlot);
                ShowMessage(L("Agenda cargada (", "Roster loaded (") + bestSlot + "): " + roster.Count + L(" contacto(s).", " contact(s)."), 3000);
            } else {
                // Partida antigua o nueva donde no se habia usado el mod: iniciar siempre con agenda vacia.
                ClearAllSlotState(L("Sin guardar", "Unsaved"));
                ShowMessage(L("Partida sin agenda previa: iniciando en blanco (F10 > Agenda > Ranura para elegir otra).", "Save has no prior roster: starting fresh (F10 > Roster > Save slot to switch)."), 3200);
            }
        }


        private void CheckGameSaveAndPersist(double deltaMs) {
            if (!enablePersistence) return;
            if (!saveMonitorInitialized) InitSaveMonitor();

            // 1) Procesar resultado del escaneo en segundo plano (sin bloquear el hilo del script con I/O en OneDrive).
            DateTime latest = DateTime.MinValue;
            string latestSlot = "";
            lock (saveScanLock) {
                latest = bgLatestSaveWriteUtc;
                latestSlot = bgLatestSaveSlot;
            }

            if (latest != DateTime.MinValue) {
                if (lastKnownGameSaveWriteUtc == DateTime.MinValue) {
                    lastKnownGameSaveWriteUtc = latest;
                } else if (latest > lastKnownGameSaveWriteUtc) {
                    lastKnownGameSaveWriteUtc = latest;
                    try {
                        SyncActiveContacts();
                        if (!string.IsNullOrEmpty(latestSlot)) {
                            activeRosterSlot = latestSlot;
                        }
                        SaveRoster(activeRosterSlot);
                        ShowMessage(L("Agenda guardada en ranura ", "Roster saved to slot ") + activeRosterSlot + ".", 2200);
                    } catch {
                    }
                }
            }

            // 2) Lanzar siguiente comprobacion de carpetas de guardado en ThreadPool cada 2.5s.
            saveCheckElapsedMs += deltaMs;
            if (saveCheckElapsedMs < 2500.0) return;
            saveCheckElapsedMs = 0.0;

            bool shouldStart = false;
            lock (saveScanLock) {
                if (!saveScanInFlight) {
                    saveScanInFlight = true;
                    shouldStart = true;
                }
            }
            if (!shouldStart) return;

            string[] dirsCopy = saveWatchDirs.ToArray();
            System.Threading.ThreadPool.QueueUserWorkItem(delegate {
                DateTime foundLatest = DateTime.MinValue;
                string foundSlot = "";
                try {
                    for (int i = 0; i < dirsCopy.Length; i++) {
                        string dir = dirsCopy[i];
                        try {
                            if (!Directory.Exists(dir)) continue;
                            string[] files = Directory.GetFiles(dir);
                            for (int f = 0; f < files.Length; f++) {
                                string name = Path.GetFileName(files[f]);
                                bool looksSave = (name != null && name.ToUpperInvariant().StartsWith("SGTA"));
                                if (!looksSave) continue;
                                DateTime wt = File.GetLastWriteTimeUtc(files[f]);
                                if (wt > foundLatest) {
                                    foundLatest = wt;
                                    foundSlot = Path.GetFileNameWithoutExtension(name).ToUpperInvariant();
                                }
                            }
                        } catch {
                        }
                    }
                } catch {
                }
                lock (saveScanLock) {
                    if (foundLatest > bgLatestSaveWriteUtc) {
                        bgLatestSaveWriteUtc = foundLatest;
                        bgLatestSaveSlot = foundSlot;
                    }
                    saveScanInFlight = false;
                }
            });
        }

        private void SaveRoster() {
            SaveRoster(activeRosterSlot);
        }

        private void SaveRoster(string slotName) {
            try {
                int curMoney = -1;
                Vector3 curPos = Vector3.Zero;
                bool hasPos = false;
                try {
                    if (Player.isPlaying && Exists(Player.Character)) {
                        curMoney = Player.Money;
                        curPos = Player.Character.Position;
                        hasPos = true;
                    }
                } catch { }

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("; Agenda persistente de PaidBodyguards (no editar mientras juegas)");
                sb.AppendLine("[Meta]");
                sb.AppendLine("NextId=" + nextContactId);
                sb.AppendLine("SlotName=" + SanitizeValue(string.IsNullOrEmpty(slotName) ? "Default" : slotName));
                sb.AppendLine("ContractsCompleted=" + Math.Max(0, contractsCompleted));
                sb.AppendLine("ContractStreak=" + Math.Max(0, contractStreak));
                if (curMoney >= 0) sb.AppendLine("SavedMoney=" + curMoney);
                if (hasPos) {
                    sb.AppendLine("SavedPosX=" + curPos.X.ToString("0.0", CultureInfo.InvariantCulture));
                    sb.AppendLine("SavedPosY=" + curPos.Y.ToString("0.0", CultureInfo.InvariantCulture));
                    sb.AppendLine("SavedPosZ=" + curPos.Z.ToString("0.0", CultureInfo.InvariantCulture));
                }
                sb.AppendLine("SavedAt=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
                sb.AppendLine();

                for (int i = 0; i < roster.Count; i++) {
                    GuardContact c = roster[i];
                    sb.AppendLine("[Contacto_" + i + "]");
                    sb.AppendLine("Id=" + c.Id);
                    sb.AppendLine("Name=" + SanitizeValue(c.Name));
                    sb.AppendLine("Tier=" + c.Tier.ToString());
                    sb.AppendLine("RoleName=" + SanitizeValue(c.RoleName));
                    sb.AppendLine("ModelHash=" + c.ModelHash);
                    if (!string.IsNullOrEmpty(c.AppearanceData)) {
                        sb.AppendLine("AppearanceData=" + SanitizeValue(c.AppearanceData));
                    }
                    sb.AppendLine("Health=" + c.Health);
                    sb.AppendLine("MaxHealth=" + c.MaxHealth);
                    sb.AppendLine("Armor=" + c.Armor);
                    sb.AppendLine("MaxArmor=" + c.MaxArmor);
                    sb.AppendLine("Accuracy=" + c.Accuracy);
                    sb.AppendLine("Helmet=" + (c.Helmet ? "true" : "false"));
                    sb.AppendLine("Salary=" + c.Salary);
                    sb.AppendLine("RecruitCost=" + c.RecruitCost);
                    sb.AppendLine("Medkits=" + c.Medkits);
                    sb.AppendLine("MaxMedkits=" + c.MaxMedkits);
                    sb.AppendLine("RepairKits=" + c.RepairKits);
                    sb.AppendLine("MaxRepairKits=" + c.MaxRepairKits);
                    sb.AppendLine("RepairsDone=" + Math.Max(0, c.RepairsDone));
                    sb.AppendLine("Ammo=" + c.Ammo);
                    sb.AppendLine("SecondaryAmmo=" + c.SecondaryAmmo);
                    sb.AppendLine("PrimaryWeapon=" + c.PrimaryWeapon.ToString());
                    sb.AppendLine("SecondaryWeapon=" + c.SecondaryWeapon.ToString());
                    sb.AppendLine("MeleeWeapon=" + c.MeleeWeapon.ToString());
                    EnsureArsenalFromLegacy(c);
                    sb.AppendLine("Arsenal=" + BuildArsenalString(c));
                    sb.AppendLine("IncapacitatedUntilUtcTicks=" + c.IncapacitatedUntilUtcTicks.ToString());
                    sb.AppendLine("Level=" + ClampInt(c.Level, 1, maxLevel));
                    sb.AppendLine("XP=" + Math.Max(0, c.XP));
                    sb.AppendLine("Loyalty=" + ClampInt(c.Loyalty, 0, 100));
                    sb.AppendLine("Kills=" + Math.Max(0, c.Kills));
                    sb.AppendLine("Knockdowns=" + Math.Max(0, c.Knockdowns));
                    sb.AppendLine("HealsDone=" + Math.Max(0, c.HealsDone));
                    sb.AppendLine("TimesDowned=" + Math.Max(0, c.TimesDowned));
                    sb.AppendLine();
                }

                for (int i = 0; i < fallenRoster.Count; i++) {
                    FallenGuardRecord f = fallenRoster[i];
                    sb.AppendLine("[Caido_" + i + "]");
                    sb.AppendLine("Name=" + SanitizeValue(f.Name));
                    sb.AppendLine("RoleName=" + SanitizeValue(f.RoleName));
                    sb.AppendLine("Tier=" + f.Tier.ToString());
                    sb.AppendLine("Level=" + ClampInt(f.Level, 1, maxLevel));
                    sb.AppendLine("XP=" + Math.Max(0, f.XP));
                    sb.AppendLine("MaxHealth=" + f.MaxHealth);
                    sb.AppendLine("MaxArmor=" + f.MaxArmor);
                    sb.AppendLine("Accuracy=" + ClampInt(f.Accuracy, 0, 100));
                    sb.AppendLine("Loyalty=" + ClampInt(f.Loyalty, 0, 100));
                    sb.AppendLine("Kills=" + Math.Max(0, f.Kills));
                    sb.AppendLine("Knockdowns=" + Math.Max(0, f.Knockdowns));
                    sb.AppendLine("HealsDone=" + Math.Max(0, f.HealsDone));
                    sb.AppendLine("TimesDowned=" + Math.Max(0, f.TimesDowned));
                    sb.AppendLine("WeaponsSummary=" + SanitizeValue(f.WeaponsSummary));
                    sb.AppendLine("FallenDate=" + SanitizeValue(f.FallenDate));
                    sb.AppendLine();
                }

                AppendPersonalVehicleSection(sb, "VehiculoPersonal", PersonalSlotCar);
                AppendPersonalVehicleSection(sb, "MotoPersonal", PersonalSlotBike);

                string content = sb.ToString();
                // Guardar copia global de respaldo + copia independiente por ranura SGTA4xx.
                File.WriteAllText(rosterPath, content, Encoding.ASCII);
                if (!string.IsNullOrEmpty(slotName) && slotName != "Default" && !string.IsNullOrEmpty(rosterSlotsDir)) {
                    try {
                        if (!Directory.Exists(rosterSlotsDir)) Directory.CreateDirectory(rosterSlotsDir);
                        File.WriteAllText(GetSlotFilePath(slotName), content, Encoding.ASCII);
                    } catch { }
                }
            } catch {
            }
        }

        private void AppendPersonalVehicleSection(StringBuilder sb, string sectionName, int slot) {
            PersonalVehicleData pv = GetPersonalSlot(slot);
            if (pv == null || !pv.HasVehicle) return;
            Vehicle activeV = (slot >= 0 && slot < activePersonalVehicles.Length) ? activePersonalVehicles[slot] : null;
            if (Exists(activeV) && !pv.IsDestroyed) {
                try {
                    Vector3 pvPos = activeV.Position;
                    pv.HasLastParkedPos = true;
                    pv.LastParkedX = pvPos.X;
                    pv.LastParkedY = pvPos.Y;
                    pv.LastParkedZ = pvPos.Z;
                    pv.LastParkedHeading = activeV.Heading;
                    int curC1 = activeV.Color.Index;
                    if (curC1 >= 0) pv.Color1Index = curC1;
                } catch { }
            }
            sb.AppendLine("[" + sectionName + "]");
            sb.AppendLine("HasVehicle=true");
            sb.AppendLine("ModelName=" + SanitizeValue(pv.ModelName));
            sb.AppendLine("DisplayName=" + SanitizeValue(pv.DisplayName));
            sb.AppendLine("BaseValue=" + Math.Max(0, pv.BaseValue));
            sb.AppendLine("Color1Index=" + pv.Color1Index);
            sb.AppendLine("Color2Index=" + pv.Color2Index);
            sb.AppendLine("SpecularIndex=" + pv.SpecularIndex);
            if (pv.HasSavedExtras) {
                sb.AppendLine("HasSavedExtras=true");
                sb.AppendLine("ExtrasMask=" + pv.ExtrasMask);
            }
            sb.AppendLine("IsBike=" + (pv.IsBike ? "true" : "false"));
            sb.AppendLine("IsDestroyed=" + (pv.IsDestroyed ? "true" : "false"));
            sb.AppendLine("EngineHealth=" + pv.EngineHealth.ToString("0.0", CultureInfo.InvariantCulture));
            sb.AppendLine("BodyHealth=" + pv.BodyHealth);
            sb.AppendLine("HasLastParkedPos=" + (pv.HasLastParkedPos ? "true" : "false"));
            if (pv.HasLastParkedPos) {
                sb.AppendLine("LastParkedX=" + pv.LastParkedX.ToString("0.00", CultureInfo.InvariantCulture));
                sb.AppendLine("LastParkedY=" + pv.LastParkedY.ToString("0.00", CultureInfo.InvariantCulture));
                sb.AppendLine("LastParkedZ=" + pv.LastParkedZ.ToString("0.00", CultureInfo.InvariantCulture));
                sb.AppendLine("LastParkedHeading=" + pv.LastParkedHeading.ToString("0.0", CultureInfo.InvariantCulture));
            }
            if (pv.PendingDuplicateCleanup && !string.IsNullOrEmpty(pv.CleanupModelName)) {
                sb.AppendLine("PendingDuplicateCleanup=true");
                sb.AppendLine("CleanupModelName=" + SanitizeValue(pv.CleanupModelName));
                sb.AppendLine("CleanupColor1Index=" + pv.CleanupColor1Index);
                sb.AppendLine("CleanupPosX=" + pv.CleanupPosX.ToString("0.00", CultureInfo.InvariantCulture));
                sb.AppendLine("CleanupPosY=" + pv.CleanupPosY.ToString("0.00", CultureInfo.InvariantCulture));
                sb.AppendLine("CleanupPosZ=" + pv.CleanupPosZ.ToString("0.00", CultureInfo.InvariantCulture));
            }
            sb.AppendLine();
        }

        private void LoadRosterFromFile(string path, string slotName) {
            CleanupPersonalVehicleTransientEntities();
            roster.Clear();
            fallenRoster.Clear();
            agendaQueuedContactIds.Clear();
            deliveryQueuedContactIds.Clear();
            contractsCompleted = 0;
            contractStreak = 0;
            personalVehicles = new PersonalVehicleData[] { new PersonalVehicleData(), new PersonalVehicleData() };
            activeRosterSlot = string.IsNullOrEmpty(slotName) ? "Default" : slotName;
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;

            try {
                string[] lines = File.ReadAllText(path, Encoding.ASCII).Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None);
                string section = "";
                GuardContact current = null;
                FallenGuardRecord currentFallen = null;
                PersonalVehicleData loadedMainVeh = new PersonalVehicleData();
                PersonalVehicleData loadedBikeVeh = new PersonalVehicleData();

                for (int i = 0; i < lines.Length; i++) {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line.StartsWith(";")) continue;

                    if (line.StartsWith("[") && line.EndsWith("]")) {
                        if (current != null && current.ModelHash != 0) {
                            roster.Add(current);
                        }
                        if (currentFallen != null && !string.IsNullOrEmpty(currentFallen.Name)) {
                            fallenRoster.Add(currentFallen);
                        }
                        current = null;
                        currentFallen = null;
                        section = line.Substring(1, line.Length - 2).Trim();
                        if (section.StartsWith("Contacto_")) {
                            current = new GuardContact();
                            current.Name = "Contacto";
                            current.Tier = GuardTier.Civilian;
                            current.RoleName = "Civil";
                            current.MaxHealth = healthCivilian;
                            current.Health = healthCivilian;
                            current.Ammo = ammoInitial;
                            current.SecondaryAmmo = Math.Max(0, ammoInitial / 2);
                            current.PrimaryWeapon = Weapon.Unarmed;
                            current.SecondaryWeapon = Weapon.Unarmed;
                            current.Level = 1;
                            current.XP = 0;
                            current.Loyalty = initialLoyalty;
                            current.Kills = 0;
                            current.Knockdowns = 0;
                            current.HealsDone = 0;
                            current.TimesDowned = 0;
                        } else if (section.StartsWith("Caido_")) {
                            currentFallen = new FallenGuardRecord();
                        }
                        continue;
                    }

                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();

                    if (section == "Meta" && key == "NextId") {
                        int parsedId;
                        if (int.TryParse(val, out parsedId) && parsedId > 0) {
                            nextContactId = parsedId;
                        }
                    } else if (section == "Meta" && key == "ContractsCompleted") {
                        int parsedC;
                        if (int.TryParse(val, out parsedC) && parsedC >= 0) contractsCompleted = parsedC;
                    } else if (section == "Meta" && key == "ContractStreak") {
                        int parsedS;
                        if (int.TryParse(val, out parsedS) && parsedS >= 0) contractStreak = parsedS;
                    } else if (section == "VehiculoPersonal") {
                        ApplyPersonalVehicleField(loadedMainVeh, key, val);
                    } else if (section == "MotoPersonal") {
                        ApplyPersonalVehicleField(loadedBikeVeh, key, val);
                    } else if (current != null) {
                        ApplyContactField(current, key, val);
                    } else if (currentFallen != null) {
                        ApplyFallenField(currentFallen, key, val);
                    }
                }

                if (current != null && current.ModelHash != 0) {
                    roster.Add(current);
                }
                if (currentFallen != null && !string.IsNullOrEmpty(currentFallen.Name)) {
                    fallenRoster.Add(currentFallen);
                }

                // Migracion compatible: si una partida anterior guardo una moto en [VehiculoPersonal], moverla al slot de moto.
                if (loadedBikeVeh.HasVehicle) {
                    loadedBikeVeh.IsBike = true;
                    personalVehicles[PersonalSlotBike] = loadedBikeVeh;
                }
                if (loadedMainVeh.HasVehicle) {
                    if (loadedMainVeh.IsBike && !personalVehicles[PersonalSlotBike].HasVehicle) {
                        personalVehicles[PersonalSlotBike] = loadedMainVeh;
                    } else {
                        loadedMainVeh.IsBike = false;
                        personalVehicles[PersonalSlotCar] = loadedMainVeh;
                    }
                }

                for (int i = 0; i < roster.Count; i++) {
                    GuardContact c = roster[i];
                    if (c.RecruitCost <= 0) {
                        c.RecruitCost = GetRecruitCostByTier(c.Tier);
                    }
                    if (CanDoMedical(c) && c.MaxMedkits <= 0) {
                        c.MaxMedkits = initialMedkits;
                    }
                    if (CanDoMechanic(c) && c.MaxRepairKits <= 0) {
                        c.MaxRepairKits = initialRepairKits;
                    }
                    // Compatibilidad: rosters viejos sin Arsenal.
                    EnsureArsenalFromLegacy(c);
                }

                for (int i = 0; i < roster.Count; i++) {
                    if (roster[i].Id >= nextContactId) {
                        nextContactId = roster[i].Id + 1;
                    }
                }
            } catch {
            }
        }

        private void ApplyContactField(GuardContact c, string key, string val) {
            int n;
            bool b;
            switch (key) {
                case "Id":
                    if (int.TryParse(val, out n)) c.Id = n;
                    break;
                case "Name":
                    if (val.Length > 0) c.Name = val;
                    break;
                case "Tier":
                    try {
                        c.Tier = (GuardTier)Enum.Parse(typeof(GuardTier), val, true);
                    } catch {
                    }
                    break;
                case "RoleName":
                    if (val.Length > 0) c.RoleName = val;
                    break;
                case "ModelHash":
                    if (int.TryParse(val, out n)) c.ModelHash = n;
                    break;
                case "AppearanceData":
                    if (val.Length > 0) c.AppearanceData = val;
                    break;
                case "Health":
                    if (int.TryParse(val, out n)) c.Health = Math.Max(105, n);
                    break;
                case "MaxHealth":
                    if (int.TryParse(val, out n)) c.MaxHealth = ClampInt(n, 130, 2000);
                    break;
                case "Armor":
                    if (int.TryParse(val, out n)) c.Armor = ClampInt(n, 0, 200);
                    break;
                case "MaxArmor":
                    if (int.TryParse(val, out n)) c.MaxArmor = ClampInt(n, 0, 200);
                    break;
                case "Accuracy":
                    if (int.TryParse(val, out n)) c.Accuracy = ClampInt(n, 0, 100);
                    break;
                case "Helmet":
                    if (bool.TryParse(val, out b)) c.Helmet = b;
                    break;
                case "Salary":
                    if (int.TryParse(val, out n)) c.Salary = Math.Max(0, n);
                    break;
                case "RecruitCost":
                    if (int.TryParse(val, out n)) c.RecruitCost = Math.Max(0, n);
                    break;
                case "Medkits":
                    if (int.TryParse(val, out n)) c.Medkits = ClampInt(n, 0, 10);
                    break;
                case "MaxMedkits":
                    if (int.TryParse(val, out n)) c.MaxMedkits = ClampInt(n, 0, 10);
                    break;
                case "RepairKits":
                    if (int.TryParse(val, out n)) c.RepairKits = ClampInt(n, 0, 10);
                    break;
                case "MaxRepairKits":
                    if (int.TryParse(val, out n)) c.MaxRepairKits = ClampInt(n, 0, 10);
                    break;
                case "RepairsDone":
                    if (int.TryParse(val, out n)) c.RepairsDone = Math.Max(0, n);
                    break;
                case "Ammo":
                    if (int.TryParse(val, out n)) c.Ammo = ClampInt(n, 0, ammoMax);
                    break;
                case "SecondaryAmmo":
                    if (int.TryParse(val, out n)) c.SecondaryAmmo = ClampInt(n, 0, ammoMax);
                    break;
                case "PrimaryWeapon":
                    c.PrimaryWeapon = ParseWeapon(val, Weapon.Unarmed);
                    break;
                case "SecondaryWeapon":
                    c.SecondaryWeapon = ParseWeapon(val, Weapon.Unarmed);
                    break;
                case "MeleeWeapon":
                    c.MeleeWeapon = ParseWeapon(val, Weapon.Unarmed);
                    break;
                case "Arsenal":
                    c.Arsenal = ParseArsenal(val);
                    break;
                case "IncapacitatedUntilUtcTicks":
                    long incap = 0;
                    if (long.TryParse(val, out incap)) c.IncapacitatedUntilUtcTicks = incap;
                    break;
                case "Level":
                    if (int.TryParse(val, out n)) c.Level = ClampInt(n, 1, maxLevel);
                    break;
                case "XP":
                    if (int.TryParse(val, out n)) c.XP = Math.Max(0, n);
                    break;
                case "Loyalty":
                    if (int.TryParse(val, out n)) c.Loyalty = ClampInt(n, 0, 100);
                    break;
                case "Kills":
                    if (int.TryParse(val, out n)) c.Kills = Math.Max(0, n);
                    break;
                case "Knockdowns":
                    if (int.TryParse(val, out n)) c.Knockdowns = Math.Max(0, n);
                    break;
                case "HealsDone":
                    if (int.TryParse(val, out n)) c.HealsDone = Math.Max(0, n);
                    break;
                case "TimesDowned":
                    if (int.TryParse(val, out n)) c.TimesDowned = Math.Max(0, n);
                    break;
            }
        }

        private void ApplyPersonalVehicleField(PersonalVehicleData pv, string key, string val) {
            if (pv == null) return;
            int n;
            float fv;
            bool b;
            switch (key) {
                case "HasVehicle": if (bool.TryParse(val, out b)) pv.HasVehicle = b; break;
                case "ModelName": if (val.Length > 0) pv.ModelName = val; break;
                case "DisplayName": if (val.Length > 0) pv.DisplayName = val; break;
                case "BaseValue": if (int.TryParse(val, out n)) pv.BaseValue = Math.Max(0, n); break;
                case "Color1Index": if (int.TryParse(val, out n)) pv.Color1Index = n; break;
                case "Color2Index": if (int.TryParse(val, out n)) pv.Color2Index = n; break;
                case "SpecularIndex": if (int.TryParse(val, out n)) pv.SpecularIndex = n; break;
                case "HasSavedExtras": if (bool.TryParse(val, out b)) pv.HasSavedExtras = b; break;
                case "ExtrasMask": if (int.TryParse(val, out n)) pv.ExtrasMask = n; break;
                case "IsBike": if (bool.TryParse(val, out b)) pv.IsBike = b; break;
                case "IsDestroyed": if (bool.TryParse(val, out b)) pv.IsDestroyed = b; break;
                case "EngineHealth": if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out fv)) pv.EngineHealth = ClampFloat(fv, 0.0f, 1000.0f); break;
                case "BodyHealth": if (int.TryParse(val, out n)) pv.BodyHealth = ClampInt(n, 0, 1000); break;
                case "HasLastParkedPos": if (bool.TryParse(val, out b)) pv.HasLastParkedPos = b; break;
                case "LastParkedX": if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out fv)) pv.LastParkedX = fv; break;
                case "LastParkedY": if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out fv)) pv.LastParkedY = fv; break;
                case "LastParkedZ": if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out fv)) pv.LastParkedZ = fv; break;
                case "LastParkedHeading": if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out fv)) pv.LastParkedHeading = fv; break;
                case "PendingDuplicateCleanup": if (bool.TryParse(val, out b)) pv.PendingDuplicateCleanup = b; break;
                case "CleanupModelName": if (val.Length > 0) pv.CleanupModelName = val; break;
                case "CleanupColor1Index": if (int.TryParse(val, out n)) pv.CleanupColor1Index = n; break;
                case "CleanupPosX": if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out fv)) pv.CleanupPosX = fv; break;
                case "CleanupPosY": if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out fv)) pv.CleanupPosY = fv; break;
                case "CleanupPosZ": if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out fv)) pv.CleanupPosZ = fv; break;
            }
        }

        private void ApplyFallenField(FallenGuardRecord f, string key, string val) {
            int n;
            switch (key) {
                case "Name": if (val.Length > 0) f.Name = val; break;
                case "RoleName": if (val.Length > 0) f.RoleName = val; break;
                case "Tier":
                    try { f.Tier = (GuardTier)Enum.Parse(typeof(GuardTier), val, true); } catch { }
                    break;
                case "Level": if (int.TryParse(val, out n)) f.Level = ClampInt(n, 1, maxLevel); break;
                case "XP": if (int.TryParse(val, out n)) f.XP = Math.Max(0, n); break;
                case "MaxHealth": if (int.TryParse(val, out n)) f.MaxHealth = ClampInt(n, 100, 2000); break;
                case "MaxArmor": if (int.TryParse(val, out n)) f.MaxArmor = ClampInt(n, 0, 200); break;
                case "Accuracy": if (int.TryParse(val, out n)) f.Accuracy = ClampInt(n, 0, 100); break;
                case "Loyalty": if (int.TryParse(val, out n)) f.Loyalty = ClampInt(n, 0, 100); break;
                case "Kills": if (int.TryParse(val, out n)) f.Kills = Math.Max(0, n); break;
                case "Knockdowns": if (int.TryParse(val, out n)) f.Knockdowns = Math.Max(0, n); break;
                case "HealsDone": if (int.TryParse(val, out n)) f.HealsDone = Math.Max(0, n); break;
                case "TimesDowned": if (int.TryParse(val, out n)) f.TimesDowned = Math.Max(0, n); break;
                case "WeaponsSummary": if (val.Length > 0) f.WeaponsSummary = val; break;
                case "FallenDate": f.FallenDate = val; break;
            }
        }

        private static readonly string[] NamesRussianMale = new string[] {
            "Viktor", "Alexei", "Ivan", "Sergei", "Dimitri", "Andrei", "Nikolai", "Pavel",
            "Vasily", "Oleg", "Maxim", "Artem", "Kirill", "Yuri", "Boris", "Piotr",
            "Marek", "Anton", "Vlad", "Roman", "Kamil", "Sasha"
        };
        private static readonly string[] NamesRussianFemale = new string[] {
            "Nadia", "Katya", "Tania", "Irina", "Vera", "Anya", "Daria", "Olga",
            "Svetlana", "Yulia", "Alina", "Mila", "Nina", "Polina", "Zoya"
        };
        private static readonly string[] NamesBalkanMale = new string[] {
            "Bledar", "Dragan", "Zoran", "Stefan", "Filip", "Ilija", "Goran", "Luka",
            "Bogdan", "Milan", "Dardan", "Arben"
        };
        private static readonly string[] NamesItalianMale = new string[] {
            "Vito", "Sal", "Enzo", "Lorenzo", "Fabio", "Matteo", "Gianni", "Rocco",
            "Carmine", "Vinny", "Frankie", "Johnny", "Tommy", "Joey", "Paulie", "Sonny",
            "Marco", "Bruno", "Dante"
        };
        private static readonly string[] NamesJamaicanMale = new string[] {
            "Devon", "Desmond", "Errol", "Winston", "Delroy", "Lloyd", "Cedric", "Neville",
            "Rohan", "Carlton", "Barrington", "Marlon", "Orville", "Donovan"
        };
        private static readonly string[] NamesChineseMale = new string[] {
            "Wei", "Chen", "Ming", "Jun", "Bao", "Hao", "Liang", "Tao",
            "Zhen", "Bo", "Ping", "Feng", "Kai", "Jian"
        };
        private static readonly string[] NamesKoreanMale = new string[] {
            "Min-Jun", "Joon", "Hyun", "Tae", "Sang", "Jin", "Seung", "Dae",
            "Ho-Jin", "Young", "Ji-Hoon", "Dong-Hyun"
        };
        private static readonly string[] NamesLatinoMale = new string[] {
            "Javier", "Rafael", "Hector", "Miguel", "Luis", "Andres", "Gabriel", "Emilio",
            "Esteban", "Raul", "Oscar", "Cesar", "Arturo", "Ruben", "Sergio", "Diego",
            "Mateo", "Carlos", "Rico", "Tomas", "Hugo"
        };
        private static readonly string[] NamesIrishMale = new string[] {
            "Sean", "Liam", "Connor", "Kieran", "Declan", "Brendan", "Ronan", "Shane",
            "Owen", "Nolan", "Patrick", "Seamus"
        };
        private static readonly string[] NamesAfricanAmericanMale = new string[] {
            "Marcus", "Andre", "Darius", "Malik", "Darnell", "Lamar", "DeShawn", "Terrell",
            "Kendrick", "Trayvon", "Jermaine", "Tyrone"
        };
        private static readonly string[] NamesGeneralMale = new string[] {
            "Trevor", "Garrett", "Caleb", "Nathan", "Cole", "Damian", "Eddie", "Ray",
            "Danny", "Mickey", "Leo", "Milo", "Jack", "Ryan", "Kevin", "Scott", "Kyle", "Brad"
        };
        private static readonly string[] NamesGeneralFemale = new string[] {
            "Rachel", "Erin", "Fiona", "Siobhan", "Maeve", "Sarah", "Emily", "Jessica",
            "Lauren", "Ashley", "Hannah", "Claire", "Elena", "Sofia", "Clara", "Valeria"
        };

        private string[] GetNamePoolForSkin(string modelName, Gender gender) {
            string m = (modelName ?? "").ToUpperInvariant();
            if (gender == Gender.Female) {
                if (m.Contains("PEASTEURO")) return NamesRussianFemale;
                return NamesGeneralFemale;
            }
            if (m.Contains("GRUS") || m.Contains("EE_HEAVY")) return NamesRussianMale;
            if (m.Contains("GALB")) return NamesBalkanMale;
            if (m.Contains("GMAF") || m.Contains("FATMOB") || m.Contains("MPMOBBOSS")) return NamesItalianMale;
            if (m.Contains("GJAM")) return NamesJamaicanMale;
            if (m.Contains("GTRI")) return NamesChineseMale;
            if (m.Contains("GKOR")) return NamesKoreanMale;
            if (m.Contains("GLAT")) return NamesLatinoMale;
            if (m.Contains("GIRI")) return NamesIrishMale;
            if (m.Contains("GAFR") || m.Contains("TRAMPBLACK") || m.Contains("LOONYBLACK")) return NamesAfricanAmericanMale;
            return NamesGeneralMale;
        }

        private string GenerateUniqueName(string modelName, Gender gender) {
            string[] pool = GetNamePoolForSkin(modelName, gender);
            List<string> available = new List<string>();
            for (int i = 0; i < pool.Length; i++) {
                if (!IsNameUsed(pool[i])) {
                    available.Add(pool[i]);
                }
            }
            if (available.Count > 0) {
                return available[rng.Next(available.Count)];
            }
            // Fallback al pool general del mismo genero si se agotaron todos los nombres de ese origen.
            string[] fallback = (gender == Gender.Female) ? FemaleNames : MaleNames;
            for (int i = 0; i < fallback.Length; i++) {
                if (!IsNameUsed(fallback[i])) available.Add(fallback[i]);
            }
            if (available.Count > 0) {
                return available[rng.Next(available.Count)];
            }
            return pool[rng.Next(pool.Length)] + " #" + nextContactId;
        }

        private bool IsNameUsed(string name) {
            for (int i = 0; i < roster.Count; i++) {
                if (string.Equals(roster[i].Name, name, StringComparison.OrdinalIgnoreCase)) return true;
            }
            for (int i = 0; i < fallenRoster.Count; i++) {
                if (string.Equals(fallenRoster[i].Name, name, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }


    }
}
