using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GTA;

namespace PaidBodyguardsMod {

    public partial class PaidBodyguards {

        private void InitContractSpots() {
            combatSpotsByZone.Clear();
            deliverySpotsByZone.Clear();
            theftDropoffByZone.Clear();

            combatSpotsByZone["Broker"] = new List<ContractSpot> {
                new ContractSpot("Firefly Island Boardwalk", 1148f, -745f, 9.5f),
                new ContractSpot("East Hook Warehouse Yard", 765f, -540f, 5.2f),
                new ContractSpot("Outlook Park Courtyard", 1090f, 165f, 29.0f),
                new ContractSpot("Schottler Backlot", 1345f, 115f, 21.5f),
                new ContractSpot("East Island Industrial", 1215f, 535f, 22.0f)
            };
            combatSpotsByZone["Bohan"] = new List<ContractSpot> {
                new ContractSpot("Fortside Courtyard", 710f, 1545f, 17.5f),
                new ContractSpot("Northern Gardens Projects", 1055f, 1715f, 21.0f),
                new ContractSpot("Little Bay Parking", 1310f, 1625f, 17.0f),
                new ContractSpot("South Bohan Alley", 560f, 1365f, 12.5f)
            };
            combatSpotsByZone["Algonquin"] = new List<ContractSpot> {
                new ContractSpot("Chinatown Back Alley", 75f, -665f, 14.5f),
                new ContractSpot("Purgatory Warehouse Yard", -640f, -110f, 6.0f),
                new ContractSpot("Middle Park Plaza", -285f, 650f, 16.0f),
                new ContractSpot("Northwood Projects", -275f, 1410f, 21.0f)
            };
            combatSpotsByZone["Alderney"] = new List<ContractSpot> {
                new ContractSpot("Acter Industrial Refinery", -1485f, -315f, 5.0f),
                new ContractSpot("Port Tudor Containers", -1390f, -520f, 4.5f),
                new ContractSpot("Berchem Backlot", -1515f, 555f, 22.0f),
                new ContractSpot("Leftwood Parking", -1165f, 1125f, 17.5f),
                new ContractSpot("Westdyke Abandoned Yard", -1385f, 1485f, 23.0f)
            };

            deliverySpotsByZone["Broker"] = new List<ContractSpot> {
                new ContractSpot("Hove Beach Avenue", 960f, -445f, 15.5f),
                new ContractSpot("Schottler Street", 1315f, 95f, 21.5f),
                new ContractSpot("Outlook Park Gate", 1065f, 180f, 29.0f),
                new ContractSpot("East Island Road", 1205f, 520f, 22.0f)
            };
            deliverySpotsByZone["Bohan"] = new List<ContractSpot> {
                new ContractSpot("Fortside Boulevard", 700f, 1525f, 17.5f),
                new ContractSpot("Northern Gardens Ave", 1040f, 1700f, 21.0f),
                new ContractSpot("Little Bay Street", 1290f, 1615f, 17.0f),
                new ContractSpot("South Bohan Strip", 540f, 1440f, 13.5f)
            };
            deliverySpotsByZone["Algonquin"] = new List<ContractSpot> {
                new ContractSpot("Chinatown Corner", 95f, -650f, 14.5f),
                new ContractSpot("Purgatory Street", -620f, -100f, 6.0f),
                new ContractSpot("Middle Park East", -265f, 640f, 16.0f),
                new ContractSpot("Northwood Avenue", -260f, 1395f, 21.0f)
            };
            deliverySpotsByZone["Alderney"] = new List<ContractSpot> {
                new ContractSpot("Acter Industrial Road", -1465f, -300f, 5.0f),
                new ContractSpot("Berchem Avenue", -1495f, 545f, 22.0f),
                new ContractSpot("Leftwood Boulevard", -1150f, 1110f, 17.5f),
                new ContractSpot("Westdyke Road", -1370f, 1470f, 23.0f)
            };

            LoadContractSpotsFromIni();
        }

        private bool TryParseContractSpotValue(string raw, string fallbackLabel, out ContractSpot spot) {
            spot = null;
            if (string.IsNullOrEmpty(raw)) return false;
            string s = raw.Trim();
            if (s.Length == 0) return false;
            string label = fallbackLabel;
            string coordsPart = s;
            int pipe = s.IndexOf('|');
            if (pipe >= 0) {
                string lbl = s.Substring(0, pipe).Trim();
                if (lbl.Length > 0) label = lbl;
                coordsPart = s.Substring(pipe + 1).Trim();
            }
            string[] parts = coordsPart.Split(',');
            if (parts.Length < 3) return false;
            float x, y, z;
            if (!float.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out x)) return false;
            if (!float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out y)) return false;
            if (!float.TryParse(parts[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out z)) return false;
            spot = new ContractSpot(label, x, y, z);
            return true;
        }

        private void LoadContractSpotsFromIni() {
            try {
                SettingsFile cfg = this.Settings;
                string[] islands = new string[] { "Broker", "Bohan", "Algonquin", "Alderney" };
                for (int zi = 0; zi < islands.Length; zi++) {
                    string zId = islands[zi];

                    List<ContractSpot> loadedCombat = new List<ContractSpot>();
                    for (int k = 1; k <= 10; k++) {
                        string raw = cfg.GetValueString(zId + "_" + k, "ZonasCombate", "");
                        ContractSpot sp;
                        if (TryParseContractSpotValue(raw, zId + " #" + k, out sp)) loadedCombat.Add(sp);
                    }
                    if (loadedCombat.Count > 0) combatSpotsByZone[zId] = loadedCombat;

                    List<ContractSpot> loadedDelivery = new List<ContractSpot>();
                    for (int k = 1; k <= 10; k++) {
                        string raw = cfg.GetValueString(zId + "_" + k, "ZonasEntregas", "");
                        ContractSpot sp;
                        if (TryParseContractSpotValue(raw, zId + " #" + k, out sp)) loadedDelivery.Add(sp);
                    }
                    if (loadedDelivery.Count > 0) deliverySpotsByZone[zId] = loadedDelivery;

                    string rawTheft = cfg.GetValueString(zId, "EntregaRoboVehiculo", "");
                    ContractSpot theftSp;
                    if (TryParseContractSpotValue(rawTheft, L("Entrega ", "Drop-off ") + zId, out theftSp)) {
                        theftDropoffByZone[zId] = theftSp;
                    }
                }
            } catch { }
        }

        private string FormatContractSpotValue(ContractSpot sp) {
            if (sp == null) return "";
            string cleanLabel = SanitizeValue(sp.Label).Replace("|", "-");
            if (cleanLabel.Length == 0) cleanLabel = "Zona";
            return cleanLabel + "|"
                + sp.Pos.X.ToString("0.0", CultureInfo.InvariantCulture) + ","
                + sp.Pos.Y.ToString("0.0", CultureInfo.InvariantCulture) + ","
                + sp.Pos.Z.ToString("0.0", CultureInfo.InvariantCulture);
        }

        private void SaveContractSpotsToIni() {
            try {
                string path = Path.Combine(Game.InstallFolder, "scripts\\PaidBodyguards.ini");
                if (!File.Exists(path)) return;
                string[] existing = File.ReadAllLines(path);
                List<string> kept = new List<string>();
                bool skippingManagedSection = false;
                for (int i = 0; i < existing.Length; i++) {
                    string t = existing[i].Trim();
                    if (t.StartsWith("[") && t.EndsWith("]")) {
                        skippingManagedSection = t.Equals("[ZonasCombate]", StringComparison.OrdinalIgnoreCase)
                            || t.Equals("[ZonasEntregas]", StringComparison.OrdinalIgnoreCase)
                            || t.Equals("[EntregaRoboVehiculo]", StringComparison.OrdinalIgnoreCase);
                    }
                    if (!skippingManagedSection) {
                        kept.Add(existing[i]);
                    }
                }
                while (kept.Count > 0 && kept[kept.Count - 1].Trim().Length == 0) {
                    kept.RemoveAt(kept.Count - 1);
                }

                string[] islands = new string[] { "Broker", "Bohan", "Algonquin", "Alderney" };
                kept.Add("");
                kept.Add("[ZonasCombate]");
                kept.Add("; Puntos editables (max 10 por isla) para Limpieza de zona, Defender cargamento y Recogida de Robo de vehiculo.");
                for (int zi = 0; zi < islands.Length; zi++) {
                    string zId = islands[zi];
                    List<ContractSpot> list;
                    if (!combatSpotsByZone.TryGetValue(zId, out list) || list == null) continue;
                    for (int i = 0; i < list.Count && i < 10; i++) {
                        kept.Add(zId + "_" + (i + 1) + "=" + FormatContractSpotValue(list[i]));
                    }
                }

                kept.Add("");
                kept.Add("[ZonasEntregas]");
                kept.Add("; Puntos editables (max 10 por isla) para Entregas de contrabando y Destinos de Escolta VIP.");
                for (int zi = 0; zi < islands.Length; zi++) {
                    string zId = islands[zi];
                    List<ContractSpot> list;
                    if (!deliverySpotsByZone.TryGetValue(zId, out list) || list == null) continue;
                    for (int i = 0; i < list.Count && i < 10; i++) {
                        kept.Add(zId + "_" + (i + 1) + "=" + FormatContractSpotValue(list[i]));
                    }
                }

                kept.Add("");
                kept.Add("[EntregaRoboVehiculo]");
                kept.Add("; Punto exacto de entrega de coche robado (cerca de cada Reclutador) donde espera un receptor que se lleva el coche.");
                for (int zi = 0; zi < islands.Length; zi++) {
                    string zId = islands[zi];
                    ContractSpot sp;
                    if (theftDropoffByZone.TryGetValue(zId, out sp) && sp != null) {
                        kept.Add(zId + "=" + FormatContractSpotValue(sp));
                    } else {
                        kept.Add(zId + "=");
                    }
                }

                File.WriteAllLines(path, kept.ToArray());
            } catch { }
        }

        private List<ContractSpot> GetEditableSpotList(string zoneId, string category) {
            Dictionary<string, List<ContractSpot>> dict = (category == "delivery") ? deliverySpotsByZone : combatSpotsByZone;
            List<ContractSpot> list;
            if (!dict.TryGetValue(zoneId, out list) || list == null) {
                list = new List<ContractSpot>();
                dict[zoneId] = list;
            }
            return list;
        }

        private ContractSpot[] GetContractSpotsForMission(string zoneId, ContractType type) {
            string cat = (type == ContractType.Delivery || type == ContractType.VipEscort) ? "delivery" : "combat";
            List<ContractSpot> list = GetEditableSpotList(zoneId, cat);
            if (list.Count == 0) {
                // Fallback a la otra categoria si el jugador vaciara una lista manualmente.
                list = GetEditableSpotList(zoneId, (cat == "delivery") ? "combat" : "delivery");
            }
            if (list.Count == 0) {
                return new ContractSpot[] { new ContractSpot(zoneId, 960f, -445f, 15.5f) };
            }
            return list.ToArray();
        }

        private Vector3 ResolveSafeContractSpotPos(Vector3 rawPos, bool vehicleAccessible) {
            Vector3 pos = rawPos;
            try {
                float gz = World.GetGroundZ(pos);
                if (gz > 0.65f) {
                    pos.Z = gz + 0.12f;
                } else {
                    // Posible coordenada sobre agua o fuera de terreno firme: ajustar a calle/acera real mas cercana.
                    Vector3 st = vehicleAccessible ? World.GetNextPositionOnStreet(pos) : World.GetNextPositionOnPavement(pos);
                    if (st == Vector3.Zero || st.Z <= 0.65f) st = World.GetNextPositionOnStreet(pos);
                    if (st != Vector3.Zero && st.Z > 0.65f) pos = st;
                }

                if (vehicleAccessible) {
                    Vector3 stCheck = World.GetNextPositionOnStreet(pos);
                    if (stCheck != Vector3.Zero && stCheck.Z > 0.65f && stCheck.DistanceTo(pos) <= 24.0f) {
                        pos = stCheck;
                    }
                }
            } catch { }
            return pos;
        }

        private string BuildAutoSpotName(Vector3 pos, string fallbackZoneId) {
            string street = "";
            string zone = "";
            try { street = SafeTrim(World.GetStreetName(pos)); } catch { }
            try { zone = SafeTrim(World.GetZoneName(pos)); } catch { }
            if (street.Length > 0 && zone.Length > 0 && !string.Equals(street, zone, StringComparison.OrdinalIgnoreCase)) {
                return zone + " - " + street;
            }
            if (street.Length > 0) return street;
            if (zone.Length > 0) return zone;
            return fallbackZoneId + " Spot";
        }

        private void ClearPreviewSpotBlip() {
            SafeDeleteBlip(previewSpotBlip);
            previewSpotBlip = null;
        }

        private void SetPreviewSpotBlip(Vector3 pos, string label) {
            ClearPreviewSpotBlip();
            try {
                Blip b = Blip.AddBlip(pos);
                if (b != null) {
                    b.Icon = BlipIcon.Misc_Destination;
                    b.Color = BlipColor.Yellow;
                    b.RouteActive = true;
                    SafeSetBlipName(b, string.IsNullOrEmpty(label) ? L("Punto encargo", "Job spot") : label);
                    previewSpotBlip = b;
                }
                ShowMessage(L("Ruta GPS marcada hacia: ", "GPS route set to: ") + label, 2800);
            } catch { }
        }

        private void TeleportPlayerToInspectSpot(Vector3 pos, string label) {
            try {
                Vector3 safePos = pos;
                float gz = World.GetGroundZ(pos);
                if (gz > 0.5f) safePos.Z = gz + 0.5f;
                if (Player.Character.isInVehicle() && Exists(Player.Character.CurrentVehicle)) {
                    Player.Character.CurrentVehicle.Position = new Vector3(safePos.X, safePos.Y, safePos.Z + 0.5f);
                    GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", Player.Character.CurrentVehicle);
                } else {
                    Player.Character.Position = safePos;
                }
                CloseMenu();
                SetPreviewSpotBlip(safePos, label);
                ShowMessage(L("Inspeccionando: ", "Inspecting: ") + label + L(" (abre F10 > Ajustes > Zonas para ajustarlo).", " (open F10 > Settings > Job spots to edit it)."), 3600);
            } catch { }
        }

        private void DeleteSelectedContractSpotFromMenu() {
            int idx = menuSelectedIndex - spotListStartIndex;
            List<ContractSpot> list = GetEditableSpotList(spotEditorZoneId, spotEditorCategory);
            if (idx < 0 || idx >= list.Count) {
                ShowMessage(L("Selecciona un punto de la lista para borrarlo.", "Select a spot in the list to delete it."), 2200);
                return;
            }
            if (list.Count <= 1) {
                ShowMessage(L("Debe quedar al menos 1 punto en esta categoria (muevelo en lugar de borrarlo).", "Keep at least 1 spot in this category (move it instead of deleting)."), 3000);
                return;
            }
            string removedName = list[idx].Label;
            list.RemoveAt(idx);
            SaveContractSpotsToIni();
            ShowMessage(L("Punto eliminado: ", "Spot removed: ") + removedName, 2600);
            BuildMenuEntries();
            if (menuSelectedIndex >= menuEntries.Count) menuSelectedIndex = Math.Max(0, menuEntries.Count - 1);
        }

        private void BuildContractSpotsRootMenuEntries() {
            AddMenuEntry(L("< Volver a Editor del mapa", "< Back to Map Editor"), L("Volver al Editor del mapa.", "Return to Map Editor."), true, () => NavigateMenuTo("ajustes_mapa"), System.Drawing.Color.FromArgb(255, 200, 212, 226));

            Vector3 pPos = Vector3.Zero;
            try { pPos = Player.Character.Position; } catch { }
            string curIsland = GetIslandIdForPosition(pPos);
            string curHere = BuildAutoSpotName(pPos, curIsland);
            string coordsLine = "(" + pPos.X.ToString("0.0", CultureInfo.InvariantCulture) + ", " + pPos.Y.ToString("0.0", CultureInfo.InvariantCulture) + ", " + pPos.Z.ToString("0.0", CultureInfo.InvariantCulture) + ")";

            AddMenuEntry(
                L("Tu ubicacion: ", "Your location: ") + curIsland,
                curHere + "\n" + coordsLine + L("\n\nTodos los cambios se guardan automaticamente en PaidBodyguards.ini.", "\n\nAll changes save automatically to PaidBodyguards.ini."),
                false,
                null,
                System.Drawing.Color.FromArgb(255, 255, 225, 130));

            if (previewSpotBlip != null && previewSpotBlip.Exists()) {
                AddMenuEntry(L("Quitar ruta GPS de vista previa", "Clear preview GPS route"), L("Elimina el marcador amarillo de inspeccion del mapa.", "Removes the yellow preview blip from the map."), true, () => {
                    ClearPreviewSpotBlip();
                    ShowMessage(L("Marcador de vista previa eliminado.", "Preview blip cleared."), 2000);
                    BuildMenuEntries();
                }, System.Drawing.Color.FromArgb(255, 255, 185, 130));
            }

            // Acceso rapido a la isla actual arriba del todo
            string capturedCur = curIsland;
            AddMenuEntry(
                L("[Aqui] " + curIsland + " - Zonas de Combate (" + GetEditableSpotList(curIsland, "combat").Count + "/10)", "[Here] " + curIsland + " - Combat Spots (" + GetEditableSpotList(curIsland, "combat").Count + "/10)"),
                L("Puntos usados por Limpieza de zona rival, Defender cargamento y Recogida de Robo de vehiculo en " + curIsland + ".", "Spots used by Gang Clearout, Defend Cargo, and Vehicle Theft pickup in " + curIsland + "."),
                true,
                () => { spotEditorZoneId = capturedCur; spotEditorCategory = "combat"; NavigateMenuTo("contract_spots_list"); },
                System.Drawing.Color.FromArgb(255, 255, 175, 145));

            AddMenuEntry(
                L("[Aqui] " + curIsland + " - Entregas y VIP (" + GetEditableSpotList(curIsland, "delivery").Count + "/10)", "[Here] " + curIsland + " - Delivery & VIP (" + GetEditableSpotList(curIsland, "delivery").Count + "/10)"),
                L("Puntos usados por Entregas de contrabando y Destinos de Escolta VIP en " + curIsland + ".", "Spots used by Contraband Delivery and VIP Escort drop-offs in " + curIsland + "."),
                true,
                () => { spotEditorZoneId = capturedCur; spotEditorCategory = "delivery"; NavigateMenuTo("contract_spots_list"); },
                System.Drawing.Color.FromArgb(255, 150, 235, 255));

            AddMenuEntry(
                L("Entregas de Robo de vehiculo (4 islas)", "Vehicle Theft drop-offs (4 islands)"),
                L("Configura el punto exacto cerca de cada Reclutador donde espera el receptor para llevarse el coche robado.", "Configure the exact drop-off spot near each Recruiter where the receiver waits to drive off with the stolen car."),
                true,
                () => NavigateMenuTo("contract_spots_theft"),
                System.Drawing.Color.FromArgb(255, 140, 255, 170));

            string[] islands = new string[] { "Broker", "Bohan", "Algonquin", "Alderney" };
            for (int i = 0; i < islands.Length; i++) {
                string isl = islands[i];
                if (isl == curIsland) continue;
                string cIsl = isl;
                AddMenuEntry(
                    isl + L(" - Combate (", " - Combat (") + GetEditableSpotList(isl, "combat").Count + "/10)",
                    L("Ver o editar zonas de Limpieza/Defensa/Robo en " + isl + ".", "View or edit Combat/Defend/Theft spots in " + isl + "."),
                    true,
                    () => { spotEditorZoneId = cIsl; spotEditorCategory = "combat"; NavigateMenuTo("contract_spots_list"); });
                AddMenuEntry(
                    isl + L(" - Entregas/VIP (", " - Delivery/VIP (") + GetEditableSpotList(isl, "delivery").Count + "/10)",
                    L("Ver o editar zonas de Entrega y VIP en " + isl + ".", "View or edit Delivery & VIP spots in " + isl + "."),
                    true,
                    () => { spotEditorZoneId = cIsl; spotEditorCategory = "delivery"; NavigateMenuTo("contract_spots_list"); });
            }
        }

        private void BuildContractSpotsListMenuEntries() {
            AddMenuEntry(L("< Volver a Editor de zonas", "< Back to Spot Editor"), L("Volver a seleccion de isla y categoria.", "Return to island and category picker."), true, () => NavigateMenuTo("contract_spots_root"));

            List<ContractSpot> list = GetEditableSpotList(spotEditorZoneId, spotEditorCategory);
            string catLabel = (spotEditorCategory == "delivery") ? L("Entregas y VIP", "Delivery & VIP") : L("Combate / Robo", "Combat / Theft");

            AddMenuEntry(
                spotEditorZoneId + " â€” " + catLabel + " (" + list.Count + "/10)",
                L("Enter sobre un punto: moverlo aqui, marcarlo en GPS o inspeccionarlo.\nSupr: borrar el punto seleccionado.\nTodos los cambios se guardan en PaidBodyguards.ini.", "Enter on a spot: move it here, set GPS route, or inspect it.\nDel: remove selected spot.\nAll changes save to PaidBodyguards.ini."),
                false,
                null,
                System.Drawing.Color.FromArgb(255, 255, 225, 130));

            if (list.Count < 10) {
                AddMenuEntry(
                    L("+ Anadir mi posicion actual (Slot #", "+ Add my current position (Slot #") + (list.Count + 1) + ")",
                    L("Crea un nuevo punto exactamente donde esta parado Niko, usando el nombre real de esta calle/barrio.", "Adds a new spot right where Niko is standing, auto-named with the real street/zone."),
                    true,
                    () => {
                        Vector3 pos = Player.Character.Position;
                        string name = BuildAutoSpotName(pos, spotEditorZoneId);
                        list.Add(new ContractSpot(name, pos.X, pos.Y, pos.Z));
                        SaveContractSpotsToIni();
                        ShowMessage(L("Punto anadido en " + spotEditorZoneId + ": ", "Spot added in " + spotEditorZoneId + ": ") + name, 3000);
                        BuildMenuEntries();
                    },
                    System.Drawing.Color.FromArgb(255, 130, 255, 155));
            } else {
                AddMenuEntry(L("(Lista llena: 10/10 slots)", "(List full: 10/10 slots)"), L("Edita un punto existente o borra alguno con Supr para liberar un slot.", "Edit an existing spot or delete one with Del to free a slot."), false, null, System.Drawing.Color.FromArgb(255, 200, 180, 140));
            }

            spotListStartIndex = menuEntries.Count;
            Vector3 pPos = Vector3.Zero;
            try { pPos = Player.Character.Position; } catch { }

            for (int i = 0; i < list.Count; i++) {
                ContractSpot sp = list[i];
                int capturedIdx = i;
                int distM = (int)Math.Round(pPos.DistanceTo(sp.Pos));
                string label = (i + 1) + ". " + sp.Label + " [" + distM + "m]";
                string coords = "X=" + sp.Pos.X.ToString("0.0", CultureInfo.InvariantCulture)
                    + "  Y=" + sp.Pos.Y.ToString("0.0", CultureInfo.InvariantCulture)
                    + "  Z=" + sp.Pos.Z.ToString("0.0", CultureInfo.InvariantCulture);
                string info = sp.Label + " (" + spotEditorZoneId + " - " + catLabel + ")\n"
                    + L("Coordenadas: ", "Coordinates: ") + coords + "\n"
                    + L("Distancia actual: ", "Distance from you: ") + distM + "m\n\n"
                    + L("Enter: Mover aqui / GPS / Inspeccionar\nSupr: Borrar este punto", "Enter: Move here / GPS / Inspect\nDel: Delete this spot");
                AddMenuEntry(label, info, true, () => {
                    spotEditorSelectedIndex = capturedIdx;
                    NavigateMenuTo("contract_spots_item");
                });
            }
        }

        private void BuildContractSpotsItemMenuEntries() {
            AddMenuEntry(L("< Volver a lista", "< Back to list"), L("Volver a los puntos de " + spotEditorZoneId + ".", "Return to " + spotEditorZoneId + " spots."), true, () => NavigateMenuTo("contract_spots_list"));

            List<ContractSpot> list = GetEditableSpotList(spotEditorZoneId, spotEditorCategory);
            if (spotEditorSelectedIndex < 0 || spotEditorSelectedIndex >= list.Count) {
                AddMenuEntry(L("(Punto no disponible)", "(Spot unavailable)"), "", false, null);
                return;
            }

            ContractSpot sp = list[spotEditorSelectedIndex];
            string coords = "X=" + sp.Pos.X.ToString("0.0", CultureInfo.InvariantCulture)
                + "  Y=" + sp.Pos.Y.ToString("0.0", CultureInfo.InvariantCulture)
                + "  Z=" + sp.Pos.Z.ToString("0.0", CultureInfo.InvariantCulture);

            AddMenuEntry(sp.Label, spotEditorZoneId + " | " + coords, false, null, System.Drawing.Color.FromArgb(255, 255, 225, 130));

            AddMenuEntry(
                L("Mover este punto a mi posicion actual", "Move this spot to my current position"),
                L("Reemplaza las coordenadas de '" + sp.Label + "' por tu posicion exacta actual y guarda en PaidBodyguards.ini.", "Replaces '" + sp.Label + "' coordinates with your exact current position and saves to PaidBodyguards.ini."),
                true,
                () => {
                    Vector3 pos = Player.Character.Position;
                    sp.Pos = pos;
                    sp.Label = BuildAutoSpotName(pos, spotEditorZoneId);
                    SaveContractSpotsToIni();
                    ShowMessage(L("Punto actualizado a: ", "Spot updated to: ") + sp.Label, 3000);
                    NavigateMenuTo("contract_spots_list");
                },
                System.Drawing.Color.FromArgb(255, 130, 255, 155),
                true);

            AddMenuEntry(
                L("Marcar en el mapa / GPS", "Mark on map / GPS"),
                L("Coloca una ruta amarilla en el radar hacia " + sp.Label + " para ir a comprobar si el sitio esta bien.", "Sets a yellow GPS route to " + sp.Label + " so you can check the location."),
                true,
                () => { CloseMenu(); SetPreviewSpotBlip(sp.Pos, sp.Label); },
                System.Drawing.Color.FromArgb(255, 150, 235, 255));

            AddMenuEntry(
                L("Teletransportarme alli (inspeccionar)", "Teleport there (inspect)"),
                L("Te lleva directamente a las coordenadas de " + sp.Label + " para verificar al instante si cae en tierra firme o en agua.", "Teleports you directly to " + sp.Label + " to verify immediately if it's on solid ground."),
                true,
                () => TeleportPlayerToInspectSpot(sp.Pos, sp.Label),
                System.Drawing.Color.FromArgb(255, 255, 210, 120),
                true);

            AddMenuEntry(
                L("Eliminar este punto", "Delete this spot"),
                L("Elimina '" + sp.Label + "' de esta isla y actualiza PaidBodyguards.ini.", "Removes '" + sp.Label + "' from this island and updates PaidBodyguards.ini."),
                true,
                () => {
                    if (list.Count <= 1) {
                        ShowMessage(L("Debe quedar al menos 1 punto en esta categoria.", "Keep at least 1 spot in this category."), 2600);
                        return;
                    }
                    string oldName = sp.Label;
                    list.RemoveAt(spotEditorSelectedIndex);
                    SaveContractSpotsToIni();
                    ShowMessage(L("Punto eliminado: ", "Spot removed: ") + oldName, 2600);
                    NavigateMenuTo("contract_spots_list");
                },
                System.Drawing.Color.FromArgb(255, 255, 140, 130),
                true);
        }

        private void BuildContractSpotsTheftMenuEntries() {
            AddMenuEntry(L("< Volver a Editor de zonas", "< Back to Spot Editor"), L("Volver al menu principal del editor.", "Return to Spot Editor menu."), true, () => NavigateMenuTo("contract_spots_root"));

            string[] islands = new string[] { "Broker", "Bohan", "Algonquin", "Alderney" };
            Vector3 pPos = Vector3.Zero;
            try { pPos = Player.Character.Position; } catch { }

            for (int i = 0; i < islands.Length; i++) {
                string zId = islands[i];
                string capturedZ = zId;
                ContractSpot sp;
                bool hasCustom = theftDropoffByZone.TryGetValue(zId, out sp) && sp != null;
                string status = hasCustom
                    ? (sp.Label + " (" + sp.Pos.X.ToString("0", CultureInfo.InvariantCulture) + "," + sp.Pos.Y.ToString("0", CultureInfo.InvariantCulture) + ") [" + (int)pPos.DistanceTo(sp.Pos) + "m]")
                    : L("Auto (calle del Reclutador)", "Auto (Recruiter street)");

                AddMenuEntry(
                    zId + L(": fijar entrega aqui", ": set drop-off here"),
                    L("Actual: ", "Current: ") + status + L("\n\nPulsa Enter para guardar tu posicion actual como el punto exacto donde el receptor esperara el coche robado de " + zId + ".", "\n\nPress Enter to save your current position as the exact spot where the receiver waits for the stolen car in " + zId + "."),
                    true,
                    () => {
                        Vector3 pos = Player.Character.Position;
                        string name = BuildAutoSpotName(pos, capturedZ);
                        theftDropoffByZone[capturedZ] = new ContractSpot(name, pos.X, pos.Y, pos.Z);
                        SaveContractSpotsToIni();
                        ShowMessage(L("Entrega de coche robado (" + capturedZ + ") fijada en: ", "Stolen car drop-off (" + capturedZ + ") set to: ") + name, 3200);
                        BuildMenuEntries();
                    },
                    hasCustom ? System.Drawing.Color.FromArgb(255, 145, 255, 175) : System.Drawing.Color.White,
                    true);

                if (hasCustom) {
                    ContractSpot capturedSp = sp;
                    AddMenuEntry(
                        "   " + L("Marcar GPS: ", "Set GPS: ") + zId + " (" + sp.Label + ")",
                        L("Marca en el mapa el punto guardado de entrega de coche robado en " + zId + ".", "Marks the saved stolen car drop-off in " + zId + " on the map."),
                        true,
                        () => { CloseMenu(); SetPreviewSpotBlip(capturedSp.Pos, L("Entrega ", "Drop ") + capturedZ); },
                        System.Drawing.Color.FromArgb(255, 150, 235, 255));
                }
            }
        }
    }
}
