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
                menuTitleFont.Effect = FontEffect.Edge;
                menuTitleFont.EffectSize = 1;
                menuTitleFont.EffectColor = System.Drawing.Color.Black;
            }
            if (menuBodyFont == null) {
                menuBodyFont = new GTA.Font(0.026f, FontScaling.ScreenUnits);
                menuBodyFont.Effect = FontEffect.Edge;
                menuBodyFont.EffectSize = 1;
                menuBodyFont.EffectColor = System.Drawing.Color.Black;
            }
            if (menuHintFont == null) {
                menuHintFont = new GTA.Font(0.021f, FontScaling.ScreenUnits);
                menuHintFont.Effect = FontEffect.Edge;
                menuHintFont.EffectSize = 1;
                menuHintFont.EffectColor = System.Drawing.Color.Black;
            }
            if (menuInfoFont == null) {
                menuInfoFont = new GTA.Font(0.022f, FontScaling.ScreenUnits);
                menuInfoFont.Effect = FontEffect.Edge;
                menuInfoFont.EffectSize = 1;
                menuInfoFont.EffectColor = System.Drawing.Color.Black;
            }
            if (menuCardTitleFont == null) {
                menuCardTitleFont = new GTA.Font(0.030f, FontScaling.ScreenUnits);
                menuCardTitleFont.Effect = FontEffect.Edge;
                menuCardTitleFont.EffectSize = 1;
                menuCardTitleFont.EffectColor = System.Drawing.Color.Black;
            }
            if (menuCardSmallFont == null) {
                menuCardSmallFont = new GTA.Font(0.0185f, FontScaling.ScreenUnits);
                menuCardSmallFont.Effect = FontEffect.Edge;
                menuCardSmallFont.EffectSize = 1;
                menuCardSmallFont.EffectColor = System.Drawing.Color.Black;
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
                        float fx, fy;
                        HeadingToForward2D(g.HudVehicle.Heading, out fx, out fy);
                        float rx = fy;
                        float ry = -fx;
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
            List<GuardContact> res = GetReserveContacts();
            int reserveCount = res.Count;
            int incapCount = 0;
            for (int i = 0; i < res.Count; i++) { if (IsIncapacitated(res[i])) incapCount++; }
            int kits = 0;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardContact c = activeGuards[i].Contact;
                if (CanDoMedical(c)) kits += Math.Max(0, c.Medkits);
            }
            string money = "0";
            try {
                int m = Player.Money;
                cachedMenuPlayerMoney = m;
                money = m.ToString();
            } catch { }
            string selName = "-";
            if (selectedGuardIndex >= 0 && selectedGuardIndex < activeGuards.Count && activeGuards[selectedGuardIndex] != null && activeGuards[selectedGuardIndex].Contact != null) {
                selName = activeGuards[selectedGuardIndex].Contact.Name;
            }
            return "$" + money + " | " + L("Activos ", "Active ") + activeGuards.Count + "/" + maxGuards + " | " + L("Reserva ", "Reserve ") + reserveCount + " (Incap " + incapCount + ") | " + L("Tactica ", "Tactic ") + GetTacticLabel(currentTactic) + " | Sel " + selName + " | Kits " + kits;
        }

        private void OnPerFrameDrawing(object sender, GTA.GraphicsEventArgs e) {
            try {
                if (isGamePaused || !isPlayerReady) return;

                bool needWorldHud = !menuOpen && !isCinematicActive
                    && ((showGuardHud && activeGuards.Count > 0)
                        || anyFixerSpawned
                        || (externalDeliveryDialogueMs > 0.0 && cachedExtDeliveryValid)
                        || (activeContract != null && (activeContract.WaitingLootPickup || (activeContract.EncounterSpawned && activeContract.BuyerPed != null))));
                if (needWorldHud) {
                    BeginFrameCameraCache();
                } else {
                    frameCamValid = false;
                }

                if (showGuardHud && activeGuards.Count > 0) DrawGuardHud(e);
                if (anyFixerSpawned) DrawFixerHud(e);
                if (externalDeliveryDialogueMs > 0.0 && cachedExtDeliveryValid) DrawExternalDeliveryHud(e);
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

                string title = GetMenuTitleForCurrentView();
                bool isDealership = (menuView == "fixer_vehicles");
                bool isGuardShowroom = (menuView == "fixer_hire" || menuView == "fixer_skin_group" || menuView == "fixer_skin");
                System.Drawing.Color titleColor = System.Drawing.Color.FromArgb(255, 255, 228, 115);
                e.Graphics.DrawText(title, new System.Drawing.RectangleF(innerX, panelY + MenuTitleY, innerW, MenuTitleH), TextAlignment.Left | TextAlignment.VerticalCenter, titleColor, menuTitleFont);

                string status = string.IsNullOrEmpty(cachedMenuStatusLine) ? "" : cachedMenuStatusLine;
                System.Drawing.Color statusColor = System.Drawing.Color.FromArgb(255, 225, 236, 248);
                e.Graphics.DrawText(status, new System.Drawing.RectangleF(innerX, panelY + MenuStatusY, innerW, MenuStatusH), TextAlignment.Left | TextAlignment.VerticalCenter, statusColor, menuHintFont);

                string help = GetMenuHelpForCurrentView();
                System.Drawing.Color helpColor = System.Drawing.Color.FromArgb(255, 155, 222, 255);
                e.Graphics.DrawText(help, new System.Drawing.RectangleF(innerX, panelY + MenuHelpY, innerW, MenuHelpH), TextAlignment.Left | TextAlignment.VerticalCenter, helpColor, menuHintFont);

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
                    } else if (selected && isDealership) {
                        if (idx == 0) color = System.Drawing.Color.FromArgb(255, 145, 225, 255);
                        else if (idx >= 2) {
                            bool isOwnedRow = (color.G > 240 && color.R < 160);
                            color = isOwnedRow ? System.Drawing.Color.FromArgb(255, 130, 255, 165) : System.Drawing.Color.FromArgb(255, 255, 232, 110);
                        }
                    } else if (selected && isGuardShowroom) {
                        if (idx == 0) color = System.Drawing.Color.FromArgb(255, 145, 225, 255);
                        else if (menuView == "fixer_hire" && fixerHireCart.Count > 0 && idx == 1) color = System.Drawing.Color.FromArgb(255, 120, 255, 150);
                        else if (menuView == "fixer_hire" && fixerHireCart.Count > 0 && idx == 2) color = System.Drawing.Color.FromArgb(255, 255, 185, 120);
                        else color = System.Drawing.Color.FromArgb(255, 255, 232, 110);
                    } else if (selected) {
                        string rawLbl = entry.Label ?? "";
                        if (rawLbl.StartsWith("< ")) {
                            color = System.Drawing.Color.FromArgb(255, 145, 225, 255);
                        } else {
                            // Resaltar la fila activa en dorado brillante (conservando rojo/verde fuerte si tiene estado critico).
                            bool strongGreen = (color.G >= 235 && color.R <= 170 && color.B <= 190);
                            bool strongRed = (color.R >= 240 && color.G <= 150 && color.B <= 150);
                            if (!strongGreen && !strongRed) {
                                color = System.Drawing.Color.FromArgb(255, 255, 232, 110);
                            }
                        }
                    }
                    e.Graphics.DrawText(label, row, TextAlignment.Left | TextAlignment.VerticalCenter, color, menuBodyFont);
                }

                float infoX = listX + listW + MenuInfoGapX;
                float infoY = listY;
                float infoW = innerW - listW - MenuInfoGapX;
                float infoH = panelH - MenuInfoBottom;

                MenuEntry selectedEntry = snap[selIdx];
                if (isDealership && DrawFixerVehicleRightPanel(e, infoX, infoY, infoW, selectedEntry, selIdx)) {
                    // Tarjeta decorada y coloreada dibujada para el concesionario 3D.
                } else if (isGuardShowroom && DrawFixerGuardRightPanel(e, infoX, infoY, infoW, selectedEntry, selIdx)) {
                    // Tarjeta decorada y coloreada dibujada para el reclutamiento 3D.
                } else {
                    DrawStyledMenuInfoPanel(e, infoX, infoY, infoW, infoH, selectedEntry, selIdx, total);
                }

                if (total > maxVisible) {
                    string scrollText = L("Mostrando ", "Showing ") + (start + 1) + "-" + (start + maxVisible) + L(" de ", " of ") + total;
                    e.Graphics.DrawText(scrollText, new System.Drawing.RectangleF(listX, panelY + panelH - 0.04f, listW, MenuScrollH), TextAlignment.Left | TextAlignment.VerticalCenter, System.Drawing.Color.FromArgb(255, 155, 215, 245), menuHintFont);
                }
            } catch {
                // No romper el render del juego por un error de dibujo del menu.
            }
        }

        private string GetMenuTitleForCurrentView() {
            if (menuView == "agenda") return L("PAID BODYGUARDS - AGENDA", "PAID BODYGUARDS - ROSTER");
            if (menuView == "agenda_slots") return L("PAID BODYGUARDS - RANURAS DE GUARDADO", "PAID BODYGUARDS - SAVE SLOTS");
            if (menuView == "acciones") return L("PAID BODYGUARDS - ORDENES Y COMBATE", "PAID BODYGUARDS - ORDERS & COMBAT");
            if (menuView == "vehiculos") return L("PAID BODYGUARDS - VEHICULOS", "PAID BODYGUARDS - VEHICLES");
            if (menuView == "personal_vehicle") return L("PAID BODYGUARDS - MIS VEHICULOS PERSONALES", "PAID BODYGUARDS - PERSONAL VEHICLES");
            if (menuView == "personal_vehicle_delivery") {
                PersonalVehicleData dpv = GetPersonalSlot(pendingDeliverySlot);
                string dName = (dpv != null && !string.IsNullOrEmpty(dpv.DisplayName)) ? dpv.DisplayName.ToUpperInvariant() : L("VEHICULO", "VEHICLE");
                return L("ENTREGA - ", "DELIVERY - ") + dName;
            }
            if (menuView == "ajustes") return L("PAID BODYGUARDS - AJUSTES DEL MOD", "PAID BODYGUARDS - MOD SETTINGS");
            if (menuView == "ajustes_hud") return L("PAID BODYGUARDS - HUD Y DIALOGOS", "PAID BODYGUARDS - HUD & DIALOGUES");
            if (menuView == "ajustes_ia") return L("PAID BODYGUARDS - COMBATE Y ESCOLTA IA", "PAID BODYGUARDS - COMBAT & ESCORT AI");
            if (menuView == "ajustes_mapa") return L("PAID BODYGUARDS - EDITOR DEL MAPA", "PAID BODYGUARDS - MAP EDITOR");
            if (menuView == "contract_spots_root") return L("PAID BODYGUARDS - ZONAS DE ENCARGOS", "PAID BODYGUARDS - CONTRACT SPOTS");
            if (menuView == "contract_spots_list") return L("PAID BODYGUARDS - LISTA DE ZONAS", "PAID BODYGUARDS - SPOT LIST");
            if (menuView == "contract_spots_item") return L("PAID BODYGUARDS - EDITAR ZONA", "PAID BODYGUARDS - EDIT SPOT");
            if (menuView == "contract_spots_theft") return L("PAID BODYGUARDS - ENTREGA ROBO VEHICULO", "PAID BODYGUARDS - THEFT DROP-OFF");
            if (menuView == "updates") return L("PAID BODYGUARDS - ACTUALIZACIONES", "PAID BODYGUARDS - UPDATES");
            if (menuView == "info") return L("PAID BODYGUARDS - INFO Y CONTROLES", "PAID BODYGUARDS - INFO & CONTROLS");
            if (menuView == "caidos") return L("PAID BODYGUARDS - CAIDOS EN COMBATE", "PAID BODYGUARDS - FALLEN MEMORIAL");
            if (menuView == "fixer_main") return L("RECLUTADOR - ", "RECRUITER - ") + (activeFixerZone != null ? activeFixerZone.FixerName.ToUpperInvariant() : L("CONTACTO", "CONTACT"));
            if (menuView == "fixer_hire") {
                string zLabel = (activeFixerZone != null ? activeFixerZone.Id.ToUpperInvariant() : L("ZONA", "ZONE"));
                return L("RECLUTAMIENTO - ", "RECRUITMENT - ") + zLabel;
            }
            if (menuView == "fixer_skin_group") {
                string rName, rExtra;
                int rCost, rHp, rArm, rAcc, rSal, rKits;
                Weapon rw1, rw2;
                bool rHel;
                GetTierPreviewStats(fixerSelectedTier, out rName, out rCost, out rHp, out rArm, out rAcc, out rSal, out rKits, out rw1, out rw2, out rHel, out rExtra);
                return L("CATEGORIA - ", "CATEGORY - ") + rName.ToUpperInvariant();
            }
            if (menuView == "fixer_skin") {
                string subTitle = "";
                List<SkinGroup> sGrps = GetSkinGroupsForTier(fixerSelectedTier);
                if (sGrps != null && sGrps.Count > 1 && fixerSelectedSkinGroupIndex >= 0 && fixerSelectedSkinGroupIndex < sGrps.Count) {
                    subTitle = useEnglish ? sGrps[fixerSelectedSkinGroupIndex].NameEn : sGrps[fixerSelectedSkinGroupIndex].NameEs;
                } else {
                    string rName, rExtra;
                    int rCost, rHp, rArm, rAcc, rSal, rKits;
                    Weapon rw1, rw2;
                    bool rHel;
                    GetTierPreviewStats(fixerSelectedTier, out rName, out rCost, out rHp, out rArm, out rAcc, out rSal, out rKits, out rw1, out rw2, out rHel, out rExtra);
                    subTitle = rName;
                }
                return L("APARIENCIA - ", "APPEARANCE - ") + subTitle.ToUpperInvariant();
            }
            if (menuView == "fixer_supplies") return L("RECLUTADOR - SUMINISTROS", "RECRUITER - SUPPLIES");
            if (menuView == "fixer_contracts") return L("RECLUTADOR - ENCARGOS Y CONTRATOS", "RECRUITER - CONTRACTS & JOBS");
            if (menuView == "fixer_vehicles") {
                string zLabel = (activeFixerZone != null ? activeFixerZone.Id.ToUpperInvariant() : L("ZONA", "ZONE"));
                return L("CONCESIONARIO - ", "DEALERSHIP - ") + zLabel;
            }
            if (menuView == "fixer_guard_weapons") {
                string gName = (fixerSupplyGuardIndex >= 0 && fixerSupplyGuardIndex < activeGuards.Count) ? activeGuards[fixerSupplyGuardIndex].Contact.Name.ToUpperInvariant() : L("GUARDIA", "GUARD");
                return L("RECLUTADOR - ARMAS PARA ", "RECRUITER - WEAPONS FOR ") + gName;
            }
            if (menuView == "equipo") return L("PAID BODYGUARDS - EQUIPO", "PAID BODYGUARDS - SQUAD");
            if (menuView == "guard_actions") {
                string t = L("PAID BODYGUARDS - ORDEN INDIVIDUAL", "PAID BODYGUARDS - GUARD ORDERS");
                try {
                    if (menuSelectedGuardIndex >= 0 && menuSelectedGuardIndex < activeGuards.Count) {
                        t += " > " + activeGuards[menuSelectedGuardIndex].Contact.Name;
                    }
                } catch { }
                return t;
            }
            if (menuView == "arsenal") return L("PAID BODYGUARDS - ARSENAL", "PAID BODYGUARDS - LOADOUT");
            if (menuView == "controles") return L("PAID BODYGUARDS - CONTROLES", "PAID BODYGUARDS - CONTROLS");
            if (menuView == "estado") return L("PAID BODYGUARDS - RESUMEN", "PAID BODYGUARDS - SUMMARY");
            return "PAID BODYGUARDS";
        }

        private string GetMenuHelpForCurrentView() {
            if (menuView == "agenda") return L("Arriba/Abajo mover  |  Enter marcar/llamar  |  Supr borrar  |  Esc volver  |  F10 cerrar", "Up/Down move  |  Enter toggle/call  |  Del remove  |  Esc back  |  F10 close");
            if (menuView == "personal_vehicle_delivery") return L("Arriba/Abajo mover  |  Enter marcar/pedir entrega  |  Esc volver  |  F10 cerrar", "Up/Down move  |  Enter toggle/request delivery  |  Esc back  |  F10 close");
            if (menuView == "caidos") return L("Arriba/Abajo mover  |  Supr borrar registro  |  Esc volver  |  F10 cerrar", "Up/Down move  |  Del remove entry  |  Esc back  |  F10 close");
            if (menuView == "contract_spots_list") return L("Arriba/Abajo zona  |  Enter editar  |  Supr borrar slot  |  Esc volver", "Up/Down spot  |  Enter edit  |  Del remove slot  |  Esc back");
            if (menuView == "fixer_hire") return L("Arriba/Abajo rol  |  Izq/Der skin  |  Tab/Espacio variante  |  Enter abrir  |  Esc volver", "Up/Down role  |  Left/Right skin  |  Tab/Space variant  |  Enter open  |  Esc back");
            if (menuView == "fixer_skin_group") return L("Arriba/Abajo categoria  |  Izq/Der skin  |  Tab/Espacio variante  |  Enter ver skins  |  Esc volver", "Up/Down category  |  Left/Right skin  |  Tab/Space variant  |  Enter skins  |  Esc back");
            if (menuView == "fixer_skin") return L("Arriba/Abajo apariencia  |  Tab/Espacio variante  |  Enter anadir al taxi  |  Esc volver", "Up/Down skin  |  Tab/Space variant  |  Enter add to taxi  |  Esc back");
            if (menuView == "fixer_vehicles") return L("Arriba/Abajo vehiculo  |  Izq/Der pintura  |  Tab/Espacio variante  |  Enter comprar  |  Esc volver", "Up/Down vehicle  |  Left/Right paint  |  Tab/Space variant  |  Enter buy  |  Esc back");
            if (menuView == "fixer_guard_weapons") return L("Arriba/Abajo arma  |  Enter comprar para este companero  |  Esc volver", "Up/Down weapon  |  Enter buy for this guard  |  Esc back");
            return L("Arriba/Abajo mover (1-9 salta)  |  Enter seleccionar  |  Esc/Back volver  |  F10 cerrar", "Up/Down move (1-9 jump)  |  Enter select  |  Esc/Back return  |  F10 close");
        }

        private List<string> WrapMenuTextLines(string text, int maxCharsPerLine) {
            List<string> result = new List<string>();
            if (string.IsNullOrEmpty(text)) return result;
            if (text.Length <= maxCharsPerLine) {
                result.Add(text);
                return result;
            }
            string remaining = text.Trim();
            while (remaining.Length > maxCharsPerLine) {
                int splitAt = remaining.LastIndexOf(' ', maxCharsPerLine);
                if (splitAt <= 6) splitAt = maxCharsPerLine;
                result.Add(remaining.Substring(0, splitAt).TrimEnd());
                remaining = remaining.Substring(splitAt).TrimStart();
            }
            if (remaining.Length > 0) result.Add(remaining);
            return result;
        }

        private System.Drawing.Color GetMenuInfoSemanticColor(string val) {
            if (string.IsNullOrEmpty(val)) return System.Drawing.Color.FromArgb(255, 240, 246, 255);
            string up = val.ToUpperInvariant();
            if (up.Contains("DESTRUID") || up.Contains("DESTROY") || up.Contains("CAIDO") || up.Contains("DOWNED") || up.Contains("INCAPACIT") || up.Contains("ERROR") || up == "OFF") {
                return System.Drawing.Color.FromArgb(255, 255, 122, 118);
            }
            if (up == "ON" || up.StartsWith("OK") || up.Contains("EN LA CIUDAD") || up.Contains("IN THE WORLD") || up.Contains("PERSONALIZADO") || up.Contains("CUSTOM") || up.Contains("LISTO") || up.Contains("READY")) {
                return System.Drawing.Color.FromArgb(255, 126, 255, 156);
            }
            if (val.Contains("$") || up.Contains("LV.") || val.Contains("%")) {
                return System.Drawing.Color.FromArgb(255, 255, 226, 115);
            }
            return System.Drawing.Color.FromArgb(255, 145, 228, 255);
        }

        private void DrawStyledMenuInfoPanel(GTA.GraphicsEventArgs e, float infoX, float infoY, float infoW, float infoH, MenuEntry selectedEntry, int selIdx, int total) {
            float cardW = infoW + 0.025f;
            System.Drawing.Color colGold = System.Drawing.Color.FromArgb(255, 255, 228, 112);
            System.Drawing.Color colCyan = System.Drawing.Color.FromArgb(255, 138, 226, 255);
            System.Drawing.Color colSlate = System.Drawing.Color.FromArgb(255, 178, 198, 220);
            System.Drawing.Color colDivider = System.Drawing.Color.FromArgb(255, 112, 168, 218);
            System.Drawing.Color colWhite = System.Drawing.Color.FromArgb(255, 242, 247, 255);
            System.Drawing.Color colGreen = System.Drawing.Color.FromArgb(255, 122, 255, 152);
            const string dividerText = "--------------------------------------------";

            // 1. Cabecera coloreada + contador [i/N]
            string rawTitle = selectedEntry.Label ?? "";
            System.Drawing.Color titleCol = colGold;
            System.Drawing.Color entryCol = selectedEntry.LabelColor;
            bool isNeutral = (entryCol.R > 195 && entryCol.G > 195 && entryCol.B > 195);
            if (!isNeutral) titleCol = entryCol;

            float cy = infoY;
            e.Graphics.DrawText(TruncateMenuText(rawTitle, 32), new System.Drawing.RectangleF(infoX, cy, cardW - 0.085f, 0.030f), TextAlignment.Left | TextAlignment.VerticalCenter, titleCol, (rawTitle.Length > 24) ? menuBodyFont : menuCardTitleFont);
            e.Graphics.DrawText("[" + (selIdx + 1) + "/" + total + "]", new System.Drawing.RectangleF(infoX + cardW - 0.085f, cy, 0.085f, 0.030f), TextAlignment.Right | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
            cy += 0.031f;

            // Separador superior
            e.Graphics.DrawText(dividerText, new System.Drawing.RectangleF(infoX, cy, cardW, 0.013f), TextAlignment.Left | TextAlignment.VerticalCenter, colDivider, menuCardSmallFont);
            cy += 0.016f;

            // 2. Cuerpo estructurado (pares Clave: Valor resaltados + parrafos limpios)
            float maxBodyY = infoY + infoH - 0.055f;
            float lineH = 0.023f;
            string body = selectedEntry.Info ?? "";
            if (body.Length > 0) {
                string[] rawLines = body.Replace("\r\n", "\n").Split('\n');
                for (int i = 0; i < rawLines.Length && cy < maxBodyY; i++) {
                    string raw = rawLines[i].TrimEnd();
                    if (raw.Length == 0) {
                        cy += 0.011f;
                        continue;
                    }

                    int colon = raw.IndexOf(':');
                    bool isKvLine = (colon >= 2 && colon <= 22 && !raw.StartsWith("-") && !raw.StartsWith("*") && !raw.StartsWith("http", StringComparison.OrdinalIgnoreCase));
                    if (isKvLine) {
                        string kPart = raw.Substring(0, colon + 1).Trim();
                        string vPart = raw.Substring(colon + 1).Trim();
                        int spaces = 0;
                        for (int s = 0; s < kPart.Length; s++) { if (kPart[s] == ' ') spaces++; }
                        if (spaces <= 3 && vPart.Length > 0) {
                            System.Drawing.Color vCol = GetMenuInfoSemanticColor(vPart);
                            if (vPart.Length <= 30) {
                                float keyW = ClampFloat(0.030f + (kPart.Length * 0.0082f), 0.095f, 0.175f);
                                e.Graphics.DrawText(kPart, new System.Drawing.RectangleF(infoX, cy, keyW, lineH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
                                e.Graphics.DrawText(vPart, new System.Drawing.RectangleF(infoX + keyW + 0.004f, cy, cardW - keyW - 0.004f, lineH), TextAlignment.Left | TextAlignment.VerticalCenter, vCol, menuInfoFont);
                                cy += lineH;
                                continue;
                            } else {
                                e.Graphics.DrawText(kPart, new System.Drawing.RectangleF(infoX, cy, cardW, 0.021f), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuCardSmallFont);
                                cy += 0.021f;
                                List<string> vWrapped = WrapMenuTextLines(vPart, 46);
                                for (int w = 0; w < vWrapped.Count && cy < maxBodyY; w++) {
                                    e.Graphics.DrawText("  " + vWrapped[w], new System.Drawing.RectangleF(infoX, cy, cardW, lineH), TextAlignment.Left | TextAlignment.VerticalCenter, vCol, menuInfoFont);
                                    cy += lineH;
                                }
                                continue;
                            }
                        }
                    }

                    System.Drawing.Color pCol = (raw.StartsWith("- ") || raw.StartsWith("* ")) ? colCyan : colWhite;
                    List<string> wrapped = WrapMenuTextLines(raw, 48);
                    for (int w = 0; w < wrapped.Count && cy < maxBodyY; w++) {
                        e.Graphics.DrawText(wrapped[w], new System.Drawing.RectangleF(infoX, cy, cardW, lineH), TextAlignment.Left | TextAlignment.VerticalCenter, pCol, menuInfoFont);
                        cy += lineH;
                    }
                }
            }

            // 3. Separador inferior + pie de accion consistente
            cy += 0.006f;
            e.Graphics.DrawText(dividerText, new System.Drawing.RectangleF(infoX, cy, cardW, 0.013f), TextAlignment.Left | TextAlignment.VerticalCenter, colDivider, menuCardSmallFont);
            cy += 0.016f;

            string footerText;
            System.Drawing.Color footerCol;
            if (selectedEntry.RequiresConfirm && confirmPendingIndex == selIdx) {
                footerText = L(">> ENTER de nuevo para CONFIRMAR (Esc cancela) <<", ">> Press ENTER again to CONFIRM (Esc cancels) <<");
                footerCol = System.Drawing.Color.FromArgb(255, 255, 175, 65);
            } else if (selectedEntry.IsAction && selectedEntry.RequiresConfirm) {
                footerText = L("[ENTER] Ejecutar accion (requiere confirmacion)", "[ENTER] Execute action (requires confirmation)");
                footerCol = colGold;
            } else if (selectedEntry.IsAction) {
                footerText = L("[ENTER] Seleccionar / ejecutar", "[ENTER] Select / execute");
                footerCol = colGreen;
            } else {
                footerText = L("Informacion (solo lectura)", "Information (read-only)");
                footerCol = colSlate;
            }
            e.Graphics.DrawText(footerText, new System.Drawing.RectangleF(infoX, cy, cardW + 0.02f, 0.024f), TextAlignment.Left | TextAlignment.VerticalCenter, footerCol, menuCardSmallFont);
        }

        private System.Drawing.Color GetVehicleStatColor(int score) {
            if (score <= 3) return System.Drawing.Color.FromArgb(255, 255, 118, 108);
            if (score <= 5) return System.Drawing.Color.FromArgb(255, 255, 206, 98);
            if (score <= 7) return System.Drawing.Color.FromArgb(255, 138, 245, 142);
            return System.Drawing.Color.FromArgb(255, 95, 238, 255);
        }

        private string GetVehicleStatTierLabel(int score) {
            if (score <= 3) return L("Basico", "Basic");
            if (score <= 5) return L("Medio", "Medium");
            if (score <= 7) return L("Alto", "High");
            return L("Elite", "Elite");
        }

        private string BuildStatBarVisualOnly(int score) {
            StringBuilder sb = new StringBuilder(12);
            sb.Append('[');
            for (int i = 0; i < 10; i++) sb.Append(i < score ? '|' : '.');
            sb.Append(']');
            return sb.ToString();
        }

        private void DrawVehicleStatRow(GTA.GraphicsEventArgs e, float x, float y, float h, string label, int score) {
            System.Drawing.Color colLabel = System.Drawing.Color.FromArgb(255, 182, 202, 224);
            System.Drawing.Color colStat = GetVehicleStatColor(score);
            string bar = BuildStatBarVisualOnly(score);
            string rating = score + "/10";
            string tier = "(" + GetVehicleStatTierLabel(score) + ")";

            e.Graphics.DrawText(label, new System.Drawing.RectangleF(x, y, 0.122f, h), TextAlignment.Left | TextAlignment.VerticalCenter, colLabel, menuInfoFont);
            e.Graphics.DrawText(bar, new System.Drawing.RectangleF(x + 0.124f, y, 0.105f, h), TextAlignment.Left | TextAlignment.VerticalCenter, colStat, menuInfoFont);
            e.Graphics.DrawText(rating, new System.Drawing.RectangleF(x + 0.232f, y, 0.056f, h), TextAlignment.Left | TextAlignment.VerticalCenter, System.Drawing.Color.FromArgb(255, 245, 250, 255), menuInfoFont);
            e.Graphics.DrawText(tier, new System.Drawing.RectangleF(x + 0.290f, y, 0.125f, h), TextAlignment.Left | TextAlignment.VerticalCenter, colStat, menuCardSmallFont);
        }

        private bool DrawFixerVehicleRightPanel(GTA.GraphicsEventArgs e, float infoX, float infoY, float infoW, MenuEntry selectedEntry, int selIdx) {
            if (activeFixerZone == null) return false;
            List<VehicleCatalogItem> list;
            if (!fixerVehicleCatalog.TryGetValue(activeFixerZone.Id, out list) || list == null || list.Count == 0) return false;

            float cardW = infoW + 0.025f;
            System.Drawing.Color colGold = System.Drawing.Color.FromArgb(255, 255, 228, 112);
            System.Drawing.Color colCyan = System.Drawing.Color.FromArgb(255, 128, 226, 255);
            System.Drawing.Color colSlate = System.Drawing.Color.FromArgb(255, 178, 198, 220);
            System.Drawing.Color colDivider = System.Drawing.Color.FromArgb(255, 112, 168, 218);
            System.Drawing.Color colWhite = System.Drawing.Color.FromArgb(255, 244, 248, 255);
            System.Drawing.Color colGreen = System.Drawing.Color.FromArgb(255, 122, 255, 152);
            System.Drawing.Color colRed = System.Drawing.Color.FromArgb(255, 255, 118, 112);
            System.Drawing.Color colAmber = System.Drawing.Color.FromArgb(255, 255, 202, 118);
            const string dividerText = "--------------------------------------------";

            VehicleColorOption colOpt = GetSelectedVehicleColor();
            string colorName = useEnglish ? colOpt.NameEn : colOpt.NameEs;
            System.Drawing.Color swatchCol = GetColorSwatchDisplayColor(colOpt.Color);

            // Fila 1: selector de pintura y resumen de garaje (coche + moto)
            if (selIdx == 1) {
                float y = infoY;
                e.Graphics.DrawText(L("TALLER DE PINTURA", "PAINT SHOP"), new System.Drawing.RectangleF(infoX, y, cardW - 0.09f, 0.032f), TextAlignment.Left | TextAlignment.VerticalCenter, colGold, menuCardTitleFont);
                e.Graphics.DrawText("[" + (selectedVehicleColorIndex + 1) + "/" + Math.Max(1, vehicleColorPalette.Count) + "]", new System.Drawing.RectangleF(infoX + cardW - 0.09f, y, 0.09f, 0.032f), TextAlignment.Right | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
                y += 0.032f;

                e.Graphics.DrawText(L("Color activo: ", "Active paint: "), new System.Drawing.RectangleF(infoX, y, 0.13f, 0.025f), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
                e.Graphics.DrawText("< " + colorName + " >", new System.Drawing.RectangleF(infoX + 0.132f, y, cardW - 0.132f, 0.025f), TextAlignment.Left | TextAlignment.VerticalCenter, swatchCol, menuBodyFont);
                y += 0.026f;

                e.Graphics.DrawText(dividerText, new System.Drawing.RectangleF(infoX, y, cardW, 0.016f), TextAlignment.Left | TextAlignment.VerticalCenter, colDivider, menuCardSmallFont);
                y += 0.019f;

                e.Graphics.DrawText(L("Usa Izquierda / Derecha (o NumPad4 / NumPad6) para cambiar la pintura en vivo.", "Use Left / Right (or NumPad4 / NumPad6) to preview paint live."), new System.Drawing.RectangleF(infoX, y, cardW, 0.044f), TextAlignment.Left | TextAlignment.Top, colWhite, menuInfoFont);
                y += 0.046f;

                e.Graphics.DrawText(L("Garaje: puedes tener 1 coche y 1 moto personal a la vez.", "Garage: you can own 1 personal car and 1 personal bike at once."), new System.Drawing.RectangleF(infoX, y, cardW, 0.024f), TextAlignment.Left | TextAlignment.VerticalCenter, colCyan, menuCardSmallFont);
                y += 0.025f;

                e.Graphics.DrawText(L("Tip: cambia la zona del showroom 3D en F10 > Ajustes del mod.", "Tip: move this 3D showroom spot via F10 > Mod Settings."), new System.Drawing.RectangleF(infoX, y, cardW, 0.024f), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuCardSmallFont);
                y += 0.028f;

                PersonalVehicleData carSlot = GetPersonalSlot(PersonalSlotCar);
                PersonalVehicleData bikeSlot = GetPersonalSlot(PersonalSlotBike);
                if (carSlot.HasVehicle || bikeSlot.HasVehicle) {
                    e.Graphics.DrawText(dividerText, new System.Drawing.RectangleF(infoX, y, cardW, 0.016f), TextAlignment.Left | TextAlignment.VerticalCenter, colDivider, menuCardSmallFont);
                    y += 0.018f;
                    if (carSlot.HasVehicle) {
                        int carTrade = GetPersonalVehicleTradeInValue(PersonalSlotCar);
                        e.Graphics.DrawText(L("Coche:", "Car:"), new System.Drawing.RectangleF(infoX, y, 0.075f, 0.024f), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
                        e.Graphics.DrawText(carSlot.DisplayName, new System.Drawing.RectangleF(infoX + 0.078f, y, 0.215f, 0.024f), TextAlignment.Left | TextAlignment.VerticalCenter, colGreen, menuInfoFont);
                        e.Graphics.DrawText("(-$" + carTrade.ToString("N0", CultureInfo.InvariantCulture) + ")", new System.Drawing.RectangleF(infoX + 0.295f, y, 0.125f, 0.024f), TextAlignment.Right | TextAlignment.VerticalCenter, colGold, menuCardSmallFont);
                        y += 0.024f;
                    }
                    if (bikeSlot.HasVehicle) {
                        int bikeTrade = GetPersonalVehicleTradeInValue(PersonalSlotBike);
                        e.Graphics.DrawText(L("Moto:", "Bike:"), new System.Drawing.RectangleF(infoX, y, 0.075f, 0.024f), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
                        e.Graphics.DrawText(bikeSlot.DisplayName, new System.Drawing.RectangleF(infoX + 0.078f, y, 0.215f, 0.024f), TextAlignment.Left | TextAlignment.VerticalCenter, colGreen, menuInfoFont);
                        e.Graphics.DrawText("(-$" + bikeTrade.ToString("N0", CultureInfo.InvariantCulture) + ")", new System.Drawing.RectangleF(infoX + 0.295f, y, 0.125f, 0.024f), TextAlignment.Right | TextAlignment.VerticalCenter, colGold, menuCardSmallFont);
                    }
                }
                return true;
            }

            // Fila 0 (< Volver): deja el texto estandar limpio
            if (selIdx < 2) return false;

            int catalogIdx = selIdx - 2;
            if (catalogIdx < 0 || catalogIdx >= list.Count) return false;

            VehicleCatalogItem item = list[catalogIdx];
            int itemSlot = GetPersonalVehicleSlotForBike(item.IsBike);
            PersonalVehicleData slotData = GetPersonalSlot(itemSlot);
            int tradeIn = GetPersonalVehicleTradeInValue(itemSlot);
            int netCost = Math.Max(0, item.BasePrice - tradeIn);
            int recoveryCost = CalculateVehicleRepairCost(null, item.BasePrice, true);
            bool ownedSame = slotData.HasVehicle && string.Equals(slotData.ModelName, item.ModelName, StringComparison.OrdinalIgnoreCase);
            bool affordable = (cachedMenuPlayerMoney >= netCost);

            float cy = infoY;
            float rowH = 0.024f;

            // 1. Titulo del vehiculo + contador del catalogo
            string countTag = "[" + (catalogIdx + 1) + "/" + list.Count + "]";
            e.Graphics.DrawText(item.DisplayName, new System.Drawing.RectangleF(infoX, cy, cardW - 0.085f, 0.031f), TextAlignment.Left | TextAlignment.VerticalCenter, ownedSame ? colGreen : colGold, menuCardTitleFont);
            e.Graphics.DrawText(countTag, new System.Drawing.RectangleF(infoX + cardW - 0.085f, cy, 0.085f, 0.031f), TextAlignment.Right | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
            cy += 0.031f;

            // 2. Categoria + insignia de isla / estado propio
            string rightBadge = ownedSame ? L("[TU VEHICULO]", "[OWNED]") : activeFixerZone.Id.ToUpperInvariant();
            System.Drawing.Color badgeCol = ownedSame ? colGreen : colAmber;
            e.Graphics.DrawText(item.Category, new System.Drawing.RectangleF(infoX, cy, cardW - 0.135f, 0.022f), TextAlignment.Left | TextAlignment.VerticalCenter, colCyan, menuInfoFont);
            e.Graphics.DrawText(rightBadge, new System.Drawing.RectangleF(infoX + cardW - 0.135f, cy, 0.135f, 0.022f), TextAlignment.Right | TextAlignment.VerticalCenter, badgeCol, menuCardSmallFont);
            cy += 0.023f;

            // Separador superior
            e.Graphics.DrawText(dividerText, new System.Drawing.RectangleF(infoX, cy, cardW, 0.014f), TextAlignment.Left | TextAlignment.VerticalCenter, colDivider, menuCardSmallFont);
            cy += 0.016f;

            // 3. Especificaciones tecnicas reales de handling.dat
            VehicleHandlingSpecs sp;
            if (handlingSpecsByModel.TryGetValue(item.ModelName, out sp) && sp != null && sp.TopSpeedKmh > 1.0f) {
                int kmh = Math.Max(40, (int)Math.Round(sp.TopSpeedKmh));
                int mass = Math.Max(100, (int)Math.Round(sp.MassKg));
                int gears = Math.Max(1, sp.Gears);

                string driveLabel;
                System.Drawing.Color driveCol;
                if (item.IsBike) {
                    driveLabel = L("Trasera (Moto)", "Rear (Bike)");
                    driveCol = colAmber;
                } else if (sp.DriveBias >= 0.9f) {
                    driveLabel = L("Delantera (FWD)", "Front (FWD)");
                    driveCol = colCyan;
                } else if (sp.DriveBias <= 0.1f) {
                    driveLabel = L("Trasera (RWD)", "Rear (RWD)");
                    driveCol = colGold;
                } else {
                    driveLabel = L("Total (AWD)", "All-Wheel (AWD)");
                    driveCol = colGreen;
                }

                System.Drawing.Color speedCol = (kmh >= 165) ? colGold : ((kmh >= 145) ? colCyan : colWhite);

                // Fila A: Vel. max + Traccion
                e.Graphics.DrawText(L("Vel. max:", "Top speed:"), new System.Drawing.RectangleF(infoX, cy, 0.100f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
                e.Graphics.DrawText(kmh + " km/h", new System.Drawing.RectangleF(infoX + 0.102f, cy, 0.112f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, speedCol, menuInfoFont);
                e.Graphics.DrawText(L("Traccion:", "Drive:"), new System.Drawing.RectangleF(infoX + 0.216f, cy, 0.090f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
                e.Graphics.DrawText(driveLabel, new System.Drawing.RectangleF(infoX + 0.306f, cy, 0.130f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, driveCol, menuInfoFont);
                cy += rowH;

                // Fila B: Peso + Marchas
                e.Graphics.DrawText(L("Peso:", "Weight:"), new System.Drawing.RectangleF(infoX, cy, 0.100f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
                e.Graphics.DrawText(mass.ToString("N0", CultureInfo.InvariantCulture) + " kg", new System.Drawing.RectangleF(infoX + 0.102f, cy, 0.112f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, colWhite, menuInfoFont);
                e.Graphics.DrawText(L("Marchas:", "Gears:"), new System.Drawing.RectangleF(infoX + 0.216f, cy, 0.090f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
                e.Graphics.DrawText(gears + L(" vel.", " spd"), new System.Drawing.RectangleF(infoX + 0.306f, cy, 0.130f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, colWhite, menuInfoFont);
                cy += rowH + 0.002f;

                // Barras coloreadas de rendimiento (3 filas alineadas)
                int accelScore = CalcStatScore10(sp.DriveForce, 0.11f, 0.27f);
                int gripScore = CalcStatScore10(sp.TractionMax, 0.85f, 1.50f);
                int brakeScore = CalcStatScore10(sp.BrakeForce, 0.16f, 0.45f);
                DrawVehicleStatRow(e, infoX, cy, rowH, L("Aceleracion:", "Accel:"), accelScore);
                cy += rowH;
                DrawVehicleStatRow(e, infoX, cy, rowH, L("Manejo:", "Handling:"), gripScore);
                cy += rowH;
                DrawVehicleStatRow(e, infoX, cy, rowH, L("Frenos:", "Brakes:"), brakeScore);
                cy += rowH;
            }

            // Separador inferior
            e.Graphics.DrawText(dividerText, new System.Drawing.RectangleF(infoX, cy, cardW, 0.014f), TextAlignment.Left | TextAlignment.VerticalCenter, colDivider, menuCardSmallFont);
            cy += 0.016f;

            // 4. Pintura elegida + Variante/Extras en vivo
            float compactRowH = 0.022f;
            e.Graphics.DrawText(L("Pintura:", "Paint:"), new System.Drawing.RectangleF(infoX, cy, 0.088f, compactRowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
            e.Graphics.DrawText(colorName, new System.Drawing.RectangleF(infoX + 0.090f, cy, 0.175f, compactRowH), TextAlignment.Left | TextAlignment.VerticalCenter, swatchCol, menuInfoFont);
            e.Graphics.DrawText(L("< Izq/Der >", "< Left/Right >"), new System.Drawing.RectangleF(infoX + 0.266f, cy, 0.165f, compactRowH), TextAlignment.Left | TextAlignment.VerticalCenter, System.Drawing.Color.FromArgb(255, 148, 198, 232), menuCardSmallFont);
            cy += compactRowH;

            bool hasVariants;
            string variantText = GetCurrentShowroomVariantLabel(out hasVariants);
            e.Graphics.DrawText(L("Variante:", "Variant:"), new System.Drawing.RectangleF(infoX, cy, 0.088f, compactRowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
            e.Graphics.DrawText(variantText, new System.Drawing.RectangleF(infoX + 0.090f, cy, 0.165f, compactRowH), TextAlignment.Left | TextAlignment.VerticalCenter, hasVariants ? colAmber : colSlate, menuCardSmallFont);
            if (hasVariants) {
                e.Graphics.DrawText(L("[Tab / Espacio / Num5]", "[Tab / Space / Num5]"), new System.Drawing.RectangleF(infoX + 0.256f, cy, 0.185f, compactRowH), TextAlignment.Left | TextAlignment.VerticalCenter, System.Drawing.Color.FromArgb(255, 155, 225, 255), menuCardSmallFont);
            }
            cy += compactRowH;

            // 5. Precio, intercambio y seguro de recuperacion
            System.Drawing.Color priceCol = affordable ? colGreen : colRed;
            if (tradeIn > 0) {
                e.Graphics.DrawText(L("Catalogo:", "Catalog:"), new System.Drawing.RectangleF(infoX, cy, 0.095f, compactRowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
                e.Graphics.DrawText("$" + item.BasePrice.ToString("N0", CultureInfo.InvariantCulture), new System.Drawing.RectangleF(infoX + 0.097f, cy, 0.115f, compactRowH), TextAlignment.Left | TextAlignment.VerticalCenter, colWhite, menuInfoFont);
                e.Graphics.DrawText(L("Intercambio:", "Trade-in:"), new System.Drawing.RectangleF(infoX + 0.214f, cy, 0.110f, compactRowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
                e.Graphics.DrawText("-$" + tradeIn.ToString("N0", CultureInfo.InvariantCulture), new System.Drawing.RectangleF(infoX + 0.326f, cy, 0.110f, compactRowH), TextAlignment.Left | TextAlignment.VerticalCenter, colGold, menuInfoFont);
                cy += compactRowH;

                e.Graphics.DrawText(L("Total:", "Net:"), new System.Drawing.RectangleF(infoX, cy, 0.095f, compactRowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
                e.Graphics.DrawText("$" + netCost.ToString("N0", CultureInfo.InvariantCulture), new System.Drawing.RectangleF(infoX + 0.097f, cy, 0.115f, compactRowH), TextAlignment.Left | TextAlignment.VerticalCenter, priceCol, menuInfoFont);
                e.Graphics.DrawText(L("Seguro:", "Recovery:"), new System.Drawing.RectangleF(infoX + 0.214f, cy, 0.110f, compactRowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
                e.Graphics.DrawText("$" + recoveryCost.ToString("N0", CultureInfo.InvariantCulture), new System.Drawing.RectangleF(infoX + 0.326f, cy, 0.110f, compactRowH), TextAlignment.Left | TextAlignment.VerticalCenter, colAmber, menuInfoFont);
                cy += compactRowH;
            } else {
                e.Graphics.DrawText(L("Precio:", "Price:"), new System.Drawing.RectangleF(infoX, cy, 0.088f, compactRowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
                e.Graphics.DrawText("$" + item.BasePrice.ToString("N0", CultureInfo.InvariantCulture), new System.Drawing.RectangleF(infoX + 0.090f, cy, 0.122f, compactRowH), TextAlignment.Left | TextAlignment.VerticalCenter, priceCol, menuInfoFont);
                e.Graphics.DrawText(L("Seguro:", "Recovery:"), new System.Drawing.RectangleF(infoX + 0.214f, cy, 0.105f, compactRowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
                e.Graphics.DrawText("$" + recoveryCost.ToString("N0", CultureInfo.InvariantCulture), new System.Drawing.RectangleF(infoX + 0.320f, cy, 0.115f, compactRowH), TextAlignment.Left | TextAlignment.VerticalCenter, colAmber, menuInfoFont);
                cy += compactRowH;
            }

            // 6. Pie de accion coloreado
            cy += 0.005f;
            string footerText;
            System.Drawing.Color footerCol;
            if (selectedEntry.RequiresConfirm && confirmPendingIndex == selIdx) {
                footerText = L(">> ENTER de nuevo para CONFIRMAR compra (Esc cancela) <<", ">> Press ENTER again to CONFIRM purchase (Esc cancels) <<");
                footerCol = System.Drawing.Color.FromArgb(255, 255, 175, 65);
            } else if (!affordable) {
                int missing = netCost - cachedMenuPlayerMoney;
                footerText = L("Fondos insuficientes: faltan $", "Insufficient funds: need $") + missing.ToString("N0", CultureInfo.InvariantCulture) + L(" mas", " more");
                footerCol = colRed;
            } else if (ownedSame) {
                footerText = L("[ENTER] Recomprar este modelo con la pintura elegida", "[ENTER] Re-buy this model with selected paint");
                footerCol = colGreen;
            } else if (selectedEntry.RequiresConfirm) {
                footerText = item.IsBike
                    ? L("[ENTER] Comprar e intercambiar tu moto actual (pide confirmar)", "[ENTER] Buy & trade in your current bike (confirm required)")
                    : L("[ENTER] Comprar e intercambiar tu coche actual (pide confirmar)", "[ENTER] Buy & trade in your current car (confirm required)");
                footerCol = colGold;
            } else {
                footerText = item.IsBike
                    ? L("[ENTER] Comprar moto (slot de moto libre) y recibir entrega", "[ENTER] Buy bike (bike slot free) & deliver now")
                    : L("[ENTER] Comprar coche (slot de coche libre) y recibir entrega", "[ENTER] Buy car (car slot free) & deliver now");
                footerCol = colGreen;
            }
            e.Graphics.DrawText(footerText, new System.Drawing.RectangleF(infoX, cy, cardW + 0.02f, 0.025f), TextAlignment.Left | TextAlignment.VerticalCenter, footerCol, menuCardSmallFont);
            return true;
        }

        private void DrawGuardStatRow(GTA.GraphicsEventArgs e, float x, float y, float h, string label, int score, string valueText) {
            System.Drawing.Color colLabel = System.Drawing.Color.FromArgb(255, 182, 202, 224);
            System.Drawing.Color colStat = GetVehicleStatColor(score);
            string bar = BuildStatBarVisualOnly(score);
            string tier = "(" + GetVehicleStatTierLabel(score) + ")";

            e.Graphics.DrawText(label, new System.Drawing.RectangleF(x, y, 0.115f, h), TextAlignment.Left | TextAlignment.VerticalCenter, colLabel, menuInfoFont);
            e.Graphics.DrawText(bar, new System.Drawing.RectangleF(x + 0.118f, y, 0.105f, h), TextAlignment.Left | TextAlignment.VerticalCenter, colStat, menuInfoFont);
            e.Graphics.DrawText(valueText, new System.Drawing.RectangleF(x + 0.226f, y, 0.068f, h), TextAlignment.Left | TextAlignment.VerticalCenter, System.Drawing.Color.FromArgb(255, 245, 250, 255), menuInfoFont);
            e.Graphics.DrawText(tier, new System.Drawing.RectangleF(x + 0.296f, y, 0.125f, h), TextAlignment.Left | TextAlignment.VerticalCenter, colStat, menuCardSmallFont);
        }

        private bool DrawFixerGuardRightPanel(GTA.GraphicsEventArgs e, float infoX, float infoY, float infoW, MenuEntry selectedEntry, int selIdx) {
            if (activeFixerZone == null) return false;
            if (selIdx == 0) return false;

            float cardW = infoW + 0.025f;
            System.Drawing.Color colGold = System.Drawing.Color.FromArgb(255, 255, 228, 112);
            System.Drawing.Color colCyan = System.Drawing.Color.FromArgb(255, 128, 226, 255);
            System.Drawing.Color colSlate = System.Drawing.Color.FromArgb(255, 178, 198, 220);
            System.Drawing.Color colDivider = System.Drawing.Color.FromArgb(255, 112, 168, 218);
            System.Drawing.Color colWhite = System.Drawing.Color.FromArgb(255, 244, 248, 255);
            System.Drawing.Color colGreen = System.Drawing.Color.FromArgb(255, 122, 255, 152);
            System.Drawing.Color colRed = System.Drawing.Color.FromArgb(255, 255, 118, 112);
            System.Drawing.Color colAmber = System.Drawing.Color.FromArgb(255, 255, 202, 118);
            const string dividerText = "--------------------------------------------";

            int freeLeft = Math.Max(0, GetRemainingGuardSlots() - fixerHireCart.Count);
            int cartCost = GetFixerCartTotalCost();

            // Tarjeta de resumen de pedido de taxi en fixer_hire (filas 1 y 2 cuando hay carrito)
            if (menuView == "fixer_hire" && fixerHireCart.Count > 0 && (selIdx == 1 || selIdx == 2)) {
                float y = infoY;
                bool isConfirmRow = (selIdx == 1);
                e.Graphics.DrawText(isConfirmRow ? L("PEDIDO DE TAXI", "TAXI ORDER") : L("VACIAR PEDIDO", "CLEAR ORDER"), new System.Drawing.RectangleF(infoX, y, cardW - 0.09f, 0.032f), TextAlignment.Left | TextAlignment.VerticalCenter, isConfirmRow ? colGreen : colAmber, menuCardTitleFont);
                e.Graphics.DrawText("[" + fixerHireCart.Count + "/3]", new System.Drawing.RectangleF(infoX + cardW - 0.09f, y, 0.09f, 0.032f), TextAlignment.Right | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
                y += 0.032f;

                e.Graphics.DrawText(L("Llegaran juntos en 1 solo taxi compartido", "Arriving together in 1 shared taxi"), new System.Drawing.RectangleF(infoX, y, cardW, 0.022f), TextAlignment.Left | TextAlignment.VerticalCenter, colCyan, menuInfoFont);
                y += 0.024f;

                e.Graphics.DrawText(dividerText, new System.Drawing.RectangleF(infoX, y, cardW, 0.014f), TextAlignment.Left | TextAlignment.VerticalCenter, colDivider, menuCardSmallFont);
                y += 0.017f;

                for (int i = 0; i < fixerHireCart.Count; i++) {
                    PendingHireItem it = fixerHireCart[i];
                    string skName = (it.Skin != null && !string.IsNullOrEmpty(it.Skin.Label)) ? it.Skin.Label : L("Estandar", "Standard");
                    e.Graphics.DrawText((i + 1) + ". " + it.RoleName + " - " + skName, new System.Drawing.RectangleF(infoX, y, cardW - 0.105f, 0.024f), TextAlignment.Left | TextAlignment.VerticalCenter, colWhite, menuInfoFont);
                    e.Graphics.DrawText("$" + it.Cost.ToString("N0", CultureInfo.InvariantCulture), new System.Drawing.RectangleF(infoX + cardW - 0.105f, y, 0.105f, 0.024f), TextAlignment.Right | TextAlignment.VerticalCenter, colGold, menuInfoFont);
                    y += 0.025f;
                }

                y += 0.004f;
                e.Graphics.DrawText(dividerText, new System.Drawing.RectangleF(infoX, y, cardW, 0.014f), TextAlignment.Left | TextAlignment.VerticalCenter, colDivider, menuCardSmallFont);
                y += 0.017f;

                bool canPayCart = (cachedMenuPlayerMoney >= cartCost);
                e.Graphics.DrawText(L("Total:", "Total:"), new System.Drawing.RectangleF(infoX, y, 0.088f, 0.024f), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
                e.Graphics.DrawText("$" + cartCost.ToString("N0", CultureInfo.InvariantCulture), new System.Drawing.RectangleF(infoX + 0.090f, y, 0.125f, 0.024f), TextAlignment.Left | TextAlignment.VerticalCenter, canPayCart ? colGreen : colRed, menuInfoFont);
                e.Graphics.DrawText(L("Huecos libres:", "Free slots:"), new System.Drawing.RectangleF(infoX + 0.220f, y, 0.115f, 0.024f), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
                e.Graphics.DrawText(freeLeft.ToString(), new System.Drawing.RectangleF(infoX + 0.338f, y, 0.085f, 0.024f), TextAlignment.Left | TextAlignment.VerticalCenter, freeLeft > 0 ? colCyan : colAmber, menuInfoFont);
                y += 0.029f;

                string fText;
                System.Drawing.Color fCol;
                if (isConfirmRow) {
                    if (selectedEntry.RequiresConfirm && confirmPendingIndex == selIdx) {
                        fText = L(">> ENTER de nuevo para CONFIRMAR y pedir taxi <<", ">> Press ENTER again to CONFIRM & call taxi <<");
                        fCol = System.Drawing.Color.FromArgb(255, 255, 175, 65);
                    } else if (!canPayCart) {
                        fText = L("Fondos insuficientes: faltan $", "Insufficient funds: need $") + (cartCost - cachedMenuPlayerMoney).ToString("N0", CultureInfo.InvariantCulture);
                        fCol = colRed;
                    } else {
                        fText = L("[ENTER] Confirmar pedido y despachar taxi (pide confirmar)", "[ENTER] Confirm order & dispatch taxi (confirm required)");
                        fCol = colGreen;
                    }
                } else {
                    fText = L("[ENTER] Vaciar pedido sin cobrar nada", "[ENTER] Clear order with no charge");
                    fCol = colAmber;
                }
                e.Graphics.DrawText(fText, new System.Drawing.RectangleF(infoX, y, cardW + 0.02f, 0.025f), TextAlignment.Left | TextAlignment.VerticalCenter, fCol, menuCardSmallFont);
                return true;
            }

            // Resolver rol + skin actualmente seleccionados
            GuardTier tier;
            SkinOption skin;
            int itemNum = 1;
            int itemTotal = 1;
            int skinNum = 1;
            int skinTotal = 1;
            string groupLabel = "";
            bool isGroupView = (menuView == "fixer_skin_group");
            bool isSkinView = (menuView == "fixer_skin");

            if (isGroupView) {
                tier = fixerSelectedTier;
                List<SkinGroup> groups = GetSkinGroupsForTier(tier);
                if (groups == null || groups.Count == 0) return false;
                int gIdx = selIdx - 1;
                if (gIdx < 0 || gIdx >= groups.Count) return false;
                SkinGroup grp = groups[gIdx];
                groupLabel = useEnglish ? grp.NameEn : grp.NameEs;
                itemNum = gIdx + 1;
                itemTotal = groups.Count;
                SkinOption[] gSkins = grp.Skins;
                if (gSkins == null || gSkins.Length == 0) return false;
                int sIdx = GetSelectedSkinIndexInGroup(tier, gIdx);
                skin = gSkins[sIdx];
                skinNum = sIdx + 1;
                skinTotal = gSkins.Length;
            } else if (isSkinView) {
                tier = fixerSelectedTier;
                SkinOption[] skins = null;
                List<SkinGroup> groups = GetSkinGroupsForTier(tier);
                if (groups != null && groups.Count > 0) {
                    int gIdx = fixerSelectedSkinGroupIndex;
                    if (gIdx < 0 || gIdx >= groups.Count) gIdx = 0;
                    skins = groups[gIdx].Skins;
                    if (groups.Count > 1) groupLabel = useEnglish ? groups[gIdx].NameEn : groups[gIdx].NameEs;
                }
                if (skins == null || skins.Length == 0) {
                    if (!tierSkins.TryGetValue(tier, out skins) || skins == null || skins.Length == 0) return false;
                }
                int skIdx = selIdx - 1;
                if (skIdx < 0 || skIdx >= skins.Length) return false;
                skin = skins[skIdx];
                itemNum = skIdx + 1;
                itemTotal = skins.Length;
                skinNum = skIdx + 1;
                skinTotal = skins.Length;
            } else {
                if (activeFixerZone.AvailableTiers == null || activeFixerZone.AvailableTiers.Length == 0) return false;
                int roleIdx = selIdx - GetFixerHireFirstRoleIndex();
                if (roleIdx < 0 || roleIdx >= activeFixerZone.AvailableTiers.Length) return false;
                tier = activeFixerZone.AvailableTiers[roleIdx];
                itemNum = roleIdx + 1;
                itemTotal = activeFixerZone.AvailableTiers.Length;
                SkinOption[] skins;
                if (tierSkins.TryGetValue(tier, out skins) && skins != null && skins.Length > 0) {
                    int sIdx = 0;
                    if (!selectedSkinIndexByTier.TryGetValue(tier, out sIdx) || sIdx < 0 || sIdx >= skins.Length) sIdx = 0;
                    skin = skins[sIdx];
                    skinNum = sIdx + 1;
                    skinTotal = skins.Length;
                } else {
                    skin = new SkinOption("M_Y_BOUNCER_02", L("Estandar", "Standard"), false);
                }
            }

            string roleName, extra;
            int cost, maxHp, maxArm, acc, sal, kits;
            Weapon w1, w2;
            bool helmet;
            GetTierPreviewStats(tier, out roleName, out cost, out maxHp, out maxArm, out acc, out sal, out kits, out w1, out w2, out helmet, out extra);

            bool affordable = (cachedMenuPlayerMoney >= (cartCost + cost));
            bool hasFreeSlot = (freeLeft > 0 && fixerHireCart.Count < 3);

            float cy = infoY;
            float rowH = 0.0215f;

            // 1. Cabecera: Rol / Categoria / Skin + contador [i/N]
            string headerTitle = isGroupView ? groupLabel : (isSkinView ? skin.Label : roleName);
            e.Graphics.DrawText(headerTitle, new System.Drawing.RectangleF(infoX, cy, cardW - 0.085f, 0.029f), TextAlignment.Left | TextAlignment.VerticalCenter, colGold, menuCardTitleFont);
            e.Graphics.DrawText("[" + itemNum + "/" + itemTotal + "]", new System.Drawing.RectangleF(infoX + cardW - 0.085f, cy, 0.085f, 0.029f), TextAlignment.Right | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
            cy += 0.029f;

            // 2. Especialidad + insignia de rol
            string rightBadge = activeFixerZone.Id.ToUpperInvariant();
            System.Drawing.Color badgeCol = colAmber;
            if (tier == GuardTier.Medic || tier == GuardTier.CombatMedic || tier == GuardTier.Elite) {
                rightBadge = L("[MEDICO]", "[MEDIC]");
                badgeCol = colGreen;
            } else if (tier == GuardTier.Mechanic) {
                rightBadge = L("[MECANICO]", "[MECHANIC]");
                badgeCol = colCyan;
            } else if (helmet) {
                rightBadge = L("[CASCO]", "[HELMET]");
                badgeCol = colGold;
            }
            string subLine = isGroupView
                ? (roleName + " - " + skinTotal + L(" skins disponibles", " skins available"))
                : (isSkinView ? ((!string.IsNullOrEmpty(groupLabel) ? (groupLabel + " | ") : "") + roleName + " - " + extra) : extra);
            e.Graphics.DrawText(TruncateMenuText(subLine, 36), new System.Drawing.RectangleF(infoX, cy, cardW - 0.125f, 0.021f), TextAlignment.Left | TextAlignment.VerticalCenter, colCyan, menuInfoFont);
            e.Graphics.DrawText(rightBadge, new System.Drawing.RectangleF(infoX + cardW - 0.125f, cy, 0.125f, 0.021f), TextAlignment.Right | TextAlignment.VerticalCenter, badgeCol, menuCardSmallFont);
            cy += 0.022f;

            // Separador superior
            e.Graphics.DrawText(dividerText, new System.Drawing.RectangleF(infoX, cy, cardW, 0.012f), TextAlignment.Left | TextAlignment.VerticalCenter, colDivider, menuCardSmallFont);
            cy += 0.014f;

            // 3. Equipo y Sueldo en 2 columnas
            string weaponsText = GetShortWeaponName(w1) + (IsEquippableWeapon(w2) ? (" + " + GetShortWeaponName(w2)) : "");
            string kitLabel = (tier == GuardTier.Mechanic)
                ? (initialRepairKits + L(" rep.", " rep"))
                : (kits > 0 ? (kits + L(" botiq.", " med")) : L("Ninguno", "None"));
            System.Drawing.Color kitCol = (kits > 0 || tier == GuardTier.Mechanic) ? colGreen : colSlate;

            e.Graphics.DrawText(L("Armas:", "Gear:"), new System.Drawing.RectangleF(infoX, cy, 0.080f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
            e.Graphics.DrawText(TruncateMenuText(weaponsText, 18), new System.Drawing.RectangleF(infoX + 0.082f, cy, 0.155f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, colWhite, menuInfoFont);
            e.Graphics.DrawText(L("Sueldo:", "Pay:"), new System.Drawing.RectangleF(infoX + 0.240f, cy, 0.075f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
            e.Graphics.DrawText("$" + sal + "/" + salaryIntervalMinutes + "m", new System.Drawing.RectangleF(infoX + 0.316f, cy, 0.115f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, colAmber, menuInfoFont);
            cy += rowH;

            e.Graphics.DrawText(L("Kits:", "Kits:"), new System.Drawing.RectangleF(infoX, cy, 0.080f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
            e.Graphics.DrawText(kitLabel, new System.Drawing.RectangleF(infoX + 0.082f, cy, 0.155f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, kitCol, menuInfoFont);
            e.Graphics.DrawText(L("Casco:", "Helmet:"), new System.Drawing.RectangleF(infoX + 0.240f, cy, 0.075f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
            e.Graphics.DrawText(helmet ? L("Si", "Yes") : L("No", "No"), new System.Drawing.RectangleF(infoX + 0.316f, cy, 0.115f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, helmet ? colGreen : colSlate, menuInfoFont);
            cy += rowH + 0.002f;

            // 4. Barras coloreadas de combate (Salud, Chaleco, Precision)
            int hpScore = CalcStatScore10(maxHp, 150.0f, 750.0f);
            int armScore = (maxArm <= 0) ? 1 : CalcStatScore10(maxArm, 0.0f, 100.0f);
            int accScore = CalcStatScore10(acc, 25.0f, 95.0f);
            DrawGuardStatRow(e, infoX, cy, rowH, L("Salud:", "Health:"), hpScore, maxHp.ToString());
            cy += rowH;
            DrawGuardStatRow(e, infoX, cy, rowH, L("Chaleco:", "Armor:"), armScore, maxArm.ToString());
            cy += rowH;
            DrawGuardStatRow(e, infoX, cy, rowH, L("Precision:", "Accuracy:"), accScore, acc + "%");
            cy += rowH;

            // Separador inferior
            e.Graphics.DrawText(dividerText, new System.Drawing.RectangleF(infoX, cy, cardW, 0.012f), TextAlignment.Left | TextAlignment.VerticalCenter, colDivider, menuCardSmallFont);
            cy += 0.014f;

            // 5. Apariencia actual + Variante de ropa/cara en vivo
            string genderShort = skin.IsFemale ? "F" : "M";
            e.Graphics.DrawText(L("Skin:", "Skin:"), new System.Drawing.RectangleF(infoX, cy, 0.088f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
            e.Graphics.DrawText(TruncateMenuText(skin.Label + " (" + genderShort + ")", 19), new System.Drawing.RectangleF(infoX + 0.090f, cy, 0.175f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, colCyan, menuInfoFont);
            string skinRightHint = isSkinView
                ? TruncateMenuText(skin.ModelName, 16)
                : (L("< Izq/Der ", "< L/R ") + skinNum + "/" + skinTotal + " >");
            e.Graphics.DrawText(skinRightHint, new System.Drawing.RectangleF(infoX + 0.268f, cy, 0.160f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, System.Drawing.Color.FromArgb(255, 148, 198, 232), menuCardSmallFont);
            cy += rowH;

            bool hasGuardVariants;
            string guardVariantText = GetCurrentGuardVariantLabel(out hasGuardVariants);
            e.Graphics.DrawText(L("Variante:", "Variant:"), new System.Drawing.RectangleF(infoX, cy, 0.088f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
            e.Graphics.DrawText(guardVariantText, new System.Drawing.RectangleF(infoX + 0.090f, cy, 0.165f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, hasGuardVariants ? colAmber : colSlate, menuCardSmallFont);
            if (hasGuardVariants) {
                e.Graphics.DrawText(L("[Tab / Espacio / Num5]", "[Tab / Space / Num5]"), new System.Drawing.RectangleF(infoX + 0.256f, cy, 0.185f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, System.Drawing.Color.FromArgb(255, 155, 225, 255), menuCardSmallFont);
            }
            cy += rowH;

            // 6. Coste y huecos libres
            e.Graphics.DrawText(L("Contratar:", "Hire:"), new System.Drawing.RectangleF(infoX, cy, 0.098f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
            e.Graphics.DrawText("$" + cost.ToString("N0", CultureInfo.InvariantCulture), new System.Drawing.RectangleF(infoX + 0.100f, cy, 0.115f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, affordable ? colGreen : colRed, menuInfoFont);
            e.Graphics.DrawText(L("Huecos:", "Slots:"), new System.Drawing.RectangleF(infoX + 0.220f, cy, 0.085f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, colSlate, menuInfoFont);
            string slotSummary = freeLeft + L(" libres", " free") + (fixerHireCart.Count > 0 ? (" (" + fixerHireCart.Count + L(" taxi)", " cart)")) : "");
            e.Graphics.DrawText(slotSummary, new System.Drawing.RectangleF(infoX + 0.306f, cy, 0.130f, rowH), TextAlignment.Left | TextAlignment.VerticalCenter, hasFreeSlot ? colGreen : colRed, menuCardSmallFont);
            cy += rowH + 0.004f;

            // 7. Pie de accion
            string footerText;
            System.Drawing.Color footerCol;
            if (!hasFreeSlot) {
                footerText = L("Sin huecos libres en el equipo (o maximo 3 en el taxi)", "No free squad slots left (or max 3 per taxi)");
                footerCol = colRed;
            } else if (!affordable) {
                int missing = (cartCost + cost) - cachedMenuPlayerMoney;
                footerText = L("Fondos insuficientes: faltan $", "Insufficient funds: need $") + missing.ToString("N0", CultureInfo.InvariantCulture) + L(" mas", " more");
                footerCol = colRed;
            } else if (isGroupView) {
                footerText = L("[ENTER] Ver las ", "[ENTER] Browse all ") + skinTotal + L(" skins de ", " skins in ") + groupLabel;
                footerCol = colGreen;
            } else if (isSkinView) {
                bool autoDispatch = (freeLeft <= 1 || (fixerHireCart.Count + 1) >= 3);
                footerText = autoDispatch
                    ? L("[ENTER] Anadir con esta variante y pedir taxi ahora", "[ENTER] Add with this variant & dispatch taxi now")
                    : L("[ENTER] Anadir con esta variante al pedido del taxi", "[ENTER] Add with this variant to taxi order");
                footerCol = colGreen;
            } else {
                bool hasMultiGroups = HasMultipleSkinGroups(tier);
                footerText = hasMultiGroups
                    ? L("[ENTER] Elegir faccion/categoria y skins de este rol", "[ENTER] Choose faction/category & skins for this role")
                    : L("[ENTER] Abrir skins de este rol y anadir al taxi", "[ENTER] Open skins for this role & add to taxi");
                footerCol = colGreen;
            }
            e.Graphics.DrawText(footerText, new System.Drawing.RectangleF(infoX, cy, cardW + 0.02f, 0.024f), TextAlignment.Left | TextAlignment.VerticalCenter, footerCol, menuCardSmallFont);
            return true;
        }

        private void DrawExternalDeliveryHud(GTA.GraphicsEventArgs e) {
            if (menuOpen || isCinematicActive || !frameCamValid || !cachedExtDeliveryValid) return;
            if (externalDeliveryDialogueMs <= 0.0 || string.IsNullOrEmpty(externalDeliveryDialogue)) return;

            EnsureGuardHudFont();
            e.Graphics.Scaling = FontScaling.ScreenUnits;
            float sx, sy, dist;
            if (!WorldToScreen(cachedExtDeliveryPos, out sx, out sy, out dist)) return;
            if (dist > 28.0f) return;

            float boxW = 0.44f;
            float leftX = sx - (boxW * 0.5f);
            e.Graphics.DrawText("\"" + externalDeliveryDialogue + "\"", new System.Drawing.RectangleF(leftX, sy - 0.028f, boxW, 0.022f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(255, 255, 245, 130), guardDialogueFont);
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
                string l1 = z.FixerName;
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
