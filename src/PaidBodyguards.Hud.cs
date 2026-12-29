using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GTA;

namespace PaidBodyguardsMod {

    public partial class PaidBodyguards {

        private void EnsureMenuFonts() {
            if (menuTitleFont == null) {
                menuTitleFont = new GTA.Font(0.040f, FontScaling.ScreenUnits);
            }
            if (menuBodyFont == null) {
                menuBodyFont = new GTA.Font(0.026f, FontScaling.ScreenUnits);
            }
            if (menuHintFont == null) {
                menuHintFont = new GTA.Font(0.021f, FontScaling.ScreenUnits);
            }
            if (menuInfoFont == null) {
                menuInfoFont = new GTA.Font(0.022f, FontScaling.ScreenUnits);
            }
        }

        private void EnsureGuardHudFont() {
            if (guardHudFont == null) {
                guardHudFont = new GTA.Font(0.0135f, FontScaling.ScreenUnits);
                guardHudFont.Effect = FontEffect.Edge;
                guardHudFont.EffectSize = 1;
                guardHudFont.EffectColor = System.Drawing.Color.Black;
            }
            if (guardHudVehFont == null) {
                guardHudVehFont = new GTA.Font(0.0108f, FontScaling.ScreenUnits);
                guardHudVehFont.Effect = FontEffect.Edge;
                guardHudVehFont.EffectSize = 1;
                guardHudVehFont.EffectColor = System.Drawing.Color.Black;
            }
            if (guardDialogueFont == null) {
                guardDialogueFont = new GTA.Font(0.0175f, FontScaling.ScreenUnits);
                guardDialogueFont.Effect = FontEffect.Edge;
                guardDialogueFont.EffectSize = 1;
                guardDialogueFont.EffectColor = System.Drawing.Color.Black;
            }
        }

        private void BeginFrameCameraCache() {
            frameCamValid = false;
            try {
                Camera cam = Game.CurrentCamera;
                if (cam == null) return;

                frameCamPos = cam.Position;
                Vector3 forward = cam.Direction;
                if (forward.Length() < 0.0001f) return;
                forward.Normalize();

                Vector3 worldUp = new Vector3(0.0f, 0.0f, 1.0f);
                Vector3 right = Vector3.Cross(forward, worldUp);
                if (right.Length() < 0.0001f) return;
                right.Normalize();
                Vector3 up = Vector3.Cross(right, forward);
                up.Normalize();

                float rollDeg = cam.Roll;
                if (Math.Abs(rollDeg) > 0.01f) {
                    float rad = rollDeg * (float)(Math.PI / 180.0);
                    float c = (float)Math.Cos(rad);
                    float s = (float)Math.Sin(rad);
                    Vector3 r2 = (right * c) + (up * s);
                    Vector3 u2 = (up * c) - (right * s);
                    right = r2;
                    up = u2;
                }

                float fovDeg = cam.FOV;
                if (fovDeg < 10.0f || fovDeg > 140.0f) fovDeg = 45.0f;
                float tanHalfV = (float)Math.Tan((fovDeg * (Math.PI / 180.0)) * 0.5);
                System.Drawing.Size res = Game.Resolution;
                float aspect = (res.Height > 0) ? ((float)res.Width / (float)res.Height) : (16.0f / 9.0f);

                frameCamForward = forward;
                frameCamRight = right;
                frameCamUp = up;
                frameCamTanHalfV = tanHalfV;
                frameCamTanHalfH = tanHalfV * aspect;
                frameCamValid = true;
            } catch {
                frameCamValid = false;
            }
        }

        private bool WorldToScreen(Vector3 worldPos, out float sx, out float sy, out float dist) {
            sx = 0.0f;
            sy = 0.0f;
            dist = 0.0f;
            if (!frameCamValid) return false;
            try {
                Vector3 rel = worldPos - frameCamPos;
                float depth = Vector3.Dot(rel, frameCamForward);
                if (depth <= 0.15f) return false;

                float xCam = Vector3.Dot(rel, frameCamRight);
                float yCam = Vector3.Dot(rel, frameCamUp);

                sx = 0.5f + (xCam / (depth * frameCamTanHalfH)) * 0.5f;
                sy = 0.5f - (yCam / (depth * frameCamTanHalfV)) * 0.5f;
                dist = depth;

                return sx >= -0.05f && sx <= 1.05f && sy >= -0.05f && sy <= 1.05f;
            } catch {
                return false;
            }
        }

        private void DrawGuardHud(GTA.GraphicsEventArgs e) {
            if (!showGuardHud || menuOpen || isCinematicActive) return;
            if (!hudGuardBottomRight && hideGuardHudForVehicleAim) return;
            if (activeGuards.Count == 0) return;

            EnsureGuardHudFont();
            e.Graphics.Scaling = FontScaling.ScreenUnits;

            if (selectedGuardIndex >= activeGuards.Count) selectedGuardIndex = -1;
            hudDrawnBoxes.Clear();

            int guardCount = activeGuards.Count;
            if (hudGuardBottomRight) {
                DrawGuardHudBottomRightPanel(e, guardCount);
            }

            // En modo apuntado desde vehiculo, ocultar etiquetas flotantes sobre la cabeza para no estorbar la mira.
            if (hideGuardHudForVehicleAim) return;

            // Info (o solo nombre en modo abajo-derecha) y dialogos flotantes encima de cada companero.
            for (int i = 0; i < guardCount; i++) {
                if (i >= activeGuards.Count) break;
                GuardEntry g = activeGuards[i];
                if (g == null || !g.HudAlive || g.HudSpawnGraceMs > 0.0) continue;

                bool inVeh = g.HudInVehicle;
                bool showVehHeadMode = inVeh && (vehSelectHeadHudMs > 0.0);

                // En modo identificacion dentro de vehiculo (o modo nombre-encima en vehiculo), proyectar el asiento exacto en espacio local del coche.
                Vector3 headPos;
                try {
                    if ((showVehHeadMode || (hudGuardBottomRight && inVeh)) && g.HudHeadValid && g.HudVehicle != null && g.HudVehicle.Exists()) {
                        Vector3 vp = g.HudVehicle.Position;
                        double rad = g.HudVehicle.Heading * (Math.PI / 180.0);
                        float fx = -(float)Math.Sin(rad);
                        float fy = (float)Math.Cos(rad);
                        float rx = (float)Math.Cos(rad);
                        float ry = (float)Math.Sin(rad);
                        Vector3 loc = g.HudHeadOffset;
                        headPos = new Vector3(
                            vp.X + (rx * loc.X) + (fx * loc.Y),
                            vp.Y + (ry * loc.X) + (fy * loc.Y),
                            vp.Z + loc.Z);
                    } else {
                        headPos = g.Ped.Position;
                        headPos.Z += showVehHeadMode ? 0.85f : (inVeh ? 0.85f : 1.05f);
                    }
                } catch {
                    continue;
                }

                float sx, sy, dist;
                if (!WorldToScreen(headPos, out sx, out sy, out dist)) continue;
                if (dist > guardHudMaxDistance) continue;

                int hp = (g.HudHealth > 0) ? g.HudHealth : Math.Max(0, g.Contact.Health);
                int maxHp = Math.Max(1, g.Contact.MaxHealth);
                bool wounded = IsGuardWounded(hp, maxHp);

                System.Drawing.Color headerColor = System.Drawing.Color.FromArgb(255, 110, 240, 110);
                if (g.Downed) headerColor = System.Drawing.Color.FromArgb(255, 255, 90, 80);
                else if (wounded) headerColor = System.Drawing.Color.FromArgb(255, 255, 220, 90);
                if (i == selectedGuardIndex && !g.Downed) headerColor = System.Drawing.Color.FromArgb(255, 110, 225, 255);

                // Modo temporal de identificacion en vehiculo (3.5s al pulsar Seleccionar) O modo "Abajo a la derecha" (solo nombre encima).
                if (showVehHeadMode || hudGuardBottomRight) {
                    bool isSel = (i == selectedGuardIndex);
                    bool hasDiag = !showVehHeadMode && !string.IsNullOrEmpty(g.FloatingDialogue) && g.FloatingDialogueMs > 0.0;
                    float tagW = hasDiag ? 0.30f : 0.18f;
                    float tagH = inVeh ? 0.0130f : 0.0145f;
                    float diagH = hasDiag ? (inVeh ? 0.0145f : 0.0180f) : 0.0f;
                    float boxH = (showVehHeadMode && isSel ? (tagH * 2.2f) : (tagH + 0.004f)) + diagH;
                    float tagTopY = sy - boxH;
                    float tagX = sx - (tagW * 0.5f);
                    System.Drawing.RectangleF tagBox = new System.Drawing.RectangleF(tagX, tagTopY, tagW, boxH);
                    for (int tries = 0; tries < 5; tries++) {
                        bool hit = false;
                        for (int bi = 0; bi < hudDrawnBoxes.Count; bi++) {
                            System.Drawing.RectangleF o = hudDrawnBoxes[bi];
                            bool hOv = Math.Abs((tagBox.X + tagBox.Width * 0.5f) - (o.X + o.Width * 0.5f)) < 0.08f;
                            bool vOv = (tagBox.Y < o.Y + o.Height) && (tagBox.Y + tagBox.Height > o.Y);
                            if (hOv && vOv) {
                                hit = true;
                                tagTopY = o.Y - boxH - 0.004f;
                                tagBox = new System.Drawing.RectangleF(tagX, tagTopY, tagW, boxH);
                                break;
                            }
                        }
                        if (!hit) break;
                    }
                    hudDrawnBoxes.Add(tagBox);

                    float drawY = tagTopY;
                    if (hasDiag) {
                        e.Graphics.DrawText("\"" + g.FloatingDialogue + "\"", new System.Drawing.RectangleF(tagX, drawY, tagW, diagH + 0.004f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(255, 255, 240, 120), inVeh ? guardHudFont : guardDialogueFont);
                        drawY += diagH;
                    }

                    if (showVehHeadMode && isSel) {
                        string selTag = "> " + g.Contact.Name + " <";
                        e.Graphics.DrawText(selTag, new System.Drawing.RectangleF(tagX, drawY, tagW, tagH + 0.004f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(255, 110, 235, 255), guardHudFont);
                        e.Graphics.DrawText("v", new System.Drawing.RectangleF(tagX, drawY + tagH, tagW, tagH + 0.003f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(255, 255, 235, 100), guardHudFont);
                    } else if (hudGuardBottomRight) {
                        string nameLabel = isSel ? ("> " + g.Contact.Name + " <") : g.Contact.Name;
                        e.Graphics.DrawText(nameLabel, new System.Drawing.RectangleF(tagX, drawY, tagW, tagH + 0.004f), TextAlignment.Center | TextAlignment.Top, headerColor, inVeh ? guardHudVehFont : guardHudFont);
                    } else {
                        e.Graphics.DrawText(g.Contact.Name, new System.Drawing.RectangleF(tagX, drawY, tagW, tagH + 0.003f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(230, 235, 235, 235), guardHudVehFont);
                    }
                    continue;
                }

                int armor = Math.Max(0, g.HudArmor);

                string ammoText = enableLimitedAmmo ? (Math.Max(0, g.Contact.Ammo).ToString() + "/" + GetMaxAmmoForWeapon(g.Contact.PrimaryWeapon).ToString()) : "inf";
                string status = g.Downed ? L("CAIDO", "DOWNED") : (wounded ? L("HERIDO", "WOUNDED") : "OK");
                if (g.IndividualHold && !g.Downed) status += "/HOLD";
                if (g.DrivingToWaypoint) status += "/WP";
                if (g.EscortState != EscortVehState.None) status += "/CAR";

                int lv = ClampInt(g.Contact.Level, 1, maxLevel);
                string sel = (i == selectedGuardIndex) ? "> " : "";
                string lvTag = enableLevels ? (" Lv." + lv) : "";
                string line1 = inVeh
                    ? (sel + g.Contact.Name + lvTag + " [" + status + "]")
                    : (sel + g.Contact.Name + lvTag + " (" + g.Contact.RoleName + ") [" + status + "]");
                string line2 = "HP " + hp + "/" + maxHp + "  " + L("CH ", "AR ") + armor + "/" + g.Contact.MaxArmor + "  " + L("Mun ", "Ammo ") + ammoText;
                string line3 = "";
                if (!inVeh) {
                    if (enableLevels) {
                        line3 = "XP " + ((lv >= maxLevel) ? "MAX" : (Math.Max(0, g.Contact.XP) + "/" + GetXpForNextLevel(lv)));
                    }
                    if (enableLoyalty) {
                        int loy = ClampInt(g.Contact.Loyalty, 0, 100);
                        string loyTag = L("Leal ", "Loy ") + loy + "%" + (loy >= loyaltyHighThreshold ? "*" : "");
                        line3 = (line3.Length > 0) ? (line3 + "  " + loyTag) : loyTag;
                    }
                    if (g.Contact.Kills > 0) {
                        string killTag = L("Bajas ", "Kills ") + g.Contact.Kills;
                        line3 = (line3.Length > 0) ? (line3 + "  " + killTag) : killTag;
                    }
                    if (g.Contact.Knockdowns > 0) {
                        string kdTag = L("Derrib ", "KO ") + g.Contact.Knockdowns;
                        line3 = (line3.Length > 0) ? (line3 + "  " + kdTag) : kdTag;
                    }
                }
                bool hasLine3 = line3.Length > 0;

                GTA.Font activeFont = inVeh ? guardHudVehFont : guardHudFont;
                float boxW = inVeh ? 0.24f : 0.34f;
                float lineH = inVeh ? 0.0110f : 0.0132f;
                float dialogueLineH = inVeh ? 0.0145f : 0.0185f;

                bool hasDialogue = !string.IsNullOrEmpty(g.FloatingDialogue) && g.FloatingDialogueMs > 0.0;
                int infoLines = 2 + (hasLine3 ? 1 : 0);
                float totalH = (infoLines * lineH) + (hasDialogue ? dialogueLineH : 0.0f);
                float topY = sy - totalH;
                float leftX = sx - (boxW * 0.5f);

                // Anti-solapamiento: si dos companeros (especialmente en vehiculo) se proyectan cerca en pantalla,
                // desplazar verticalmente la etiqueta para que nunca se monten una encima de otra.
                System.Drawing.RectangleF myBox = new System.Drawing.RectangleF(leftX, topY, boxW, totalH + 0.004f);
                for (int tries = 0; tries < 6; tries++) {
                    bool overlaps = false;
                    for (int bi = 0; bi < hudDrawnBoxes.Count; bi++) {
                        System.Drawing.RectangleF other = hudDrawnBoxes[bi];
                        bool horizOverlap = Math.Abs((myBox.X + myBox.Width * 0.5f) - (other.X + other.Width * 0.5f)) < ((myBox.Width + other.Width) * 0.36f);
                        bool vertOverlap = (myBox.Y < other.Y + other.Height) && (myBox.Y + myBox.Height > other.Y);
                        if (horizOverlap && vertOverlap) {
                            overlaps = true;
                            topY = other.Y - totalH - 0.006f;
                            myBox = new System.Drawing.RectangleF(leftX, topY, boxW, totalH + 0.004f);
                            break;
                        }
                    }
                    if (!overlaps) break;
                }
                hudDrawnBoxes.Add(myBox);

                float curY = topY;
                if (hasDialogue) {
                    e.Graphics.DrawText("\"" + g.FloatingDialogue + "\"", new System.Drawing.RectangleF(leftX, curY, boxW, dialogueLineH + 0.004f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(255, 255, 240, 120), inVeh ? guardHudFont : guardDialogueFont);
                    curY += dialogueLineH;
                }
                e.Graphics.DrawText(line1, new System.Drawing.RectangleF(leftX, curY, boxW, lineH + 0.003f), TextAlignment.Center | TextAlignment.Top, headerColor, activeFont);
                curY += lineH;
                e.Graphics.DrawText(line2, new System.Drawing.RectangleF(leftX, curY, boxW, lineH + 0.003f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.White, activeFont);
                curY += lineH;
                if (hasLine3) {
                    System.Drawing.Color line3Color = System.Drawing.Color.FromArgb(255, 165, 215, 255);
                    if (enableLoyalty && g.Contact.Loyalty < loyaltyLowThreshold) line3Color = System.Drawing.Color.FromArgb(255, 255, 150, 120);
                    e.Graphics.DrawText(line3, new System.Drawing.RectangleF(leftX, curY, boxW, lineH + 0.003f), TextAlignment.Center | TextAlignment.Top, line3Color, activeFont);
                }
            }
        }

        private void DrawGuardHudBottomRightPanel(GTA.GraphicsEventArgs e, int guardCount) {
            // Panel fijo abajo a la derecha (una ficha encima de otra, alineada a la derecha, sin rectangulos para cero parpadeo).
            float panelW = 0.36f;
            float leftX = 0.978f - panelW;
            float lineH = 0.0138f;
            float blockGap = 0.0085f;
            float bottomCursorY = 0.895f;

            for (int i = guardCount - 1; i >= 0; i--) {
                if (i >= activeGuards.Count) continue;
                GuardEntry g = activeGuards[i];
                if (g == null || !g.HudAlive) continue;

                int hp = (g.HudHealth > 0) ? g.HudHealth : Math.Max(0, g.Contact.Health);
                int maxHp = Math.Max(1, g.Contact.MaxHealth);
                int armor = Math.Max(0, g.HudArmor);

                string ammoText = enableLimitedAmmo ? (Math.Max(0, g.Contact.Ammo).ToString() + "/" + GetMaxAmmoForWeapon(g.Contact.PrimaryWeapon).ToString()) : "inf";
                bool wounded = IsGuardWounded(hp, maxHp);
                string status = g.Downed ? L("CAIDO", "DOWNED") : (wounded ? L("HERIDO", "WOUNDED") : "OK");
                if (g.IndividualHold && !g.Downed) status += "/HOLD";
                if (g.DrivingToWaypoint) status += "/WP";
                if (g.EscortState != EscortVehState.None) status += "/CAR";

                int lv = ClampInt(g.Contact.Level, 1, maxLevel);
                string sel = (i == selectedGuardIndex) ? "> " : "";
                string lvTag = enableLevels ? (" Lv." + lv) : "";
                string line1 = sel + g.Contact.Name + lvTag + " (" + g.Contact.RoleName + ") [" + status + "]";
                string line2 = "HP " + hp + "/" + maxHp + "  " + L("CH ", "AR ") + armor + "/" + g.Contact.MaxArmor + "  " + L("Mun ", "Ammo ") + ammoText;
                string line3 = "";
                if (enableLevels) {
                    line3 = "XP " + ((lv >= maxLevel) ? "MAX" : (Math.Max(0, g.Contact.XP) + "/" + GetXpForNextLevel(lv)));
                }
                if (enableLoyalty) {
                    int loy = ClampInt(g.Contact.Loyalty, 0, 100);
                    string loyTag = L("Leal ", "Loy ") + loy + "%" + (loy >= loyaltyHighThreshold ? "*" : "");
                    line3 = (line3.Length > 0) ? (line3 + "  " + loyTag) : loyTag;
                }
                if (g.Contact.Kills > 0) {
                    string killTag = L("Bajas ", "Kills ") + g.Contact.Kills;
                    line3 = (line3.Length > 0) ? (line3 + "  " + killTag) : killTag;
                }
                if (g.Contact.Knockdowns > 0) {
                    string kdTag = L("Derrib ", "KO ") + g.Contact.Knockdowns;
                    line3 = (line3.Length > 0) ? (line3 + "  " + kdTag) : kdTag;
                }
                bool hasLine3 = line3.Length > 0;

                float blockH = lineH * (hasLine3 ? 3 : 2);
                float topY = bottomCursorY - blockH;
                bottomCursorY = topY - blockGap;

                System.Drawing.Color headerColor = System.Drawing.Color.FromArgb(255, 110, 240, 110);
                if (g.Downed) headerColor = System.Drawing.Color.FromArgb(255, 255, 90, 80);
                else if (wounded) headerColor = System.Drawing.Color.FromArgb(255, 255, 220, 90);
                if (i == selectedGuardIndex && !g.Downed) headerColor = System.Drawing.Color.FromArgb(255, 110, 225, 255);

                float curY = topY;
                e.Graphics.DrawText(line1, new System.Drawing.RectangleF(leftX, curY, panelW, lineH + 0.003f), TextAlignment.Right | TextAlignment.Top, headerColor, guardHudFont);
                curY += lineH;
                e.Graphics.DrawText(line2, new System.Drawing.RectangleF(leftX, curY, panelW, lineH + 0.003f), TextAlignment.Right | TextAlignment.Top, System.Drawing.Color.White, guardHudFont);
                curY += lineH;
                if (hasLine3) {
                    System.Drawing.Color line3Color = System.Drawing.Color.FromArgb(255, 165, 215, 255);
                    if (enableLoyalty && g.Contact.Loyalty < loyaltyLowThreshold) line3Color = System.Drawing.Color.FromArgb(255, 255, 150, 120);
                    e.Graphics.DrawText(line3, new System.Drawing.RectangleF(leftX, curY, panelW, lineH + 0.003f), TextAlignment.Right | TextAlignment.Top, line3Color, guardHudFont);
                }
            }
        }

        private string TruncateMenuText(string text, int maxChars) {
            if (string.IsNullOrEmpty(text)) return "";
            if (maxChars < 4 || text.Length <= maxChars) return text;
            return text.Substring(0, maxChars - 3) + "...";
        }

        private string BuildMenuStatusLine() {
            int reserveCount = GetReserveContacts().Count;
            int incapCount = 0;
            List<GuardContact> res = GetReserveContacts();
            for (int i = 0; i < res.Count; i++) { if (IsIncapacitated(res[i])) incapCount++; }
            int kits = 0;
            int medics = 0;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardContact c = activeGuards[i].Contact;
                if (CanDoMedical(c)) { medics++; kits += Math.Max(0, c.Medkits); }
            }
            string money = "0";
            try { money = Player.Money.ToString(); } catch { }
            string selName = "-";
            GuardEntry sel = GetSelectedGuard();
            if (sel != null) selName = sel.Contact.Name;
            return "$" + money + " | " + L("Activos ", "Active ") + activeGuards.Count + "/" + maxGuards + " | " + L("Reserva ", "Reserve ") + reserveCount + " (Incap " + incapCount + ") | " + L("Tactica ", "Tactic ") + GetTacticLabel(currentTactic) + " | Sel " + selName + " | Kits " + kits;
        }

        private void OnPerFrameDrawing(object sender, GTA.GraphicsEventArgs e) {
            try {
                if (isGamePaused || !isPlayerReady) return;

                bool needWorldHud = !menuOpen && !isCinematicActive
                    && ((showGuardHud && activeGuards.Count > 0) || anyFixerSpawned || (activeContract != null && (activeContract.WaitingLootPickup || (activeContract.EncounterSpawned && activeContract.BuyerPed != null))));
                if (needWorldHud) {
                    BeginFrameCameraCache();
                } else {
                    frameCamValid = false;
                }

                if (showGuardHud && activeGuards.Count > 0) DrawGuardHud(e);
                if (anyFixerSpawned) DrawFixerHud(e);
                if (activeContract != null) DrawContractHud(e);

                if (!menuOpen) return;
                MenuEntry[] snap = menuEntriesSnapshot;
                if (snap == null || snap.Length <= 0) return;
                int selIdx = menuSelectedIndex;
                if (selIdx < 0 || selIdx >= snap.Length) selIdx = 0;

                EnsureMenuFonts();
                e.Graphics.Scaling = FontScaling.ScreenUnits;

                float panelX = MenuPanelX;
                float panelY = MenuPanelY;
                float panelW = MenuPanelW;
                float panelH = MenuPanelH;
                System.Drawing.RectangleF panel = new System.Drawing.RectangleF(panelX, panelY, panelW, panelH);

                float innerX = panelX + MenuPadX;
                float innerW = panelW - (MenuPadX * 2.0f);

                string title = "PAID BODYGUARDS";
                if (menuView == "agenda") title = L("PAID BODYGUARDS - AGENDA", "PAID BODYGUARDS - ROSTER");
                else if (menuView == "agenda_slots") title = L("PAID BODYGUARDS - RANURAS DE GUARDADO", "PAID BODYGUARDS - SAVE SLOTS");
                else if (menuView == "acciones") title = L("PAID BODYGUARDS - ORDENES Y COMBATE", "PAID BODYGUARDS - ORDERS & COMBAT");
                else if (menuView == "vehiculos") title = L("PAID BODYGUARDS - VEHICULOS", "PAID BODYGUARDS - VEHICLES");
                else if (menuView == "ajustes") title = L("PAID BODYGUARDS - AJUSTES DEL MOD", "PAID BODYGUARDS - MOD SETTINGS");
                else if (menuView == "updates") title = L("PAID BODYGUARDS - ACTUALIZACIONES", "PAID BODYGUARDS - UPDATES");
                else if (menuView == "info") title = L("PAID BODYGUARDS - INFO Y CONTROLES", "PAID BODYGUARDS - INFO & CONTROLS");
                else if (menuView == "caidos") title = L("PAID BODYGUARDS - CAIDOS EN COMBATE", "PAID BODYGUARDS - FALLEN MEMORIAL");
                else if (menuView == "fixer_main") title = L("RECLUTADOR - ", "RECRUITER - ") + (activeFixerZone != null ? activeFixerZone.FixerName.ToUpperInvariant() : L("CONTACTO", "CONTACT"));
                else if (menuView == "fixer_hire") title = L("RECLUTADOR - CONTRATAR PERSONAL", "RECRUITER - HIRE CREW");
                else if (menuView == "fixer_skin") title = L("RECLUTADOR - ELEGIR APARIENCIA", "RECRUITER - CHOOSE APPEARANCE");
                else if (menuView == "fixer_supplies") title = L("RECLUTADOR - SUMINISTROS", "RECRUITER - SUPPLIES");
                else if (menuView == "fixer_contracts") title = L("RECLUTADOR - ENCARGOS Y CONTRATOS", "RECRUITER - CONTRACTS & JOBS");
                else if (menuView == "fixer_guard_weapons") {
                    string gName = (fixerSupplyGuardIndex >= 0 && fixerSupplyGuardIndex < activeGuards.Count) ? activeGuards[fixerSupplyGuardIndex].Contact.Name.ToUpperInvariant() : L("GUARDIA", "GUARD");
                    title = L("RECLUTADOR - ARMAS PARA ", "RECRUITER - WEAPONS FOR ") + gName;
                }
                else if (menuView == "equipo") title = L("PAID BODYGUARDS - EQUIPO", "PAID BODYGUARDS - SQUAD");
                else if (menuView == "guard_actions") {
                    title = L("PAID BODYGUARDS - ORDEN INDIVIDUAL", "PAID BODYGUARDS - GUARD ORDERS");
                    try {
                        if (menuSelectedGuardIndex >= 0 && menuSelectedGuardIndex < activeGuards.Count) {
                            title += " > " + activeGuards[menuSelectedGuardIndex].Contact.Name;
                        }
                    } catch { }
                }
                else if (menuView == "arsenal") title = L("PAID BODYGUARDS - ARSENAL", "PAID BODYGUARDS - LOADOUT");
                else if (menuView == "controles") title = L("PAID BODYGUARDS - CONTROLES", "PAID BODYGUARDS - CONTROLS");
                else if (menuView == "estado") title = L("PAID BODYGUARDS - RESUMEN", "PAID BODYGUARDS - SUMMARY");
                e.Graphics.DrawText(title, new System.Drawing.RectangleF(innerX, panelY + MenuTitleY, innerW, MenuTitleH), TextAlignment.Left | TextAlignment.VerticalCenter, menuTitleFont);

                string status = string.IsNullOrEmpty(cachedMenuStatusLine) ? "" : cachedMenuStatusLine;
                e.Graphics.DrawText(status, new System.Drawing.RectangleF(innerX, panelY + MenuStatusY, innerW, MenuStatusH), TextAlignment.Left | TextAlignment.VerticalCenter, menuHintFont);

                string help = L("Arriba/Abajo mover (1-9 salta)  |  Enter seleccionar  |  Esc/Back volver  |  F10 cerrar", "Up/Down move (1-9 jump)  |  Enter select  |  Esc/Back return  |  F10 close");
                if (menuView == "agenda") help = L("Arriba/Abajo mover  |  Enter llamar  |  Supr borrar  |  Esc/Back volver  |  F10 cerrar", "Up/Down move  |  Enter call  |  Del remove  |  Esc/Back return  |  F10 close");
                else if (menuView == "caidos") help = L("Arriba/Abajo mover  |  Supr borrar registro  |  Esc/Back volver  |  F10 cerrar", "Up/Down move  |  Del remove entry  |  Esc/Back return  |  F10 close");
                else if (menuView == "fixer_hire") help = L("Arriba/Abajo rol  |  Enter elegir apariencia/skin  |  Esc volver", "Up/Down role  |  Enter choose skin  |  Esc back");
                else if (menuView == "fixer_skin") help = L("Arriba/Abajo skin  |  Enter contratar con esta skin  |  Esc volver", "Up/Down skin  |  Enter hire with this skin  |  Esc back");
                else if (menuView == "fixer_guard_weapons") help = L("Arriba/Abajo arma  |  Enter comprar para este companero  |  Esc volver", "Up/Down weapon  |  Enter buy for this guard  |  Esc back");
                e.Graphics.DrawText(help, new System.Drawing.RectangleF(innerX, panelY + MenuHelpY, innerW, MenuHelpH), TextAlignment.Left | TextAlignment.VerticalCenter, menuHintFont);

                float listX = innerX;
                float listY = panelY + MenuListY;
                float listW = MenuListW;
                float rowH = MenuRowH;
                int maxVisible = MenuMaxVisibleRows;
                int total = snap.Length;
                if (total < maxVisible) maxVisible = total;

                int start = 0;
                if (total > maxVisible) {
                    start = selIdx - (maxVisible / 2);
                    int maxStart = total - maxVisible;
                    if (start < 0) start = 0;
                    if (start > maxStart) start = maxStart;
                }

                for (int i = 0; i < maxVisible; i++) {
                    int idx = start + i;
                    if (idx < 0 || idx >= total) break;
                    MenuEntry entry = snap[idx];
                    bool selected = (idx == selIdx);
                    System.Drawing.RectangleF row = new System.Drawing.RectangleF(listX, listY + (i * rowH), listW, rowH);
                    string prefix = selected ? "> " : "  ";
                    string label = prefix + TruncateMenuText(entry.Label ?? "", 34);
                    System.Drawing.Color color = entry.LabelColor;
                    if (selected && entry.RequiresConfirm && confirmPendingIndex == idx) {
                        color = System.Drawing.Color.Orange;
                        label = prefix + L("CONFIRMAR: ", "CONFIRM: ") + TruncateMenuText(entry.Label ?? "", 24);
                    }
                    e.Graphics.DrawText(label, row, TextAlignment.Left | TextAlignment.VerticalCenter, color, menuBodyFont);
                }

                float infoX = listX + listW + MenuInfoGapX;
                float infoY = listY;
                float infoW = innerW - listW - MenuInfoGapX;
                float infoH = panelH - MenuInfoBottom;

                MenuEntry selectedEntry = snap[selIdx];
                string header = (selectedEntry.Label ?? "") + "  [" + (selIdx + 1) + "/" + total + "]";
                string infoText = header + "\n\n" + (selectedEntry.Info ?? "");
                if (selectedEntry.IsAction) infoText += L("\n\nEnter: ejecutar", "\n\nEnter: execute");
                if (selectedEntry.RequiresConfirm) {
                    infoText += (confirmPendingIndex == selIdx) ? L("\n\nEnter de nuevo para CONFIRMAR (Esc cancela).", "\n\nPress Enter again to CONFIRM (Esc cancels).") : L("\n\nRequiere confirmacion.", "\n\nRequires confirmation.");
                }
                e.Graphics.DrawText(infoText, new System.Drawing.RectangleF(infoX, infoY, infoW, infoH), TextAlignment.Left | TextAlignment.Top, menuInfoFont);

                if (total > maxVisible) {
                    string scrollText = L("Mostrando ", "Showing ") + (start + 1) + "-" + (start + maxVisible) + L(" de ", " of ") + total;
                    e.Graphics.DrawText(scrollText, new System.Drawing.RectangleF(listX, panelY + panelH - 0.04f, listW, MenuScrollH), TextAlignment.Left | TextAlignment.VerticalCenter, menuHintFont);
                }
            } catch {
                // No romper el render del juego por un error de dibujo del menu.
            }
        }


        private void DrawFixerHud(GTA.GraphicsEventArgs e) {
            if (menuOpen || isCinematicActive) return;
            if (fixerZones.Count == 0) return;

            EnsureGuardHudFont();
            e.Graphics.Scaling = FontScaling.ScreenUnits;
            float boxW = 0.42f;
            float lineH = 0.0145f;

            for (int i = 0; i < fixerZones.Count; i++) {
                FixerZone z = fixerZones[i];
                if (!z.Spawned || z.HudGraceMs > 0.0 || !z.CachedHudValid) continue;
                Vector3 pos = z.CachedHudPos;

                float sx, sy, dist;
                if (!WorldToScreen(pos, out sx, out sy, out dist)) continue;
                if (dist > 22.0f) continue;

                bool inRange = dist <= 3.8f;
                bool hasDialogue = !string.IsNullOrEmpty(z.FloatingDialogue) && z.FloatingDialogueMs > 0.0;
                string l1 = L("[RECLUTADOR] ", "[RECRUITER] ") + z.FixerName;
                string l2 = z.Subtitle;
                string l3 = inRange ? (L("Pulsa [", "Press [") + keyInteractFixer + L("] para hablar", "] to talk")) : L("Acercate para contratar o comprar", "Get closer to hire, buy gear, or take jobs");

                float topY = sy - ((hasDialogue ? 4.2f : 3.0f) * lineH);
                float leftX = sx - (boxW * 0.5f);
                float curY = topY;
                if (hasDialogue) {
                    e.Graphics.DrawText("\"" + z.FloatingDialogue + "\"", new System.Drawing.RectangleF(leftX, curY, boxW, 0.020f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(255, 255, 245, 130), guardDialogueFont);
                    curY += 0.019f;
                }
                e.Graphics.DrawText(l1, new System.Drawing.RectangleF(leftX, curY, boxW, lineH + 0.004f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(255, 255, 215, 80), guardDialogueFont);
                e.Graphics.DrawText(l2, new System.Drawing.RectangleF(leftX, curY + lineH + 0.003f, boxW, lineH + 0.003f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.White, guardHudFont);
                System.Drawing.Color promptCol = inRange ? System.Drawing.Color.FromArgb(255, 110, 255, 130) : System.Drawing.Color.FromArgb(255, 190, 190, 190);
                e.Graphics.DrawText(l3, new System.Drawing.RectangleF(leftX, curY + (2.0f * lineH) + 0.003f, boxW, lineH + 0.003f), TextAlignment.Center | TextAlignment.Top, promptCol, guardHudFont);
            }
        }


        private void DrawContractHud(GTA.GraphicsEventArgs e) {
            if (activeContract == null || menuOpen || isCinematicActive) return;
            ActiveContract c = activeContract;

            EnsureGuardHudFont();
            e.Graphics.Scaling = FontScaling.ScreenUnits;

            // Banner discreto arriba-centro (solo valores cacheados en OnTick, cero llamadas nativas mutantes en PerFrameDrawing).
            string header;
            if (c.Type == ContractType.ConvoyIntercept) {
                if (c.ConvoyStopped) {
                    header = L("CONVOY DETENIDO: Elimina a los rivales (" + c.CachedAliveEnemies + ") | $" + c.Reward, "CONVOY STOPPED: Eliminate hostiles (" + c.CachedAliveEnemies + ") | $" + c.Reward);
                } else if (c.ConvoyTruckFleeing) {
                    header = L("CONVOY HUYENDO: Deten el " + c.TargetVehicleLabel + " (" + c.CachedDistMeters + "m) y acaba con escoltas (" + c.CachedAliveEnemies + ") | $" + c.Reward, "CONVOY FLEEING: Stop the " + c.TargetVehicleLabel + " (" + c.CachedDistMeters + "m) & clear escorts (" + c.CachedAliveEnemies + ") | $" + c.Reward);
                } else {
                    header = L("CONVOY: Intercepta y elimina a los ocupantes (" + c.CachedAliveEnemies + " rivales | " + c.CachedDistMeters + "m) | $" + c.Reward, "CONVOY: Intercept & eliminate occupants (" + c.CachedAliveEnemies + " hostiles | " + c.CachedDistMeters + "m) | $" + c.Reward);
                }
            } else if (c.Type == ContractType.VehicleTheft) {
                if (c.VehicleStolen) {
                    header = L("ROBO: Entrega " + c.TargetVehicleLabel + " (" + c.CachedDistMeters + "m) | Estado: " + c.CachedVehicleHealthPct + "% | $" + c.Reward, "THEFT: Deliver " + c.TargetVehicleLabel + " (" + c.CachedDistMeters + "m) | Cond: " + c.CachedVehicleHealthPct + "% | $" + c.Reward);
                } else if (c.EncounterSpawned) {
                    header = L("ROBO: Toma el " + c.TargetVehicleLabel + " en " + c.LocationLabel + " | Guardias: " + c.CachedAliveEnemies + " | Estado: " + c.CachedVehicleHealthPct + "%", "THEFT: Steal the " + c.TargetVehicleLabel + " at " + c.LocationLabel + " | Guards: " + c.CachedAliveEnemies + " | Cond: " + c.CachedVehicleHealthPct + "%");
                } else {
                    header = L("ROBO: Ve por el " + c.TargetVehicleLabel + " a " + c.LocationLabel + " (" + c.CachedDistMeters + "m) | $" + c.Reward, "THEFT: Go steal the " + c.TargetVehicleLabel + " at " + c.LocationLabel + " (" + c.CachedDistMeters + "m) | $" + c.Reward);
                }
            } else if (c.WaitingLootPickup) {
                header = L("BOTIN LISTO: Recogelo en " + c.LocationLabel + " (" + c.CachedDistMeters + "m) con [" + keyInteractFixer + "] | $" + c.Reward, "LOOT READY: Pick it up at " + c.LocationLabel + " (" + c.CachedDistMeters + "m) with [" + keyInteractFixer + "] | $" + c.Reward);
            } else if (c.Type == ContractType.VipEscort) {
                header = c.VipBoarded
                    ? L("ESCOLTA VIP: Lleva al VIP a " + c.LocationLabel + " (" + c.CachedDistMeters + "m) | $" + c.Reward, "VIP ESCORT: Drive VIP to " + c.LocationLabel + " (" + c.CachedDistMeters + "m) | $" + c.Reward)
                    : L("ESCOLTA VIP: Sube al VIP a un coche | Destino: " + c.LocationLabel + " | $" + c.Reward, "VIP ESCORT: Get VIP into a car | Drop-off: " + c.LocationLabel + " | $" + c.Reward);
            } else if (c.Type == ContractType.DefendCargo) {
                if (!c.DefendStarted) {
                    header = L("DEFENSA: Ve al cargamento en " + c.LocationLabel + " (" + c.CachedDistMeters + "m) | $" + c.Reward, "DEFEND: Go to cargo at " + c.LocationLabel + " (" + c.CachedDistMeters + "m) | $" + c.Reward);
                } else {
                    int dSecs = (int)Math.Max(0, Math.Ceiling(c.DefendRemainingMs / 1000.0));
                    string dTime = (dSecs / 60).ToString("00") + ":" + (dSecs % 60).ToString("00");
                    header = L("DEFENSA: Aguanta " + dTime + " | Oleada " + c.DefendWavesSpawned + "/3 | Rivales: " + c.CachedAliveEnemies, "DEFEND: Hold " + dTime + " | Wave " + c.DefendWavesSpawned + "/3 | Hostiles: " + c.CachedAliveEnemies);
                }
            } else if (c.Type == ContractType.Delivery) {
                int secs = (int)Math.Max(0, Math.Ceiling(c.RemainingMs / 1000.0));
                string timeStr = (secs / 60).ToString("00") + ":" + (secs % 60).ToString("00");
                if (c.EncounterSpawned && (c.Twist == DeliveryTwist.Ambush || c.DealBlown)) {
                    header = L("ENCARGO: EMBOSCADA en " + c.LocationLabel + " | Rivales: " + c.CachedAliveEnemies + " | " + timeStr, "JOB: AMBUSH at " + c.LocationLabel + " | Hostiles: " + c.CachedAliveEnemies + " | " + timeStr);
                } else {
                    header = L("ENCARGO: Entrega en " + c.LocationLabel + " (" + c.CachedDistMeters + "m) | $" + c.Reward + " | " + timeStr, "JOB: Delivery at " + c.LocationLabel + " (" + c.CachedDistMeters + "m) | $" + c.Reward + " | " + timeStr);
                }
            } else {
                if (c.EncounterSpawned) {
                    string bossTag = c.BossFleeing ? L(" [LIDER HUYENDO!]", " [BOSS FLEEING!]") : "";
                    header = L("ASALTO: " + c.LocationLabel + " | Rivales: " + c.CachedAliveEnemies + bossTag + " | $" + c.Reward, "ASSAULT: " + c.LocationLabel + " | Hostiles: " + c.CachedAliveEnemies + bossTag + " | $" + c.Reward);
                } else {
                    header = L("ASALTO: " + c.LocationLabel + " (" + c.CachedDistMeters + "m) | $" + c.Reward, "ASSAULT: " + c.LocationLabel + " (" + c.CachedDistMeters + "m) | $" + c.Reward);
                }
            }

            e.Graphics.DrawText(header, new System.Drawing.RectangleF(0.15f, 0.025f, 0.70f, 0.024f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(255, 255, 230, 110), guardDialogueFont);

            // Etiqueta flotante para saquear el convoy en la parte trasera del camion.
            if (c.Type == ContractType.ConvoyIntercept && c.ConvoyLootReady && frameCamValid) {
                Vector3 cPos = c.CachedConvoyLootPos;
                cPos.Z += 0.65f;
                float sx, sy, dist;
                if (WorldToScreen(cPos, out sx, out sy, out dist) && dist <= 28.0f) {
                    bool inRange = dist <= 4.5f;
                    float boxW = 0.38f;
                    float leftX = sx - (boxW * 0.5f);
                    e.Graphics.DrawText(L("[SAQUEAR CONVOY]", "[LOOT CONVOY]"), new System.Drawing.RectangleF(leftX, sy - 0.036f, boxW, 0.018f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(255, 110, 255, 140), guardDialogueFont);
                    string prompt = inRange ? (L("Pulsa [", "Press [") + keyInteractFixer + L("] para saquear $" + c.Reward, "] to loot $" + c.Reward)) : L("Acercate a la parte trasera", "Go to the rear of the truck");
                    e.Graphics.DrawText(prompt, new System.Drawing.RectangleF(leftX, sy - 0.017f, boxW, 0.016f), TextAlignment.Center | TextAlignment.Top, inRange ? System.Drawing.Color.FromArgb(255, 140, 255, 160) : System.Drawing.Color.White, guardHudFont);
                }
                return;
            }

            // Etiqueta flotante en el punto de entrega del vehiculo robado.
            if (c.Type == ContractType.VehicleTheft && c.VehicleStolen && c.CachedDistMeters <= 28 && frameCamValid) {
                Vector3 dPos = c.DropoffPos;
                dPos.Z += 1.3f;
                float sx, sy, dist;
                if (WorldToScreen(dPos, out sx, out sy, out dist) && dist <= 28.0f) {
                    bool inRange = dist <= 12.0f;
                    float boxW = 0.38f;
                    float leftX = sx - (boxW * 0.5f);
                    e.Graphics.DrawText(L("[ENTREGA DE VEHICULO]", "[VEHICLE DROP-OFF]"), new System.Drawing.RectangleF(leftX, sy - 0.036f, boxW, 0.018f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(255, 255, 225, 100), guardDialogueFont);
                    string prompt = inRange ? (L("Detente y baja o pulsa [", "Stop & exit or press [") + keyInteractFixer + L("] para entregar", "] to deliver")) : L("Estaciona el coche aqui", "Park the vehicle here");
                    e.Graphics.DrawText(prompt, new System.Drawing.RectangleF(leftX, sy - 0.017f, boxW, 0.016f), TextAlignment.Center | TextAlignment.Top, inRange ? System.Drawing.Color.FromArgb(255, 140, 255, 160) : System.Drawing.Color.White, guardHudFont);
                }
                return;
            }

            // Etiqueta flotante sobre el botin fisico.
            if (c.WaitingLootPickup && frameCamValid) {
                Vector3 lPos = c.CachedLootPos;
                lPos.Z += 0.75f;
                float sx, sy, dist;
                if (WorldToScreen(lPos, out sx, out sy, out dist) && dist <= 25.0f) {
                    bool inRange = dist <= 3.8f;
                    float boxW = 0.36f;
                    float leftX = sx - (boxW * 0.5f);
                    e.Graphics.DrawText(L("[BOTIN DEL ENCARGO]", "[CONTRACT LOOT]"), new System.Drawing.RectangleF(leftX, sy - 0.036f, boxW, 0.018f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(255, 110, 255, 140), guardDialogueFont);
                    string prompt = inRange ? (L("Pulsa [", "Press [") + keyInteractFixer + L("] para recoger $" + c.Reward, "] to grab $" + c.Reward)) : L("Acercate para recoger el botin", "Get closer to pick up loot");
                    e.Graphics.DrawText(prompt, new System.Drawing.RectangleF(leftX, sy - 0.017f, boxW, 0.016f), TextAlignment.Center | TextAlignment.Top, inRange ? System.Drawing.Color.FromArgb(255, 140, 255, 160) : System.Drawing.Color.White, guardHudFont);
                }
                return;
            }

            // Etiqueta flotante encima del contacto comprador en entregas (usa posicion cacheada en OnTick).
            if (c.Type == ContractType.Delivery && c.EncounterSpawned && c.Twist != DeliveryTwist.Ambush && !c.DealBlown && c.HudGraceMs <= 0.0 && c.CachedBuyerValid) {
                Vector3 pos = c.CachedBuyerPos;
                float sx, sy, dist;
                if (WorldToScreen(pos, out sx, out sy, out dist) && dist <= 25.0f) {
                    bool inRange = dist <= 4.2f;
                    float boxW = 0.36f;
                    float leftX = sx - (boxW * 0.5f);
                    e.Graphics.DrawText(L("[CONTACTO DE ENTREGA]", "[DELIVERY CONTACT]"), new System.Drawing.RectangleF(leftX, sy - 0.036f, boxW, 0.018f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(255, 255, 225, 100), guardDialogueFont);
                    string prompt = inRange ? (L("Pulsa [", "Press [") + keyInteractFixer + L("] para entregar paquete", "] to hand over package")) : L("Acercate sin apuntar para entregar", "Approach calmly to hand over package");
                    System.Drawing.Color col = inRange ? System.Drawing.Color.FromArgb(255, 110, 255, 130) : System.Drawing.Color.White;
                    e.Graphics.DrawText(prompt, new System.Drawing.RectangleF(leftX, sy - 0.017f, boxW, 0.016f), TextAlignment.Center | TextAlignment.Top, col, guardHudFont);
                }
            }
        }


    }
}
