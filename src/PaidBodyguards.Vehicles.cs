using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GTA;

namespace PaidBodyguardsMod {

    public partial class PaidBodyguards {

        private bool SelectGuardForVehicleAction(Vehicle veh, bool includeDriver) {
            GuardEntry g = GetSelectedGuardInVehicle(veh, includeDriver);
            if (g == null) return false;
            int idx = activeGuards.IndexOf(g);
            if (idx >= 0) selectedGuardIndex = idx;
            return true;
        }

        private void TryMakeDriverHotkey() {
            CleanupGuards();
            if (!Player.Character.isInVehicle()) { ShowMessage(L("Debes estar en un vehiculo.", "You must be in a vehicle."), 2500); return; }
            Vehicle veh = Player.Character.CurrentVehicle;
            if (veh == null) return;
            if (!SelectGuardForVehicleAction(veh, true)) { ShowMessage(L("No hay guardia en tu vehiculo.", "No guard in your vehicle."), 2500); return; }
            TryMakeSelectedGuardDriver();
        }

        private void TryTakeWheelHotkey() {
            CleanupGuards();
            if (!Player.Character.isInVehicle()) { ShowMessage(L("Debes estar en un vehiculo.", "You must be in a vehicle."), 2500); return; }
            Vehicle veh = Player.Character.CurrentVehicle;
            if (veh == null) return;
            if (!SelectGuardForVehicleAction(veh, true)) { ShowMessage(L("No hay guardia en tu vehiculo.", "No guard in your vehicle."), 2500); return; }
            TryTakeBackDriverSeat();
        }

        private void TryDriveWaypointHotkey() {
            CleanupGuards();
            GuardEntry g = GetSelectedGuard();
            if (g != null && g.DrivingToWaypoint) { CancelSelectedGuardDriving(true); return; }
            if (!Player.Character.isInVehicle()) { ShowMessage(L("Debes estar en un vehiculo con el guardia conductor.", "You must be in a vehicle with the guard driver."), 2500); return; }
            Vehicle veh = Player.Character.CurrentVehicle;
            if (veh == null) return;
            if (!SelectGuardForVehicleAction(veh, true)) { ShowMessage(L("No hay guardia en tu vehiculo.", "No guard in your vehicle."), 2500); return; }
            TryDriveSelectedToWaypoint();
        }


        private void RegroupGuards(int specificIndex) {
            CleanupGuards();
            if (activeGuards.Count == 0) {
                ShowMessage(L("No tienes guardias activos para reagrupar.", "No active guards to regroup."), 2500);
                return;
            }
            if (IsPlayerInInterior()) {
                ShowMessage(L("Sal al exterior para reagrupar guardias.", "Go outside to regroup guards."), 3000);
                return;
            }

            bool playerInVeh = false;
            Vehicle veh = null;
            try {
                playerInVeh = Player.Character.isInVehicle();
                if (playerInVeh) veh = Player.Character.CurrentVehicle;
            } catch { }
            bool storyInGroup = HasNonGuardInPlayerGroup();
            int maxPass = (playerInVeh && veh != null) ? GetMaxPassengerSeats(veh) : 0;

            int moved = 0;
            GuardEntry firstMoved = null;
            for (int i = 0; i < activeGuards.Count; i++) {
                if (specificIndex >= 0 && i != specificIndex) continue;
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;

                g.IndividualHold = false;
                g.DrivingToWaypoint = false;
                g.VehicleYieldMs = 0.0;
                if (g.EscortState != EscortVehState.None) {
                    CancelGuardEscort(g, false, false);
                }

                bool placedInCar = false;
                if (playerInVeh && veh != null && Exists(veh)) {
                    bool alreadyInVeh = false;
                    try { alreadyInVeh = g.Ped.isInVehicle(veh); } catch { }
                    if (alreadyInVeh) {
                        placedInCar = true;
                    } else {
                        // Si hay un NPC de historia en el grupo, respetar el asiento delantero derecho (0).
                        int startSeat = storyInGroup ? 1 : 0;
                        for (int seat = startSeat; seat < maxPass; seat++) {
                            Ped occ = null;
                            try { occ = veh.GetPedOnSeat((VehicleSeat)seat); } catch { }
                            if (occ == null || !Exists(occ)) {
                                WarpPedToSeat(g.Ped, veh, seat);
                                placedInCar = true;
                                break;
                            }
                        }
                    }
                }

                if (!placedInCar) {
                    try {
                        float lateral = (moved == 0) ? -1.4f : ((moved == 1) ? 1.4f : 0.0f);
                        float back = (moved >= 2) ? -3.2f : -2.2f;
                        Vector3 dest = Player.Character.GetOffsetPosition(new Vector3(lateral, back, 0.15f));
                        if (g.Ped.isInVehicle()) {
                            GTA.Native.Function.Call("WARP_CHAR_FROM_CAR_TO_COORD", g.Ped, dest.X, dest.Y, dest.Z);
                        } else {
                            g.Ped.Position = dest;
                        }
                        g.Ped.Task.ClearAll();
                    } catch { }
                }

                EnsureGuardInPlayerGroup(g, 6);
                try { g.Ped.BlockPermanentEvents = false; } catch { }
                ApplyTacticToGuard(g, currentTactic);
                if (firstMoved == null) firstMoved = g;
                moved++;
            }

            if (moved > 0) {
                ShowMessage(L("Reagrupados " + moved + " guardia(s) cerca de ti.", "Regrouped " + moved + " guard(s) near you."), 2500);
                if (firstMoved != null) GuardBanter(firstMoved, PickBanter(BanterFollowLines), "GENERIC_YES");
            } else {
                ShowMessage(L("Ningun guardia disponible para reagrupar.", "No guards available to regroup."), 2500);
            }
        }

        private void ToggleAutoRegroup() {
            enableAutoRegroup = !enableAutoRegroup;
            ShowMessage(L("Auto-reagrupar rezagados: ", "Auto-regroup stragglers: ") + (enableAutoRegroup ? "ON (" + (int)autoRegroupDistance + "m)" : "OFF"), 2200);
            PersistIniSetting("Equipo", "AutoReagruparRezagados", enableAutoRegroup ? "true" : "false");
            BuildMenuEntries();
        }

        private void ToggleEscortVehicles() {
            enableEscortVehicles = !enableEscortVehicles;
            if (!enableEscortVehicles) {
                CancelAllGuardEscorts(true);
            }
            ShowMessage(L("Escolta en vehiculo robado: ", "Stolen escort vehicle: ") + (enableEscortVehicles ? "ON" : "OFF"), 2400);
            PersistIniSetting("Equipo", "EscoltaEnVehiculoRobado", enableEscortVehicles ? "true" : "false");
            BuildMenuEntries();
        }


        private static float AbsAngleDelta(float a, float b) {
            float d = (a - b) % 360.0f;
            if (d > 180.0f) d -= 360.0f;
            if (d < -180.0f) d += 360.0f;
            return Math.Abs(d);
        }

        private bool IsGuardInTaxiArrival(GuardEntry g) {
            if (g == null) return false;
            for (int i = 0; i < taxiArrivals.Count; i++) {
                if (taxiArrivals[i] != null && taxiArrivals[i].Guards != null && taxiArrivals[i].Guards.Contains(g)) return true;
            }
            return false;
        }

        private bool IsEmergencyVehicleModel(Model m) {
            try {
                if (m == new Model("POLICE") || m == new Model("POLICE2") || m == new Model("NOOSE")
                    || m == new Model("POLPATRIOT") || m == new Model("FBI") || m == new Model("AMBULANCE")
                    || m == new Model("FIRETRUK") || m == new Model("NSTOCKADE") || m == new Model("PSTOCKADE")) {
                    return true;
                }
            } catch { }
            return false;
        }

        private bool IsVehicleReservedByMod(Vehicle v, Vehicle playerVeh, GuardEntry ignoreGuard) {
            if (v == null || !Exists(v)) return true;
            try {
                if (playerVeh != null && Exists(playerVeh) && v == playerVeh) return true;
                for (int i = 0; i < taxiArrivals.Count; i++) {
                    if (taxiArrivals[i] != null && Exists(taxiArrivals[i].Taxi) && taxiArrivals[i].Taxi == v) return true;
                }
                if (activeContract != null) {
                    if (Exists(activeContract.TargetVehicle) && activeContract.TargetVehicle == v) return true;
                    if (Exists(activeContract.EscortVehicle) && activeContract.EscortVehicle == v) return true;
                    if (activeContract.PropVehicles != null) {
                        for (int i = 0; i < activeContract.PropVehicles.Count; i++) {
                            if (Exists(activeContract.PropVehicles[i]) && activeContract.PropVehicles[i] == v) return true;
                        }
                    }
                }
                for (int i = 0; i < activeGuards.Count; i++) {
                    GuardEntry og = activeGuards[i];
                    if (og == null || og == ignoreGuard) continue;
                    if (og.EscortState != EscortVehState.None && Exists(og.EscortVehicle) && og.EscortVehicle == v) {
                        return true;
                    }
                }
            } catch { }
            return false;
        }

        private int CountFreePassengerSeats(Vehicle veh, bool reserveFrontForStory) {
            if (veh == null || !Exists(veh)) return 0;
            int maxPass = GetMaxPassengerSeats(veh);
            int startSeat = reserveFrontForStory ? 1 : 0;
            int free = 0;
            for (int seat = startSeat; seat < maxPass; seat++) {
                Ped occ = null;
                try { occ = veh.GetPedOnSeat((VehicleSeat)seat); } catch { }
                if (occ == null || !Exists(occ)) free++;
            }
            return free;
        }

        private VehicleSeat FindFreePassengerSeat(Vehicle veh) {
            if (veh == null || !Exists(veh)) return VehicleSeat.None;
            int maxPass = GetMaxPassengerSeats(veh);
            for (int seat = 0; seat < maxPass; seat++) {
                Ped occ = null;
                try { occ = veh.GetPedOnSeat((VehicleSeat)seat); } catch { }
                if (occ == null || !Exists(occ)) return (VehicleSeat)seat;
            }
            return VehicleSeat.None;
        }

        private bool IsVehicleStillUsedByOtherEscort(Vehicle v, GuardEntry ignoreGuard) {
            if (v == null || !Exists(v)) return false;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry og = activeGuards[i];
                if (og == null || og == ignoreGuard) continue;
                if (og.EscortState != EscortVehState.None && Exists(og.EscortVehicle) && og.EscortVehicle == v) {
                    return true;
                }
            }
            return false;
        }

        private void UnlockVehicleForEscort(Vehicle v) {
            if (v == null || !Exists(v)) return;
            try { v.DoorLock = DoorLock.None; } catch { }
            try { GTA.Native.Function.Call("LOCK_CAR_DOORS", v, 1); } catch { }
        }

        private void CancelGuardEscort(GuardEntry g, bool leaveVehicle, bool restoreGroupAndTactic) {
            if (g == null) return;
            Vehicle oldVeh = g.EscortVehicle;
            g.EscortState = EscortVehState.None;
            g.EscortVehicle = null;
            g.EscortSeat = VehicleSeat.None;
            g.EscortIsDriver = false;
            g.EscortFollowTaskIssued = false;
            g.EscortPassengerEnteredIssued = false;
            g.EscortLeftBehindMs = 0.0;
            g.EscortStateMs = 0.0;
            g.EscortStuckMs = 0.0;
            g.EscortOrderRefreshMs = 0.0;

            if (Exists(g.Ped) && !g.Ped.isDead) {
                try {
                    if (leaveVehicle && oldVeh != null && Exists(oldVeh) && g.Ped.isInVehicle(oldVeh)) {
                        g.Ped.Task.ClearAll();
                        g.Ped.Task.LeaveVehicle(oldVeh, true);
                    }
                } catch { }
                try {
                    g.Ped.BlockPermanentEvents = (currentTactic == TacticMode.Passive);
                    g.Ped.RelationshipGroup = RelationshipGroup.Player;
                } catch { }
                if (restoreGroupAndTactic && !g.Downed && !g.DrivingToWaypoint && g.VehicleYieldMs <= 0.0) {
                    if (!g.IndividualHold && currentTactic != TacticMode.Hold) {
                        EnsureGuardInPlayerGroup(g, 6);
                    }
                    ApplyTacticToGuard(g, g.IndividualHold ? TacticMode.Hold : currentTactic);
                }
            }

            if (oldVeh != null && Exists(oldVeh) && !IsVehicleStillUsedByOtherEscort(oldVeh, g)) {
                try { oldVeh.NoLongerNeeded(); } catch { }
            }
        }

        private void CancelAllGuardEscorts(bool leaveVehicle) {
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (g != null) {
                    g.EscortLeftBehindMs = 0.0;
                    if (g.EscortState != EscortVehState.None) {
                        CancelGuardEscort(g, leaveVehicle, true);
                    }
                }
            }
        }

        private Vehicle FindBestEscortVehicle(GuardEntry g, Vehicle playerVeh, int neededSeats) {
            if (g == null || !Exists(g.Ped)) return null;
            Vector3 origin;
            try { origin = g.Ped.Position; } catch { return null; }

            Vehicle[] candidates = null;
            try { candidates = World.GetVehicles(origin, 60.0f); } catch { candidates = null; }
            if (candidates == null || candidates.Length == 0) return null;

            Vehicle best = null;
            float bestScore = -999999.0f;

            for (int i = 0; i < candidates.Length; i++) {
                Vehicle v = candidates[i];
                if (v == null || !Exists(v)) continue;
                if (IsVehicleReservedByMod(v, playerVeh, g)) continue;
                try {
                    if (!v.isAlive || v.EngineHealth < 250.0f) continue;
                    if (!v.isOnAllWheels) continue;
                    if (v.DoorLock == DoorLock.ImpossibleToOpen) continue;
                    Model m = v.Model;
                    if (m.isBoat || m.isHelicopter || m.isPlane || m.isTrain) continue;
                    bool isBike = m.isBike;
                    if (!m.isCar && !isBike) continue;
                    if (isBike && neededSeats > 1) continue;

                    float dist = v.Position.DistanceTo(origin);
                    if (dist > 60.0f) continue;
                    if (Math.Abs(v.Position.Z - origin.Z) > 6.5f) continue;

                    float spd = v.Speed;
                    if (spd > 14.0f) continue;

                    Ped drv = null;
                    try { drv = v.GetPedOnSeat(VehicleSeat.Driver); } catch { }
                    bool isEmpty = (drv == null || !Exists(drv) || drv.isDead);
                    if (!isEmpty && IsSamePed(drv, Player.Character)) continue;

                    int maxPass = GetMaxPassengerSeats(v);
                    // Estilo juego base: prima la cercania real; ligera ventaja a vacios (~15m) si estan cerca
                    float score = 600.0f - (dist * 8.0f);
                    if (isEmpty) score += 120.0f;
                    else score -= (spd * 10.0f);

                    if (neededSeats >= 2) {
                        if (maxPass >= neededSeats) score += 140.0f;
                        else if (maxPass >= 1) score += 40.0f;
                        else score -= 120.0f;
                    } else if (maxPass >= 3) {
                        score += 25.0f;
                    }

                    if (isBike) score -= 240.0f;
                    if (IsEmergencyVehicleModel(m)) score -= 350.0f;

                    if (score > bestScore) {
                        bestScore = score;
                        best = v;
                    }
                } catch { }
            }
            return best;
        }

        private bool TryFindSharedEscortVehicle(GuardEntry g, out Vehicle sharedVeh, out VehicleSeat freeSeat) {
            sharedVeh = null;
            freeSeat = VehicleSeat.None;
            if (g == null || !Exists(g.Ped)) return false;

            Vector3 gPos;
            try { gPos = g.Ped.Position; } catch { return false; }

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry other = activeGuards[i];
                if (other == null || other == g || !other.EscortIsDriver) continue;
                if (other.EscortState != EscortVehState.SeekingVehicle
                    && other.EscortState != EscortVehState.EnteringVehicle
                    && other.EscortState != EscortVehState.WaitingPassengers
                    && other.EscortState != EscortVehState.Following) continue;
                Vehicle v = other.EscortVehicle;
                if (v == null || !Exists(v) || !v.isAlive || !v.isOnAllWheels) continue;

                try {
                    if (v.Position.DistanceTo(gPos) > 55.0f) continue;
                    if (v.Speed > 11.0f) continue;
                    int maxPass = GetMaxPassengerSeats(v);
                    if (maxPass <= 0) continue;
                    int claimed = 0;
                    for (int k = 0; k < activeGuards.Count; k++) {
                        GuardEntry pg = activeGuards[k];
                        if (pg != null && pg != g && !pg.EscortIsDriver && pg.EscortState != EscortVehState.None && Exists(pg.EscortVehicle) && pg.EscortVehicle == v) {
                            claimed++;
                        }
                    }
                    if (claimed >= maxPass) continue;
                    VehicleSeat seat = FindFreePassengerSeat(v);
                    if (seat != VehicleSeat.None) {
                        sharedVeh = v;
                        freeSeat = seat;
                        return true;
                    }
                } catch { }
            }
            return false;
        }

        private bool TryFindRoadNodeStrictlyBehindVehicle(Vehicle playerVeh, float minBehindDist, float maxBehindDist, bool checkVehicles, out Vector3 nodePos, out float nodeHeading) {
            nodePos = Vector3.Zero;
            nodeHeading = 0.0f;
            if (!Exists(playerVeh)) return false;

            Vector3 playerPos = Vector3.Zero;
            float playerHeading = 0.0f;
            try {
                playerPos = playerVeh.Position;
                playerHeading = playerVeh.Heading;
            } catch { return false; }

            // Vector adelante real en GTA IV (heading 0 -> +Y, heading 90 -> -X).
            double rad = playerHeading * (Math.PI / 180.0);
            float fwdX = -(float)Math.Sin(rad);
            float fwdY = (float)Math.Cos(rad);

            float[] backDists = new float[] { -36.0f, -46.0f, -56.0f, -68.0f };
            float[] sideOffsets = new float[] { 0.0f, -7.5f, 7.5f, -14.0f, 14.0f };

            Vector3 bestPos = Vector3.Zero;
            float bestHeading = playerHeading;
            float bestScore = -9999.0f;

            for (int di = 0; di < backDists.Length; di++) {
                for (int si = 0; si < sideOffsets.Length; si++) {
                    Vector3 probe;
                    try {
                        probe = playerVeh.GetOffsetPosition(new Vector3(sideOffsets[si], backDists[di], 0.0f));
                    } catch { continue; }

                    Vector3 candidate = Vector3.Zero;
                    float laneH = playerHeading;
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
                            laneH = (float)ph;
                            hasLaneH = true;
                        }
                    } catch { }

                    if (candidate == Vector3.Zero) continue;

                    float d = candidate.DistanceTo(playerPos);
                    if (d < minBehindDist || d > maxBehindDist) continue;
                    if (Math.Abs(candidate.Z - playerPos.Z) > 5.5f) continue;

                    // Filtro matematico estricto: exigir producto escalar negativo (100% DETRAS del coche de Niko, nunca delante ni al costado).
                    float toCandX = candidate.X - playerPos.X;
                    float toCandY = candidate.Y - playerPos.Y;
                    float len2d = (float)Math.Sqrt(toCandX * toCandX + toCandY * toCandY);
                    if (len2d < 1.0f) continue;
                    float dotFwd = (toCandX * fwdX + toCandY * fwdY) / len2d;
                    if (dotFwd > -0.35f) continue;

                    if (!IsOpenStreetForVehicle(candidate, checkVehicles)) continue;

                    float hToPlayer = ComputeHeadingFromDelta(playerPos.X - candidate.X, playerPos.Y - candidate.Y);
                    if (hToPlayer < 0.0f) hToPlayer += 360.0f;
                    float alignedH = hToPlayer;
                    if (hasLaneH) {
                        float err = AbsAngleDelta(laneH, hToPlayer);
                        alignedH = (err > 95.0f) ? ((laneH + 180.0f) % 360.0f) : laneH;
                    }

                    // Priorizar los nodos mas alineados justo detras (-dotFwd cercano a 1) y a distancia ideal ~44m.
                    float score = (-dotFwd * 100.0f) - Math.Abs(d - 44.0f);
                    if (score > bestScore) {
                        bestScore = score;
                        bestPos = candidate;
                        bestHeading = alignedH;
                    }
                }
            }

            if (bestPos != Vector3.Zero) {
                nodePos = bestPos;
                nodeHeading = bestHeading;
                return true;
            }
            return false;
        }

        private bool TryRepositionEscortCarBehindPlayer(GuardEntry driverGuard, Vehicle playerVeh) {
            if (driverGuard == null || !Exists(driverGuard.Ped) || !Exists(driverGuard.EscortVehicle)) return false;
            if (playerVeh == null || !Exists(playerVeh)) return false;
            try {
                if (!driverGuard.Ped.isInVehicle(driverGuard.EscortVehicle)) return false;
                Vector3 nodePos;
                float nodeHeading;
                if (!TryFindRoadNodeStrictlyBehindVehicle(playerVeh, 24.0f, 78.0f, true, out nodePos, out nodeHeading)) {
                    return false;
                }

                driverGuard.EscortVehicle.Position = new Vector3(nodePos.X, nodePos.Y, nodePos.Z + 0.35f);
                driverGuard.EscortVehicle.Heading = nodeHeading;
                try {
                    float matchSpd = ClampFloat(Math.Max(playerVeh.Speed, 16.0f), 16.0f, 30.0f);
                    GTA.Native.Function.Call("SET_CAR_FORWARD_SPEED", driverGuard.EscortVehicle, matchSpd);
                } catch { }
                driverGuard.EscortStuckMs = 0.0;
                driverGuard.EscortOrderRefreshMs = 9999.0;
                return true;
            } catch {
                return false;
            }
        }

        private void IssueEscortFollowTask(GuardEntry g, Vehicle escortVeh, Vector3 targetPos, float speed) {
            if (g == null || !Exists(g.Ped) || escortVeh == null || !Exists(escortVeh)) return;
            try {
                GTA.Native.Function.Call("SET_CHAR_WILL_DO_DRIVEBYS", g.Ped, true);
            } catch { }
            try {
                // TASK_CAR_MISSION_COORS_TARGET (sin _NOT_AGAINST_TRAFFIC) con drivingStyle=2:
                // ignora semaforos y reglas de transito para seguir justo detras de Niko por cualquier carril o atajo.
                GTA.Native.Function.Call(
                    "TASK_CAR_MISSION_COORS_TARGET",
                    g.Ped, escortVeh, targetPos.X, targetPos.Y, targetPos.Z,
                    4, speed, 2, 3, 8);
                g.EscortFollowTaskIssued = true;
                g.EscortOrderRefreshMs = 0.0;
            } catch {
                try {
                    g.Ped.Task.DriveTo(escortVeh, Player.Character, speed, false, false);
                    g.EscortFollowTaskIssued = true;
                    g.EscortOrderRefreshMs = 0.0;
                } catch { }
            }
        }

        private void UpdateGuardEscortVehicles(double deltaMs) {
            if (activeGuards.Count == 0) return;
            if (isCinematicActive || cinematicGraceMs > 0.0 || (!menuOpen && !Player.CanControlCharacter) || IsPlayerInInterior()) return;
            if (currentTactic == TacticMode.Hold || healStage != HealStage.None || reviveStage != 0) {
                CancelAllGuardEscorts(true);
                return;
            }

            bool playerInVeh = false;
            Vehicle playerVeh = null;
            bool playerOnLandVeh = false;
            float playerSpeed = 0.0f;
            Vector3 playerPos = Vector3.Zero;
            try {
                playerPos = Player.Character.Position;
                playerInVeh = Player.Character.isInVehicle();
                if (playerInVeh) {
                    playerVeh = Player.Character.CurrentVehicle;
                    if (playerVeh != null && Exists(playerVeh)) {
                        Model pm = playerVeh.Model;
                        playerOnLandVeh = (pm.isCar || pm.isBike) && !pm.isBoat && !pm.isHelicopter && !pm.isPlane && !pm.isTrain;
                        playerSpeed = playerVeh.Speed;
                    }
                }
            } catch { }

            if (!enableEscortVehicles || !playerInVeh || !playerOnLandVeh || playerVeh == null || !Exists(playerVeh)) {
                HandleEscortExitWhenPlayerOnFoot(deltaMs);
                return;
            }
            lastEscortPlayerVehicle = playerVeh;

            bool storyInGroup = HasNonGuardInPlayerGroup();
            int freePlayerSeats = CountFreePassengerSeats(playerVeh, storyInGroup);

            escortScanMs += deltaMs;
            if (escortScanMs < 350.0) return;
            double stepMs = escortScanMs;
            escortScanMs = 0.0;

            // Si Niko volvio a subir a un coche mientras la escolta venia aparcando, retomar Following sin cortes.
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (g != null && g.EscortState == EscortVehState.Parking) {
                    g.EscortState = EscortVehState.Following;
                    g.EscortStateMs = 0.0;
                    g.EscortStuckMs = 0.0;
                    g.EscortFollowTaskIssued = false;
                }
            }

            List<GuardEntry> overflow = CollectEscortOverflowGuards(playerVeh, stepMs);
            AssignOverflowGuardsToEscortCars(overflow, playerVeh, playerPos, playerSpeed, freePlayerSeats, stepMs);

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (g == null || g.EscortState == EscortVehState.None) continue;
                if (!IsGuardAvailable(g)) {
                    CancelGuardEscort(g, false, false);
                    continue;
                }

                g.EscortStateMs += stepMs;
                Vehicle ev = g.EscortVehicle;
                bool vehValid = (ev != null && Exists(ev) && ev.isAlive && ev.EngineHealth >= 160.0f);

                if (g.EscortState == EscortVehState.SeekingVehicle || g.EscortState == EscortVehState.EnteringVehicle) {
                    UpdateEscortSeekingState(g, ev, vehValid, stepMs);
                } else if (g.EscortState == EscortVehState.BoardingPassenger || g.EscortState == EscortVehState.WaitingPassengers) {
                    UpdateEscortBoardingState(g, ev, vehValid, stepMs);
                } else if (g.EscortState == EscortVehState.Following) {
                    UpdateEscortFollowingState(g, ev, vehValid, playerVeh, playerPos, playerSpeed, stepMs);
                } else if (g.EscortState == EscortVehState.Exiting) {
                    bool stillInCar = false;
                    try { stillInCar = Exists(ev) && g.Ped.isInVehicle(ev); } catch { }
                    if (!stillInCar || g.EscortStateMs >= 2600.0) {
                        CancelGuardEscort(g, false, true);
                    }
                }
            }

            // Si Niko arranco y dejo atras a companeros que no alcanzaron a subir a ningun coche (ej. coche de 2 puertas),
            // teletransportarlos en un coche escolta detras de Niko estilo refuerzos de Dwayne (~42-60m).
            TryWarpStrandedGuardsInEscortCar(overflow, playerVeh, playerPos, playerSpeed);
        }

        private void BeginEscortVehicleDismount(Vehicle ev) {
            if (!Exists(ev)) return;
            for (int k = 0; k < activeGuards.Count; k++) {
                GuardEntry og = activeGuards[k];
                if (og == null || og.EscortState == EscortVehState.None || og.EscortVehicle != ev) continue;
                og.EscortState = EscortVehState.Exiting;
                og.EscortStateMs = 0.0;
                og.EscortStuckMs = 0.0;
                try {
                    if (Exists(og.Ped) && !og.Ped.isDead && og.Ped.isInVehicle(ev)) {
                        if (og.EscortIsDriver) {
                            GTA.Native.Function.Call("SET_DRIVE_TASK_CRUISE_SPEED", og.Ped, 0.0f);
                            GTA.Native.Function.Call("TASK_CAR_TEMP_ACTION", og.Ped, ev, 1, 700);
                        }
                        og.Ped.Task.LeaveVehicle(ev, true);
                    }
                } catch { }
            }
        }

        private Vector3 ComputeEscortParkTarget(Vector3 playerPos) {
            Vector3 target = playerPos;
            try {
                if (Exists(lastEscortPlayerVehicle) && lastEscortPlayerVehicle.Position.DistanceTo(playerPos) <= 38.0f) {
                    Vector3 behind = lastEscortPlayerVehicle.GetOffsetPosition(new Vector3(0.0f, -7.2f, 0.0f));
                    Vector3 st = World.GetNextPositionOnStreet(behind);
                    if (st != Vector3.Zero && st.DistanceTo(behind) <= 7.5f) target = st;
                    else target = behind;
                } else {
                    Vector3 st = World.GetNextPositionOnStreet(playerPos);
                    if (st != Vector3.Zero && st.DistanceTo(playerPos) <= 16.0f) target = st;
                }
            } catch { }
            return target;
        }

        private void HandleEscortExitWhenPlayerOnFoot(double deltaMs) {
            Vector3 playerPos = Vector3.Zero;
            bool inShootout = lastGuardsInCombat;
            try {
                playerPos = Player.Character.Position;
                if (Player.Character.isShooting) inShootout = true;
            } catch { }
            Vector3 parkTarget = ComputeEscortParkTarget(playerPos);

            // 1) Gestionar conductores escolta: si aun vienen lejos (> 11.5m), acercan y aparcan detras del coche de Niko antes de bajar.
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (g == null) continue;
                g.EscortLeftBehindMs = 0.0;
                if (g.EscortState == EscortVehState.None) continue;

                Vehicle ev = g.EscortVehicle;
                bool inEscortCar = false;
                try { inEscortCar = Exists(g.Ped) && !g.Ped.isDead && Exists(ev) && ev.isAlive && g.Ped.isInVehicle(ev); } catch { }

                if (g.EscortState == EscortVehState.Exiting) {
                    g.EscortStateMs += deltaMs;
                    if (!inEscortCar || g.EscortStateMs >= 2600.0) {
                        CancelGuardEscort(g, false, true);
                    }
                    continue;
                }

                // Si aun no habia subido al coche escolta (Seeking/Entering/Boarding/Waiting), cancelar de inmediato
                if (g.EscortState != EscortVehState.Following && g.EscortState != EscortVehState.Parking) {
                    CancelGuardEscort(g, false, true);
                    continue;
                }

                if (!inEscortCar) {
                    CancelGuardEscort(g, false, true);
                    continue;
                }

                if (!g.EscortIsDriver) continue;

                float dPark = 0.0f;
                float dPlayer = 0.0f;
                float evSpd = 0.0f;
                try {
                    dPark = ev.Position.DistanceTo(parkTarget);
                    dPlayer = ev.Position.DistanceTo(playerPos);
                    evSpd = ev.Speed;
                } catch { }

                float stopDist = inShootout ? 17.5f : 11.5f;

                if (g.EscortState == EscortVehState.Following) {
                    if (dPark <= stopDist || dPlayer <= (stopDist + 1.5f)) {
                        BeginEscortVehicleDismount(ev);
                    } else {
                        g.EscortState = EscortVehState.Parking;
                        g.EscortStateMs = 0.0;
                        g.EscortStuckMs = 0.0;
                        g.EscortOrderRefreshMs = 0.0;
                        // Marcar tambien a sus pasajeros como Parking para que esperen dentro hasta frenar detras de Niko
                        for (int k = 0; k < activeGuards.Count; k++) {
                            GuardEntry mate = activeGuards[k];
                            if (mate != null && mate != g && mate.EscortVehicle == ev && mate.EscortState == EscortVehState.Following) {
                                mate.EscortState = EscortVehState.Parking;
                                mate.EscortStateMs = 0.0;
                            }
                        }
                        try {
                            float spd = (dPark > 28.0f) ? (inShootout ? 21.0f : 17.5f) : 11.0f;
                            GTA.Native.Function.Call(
                                "TASK_CAR_MISSION_COORS_TARGET_NOT_AGAINST_TRAFFIC",
                                g.Ped, ev, parkTarget.X, parkTarget.Y, parkTarget.Z,
                                4, spd, 2, 4, 10);
                        } catch { }
                    }
                    continue;
                }

                // Estado Parking activo: acercarse suavemente hasta detras del coche de Niko
                g.EscortStateMs += deltaMs;
                if (evSpd < 0.8f) g.EscortStuckMs += deltaMs;
                else g.EscortStuckMs = 0.0;

                if (dPark <= stopDist || dPlayer <= (stopDist + 1.5f) || g.EscortStuckMs >= 3200.0 || g.EscortStateMs >= 15000.0) {
                    BeginEscortVehicleDismount(ev);
                    continue;
                }

                g.EscortOrderRefreshMs += deltaMs;
                float approachSpd = (dPark > 28.0f) ? (inShootout ? 21.0f : 17.5f) : ((dPark > 16.0f) ? 12.0f : 7.5f);
                try {
                    if (g.EscortOrderRefreshMs >= 1400.0) {
                        g.EscortOrderRefreshMs = 0.0;
                        GTA.Native.Function.Call(
                            "TASK_CAR_MISSION_COORS_TARGET_NOT_AGAINST_TRAFFIC",
                            g.Ped, ev, parkTarget.X, parkTarget.Y, parkTarget.Z,
                            4, approachSpd, 2, 4, 10);
                    } else {
                        GTA.Native.Function.Call("SET_DRIVE_TASK_CRUISE_SPEED", g.Ped, approachSpd);
                    }
                } catch { }
            }

            // 2) Pasajeros huerfanos cuyo conductor ya no esta en Parking: desmontar limpiamente
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (g == null || g.EscortIsDriver || (g.EscortState != EscortVehState.Following && g.EscortState != EscortVehState.Parking)) continue;
                bool driverParking = false;
                for (int k = 0; k < activeGuards.Count; k++) {
                    GuardEntry dg = activeGuards[k];
                    if (dg != null && dg.EscortIsDriver && dg.EscortVehicle == g.EscortVehicle && dg.EscortState == EscortVehState.Parking) {
                        driverParking = true;
                        break;
                    }
                }
                if (!driverParking) {
                    if (Exists(g.EscortVehicle)) BeginEscortVehicleDismount(g.EscortVehicle);
                    else CancelGuardEscort(g, false, true);
                }
            }
        }

        private List<GuardEntry> CollectEscortOverflowGuards(Vehicle playerVeh, double stepMs) {
            List<GuardEntry> overflow = new List<GuardEntry>();
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (g == null) continue;
                if (g.EscortRetryCooldownMs > 0.0) {
                    g.EscortRetryCooldownMs = Math.Max(0.0, g.EscortRetryCooldownMs - stepMs);
                }
                if (!IsGuardAvailable(g) || g.IndividualHold || g.DrivingToWaypoint || g.VehicleYieldMs > 0.0 || IsGuardInTaxiArrival(g)) {
                    g.EscortLeftBehindMs = 0.0;
                    continue;
                }
                bool inPlayerCar = false;
                try { inPlayerCar = g.Ped.isInVehicle(playerVeh); } catch { }
                if (inPlayerCar) {
                    g.EscortLeftBehindMs = 0.0;
                    if (g.EscortState != EscortVehState.None) CancelGuardEscort(g, false, true);
                    continue;
                }
                overflow.Add(g);
            }
            return overflow;
        }

        private void AssignOverflowGuardsToEscortCars(List<GuardEntry> overflow, Vehicle playerVeh, Vector3 playerPos, float playerSpeed, int freePlayerSeats, double stepMs) {
            int readyToStealCount = 0;
            for (int i = 0; i < overflow.Count; i++) {
                GuardEntry g = overflow[i];
                if (g.EscortState != EscortVehState.None) {
                    // Seguir acumulando tiempo de rezago mientras intenta subir sin exito (para activar warp si Niko arranca)
                    if (g.EscortState != EscortVehState.Following && g.EscortState != EscortVehState.Exiting) {
                        g.EscortLeftBehindMs += stepMs;
                    }
                    continue;
                }
                float d = 0.0f;
                try { d = g.Ped.Position.DistanceTo(playerPos); } catch { }
                bool noRoom = (freePlayerSeats == 0);
                bool leftBehind = (d > 13.5f && (playerSpeed > 4.0f || d > 22.0f));
                if (noRoom || leftBehind) {
                    // En coches de 2 puertas llenos, desacoplar de inmediato de Player.Group para evitar que den vueltas alrededor del coche de Niko.
                    if (noRoom) RemoveGuardFromPlayerGroup(g);
                    g.EscortLeftBehindMs += stepMs;
                    double triggerMs = noRoom ? 350.0 : 900.0;
                    if (g.EscortRetryCooldownMs <= 0.0 && g.EscortLeftBehindMs >= triggerMs) readyToStealCount++;
                } else if (freePlayerSeats > 0 && d <= 11.5f && playerSpeed < 2.5f) {
                    g.EscortLeftBehindMs = 0.0;
                }
            }
            if (readyToStealCount <= 0) return;

            for (int i = 0; i < overflow.Count; i++) {
                GuardEntry g = overflow[i];
                if (g.EscortState != EscortVehState.None || g.EscortRetryCooldownMs > 0.0) continue;
                double triggerMs = (freePlayerSeats == 0) ? 350.0 : 900.0;
                if (g.EscortLeftBehindMs < triggerMs) continue;

                Vehicle sharedVeh;
                VehicleSeat sharedSeat;
                if (TryFindSharedEscortVehicle(g, out sharedVeh, out sharedSeat)) {
                    try {
                        UnlockVehicleForEscort(sharedVeh);
                        RemoveGuardFromPlayerGroup(g);
                        g.Ped.RelationshipGroup = RelationshipGroup.Player;
                        g.Ped.BlockPermanentEvents = true;
                        g.Ped.Task.ClearAll();
                        g.EscortState = EscortVehState.BoardingPassenger;
                        g.EscortVehicle = sharedVeh;
                        g.EscortSeat = sharedSeat;
                        g.EscortIsDriver = false;
                        g.EscortPassengerEnteredIssued = false;
                        g.EscortStateMs = 0.0;
                        g.EscortStuckMs = 0.0;
                        g.EscortOrderRefreshMs = 0.0;
                        if (g.Ped.Position.DistanceTo(sharedVeh.Position) <= 5.5f) {
                            g.EscortPassengerEnteredIssued = true;
                            GTA.Native.Function.Call("TASK_ENTER_CAR_AS_PASSENGER", g.Ped, sharedVeh, 12000, (int)sharedSeat);
                        } else {
                            g.Ped.Task.RunTo(sharedVeh.Position, false);
                        }
                        continue;
                    } catch { }
                }

                Vehicle chosen = FindBestEscortVehicle(g, playerVeh, readyToStealCount);
                if (chosen != null && Exists(chosen)) {
                    try {
                        UnlockVehicleForEscort(chosen);
                        RemoveGuardFromPlayerGroup(g);
                        g.Ped.RelationshipGroup = RelationshipGroup.Player;
                        g.Ped.BlockPermanentEvents = true;
                        g.Ped.Task.ClearAll();
                        g.EscortVehicle = chosen;
                        g.EscortSeat = VehicleSeat.Driver;
                        g.EscortIsDriver = true;
                        g.EscortFollowTaskIssued = false;
                        g.EscortStateMs = 0.0;
                        g.EscortStuckMs = 0.0;
                        g.EscortOrderRefreshMs = 0.0;
                        try { g.EscortLastHeading = chosen.Heading; } catch { g.EscortLastHeading = 0.0f; }

                        if (g.Ped.Position.DistanceTo(chosen.Position) <= 5.5f) {
                            g.EscortState = EscortVehState.EnteringVehicle;
                            GTA.Native.Function.Call("TASK_ENTER_CAR_AS_DRIVER", g.Ped, chosen, 12000);
                        } else {
                            g.EscortState = EscortVehState.SeekingVehicle;
                            g.Ped.Task.RunTo(chosen.Position, false);
                        }
                        GuardBanter(g, PickBanter(BanterEscortCarLines), "GENERIC_YES");
                    } catch { }
                } else {
                    g.EscortRetryCooldownMs = 1800.0;
                }
            }
        }

        private void UpdateEscortSeekingState(GuardEntry g, Vehicle ev, bool vehValid, double stepMs) {
            if (!vehValid || !ev.isOnAllWheels) {
                CancelGuardEscort(g, false, true);
                g.EscortRetryCooldownMs = 1200.0;
                return;
            }
            bool inCar = false;
            bool isDrv = false;
            try {
                inCar = g.Ped.isInVehicle(ev);
                if (inCar) isDrv = IsPedDriver(g.Ped, ev);
            } catch { }

            if (inCar && isDrv) {
                EnterEscortDriverReadyState(g, ev);
                return;
            }

            float distToCar = 999f;
            try { distToCar = g.Ped.Position.DistanceTo(ev.Position); } catch { }

            if (g.EscortState == EscortVehState.EnteringVehicle) {
                if (distToCar > 22.0f || g.EscortStateMs > 12500.0) {
                    CancelGuardEscort(g, false, true);
                    g.EscortRetryCooldownMs = 1500.0;
                }
                return;
            }

            if (distToCar > 70.0f || g.EscortStateMs > 10000.0) {
                CancelGuardEscort(g, false, true);
                g.EscortRetryCooldownMs = 1500.0;
                return;
            }

            if (distToCar <= 5.5f) {
                UnlockVehicleForEscort(ev);
                g.EscortState = EscortVehState.EnteringVehicle;
                g.EscortStateMs = 0.0;
                try {
                    g.Ped.Task.ClearAll();
                    GTA.Native.Function.Call("TASK_ENTER_CAR_AS_DRIVER", g.Ped, ev, 12000);
                } catch {
                    try { g.Ped.Task.EnterVehicle(ev, VehicleSeat.Driver); } catch { }
                }
            } else {
                g.EscortOrderRefreshMs += stepMs;
                if (g.EscortOrderRefreshMs >= 1200.0) {
                    g.EscortOrderRefreshMs = 0.0;
                    try { g.Ped.Task.RunTo(ev.Position, false); } catch { }
                }
            }
        }

        private void UpdateEscortBoardingState(GuardEntry g, Vehicle ev, bool vehValid, double stepMs) {
            if (g.EscortState == EscortVehState.WaitingPassengers) {
                if (!vehValid) {
                    CancelGuardEscort(g, true, true);
                    g.EscortRetryCooldownMs = 1200.0;
                    return;
                }
                bool anyStillBoarding = false;
                for (int k = 0; k < activeGuards.Count; k++) {
                    GuardEntry mate = activeGuards[k];
                    if (mate != null && mate != g && mate.EscortState == EscortVehState.BoardingPassenger && Exists(mate.EscortVehicle) && mate.EscortVehicle == ev) {
                        float md = 999f;
                        try { md = mate.Ped.Position.DistanceTo(ev.Position); } catch { }
                        if (md <= 28.0f) { anyStillBoarding = true; break; }
                    }
                }
                if (!anyStillBoarding || g.EscortStateMs >= 5000.0) {
                    g.EscortState = EscortVehState.Following;
                    g.EscortStateMs = 0.0;
                    g.EscortFollowTaskIssued = false;
                }
                return;
            }

            // BoardingPassenger
            if (!vehValid) {
                CancelGuardEscort(g, false, true);
                g.EscortRetryCooldownMs = 1200.0;
                return;
            }
            bool inCar = false;
            try { inCar = g.Ped.isInVehicle(ev); } catch { }
            if (inCar) {
                try { GTA.Native.Function.Call("SET_CHAR_WILL_DO_DRIVEBYS", g.Ped, true); } catch { }
                g.EscortState = EscortVehState.Following;
                g.EscortStateMs = 0.0;
                return;
            }
            float distToCar = 999f;
            try { distToCar = g.Ped.Position.DistanceTo(ev.Position); } catch { }
            if (distToCar > 55.0f || g.EscortStateMs > 12000.0 || ev.Speed > 13.0f) {
                CancelGuardEscort(g, false, true);
                g.EscortRetryCooldownMs = 1500.0;
                return;
            }
            if (!g.EscortPassengerEnteredIssued) {
                if (distToCar <= 5.5f) {
                    UnlockVehicleForEscort(ev);
                    g.EscortPassengerEnteredIssued = true;
                    try {
                        VehicleSeat useSeat = (g.EscortSeat != VehicleSeat.None) ? g.EscortSeat : FindFreePassengerSeat(ev);
                        if (useSeat != VehicleSeat.None) {
                            g.Ped.Task.ClearAll();
                            GTA.Native.Function.Call("TASK_ENTER_CAR_AS_PASSENGER", g.Ped, ev, 12000, (int)useSeat);
                        }
                    } catch { }
                } else {
                    g.EscortOrderRefreshMs += stepMs;
                    if (g.EscortOrderRefreshMs >= 1200.0) {
                        g.EscortOrderRefreshMs = 0.0;
                        try { g.Ped.Task.RunTo(ev.Position, false); } catch { }
                    }
                }
            }
        }

        private void UpdateEscortFollowingState(GuardEntry g, Vehicle ev, bool vehValid, Vehicle playerVeh, Vector3 playerPos, float playerSpeed, double stepMs) {
            if (!vehValid) {
                CancelGuardEscort(g, true, true);
                g.EscortRetryCooldownMs = 1200.0;
                return;
            }
            bool inCar = false;
            try { inCar = g.Ped.isInVehicle(ev); } catch { }
            if (!inCar) {
                CancelGuardEscort(g, false, true);
                g.EscortRetryCooldownMs = 1500.0;
                return;
            }

            if (!g.EscortIsDriver) {
                bool hasDriverGuard = false;
                for (int k = 0; k < activeGuards.Count; k++) {
                    GuardEntry dg = activeGuards[k];
                    if (dg != null && dg != g && dg.EscortIsDriver && dg.EscortState == EscortVehState.Following && Exists(dg.EscortVehicle) && dg.EscortVehicle == ev) {
                        hasDriverGuard = true;
                        break;
                    }
                }
                if (!hasDriverGuard) {
                    CancelGuardEscort(g, true, true);
                    g.EscortRetryCooldownMs = 1200.0;
                }
                return;
            }

            float distToPlayer = 999f;
            float evSpeed = 0.0f;
            bool onWheels = true;
            float curHeading = g.EscortLastHeading;
            try {
                distToPlayer = ev.Position.DistanceTo(playerPos);
                evSpeed = ev.Speed;
                onWheels = ev.isOnAllWheels;
                curHeading = ev.Heading;
            } catch { }

            if (!onWheels) g.EscortStuckMs += stepMs * 1.5;
            else if (evSpeed < 1.0f && distToPlayer > 22.0f) g.EscortStuckMs += stepMs;
            else g.EscortStuckMs = 0.0;

            if (!onWheels && g.EscortStuckMs >= 2500.0) {
                CancelGuardEscort(g, true, true);
                g.EscortRetryCooldownMs = 1200.0;
                return;
            }

            if (distToPlayer > escortRegroupDistance) {
                if (TryRepositionEscortCarBehindPlayer(g, playerVeh)) {
                    g.EscortFollowTaskIssued = false;
                    return;
                }
                if (distToPlayer > escortRegroupDistance + 120.0f) {
                    CancelGuardEscort(g, true, true);
                    return;
                }
            }

            if (g.EscortStuckMs >= 3000.0) {
                if (distToPlayer > 45.0f && TryRepositionEscortCarBehindPlayer(g, playerVeh)) {
                    g.EscortFollowTaskIssued = false;
                    return;
                }
                if (g.EscortStuckMs >= 7500.0) {
                    CancelGuardEscort(g, true, true);
                    g.EscortRetryCooldownMs = 1200.0;
                    return;
                }
                try {
                    Vector3 backPos = ev.GetOffsetPosition(new Vector3(3.5f, -12.0f, 0.0f));
                    GTA.Native.Function.Call("TASK_CAR_MISSION_COORS_TARGET", g.Ped, ev, backPos.X, backPos.Y, backPos.Z, 4, 9.0f, 2, 5, 10);
                    g.EscortFollowTaskIssued = false;
                } catch { }
                g.EscortLastHeading = curHeading;
                return;
            }

            float turnDeg = AbsAngleDelta(curHeading, g.EscortLastHeading);
            g.EscortLastHeading = curHeading;

            // Punto objetivo: justo detras del coche de Niko a una distancia prudente (10.5m).
            Vector3 trailTarget = playerPos;
            try { trailTarget = playerVeh.GetOffsetPosition(new Vector3(0.0f, -10.5f, 0.0f)); } catch { }
            float distToTrail = 999f;
            try { distToTrail = ev.Position.DistanceTo(trailTarget); } catch { }

            if ((distToTrail <= 5.5f || distToPlayer <= 13.5f) && playerSpeed < 2.5f) {
                try {
                    GTA.Native.Function.Call("SET_DRIVE_TASK_CRUISE_SPEED", g.Ped, 0.0f);
                    GTA.Native.Function.Call("TASK_CAR_TEMP_ACTION", g.Ped, ev, 1, 550);
                } catch { }
                g.EscortFollowTaskIssued = false;
                return;
            }

            float targetSpeed;
            if (distToPlayer > 45.0f) {
                targetSpeed = driveSpeedStraightMax;
            } else if (distToPlayer > 22.0f) {
                targetSpeed = ClampFloat(playerSpeed + 12.0f, 24.0f, Math.Max(driveSpeedFast, playerSpeed + 12.0f));
            } else if (distToPlayer < 11.5f) {
                // Demasiado pegado al parachoques trasero de Niko: moderar velocidad para mantener distancia prudente.
                targetSpeed = Math.Max(4.0f, playerSpeed - 2.0f);
            } else {
                targetSpeed = ClampFloat(playerSpeed + 2.5f, 12.0f, Math.Max(36.0f, playerSpeed + 4.0f));
            }
            if (turnDeg > 18.0f) targetSpeed = Math.Min(targetSpeed, 21.0f);
            else if (turnDeg > 11.0f) targetSpeed = Math.Min(targetSpeed, 27.0f);

            g.EscortOrderRefreshMs += stepMs;
            if (!g.EscortFollowTaskIssued || g.EscortOrderRefreshMs >= 700.0) {
                IssueEscortFollowTask(g, ev, trailTarget, targetSpeed);
            } else {
                try { GTA.Native.Function.Call("SET_DRIVE_TASK_CRUISE_SPEED", g.Ped, targetSpeed); } catch { }
            }
        }

        private void TryWarpStrandedGuardsInEscortCar(List<GuardEntry> overflow, Vehicle playerVeh, Vector3 playerPos, float playerSpeed) {
            if (overflow == null || overflow.Count == 0 || !Exists(playerVeh)) return;

            List<GuardEntry> stranded = new List<GuardEntry>();
            bool triggerWarp = false;
            for (int i = 0; i < overflow.Count; i++) {
                GuardEntry g = overflow[i];
                if (g == null || !IsGuardAvailable(g)) continue;
                if (g.EscortState == EscortVehState.Following || g.EscortState == EscortVehState.Exiting) continue;
                // Si el guardia ya logro sentarse dentro de un coche escolta, conservar ese coche
                if (Exists(g.EscortVehicle)) {
                    bool alreadyIn = false;
                    try { alreadyIn = g.Ped.isInVehicle(g.EscortVehicle); } catch { }
                    if (alreadyIn) continue;
                }

                float d = 0.0f;
                try { d = g.Ped.Position.DistanceTo(playerPos); } catch { }
                stranded.Add(g);

                if ((d >= 75.0f && playerSpeed > 2.5f)
                    || d >= 95.0f
                    || (g.EscortLeftBehindMs >= 6500.0 && d >= 35.0f && playerSpeed > 4.0f)) {
                    triggerWarp = true;
                }
            }
            if (!triggerWarp || stranded.Count == 0) return;

            // 1) Si ya hay un coche escolta activo conducido por otro companero con asiento libre, subirlos a ese mismo coche.
            GuardEntry activeDriver = null;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry dg = activeGuards[i];
                if (dg != null && dg.EscortIsDriver && dg.EscortState == EscortVehState.Following && Exists(dg.EscortVehicle) && dg.EscortVehicle.isAlive) {
                    activeDriver = dg;
                    break;
                }
            }
            if (activeDriver != null) {
                Vehicle sharedEv = activeDriver.EscortVehicle;
                for (int i = stranded.Count - 1; i >= 0; i--) {
                    VehicleSeat seat = FindFreePassengerSeat(sharedEv);
                    if (seat == VehicleSeat.None) break;
                    GuardEntry sg = stranded[i];
                    try {
                        RemoveGuardFromPlayerGroup(sg);
                        sg.Ped.RelationshipGroup = RelationshipGroup.Player;
                        sg.Ped.BlockPermanentEvents = true;
                        sg.Ped.Task.ClearAll();
                        sg.Ped.WarpIntoVehicle(sharedEv, seat);
                        try { GTA.Native.Function.Call("SET_CHAR_WILL_DO_DRIVEBYS", sg.Ped, true); } catch { }
                        sg.EscortVehicle = sharedEv;
                        sg.EscortSeat = seat;
                        sg.EscortIsDriver = false;
                        sg.EscortState = EscortVehState.Following;
                        sg.EscortStateMs = 0.0;
                        sg.EscortLeftBehindMs = 0.0;
                        sg.EscortStuckMs = 0.0;
                        stranded.RemoveAt(i);
                    } catch { }
                }
                try {
                    if (sharedEv.Position.DistanceTo(playerPos) > 95.0f) {
                        TryRepositionEscortCarBehindPlayer(activeDriver, playerVeh);
                        activeDriver.EscortFollowTaskIssued = false;
                    }
                } catch { }
                if (stranded.Count == 0) return;
            }

            // 2) Ningun coche escolta con sitio: spawnear coche urbano de 4 puertas ESTRICTAMENTE detras de Niko (~34-70m, estilo Dwayne) con todos los rezagados dentro.
            Vector3 nodePos;
            float nodeHeading;
            if (!TryFindRoadNodeStrictlyBehindVehicle(playerVeh, 24.0f, 78.0f, true, out nodePos, out nodeHeading)) {
                return;
            }

            string[] escortModels = new string[] { "SENTINEL", "SCHAFTER", "ORACLE", "ADMIRAL", "PRIMO", "SULTAN", "DILETTANTE", "EMPEROR" };
            Vehicle spawnedCar = null;
            try {
                Model m = new Model(escortModels[rng.Next(escortModels.Length)]);
                if (!m.isValid) m = new Model("SENTINEL");
                spawnedCar = World.CreateVehicle(m, new Vector3(nodePos.X, nodePos.Y, nodePos.Z + 0.35f));
                if (!Exists(spawnedCar)) return;
                spawnedCar.isRequiredForMission = true;
                spawnedCar.DoorLock = DoorLock.None;
                spawnedCar.EngineRunning = true;

                spawnedCar.Heading = nodeHeading;
                GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", spawnedCar);

                VehicleSeat[] seats = new VehicleSeat[] { VehicleSeat.Driver, VehicleSeat.RightFront, VehicleSeat.LeftRear, VehicleSeat.RightRear };
                for (int i = 0; i < stranded.Count && i < seats.Length; i++) {
                    GuardEntry sg = stranded[i];
                    RemoveGuardFromPlayerGroup(sg);
                    sg.Ped.RelationshipGroup = RelationshipGroup.Player;
                    sg.Ped.BlockPermanentEvents = true;
                    sg.Ped.Task.ClearAll();
                    sg.Ped.WarpIntoVehicle(spawnedCar, seats[i]);
                    try { GTA.Native.Function.Call("SET_CHAR_WILL_DO_DRIVEBYS", sg.Ped, true); } catch { }
                    sg.EscortVehicle = spawnedCar;
                    sg.EscortSeat = seats[i];
                    sg.EscortIsDriver = (i == 0);
                    sg.EscortState = EscortVehState.Following;
                    sg.EscortStateMs = 0.0;
                    sg.EscortLeftBehindMs = 0.0;
                    sg.EscortStuckMs = 0.0;
                    sg.EscortFollowTaskIssued = false;
                    sg.EscortLastHeading = nodeHeading;
                }

                float matchSpd = ClampFloat(Math.Max(playerSpeed, 16.0f), 16.0f, 30.0f);
                try { GTA.Native.Function.Call("SET_CAR_FORWARD_SPEED", spawnedCar, matchSpd); } catch { }
                Vector3 trailPt = playerPos;
                try { trailPt = playerVeh.GetOffsetPosition(new Vector3(0.0f, -10.5f, 0.0f)); } catch { }
                IssueEscortFollowTask(stranded[0], spawnedCar, trailPt, ClampFloat(playerSpeed + 12.0f, 24.0f, Math.Max(driveSpeedFast, playerSpeed + 12.0f)));
                GuardBanter(stranded[0], PickBanter(BanterEscortCarLines), "GENERIC_YES");
            } catch {
                try { if (Exists(spawnedCar)) spawnedCar.NoLongerNeeded(); } catch { }
            }
        }

        private void EnterEscortDriverReadyState(GuardEntry g, Vehicle ev) {
            try { GTA.Native.Function.Call("SET_CHAR_WILL_DO_DRIVEBYS", g.Ped, true); } catch { }
            bool hasBoardingMate = false;
            for (int k = 0; k < activeGuards.Count; k++) {
                GuardEntry mate = activeGuards[k];
                if (mate != null && mate != g && mate.EscortState == EscortVehState.BoardingPassenger && Exists(mate.EscortVehicle) && mate.EscortVehicle == ev) {
                    hasBoardingMate = true;
                    break;
                }
            }
            g.EscortState = hasBoardingMate ? EscortVehState.WaitingPassengers : EscortVehState.Following;
            g.EscortStateMs = 0.0;
            g.EscortStuckMs = 0.0;
            g.EscortFollowTaskIssued = false;
            try { g.EscortLastHeading = ev.Heading; } catch { }
        }

        private void UpdateAutoRegroupStragglers(double deltaMs) {
            if (!enableAutoRegroup || activeGuards.Count == 0 || menuOpen) {
                autoRegroupScanMs = 0.0;
                return;
            }

            if (isCinematicActive || (!menuOpen && !Player.CanControlCharacter)) {
                cinematicGraceMs = 6000.0;
                autoRegroupScanMs = 0.0;
                return;
            }
            if (cinematicGraceMs > 0.0) {
                cinematicGraceMs = Math.Max(0.0, cinematicGraceMs - deltaMs);
                autoRegroupScanMs = 0.0;
                return;
            }

            autoRegroupScanMs += deltaMs;
            if (autoRegroupScanMs < 2000.0) return;
            autoRegroupScanMs = 0.0;

            if (currentTactic == TacticMode.Hold) return;
            if (healStage != HealStage.None || reviveStage != 0) return;
            if (!Player.CanControlCharacter) return;
            if (IsPlayerInInterior()) return;

            bool playerInVeh = false;
            Vehicle veh = null;
            try {
                playerInVeh = Player.Character.isInVehicle();
                if (playerInVeh) veh = Player.Character.CurrentVehicle;
            } catch { }
            bool storyInGroup = HasNonGuardInPlayerGroup();
            int maxPass = (playerInVeh && veh != null) ? GetMaxPassengerSeats(veh) : 0;

            int regrouped = 0;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g) || g.IndividualHold || g.DrivingToWaypoint || g.EscortState != EscortVehState.None || g.VehicleYieldMs > 0.0) continue;

                float dist = 0.0f;
                try { dist = g.Ped.Position.DistanceTo(Player.Character.Position); } catch { continue; }
                if (dist < autoRegroupDistance) continue;

                bool placedInCar = false;
                if (playerInVeh && veh != null && Exists(veh)) {
                    int startSeat = storyInGroup ? 1 : 0;
                    for (int seat = startSeat; seat < maxPass; seat++) {
                        Ped occ = null;
                        try { occ = veh.GetPedOnSeat((VehicleSeat)seat); } catch { }
                        if (occ == null || !Exists(occ)) {
                            WarpPedToSeat(g.Ped, veh, seat);
                            placedInCar = true;
                            break;
                        }
                    }
                }

                if (!placedInCar) {
                    try {
                        float lateral = (regrouped == 0) ? -1.8f : ((regrouped == 1) ? 1.8f : 0.0f);
                        Vector3 dest = Player.Character.GetOffsetPosition(new Vector3(lateral, -4.5f, 0.2f));
                        if (g.Ped.isInVehicle()) {
                            GTA.Native.Function.Call("WARP_CHAR_FROM_CAR_TO_COORD", g.Ped, dest.X, dest.Y, dest.Z);
                        } else {
                            g.Ped.Position = dest;
                        }
                        g.Ped.Task.ClearAll();
                    } catch { }
                }

                EnsureGuardInPlayerGroup(g, 6);
                try { g.Ped.BlockPermanentEvents = false; } catch { }
                ApplyTacticToGuard(g, currentTactic);
                GuardBanter(g, PickBanter(BanterRegroupLines), "GENERIC_HI");
                regrouped++;
            }

            if (regrouped == 1) {
                ShowMessage(L("1 guardia rezagado se reagrupo contigo.", "1 straggler guard regrouped with you."), 2200);
            } else if (regrouped > 1) {
                ShowMessage(L(regrouped + " guardias rezagados se reagruparon contigo.", regrouped + " straggler guards regrouped with you."), 2200);
            }
        }

        private void UpdateCinematicState() {
            bool fadedOut = false;
            bool fadingOut = false;
            bool fadingIn = false;
            try { fadedOut = GTA.Native.Function.Call<bool>("IS_SCREEN_FADED_OUT"); } catch { }
            try { fadingOut = GTA.Native.Function.Call<bool>("IS_SCREEN_FADING_OUT"); } catch { }
            try { fadingIn = GTA.Native.Function.Call<bool>("IS_SCREEN_FADING_IN"); } catch { }
            bool screenFading = fadedOut || fadingOut || fadingIn;

            bool active = screenFading;
            if (!active && !menuOpen) {
                try {
                    if (!Player.CanControlCharacter && !HasNonGuardInPlayerGroup()) {
                        active = true;
                    }
                } catch { }
            }
            isCinematicActive = active;

            // Al guardar/dormir en un piso franco, GTA IV teletransporta a los miembros de Player.Group encima de Niko.
            // Desacoplarlos temporalmente durante el fundido en interiores evita que aparezcan apilados sobre el jugador.
            if (activeGuards.Count > 0) {
                if (screenFading && IsPlayerInInterior()) {
                    if (!interiorFadeDetached) {
                        interiorFadeDetached = true;
                        for (int i = 0; i < activeGuards.Count; i++) {
                            GuardEntry g = activeGuards[i];
                            if (!IsGuardAvailable(g) || g.EscortState != EscortVehState.None) continue;
                            try {
                                g.PreFadePos = g.Ped.Position;
                                RemoveGuardFromPlayerGroup(g);
                                g.Ped.Task.StandStill(8000);
                            } catch { }
                        }
                    }
                } else if (interiorFadeDetached && !screenFading) {
                    interiorFadeDetached = false;
                    Vector3 pPos = Vector3.Zero;
                    try { pPos = Player.Character.Position; } catch { }
                    for (int i = 0; i < activeGuards.Count; i++) {
                        GuardEntry g = activeGuards[i];
                        if (!IsGuardAvailable(g) || g.EscortState != EscortVehState.None || g.DrivingToWaypoint) continue;
                        try {
                            if (pPos != Vector3.Zero && g.Ped.Position.DistanceTo(pPos) < 0.85f && g.PreFadePos != Vector3.Zero && g.PreFadePos.DistanceTo(pPos) >= 1.2f && g.PreFadePos.DistanceTo(pPos) <= 25.0f) {
                                g.Ped.Position = g.PreFadePos;
                            }
                            if (!g.IndividualHold && currentTactic != TacticMode.Hold && g.VehicleYieldMs <= 0.0) {
                                EnsureGuardInPlayerGroup(g, 6);
                            }
                            ApplyTacticToGuard(g, g.IndividualHold ? TacticMode.Hold : currentTactic);
                        } catch { }
                    }
                }
            } else {
                interiorFadeDetached = false;
            }
        }

        private bool IsPlayerInInterior() {
            // 1) IS_INTERIOR_SCENE es la comprobacion mas directa en GTA IV.
            try {
                if (GTA.Native.Function.Call<bool>("IS_INTERIOR_SCENE")) return true;
            } catch { }
            // 2) GET_KEY_FOR_CHAR_IN_ROOM (GTA IV oficial) devuelve != 0 dentro de cualquier habitacion (incl. pisos francos).
            try {
                GTA.Native.Pointer keyPtr = new GTA.Native.Pointer(typeof(int));
                GTA.Native.Function.Call("GET_KEY_FOR_CHAR_IN_ROOM", Player.Character, keyPtr);
                int roomKey = (int)keyPtr;
                if (roomKey != 0) return true;
            } catch { }
            // 3) GET_INTERIOR_FROM_CHAR usa parametro Pointer de salida en SHDN.
            try {
                GTA.Native.Pointer ptr = new GTA.Native.Pointer(typeof(int));
                GTA.Native.Function.Call("GET_INTERIOR_FROM_CHAR", Player.Character, ptr);
                int interior = (int)ptr;
                if (interior != 0) return true;
            } catch { }
            // 4) Fallback via CurrentRoom de SHDN.
            try {
                Room r = Player.Character.CurrentRoom;
                if (r != null && r != Room.FromString("")) {
                    string rs = r.ToString();
                    if (!string.IsNullOrEmpty(rs) && rs != "0" && rs != "0x0" && rs != "00000000") return true;
                }
            } catch { }
            return false;
        }

        private int CountActiveGuardsInPlayerGroup() {
            int count = 0;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!Exists(g.Ped) || g.Ped.isDead) continue;
                try {
                    if (Player.Group.isMember(g.Ped)) count++;
                } catch { }
            }
            return count;
        }

        private bool HasNonGuardInPlayerGroup() {
            try {
                int total = Player.Group.MemberCount;
                int ours = CountActiveGuardsInPlayerGroup();
                if (total > ours) return true;
            } catch { }
            return false;
        }

        private void EjectGuardForStoryNpc(GuardEntry g, Vehicle veh, double yieldMs) {
            if (g == null || !Exists(g.Ped) || g.Ped.isDead) return;
            g.VehicleYieldMs = Math.Max(g.VehicleYieldMs, yieldMs);
            try {
                if (Player.Group.isMember(g.Ped)) {
                    Player.Group.RemoveMember(g.Ped);
                }
            } catch { }
            try {
                if (veh != null && g.Ped.isInVehicle(veh)) {
                    g.Ped.Task.ClearAll();
                    // Si el juego bloquea controles esperando a un NPC de historia, sacar al guardia
                    // limpiamente con WARP_CHAR_FROM_CAR_TO_COORD (sin empujar ni colisionar el coche).
                    if (!menuOpen && !Player.CanControlCharacter) {
                        Vector3 safePos = veh.GetOffsetPosition(new Vector3(3.2f, -0.5f, 0.1f));
                        GTA.Native.Function.Call("WARP_CHAR_FROM_CAR_TO_COORD", g.Ped, safePos.X, safePos.Y, safePos.Z);
                    } else {
                        g.Ped.Task.LeaveVehicle(veh, true);
                    }
                }
            } catch { }
        }

        private void UpdateStoryNpcVehicleYield(double deltaMs) {
            if (activeGuards.Count == 0) {
                storyControlLockMs = 0.0;
                return;
            }

            // En cinematicas/animaciones de mision (ej. entregas de Little Jacob), no tocar ni mover a los guardias.
            if (isCinematicActive) {
                cinematicGraceMs = 6000.0;
                storyControlLockMs = 0.0;
                return;
            }

            // Reincorporar guardias cuando termine su pausa temporal de cesion.
            bool storyInGroup = HasNonGuardInPlayerGroup();
            bool playerInVeh = false;
            Vehicle veh = null;
            try {
                playerInVeh = Player.Character.isInVehicle();
                if (playerInVeh) veh = Player.Character.CurrentVehicle;
            } catch { }

            bool controlLockedInVeh = playerInVeh && !menuOpen && !Player.CanControlCharacter;
            if (controlLockedInVeh && storyInGroup) {
                storyControlLockMs += deltaMs;
            } else {
                storyControlLockMs = 0.0;
            }

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (g.VehicleYieldMs > 0.0) {
                    g.VehicleYieldMs -= deltaMs;
                    if (g.VehicleYieldMs <= 0.0) {
                        g.VehicleYieldMs = 0.0;
                        if (IsGuardAvailable(g) && !controlLockedInVeh) {
                            // Dejar siempre margen en Player.Group para personajes de historia.
                            EnsureGuardInPlayerGroup(g, 5);
                            ApplyTacticToGuard(g, currentTactic);
                        }
                    }
                }
            }

            storyYieldScanMs += deltaMs;
            if (storyYieldScanMs < 350.0) return;
            storyYieldScanMs = 0.0;

            if (!playerInVeh || veh == null || !Exists(veh)) return;
            if (!storyInGroup) return;

            // Si el unico NPC no-guardia en el grupo es el VIP del encargo y YA esta sentado dentro del coche de Niko,
            // no expulsar al guardia del asiento delantero derecho innecesariamente.
            if (activeContract != null && activeContract.Type == ContractType.VipEscort && Exists(activeContract.VipPed)) {
                try {
                    bool vipInGrp = Player.Group.isMember(activeContract.VipPed);
                    bool vipSeated = activeContract.VipPed.isInVehicle(veh);
                    int totalGrp = Player.Group.MemberCount;
                    int oursGrp = CountActiveGuardsInPlayerGroup();
                    if (vipInGrp && vipSeated && totalGrp <= oursGrp + 1) {
                        return;
                    }
                } catch { }
            }

            int maxPass = GetMaxPassengerSeats(veh);

            // 1) Si un guardia ocupa el asiento delantero derecho (RightFront = 0), moverlo atras o bajarlo.
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;
                bool inThisVeh = false;
                try { inThisVeh = g.Ped.isInVehicle(veh); } catch { }
                if (!inThisVeh) continue;

                Ped frontOccupant = null;
                try { frontOccupant = veh.GetPedOnSeat(VehicleSeat.RightFront); } catch { }
                if (frontOccupant != null && IsSamePed(frontOccupant, g.Ped)) {
                    bool movedToRear = false;
                    for (int seat = 1; seat < maxPass; seat++) {
                        Ped rearOcc = null;
                        try { rearOcc = veh.GetPedOnSeat((VehicleSeat)seat); } catch { }
                        if (rearOcc == null || !Exists(rearOcc)) {
                            WarpPedToSeat(g.Ped, veh, seat);
                            movedToRear = true;
                            break;
                        }
                    }
                    if (!movedToRear) {
                        EjectGuardForStoryNpc(g, veh, 10000.0);
                        ShowMessage(L(g.Contact.Name + " cede el asiento para tu acompanante.", g.Contact.Name + " yielded a seat for your companion."), 2500);
                    }
                }
            }

            // 2) Si el juego sigue bloqueando el control > 1.2s esperando a un NPC de historia en el grupo (Roman/Jacob),
            //    bajar a los guardias del coche y sacarlos temporalmente del grupo para desbloquear.
            if (controlLockedInVeh && storyInGroup && storyControlLockMs >= 1200.0) {
                bool ejectedAny = false;
                for (int i = 0; i < activeGuards.Count; i++) {
                    GuardEntry g = activeGuards[i];
                    if (!IsGuardAvailable(g)) continue;
                    bool inThisVeh = false;
                    bool inGrp = false;
                    try { inThisVeh = g.Ped.isInVehicle(veh); } catch { }
                    try { inGrp = Player.Group.isMember(g.Ped); } catch { }
                    if (inThisVeh || inGrp) {
                        EjectGuardForStoryNpc(g, inThisVeh ? veh : null, 12000.0);
                        ejectedAny = true;
                    }
                }
                if (ejectedAny) {
                    ShowMessage(L("Tus guardias ceden paso temporalmente para la mision/encuentro.", "Your guards temporarily stepped aside for the mission/hangout."), 3000);
                }
            }
        }


        private GuardEntry GetSelectedGuardInVehicle(Vehicle veh, bool includeDriver) {
            GuardEntry selected = GetSelectedGuard();
            if (IsGuardAvailable(selected)) {
                try {
                    if (selected.Ped.isInVehicle(veh)) {
                        if (includeDriver) return selected;
                        if (!IsPedDriver(selected.Ped, veh)) return selected;
                    }
                } catch { }
            }

            GuardEntry best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;
                try { if (!g.Ped.isInVehicle(veh)) continue; } catch { continue; }
                if (!includeDriver && IsPedDriver(g.Ped, veh)) continue;
                float d = g.Ped.Position.DistanceTo(Player.Character.Position);
                if (d < bestDist) { bestDist = d; best = g; }
            }
            return best;
        }

        private Ped GetDriverPedSafe(Vehicle veh) {
            if (veh == null) return null;
            try {
                // API SHDN: asiento de conductor oficial (mas confiable que nativas).
                Ped driver = veh.GetPedOnSeat(VehicleSeat.Driver);
                if (driver != null && driver.Exists()) return driver;
            } catch { }
            try {
                GTA.Native.Pointer driverPtr = new GTA.Native.Pointer(typeof(Ped));
                GTA.Native.Function.Call("GET_DRIVER_OF_CAR", veh, driverPtr);
                Ped driver = (Ped)driverPtr;
                if (driver != null && driver.Exists()) return driver;
            } catch { }
            return null;
        }

        private bool IsPedDriver(Ped ped, Vehicle veh) {
            if (!Exists(ped) || veh == null) return false;
            try {
                Ped driver = veh.GetPedOnSeat(VehicleSeat.Driver);
                if (driver != null && driver.Exists()) return IsSamePed(driver, ped);
            } catch { }
            try {
                GTA.Native.Pointer driverPtr = new GTA.Native.Pointer(typeof(Ped));
                GTA.Native.Function.Call("GET_DRIVER_OF_CAR", veh, driverPtr);
                Ped driver = (Ped)driverPtr;
                if (driver != null && driver.Exists()) return IsSamePed(driver, ped);
            } catch { }

            // Fallback heuristico: si esta en el vehiculo y no ocupa ningun asiento de pasajero,
            // probablemente es el conductor (evita falsos negativos cuando la nativa no responde).
            try {
                if (ped.isInVehicle(veh)) {
                    int maxPassengers = GetMaxPassengerSeats(veh);
                    int seat = GetPassengerSeatIndex(ped, veh, maxPassengers);
                    if (seat < 0) return true;
                }
            } catch { }
            return false;
        }

        private void WarpPedToSeat(Ped ped, Vehicle veh, int seatIndex) {
            if (ped == null || veh == null) return;
            VehicleSeat vs = (seatIndex < 0) ? VehicleSeat.Driver : (VehicleSeat)seatIndex;
            try {
                // API SHDN oficial: WarpIntoVehicle(Vehicle, VehicleSeat).
                ped.WarpIntoVehicle(veh, vs);
                return;
            } catch {
                try {
                    if (seatIndex < 0) GTA.Native.Function.Call("WARP_CHAR_INTO_CAR", ped, veh);
                    else GTA.Native.Function.Call("WARP_CHAR_INTO_CAR_AS_PASSENGER", ped, veh, seatIndex);
                } catch { }
            }
        }

        private bool IsSamePed(Ped a, Ped b) {
            if (a == null || b == null) return false;
            try { if (a.Equals(b)) return true; } catch { }
            try { if (object.ReferenceEquals(a, b)) return true; } catch { }
            try {
                int ha = a.GetHashCode();
                int hb = b.GetHashCode();
                if (ha != 0 && hb != 0 && ha == hb) return true;
            } catch { }
            return false;
        }

        private Ped GetPedInPassengerSeatSafe(Vehicle veh, int seat) {
            if (veh == null || seat < 0) return null;

            // 1) API SHDN oficial: GetPedOnSeat(VehicleSeat) (RightFront=0, LeftRear=1, RightRear=2).
            try {
                Ped occupant = veh.GetPedOnSeat((VehicleSeat)seat);
                if (occupant != null && occupant.Exists()) return occupant;
            } catch { }

            // 2) Nativa GTA IV oficial con parametro out Pointer (Ped).
            try {
                GTA.Native.Pointer pedPtr = new GTA.Native.Pointer(typeof(Ped));
                GTA.Native.Function.Call("GET_CHAR_IN_CAR_PASSENGER_SEAT", veh, seat, pedPtr);
                Ped occupant = (Ped)pedPtr;
                if (occupant != null && occupant.Exists()) return occupant;
            } catch { }

            return null;
        }

        private int GetPassengerSeatIndex(Ped ped, Vehicle veh, int maxPassengers) {
            if (!Exists(ped) || veh == null) return -1;
            for (int seat = 0; seat < maxPassengers; seat++) {
                try {
                    Ped occupant = GetPedInPassengerSeatSafe(veh, seat);
                    if (occupant != null && IsSamePed(occupant, ped)) return seat;
                } catch { }
            }
            return -1;
        }

        private int GetSeatOfPedByProbe(Vehicle veh, Ped ped, int maxPassengers) {
            int seat = GetPassengerSeatIndex(ped, veh, maxPassengers);
            if (seat >= 0) return seat;
            for (int i = 0; i < maxPassengers; i++) {
                Ped occ = GetPedInPassengerSeatSafe(veh, i);
                if (occ != null && IsSamePed(occ, ped)) return i;
            }
            return -1;
        }

        private bool IsPassengerSeatFreeSafe(Vehicle veh, int seatIndex, Ped ignorePed) {
            if (veh == null || seatIndex < 0) return false;

            // 0) API SHDN oficial: isSeatFree(VehicleSeat).
            try {
                if (veh.isSeatFree((VehicleSeat)seatIndex)) return true;
                if (ignorePed != null && Exists(ignorePed)) {
                    Ped occupant = veh.GetPedOnSeat((VehicleSeat)seatIndex);
                    if (occupant != null && IsSamePed(occupant, ignorePed)) return true;
                }
                return false;
            } catch { }

            // 1) Fuente principal: nativa de asiento libre.
            try {
                bool free = GTA.Native.Function.Call<bool>("IS_CAR_PASSENGER_SEAT_FREE", veh, seatIndex);
                if (free) return true;
                // Si no esta libre, puede ser por el propio ignorePed (su asiento actual).
                if (ignorePed != null && Exists(ignorePed)) {
                    Ped occupant = GetPedInPassengerSeatSafe(veh, seatIndex);
                    if (occupant != null && IsSamePed(occupant, ignorePed)) return true;
                    int maxPassengers = GetMaxPassengerSeats(veh);
                    int ignoreSeat = GetPassengerSeatIndex(ignorePed, veh, maxPassengers);
                    if (ignoreSeat == seatIndex) return true;
                }
                return false;
            } catch { }

            // 2) Fallback probe (solo si la nativa de free no funciono).
            try {
                Ped occupant = GetPedInPassengerSeatSafe(veh, seatIndex);
                if (occupant == null || !occupant.Exists()) return true;
                if (ignorePed != null && Exists(ignorePed) && IsSamePed(occupant, ignorePed)) return true;
                return false;
            } catch { }

            // 3) Ultimo recurso: si no pudimos confirmar ocupante por nativas, asumimos libre.
            return true;
        }

        private int GetMaxPassengerSeats(Vehicle veh) {
            int maxPassengers = 3;
            try {
                // API SHDN oficial primero (PassengerSeats).
                maxPassengers = veh.PassengerSeats;
            } catch {
                maxPassengers = 0;
            }
            if (maxPassengers < 1) {
                try {
                    GTA.Native.Pointer pMax = new GTA.Native.Pointer(typeof(int));
                    GTA.Native.Function.Call("GET_MAXIMUM_NUMBER_OF_PASSENGERS", veh, pMax);
                    maxPassengers = (int)pMax;
                } catch { maxPassengers = 3; }
            }
            if (maxPassengers < 1) maxPassengers = 1;
            if (maxPassengers > 6) maxPassengers = 6;
            return maxPassengers;
        }

        private bool WarpGuardToNextPassengerSeat(GuardEntry g, Vehicle veh) {
            if (g == null || !Exists(g.Ped) || veh == null) return false;
            try {
                int maxPassengers = GetMaxPassengerSeats(veh);
                int currentSeat = GetSeatOfPedByProbe(veh, g.Ped, maxPassengers);
                int playerSeat = GetSeatOfPedByProbe(veh, Player.Character, maxPassengers);

                // Ciclo real: siguiente asiento despues del actual.
                int start = (currentSeat >= 0) ? ((currentSeat + 1) % maxPassengers) : 0;
                for (int i = 0; i < maxPassengers; i++) {
                    int seat = (start + i) % maxPassengers;
                    if (seat == currentSeat) continue;

                    // No usar asiento ocupado por el jugador (si va de pasajero).
                    if (playerSeat == seat) continue;
                    Ped occ = GetPedInPassengerSeatSafe(veh, seat);
                    if (occ != null && IsSamePed(occ, Player.Character)) continue;

                    if (!IsPassengerSeatFreeSafe(veh, seat, g.Ped)) continue;

                    WarpPedToSeat(g.Ped, veh, seat);
                    g.IndividualHold = false;
                    ApplyTacticToGuard(g, currentTactic);
                    return true;
                }
            } catch { }
            return false;
        }

        private string waypointDiag = "";

        private Vector3 GroundAdjustWaypoint(Vector3 p) {
            try {
                GTA.Native.Pointer gz = new GTA.Native.Pointer(typeof(float));
                GTA.Native.Function.Call("GET_GROUND_Z_FOR_3D_COORD", p.X, p.Y, 1000.0f, gz);
                float z = (float)gz;
                if (z != 0.0f) return new Vector3(p.X, p.Y, z + 1.0f);
            } catch { }
            try { return new Vector3(p.X, p.Y, Player.Character.Position.Z); } catch { }
            return p;
        }

        private bool TryGetBlipCoords(int blip, out Vector3 p) {
            p = Vector3.Zero;
            try {
                GTA.Native.Pointer vPtr = new GTA.Native.Pointer(typeof(Vector3));
                GTA.Native.Function.Call("GET_BLIP_COORDS", blip, vPtr);
                p = (Vector3)vPtr;
                return true;
            } catch { }
            return false;
        }

        private bool TryGetWaypointPosition(out Vector3 pos) {
            pos = Vector3.Zero;
            waypointDiag = "";

            // 1) API SHDN: buscar en todos los tipos de blip uno con icono Misc_Waypoint.
            try {
                int total = 0;
                int withIcon = 0;
                Array types = Enum.GetValues(typeof(BlipType));
                foreach (BlipType bt in types) {
                    Blip[] blips = null;
                    try { blips = Blip.GetAllBlipsOfType(bt); } catch { continue; }
                    if (blips == null) continue;
                    total += blips.Length;
                    for (int i = 0; i < blips.Length; i++) {
                        Blip b = blips[i];
                        if (b == null) continue;
                        try {
                            if (b.Icon == BlipIcon.Misc_Waypoint) {
                                withIcon++;
                                Vector3 p = b.Position;
                                if (p.X != 0.0f || p.Y != 0.0f) {
                                    pos = GroundAdjustWaypoint(p);
                                    return true;
                                }
                            }
                        } catch { }
                    }
                }
                waypointDiag = "SHDN blips=" + total + " waypoint=" + withIcon;
            } catch { }

            // 2) Nativo GTA IV: blip waypoint (sprite/id 8).
            try {
                int blip = GTA.Native.Function.Call<int>("GET_FIRST_BLIP_INFO_ID", 8);
                int guard = 0;
                while (blip != 0 && guard++ < 30) {
                    bool exists = true;
                    try { exists = GTA.Native.Function.Call<bool>("DOES_BLIP_EXIST", blip); } catch { exists = true; }
                    if (exists) {
                        Vector3 p;
                        if (TryGetBlipCoords(blip, out p)) {
                            if (p.X != 0.0f || p.Y != 0.0f) {
                                pos = GroundAdjustWaypoint(p);
                                return true;
                            }
                        }
                    }
                    int next = 0;
                    try { next = GTA.Native.Function.Call<int>("GET_NEXT_BLIP_INFO_ID", 8); } catch { next = 0; }
                    if (next == blip) break;
                    blip = next;
                }
                waypointDiag += " | nativo id8: sin resultado";
            } catch (Exception ex) {
                waypointDiag += " | nativo error: " + ex.Message;
            }
            return false;
        }

        private bool HasSlowVehicleAhead(Vehicle veh) {
            if (veh == null || !Exists(veh)) return false;
            try {
                float mySpeed = veh.Speed;
                Vector3 ahead = veh.GetOffsetPosition(new Vector3(0.0f, 13.0f, 0.0f));
                Vehicle[] near = World.GetVehicles(ahead, 5.5f);
                if (near == null) return false;
                for (int i = 0; i < near.Length; i++) {
                    Vehicle other = near[i];
                    if (other == null || !Exists(other) || other == veh) continue;
                    if (other.Speed < mySpeed + 1.5f) return true;
                }
            } catch { }
            return false;
        }

        private bool AssignDriveToWaypointTask(GuardEntry g, Vehicle veh, Vector3 dest) {
            if (g == null || !Exists(g.Ped) || veh == null || !Exists(veh)) return false;
            bool isBike = false;
            try { isBike = veh.Model.isBike; } catch { }
            float speed = fastDrivingMode ? (isBike ? Math.Min(driveSpeedFast, 32.0f) : driveSpeedFast) : driveSpeedNormal;
            bool obeyTraffic = !fastDrivingMode;
            int driveStyle = fastDrivingMode ? 2 : 1;
            try { g.Ped.BlockPermanentEvents = true; } catch { }
            try { g.Ped.Task.ClearAll(); } catch { }

            bool started = false;
            try {
                GTA.Native.Function.Call(
                    "TASK_CAR_MISSION_COORS_TARGET_NOT_AGAINST_TRAFFIC",
                    g.Ped, veh, dest.X, dest.Y, dest.Z,
                    4, speed, driveStyle, 5, 10);
                started = true;
            } catch {
                try {
                    g.Ped.Task.DriveTo(veh, dest, speed, obeyTraffic, false);
                    started = true;
                } catch {
                    try {
                        GTA.Native.Function.Call("TASK_CAR_DRIVE_TO_COORD", g.Ped, veh, dest.X, dest.Y, dest.Z, speed, 0, 0, driveStyle, 10.0f, -1.0f);
                        started = true;
                    } catch {
                        started = false;
                    }
                }
            }

            if (started) {
                try { g.DriveLastHeading = veh.Heading; } catch { g.DriveLastHeading = 0.0f; }
                g.DriveControlScanMs = 0.0;
                g.DriveStraightMs = 0.0;
                g.DriveStuckMs = 0.0;
                g.DriveUnstuckMs = 0.0;
                g.DriveWaypointCheckMs = 0.0;
                g.DriveCurrentCruiseSpeed = speed;
            }
            return started;
        }

        private void ToggleDrivingSpeed() {
            fastDrivingMode = !fastDrivingMode;
            int updated = 0;
            GuardEntry speaker = null;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!g.DrivingToWaypoint || !Exists(g.Ped) || g.Ped.isDead) continue;
                Vehicle veh = null;
                try { if (g.Ped.isInVehicle()) veh = g.Ped.CurrentVehicle; } catch { }
                if (veh != null && IsPedDriver(g.Ped, veh)) {
                    if (AssignDriveToWaypointTask(g, veh, g.DriveTarget)) {
                        updated++;
                        if (speaker == null) speaker = g;
                    }
                }
            }
            string modeLabel = fastDrivingMode
                ? L("RAPIDA (agil con control de curvas)", "FAST (agile with corner control)")
                : L("NORMAL (respetando trafico)", "NORMAL (obeying traffic)");
            ShowMessage(L("Conduccion: ", "Driving: ") + modeLabel, 2600);
            if (speaker != null) {
                GuardBanter(speaker, fastDrivingMode
                    ? L("Subo el ritmo, pero sin estrellarnos.", "Picking up the pace, keeping it clean.")
                    : L("Entendido, vamos mas tranquilos.", "Got it, taking it easy."), "GENERIC_YES");
            }
        }

        private void TryDriveSelectedToWaypoint() {
            CleanupGuards();
            GuardEntry g = GetSelectedGuard();
            if (g == null || !Exists(g.Ped) || g.Ped.isDead || g.Downed) {
                ShowMessage(L("Selecciona un guardia valido primero (. del numpad).", "Select a valid guard first (Numpad .)."), 2500);
                return;
            }
            if (!g.Ped.isInVehicle()) {
                ShowMessage(g.Contact.Name + L(" debe estar en un vehiculo.", " must be in a vehicle."), 2500);
                return;
            }
            Vehicle veh = g.Ped.CurrentVehicle;
            if (veh == null) { ShowMessage(L("No hay vehiculo.", "No vehicle."), 2000); return; }
            if (!IsPedDriver(g.Ped, veh)) {
                ShowMessage(g.Contact.Name + L(" debe ser el conductor. Usa 'Poner como conductor'.", " must be the driver. Use 'Set guard as driver'."), 3000);
                return;
            }
            Vector3 dest;
            if (!TryGetWaypointPosition(out dest)) {
                ShowMessage(L("No se pudo detectar el waypoint. Marca un destino en el mapa y reintenta.", "Could not detect waypoint. Set a destination on the map and retry.") + (waypointDiag.Length > 0 ? " [" + waypointDiag + "]" : ""), 4500);
                return;
            }

            if (g.EscortState != EscortVehState.None) {
                CancelGuardEscort(g, false, false);
            }
            g.DrivingToWaypoint = true;
            g.DriveTarget = dest;
            g.IndividualHold = false;
            GuardBanter(g, PickBanter(BanterDriveLines), "GENERIC_YES");
            if (!AssignDriveToWaypointTask(g, veh, dest)) {
                g.DrivingToWaypoint = false;
                ShowMessage(L("No se pudo iniciar la conduccion al waypoint.", "Could not start driving to waypoint."), 3000);
                return;
            }
            ShowMessage(g.Contact.Name + L(" conduce al waypoint (", " driving to waypoint (") + (fastDrivingMode ? L("Rapida", "Fast") : "Normal") + " | " + keyDriveSpeed + L(": cambiar).", ": toggle)."), 3200);
        }

        private void UpdateDrivingGuards(double deltaMs) {
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!g.DrivingToWaypoint) continue;
                if (!Exists(g.Ped) || g.Ped.isDead || g.Downed) { g.DrivingToWaypoint = false; continue; }
                if (!g.Ped.isInVehicle()) { g.DrivingToWaypoint = false; try { g.Ped.BlockPermanentEvents = false; } catch { } ApplyTacticToGuard(g, currentTactic); continue; }
                Vehicle veh = null;
                try { veh = g.Ped.CurrentVehicle; } catch { veh = null; }
                if (veh == null || !IsPedDriver(g.Ped, veh)) { g.DrivingToWaypoint = false; try { g.Ped.BlockPermanentEvents = false; } catch { } ApplyTacticToGuard(g, currentTactic); continue; }

                // Recuperacion anti-atasco en curso (breve reversa para despegarse de obstaculos)
                if (g.DriveUnstuckMs > 0.0) {
                    g.DriveUnstuckMs -= deltaMs;
                    if (g.DriveUnstuckMs <= 0.0) {
                        g.DriveUnstuckMs = 0.0;
                        AssignDriveToWaypointTask(g, veh, g.DriveTarget);
                    }
                    continue;
                }

                // Actualizar waypoint en vivo si el jugador lo cambio en el mapa (solo fuera del menu pausa)
                if (!isGamePaused && !menuOpen) {
                    g.DriveWaypointCheckMs += deltaMs;
                    if (g.DriveWaypointCheckMs >= 1500.0) {
                        g.DriveWaypointCheckMs = 0.0;
                        Vector3 newDest;
                        if (TryGetWaypointPosition(out newDest) && newDest.DistanceTo(g.DriveTarget) > 25.0f) {
                            g.DriveTarget = newDest;
                            AssignDriveToWaypointTask(g, veh, g.DriveTarget);
                            continue;
                        }
                    }
                }

                g.DriveControlScanMs += deltaMs;
                if (g.DriveControlScanMs < 250.0) continue;
                double stepMs = g.DriveControlScanMs;
                g.DriveControlScanMs = 0.0;

                float dist = 9999.0f;
                float vehSpeed = 0.0f;
                float curHeading = g.DriveLastHeading;
                bool isBike = false;
                try {
                    dist = g.Ped.Position.DistanceTo(g.DriveTarget);
                    vehSpeed = veh.Speed;
                    curHeading = veh.Heading;
                    isBike = veh.Model.isBike;
                } catch { continue; }

                // Llegada suave con frenado progresivo para no pasarse del destino
                if (dist <= 16.0f) {
                    g.DrivingToWaypoint = false;
                    try {
                        GTA.Native.Function.Call("SET_DRIVE_TASK_CRUISE_SPEED", g.Ped, 0.0f);
                        GTA.Native.Function.Call("TASK_CAR_TEMP_ACTION", g.Ped, veh, 1, 900);
                    } catch {
                        try { g.Ped.Task.ClearAll(); } catch { }
                    }
                    try { g.Ped.BlockPermanentEvents = false; } catch { }
                    ApplyTacticToGuard(g, currentTactic);
                    ShowMessage(g.Contact.Name + L(" llego al destino.", " arrived at the destination."), 3000);
                    continue;
                }

                // Deteccion de atasco contra farolas/esquinas/trafico bloqueado
                if (vehSpeed < 1.2f && dist > 24.0f) {
                    g.DriveStuckMs += stepMs;
                    double stuckLimit = fastDrivingMode ? 3500.0 : 9000.0;
                    if (g.DriveStuckMs >= stuckLimit) {
                        g.DriveStuckMs = 0.0;
                        g.DriveStraightMs = 0.0;
                        g.DriveUnstuckMs = 1250.0;
                        try {
                            float side = (rng.Next(2) == 0) ? -4.0f : 4.0f;
                            Vector3 backPos = veh.GetOffsetPosition(new Vector3(side, -12.0f, 0.0f));
                            GTA.Native.Function.Call("TASK_CAR_MISSION_COORS_TARGET", g.Ped, veh, backPos.X, backPos.Y, backPos.Z, 4, 8.0f, 2, 5, 10);
                        } catch { }
                        g.DriveLastHeading = curHeading;
                        continue;
                    }
                } else {
                    g.DriveStuckMs = 0.0;
                }

                // Control adaptativo de velocidad en curvas, trafico y aproximacion
                float turnDeg = AbsAngleDelta(curHeading, g.DriveLastHeading);
                g.DriveLastHeading = curHeading;

                if (turnDeg <= 6.0f && vehSpeed > 10.0f) {
                    g.DriveStraightMs += stepMs;
                } else {
                    g.DriveStraightMs = 0.0;
                }

                float targetSpeed;
                if (fastDrivingMode) {
                    targetSpeed = isBike ? Math.Min(driveSpeedFast, 32.0f) : driveSpeedFast;
                    if (!isBike && g.DriveStraightMs >= 1000.0 && dist > 110.0f) {
                        targetSpeed = driveSpeedStraightMax;
                    }
                    if (turnDeg > 18.0f) {
                        targetSpeed = Math.Min(targetSpeed, 21.0f);
                    } else if (turnDeg > 10.0f) {
                        targetSpeed = Math.Min(targetSpeed, 28.0f);
                    }
                    if (HasSlowVehicleAhead(veh)) {
                        targetSpeed = Math.Min(targetSpeed, 24.0f);
                    }
                } else {
                    targetSpeed = driveSpeedNormal;
                    if (turnDeg > 18.0f) {
                        targetSpeed = Math.Min(targetSpeed, 16.0f);
                    }
                }

                // Desaceleracion progresiva al acercarse al destino
                if (dist < 30.0f) {
                    targetSpeed = Math.Min(targetSpeed, 11.0f);
                } else if (dist < 60.0f) {
                    targetSpeed = Math.Min(targetSpeed, 19.0f);
                }

                if (Math.Abs(targetSpeed - g.DriveCurrentCruiseSpeed) >= 1.2f) {
                    g.DriveCurrentCruiseSpeed = targetSpeed;
                    try {
                        GTA.Native.Function.Call("SET_DRIVE_TASK_CRUISE_SPEED", g.Ped, targetSpeed);
                    } catch { }
                }
            }
        }

        private void CancelSelectedGuardDriving(bool showMsg) {
            GuardEntry g = GetSelectedGuard();
            if (g == null) { if (showMsg) ShowMessage(L("No hay guardia seleccionado.", "No guard selected."), 2000); return; }
            if (!g.DrivingToWaypoint) { if (showMsg) ShowMessage(g.Contact.Name + L(" no esta conduciendo al waypoint.", " is not driving to a waypoint."), 2000); return; }
            g.DrivingToWaypoint = false;
            g.DriveUnstuckMs = 0.0;
            g.DriveStuckMs = 0.0;
            try { g.Ped.BlockPermanentEvents = false; } catch { }
            try { g.Ped.Task.ClearAll(); } catch { }
            ApplyTacticToGuard(g, currentTactic);
            if (showMsg) ShowMessage(L("Conduccion cancelada para ", "Driving cancelled for ") + g.Contact.Name + ".", 2000);
        }

        private void TryTakeBackDriverSeat() {
            CleanupGuards();
            GuardEntry g = GetSelectedGuard();
            if (g == null || !Exists(g.Ped) || g.Ped.isDead || g.Downed) {
                ShowMessage(L("Selecciona un guardia valido primero (. del numpad).", "Select a valid guard first (NumPad .)."), 2500);
                return;
            }
            if (!Player.Character.isInVehicle()) {
                ShowMessage(L("Debes estar en el vehiculo para tomar el volante.", "You must be in the vehicle to take the wheel."), 2500);
                return;
            }
            Vehicle veh = Player.Character.CurrentVehicle;
            if (veh == null) { ShowMessage(L("No hay vehiculo actual.", "No current vehicle."), 2500); return; }
            try { if (!g.Ped.isInVehicle(veh)) { ShowMessage(L(g.Contact.Name + " no esta en tu vehiculo.", g.Contact.Name + " is not in your vehicle."), 2500); return; } } catch { return; }

            if (!IsPedDriver(g.Ped, veh)) {
                ShowMessage(L(g.Contact.Name + " no esta conduciendo.", g.Contact.Name + " is not driving."), 2200);
                return;
            }

            try {
                int maxPassengers = GetMaxPassengerSeats(veh);

                // Si el jugador ya conduce, nada que hacer.
                if (IsPedDriver(Player.Character, veh)) {
                    ShowMessage(L("Ya estas conduciendo.", "You are already driving."), 2000);
                    return;
                }

                // Mover guardia a un asiento de pasajero libre (o al asiento actual del jugador si es swap).
                int playerSeat = GetSeatOfPedByProbe(veh, Player.Character, maxPassengers);

                int guardSeat = -1;
                for (int i = 0; i < maxPassengers; i++) {
                    if (i == playerSeat) continue;
                    Ped occ = GetPedInPassengerSeatSafe(veh, i);
                    if (occ != null && IsSamePed(occ, Player.Character)) continue;
                    if (IsPassengerSeatFreeSafe(veh, i, g.Ped)) { guardSeat = i; break; }
                }
                // Fallback: si no hay "libre" detectado, intentar usar el asiento del jugador (swap).
                if (guardSeat < 0 && playerSeat >= 0) {
                    guardSeat = playerSeat;
                }
                // Fallback 2 plazas: si no se detecto asiento del jugador pero el coche tiene 1 asiento, asumir seat 0.
                if (guardSeat < 0 && maxPassengers == 1) {
                    guardSeat = 0;
                }
                if (guardSeat < 0) {
                    ShowMessage(L("No hay asiento libre para mover a " + g.Contact.Name + ".", "No free seat to move " + g.Contact.Name + "."), 2500);
                    return;
                }

                bool wasDriving = g.DrivingToWaypoint;
                g.DrivingToWaypoint = false;
                try { g.Ped.BlockPermanentEvents = false; } catch { }
                try { g.Ped.Task.ClearAll(); } catch { }

                // Orden seguro: mover primero al guardia fuera del asiento de conductor, luego poner al jugador de conductor.
                WarpPedToSeat(g.Ped, veh, guardSeat);
                WarpPedToSeat(Player.Character, veh, -1);

                // Verificaciones/reintentos.
                try {
                    if (!Player.Character.isInVehicle(veh) || !IsPedDriver(Player.Character, veh)) {
                        WarpPedToSeat(Player.Character, veh, -1);
                    }
                } catch { }
                try {
                    if (!g.Ped.isInVehicle(veh)) {
                        WarpPedToSeat(g.Ped, veh, guardSeat);
                    }
                } catch { }

                g.IndividualHold = false;
                try { g.Ped.Task.ClearAll(); } catch { }
                ApplyTacticToGuard(g, currentTactic);

                ShowMessage(wasDriving ? L("Conduccion cancelada. Volviste a conducir.", "Driving canceled. You are driving again.") : L("Volviste a conducir.", "You are driving again."), 2500);
            } catch (Exception ex) {
                ShowMessage(L("No se pudo tomar el volante: ", "Could not take the wheel: ") + ex.Message, 3000);
            }
        }

        private void TryMakeSelectedGuardDriver() {
            CleanupGuards();
            GuardEntry g = GetSelectedGuard();
            if (g == null || !Exists(g.Ped) || g.Ped.isDead || g.Downed) {
                ShowMessage(L("Selecciona un guardia valido primero (. del numpad).", "Select a valid guard first (NumPad .)."), 2500);
                return;
            }
            if (!Player.Character.isInVehicle()) {
                ShowMessage(L("Debes estar en un vehiculo para asignar conductor.", "You must be in a vehicle to assign a driver."), 2500);
                return;
            }
            Vehicle veh = Player.Character.CurrentVehicle;
            if (veh == null) { ShowMessage(L("No hay vehiculo actual.", "No current vehicle."), 2500); return; }
            try { if (!g.Ped.isInVehicle(veh)) { ShowMessage(L(g.Contact.Name + " no esta en tu vehiculo.", g.Contact.Name + " is not in your vehicle."), 2500); return; } } catch { return; }

            if (IsPedDriver(g.Ped, veh)) {
                ShowMessage(L(g.Contact.Name + " ya es el conductor.", g.Contact.Name + " is already driving."), 2000);
                return;
            }

            try {
                int maxPassengers = GetMaxPassengerSeats(veh);
                int guardSeat = GetSeatOfPedByProbe(veh, g.Ped, maxPassengers);
                int playerSeat = GetSeatOfPedByProbe(veh, Player.Character, maxPassengers);

                // Si no se detecta el asiento real del guardia en un coche con varios asientos,
                // no adivinar entre ocupados (evita sacar/buguear a la persona equivocada).
                if (guardSeat < 0) {
                    if (maxPassengers == 1 && playerSeat != 0) {
                        guardSeat = 0;
                    } else {
                        ShowMessage(L("No se pudo detectar el asiento de " + g.Contact.Name + ". Cambialo de asiento primero.", "Could not detect " + g.Contact.Name + "'s seat. Switch seats first."), 3000);
                        return;
                    }
                }

                bool playerIsDriver = IsPedDriver(Player.Character, veh);
                if (!playerIsDriver) {
                    // Heuristica: si esta en el vehiculo pero no aparece como pasajero, probablemente conduce.
                    try {
                        if (Player.Character.isInVehicle(veh) && playerSeat < 0) playerIsDriver = true;
                    } catch { }
                }

                // Liberar asiento del conductor si el jugador conduce.
                if (playerIsDriver) {
                    MakeGuardDriverWhilePlayerDrives(veh, g, guardSeat, playerSeat, maxPassengers);
                } else {
                    MakeGuardDriverWhileNpcDrives(veh, g, guardSeat, playerSeat, maxPassengers);
                }

                g.IndividualHold = false;
                try { g.Ped.BlockPermanentEvents = false; } catch { }
                try { g.Ped.Task.ClearAll(); } catch { }
                ShowMessage(L(g.Contact.Name + " ahora es el conductor.", g.Contact.Name + " is now the driver."), 2500);
            } catch (Exception ex) {
                ShowMessage(L("No se pudo asignar conductor: ", "Could not assign driver: ") + ex.Message, 3000);
            }
        }

        private int FindSeatForDisplacedPed(Vehicle veh, Ped displaced, int preferredSeat, int playerSeat, int maxPassengers) {
            // Preferir el asiento que deja libre el guardia que va a conducir.
            if (preferredSeat >= 0 && preferredSeat != playerSeat) return preferredSeat;

            for (int i = 0; i < maxPassengers; i++) {
                if (i == playerSeat) continue;
                Ped occ = GetPedInPassengerSeatSafe(veh, i);
                if (occ != null && IsSamePed(occ, Player.Character)) continue;
                if (IsPassengerSeatFreeSafe(veh, i, displaced)) return i;
            }

            // Fallback coche 2 plazas.
            if (maxPassengers == 1 && playerSeat != 0) {
                Ped occ0 = GetPedInPassengerSeatSafe(veh, 0);
                if (!(occ0 != null && IsSamePed(occ0, Player.Character))) return 0;
            }
            return -1;
        }

        private void WarpSwapWithRetries(Vehicle veh, Ped newDriver, Ped displaced, int displacedSeat) {
            try { if (!IsPedDriver(newDriver, veh)) WarpPedToSeat(newDriver, veh, -1); } catch { }
            try { if (!displaced.isInVehicle(veh)) WarpPedToSeat(displaced, veh, displacedSeat); } catch { }
            try { if (!newDriver.isInVehicle(veh)) WarpPedToSeat(newDriver, veh, -1); } catch { }
        }

        private void MakeGuardDriverWhilePlayerDrives(Vehicle veh, GuardEntry g, int guardSeat, int playerSeat, int maxPassengers) {
            int targetSeat = FindSeatForDisplacedPed(veh, Player.Character, guardSeat, -1, maxPassengers);
            if (targetSeat < 0) {
                ShowMessage(L("No hay asiento libre para mover al jugador.", "No free seat to move the player."), 2500);
                return;
            }

            // IMPORTANTE: no limpiar tareas del jugador (puede bugearlo/dejarlo sin control).
            try { g.Ped.Task.ClearAll(); } catch { }

            // Swap: conductor actual -> asiento del guardia, luego guardia -> conductor.
            WarpPedToSeat(Player.Character, veh, targetSeat);
            WarpPedToSeat(g.Ped, veh, -1);

            WarpSwapWithRetries(veh, g.Ped, Player.Character, targetSeat);
        }

        private void MakeGuardDriverWhileNpcDrives(Vehicle veh, GuardEntry g, int guardSeat, int playerSeat, int maxPassengers) {
            Ped driver = GetDriverPedSafe(veh);
            bool hasNpcDriver = driver != null && driver.Exists() && !driver.Equals(Player.Character) && !driver.Equals(g.Ped);

            if (hasNpcDriver) {
                int targetSeat = FindSeatForDisplacedPed(veh, driver, guardSeat, playerSeat, maxPassengers);
                if (targetSeat < 0) {
                    ShowMessage(L("No hay asiento libre para sacar al conductor actual.", "No free seat to move the current driver."), 2500);
                    return;
                }

                try { driver.Task.ClearAll(); } catch { }
                try { g.Ped.Task.ClearAll(); } catch { }

                // Swap: conductor NPC -> asiento del guardia, luego guardia -> conductor.
                WarpPedToSeat(driver, veh, targetSeat);
                WarpPedToSeat(g.Ped, veh, -1);

                WarpSwapWithRetries(veh, g.Ped, driver, targetSeat);
                return;
            }

            // No se detecto conductor NPC claro; poner al guardia de conductor directamente.
            try { g.Ped.Task.ClearAll(); } catch { }
            WarpPedToSeat(g.Ped, veh, -1);

            // Si el jugador quedo fuera por el cambio, reubicarlo en un asiento libre/pasajero conocido.
            try {
                if (!Player.Character.isInVehicle(veh)) {
                    int rescueSeat = FindSeatForDisplacedPed(veh, Player.Character, guardSeat, -1, maxPassengers);
                    if (rescueSeat >= 0) WarpPedToSeat(Player.Character, veh, rescueSeat);
                }
            } catch { }
        }

        private void TryChangeSeat() {
            CleanupGuards();
            if (!Player.Character.isInVehicle()) {
                ShowMessage(L("Debes estar dentro de un vehiculo para cambiar de asiento.", "You must be inside a vehicle to switch seats."), 2500);
                return;
            }
            Vehicle veh = Player.Character.CurrentVehicle;
            if (veh == null) {
                ShowMessage(L("No hay vehiculo actual.", "No current vehicle."), 2500);
                return;
            }

            GuardEntry chosen = GetSelectedGuardInVehicle(veh, false);
            if (chosen == null) {
                ShowMessage(L("No hay guardia en tu coche que pueda cambiar de asiento.", "No guard in your car can switch seats."), 2500);
                return;
            }

            if (WarpGuardToNextPassengerSeat(chosen, veh)) {
                ShowMessage(L(chosen.Contact.Name + " cambio de asiento.", chosen.Contact.Name + " switched seats."), 1800);
            } else {
                int maxPassengers = GetMaxPassengerSeats(veh);
                if (maxPassengers <= 1) {
                    ShowMessage(L("Este vehiculo no tiene otro asiento de pasajero para " + chosen.Contact.Name + ".", "This vehicle has no other passenger seat for " + chosen.Contact.Name + "."), 2600);
                } else {
                    ShowMessage(L("No hay otro asiento de pasajero libre para " + chosen.Contact.Name + ".", "No other free passenger seat for " + chosen.Contact.Name + "."), 2600);
                }
            }
        }


    }
}
