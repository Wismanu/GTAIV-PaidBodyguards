using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GTA;

namespace PaidBodyguardsMod {

    public partial class PaidBodyguards {

        private void OpenMenu() {
            menuView = "main";
            menuSelectedIndex = 0;
            confirmPendingIndex = -1;
            RefreshMenuEntryInfo();
            menuOpen = true;
            SetMenuControlLock(true);
        }

        internal void CloseMenu() {
            StopVehicleShowroomPreview(true);
            StopGuardShowroomPreview(true);
            menuOpen = false;
            menuView = "main";
            confirmPendingIndex = -1;
            fixerHireCart.Clear();
            deliveryQueuedContactIds.Clear();
            SetMenuControlLock(false);
        }

        private void SetMenuControlLock(bool locked) {
            try {
                if (locked) {
                    if (!menuControlLocked) {
                        Player.CanControlCharacter = false;
                        menuControlLocked = true;
                    }
                } else {
                    if (menuControlLocked) {
                        Player.CanControlCharacter = true;
                        menuControlLocked = false;
                    }
                }
            } catch {
                menuControlLocked = locked;
            }
        }

        private void MoveMenuSelection(int delta) {
            if (menuEntries.Count <= 0) return;
            int count = menuEntries.Count;
            menuSelectedIndex = (menuSelectedIndex + delta) % count;
            if (menuSelectedIndex < 0) menuSelectedIndex += count;
            confirmPendingIndex = -1;
            if (menuOpen && menuView == "fixer_vehicles") {
                RequestShowroomPreviewForCurrentMenuSelection(false);
            } else if (menuOpen && (menuView == "fixer_hire" || menuView == "fixer_skin_group" || menuView == "fixer_skin")) {
                RequestGuardShowroomPreviewForSelection(false);
            }
        }

        private void ExecuteSelectedMenuEntry() {
            if (menuEntries.Count <= 0) {
                RefreshMenuEntryInfo();
                if (menuEntries.Count <= 0) return;
            }
            if (menuSelectedIndex < 0 || menuSelectedIndex >= menuEntries.Count) menuSelectedIndex = 0;

            MenuEntry entry = menuEntries[menuSelectedIndex];
            if (entry == null || !entry.IsAction || entry.Execute == null) {
                return;
            }

            // Acciones delicadas: primer Enter pide confirmacion, segundo la ejecuta.
            if (entry.RequiresConfirm && confirmPendingIndex != menuSelectedIndex) {
                confirmPendingIndex = menuSelectedIndex;
                ShowMessage((entry.Label ?? L("Accion", "Action")) + L(": pulsa Enter de nuevo para confirmar.", ": press Enter again to confirm."), 2500);
                return;
            }
            confirmPendingIndex = -1;

            int genBefore = menuBuildGeneration;
            try {
                entry.Execute();
            } catch (Exception ex) {
                ShowMessage(L("Menu: error al ejecutar: ", "Menu error: ") + ex.Message, 3000);
            }

            // Solo reconstruir el menu si sigue abierto y la accion no lo reconstruyo ya (evita 2-3 reconstrucciones redundantes).
            if (menuOpen && menuBuildGeneration == genBefore) {
                RefreshMenuEntryInfo();
            }
            if (menuSelectedIndex >= menuEntries.Count) menuSelectedIndex = Math.Max(0, menuEntries.Count - 1);
        }

        // Layout del menu (unidades de pantalla).
        private const float MenuPanelX = 0.10f;
        private const float MenuPanelY = 0.09f;
        private const float MenuPanelW = 0.80f;
        private const float MenuPanelH = 0.80f;
        private const float MenuPadX = 0.02f;
        private const float MenuTitleY = 0.018f;
        private const float MenuTitleH = 0.042f;
        private const float MenuStatusY = 0.062f;
        private const float MenuStatusH = 0.030f;
        private const float MenuHelpY = 0.092f;
        private const float MenuHelpH = 0.028f;
        private const float MenuListY = 0.132f;
        private const float MenuListW = 0.34f;
        private const float MenuRowH = 0.030f;
        private const int MenuMaxVisibleRows = 18;
        private const float MenuInfoGapX = 0.02f;
        private const float MenuInfoBottom = 0.185f;
        private const float MenuScrollH = 0.03f;

        private GTA.Font menuTitleFont = null;
        private GTA.Font menuBodyFont = null;
        private GTA.Font menuHintFont = null;
        private GTA.Font menuInfoFont = null;
        private GTA.Font menuCardTitleFont = null;
        private GTA.Font menuCardSmallFont = null;


        internal void RefreshMenuEntryInfo() {
            // Recalcula textos dinamicos (Equipo/Agenda/Estado, etc.).
            BuildMenuEntries();
        }

        private void BuildMenuEntries() {
            menuEntries.Clear();
            if (menuView == "agenda") {
                BuildAgendaMenuEntries();
            } else if (menuView == "agenda_slots") {
                BuildAgendaSlotsMenuEntries();
            } else if (menuView == "acciones") {
                BuildAccionesMenuEntries();
            } else if (menuView == "vehiculos") {
                BuildVehiculosMenuEntries();
            } else if (menuView == "personal_vehicle") {
                BuildPersonalVehicleSubmenuEntries();
            } else if (menuView == "personal_vehicle_delivery") {
                BuildPersonalVehicleDeliveryMenuEntries();
            } else if (menuView == "ajustes") {
                BuildAjustesMenuEntries();
            } else if (menuView == "ajustes_hud") {
                BuildAjustesHudMenuEntries();
            } else if (menuView == "ajustes_ia") {
                BuildAjustesIaMenuEntries();
            } else if (menuView == "ajustes_mapa") {
                BuildAjustesMapaMenuEntries();
            } else if (menuView == "updates") {
                BuildUpdatesMenuEntries();
            } else if (menuView == "contract_spots_root") {
                BuildContractSpotsRootMenuEntries();
            } else if (menuView == "contract_spots_list") {
                BuildContractSpotsListMenuEntries();
            } else if (menuView == "contract_spots_item") {
                BuildContractSpotsItemMenuEntries();
            } else if (menuView == "contract_spots_theft") {
                BuildContractSpotsTheftMenuEntries();
            } else if (menuView == "info") {
                BuildInfoMenuEntries();
            } else if (menuView == "caidos") {
                BuildCaidosMenuEntries();
            } else if (menuView == "fixer_main") {
                BuildFixerMainMenuEntries();
            } else if (menuView == "fixer_hire") {
                BuildFixerHireMenuEntries();
            } else if (menuView == "fixer_skin_group") {
                BuildFixerSkinGroupMenuEntries();
            } else if (menuView == "fixer_skin") {
                BuildFixerSkinMenuEntries();
            } else if (menuView == "fixer_supplies") {
                BuildFixerSuppliesMenuEntries();
            } else if (menuView == "fixer_contracts") {
                BuildFixerContractsMenuEntries();
            } else if (menuView == "fixer_vehicles") {
                BuildFixerVehiclesMenuEntries();
            } else if (menuView == "fixer_guard_weapons") {
                BuildFixerGuardWeaponsMenuEntries();
            } else if (menuView == "equipo") {
                BuildEquipoMenuEntries();
            } else if (menuView == "guard_actions") {
                BuildGuardActionsMenuEntries();
            } else if (menuView == "arsenal") {
                BuildArsenalMenuEntries();
            } else if (menuView == "controles") {
                BuildControlesMenuEntries();
            } else if (menuView == "estado") {
                BuildEstadoMenuEntries();
            } else {
                BuildMainMenuEntries();
            }

            if (menuSelectedIndex >= menuEntries.Count) menuSelectedIndex = Math.Max(0, menuEntries.Count - 1);
            if (menuSelectedIndex < 0) menuSelectedIndex = 0;

            // Publicar snapshot atomico para OnPerFrameDrawing (hilo D3D) y cachear barra de estado sin nativas por frame.
            menuBuildGeneration++;
            menuEntriesSnapshot = menuEntries.ToArray();
            cachedMenuStatusLine = BuildMenuStatusLine();
            menuStatusRefreshMs = 0.0;
        }

        private void NavigateMenuTo(string view) {
            bool wasVeh = (menuView == "fixer_vehicles");
            bool wasGuard = (menuView == "fixer_hire" || menuView == "fixer_skin_group" || menuView == "fixer_skin");
            bool isVeh = (view == "fixer_vehicles");
            bool isGuard = (view == "fixer_hire" || view == "fixer_skin_group" || view == "fixer_skin");

            if (wasVeh && !isVeh) {
                StopVehicleShowroomPreview(!isGuard);
            }
            if (wasGuard && !isGuard) {
                StopGuardShowroomPreview(!isVeh);
            }
            menuView = view;
            menuSelectedIndex = 0;
            if (view == "fixer_skin_group") {
                List<SkinGroup> grps = GetSkinGroupsForTier(fixerSelectedTier);
                if (grps != null && fixerSelectedSkinGroupIndex >= 0 && fixerSelectedSkinGroupIndex < grps.Count) {
                    menuSelectedIndex = 1 + fixerSelectedSkinGroupIndex;
                }
            } else if (view == "fixer_skin") {
                int selSk = GetSelectedSkinIndexInGroup(fixerSelectedTier, fixerSelectedSkinGroupIndex);
                if (selSk >= 0) {
                    menuSelectedIndex = 1 + selSk;
                }
            }
            confirmPendingIndex = -1;
            BuildMenuEntries();
            if (menuOpen && isVeh) {
                RequestShowroomPreviewForCurrentMenuSelection(true);
            } else if (menuOpen && isGuard) {
                RequestGuardShowroomPreviewForSelection(true);
            }
        }

        private void AddMenuEntry(string label, string info, bool isAction, Action execute) {
            AddMenuEntry(label, info, isAction, execute, System.Drawing.Color.White, false);
        }

        private void AddMenuEntry(string label, string info, bool isAction, Action execute, System.Drawing.Color color) {
            AddMenuEntry(label, info, isAction, execute, color, false);
        }

        private void AddMenuEntry(string label, string info, bool isAction, Action execute, System.Drawing.Color color, bool requiresConfirm) {
            MenuEntry e = new MenuEntry();
            e.Label = label;
            e.Info = info;
            e.IsAction = isAction;
            e.Execute = execute;
            e.LabelColor = color;
            e.RequiresConfirm = requiresConfirm;
            menuEntries.Add(e);
        }

        private void BuildMainMenuEntries() {
            int reserveCount = GetReserveContacts().Count;
            int incapCount = 0;
            List<GuardContact> res = GetReserveContacts();
            for (int i = 0; i < res.Count; i++) { if (IsIncapacitated(res[i])) incapCount++; }
            string equipoLabel = L("Equipo (", "Squad (") + activeGuards.Count + "/" + maxGuards + ")";
            string agendaLabel = L("Agenda (", "Roster (") + reserveCount + ")";

            AddMenuEntry(equipoLabel, L("Guardias activos, stats, arsenal y ordenes individuales.", "Active guards, stats, loadout, and individual orders."), true, () => NavigateMenuTo("equipo"), activeGuards.Count > 0 ? System.Drawing.Color.FromArgb(255, 140, 255, 165) : System.Drawing.Color.FromArgb(255, 245, 250, 255));
            AddMenuEntry(agendaLabel, L("Contactos en reserva (Enter marcar/llamar, Supr borrar).\nIncapacitados: ", "Reserve contacts (Enter toggle/call, Del delete).\nIncapacitated: ") + incapCount, true, () => NavigateMenuTo("agenda"), System.Drawing.Color.FromArgb(255, 155, 232, 255));
            AddMenuEntry(L("Ordenes y Combate", "Orders & Combat"), L("Tactica global, estilo de combate, formacion, curacion, estabilizar, reagrupar y despedir.", "Global tactic, combat style, formation, healing, stabilize, regroup, and dismiss."), true, () => NavigateMenuTo("acciones"), System.Drawing.Color.FromArgb(255, 255, 222, 130));
            AddMenuEntry(L("Vehiculos", "Vehicles"), L("Tu coche y tu moto personal (entrega, recuperacion, reparacion con Mecanico), asientos, conductor y conduccion al waypoint.", "Your personal car & bike (delivery, recovery, Mechanic repair), seats, driver swap, and waypoint chauffeur."), true, () => NavigateMenuTo("vehiculos"), System.Drawing.Color.FromArgb(255, 145, 235, 255));
            AddMenuEntry(L("Ajustes del mod", "Mod Settings"), L("HUD, disciplina de fuego/vehiculos, comentarios, auto-reagrupe, economia progresiva, zonas de showroom 3D/encargos y actualizaciones.", "HUD, fire/vehicle discipline, banter, auto-regroup, progressive economy, 3D showroom/contract spots, and updates."), true, () => NavigateMenuTo("ajustes"), System.Drawing.Color.FromArgb(255, 222, 232, 252));
            AddMenuEntry(L("Info y Controles", "Info & Controls"), L("Resumen del equipo, registro de caidos en combate (" + fallenRoster.Count + ") y teclas rapidas.\nPara contratar o comprar vehiculos/suministros, visita un Reclutador (icono de persona en el mapa).", "Squad summary, fallen memorial (" + fallenRoster.Count + "), and hotkeys.\nVisit a Recruiter (person icon on map) to hire crew, buy vehicles/gear, or take jobs."), true, () => NavigateMenuTo("info"), System.Drawing.Color.FromArgb(255, 195, 222, 242));
            if (IsUpdateAvailableOrArmed()) {
                string updLabel = L("Actualizacion", "Update") + GetUpdateShortBadge();
                AddMenuEntry(updLabel, L("Hay una nueva version de PaidBodyguards disponible en GitHub.\nPulsa Enter para ver novedades, descargar y aplicar al cerrar GTA IV o abrir el navegador.", "A new PaidBodyguards version is available on GitHub.\nPress Enter to view changelog, download & apply on exit, or open browser."), true, () => { updatesMenuReturnView = "main"; NavigateMenuTo("updates"); }, System.Drawing.Color.FromArgb(255, 255, 225, 105));
            }
            AddMenuEntry(L("Cerrar", "Close"), L("Cerrar el menu (F10 / Esc).", "Close menu (F10 / Esc)."), true, CloseMenu, System.Drawing.Color.FromArgb(255, 225, 175, 170));
        }

        private void BuildAgendaMenuEntries() {
            List<GuardContact> res = GetReserveContacts();
            // Limpiar IDs en cola que ya no existan o esten incapacitados
            for (int k = agendaQueuedContactIds.Count - 1; k >= 0; k--) {
                int qid = agendaQueuedContactIds[k];
                bool valid = false;
                for (int r = 0; r < res.Count; r++) {
                    if (res[r].Id == qid && !IsIncapacitated(res[r])) { valid = true; break; }
                }
                if (!valid) agendaQueuedContactIds.RemoveAt(k);
            }

            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu principal (Esc/Backspace).", "Return to main menu (Esc/Backspace)."), true, () => NavigateMenuTo("main"), System.Drawing.Color.FromArgb(255, 200, 212, 226));
            AddMenuEntry(L("Ranura de guardado: ", "Save slot: ") + activeRosterSlot, L("Cada ranura de GTA IV (SGTA4xx) guarda su propia agenda independiente.\nPulsa Enter para cambiar manualmente a la agenda de otra ranura guardada.", "Each GTA IV save slot (SGTA4xx) stores its own independent roster.\nPress Enter to manually switch to another saved slot's roster."), true, () => NavigateMenuTo("agenda_slots"), System.Drawing.Color.FromArgb(255, 160, 235, 255));

            if (res.Count == 0) {
                agendaContactsStartIndex = menuEntries.Count;
                AddMenuEntry(L("(Agenda vacia)", "(Roster empty)"), L("No hay contactos en reserva. Los guardias despedidos/sobrevivientes aparecen aqui.", "No reserve contacts. Dismissed/surviving guards appear here."), false, null);
                return;
            }

            int freeSlots = GetRemainingGuardSlots();
            int availCount = 0;
            for (int i = 0; i < res.Count; i++) {
                if (!IsIncapacitated(res[i])) availCount++;
            }

            if (agendaQueuedContactIds.Count > 0) {
                int qCost = costRecall * agendaQueuedContactIds.Count;
                string qNames = BuildQueuedAgendaNames(res);
                AddMenuEntry(
                    L("Pedir taxi ahora (", "Call shared taxi now (") + agendaQueuedContactIds.Count + (agendaQueuedContactIds.Count == 1 ? L(" guardia", " guard") : L(" guardias", " guards")) + (qCost > 0 ? (" - $" + qCost) : "") + ")",
                    L("Envia 1 solo taxi con los guardias seleccionados:\n", "Dispatches 1 shared taxi with the selected guards:\n") + qNames + L("\n\nEnter: confirmar llamada.", "\n\nEnter: confirm call."),
                    true,
                    CallQueuedAgendaContacts,
                    System.Drawing.Color.FromArgb(255, 120, 255, 145));
                AddMenuEntry(L("Limpiar seleccion", "Clear selection"), L("Desmarca todos los contactos seleccionados para el taxi.", "Unselect all contacts queued for the taxi."), true, () => {
                    agendaQueuedContactIds.Clear();
                    BuildMenuEntries();
                }, System.Drawing.Color.FromArgb(255, 255, 190, 130));
            }

            int batchCount = Math.Min(Math.Min(availCount, freeSlots), 3);
            if (batchCount >= 2) {
                int bCost = costRecall * batchCount;
                AddMenuEntry(
                    L("Llamar equipo disponible (", "Call available squad (") + batchCount + L(" en 1 taxi", " in 1 taxi") + (bCost > 0 ? (" - $" + bCost) : "") + ")",
                    L("Llama a los primeros " + batchCount + " guardias disponibles de tu agenda juntos en un mismo taxi.", "Calls the first " + batchCount + " available guards from your roster together in one taxi."),
                    true,
                    () => CallBatchAvailableFromAgenda(batchCount),
                    System.Drawing.Color.FromArgb(255, 130, 235, 255));
            }

            agendaContactsStartIndex = menuEntries.Count;

            for (int i = 0; i < res.Count; i++) {
                GuardContact c = res[i];
                int idx = i;
                int capturedId = c.Id;
                bool queued = agendaQueuedContactIds.Contains(c.Id);
                string armas = BuildContactWeaponsText(c);
                string kitText = CanDoMedical(c) ? (" | Kits " + c.Medkits + "/" + c.MaxMedkits) : "";
                bool incap = IsIncapacitated(c);
                string remaining = incap ? FormatRemaining(GetIncapacitatedRemaining(c)) : "";
                string lvTag = enableLevels ? (" Lv." + ClampInt(c.Level, 1, maxLevel)) : "";
                string loyInfo = enableLoyalty ? (L("\nLealtad: ", "\nLoyalty: ") + ClampInt(c.Loyalty, 0, 100) + "% (" + GetLoyaltyLabel(c.Loyalty) + ")") : "";
                string lvInfo = enableLevels ? (L("\nNivel: ", "\nLevel: ") + BuildLevelXpText(c) + L(" | Prec: ", " | Acc: ") + GetEffectiveAccuracy(c) + "%") : (L("\nPrec: ", "\nAcc: ") + GetEffectiveAccuracy(c) + "%");
                string queueTag = queued ? L(" [EN TAXI]", " [IN TAXI]") : "";
                string label = (idx + 1) + ". " + c.Name + lvTag + " (" + c.RoleName + ")" + (incap ? " [INCAP " + remaining + "]" : (queued ? queueTag : " [$" + costRecall + "]"));
                string info = (incap
                    ? L("Estado: INCAPACITADO\nDisponible en: " + remaining + "\nNo se puede llamar hasta recuperarse.\nSupr: eliminar contacto.\nEsc/Backspace: volver.\n\n", "Status: INCAPACITATED\nAvailable in: " + remaining + "\nCannot be called until recovered.\nDel: remove contact.\nEsc/Backspace: back.\n\n")
                    : L("Enter: marcar/desmarcar para el taxi compartido (hasta " + Math.Min(3, Math.Max(1, freeSlots)) + " en 1 taxi).\nSupr: eliminar contacto.\nEsc/Backspace: volver.\n\n", "Enter: toggle for shared taxi (up to " + Math.Min(3, Math.Max(1, freeSlots)) + " in 1 taxi).\nDel: remove contact.\nEsc/Backspace: back.\n\n"))
                    + c.Name + " (" + c.RoleName + ")" + lvInfo + loyInfo
                    + "\nHP " + c.Health + "/" + c.MaxHealth
                    + L(" | Chal ", " | Armor ") + c.Armor + "/" + c.MaxArmor
                    + kitText
                    + L("\nArma: ", "\nWeapons: ") + armas
                    + L("\nMunicion: ", "\nAmmo: ") + (enableLimitedAmmo ? (c.Ammo + "/" + GetMaxAmmoForWeapon(c.PrimaryWeapon)) : "inf")
                    + L("\nSueldo: $", "\nSalary: $") + GetEffectiveSalary(c)
                    + L("\nHistorial: Bajas " + c.Kills + " | Derribados " + c.Knockdowns + " | Curas " + c.HealsDone + " | Caidas " + c.TimesDowned, "\nRecord: Kills " + c.Kills + " | KOs " + c.Knockdowns + " | Heals " + c.HealsDone + " | Downed " + c.TimesDowned);
                System.Drawing.Color col = incap ? System.Drawing.Color.FromArgb(255, 255, 110, 110) : (queued ? System.Drawing.Color.FromArgb(255, 120, 255, 145) : System.Drawing.Color.White);
                AddMenuEntry(label, info, true, () => { ToggleAgendaTaxiSelection(capturedId, idx); }, col);
            }
        }

        private string BuildQueuedAgendaNames(List<GuardContact> res) {
            List<GuardContact> picked = new List<GuardContact>();
            for (int i = 0; i < agendaQueuedContactIds.Count; i++) {
                int qid = agendaQueuedContactIds[i];
                for (int r = 0; r < res.Count; r++) {
                    if (res[r].Id == qid) { picked.Add(res[r]); break; }
                }
            }
            return JoinContactNames(picked);
        }

        private void ToggleAgendaTaxiSelection(int contactId, int reserveIdx) {
            List<GuardContact> res = GetReserveContacts();
            GuardContact target = null;
            for (int i = 0; i < res.Count; i++) {
                if (res[i].Id == contactId) { target = res[i]; break; }
            }
            if (target == null) {
                ShowMessage(L("Ese contacto ya no esta disponible.", "That contact is no longer available."), 2200);
                BuildMenuEntries();
                return;
            }
            if (IsIncapacitated(target)) {
                ShowIncapacitatedMessage(target);
                return;
            }
            if (agendaQueuedContactIds.Contains(contactId)) {
                agendaQueuedContactIds.Remove(contactId);
                BuildMenuEntries();
                return;
            }
            int freeSlots = GetRemainingGuardSlots();
            if (freeSlots <= 0) {
                HasFreeSlot();
                return;
            }
            if (freeSlots == 1 && agendaQueuedContactIds.Count == 0) {
                CallReserveContactByIndex(reserveIdx);
                return;
            }
            int cap = Math.Min(freeSlots, 3);
            if (agendaQueuedContactIds.Count >= cap) {
                ShowMessage(L("Maximo " + cap + " guardias en este taxi. Pulsa 'Pedir taxi ahora' arriba.", "Max " + cap + " guards in this taxi. Select 'Call shared taxi now' above."), 2600);
                return;
            }
            agendaQueuedContactIds.Add(contactId);
            BuildMenuEntries();
        }

        private void CallQueuedAgendaContacts() {
            if (agendaQueuedContactIds.Count == 0) return;
            List<GuardContact> res = GetReserveContacts();
            List<GuardContact> batch = new List<GuardContact>();
            for (int i = 0; i < agendaQueuedContactIds.Count; i++) {
                int qid = agendaQueuedContactIds[i];
                for (int r = 0; r < res.Count; r++) {
                    if (res[r].Id == qid && !IsIncapacitated(res[r])) {
                        batch.Add(res[r]);
                        break;
                    }
                }
            }
            agendaQueuedContactIds.Clear();
            if (batch.Count == 0) {
                BuildMenuEntries();
                return;
            }
            CloseMenu();
            StartCallContactBatch(batch);
        }

        private void CallBatchAvailableFromAgenda(int maxToCall) {
            List<GuardContact> res = GetReserveContacts();
            List<GuardContact> batch = new List<GuardContact>();
            int limit = Math.Min(Math.Min(maxToCall, GetRemainingGuardSlots()), 3);
            for (int i = 0; i < res.Count && batch.Count < limit; i++) {
                if (!IsIncapacitated(res[i])) batch.Add(res[i]);
            }
            agendaQueuedContactIds.Clear();
            if (batch.Count == 0) return;
            CloseMenu();
            StartCallContactBatch(batch);
        }

        private System.Drawing.Color GetToggleRowColor(bool enabled) {
            return enabled ? System.Drawing.Color.FromArgb(255, 155, 255, 178) : System.Drawing.Color.FromArgb(255, 215, 172, 172);
        }

        private System.Drawing.Color GetTacticRowColor(TacticMode mode) {
            if (mode == TacticMode.Hold) return System.Drawing.Color.FromArgb(255, 255, 210, 120);
            if (mode == TacticMode.Aggressive) return System.Drawing.Color.FromArgb(255, 255, 130, 125);
            if (mode == TacticMode.Passive) return System.Drawing.Color.FromArgb(255, 195, 205, 220);
            return System.Drawing.Color.FromArgb(255, 145, 232, 255);
        }

        private void BuildAccionesMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu principal.", "Return to main menu."), true, () => NavigateMenuTo("main"), System.Drawing.Color.FromArgb(255, 200, 212, 226));
            AddMenuEntry(L("Tactica global: ", "Global tactic: ") + GetTacticLabel(currentTactic), L("Seguir: escolta reactiva (no disparan a desarmados).\nDefender: perimetro fijo con cobertura.\nAgresivo: ofensiva proactiva (atacan primero).\nPasivo: arma guardada, cero disparos (incluso con 2+ estrellas).\nTecla rapida: ", "Follow: reactive escort (never shoot unarmed).\nHold: fixed perimeter with cover.\nAggressive: proactive offense (engage first).\nPassive: holstered, zero fire (even at 2+ stars).\nHotkey: ") + keyTactic + ".", true, () => { CycleTactic(); BuildMenuEntries(); }, GetTacticRowColor(currentTactic));
            AddMenuEntry(L("Estilo de combate: ", "Combat style: ") + GetCombatStyleLabel(combatStyle), L("Cicla el estilo de pelea del equipo: Ambos / A distancia / Melee.\nTecla rapida: ", "Cycle squad combat style: Both / Ranged / Melee.\nHotkey: ") + keyCombatStyle + ".", true, () => { CycleCombatStyle(); BuildMenuEntries(); }, System.Drawing.Color.FromArgb(255, 255, 224, 135));
            AddMenuEntry(L("Formacion equipo: ", "Squad spacing: ") + GetFormationLabel(), L("Ajusta la distancia y separacion de escolta del equipo (Auto / Cerrada 1.5m / Normal / Abierta 5.0m). Aplica a la tactica Seguir.", "Adjust squad escort spacing and separation (Auto / Tight 1.5m / Normal / Wide 5.0m). Applies to Follow tactic."), true, CycleGroupFormation, System.Drawing.Color.FromArgb(255, 225, 238, 252));
            AddMenuEntry(L("Reagrupar equipo (desatascar)", "Regroup squad (unstuck)"), L("Trae a todos los guardias activos cerca de ti (o los sube a tu coche si hay espacio). Util si se quedan trabados.", "Brings all active guards next to you (or into your vehicle). Useful if stuck."), true, () => { CloseMenu(); RegroupGuards(-1); }, System.Drawing.Color.FromArgb(255, 160, 235, 255));
            AddMenuEntry(L("Pedir curacion (medico/elite)", "Request healing (medic/elite)"), L("Solicita curacion medica a distancia.\nTecla rapida: ", "Request field healing from a Medic/Elite.\nHotkey: ") + keyMedicHeal + ".", true, () => TryStartMedicHeal(false), System.Drawing.Color.FromArgb(255, 145, 255, 175));
            AddMenuEntry(L("Curar equipo", "Heal squad"), L("Un medico o elite cura a alguien (tu o guardia mas herido).\nTecla rapida: ", "A medic/elite heals wounded squad members.\nHotkey: ") + keyHeal + ".", true, TryHealSquad, System.Drawing.Color.FromArgb(255, 145, 255, 175));
            AddMenuEntry(L("Estabilizar guardia caido", "Stabilize downed guard"), L("Estabiliza al guardia caido cercano para que no muera (incapacitado 15 min).\nTecla rapida: ", "Stabilize a nearby downed guard so they survive (incapacitated 15 min).\nHotkey: ") + keyRevive + ".", true, TryPlayerRevive, System.Drawing.Color.FromArgb(255, 255, 215, 125));
            AddMenuEntry(L("Despedir seleccionado", "Dismiss selected"), L("Despide al guardaespaldas seleccionado/cercano (vuelve a la agenda).\nTecla rapida: ", "Dismiss selected/closest guard back to roster.\nHotkey: ") + keyDismiss + ".", true, DismissClosestGuard, System.Drawing.Color.FromArgb(255, 255, 165, 125), true);
            AddMenuEntry(L("Despedir todos", "Dismiss all"), L("Despide a todos los guardaespaldas activos (vuelven a la agenda).", "Dismiss all active guards back to your roster."), true, DismissAllGuards, System.Drawing.Color.FromArgb(255, 255, 165, 125), true);
            if (activeContract != null) {
                AddMenuEntry(L("Cancelar encargo actual", "Cancel active contract"), L("Abandona el encargo en curso (", "Abandon current contract (") + activeContract.LocationLabel + ").", true, () => { CancelActiveContract(L("Encargo cancelado.", "Contract cancelled.")); BuildMenuEntries(); }, System.Drawing.Color.FromArgb(255, 255, 130, 130), true);
            }
        }

        private void BuildVehiculosMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu principal.", "Return to main menu."), true, () => NavigateMenuTo("main"), System.Drawing.Color.FromArgb(255, 200, 212, 226));
            PersonalVehicleData carSlot = GetPersonalSlot(PersonalSlotCar);
            PersonalVehicleData bikeSlot = GetPersonalSlot(PersonalSlotBike);
            string pvTag;
            if (carSlot.HasVehicle && bikeSlot.HasVehicle) {
                pvTag = " (" + L("Coche + Moto", "Car + Bike") + ")";
            } else if (carSlot.HasVehicle) {
                pvTag = " (" + carSlot.DisplayName + (carSlot.IsDestroyed ? L(" - DESTRUIDO", " - DESTROYED") : "") + ")";
            } else if (bikeSlot.HasVehicle) {
                pvTag = " (" + bikeSlot.DisplayName + (bikeSlot.IsDestroyed ? L(" - DESTRUIDA", " - DESTROYED") : "") + ")";
            } else {
                pvTag = L(" (ninguno)", " (none)");
            }
            AddMenuEntry(L("Mis vehiculos personales", "My personal vehicles") + pvTag, L("Ver estado de tu coche y tu moto personales (hasta 1 coche + 1 moto), pedir entrega por separado, recuperarlos si se destruyen o llamar al Mecanico externo.", "Check your personal car and bike slots (1 car + 1 bike), call deliveries separately, recover if destroyed, or call external Mechanic."), true, () => NavigateMenuTo("personal_vehicle"), System.Drawing.Color.FromArgb(255, 150, 240, 255));
            AddMenuEntry(L("Reparar vehiculo actual (Mecanico)", "Repair current vehicle (Mechanic)"), L("Pide a tu companero Mecanico activo que abra el capo y repare el coche detenido.\nTecla rapida: ", "Ask your active Mechanic guard to pop the hood and repair the stopped vehicle.\nHotkey: ") + keyMechanicRepair + ".", true, () => { CloseMenu(); TryMechanicRepairHotkey(); }, System.Drawing.Color.FromArgb(255, 165, 255, 185));
            AddMenuEntry(L("Cambiar asiento", "Switch seat"), L("Mueve al guardia seleccionado (o uno del coche) al siguiente asiento libre.\nTecla rapida: ", "Move selected guard to the next free passenger seat.\nHotkey: ") + keyChangeSeat + ".", true, () => { CloseMenu(); TryChangeSeat(); });
            AddMenuEntry(L("Poner guardia como conductor", "Set guard as driver"), L("Intercambia asientos y pone al guardia seleccionado al volante.\nTecla rapida: ", "Swap seats and put selected guard at the wheel.\nHotkey: ") + keyMakeDriver + ".", true, () => { CloseMenu(); TryMakeDriverHotkey(); });
            AddMenuEntry(L("Tomar el volante", "Take the wheel"), L("Vuelves al asiento de conductor y el guardia pasa a pasajero.\nTecla rapida: ", "Return to driver seat and move guard to passenger.\nHotkey: ") + keyTakeWheel + ".", true, () => { CloseMenu(); TryTakeWheelHotkey(); });
            AddMenuEntry(L("Conducir al waypoint", "Drive to waypoint"), L("El guardia conductor conduce al punto marcado en el mapa.\nTecla rapida: ", "Guard driver drives to your map waypoint.\nHotkey: ") + keyDriveWaypoint + ".", true, () => { CloseMenu(); TryDriveSelectedToWaypoint(); }, System.Drawing.Color.FromArgb(255, 155, 232, 255));
            AddMenuEntry(L("Velocidad conduccion: ", "Driving speed: ") + (fastDrivingMode ? L("Rapida", "Fast") : "Normal"), L("Alterna entre conduccion normal (respeta trafico) y rapida (estilo taxi apurado).\nTecla rapida: ", "Toggle normal (obeys traffic) vs fast (rush taxi style) driving.\nHotkey: ") + keyDriveSpeed + ".", true, () => { ToggleDrivingSpeed(); BuildMenuEntries(); }, fastDrivingMode ? System.Drawing.Color.FromArgb(255, 255, 215, 120) : System.Drawing.Color.FromArgb(255, 165, 232, 255));
            AddMenuEntry(L("Cancelar conduccion", "Cancel driving"), L("Detiene la conduccion al waypoint del guardia seleccionado.", "Stop waypoint driving for the selected guard."), true, () => { CancelSelectedGuardDriving(true); BuildMenuEntries(); }, System.Drawing.Color.FromArgb(255, 255, 175, 140));
        }

        private void BuildAjustesMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu principal.", "Return to main menu."), true, () => NavigateMenuTo("main"), System.Drawing.Color.FromArgb(255, 200, 212, 226));
            AddMenuEntry(
                L("HUD y Dialogos", "HUD & Dialogues"),
                L("Estado HUD: ", "HUD status: ") + (showGuardHud ? "ON" : "OFF")
                    + L("\nPosicion HUD: ", "\nHUD layout: ") + (hudGuardBottomRight ? L("Abajo derecha", "Bottom-right") : L("Sobre companero", "Overhead"))
                    + L("\nDialogos: ", "\nBanter: ") + (banterEnabled ? "ON" : "OFF")
                    + L("\n\nConfigura visibilidad, ubicacion de fichas y frases flotantes del equipo.", "\n\nConfigure visibility, card layout, and squad banter."),
                true,
                () => NavigateMenuTo("ajustes_hud"),
                System.Drawing.Color.FromArgb(255, 155, 232, 255));
            AddMenuEntry(
                L("Combate y Escolta IA", "Combat & Escort AI"),
                L("Disciplina fuego: ", "Fire discipline: ") + (fireDisciplineEnabled ? "ON" : "OFF")
                    + L("\nDisciplina coche: ", "\nVehicle discipline: ") + (vehicleDisciplineEnabled ? "ON" : "OFF")
                    + L("\nAuto-reagrupar: ", "\nAuto-regroup: ") + (enableAutoRegroup ? "ON" : "OFF")
                    + L("\nEscolta en coche: ", "\nStolen escort car: ") + (enableEscortVehicles ? "ON" : "OFF")
                    + L("\n\nReglas de fuego, proteccion en vehiculos, reagrupe y convoy de escolta.", "\n\nFire rules, vehicle discipline, straggler regroup, and stolen escort convoy."),
                true,
                () => NavigateMenuTo("ajustes_ia"),
                System.Drawing.Color.FromArgb(255, 255, 222, 130));
            AddMenuEntry(
                L("Economia misiones (progresiva): ", "Mission economy (progressive): ") + (enableMissionEconomy ? "ON" : "OFF"),
                L("Tramos progresivos: 0% hasta $" + economyFreeTierMax + " | -" + economyMidTierCutPct + "% hasta $" + economyMidTierMax + " | -" + economyHighTierCutPct + "% hasta $" + economyHighTierMax + " | -" + economyTopTierCutPct + "% mas de $" + economyHighTierMax + " (+" + economyLoyaltyBonus + " lealtad al equipo activo).", "Progressive brackets: 0% up to $" + economyFreeTierMax + " | -" + economyMidTierCutPct + "% up to $" + economyMidTierMax + " | -" + economyHighTierCutPct + "% up to $" + economyHighTierMax + " | -" + economyTopTierCutPct + "% above $" + economyHighTierMax + " (+" + economyLoyaltyBonus + " squad loyalty)."),
                true,
                ToggleMissionEconomy,
                GetToggleRowColor(enableMissionEconomy));
            AddMenuEntry(
                L("Editor del mapa (Reclutadores / Showroom / Zonas)", "Map Editor (Recruiters / Showroom / Spots)"),
                L("Mover Reclutadores, fijar el punto del Showroom 3D por isla y editar zonas de encargos/robos.\nTodas las acciones que sobrescriben coordenadas piden doble Enter para evitar cambios accidentales.", "Move Recruiters, set the 3D Showroom spot per island, and edit contract/theft zones.\nAll coordinate-overwriting actions require double-Enter confirmation to prevent accidental edits."),
                true,
                () => NavigateMenuTo("ajustes_mapa"),
                System.Drawing.Color.FromArgb(255, 145, 255, 175));
            AddMenuEntry(
                L("Actualizaciones (v" + ModVersion + ")", "Updates (v" + ModVersion + ")") + GetUpdateShortBadge(),
                L("Comprueba nuevas versiones en GitHub, lee novedades y actualiza automaticamente al cerrar GTA IV (conservando intacta tu agenda y vehiculos personales).", "Check GitHub for new versions, view changelog, and auto-update when GTA IV exits (keeping your roster and personal vehicles intact)."),
                true,
                () => { updatesMenuReturnView = "ajustes"; NavigateMenuTo("updates"); },
                IsUpdateAvailableOrArmed() ? System.Drawing.Color.FromArgb(255, 255, 225, 105) : System.Drawing.Color.FromArgb(255, 155, 230, 255));
            AddMenuEntry(
                L("Desbugear jugador (emergencia)", "Unbug player (emergency)"),
                L("Restaura control del jugador y limpia tareas si quedaste trabado.\nTecla rapida: ", "Restores player control and clears tasks if stuck.\nHotkey: ") + keyUnbug + ".",
                true,
                TryUnbugPlayer,
                System.Drawing.Color.FromArgb(255, 255, 210, 120));
        }

        private void BuildAjustesHudMenuEntries() {
            AddMenuEntry(L("< Volver a Ajustes", "< Back to Settings"), L("Volver a Ajustes del mod.", "Return to Mod Settings."), true, () => NavigateMenuTo("ajustes"), System.Drawing.Color.FromArgb(255, 200, 212, 226));
            AddMenuEntry(L("HUD de equipo: ", "Squad HUD: ") + (showGuardHud ? "ON" : "OFF"), L("Muestra u oculta la informacion y dialogos de los guardias.\nTecla rapida: ", "Show or hide guard info and dialogues.\nHotkey: ") + keyToggleHud + ".", true, () => { ToggleGuardHud(); BuildMenuEntries(); }, GetToggleRowColor(showGuardHud));
            AddMenuEntry(L("Posicion info HUD: ", "HUD info layout: ") + (hudGuardBottomRight ? L("Abajo derecha", "Bottom-right") : L("Sobre companero", "Overhead")), L("Elige donde mostrar la info completa (HP, chaleco, municion, XP, lealtad):\n- Sobre companero: toda la info flotando encima de cada guardia.\n- Abajo derecha: fichas apiladas en la esquina inferior derecha y solo el nombre sobre cada companero.", "Choose where full guard stats (HP, armor, ammo, XP, loyalty) appear:\n- Overhead: full info floating above each guard.\n- Bottom-right: stacked cards in the bottom-right corner with name-only above each guard."), true, () => { ToggleGuardHudLayout(); BuildMenuEntries(); }, System.Drawing.Color.FromArgb(255, 165, 235, 255));
            AddMenuEntry(L("Comentarios y dialogos: ", "Guard banter & dialogues: ") + (banterEnabled ? "ON" : "OFF"), L("Frases flotantes y voces al combatir, curarse, patrullar o cobrar.", "Floating lines and voices during combat, healing, patrol, and payday."), true, ToggleBanter, GetToggleRowColor(banterEnabled));
        }

        private void BuildAjustesIaMenuEntries() {
            AddMenuEntry(L("< Volver a Ajustes", "< Back to Settings"), L("Volver a Ajustes del mod.", "Return to Mod Settings."), true, () => NavigateMenuTo("ajustes"), System.Drawing.Color.FromArgb(255, 200, 212, 226));
            AddMenuEntry(L("Disciplina de fuego: ", "Fire discipline: ") + (fireDisciplineEnabled ? "ON" : "OFF"), L("Si apuntas a un civil desarmado, los guardias contienen el fuego.", "Guards hold fire if you aim at an unarmed civilian."), true, ToggleFireDiscipline, GetToggleRowColor(fireDisciplineEnabled));
            AddMenuEntry(L("Disciplina en vehiculos: ", "Vehicle discipline: ") + (vehicleDisciplineEnabled ? "ON" : "OFF"), L("En coche (fuera de tactica Agresivo), ignoran choques de trafico y duenos civiles desarmados, priorizan subir al coche y solo disparan ante amenazas armadas, encargos, policia o si tu disparas.", "In vehicles (outside Aggressive tactic), guards ignore traffic bumps and unarmed car owners, prioritize boarding, and only engage armed threats, jobs, cops, or when you shoot."), true, ToggleVehicleDiscipline, GetToggleRowColor(vehicleDisciplineEnabled));
            AddMenuEntry(L("Auto-reagrupar rezagados: ", "Auto-regroup stragglers: ") + (enableAutoRegroup ? "ON" : "OFF"), L("Si un guardia queda a mas de " + (int)autoRegroupDistance + "m (fuera de HOLD, cinematicas e interiores), se reagrupa solo.", "If a guard falls behind over " + (int)autoRegroupDistance + "m (outside Hold/cutscenes/interiors), they regroup automatically."), true, ToggleAutoRegroup, GetToggleRowColor(enableAutoRegroup));
            AddMenuEntry(L("Escolta en vehiculo robado: ", "Stolen escort vehicle: ") + (enableEscortVehicles ? "ON" : "OFF"), L("Si no caben en tu coche o moto, toman un vehiculo cercano (priorizando vacios) y te escoltan detras (reposicionan >" + (int)escortRegroupDistance + "m).", "If your vehicle is full, guards grab a nearby car (empty ones first) and escort behind you (repositions >" + (int)escortRegroupDistance + "m)."), true, ToggleEscortVehicles, GetToggleRowColor(enableEscortVehicles));
        }

        private void BuildAjustesMapaMenuEntries() {
            AddMenuEntry(L("< Volver a Ajustes", "< Back to Settings"), L("Volver a Ajustes del mod.", "Return to Mod Settings."), true, () => NavigateMenuTo("ajustes"), System.Drawing.Color.FromArgb(255, 200, 212, 226));

            FixerZone nearZone = GetClosestFixerZoneToPlayer();
            string zId = (nearZone != null) ? nearZone.Id : "Broker";
            string recCoords = (nearZone != null)
                ? (nearZone.Position.X.ToString("0.0", CultureInfo.InvariantCulture) + ", " + nearZone.Position.Y.ToString("0.0", CultureInfo.InvariantCulture) + ", " + nearZone.Position.Z.ToString("0.0", CultureInfo.InvariantCulture))
                : "-";
            AddMenuEntry(
                L("Mover Reclutador aqui (", "Move Recruiter here (") + zId + ")",
                L("Isla detectada: ", "Detected island: ") + zId
                    + L("\nCoords actuales: ", "\nCurrent coords: ") + recCoords
                    + L("\n\nSobrescribe la posicion del Reclutador de " + zId + " con tu posicion/direccion actual en [Reclutadores] de PaidBodyguards.ini.\nRequiere doble Enter para confirmar.", "\n\nOverwrites the " + zId + " Recruiter position with your current spot/heading in [Reclutadores] of PaidBodyguards.ini.\nRequires double-Enter confirmation."),
                true,
                () => { CloseMenu(); MoveClosestRecruiterHere(); },
                System.Drawing.Color.FromArgb(255, 255, 215, 130),
                true);

            bool srHasCustom = customShowroomPosByZone.ContainsKey(zId);
            string srCoords = srHasCustom
                ? (customShowroomPosByZone[zId].X.ToString("0.0", CultureInfo.InvariantCulture) + ", " + customShowroomPosByZone[zId].Y.ToString("0.0", CultureInfo.InvariantCulture) + ", " + customShowroomPosByZone[zId].Z.ToString("0.0", CultureInfo.InvariantCulture))
                : L("Automatico (calle cercana)", "Automatic (nearby street)");
            AddMenuEntry(
                L("Fijar showroom 3D aqui (", "Set 3D showroom here (") + zId + ")",
                L("Isla detectada: ", "Detected island: ") + zId
                    + L("\nEstado: ", "\nStatus: ") + (srHasCustom ? L("Personalizado", "Custom spot") : L("Automatico", "Automatic"))
                    + L("\nCoords actuales: ", "\nCurrent coords: ") + srCoords
                    + L("\n\nSobrescribe donde aparecen vehiculos y companeros en la vista previa 3D de " + zId + " usando tu posicion y angulo de camara actual ([ShowroomVehiculos]).\nRequiere doble Enter para confirmar.", "\n\nOverwrites where vehicles and guards appear in the " + zId + " 3D showroom using your current position & camera angle ([ShowroomVehiculos]).\nRequires double-Enter confirmation."),
                true,
                () => { CloseMenu(); SetClosestShowroomSpotHere(); },
                System.Drawing.Color.FromArgb(255, 160, 235, 255),
                true);

            AddMenuEntry(
                L("Editor de zonas de encargos", "Contract spots editor"),
                L("Ver coordenadas actuales de los encargos (Combate, Entregas/VIP y Entrega de Robo de vehiculo), marcarlas en GPS, inspeccionarlas, moverlas o anadir/borrar slots (guarda en PaidBodyguards.ini).", "View current job coordinates (Combat, Delivery/VIP, and Vehicle Theft drop-off), mark on GPS, inspect, move, or add/delete slots (saved to PaidBodyguards.ini)."),
                true,
                () => NavigateMenuTo("contract_spots_root"),
                System.Drawing.Color.FromArgb(255, 145, 255, 175));
        }

        private void BuildInfoMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu principal.", "Return to main menu."), true, () => NavigateMenuTo("main"), System.Drawing.Color.FromArgb(255, 200, 212, 226));
            AddMenuEntry(L("Resumen del equipo", "Squad summary"), L("Estado general: dinero, activos, reserva, vehiculos personales, sueldos y armas.", "General status: money, active guards, reserve, personal vehicles, salaries, and weapons."), true, () => NavigateMenuTo("estado"), System.Drawing.Color.FromArgb(255, 155, 232, 255));
            AddMenuEntry(L("Caidos en combate (", "Fallen memorial (") + fallenRoster.Count + ")", L("Memorial de companeros fallecidos con sus estadisticas finales (se guarda con tu partida).", "Memorial of fallen bodyguards and their final stats (saved with your game)."), true, () => NavigateMenuTo("caidos"), System.Drawing.Color.FromArgb(255, 255, 160, 150));
            AddMenuEntry(L("Controles y teclas rapidas", "Controls & hotkeys"), L("Lista completa de todas las teclas configuradas en PaidBodyguards.ini y controles del showroom 3D.", "Complete list of hotkeys configured in PaidBodyguards.ini and 3D showroom controls."), true, () => NavigateMenuTo("controles"), System.Drawing.Color.FromArgb(255, 255, 224, 135));
        }

        private void BuildCaidosMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver a Info y Controles.", "Return to Info & Controls."), true, () => NavigateMenuTo("info"));
            if (fallenRoster.Count == 0) {
                AddMenuEntry(L("(Sin caidos registrados)", "(No fallen recorded)"), L("Aun no ha muerto ningun companero en servicio.", "No bodyguard has fallen in action yet."), false, null);
                return;
            }
            for (int i = 0; i < fallenRoster.Count; i++) {
                FallenGuardRecord f = fallenRoster[i];
                int lv = ClampInt(f.Level, 1, maxLevel);
                string rank = GetGuardRankTitle(lv);
                string label = (i + 1) + ". " + f.Name + " Lv." + lv + " (" + f.RoleName + ") | " + L("Bajas ", "Kills ") + f.Kills;
                string dateLine = string.IsNullOrEmpty(f.FallenDate) ? "" : (L("\nFecha: ", "\nDate: ") + f.FallenDate);
                string info = f.Name + " (" + f.RoleName + ") - " + L("CAIDO EN COMBATE", "FALLEN IN ACTION") + dateLine
                    + L("\nNivel final: Lv.", "\nFinal level: Lv.") + lv + " " + rank + " (" + f.XP + " XP)"
                    + L("\nStats finales: HP Max " + f.MaxHealth + " | Chal " + f.MaxArmor + " | Prec " + f.Accuracy + "% | Leal " + f.Loyalty + "%", "\nFinal stats: Max HP " + f.MaxHealth + " | Armor " + f.MaxArmor + " | Acc " + f.Accuracy + "% | Loy " + f.Loyalty + "%")
                    + L("\nHistorial: Bajas " + f.Kills + " | Derribados " + f.Knockdowns + " | Curas " + f.HealsDone + " | Veces caido " + f.TimesDowned, "\nRecord: Kills " + f.Kills + " | KOs " + f.Knockdowns + " | Heals " + f.HealsDone + " | Downed " + f.TimesDowned)
                    + L("\nArmamento: ", "\nWeapons: ") + f.WeaponsSummary
                    + L("\n\nSupr: borrar este registro (se persiste al guardar partida).", "\n\nDel: remove this record (persisted on next game save).");
                AddMenuEntry(label, info, false, null, System.Drawing.Color.FromArgb(255, 225, 155, 150));
            }
        }

        private void DeleteSelectedFallenRecord() {
            int idx = menuSelectedIndex - 1;
            if (idx < 0 || idx >= fallenRoster.Count) {
                ShowMessage(L("Selecciona un registro para borrarlo.", "Select a record to delete."), 2000);
                return;
            }
            string name = fallenRoster[idx].Name;
            fallenRoster.RemoveAt(idx);
            ShowMessage(L("Registro de " + name + " eliminado (se guardara al guardar partida).", name + "'s record removed (persists on game save)."), 2500);
            BuildMenuEntries();
            if (menuSelectedIndex >= menuEntries.Count) menuSelectedIndex = Math.Max(0, menuEntries.Count - 1);
        }

        private void RecordFallenGuard(GuardContact c) {
            if (!enablePersistence || c == null) return;
            FallenGuardRecord rec = new FallenGuardRecord();
            rec.Name = string.IsNullOrEmpty(c.Name) ? "Contacto" : c.Name;
            rec.RoleName = string.IsNullOrEmpty(c.RoleName) ? "Civil" : c.RoleName;
            rec.Tier = c.Tier;
            rec.Level = ClampInt(c.Level, 1, maxLevel);
            rec.XP = Math.Max(0, c.XP);
            rec.MaxHealth = Math.Max(100, c.MaxHealth);
            rec.MaxArmor = Math.Max(0, c.MaxArmor);
            rec.Accuracy = ClampInt(GetEffectiveAccuracy(c), 0, 100);
            rec.Loyalty = ClampInt(c.Loyalty, 0, 100);
            rec.Kills = Math.Max(0, c.Kills);
            rec.Knockdowns = Math.Max(0, c.Knockdowns);
            rec.HealsDone = Math.Max(0, c.HealsDone);
            rec.TimesDowned = Math.Max(0, c.TimesDowned);
            rec.WeaponsSummary = BuildContactWeaponsText(c);
            rec.FallenDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            fallenRoster.Insert(0, rec);
            if (fallenRoster.Count > 50) {
                fallenRoster.RemoveRange(50, fallenRoster.Count - 50);
            }
        }



        private void BuildEquipoMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu principal.", "Return to main menu."), true, () => NavigateMenuTo("main"));
            CleanupGuards();
            if (activeGuards.Count == 0) {
                AddMenuEntry(L("(Sin guardaespaldas activos)", "(No active bodyguards)"), L("No hay guardias activos. Contrata en un Reclutador o llama desde la agenda.", "No active guards. Hire at a Recruiter or call from your roster."), false, null);
                return;
            }

            bool anyOverride = false;
            for (int i = 0; i < activeGuards.Count; i++) { if (activeGuards[i].IndividualHold || activeGuards[i].HasIndividualTactic) { anyOverride = true; break; } }
            if (anyOverride) {
                AddMenuEntry(L("Quitar overrides individuales", "Clear individual overrides"), L("Devuelve a todos los guardias a la tactica global actual.", "Return all guards to the global tactic."), true, () => {
                    for (int i = 0; i < activeGuards.Count; i++) { activeGuards[i].IndividualHold = false; activeGuards[i].HasIndividualTactic = false; activeGuards[i].IndividualTactic = currentTactic; ApplyTacticToGuard(activeGuards[i], currentTactic); }
                    ShowMessage(L("Overrides individuales quitados.", "Individual overrides cleared."), 2000);
                    BuildMenuEntries();
                });
            }

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                int idx = i;
                string label = (i + 1) + ". " + BuildGuardShortLabel(g);
                string info = BuildGuardDetailInfo(g) + L("\n\nEnter: ver ordenes individuales para este guardia.", "\n\nEnter: open individual orders for this guard.");
                AddMenuEntry(label, info, true, () => { menuSelectedGuardIndex = idx; NavigateMenuTo("guard_actions"); }, GetGuardStateColor(g));
            }
        }

        private void BuildGuardActionsMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver a la lista del equipo.", "Return to squad list."), true, () => { menuView = "equipo"; menuSelectedIndex = Math.Max(0, menuSelectedGuardIndex); BuildMenuEntries(); });
            CleanupGuards();
            if (menuSelectedGuardIndex < 0 || menuSelectedGuardIndex >= activeGuards.Count) {
                AddMenuEntry(L("(Guardia no disponible)", "(Guard unavailable)"), L("Ese guardia ya no esta activo.", "That guard is no longer active."), false, null);
                return;
            }
            GuardEntry g = activeGuards[menuSelectedGuardIndex];
            AddMenuEntry("Info: " + BuildGuardShortLabel(g), BuildGuardDetailInfo(g), false, null);
            AddMenuEntry(L("Arsenal: ", "Loadout: ") + BuildArsenalSummary(g.Contact), L("Armas del guardia. Enter para darle tu arma actual o recuperar armas (para comprar armas nuevas, visita a un Reclutador).", "Guard weapons. Enter to give your current weapon or take weapons back (buy new weapons at a Recruiter)."), true, () => NavigateMenuTo("arsenal"));
            AddMenuEntry(L("Ven a mi", "Come to me"), L("Le ordena reagruparse hacia tu posicion.", "Orders this guard to run to your position."), true, () => { OrderGuardComeToPlayer(menuSelectedGuardIndex); });
            AddMenuEntry(L("Reagrupar / traer aqui (desatascar)", "Regroup / warp here (unstuck)"), L("Teletransporta a este guardia cerca de ti (o lo sube al coche) si se quedo atascado.", "Brings this guard right next to you (or into your car) if stuck."), true, () => { int gi = menuSelectedGuardIndex; CloseMenu(); RegroupGuards(gi); });
            AddMenuEntry(L("Mantener posicion aqui (solo este)", "Hold position here (solo)"), L("Este guardia defiende su posicion actual (override individual).", "This guard holds their current spot (individual override)."), true, () => { OrderGuardHoldHere(menuSelectedGuardIndex); });
            AddMenuEntry(L("Reanudar tactica global (este)", "Resume global tactic (solo)"), L("Quita override individual y vuelve a la tactica global.", "Clear individual override and return to global tactic."), true, () => { OrderGuardResumeGlobal(menuSelectedGuardIndex); });
            AddMenuEntry(L("Curar a este", "Heal this guard"), L("Pide a un medico/elite que atienda a este guardia.", "Ask a medic/elite to heal this guard."), true, () => { OrderHealSpecificGuard(menuSelectedGuardIndex); });
            AddMenuEntry(L("Poner como conductor", "Set as driver"), L("Pone a este guardia como conductor del vehiculo actual (intercambia asientos).", "Put this guard in the driver seat (swaps seats)."), true, () => { menuSelectedGuardIndex = Math.Max(-1, menuSelectedGuardIndex); selectedGuardIndex = menuSelectedGuardIndex; TryMakeSelectedGuardDriver(); BuildMenuEntries(); });
            AddMenuEntry(L("Volver a conducir (tomar volante)", "Take the wheel"), L("Tu vuelves al asiento de conductor y el guardia pasa a pasajero.", "Return to driver seat and move guard to passenger."), true, () => { selectedGuardIndex = menuSelectedGuardIndex; TryTakeBackDriverSeat(); BuildMenuEntries(); });
            AddMenuEntry(L("Conducir al waypoint", "Drive to waypoint"), L("El guardia (conductor) conduce al punto marcado en el mapa.", "Guard driver drives to your map waypoint."), true, () => { selectedGuardIndex = menuSelectedGuardIndex; TryDriveSelectedToWaypoint(); BuildMenuEntries(); });
            AddMenuEntry(L("Velocidad conduccion: ", "Driving speed: ") + (fastDrivingMode ? L("Rapida", "Fast") : "Normal"), L("Alterna entre conduccion normal y rapida (estilo taxi apurado). Tecla: ", "Toggle normal vs fast driving speed. Hotkey: ") + keyDriveSpeed + ".", true, () => { ToggleDrivingSpeed(); BuildMenuEntries(); });
            AddMenuEntry(L("Cancelar conduccion", "Cancel driving"), L("Cancela la conduccion al waypoint de este guardia.", "Cancel waypoint driving for this guard."), true, () => { selectedGuardIndex = menuSelectedGuardIndex; CancelSelectedGuardDriving(true); BuildMenuEntries(); });
            AddMenuEntry(L("Despedir este", "Dismiss guard"), L("Despide a este guardia (vuelve a la agenda).", "Dismiss this guard back to your roster."), true, () => { DismissSpecificGuard(menuSelectedGuardIndex); }, System.Drawing.Color.FromArgb(255, 255, 160, 120), true);
        }

        private void BuildArsenalMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver a las ordenes del guardia.", "Return to guard orders."), true, () => { menuView = "guard_actions"; menuSelectedIndex = 0; BuildMenuEntries(); });
            CleanupGuards();
            if (menuSelectedGuardIndex < 0 || menuSelectedGuardIndex >= activeGuards.Count) {
                AddMenuEntry(L("(Guardia no disponible)", "(Guard unavailable)"), L("Ese guardia ya no esta activo.", "That guard is no longer active."), false, null);
                return;
            }
            GuardEntry g = activeGuards[menuSelectedGuardIndex];
            EnsureArsenalFromLegacy(g.Contact);

            string meleeSlot = IsEquippableWeapon(g.Contact.MeleeWeapon) ? GetShortWeaponName(g.Contact.MeleeWeapon) : L("vacio", "empty");
            AddMenuEntry(L("Resumen: ", "Summary: ") + BuildArsenalSummary(g.Contact), L("Armas de fuego: max " + maxArsenal + " (una por tipo). Espacio melee: " + meleeSlot + ".", "Firearms: max " + maxArsenal + " (one per type). Melee slot: " + meleeSlot + "."), false, null);

            Weapon current = Weapon.Unarmed;
            int curAmmo = 0;
            try {
                current = Player.Character.Weapons.CurrentType;
                GTA.value.Weapon slot = Player.Character.Weapons.FromType(current);
                if (slot != null && slot.isPresent) curAmmo = Math.Max(0, slot.Ammo);
            } catch { }
            string curName = IsEquippableWeapon(current) ? GetShortWeaponName(current) : L("(ninguna)", "(none)");
            AddMenuEntry(L("Dar mi arma actual: ", "Give my current weapon: ") + curName, L("Le entregas " + curName + " (" + curAmmo + ") al guardia y TU LA PIERDES.", "Hand over " + curName + " (" + curAmmo + ") to this guard (you lose it)."), true, () => { GivePlayerWeaponToGuard(menuSelectedGuardIndex); BuildMenuEntries(); }, System.Drawing.Color.White, true);

            for (int i = 0; i < g.Contact.Arsenal.Count; i++) {
                GuardWeapon gw = g.Contact.Arsenal[i];
                if (gw == null) continue;
                Weapon w = gw.Type;
                AddMenuEntry(L("Recuperar ", "Take back ") + GetShortWeaponName(w) + " (" + gw.Ammo + ")", L("Le quitas esa arma al guardia y la recuperas tu.", "Take this weapon back from the guard."), true, () => { TakeWeaponFromGuard(menuSelectedGuardIndex, w); BuildMenuEntries(); });
            }
            if (IsEquippableWeapon(g.Contact.MeleeWeapon)) {
                AddMenuEntry(L("Recuperar ", "Take back ") + GetShortWeaponName(g.Contact.MeleeWeapon) + " (melee)", L("Recuperas el arma melee del guardia.", "Take back this guard's melee weapon."), true, () => { TakeMeleeFromGuard(menuSelectedGuardIndex); BuildMenuEntries(); });
            }
            AddMenuEntry(L("Comprar armas nuevas", "Buy new weapons"), L("Para comprar armas, municion o botiquines, visita a un Reclutador en los callejones (icono de persona en el mapa).", "Visit a Recruiter in the alleys (person icon on map) to buy weapons, ammo, or medkits."), false, null, System.Drawing.Color.FromArgb(255, 190, 190, 190));
        }

        private GuardEntry GetGuardAt(int idx) {
            CleanupGuards();
            if (idx < 0 || idx >= activeGuards.Count) return null;
            GuardEntry g = activeGuards[idx];
            if (g == null || !Exists(g.Ped) || g.Ped.isDead) return null;
            return g;
        }

        private void GivePlayerWeaponToGuard(int guardIndex) {
            GuardEntry g = GetGuardAt(guardIndex);
            if (g == null) { ShowMessage(L("Guardia no disponible.", "Guard not available."), 2200); return; }

            Weapon w = Weapon.Unarmed;
            int ammo = 0;
            try {
                w = Player.Character.Weapons.CurrentType;
                GTA.value.Weapon slot = Player.Character.Weapons.FromType(w);
                if (slot != null && slot.isPresent) ammo = Math.Max(0, slot.Ammo);
            } catch { }
            if (!IsEquippableWeapon(w)) { ShowMessage(L("No llevas un arma equipada para entregar.", "You have no equippable weapon to give."), 2500); return; }

            bool isMelee = w.ToString().StartsWith("Melee_");
            if (isMelee) {
                g.Contact.MeleeWeapon = w;
            } else if (!AddWeaponToArsenal(g.Contact, w, ammo)) {
                ShowMessage(L("El arsenal de " + g.Contact.Name + " esta lleno (" + maxArsenal + ").", g.Contact.Name + "'s loadout is full (" + maxArsenal + ")."), 2600);
                return;
            }

            GiveWeaponWithAmmo(g.Ped, w, false, isMelee ? 1 : ammo);
            // Inmersivo: si le das tu arma, la pierdes.
            try {
                GTA.value.Weapon slot = Player.Character.Weapons.FromType(w);
                if (slot != null) slot.Remove();
            } catch { }
            SaveRosterIfEnabled();
            ShowMessage(L("Entregaste " + GetShortWeaponName(w) + " a " + g.Contact.Name + ".", "Gave " + GetShortWeaponName(w) + " to " + g.Contact.Name + "."), 3200);
        }

        private void BuyWeaponForGuard(int guardIndex, Weapon w, int cost) {
            GuardEntry g = GetGuardAt(guardIndex);
            if (g == null) { ShowMessage(L("Guardia no disponible.", "Guard not available."), 2200); return; }
            if (!CanAfford(cost)) return;

            bool isMelee = w.ToString().StartsWith("Melee_");
            if (isMelee) {
                g.Contact.MeleeWeapon = w;
            } else if (!AddWeaponToArsenal(g.Contact, w, GetInitialAmmoForWeapon(w))) {
                ShowMessage(L("El arsenal de " + g.Contact.Name + " esta lleno (" + maxArsenal + ").", g.Contact.Name + "'s loadout is full (" + maxArsenal + ")."), 2600);
                return;
            }

            Player.Money -= cost;
            GiveWeaponWithAmmo(g.Ped, w, true, isMelee ? 1 : GetInitialAmmoForWeapon(w));
            SaveRosterIfEnabled();
            ShowMessage(L("Compraste " + GetShortWeaponName(w) + " para " + g.Contact.Name + " (-$" + cost + ").", "Bought " + GetShortWeaponName(w) + " for " + g.Contact.Name + " (-$" + cost + ")."), 3200);
        }

        private void TakeWeaponFromGuard(int guardIndex, Weapon w) {
            GuardEntry g = GetGuardAt(guardIndex);
            if (g == null) return;
            int ammo = RemoveWeaponFromArsenal(g.Contact, w);
            try {
                GTA.value.Weapon slot = g.Ped.Weapons.FromType(w);
                if (slot != null) slot.Remove();
            } catch { }
            GiveWeaponWithAmmo(Player.Character, w, false, ammo);
            SaveRosterIfEnabled();
            ShowMessage(L("Recuperaste " + GetShortWeaponName(w) + " (" + ammo + ").", "Retrieved " + GetShortWeaponName(w) + " (" + ammo + ")."), 3000);
        }

        private void TakeMeleeFromGuard(int guardIndex) {
            GuardEntry g = GetGuardAt(guardIndex);
            if (g == null) return;
            Weapon w = g.Contact.MeleeWeapon;
            if (!IsEquippableWeapon(w)) return;
            g.Contact.MeleeWeapon = Weapon.Unarmed;
            try {
                GTA.value.Weapon slot = g.Ped.Weapons.FromType(w);
                if (slot != null) slot.Remove();
            } catch { }
            GiveWeaponWithAmmo(Player.Character, w, false, 1);
            SaveRosterIfEnabled();
            ShowMessage(L("Recuperaste " + GetShortWeaponName(w) + ".", "Retrieved " + GetShortWeaponName(w) + "."), 2800);
        }

        private bool IsGuardWounded(int hp, int maxHp) {
            int effectiveMax = Math.Max(1, maxHp - 100);
            int effectiveHp = Math.Max(0, hp - 100);
            return (effectiveHp * 2) < effectiveMax;
        }

        private System.Drawing.Color GetGuardStateColor(GuardEntry g) {
            if (g == null) return System.Drawing.Color.White;
            if (g.Downed) return System.Drawing.Color.FromArgb(255, 255, 90, 90);
            if (g.DrivingToWaypoint) return System.Drawing.Color.FromArgb(255, 120, 200, 255);
            if (g.EscortState != EscortVehState.None) return System.Drawing.Color.FromArgb(255, 120, 235, 210);
            int hp = g.Contact.Health;
            int maxHp = Math.Max(1, g.Contact.MaxHealth);
            try { if (Exists(g.Ped)) hp = g.Ped.Health; } catch { }
            if (IsGuardWounded(hp, maxHp)) return System.Drawing.Color.FromArgb(255, 255, 210, 90);
            return System.Drawing.Color.FromArgb(255, 150, 255, 150);
        }

        private string BuildGuardShortLabel(GuardEntry g) {
            string state = "OK";
            int hp = g.Contact.Health;
            int maxHp = Math.Max(1, g.Contact.MaxHealth);
            int ammo = Math.Max(0, g.Contact.Ammo);
            if (Exists(g.Ped)) {
                try { hp = g.Ped.Health; } catch { }
            }
            if (g.Downed) state = L("CAIDO", "DOWNED");
            else if (IsGuardWounded(hp, maxHp)) state = L("HERIDO", "WOUNDED");
            if (g.IndividualHold) state += "/HOLD";
            if (g.DrivingToWaypoint) state += "/WP";
            if (g.EscortState != EscortVehState.None) state += "/CAR";
            string ammoText = enableLimitedAmmo ? (ammo.ToString() + "/" + GetMaxAmmoForWeapon(g.Contact.PrimaryWeapon).ToString()) : "inf";
            string lvTag = enableLevels ? (" Lv." + ClampInt(g.Contact.Level, 1, maxLevel)) : "";
            return g.Contact.Name + lvTag + " (" + g.Contact.RoleName + ") [" + state + "] HP" + hp + L(" Mun", " Ammo") + ammoText;
        }

        private string BuildGuardDetailInfo(GuardEntry g) {
            int hp = g.Contact.Health;
            int maxHp = g.Contact.MaxHealth;
            int armor = g.Contact.Armor;
            int maxArmor = g.Contact.MaxArmor;
            int ammo = g.Contact.Ammo;
            if (Exists(g.Ped)) {
                try { hp = g.Ped.Health; } catch { }
                try { armor = g.Ped.Armor; } catch { }
            }
            string weapon = BuildArsenalSummary(g.Contact);
            string ammoText = enableLimitedAmmo ? (ammo.ToString() + "/" + GetMaxAmmoForWeapon(g.Contact.PrimaryWeapon).ToString()) : "inf";
            string kits = CanDoMedical(g.Contact) ? (" | Kits " + g.Contact.Medkits + "/" + g.Contact.MaxMedkits) : "";
            string loyText = enableLoyalty ? (L("\nLealtad: ", "\nLoyalty: ") + ClampInt(g.Contact.Loyalty, 0, 100) + "% (" + GetLoyaltyLabel(g.Contact.Loyalty) + ")") : "";
            string salTime = "";
            if (enableSalary) {
                int secsLeft = (int)Math.Max(0, (salaryIntervalMinutes * 60000.0 - g.SalaryElapsedMs) / 1000.0);
                salTime = L(" (en ", " (in ") + (secsLeft / 60) + "m" + (secsLeft % 60).ToString("00") + "s)";
            }
            string lvLine = enableLevels ? (L("\nNivel: ", "\nLevel: ") + BuildLevelXpText(g.Contact) + L(" | Prec: ", " | Acc: ") + GetEffectiveAccuracy(g.Contact) + L("% | Sueldo: $", "% | Salary: $") + GetEffectiveSalary(g.Contact) + salTime) : (L("\nPrec: ", "\nAcc: ") + GetEffectiveAccuracy(g.Contact) + L("% | Sueldo: $", "% | Salary: $") + GetEffectiveSalary(g.Contact) + salTime);
            string down = g.Downed ? (L("\nEstado: CAIDO (", "\nStatus: DOWNED (") + Math.Max(0, (int)Math.Ceiling(g.DownedRemainingMs / 1000.0)) + L("s para estabilizar)", "s to stabilize)")) : "";
            string ovr = (g.IndividualHold || g.HasIndividualTactic) ? (L("\nOverride individual: ", "\nIndividual order: ") + GetTacticLabel(GetEffectiveTactic(g))) : (L("\nTactica global: ", "\nGlobal tactic: ") + GetTacticLabel(currentTactic));
            return g.Contact.Name + " (" + g.Contact.RoleName + ")" + lvLine + loyText
                + L("\nHistorial: Bajas " + g.Contact.Kills + " | Derribados " + g.Contact.Knockdowns + " | Curas " + g.Contact.HealsDone + " | Caidas " + g.Contact.TimesDowned, "\nRecord: Kills " + g.Contact.Kills + " | KOs " + g.Contact.Knockdowns + " | Heals " + g.Contact.HealsDone + " | Downed " + g.Contact.TimesDowned)
                + "\nHP: " + hp + "/" + maxHp
                + L(" | Chaleco: ", " | Armor: ") + armor + "/" + maxArmor
                + L("\nArma: ", "\nWeapons: ") + weapon + L(" | Municion: ", " | Ammo: ") + ammoText + kits
                + down + ovr;
        }

        private void BuildControlesMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu principal.", "Return to main menu."), true, () => NavigateMenuTo("main"));

            AddMenuEntry("Menu: " + keyMenu, L("Abre o cierra este menu.", "Open or close this menu."), false, null);
            AddMenuEntry(L("Hablar con Reclutador: ", "Talk to Recruiter: ") + keyInteractFixer, L("Habla con un Reclutador en los callejones (iconos de persona en el mapa) para contratar personal, comprar suministros o aceptar encargos.", "Talk to a Recruiter in the alleys (person icons on map) to hire crew, buy gear, or take endless jobs."), false, null);
            AddMenuEntry(L("Navegacion menu", "Menu navigation"), L("- Arriba/Abajo (o NumPad8/NumPad2): mover seleccion\n- 1-9: saltar a opcion\n- Enter: seleccionar / ejecutar\n- Esc / Backspace: volver\n- Supr (Agenda / Caidos / Zonas): borrar\n- " + keyMenu + ": cerrar menu", "- Up/Down (or NumPad8/2): move selection\n- 1-9: quick jump\n- Enter: select / execute\n- Esc / Backspace: back\n- Del (Roster / Fallen / Spots): delete\n- " + keyMenu + ": close menu"), false, null, System.Drawing.Color.FromArgb(255, 155, 232, 255));
            AddMenuEntry(L("Showroom 3D (Reclutador)", "3D Showroom (Recruiter)"), L("- Izq / Der (o NumPad4 / NumPad6): cambiar pintura de coche o skin de companero en vivo\n- Tab / Espacio / NumPad5: cambiar variante/extras de carroceria o ropa/cara en vivo\n- F10 > Ajustes > Fijar showroom 3D: elegir lugar y angulo personalizado por isla", "- Left / Right (or NumPad4 / NumPad6): change vehicle paint or guard skin live\n- Tab / Space / NumPad5: cycle vehicle body extras or guard outfit/face variants live\n- F10 > Mod Settings > Set 3D showroom: pick custom spot & camera angle per island"), false, null, System.Drawing.Color.FromArgb(255, 255, 224, 130));
            AddMenuEntry(L("Desbugear jugador: ", "Unbug player: ") + keyUnbug, L("Tecla de emergencia: cierra el menu, restaura control del jugador y limpia tareas si quedaste bugueado.", "Emergency key: restores player control and clears tasks if stuck."), false, null);
            AddMenuEntry(L("Seleccionar guardia: ", "Select guard: ") + keySelectGuard, L("Cicla el guardia seleccionado. El HUD lo marca con '>'.\nLas ordenes rapidas priorizan al guardia seleccionado.", "Cycles selected guard (marked with '>'). Quick orders prioritize them."), false, null);
            AddMenuEntry(L("Tactica global: ", "Global tactic: ") + keyTactic, L("Cambia la tactica global del equipo: Seguir / Defender / Agresivo / Pasivo.", "Cycles squad tactic: Follow / Hold / Aggressive / Passive."), false, null);
            AddMenuEntry(L("Tactica individual: ", "Solo tactic: ") + keyTacticSelected, L("Cambia la tactica solo del guardia seleccionado (ciclo individual).", "Cycles tactic for the selected guard only."), false, null);
            AddMenuEntry(L("Estilo de combate: ", "Combat style: ") + keyCombatStyle, L("Cicla el estilo de pelea del equipo: Ambos / A distancia / Melee.", "Cycles squad combat style: Both / Ranged / Melee."), false, null);
            AddMenuEntry(L("Llamar contacto: ", "Call contact: ") + keyCall, L("Llama al contacto seleccionado de la agenda/reserva (llega en taxi).", "Calls selected reserve contact from roster (arrives by taxi)."), false, null);
            AddMenuEntry(L("Pedir curacion: ", "Request heal: ") + keyMedicHeal, L("Pide curacion a un Medico/Elite cercano (te cura a ti o a un guardia herido).", "Calls a nearby Medic/Elite to heal you or a wounded guard."), false, null);
            AddMenuEntry(L("Ceder municion: ", "Share ammo: ") + keyShareAmmo, L("Cede municion de tu arma actual al guardia seleccionado que la use.", "Hands ammo from your current gun to the selected guard."), false, null);
            AddMenuEntry(L("Cambiar asiento: ", "Switch seat: ") + keyChangeSeat, L("Mueve al guardia seleccionado (o uno del coche) al siguiente asiento libre.", "Moves selected guard to the next free seat."), false, null);
            AddMenuEntry(L("Poner como conductor: ", "Set driver: ") + keyMakeDriver, L("Pone al guardia del coche como conductor (intercambia asientos con el conductor actual).", "Puts selected guard at the wheel."), false, null);
            AddMenuEntry(L("Tomar el volante: ", "Take wheel: ") + keyTakeWheel, L("Vuelves al asiento de conductor y el guardia pasa a pasajero.", "You take back the driver seat."), false, null);
            AddMenuEntry(L("Conducir al waypoint: ", "Drive to waypoint: ") + keyDriveWaypoint, L("El guardia conductor va al punto marcado. Si ya va, cancela la conduccion.", "Guard driver drives to your map waypoint (or cancels)."), false, null);
            AddMenuEntry(L("Velocidad conduccion: ", "Driving speed: ") + keyDriveSpeed, L("Alterna entre conduccion Normal (trafico) y Rapida (estilo taxi apurado).", "Toggles Normal (traffic) vs Fast (rush taxi) driving."), false, null);
            AddMenuEntry(L("Reparar coche (Mecanico): ", "Repair car (Mechanic): ") + keyMechanicRepair, L("Ordena a tu companero Mecanico activo abrir el capo y reparar el vehiculo detenido.", "Orders your active Mechanic guard to pop the hood and repair the stopped vehicle."), false, null);
            AddMenuEntry(L("Mostrar/ocultar HUD: ", "Toggle HUD: ") + keyToggleHud, L("Muestra u oculta la info flotante sobre cada guardia (se recuerda entre sesiones).", "Shows or hides floating overhead guard info."), false, null);
            AddMenuEntry(L("Estabilizar/reanimar: ", "Stabilize/revive: ") + keyRevive, L("Estabiliza a un guardia caido cercano. Queda incapacitado 15 min (no muere).", "Stabilizes a nearby downed guard so they survive (incapacitated 15 min)."), false, null);
            AddMenuEntry(L("Curar equipo: ", "Heal squad: ") + keyHeal, L("Curacion rapida del equipo (requiere Medico/Elite con botiquines).", "Quick squad heal (requires Medic/Elite with medkits)."), false, null);
            AddMenuEntry(L("Despedir guardia: ", "Dismiss guard: ") + keyDismiss, L("Despide al guardia seleccionado (o mas cercano) y lo envia a la agenda.", "Dismisses selected guard back to roster."), false, null);
            AddMenuEntry(L("Nota", "Note"), L("Puedes cambiar teclas e idioma en PaidBodyguards.ini ([Idioma] y [Teclas]).", "You can customize hotkeys and language in PaidBodyguards.ini ([Idioma] and [Teclas])."), false, null);
        }

        private void BuildEstadoMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver a Info y Controles.", "Return to Info & Controls."), true, () => NavigateMenuTo("info"), System.Drawing.Color.FromArgb(255, 200, 212, 226));
            PersonalVehicleData carSlot = GetPersonalSlot(PersonalSlotCar);
            PersonalVehicleData bikeSlot = GetPersonalSlot(PersonalSlotBike);
            string carStr = carSlot.HasVehicle ? (carSlot.DisplayName + (carSlot.IsDestroyed ? L(" [DESTRUIDO]", " [DESTROYED]") : " [OK]")) : L("Ninguno", "None");
            string bikeStr = bikeSlot.HasVehicle ? (bikeSlot.DisplayName + (bikeSlot.IsDestroyed ? L(" [DESTRUIDA]", " [DESTROYED]") : " [OK]")) : L("Ninguna", "None");
            AddMenuEntry(
                L("Resumen (v" + ModVersion + ")", "Summary (v" + ModVersion + ")"),
                L("Version: v", "Version: v") + ModVersion
                    + L("\nEstado: ", "\nStatus: ") + BuildEstadoInfo()
                    + L("\nRanura: ", "\nSave slot: ") + activeRosterSlot
                    + L("\nCoche personal: ", "\nPersonal car: ") + carStr
                    + L("\nMoto personal: ", "\nPersonal bike: ") + bikeStr
                    + L("\n\nEquipo activo:\n", "\n\nActive squad:\n") + BuildEquipoInfo(),
                false,
                null,
                System.Drawing.Color.FromArgb(255, 155, 232, 255));
        }

        private void CallReserveContactByIndex(int reserveIndex) {
            List<GuardContact> res = GetReserveContacts();
            if (reserveIndex < 0 || reserveIndex >= res.Count) {
                ShowMessage(L("Ese contacto ya no esta disponible.", "That contact is no longer available."), 2500);
                RefreshMenuEntryInfo();
                return;
            }
            GuardContact c = res[reserveIndex];
            if (IsIncapacitated(c)) {
                ShowIncapacitatedMessage(c);
                RefreshMenuEntryInfo();
                return;
            }
            selectedReserveIndex = reserveIndex;
            // Cerrar menu para devolver control al jugador durante la llamada/animacion.
            CloseMenu();
            StartCallSelectedContact();
        }

        private void DeleteSelectedAgendaContact() {
            int reserveIndex = menuSelectedIndex - agendaContactsStartIndex;
            List<GuardContact> res = GetReserveContacts();
            if (reserveIndex < 0 || reserveIndex >= res.Count) {
                ShowMessage(L("Selecciona un contacto para borrarlo.", "Select a contact to delete."), 2200);
                return;
            }
            agendaQueuedContactIds.Remove(res[reserveIndex].Id);
            selectedReserveIndex = reserveIndex;
            RemoveSelectedReserveContact();
            BuildMenuEntries();
            if (menuSelectedIndex >= menuEntries.Count) menuSelectedIndex = Math.Max(0, menuEntries.Count - 1);
        }

        private string BuildEquipoInfo() {
            List<string> lines = new List<string>();
            if (activeGuards.Count == 0) {
                return "Sin guardias activos.";
            }
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!Exists(g.Ped) || g.Ped.isDead) continue;
                string state = g.Downed ? " (Caido)" : "";
                string armas = "";
                if (IsEquippableWeapon(g.Contact.PrimaryWeapon)) {
                    armas += GetShortWeaponName(g.Contact.PrimaryWeapon);
                }
                if (IsEquippableWeapon(g.Contact.SecondaryWeapon) && g.Contact.SecondaryWeapon != g.Contact.PrimaryWeapon) {
                    if (armas.Length > 0) armas += ", ";
                    armas += GetShortWeaponName(g.Contact.SecondaryWeapon);
                }
                if (armas.Length == 0) armas = "Sin arma";
                int hp = Math.Max(0, g.Ped.Health);
                int maxHp = Math.Max(0, g.Contact.MaxHealth);
                int chal = Math.Max(0, g.Ped.Armor);
                int maxChal = Math.Max(0, g.Contact.MaxArmor);
                string lvTag = enableLevels ? (" Lv." + ClampInt(g.Contact.Level, 1, maxLevel)) : "";
                lines.Add(g.Contact.Name + lvTag + " (" + g.Contact.RoleName + ") HP " + hp + "/" + maxHp + " Chal " + chal + "/" + maxChal + " | Arma: " + armas + state);
            }
            return string.Join("\n", lines.ToArray());
        }

        private string BuildEstadoInfo() {
            int reserveCount = GetReserveContacts().Count;
            int incapCount = 0;
            List<GuardContact> res = GetReserveContacts();
            for (int ri = 0; ri < res.Count; ri++) {
                if (IsIncapacitated(res[ri])) incapCount++;
            }
            int totalKits = 0;
            int medicCount = 0;
            for (int i = 0; i < activeGuards.Count; i++) {
                if (CanDoMedical(activeGuards[i].Contact)) {
                    medicCount++;
                    totalKits += activeGuards[i].Contact.Medkits;
                }
            }
            string msg = "Act " + activeGuards.Count + "/" + maxGuards + " | Ag:" + reserveCount + " | Incap:" + incapCount + " | " + GetTacticLabel(currentTactic);
            if (medicCount > 0) {
                msg += " | Kits:" + totalKits;
            }
            if (enableLimitedAmmo && activeGuards.Count > 0) {
                int totalAmmo = 0;
                for (int i = 0; i < activeGuards.Count; i++) {
                    totalAmmo += Math.Max(0, activeGuards[i].Contact.Ammo);
                }
                msg += " | Mun:" + totalAmmo;
            }
            return msg;
        }


        private void BuildAgendaSlotsMenuEntries() {
            AddMenuEntry(L("< Volver a Agenda", "< Back to Roster"), L("Volver a la lista de contactos.", "Return to roster contacts."), true, () => NavigateMenuTo("agenda"));
            AddMenuEntry(L("Ranura activa: ", "Active slot: ") + activeRosterSlot, L("Al guardar partida en GTA IV, el mod guarda automaticamente en el archivo de esa ranura (SGTA4xx).\nLas partidas antiguas sin archivo propio inician con agenda vacia.", "When GTA IV saves, the mod automatically saves to that exact save slot file (SGTA4xx).\nOlder saves without their own slot file start with an empty roster."), false, null, System.Drawing.Color.FromArgb(255, 255, 225, 130));
            AddMenuEntry(L("Vaciar agenda actual (empezar en blanco)", "Clear current roster (start fresh)"), L("Limpia contactos, caidos y vehiculo personal en memoria para empezar de cero en esta partida (no borra archivos hasta que guardes partida).", "Clears contacts, fallen memorial, and personal vehicle in memory to start fresh on this save (does not overwrite files until you save)."), true, () => {
                if (activeGuards.Count > 0) DismissAllGuards();
                ClearAllSlotState(L("Sin guardar", "Unsaved"));
                ShowMessage(L("Agenda vaciada en memoria (se guardara en tu ranura al guardar partida).", "Roster cleared in memory (will save to your slot on next game save)."), 3000);
                NavigateMenuTo("agenda");
            }, System.Drawing.Color.FromArgb(255, 255, 175, 140), true);

            List<string> slotFiles = new List<string>();
            try {
                if (!string.IsNullOrEmpty(rosterSlotsDir) && Directory.Exists(rosterSlotsDir)) {
                    string[] found = Directory.GetFiles(rosterSlotsDir, "*.ini");
                    if (found != null) slotFiles.AddRange(found);
                }
            } catch { }

            if (slotFiles.Count == 0) {
                AddMenuEntry(L("(Sin ranuras guardadas aun)", "(No saved slots yet)"), L("Guarda partida en GTA IV (piso franco o autosave) para crear el primer perfil por ranura.", "Save your game in GTA IV (safehouse or autosave) to create your first per-slot roster."), false, null, System.Drawing.Color.FromArgb(255, 190, 190, 190));
                return;
            }

            slotFiles.Sort(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < slotFiles.Count; i++) {
                string fp = slotFiles[i];
                string sName, sAt;
                int sMoney, sContacts;
                Vector3 sPos;
                bool hasPos;
                if (!ReadSlotMetadata(fp, out sName, out sMoney, out sPos, out hasPos, out sAt, out sContacts)) continue;
                string capturedPath = fp;
                string capturedSlot = sName;
                bool isCurrent = string.Equals(activeRosterSlot, sName, StringComparison.OrdinalIgnoreCase);
                string label = sName + " (" + sContacts + L(" cont.)", " cnt.)") + (isCurrent ? " *" : "");
                string info = L("Ranura: ", "Slot: ") + sName
                    + L("\nContactos: ", "\nContacts: ") + sContacts
                    + (sMoney >= 0 ? (L("\nDinero al guardar: $", "\nMoney at save: $") + sMoney) : "")
                    + (!string.IsNullOrEmpty(sAt) ? (L("\nGuardado: ", "\nSaved: ") + sAt) : "")
                    + L("\n\nPulsa Enter para cargar esta agenda.", "\n\nPress Enter to load this slot's roster.");
                AddMenuEntry(label, info, true, () => {
                    if (activeGuards.Count > 0) DismissAllGuards();
                    LoadRosterFromFile(capturedPath, capturedSlot);
                    ShowMessage(L("Agenda cambiada a ranura ", "Switched roster to slot ") + capturedSlot + " (" + roster.Count + ").", 3000);
                    NavigateMenuTo("agenda");
                }, isCurrent ? System.Drawing.Color.FromArgb(255, 140, 255, 165) : System.Drawing.Color.White);
            }
        }


    }
}
