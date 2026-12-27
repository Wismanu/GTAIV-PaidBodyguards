using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GTA;

namespace PaidBodyguardsMod {

    public partial class PaidBodyguards {

        private void SpawnTheftDropoffReceiver(ActiveContract c) {
            if (c == null || Exists(c.BuyerPed)) return;
            try {
                Vector3 basePos = c.DropoffPos;
                Vector3 standPos = basePos;
                try {
                    Vector3 pav = World.GetNextPositionOnPavement(basePos.Around(3.0f));
                    if (pav != Vector3.Zero && pav.DistanceTo(basePos) <= 9.0f) standPos = pav;
                } catch { }
                float gz = World.GetGroundZ(standPos);
                if (gz > 0.5f) standPos.Z = gz + 0.1f;

                Model recModel = ParseModel("M_Y_Mechanic_02", "M_Y_Goon_01");
                if (c.ZoneId == "Algonquin") recModel = ParseModel("M_Y_GMaf_Lo_01", "M_Y_Mechanic_02");
                else if (c.ZoneId == "Bohan") recModel = ParseModel("M_Y_GLAT_Lo_01", "M_Y_Mechanic_02");
                else if (c.ZoneId == "Alderney") recModel = ParseModel("M_M_EE_Heavy_02", "M_Y_Mechanic_02");

                Ped rec = SpawnPedWithFallback(recModel, standPos);
                if (!Exists(rec)) return;
                rec.isRequiredForMission = true;
                rec.Invincible = true;
                rec.BlockPermanentEvents = true;
                rec.RelationshipGroup = RelationshipGroup.Player;
                rec.ChangeRelationship(RelationshipGroup.Player, Relationship.Companion);
                Vector3 toRoad = basePos - standPos;
                if (toRoad.Length() > 0.1f) rec.Heading = ComputeHeadingFromDelta(toRoad.X, toRoad.Y);
                rec.Weapons.Select(Weapon.Unarmed);
                try {
                    if (patientAnimSet == null) patientAnimSet = new AnimationSet(string.IsNullOrEmpty(animPatientSetName) ? "amb@drugd_def" : animPatientSetName);
                    string rClip = string.IsNullOrEmpty(animPatientClipName) ? "DrugD_Default" : animPatientClipName;
                    rec.Task.PlayAnimation(patientAnimSet, rClip, 4.0f, AnimationFlags.Unknown05);
                } catch { }
                c.BuyerPed = rec;
            } catch { }
        }

        private void StartTheftReceiverDriveOff(Ped receiver, Vehicle car) {
            if (!Exists(receiver) || !Exists(car) || !car.isAlive) return;
            try {
                receiver.isRequiredForMission = true;
                receiver.Invincible = false;
                receiver.BlockPermanentEvents = true;
                receiver.Task.ClearAll();
                receiver.SayAmbientSpeech("GENERIC_THANKS");
                car.isRequiredForMission = true;
                car.DoorLock = DoorLock.None;
                car.EngineRunning = true;

                PendingCarDriveOff d = new PendingCarDriveOff();
                d.Driver = receiver;
                d.Car = car;
                d.EnterIssued = false;
                d.Driving = false;
                d.ElapsedMs = 0.0;
                pendingCarDriveOffs.Add(d);
            } catch { }
        }

        private void UpdateTheftReceiverDriveOff(double deltaMs) {
            if (pendingCarDriveOffs.Count == 0) return;
            for (int i = pendingCarDriveOffs.Count - 1; i >= 0; i--) {
                PendingCarDriveOff d = pendingCarDriveOffs[i];
                d.ElapsedMs += deltaMs;
                if (d == null || !Exists(d.Driver) || d.Driver.isDead || !Exists(d.Car) || !d.Car.isAlive || d.ElapsedMs >= 22000.0) {
                    try {
                        if (d != null && Exists(d.Driver)) {
                            d.Driver.isRequiredForMission = false;
                            d.Driver.BlockPermanentEvents = false;
                            d.Driver.NoLongerNeeded();
                        }
                        if (d != null && Exists(d.Car)) {
                            d.Car.isRequiredForMission = false;
                            d.Car.NoLongerNeeded();
                        }
                    } catch { }
                    pendingCarDriveOffs.RemoveAt(i);
                    continue;
                }

                if (!d.Driving) {
                    bool inCar = false;
                    try { inCar = d.Driver.isInVehicle(d.Car); } catch { }
                    if (inCar) {
                        d.Driving = true;
                        d.ElapsedMs = 0.0;
                        try {
                            d.Car.EngineRunning = true;
                            d.Driver.Task.ClearAll();
                            d.Driver.Task.CruiseWithVehicle(d.Car, 15.0f, true);
                        } catch { }
                    } else if (!d.EnterIssued) {
                        bool playerStillInside = false;
                        try { playerStillInside = Player.Character.isInVehicle(d.Car); } catch { }
                        if (!playerStillInside || d.ElapsedMs >= 2000.0) {
                            d.EnterIssued = true;
                            try {
                                d.Driver.Task.ClearAll();
                                GTA.Native.Function.Call("TASK_ENTER_CAR_AS_DRIVER", d.Driver, d.Car, 12000);
                            } catch {
                                try { d.Driver.Task.EnterVehicle(d.Car, VehicleSeat.Driver); } catch { }
                            }
                        }
                    }
                } else if (d.ElapsedMs >= 7000.0) {
                    try {
                        d.Driver.isRequiredForMission = false;
                        d.Driver.BlockPermanentEvents = false;
                        d.Driver.NoLongerNeeded();
                        d.Car.isRequiredForMission = false;
                        d.Car.NoLongerNeeded();
                    } catch { }
                    pendingCarDriveOffs.RemoveAt(i);
                }
            }
        }

        private void GetContractPayoutRange(string zoneId, ContractType type, out int minPay, out int maxPay, out int enemyCount) {
            if (type == ContractType.Delivery) {
                if (zoneId == "Bohan") { minPay = 200; maxPay = 300; enemyCount = 6; }
                else if (zoneId == "Algonquin") { minPay = 350; maxPay = 450; enemyCount = 7; }
                else if (zoneId == "Alderney") { minPay = 450; maxPay = 600; enemyCount = 8; }
                else { minPay = 125; maxPay = 200; enemyCount = 5; }
            } else if (type == ContractType.VipEscort) {
                if (zoneId == "Bohan") { minPay = 300; maxPay = 450; enemyCount = 4; }
                else if (zoneId == "Algonquin") { minPay = 450; maxPay = 650; enemyCount = 6; }
                else if (zoneId == "Alderney") { minPay = 600; maxPay = 850; enemyCount = 6; }
                else { minPay = 225; maxPay = 325; enemyCount = 4; }
            } else if (type == ContractType.DefendCargo) {
                if (zoneId == "Bohan") { minPay = 400; maxPay = 550; enemyCount = 4; }
                else if (zoneId == "Algonquin") { minPay = 600; maxPay = 800; enemyCount = 5; }
                else if (zoneId == "Alderney") { minPay = 750; maxPay = 950; enemyCount = 6; }
                else { minPay = 250; maxPay = 375; enemyCount = 3; }
            } else if (type == ContractType.VehicleTheft) {
                if (zoneId == "Bohan") { minPay = 325; maxPay = 450; enemyCount = 6; }
                else if (zoneId == "Algonquin") { minPay = 500; maxPay = 675; enemyCount = 7; }
                else if (zoneId == "Alderney") { minPay = 650; maxPay = 850; enemyCount = 8; }
                else { minPay = 225; maxPay = 325; enemyCount = 5; }
            } else if (type == ContractType.ConvoyIntercept) {
                if (zoneId == "Bohan") { minPay = 475; maxPay = 650; enemyCount = 6; }
                else if (zoneId == "Algonquin") { minPay = 725; maxPay = 950; enemyCount = 6; }
                else if (zoneId == "Alderney") { minPay = 900; maxPay = 1150; enemyCount = 6; }
                else { minPay = 350; maxPay = 475; enemyCount = 5; }
            } else {
                // ClearZone
                if (zoneId == "Bohan") { minPay = 350; maxPay = 500; enemyCount = 8; }
                else if (zoneId == "Algonquin") { minPay = 550; maxPay = 700; enemyCount = 10; }
                else if (zoneId == "Alderney") { minPay = 700; maxPay = 900; enemyCount = 12; }
                else { minPay = 200; maxPay = 300; enemyCount = 7; }
            }
        }

        private string GetContractTypeTitle(ContractType type) {
            if (type == ContractType.Delivery) return L("Entrega de contrabando", "Contraband delivery");
            if (type == ContractType.ClearZone) return L("Limpieza de zona rival", "Rival gang clearout");
            if (type == ContractType.VipEscort) return L("Escolta VIP", "VIP Escort");
            if (type == ContractType.DefendCargo) return L("Defender cargamento", "Defend cargo");
            if (type == ContractType.VehicleTheft) return L("Robo de vehiculo", "Vehicle theft");
            if (type == ContractType.ConvoyIntercept) return L("Asalto a convoy", "Convoy ambush");
            return L("Encargo", "Job");
        }

        private string GetContractBonusLabel(ContractBonusType bonus) {
            if (bonus == ContractBonusType.PristineVehicle) return L("Impecable (>=85% estado: +25%)", "Pristine (>=85% health: +25%)");
            if (bonus == ContractBonusType.NoGuardDowned) return L("Sin bajas en equipo (+" + contractTacticalBonusPct + "%)", "No guard downed (+" + contractTacticalBonusPct + "%)");
            if (bonus == ContractBonusType.FastClear) return L("Rapidez (<4 min: +" + contractTacticalBonusPct + "%)", "Fast clear (<4 min: +" + contractTacticalBonusPct + "%)");
            return L("Ninguno", "None");
        }

        private void PickVehicleTheftModel(string zoneId, out string modelName, out string label) {
            string[,] pool;
            if (zoneId == "Alderney") {
                pool = new string[,] { { "INFERNUS", "Infernus" }, { "TURISMO", "Turismo" }, { "SUPERGT", "Super GT" }, { "COGNOSCENTI", "Cognoscenti" } };
            } else if (zoneId == "Algonquin") {
                pool = new string[,] { { "COMET", "Comet" }, { "SUPERGT", "Super GT" }, { "COGNOSCENTI", "Cognoscenti" }, { "TURISMO", "Turismo" } };
            } else if (zoneId == "Bohan") {
                pool = new string[,] { { "COQUETTE", "Coquette" }, { "SULTANRS", "Sultan RS" }, { "HUNTLEY", "Huntley Sport" } };
            } else {
                pool = new string[,] { { "BANSHEE", "Banshee" }, { "FELTZER", "Feltzer" }, { "SULTANRS", "Sultan RS" } };
            }
            int idx = rng.Next(pool.GetLength(0));
            modelName = pool[idx, 0];
            label = pool[idx, 1];
        }

        private void PickConvoyModels(string zoneId, out string mainModel, out string mainLabel, out string escortModel) {
            if (zoneId == "Alderney") { mainModel = "STOCKADE"; mainLabel = "Stockade"; escortModel = "HUNTLEY"; }
            else if (zoneId == "Algonquin") { mainModel = "STOCKADE"; mainLabel = "Stockade"; escortModel = "PMP600"; }
            else if (zoneId == "Bohan") { mainModel = "MULE"; mainLabel = "Mule"; escortModel = "CAVALCADE"; }
            else { mainModel = "BURRITO"; mainLabel = "Burrito"; escortModel = "SULTAN"; }
        }

        private void BuildFixerContractsMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu del Reclutador.", "Return to Recruiter menu."), true, () => NavigateMenuTo("fixer_main"));
            if (activeFixerZone == null) return;

            int curStreakPct = Math.Min(contractMaxStreakBonusPct, Math.Max(0, contractStreak) * contractStreakBonusPct);
            AddMenuEntry(
                L("Historial: ", "Record: ") + contractsCompleted + L(" completados | Racha x", " completed | Streak x") + contractStreak + (curStreakPct > 0 ? (" (+" + curStreakPct + "%)") : ""),
                L("Encargos completados en esta ranura (" + activeRosterSlot + "): " + contractsCompleted
                    + "\nRacha sin fallar ni cancelar: x" + contractStreak + " (bono actual: +" + curStreakPct + "% hasta +" + contractMaxStreakBonusPct + "%)."
                    + "\nAdemas cada encargo ofrece un bono tactico adicional (+20%/+25%).\nSe guarda con tu partida.",
                  "Completed jobs in this save slot (" + activeRosterSlot + "): " + contractsCompleted
                    + "\nUnbroken streak: x" + contractStreak + " (current bonus: +" + curStreakPct + "% up to +" + contractMaxStreakBonusPct + "%)."
                    + "\nEach job also offers a tactical bonus (+20%/+25%).\nPersists with your game save."),
                false, null, System.Drawing.Color.FromArgb(255, 180, 235, 255));

            if (activeContract != null) {
                string typeText = GetContractTypeTitle(activeContract.Type);
                AddMenuEntry(L("Encargo activo: ", "Active job: ") + typeText, L("Destino: " + activeContract.LocationLabel + " (" + activeContract.ZoneId + ")\nRecompensa base: $" + activeContract.Reward + " | +" + activeContract.XpReward + " XP al equipo.\nBono tactico: " + GetContractBonusLabel(activeContract.BonusType) + "\n\nTermina este encargo o cancelalo para aceptar otro.", "Target: " + activeContract.LocationLabel + " (" + activeContract.ZoneId + ")\nBase payout: $" + activeContract.Reward + " | +" + activeContract.XpReward + " squad XP.\nTactical bonus: " + GetContractBonusLabel(activeContract.BonusType) + "\n\nFinish or cancel this job to take another."), false, null, System.Drawing.Color.FromArgb(255, 255, 225, 130));
                AddMenuEntry(L("Cancelar encargo actual", "Cancel current job"), L("Abandona el encargo en curso (reinicia tu racha de encargos).", "Abandon the active job (resets your contract streak)."), true, () => {
                    CancelActiveContract(L("Encargo cancelado.", "Job cancelled."));
                    BuildMenuEntries();
                }, System.Drawing.Color.FromArgb(255, 255, 140, 140), true);
                return;
            }

            int dMin, dMax, dEn, aMin, aMax, aEn, vMin, vMax, vEn, fMin, fMax, fEn, tMin, tMax, tEn, cMin, cMax, cEn;
            GetContractPayoutRange(activeFixerZone.Id, ContractType.Delivery, out dMin, out dMax, out dEn);
            GetContractPayoutRange(activeFixerZone.Id, ContractType.ClearZone, out aMin, out aMax, out aEn);
            GetContractPayoutRange(activeFixerZone.Id, ContractType.VipEscort, out vMin, out vMax, out vEn);
            GetContractPayoutRange(activeFixerZone.Id, ContractType.DefendCargo, out fMin, out fMax, out fEn);
            GetContractPayoutRange(activeFixerZone.Id, ContractType.VehicleTheft, out tMin, out tMax, out tEn);
            GetContractPayoutRange(activeFixerZone.Id, ContractType.ConvoyIntercept, out cMin, out cMax, out cEn);

            FixerZone capturedZone = activeFixerZone;
            AddMenuEntry(L("Entrega de contrabando ($", "Contraband delivery ($") + dMin + "-$" + dMax + ")", L("Estilo Little Jacob (infinito).\nEntrega en " + capturedZone.Id + " (< " + contractDeliveryMinutes + " min). El comprador lleva escoltas: guarda el arma o el trato se rompe. Posible emboscada o redada policial.\nPaga base: $" + dMin + "-$" + dMax + " + " + contractXpDelivery + " XP | Bono rapidez <4m (+" + contractTacticalBonusPct + "%).", "Little Jacob-style (endless).\nDeliver in " + capturedZone.Id + " (< " + contractDeliveryMinutes + " min). Buyer has escorts: holster your gun or the deal blows up. Possible ambush or police sting.\nBase pay: $" + dMin + "-$" + dMax + " + " + contractXpDelivery + " XP | Fast bonus <4m (+" + contractTacticalBonusPct + "%)."), true, () => {
                CloseMenu();
                StartRecruiterContract(capturedZone, ContractType.Delivery);
            }, System.Drawing.Color.FromArgb(255, 140, 255, 165));

            AddMenuEntry(L("Limpieza de zona rival ($", "Rival gang clearout ($") + aMin + "-$" + aMax + ")", L("Asalto tactico (infinito).\nElimina a " + aEn + " rivales + jefe de banda (puede huir en coche) y refuerzos en " + capturedZone.Id + ". Recoge el botin fisico al terminar.\nPaga base: $" + aMin + "-$" + aMax + " + " + contractXpAssault + " XP | Bono sin bajas (+" + contractTacticalBonusPct + "%).", "Tactical assault (endless).\nEliminate " + aEn + " rivals + gang boss (may flee by car) and reinforcements in " + capturedZone.Id + ". Pick up the physical loot crate.\nBase pay: $" + aMin + "-$" + aMax + " + " + contractXpAssault + " XP | No-downed bonus (+" + contractTacticalBonusPct + "%)."), true, () => {
                CloseMenu();
                StartRecruiterContract(capturedZone, ContractType.ClearZone);
            }, System.Drawing.Color.FromArgb(255, 255, 185, 130));

            AddMenuEntry(L("Escolta VIP ($", "VIP Escort ($") + vMin + "-$" + vMax + ")", L("Traslado con persecucion (infinito).\nRecoge a un VIP aqui y llevalo a salvo a su destino en " + capturedZone.Id + " mientras coches rivales te persiguen (ideal para drive-by).\nPaga base: $" + vMin + "-$" + vMax + " + " + contractXpAssault + " XP | Bono rapidez <4m (+" + contractTacticalBonusPct + "%).", "High-speed escort (endless).\nPick up a VIP here and drive them safely to their drop-off in " + capturedZone.Id + " while rival cars chase you.\nBase pay: $" + vMin + "-$" + vMax + " + " + contractXpAssault + " XP | Fast bonus <4m (+" + contractTacticalBonusPct + "%)."), true, () => {
                CloseMenu();
                StartRecruiterContract(capturedZone, ContractType.VipEscort);
            }, System.Drawing.Color.FromArgb(255, 140, 220, 255));

            AddMenuEntry(L("Defender cargamento ($", "Defend cargo ($") + fMin + "-$" + fMax + ")", L("Supervivencia por oleadas (infinito).\nCustodia un cargamento en " + capturedZone.Id + " durante 90s contra 3 oleadas. Ideal para colocar a tu equipo en modo Defender (HOLD).\nPaga base: $" + fMin + "-$" + fMax + " + " + contractXpAssault + " XP | Bono sin bajas (+" + contractTacticalBonusPct + "%).", "Wave defense (endless).\nGuard a cargo drop in " + capturedZone.Id + " for 90s against 3 waves. Great for Hold mode.\nBase pay: $" + fMin + "-$" + fMax + " + " + contractXpAssault + " XP | No-downed bonus (+" + contractTacticalBonusPct + "%)."), true, () => {
                CloseMenu();
                StartRecruiterContract(capturedZone, ContractType.DefendCargo);
            }, System.Drawing.Color.FromArgb(255, 255, 225, 130));

            AddMenuEntry(L("Robo de vehiculo custodiado ($", "Guarded vehicle theft ($") + tMin + "-$" + tMax + ")", L("Robo de lujo en 3 fases (infinito).\nElimina a " + tEn + " guardias en " + capturedZone.Id + ", roba el vehiculo deportivo/lujo (alarma policial o coche perseguidor) y entregalo cerca de este Reclutador.\nPaga segun % estado | Bono Impecable >=85% (+25%).", "3-phase luxury heist (endless).\nClear " + tEn + " guards in " + capturedZone.Id + ", steal the sports/luxury car (police alarm or pursuit car) and deliver it near this Recruiter.\nPay scales with condition | Pristine >=85% bonus (+25%)."), true, () => {
                CloseMenu();
                StartRecruiterContract(capturedZone, ContractType.VehicleTheft);
            }, System.Drawing.Color.FromArgb(255, 130, 255, 230));

            AddMenuEntry(L("Asalto a convoy en movimiento ($", "Moving convoy ambush ($") + cMin + "-$" + cMax + ")", L("Intercepcion en carretera (infinito).\nIntercepta un furgon/blindado con coche escolta armado circulando por " + capturedZone.Id + " y elimina a todos sus ocupantes (no hace falta destruir los coches).\nPaga base: $" + cMin + "-$" + cMax + " + " + contractXpAssault + " XP | Bono sin bajas (+" + contractTacticalBonusPct + "%).", "Road interception (endless).\nIntercept a moving cargo/armored truck with armed escort in " + capturedZone.Id + " and eliminate all occupants (no need to destroy the cars).\nBase pay: $" + cMin + "-$" + cMax + " + " + contractXpAssault + " XP | No-downed bonus (+" + contractTacticalBonusPct + "%)."), true, () => {
                CloseMenu();
                StartRecruiterContract(capturedZone, ContractType.ConvoyIntercept);
            }, System.Drawing.Color.FromArgb(255, 255, 165, 100));
        }

        private void StartRecruiterContract(FixerZone zone, ContractType type) {
            if (zone == null || activeContract != null) return;

            ContractSpot[] spots = GetContractSpotsForMission(zone.Id, type);
            Vector3 playerPos = Player.Character.Position;
            List<ContractSpot> candidates = new List<ContractSpot>();
            for (int i = 0; i < spots.Length; i++) {
                if (spots[i].Pos.DistanceTo(playerPos) >= 150.0f) {
                    candidates.Add(spots[i]);
                }
            }
            ContractSpot chosen = (candidates.Count > 0) ? candidates[rng.Next(candidates.Count)] : spots[rng.Next(spots.Length)];

            bool needsRoad = (type == ContractType.VipEscort || type == ContractType.Delivery);
            Vector3 targetPos = ResolveSafeContractSpotPos(chosen.Pos, needsRoad);

            int minPay, maxPay, enemyCount;
            GetContractPayoutRange(zone.Id, type, out minPay, out maxPay, out enemyCount);
            int reward = minPay + (rng.Next(Math.Max(1, (maxPay - minPay) / 25 + 1)) * 25);

            ActiveContract c = new ActiveContract();
            c.Type = type;
            c.ZoneId = zone.Id;
            c.LocationLabel = chosen.Label;
            c.TargetPos = targetPos;
            c.Reward = reward;
            c.XpReward = (type == ContractType.Delivery) ? contractXpDelivery : contractXpAssault;
            c.HasTimer = (type == ContractType.Delivery);
            c.RemainingMs = contractDeliveryMinutes * 60000.0;
            c.DefendRemainingMs = 90000.0;
            c.ElapsedMs = 0.0;
            c.GuardDownedDuringContract = false;

            if (type == ContractType.VehicleTheft) {
                c.BonusType = ContractBonusType.PristineVehicle;
                string vModel, vLabel;
                PickVehicleTheftModel(zone.Id, out vModel, out vLabel);
                c.TargetVehicleLabel = vLabel;
                ContractSpot customDrop;
                if (theftDropoffByZone.TryGetValue(zone.Id, out customDrop) && customDrop != null) {
                    c.DropoffPos = ResolveSafeContractSpotPos(customDrop.Pos, false);
                } else {
                    Vector3 dropPos = zone.Position;
                    float dropHeading;
                    Vector3 foundDrop;
                    if (TryFindOpenRoadNode(zone.Position, 6.0f, 36.0f, false, out foundDrop, out dropHeading)) {
                        dropPos = foundDrop;
                    } else {
                        try {
                            Vector3 st = World.GetNextPositionOnStreet(zone.Position);
                            if (st != Vector3.Zero) dropPos = st;
                        } catch { }
                    }
                    c.DropoffPos = ResolveSafeContractSpotPos(dropPos, true);
                }
            } else if (type == ContractType.ClearZone || type == ContractType.DefendCargo || type == ContractType.ConvoyIntercept) {
                c.BonusType = (activeGuards.Count > 0) ? ContractBonusType.NoGuardDowned : ContractBonusType.FastClear;
            } else {
                c.BonusType = ContractBonusType.FastClear;
            }

            if (type == ContractType.Delivery) {
                int roll = rng.Next(100);
                if (roll < 40) c.Twist = DeliveryTwist.Clean;
                else if (roll < 80) c.Twist = DeliveryTwist.Ambush;
                else c.Twist = DeliveryTwist.PoliceRaid;
            }

            if (type == ContractType.ConvoyIntercept) {
                if (!SpawnConvoyEncounter(c, playerPos)) {
                    CleanupContractEntities(c);
                    ShowMessage(L("No se encontro una avenida despejada para el convoy. Muevete un poco y reintenta.", "No clear avenue found for the convoy. Move slightly and retry."), 3500);
                    return;
                }
                c.LocationLabel = zone.Id + " (" + c.TargetVehicleLabel + ")";
            } else if (type == ContractType.VipEscort) {
                // Spawnear al VIP justo junto al Reclutador.
                Vector3 vipPos = playerPos.Around(3.0f);
                if (Exists(zone.FixerPed)) {
                    try { vipPos = zone.FixerPed.GetOffsetPosition(new Vector3(1.8f, 1.8f, 0.0f)); } catch { }
                }
                Model vipModel = ParseModel("M_M_Business_02", "M_Y_Business_02");
                Ped vip = SpawnPedWithFallback(vipModel, vipPos);
                if (!Exists(vip)) {
                    ShowMessage(L("No se pudo crear el contacto VIP.", "Could not spawn VIP contact."), 3000);
                    return;
                }
                try {
                    vip.isRequiredForMission = true;
                    vip.MaxHealth = 350;
                    vip.Health = 350;
                    vip.Armor = 60;
                    vip.RelationshipGroup = RelationshipGroup.Player;
                    vip.ChangeRelationship(RelationshipGroup.Player, Relationship.Companion);
                    vip.CantBeDamagedByRelationshipGroup(RelationshipGroup.Player, true);
                    vip.Task.RunTo(playerPos, true);
                    Blip vb = vip.AttachBlip();
                    if (vb != null) {
                        vb.Color = BlipColor.Cyan;
                        vb.Friendly = true;
                        SafeSetBlipName(vb, "VIP");
                        c.VipBlip = vb;
                    }
                } catch { }
                c.VipPed = vip;
                c.EncounterSpawned = true;
            } else {
                try {
                    Blip b = Blip.AddBlip(targetPos);
                    if (b != null) {
                        b.Color = (type == ContractType.Delivery) ? BlipColor.Yellow : ((type == ContractType.DefendCargo) ? BlipColor.Orange : BlipColor.Red);
                        SafeSetBlipName(b, GetContractTypeTitle(type));
                        b.RouteActive = true;
                        c.ObjectiveBlip = b;
                    }
                } catch { }
            }

            activeContract = c;
            contractScanMs = 0.0;

            if (type == ContractType.Delivery) {
                RecruiterSpeak(zone, L("Lleva este paquete a " + chosen.Label + ". Ve tranquilo o sus escoltas se pondran nerviosos.", "Take this package to " + chosen.Label + ". Stay cool or his guards will get jumpy."), "GENERIC_YES");
                ShowMessage(L("ENCARGO: Entrega en " + chosen.Label + " | Paga $" + reward + " | " + contractDeliveryMinutes + " min.", "JOB: Delivery at " + chosen.Label + " | Pay $" + reward + " | " + contractDeliveryMinutes + " min."), 5000);
            } else if (type == ContractType.VipEscort) {
                RecruiterSpeak(zone, L("Sube al VIP a un coche y llevalo a " + chosen.Label + ". Ojo con los perseguidores.", "Get the VIP into a car and drive to " + chosen.Label + ". Watch for tails."), "GENERIC_YES");
                ShowMessage(L("ESCOLTA VIP: Consigue un coche para el VIP y llevalo a " + chosen.Label + " ($" + reward + ").", "VIP ESCORT: Get a car for the VIP and drive to " + chosen.Label + " ($" + reward + ")."), 5000);
            } else if (type == ContractType.DefendCargo) {
                RecruiterSpeak(zone, L("Ve a " + chosen.Label + " y protege el cargamento durante 90 segundos.", "Head to " + chosen.Label + " and hold the cargo for 90 seconds."), "GENERIC_YES");
                ShowMessage(L("DEFENSA: Ve a " + chosen.Label + " para custodiar el cargamento ($" + reward + ").", "DEFEND: Head to " + chosen.Label + " to guard the cargo ($" + reward + ")."), 5000);
            } else if (type == ContractType.VehicleTheft) {
                RecruiterSpeak(zone, L("Quiero ese " + c.TargetVehicleLabel + " en " + chosen.Label + ". Traelo entero y te pago extra.", "I want that " + c.TargetVehicleLabel + " at " + chosen.Label + ". Bring it clean for a bonus."), "GENERIC_YES");
                ShowMessage(L("ROBO VEHICULO: Roba el " + c.TargetVehicleLabel + " en " + chosen.Label + " y traelo cerca del Reclutador ($" + reward + ").", "VEHICLE THEFT: Steal the " + c.TargetVehicleLabel + " at " + chosen.Label + " and deliver it near the Recruiter ($" + reward + ")."), 5200);
            } else if (type == ContractType.ConvoyIntercept) {
                RecruiterSpeak(zone, L("Un " + c.TargetVehicleLabel + " con escolta armada acaba de salir. Interceptalos y acaba con todos.", "An escorted " + c.TargetVehicleLabel + " just rolled out. Intercept them and take them all out."), "GENERIC_YES");
                ShowMessage(L("CONVOY: Intercepta el " + c.TargetVehicleLabel + " y elimina a todos sus ocupantes en " + zone.Id + " ($" + reward + ").", "CONVOY: Intercept the " + c.TargetVehicleLabel + " and eliminate all occupants in " + zone.Id + " ($" + reward + ")."), 5200);
            } else {
                RecruiterSpeak(zone, L("Limpia esa banda en " + chosen.Label + " y recogete el botin.", "Clear out that crew at " + chosen.Label + " and grab the stash."), "GENERIC_YES");
                ShowMessage(L("ASALTO: Limpia la banda en " + chosen.Label + " y recoge el botin ($" + reward + ").", "ASSAULT: Clear the gang at " + chosen.Label + " and grab the loot ($" + reward + ")."), 5000);
            }
        }

        private Weapon PickContractEnemyWeapon(string zoneId) {
            int r = rng.Next(100);
            if (zoneId == "Alderney") return (r < 45) ? Weapon.Rifle_M4 : ((r < 80) ? Weapon.Rifle_AK47 : Weapon.Shotgun_Baretta);
            if (zoneId == "Algonquin") return (r < 45) ? Weapon.Rifle_AK47 : ((r < 80) ? Weapon.SMG_MP5 : Weapon.Shotgun_Basic);
            if (zoneId == "Bohan") return (r < 50) ? Weapon.SMG_MP5 : ((r < 80) ? Weapon.SMG_Uzi : Weapon.Shotgun_Basic);
            return (r < 55) ? Weapon.Handgun_Glock : Weapon.SMG_Uzi;
        }

        private Model PickContractEnemyModel(string zoneId) {
            string[] models;
            if (zoneId == "Alderney") models = new string[] { "M_Y_GMaf_Hi_01", "M_Y_GMaf_Hi_02", "M_Y_GBik_Lo_01", "M_Y_GIRI_Lo_01" };
            else if (zoneId == "Algonquin") models = new string[] { "M_Y_GTri_Lo_01", "M_Y_GMaf_Lo_01", "M_Y_GKor_Lo_01", "M_Y_GAfr_Hi_01" };
            else if (zoneId == "Bohan") models = new string[] { "M_Y_GLAT_Lo_01", "M_Y_GJam_Lo_01", "M_Y_GAfr_Lo_01", "M_Y_GAlb_Lo_01" };
            else models = new string[] { "M_Y_GRus_Lo_01", "M_Y_GAlb_Lo_01", "M_Y_GJam_Lo_01", "M_Y_Hardman_01" };
            Model m = ParseModel(models[rng.Next(models.Length)], "M_Y_GRus_Lo_01");
            return m.isValid ? m : new Model("M_Y_GRus_Lo_01");
        }

        private bool IsLineClearEnv(Vector3 from, Vector3 to, bool checkVehicles, bool checkObjects) {
            try {
                return GTA.Native.Function.Call<bool>(
                    "IS_LINE_OF_SIGHT_CLEAR",
                    from.X, from.Y, from.Z,
                    to.X, to.Y, to.Z,
                    true, checkVehicles, false, checkObjects, false);
            } catch {
                return true;
            }
        }

        private bool IsVehicleFootprintClear(Vector3 pos, float headingDeg, float halfLen, float halfWidth, List<Vehicle> existingVehs) {
            try {
                double rad = headingDeg * (Math.PI / 180.0);
                // En GTA IV heading 0 apunta a +Y (Norte), 90 apunta a -X (Oeste): fwd = (-sin, cos), right = (cos, sin)
                float fx = -(float)Math.Sin(rad);
                float fy = (float)Math.Cos(rad);
                float rx = (float)Math.Cos(rad);
                float ry = (float)Math.Sin(rad);

                // Comprobar que el suelo delante y detras es plano (sin escaleras ni desniveles bruscos)
                Vector3 frontPt = new Vector3(pos.X + fx * halfLen, pos.Y + fy * halfLen, pos.Z);
                Vector3 backPt = new Vector3(pos.X - fx * halfLen, pos.Y - fy * halfLen, pos.Z);
                float fz = World.GetGroundZ(frontPt);
                float bz = World.GetGroundZ(backPt);
                if (fz <= -50.0f || bz <= -50.0f) return false;
                if (Math.Abs(fz - pos.Z) > 0.95f || Math.Abs(bz - pos.Z) > 0.95f) return false;

                // Evitar solapamiento con otros coches del contrato
                if (existingVehs != null) {
                    for (int i = 0; i < existingVehs.Count; i++) {
                        if (Exists(existingVehs[i]) && existingVehs[i].Position.DistanceTo(pos) < 5.6f) return false;
                    }
                }

                // Probar dos alturas (chasis y techo) hacia frente, atras, costados y 4 esquinas
                float[] heights = new float[] { 0.65f, 1.35f };
                float diagF = halfLen * 0.88f;
                float diagR = halfWidth * 0.88f;
                for (int hi = 0; hi < heights.Length; hi++) {
                    float z = pos.Z + heights[hi];
                    Vector3 cPt = new Vector3(pos.X, pos.Y, z);
                    if (!IsLineClearEnv(cPt, new Vector3(pos.X + fx * halfLen, pos.Y + fy * halfLen, z), true, true)) return false;
                    if (!IsLineClearEnv(cPt, new Vector3(pos.X - fx * halfLen, pos.Y - fy * halfLen, z), true, true)) return false;
                    if (!IsLineClearEnv(cPt, new Vector3(pos.X + rx * halfWidth, pos.Y + ry * halfWidth, z), true, true)) return false;
                    if (!IsLineClearEnv(cPt, new Vector3(pos.X - rx * halfWidth, pos.Y - ry * halfWidth, z), true, true)) return false;
                    if (!IsLineClearEnv(cPt, new Vector3(pos.X + fx * diagF + rx * diagR, pos.Y + fy * diagF + ry * diagR, z), true, true)) return false;
                    if (!IsLineClearEnv(cPt, new Vector3(pos.X + fx * diagF - rx * diagR, pos.Y + fy * diagF - ry * diagR, z), true, true)) return false;
                    if (!IsLineClearEnv(cPt, new Vector3(pos.X - fx * diagF + rx * diagR, pos.Y - fy * diagF + ry * diagR, z), true, true)) return false;
                    if (!IsLineClearEnv(cPt, new Vector3(pos.X - fx * diagF - rx * diagR, pos.Y - fy * diagF - ry * diagR, z), true, true)) return false;
                }
                return true;
            } catch {
                return false;
            }
        }

        private bool TryFindBestVehicleHeadingAt(Vector3 pos, float halfLen, float halfWidth, List<Vehicle> existingVehs, out float bestHeading) {
            bestHeading = 0.0f;
            bool found = false;
            float bestScore = -1.0f;
            float z = pos.Z + 0.9f;
            Vector3 cPt = new Vector3(pos.X, pos.Y, z);

            for (int i = 0; i < 8; i++) {
                float h = i * 22.5f;
                if (!IsVehicleFootprintClear(pos, h, halfLen, halfWidth, existingVehs)) continue;

                // Puntuar orientaciones que queden paralelas al callejon/calle (mayor holgura longitudinal)
                double rad = h * (Math.PI / 180.0);
                float fx = -(float)Math.Sin(rad);
                float fy = (float)Math.Cos(rad);
                float score = 0.0f;
                if (IsLineClearEnv(cPt, new Vector3(pos.X + fx * 6.0f, pos.Y + fy * 6.0f, z), true, true)) score += 2.0f;
                if (IsLineClearEnv(cPt, new Vector3(pos.X - fx * 6.0f, pos.Y - fy * 6.0f, z), true, true)) score += 2.0f;
                if (IsLineClearEnv(cPt, new Vector3(pos.X + fx * 10.0f, pos.Y + fy * 10.0f, z), true, false)) score += 1.0f;
                if (IsLineClearEnv(cPt, new Vector3(pos.X - fx * 10.0f, pos.Y - fy * 10.0f, z), true, false)) score += 1.0f;

                if (!found || score > bestScore) {
                    found = true;
                    bestScore = score;
                    bestHeading = (rng.Next(2) == 0) ? h : (h + 180.0f);
                }
            }
            return found;
        }

        private bool TryFindSafeCampVehicleSpot(Vector3 centerPos, float minR, float maxR, float halfLen, float halfWidth, List<Vehicle> existingVehs, bool allowRoadFallback, out Vector3 outPos, out float outHeading) {
            outPos = centerPos;
            outHeading = 0.0f;

            // 1) Probar anillos desde el punto central exigiendo linea de vista libre desde el centro (mismo callejon/patio)
            float[] radii = new float[] { minR, (minR + maxR) * 0.5f, maxR };
            Vector3 centerEye = new Vector3(centerPos.X, centerPos.Y, centerPos.Z + 0.9f);
            for (int ri = 0; ri < radii.Length; ri++) {
                float r = radii[ri];
                if (r < 0.5f) continue;
                int offsetDeg = rng.Next(360);
                for (int k = 0; k < 12; k++) {
                    double ang = (offsetDeg + k * 30.0) * (Math.PI / 180.0);
                    Vector3 cand = new Vector3(
                        centerPos.X + (float)(Math.Cos(ang) * r),
                        centerPos.Y + (float)(Math.Sin(ang) * r),
                        centerPos.Z);
                    try {
                        float gz = World.GetGroundZ(cand);
                        if (gz <= -50.0f || Math.Abs(gz - centerPos.Z) > 2.2f) continue;
                        cand.Z = gz + 0.15f;
                        // Asegurar que no esta detras de un edificio respecto al punto del contrato
                        if (!IsLineClearEnv(centerEye, new Vector3(cand.X, cand.Y, cand.Z + 0.9f), false, false)) continue;
                        float h;
                        if (TryFindBestVehicleHeadingAt(cand, halfLen, halfWidth, existingVehs, out h)) {
                            outPos = cand;
                            outHeading = h;
                            return true;
                        }
                    } catch { }
                }
            }

            // 2) Fallback opcional (para coche objetivo obligatorio): calzada abierta mas cercana al callejon
            if (allowRoadFallback) {
                Vector3 roadPos;
                float roadH;
                if (TryFindOpenRoadNode(centerPos, 0.0f, 24.0f, true, out roadPos, out roadH)) {
                    outPos = new Vector3(roadPos.X, roadPos.Y, roadPos.Z + 0.2f);
                    outHeading = roadH;
                    return true;
                }
            }
            return false;
        }

        private void SpawnContractCoverProps(ActiveContract c) {
            string[] coverModels = new string[] { "DYN_ROADBARRIER_LO", "CJ_Dumpster2", "woodenbox", "kb_barrel" };
            Vector3 centerEye = new Vector3(c.TargetPos.X, c.TargetPos.Y, c.TargetPos.Z + 0.85f);
            int placed = 0;
            for (int attempt = 0; attempt < 16 && placed < 4; attempt++) {
                try {
                    Model pm = new Model(coverModels[placed % coverModels.Length]);
                    if (!pm.isValid) continue;
                    double pang = (attempt * (Math.PI * 2.0 / 16.0)) + 0.25;
                    float prad = 2.4f + (attempt % 3) * 0.95f;
                    Vector3 pPos = new Vector3(
                        c.TargetPos.X + (float)(Math.Cos(pang) * prad),
                        c.TargetPos.Y + (float)(Math.Sin(pang) * prad),
                        c.TargetPos.Z);

                    float pgz = World.GetGroundZ(pPos);
                    if (pgz <= -50.0f || Math.Abs(pgz - c.TargetPos.Z) > 1.8f) continue;
                    pPos.Z = pgz + 0.1f;

                    // No bloquear coches ni quedar demasiado cerca de otro prop ya colocado
                    if (Exists(c.TargetVehicle) && c.TargetVehicle.Position.DistanceTo(pPos) < 3.4f) continue;
                    bool nearOther = false;
                    for (int vi = 0; vi < c.PropVehicles.Count; vi++) {
                        if (Exists(c.PropVehicles[vi]) && c.PropVehicles[vi].Position.DistanceTo(pPos) < 3.4f) { nearOther = true; break; }
                    }
                    if (!nearOther) {
                        for (int oi = 0; oi < c.PropObjects.Count; oi++) {
                            if (Exists(c.PropObjects[oi]) && c.PropObjects[oi].Position.DistanceTo(pPos) < 2.2f) { nearOther = true; break; }
                        }
                    }
                    if (nearOther) continue;

                    // Exigir linea de vista limpia desde el centro + margen libre de muros alrededor del prop
                    Vector3 pEye = new Vector3(pPos.X, pPos.Y, pPos.Z + 0.85f);
                    if (!IsLineClearEnv(centerEye, pEye, true, true)) continue;
                    if (!IsLineClearEnv(pEye, new Vector3(pPos.X + 1.15f, pPos.Y, pEye.Z), true, false)) continue;
                    if (!IsLineClearEnv(pEye, new Vector3(pPos.X - 1.15f, pPos.Y, pEye.Z), true, false)) continue;
                    if (!IsLineClearEnv(pEye, new Vector3(pPos.X, pPos.Y + 1.15f, pEye.Z), true, false)) continue;
                    if (!IsLineClearEnv(pEye, new Vector3(pPos.X, pPos.Y - 1.15f, pEye.Z), true, false)) continue;

                    GTA.Object prop = World.CreateObject(pm, pPos);
                    if (Exists(prop)) {
                        try {
                            prop.Heading = (float)(pang * (180.0 / Math.PI));
                            GTA.Native.Function.Call("PLACE_OBJECT_ON_GROUND_PROPERLY", prop);
                        } catch { }
                        c.PropObjects.Add(prop);
                        placed++;
                    }
                } catch { }
            }
        }

        private void SpawnContractEncounter(ActiveContract c) {
            if (c == null || c.EncounterSpawned) return;
            c.EncounterSpawned = true;
            c.HudGraceMs = 500.0;

            // Respetar el punto exacto guardado (ajustando solo altura del suelo real) para no mover los callejones elegidos.
            try {
                float gz = World.GetGroundZ(c.TargetPos);
                if (gz > -50.0f && Math.Abs(gz - c.TargetPos.Z) <= 4.0f) {
                    c.TargetPos = new Vector3(c.TargetPos.X, c.TargetPos.Y, gz + 0.1f);
                }
            } catch { }

            if (c.Type == ContractType.DefendCargo) {
                SpawnDefendCargoEncounter(c);
                return;
            }

            int minPay, maxPay, enemyCount;
            GetContractPayoutRange(c.ZoneId, c.Type, out minPay, out maxPay, out enemyCount);

            if (c.Type == ContractType.Delivery && c.Twist != DeliveryTwist.Ambush) {
                SpawnDeliveryBuyerEncounter(c);
                return;
            }

            if (c.Type == ContractType.VehicleTheft) {
                SpawnVehicleTheftTarget(c);
            } else {
                SpawnGangCampVehicles(c);
            }

            SpawnContractCoverProps(c);
            SpawnGangCampEnemies(c, enemyCount);

            if (c.Type == ContractType.Delivery && c.Twist == DeliveryTwist.Ambush) {
                ShowMessage(L("Es una emboscada! Elimina a los rivales en " + c.LocationLabel + " y recoge el pago!", "It's an ambush! Take out the rivals at " + c.LocationLabel + " and grab the stash!"), 4500);
                if (activeGuards.Count > 0) {
                    GuardBanter(activeGuards[0], PickBanter(BanterCombatLines), "GENERIC_INSULT");
                }
            }
        }

        private void SpawnDefendCargoEncounter(ActiveContract c) {
            SpawnContractCoverProps(c);
            try {
                Model crateM = new Model("woodenbox");
                if (crateM.isValid) {
                    GTA.Object cargo = World.CreateObject(crateM, c.TargetPos);
                    if (Exists(cargo)) {
                        GTA.Native.Function.Call("PLACE_OBJECT_ON_GROUND_PROPERLY", cargo);
                        c.PropObjects.Add(cargo);
                    }
                }
            } catch { }
        }

        private void SpawnDeliveryBuyerEncounter(ActiveContract c) {
            try {
                Model buyerModel = ParseModel("M_Y_Dealer", "M_Y_GenStreet_11");
                Vector3 bPos = c.TargetPos;
                try {
                    float gz = World.GetGroundZ(bPos);
                    if (gz > -50.0f && Math.Abs(gz - bPos.Z) <= 3.0f) bPos.Z = gz + 0.1f;
                } catch { }
                Ped buyer = World.CreatePed(buyerModel, bPos);
                if (!Exists(buyer)) return;

                buyer.BlockPermanentEvents = true;
                buyer.Invincible = true;
                buyer.isRequiredForMission = true;
                buyer.Task.StandStill(-1);
                c.BuyerPed = buyer;
                c.TargetPos = buyer.Position;

                Vector3 buyerEye = new Vector3(buyer.Position.X, buyer.Position.Y, buyer.Position.Z + 0.9f);
                for (int ei = 0; ei < 2; ei++) {
                    try {
                        Vector3 ep = buyer.Position;
                        // Probar posicion lateral solo si tiene linea despejada de edificios; si es pasillo estrecho, nacer junto al comprador y dar un paso natural
                        float[] dists = new float[] { 1.6f, 0.9f };
                        float sign = (ei == 0) ? -1.0f : 1.0f;
                        for (int di = 0; di < dists.Length; di++) {
                            Vector3 cand = buyer.GetOffsetPosition(new Vector3(sign * dists[di], -0.45f, 0.0f));
                            float gz = World.GetGroundZ(cand);
                            if (gz > -50.0f && Math.Abs(gz - buyer.Position.Z) <= 1.2f) {
                                cand.Z = gz + 0.1f;
                                if (IsLineClearEnv(buyerEye, new Vector3(cand.X, cand.Y, cand.Z + 0.9f), true, true)) {
                                    ep = cand;
                                    break;
                                }
                            }
                        }
                        Ped esc = World.CreatePed(PickContractEnemyModel(c.ZoneId), ep, RelationshipGroup.Criminal);
                        if (!Exists(esc)) continue;
                        esc.isRequiredForMission = true;
                        esc.RelationshipGroup = RelationshipGroup.Criminal;
                        esc.ChangeRelationship(RelationshipGroup.Player, Relationship.Neutral);
                        esc.Accuracy = 48;
                        GiveWeaponWithAmmo(esc, PickContractEnemyWeapon(c.ZoneId), false, 140);
                        try { esc.Weapons.Select(Weapon.Unarmed); } catch { }
                        esc.Task.GuardCurrentPosition();
                        c.BuyerEscorts.Add(esc);
                    } catch { }
                }
            } catch { }
        }

        private void SpawnVehicleTheftTarget(ActiveContract c) {
            try {
                string vModelName = "SULTANRS";
                string dummyLabel;
                if (!string.IsNullOrEmpty(c.TargetVehicleLabel)) {
                    if (c.TargetVehicleLabel == "Infernus") vModelName = "INFERNUS";
                    else if (c.TargetVehicleLabel == "Turismo") vModelName = "TURISMO";
                    else if (c.TargetVehicleLabel == "Super GT") vModelName = "SUPERGT";
                    else if (c.TargetVehicleLabel == "Cognoscenti") vModelName = "COGNOSCENTI";
                    else if (c.TargetVehicleLabel == "Comet") vModelName = "COMET";
                    else if (c.TargetVehicleLabel == "Coquette") vModelName = "COQUETTE";
                    else if (c.TargetVehicleLabel == "Huntley Sport") vModelName = "HUNTLEY";
                    else if (c.TargetVehicleLabel == "Banshee") vModelName = "BANSHEE";
                    else if (c.TargetVehicleLabel == "Feltzer") vModelName = "FELTZER";
                    else vModelName = "SULTANRS";
                } else {
                    PickVehicleTheftModel(c.ZoneId, out vModelName, out dummyLabel);
                    c.TargetVehicleLabel = dummyLabel;
                }
                Model tm = new Model(vModelName);
                if (!tm.isValid) tm = new Model("SULTANRS");

                Vector3 carPos = c.TargetPos;
                float carHeading = 0.0f;
                try {
                    float gz = World.GetGroundZ(carPos);
                    if (gz > -50.0f) carPos.Z = gz + 0.15f;
                } catch { }

                // 1) Intentar aparcar justo en el punto elegido alineado con el callejon; 2) Si no cabe, buscar hueco libre cercano
                if (!TryFindBestVehicleHeadingAt(carPos, 2.55f, 1.25f, null, out carHeading)) {
                    Vector3 safePos;
                    float safeH;
                    if (TryFindSafeCampVehicleSpot(c.TargetPos, 2.5f, 12.0f, 2.55f, 1.25f, null, true, out safePos, out safeH)) {
                        carPos = safePos;
                        carHeading = safeH;
                    }
                }

                Vehicle targetCar = World.CreateVehicle(tm, new Vector3(carPos.X, carPos.Y, carPos.Z + 0.15f));
                if (Exists(targetCar)) {
                    targetCar.Heading = carHeading;
                    targetCar.DoorLock = DoorLock.None;
                    GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", targetCar);
                    c.TargetVehicle = targetCar;
                    c.CachedVehicleHealthPct = 100;
                    SafeDeleteBlip(c.ObjectiveBlip);
                    c.ObjectiveBlip = null;
                    Blip tb = targetCar.AttachBlip();
                    if (tb != null) {
                        tb.Color = BlipColor.Cyan;
                        SafeSetBlipName(tb, L("Coche objetivo", "Target car"));
                        c.TargetVehicleBlip = tb;
                    }
                }
            } catch { }
        }

        private void SpawnGangCampVehicles(ActiveContract c) {
            string[] gangCarModels = new string[] { "PMP600", "SCHAFTER", "CAVALCADE", "SENTINEL", "BURRITO", "LANDSTALKER" };
            // Buscar hasta 2 huecos realmente despejados y alineados al callejon; si es un pasaje estrecho, no forzar coches dentro de edificios.
            for (int vi = 0; vi < 2; vi++) {
                try {
                    Vector3 vPos;
                    float vHeading;
                    if (!TryFindSafeCampVehicleSpot(c.TargetPos, 4.2f, 13.0f, 2.65f, 1.30f, c.PropVehicles, false, out vPos, out vHeading)) {
                        break;
                    }
                    Model carModel = new Model(gangCarModels[rng.Next(gangCarModels.Length)]);
                    if (!carModel.isValid) continue;
                    Vehicle gCar = World.CreateVehicle(carModel, new Vector3(vPos.X, vPos.Y, vPos.Z + 0.15f));
                    if (Exists(gCar)) {
                        gCar.Heading = vHeading;
                        GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", gCar);
                        c.PropVehicles.Add(gCar);
                    }
                } catch { }
            }
        }

        private Vector3 FindSafePedSpawnAnchor(ActiveContract c) {
            Vector3 anchor = c.TargetPos;
            try {
                float gz = World.GetGroundZ(anchor);
                if (gz > -50.0f && Math.Abs(gz - anchor.Z) <= 3.0f) anchor.Z = gz + 0.1f;
            } catch { }

            // Si un coche objetivo ocupa exactamente el centro, colocar el ancla peatonal justo al costado libre del coche
            if (Exists(c.TargetVehicle) && c.TargetVehicle.Position.DistanceTo(anchor) < 2.6f) {
                Vector3 vPos = c.TargetVehicle.Position;
                Vector3 vEye = new Vector3(vPos.X, vPos.Y, vPos.Z + 0.9f);
                for (int k = 0; k < 8; k++) {
                    double ang = k * (Math.PI * 2.0 / 8.0);
                    Vector3 cand = new Vector3(vPos.X + (float)(Math.Cos(ang) * 2.8), vPos.Y + (float)(Math.Sin(ang) * 2.8), vPos.Z);
                    try {
                        float gz = World.GetGroundZ(cand);
                        if (gz <= -50.0f || Math.Abs(gz - vPos.Z) > 1.5f) continue;
                        cand.Z = gz + 0.1f;
                        if (IsLineClearEnv(vEye, new Vector3(cand.X, cand.Y, cand.Z + 0.9f), false, true)) {
                            return cand;
                        }
                    } catch { }
                }
            }
            return anchor;
        }

        private bool TryPickContractCampPatrolPoint(ActiveContract c, Ped enemy, float minR, float maxR, out Vector3 dest) {
            dest = c.TargetPos;
            if (c == null || !Exists(enemy)) return false;
            Vector3 center = c.TargetPos;
            Vector3 curPos = enemy.Position;
            Vector3 centerEye = new Vector3(center.X, center.Y, center.Z + 0.9f);

            for (int attempt = 0; attempt < 14; attempt++) {
                double ang = rng.NextDouble() * Math.PI * 2.0;
                float radius = minR + (float)(rng.NextDouble() * Math.Max(0.5f, maxR - minR));
                Vector3 cand = new Vector3(
                    center.X + (float)(Math.Cos(ang) * radius),
                    center.Y + (float)(Math.Sin(ang) * radius),
                    center.Z);
                try {
                    float gz = World.GetGroundZ(cand);
                    if (gz <= -50.0f || Math.Abs(gz - center.Z) > 2.4f) continue;
                    cand.Z = gz + 0.1f;

                    if (cand.DistanceTo(curPos) < 1.8f) continue;
                    if (Exists(c.TargetVehicle) && c.TargetVehicle.Position.DistanceTo(cand) < 2.6f) continue;

                    // Verificar que el destino no este dentro de un edificio/pared y tenga linea despejada desde el punto central
                    if (!IsLineClearEnv(new Vector3(cand.X, cand.Y, cand.Z + 1.5f), new Vector3(cand.X, cand.Y, cand.Z + 0.35f), false, false)) continue;
                    if (attempt < 9 && !IsLineClearEnv(centerEye, new Vector3(cand.X, cand.Y, cand.Z + 0.9f), false, false)) continue;

                    dest = cand;
                    return true;
                } catch { }
            }
            return false;
        }

        private void PlayContractEnemyIdleAnim(Ped enemy, Vector3 centerPos, int variant) {
            if (!Exists(enemy) || enemy.isDead || enemy.isInVehicle()) return;
            try {
                enemy.Task.ClearAll();
                enemy.Weapons.Select(Weapon.Unarmed);
                float leanH;
                if (variant == 3 && TryFindNearbyWallOrCarHeading(enemy.Position, out leanH)) {
                    enemy.Heading = leanH;
                    if (leanAnimSet == null) leanAnimSet = new AnimationSet("amb@lean_idles");
                    enemy.Task.PlayAnimation(leanAnimSet, "lean_idle_a", 4.0f, AnimationFlags.Unknown05);
                    return;
                }
                Vector3 toCenter = centerPos - enemy.Position;
                if (toCenter.Length() > 0.4f) {
                    enemy.Heading = ComputeHeadingFromDelta(toCenter.X, toCenter.Y);
                }
                int act = variant % 3;
                if (act == 0) {
                    if (medicAnimSet == null) medicAnimSet = new AnimationSet("amb@smoking_spliff");
                    enemy.Task.PlayAnimation(medicAnimSet, "create_spliff", 4.0f, AnimationFlags.Unknown05);
                } else if (act == 1) {
                    if (patientAnimSet == null) patientAnimSet = new AnimationSet("amb@drugd_def");
                    enemy.Task.PlayAnimation(patientAnimSet, "DrugD_Default", 4.0f, AnimationFlags.Unknown05);
                } else {
                    enemy.Task.UseMobilePhone(14000);
                }
            } catch { }
        }

        private void UpdateContractCampPatrol(ActiveContract c) {
            if (c == null || c.EnemiesAlerted || c.Enemies.Count == 0) return;
            if (c.Type != ContractType.ClearZone && c.Type != ContractType.VehicleTheft && !(c.Type == ContractType.Delivery && c.Twist == DeliveryTwist.Ambush)) return;

            while (c.EnemyCampWalking.Count < c.Enemies.Count) c.EnemyCampWalking.Add(false);
            while (c.EnemyCampWalkTarget.Count < c.Enemies.Count) c.EnemyCampWalkTarget.Add(c.TargetPos);
            while (c.EnemyCampTimerMs.Count < c.Enemies.Count) c.EnemyCampTimerMs.Add(4000.0);

            for (int i = 0; i < c.Enemies.Count; i++) {
                Ped enemy = c.Enemies[i];
                if (!Exists(enemy) || enemy.isDead || enemy.isInVehicle()) continue;
                try {
                    Vector3 ePos = enemy.Position;
                    float distFromCenter = ePos.DistanceTo(c.TargetPos);

                    // Limite de radio estricto: si alguien se aleja demasiado (> 10.5m), regresar tranquilamente al centro
                    if (distFromCenter > 10.5f && !c.EnemyCampWalking[i]) {
                        c.EnemyCampWalking[i] = true;
                        c.EnemyCampWalkTarget[i] = c.TargetPos;
                        c.EnemyCampTimerMs[i] = 9000.0;
                        enemy.Task.ClearAll();
                        enemy.Task.GoTo(c.TargetPos);
                        continue;
                    }

                    c.EnemyCampTimerMs[i] -= 500.0;
                    if (c.EnemyCampWalking[i]) {
                        float dDest = ePos.DistanceTo(c.EnemyCampWalkTarget[i]);
                        if (dDest <= 1.35f || c.EnemyCampTimerMs[i] <= 0.0) {
                            c.EnemyCampWalking[i] = false;
                            c.EnemyCampTimerMs[i] = 6500.0 + rng.Next(6000);
                            PlayContractEnemyIdleAnim(enemy, c.TargetPos, rng.Next(4));
                        }
                    } else if (c.EnemyCampTimerMs[i] <= 0.0) {
                        Vector3 nextPt;
                        if (TryPickContractCampPatrolPoint(c, enemy, 2.0f, 8.5f, out nextPt)) {
                            c.EnemyCampWalking[i] = true;
                            c.EnemyCampWalkTarget[i] = nextPt;
                            c.EnemyCampTimerMs[i] = 8500.0;
                            enemy.Task.ClearAll();
                            enemy.Task.GoTo(nextPt);
                        } else {
                            c.EnemyCampTimerMs[i] = 6000.0 + rng.Next(4500);
                            PlayContractEnemyIdleAnim(enemy, c.TargetPos, rng.Next(4));
                        }
                    }
                } catch { }
            }
        }

        private void SpawnGangCampEnemies(ActiveContract c, int enemyCount) {
            try {
                GTA.Native.Function.Call("REQUEST_ANIMS", "amb@smoking_spliff");
                GTA.Native.Function.Call("REQUEST_ANIMS", "amb@drugd_def");
                GTA.Native.Function.Call("REQUEST_ANIMS", "amb@lean_idles");
            } catch { }

            Vector3 spawnAnchor = FindSafePedSpawnAnchor(c);
            Vector3 anchorEye = new Vector3(spawnAnchor.X, spawnAnchor.Y, spawnAnchor.Z + 0.9f);
            c.EnemiesAlerted = false;
            c.InitialEnemyCount = 0;

            for (int i = 0; i < enemyCount; i++) {
                try {
                    // Todos nacen en el punto seguro verificado (o micro-offset <= 0.85m con linea despejada) para evitar aparecer en edificios.
                    Vector3 ePos = spawnAnchor;
                    if (i > 0) {
                        double ang = i * (Math.PI * 2.0 / Math.Max(1, enemyCount));
                        Vector3 micro = new Vector3(
                            spawnAnchor.X + (float)(Math.Cos(ang) * 0.75),
                            spawnAnchor.Y + (float)(Math.Sin(ang) * 0.75),
                            spawnAnchor.Z);
                        try {
                            float gz = World.GetGroundZ(micro);
                            if (gz > -50.0f && Math.Abs(gz - spawnAnchor.Z) <= 0.8f) {
                                micro.Z = gz + 0.1f;
                                if (IsLineClearEnv(anchorEye, new Vector3(micro.X, micro.Y, micro.Z + 0.9f), true, true)) {
                                    ePos = micro;
                                }
                            }
                        } catch { }
                    }

                    bool isBoss = (c.Type == ContractType.ClearZone && i == 0);
                    Ped enemy = World.CreatePed(PickContractEnemyModel(c.ZoneId), ePos, RelationshipGroup.Criminal);
                    if (!Exists(enemy)) continue;
                    enemy.isRequiredForMission = true;
                    enemy.RelationshipGroup = RelationshipGroup.Criminal;
                    enemy.ChangeRelationship(RelationshipGroup.Player, Relationship.Neutral);
                    enemy.Accuracy = isBoss ? 70 : ((c.ZoneId == "Alderney") ? 65 : ((c.ZoneId == "Algonquin") ? 55 : 42));
                    if (isBoss) {
                        enemy.MaxHealth = 320;
                        enemy.Health = 320;
                        enemy.Armor = 80;
                        c.BossPed = enemy;
                    } else if (c.ZoneId == "Alderney" || c.ZoneId == "Algonquin") {
                        enemy.Armor = 45;
                    }

                    Weapon ew = isBoss ? Weapon.Rifle_AK47 : PickContractEnemyWeapon(c.ZoneId);
                    GiveWeaponWithAmmo(enemy, ew, false, 200);
                    try { enemy.Weapons.Select(Weapon.Unarmed); } catch { }

                    c.Enemies.Add(enemy);
                    c.EnemyWeapons.Add(ew);
                    c.InitialEnemyCount++;

                    // Nada mas nacer, dispersarlos caminando sobre el navmesh real dentro de un radio limitado (2-8.5m).
                    Vector3 walkDest;
                    if (i > 0 && TryPickContractCampPatrolPoint(c, enemy, 2.2f, 8.5f, out walkDest)) {
                        c.EnemyCampWalking.Add(true);
                        c.EnemyCampWalkTarget.Add(walkDest);
                        c.EnemyCampTimerMs.Add(8500.0);
                        try { enemy.Task.GoTo(walkDest); } catch { }
                    } else {
                        c.EnemyCampWalking.Add(false);
                        c.EnemyCampWalkTarget.Add(c.TargetPos);
                        c.EnemyCampTimerMs.Add(3000.0 + rng.Next(4000));
                        PlayContractEnemyIdleAnim(enemy, c.TargetPos, i % 4);
                    }

                    try {
                        Blip eb = enemy.AttachBlip();
                        if (eb != null) {
                            eb.Color = isBoss ? BlipColor.Orange : BlipColor.Red;
                            eb.Scale = isBoss ? 0.80f : 0.65f;
                            SafeSetBlipName(eb, isBoss ? L("Lider rival", "Gang Leader") : L("Rival", "Hostile"));
                            c.EnemyBlips.Add(eb);
                        } else {
                            c.EnemyBlips.Add(null);
                        }
                    } catch {
                        c.EnemyBlips.Add(null);
                    }
                } catch { }
            }
        }

        private void BlowDeliveryDeal(ActiveContract c) {
            if (c == null || c.DealBlown) return;
            c.DealBlown = true;
            c.Twist = DeliveryTwist.Ambush;
            c.EnemiesAlerted = true;
            try {
                if (Exists(c.BuyerPed)) {
                    c.BuyerPed.Invincible = false;
                    c.BuyerPed.BlockPermanentEvents = false;
                    c.BuyerPed.Task.FleeFromChar(Player.Character);
                }
            } catch { }

            for (int i = 0; i < c.BuyerEscorts.Count; i++) {
                Ped esc = c.BuyerEscorts[i];
                if (!Exists(esc) || esc.isDead) continue;
                try {
                    esc.Task.ClearAll();
                    esc.ChangeRelationship(RelationshipGroup.Player, Relationship.Hate);
                    Weapon w = PickContractEnemyWeapon(c.ZoneId);
                    GiveWeaponWithAmmo(esc, w, true, 160);
                    esc.Task.FightAgainstHatedTargets(60.0f);
                    c.Enemies.Add(esc);
                    c.EnemyWeapons.Add(w);
                    Blip eb = esc.AttachBlip();
                    if (eb != null) { eb.Color = BlipColor.Red; eb.Scale = 0.65f; c.EnemyBlips.Add(eb); }
                    else c.EnemyBlips.Add(null);
                } catch { }
            }
            c.BuyerEscorts.Clear();
            c.InitialEnemyCount = Math.Max(1, c.Enemies.Count);
            ShowMessage(L("Trato roto! Los escoltas abren fuego! Eliminalos y recoge el dinero.", "Deal blown! The buyer's guards opened fire! Take them out and grab the cash."), 4500);
        }

        private void SpawnContractReinforcementCar(ActiveContract c, Vector3 targetArea, bool isPursuit) {
            if (c == null) return;
            Vector3 spawnOrigin = targetArea;
            Vector3 playerPos = targetArea;
            float playerSpeed = 0.0f;
            try {
                playerPos = Player.Character.Position;
                if (Player.Character.isInVehicle() && Exists(Player.Character.CurrentVehicle)) {
                    playerSpeed = Player.Character.CurrentVehicle.Speed;
                    // En persecucion, aparecer por detras del jugador como en GTA IV base.
                    if (isPursuit) {
                        spawnOrigin = Player.Character.CurrentVehicle.GetOffsetPosition(new Vector3(0.0f, -58.0f, 0.0f));
                    }
                }
            } catch { }

            Vector3 roadPos;
            float roadHeading;
            if (!TryFindOpenRoadNode(spawnOrigin, isPursuit ? 10.0f : 40.0f, isPursuit ? 45.0f : 85.0f, true, out roadPos, out roadHeading)) {
                if (!TryFindOpenRoadNode(playerPos, 40.0f, 85.0f, true, out roadPos, out roadHeading)) return;
            }
            if (roadPos.DistanceTo(playerPos) < 28.0f) return;

            // Solo vehiculos de 4 puertas rapidos para que ningun ocupante quede fuera.
            string[] cars = new string[] { "PMP600", "SCHAFTER", "SULTAN", "CAVALCADE", "HUNTLEY", "ORACLE" };
            Vehicle car = null;
            try {
                Model cm = new Model(cars[rng.Next(cars.Length)]);
                if (!cm.isValid) cm = new Model("SULTAN");
                car = World.CreateVehicle(cm, new Vector3(roadPos.X, roadPos.Y, roadPos.Z + 0.3f));
                if (!Exists(car)) return;
                car.isRequiredForMission = true;
                car.EngineRunning = true;
                float dx = playerPos.X - roadPos.X;
                float dy = playerPos.Y - roadPos.Y;
                float toPlayerHeading = ComputeHeadingFromDelta(dx, dy);
                if (toPlayerHeading < 0.0f) toPlayerHeading += 360.0f;
                car.Heading = isPursuit ? toPlayerHeading : roadHeading;
                GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", car);
                if (isPursuit) {
                    try {
                        float startSpd = ClampFloat(Math.Max(playerSpeed, 14.0f), 14.0f, 22.0f);
                        GTA.Native.Function.Call("SET_CAR_FORWARD_SPEED", car, startSpd);
                    } catch { }
                    c.PursuitVehicles.Add(car);
                    c.PursuitStuckMs.Add(0.0);
                }
                c.PropVehicles.Add(car);

                int desiredCount = isPursuit ? ((c.ZoneId == "Algonquin" || c.ZoneId == "Alderney") ? 3 : 2) : 3;
                VehicleSeat[] allSeats = new VehicleSeat[] { VehicleSeat.Driver, VehicleSeat.RightFront, VehicleSeat.LeftRear, VehicleSeat.RightRear };
                int spawned = 0;
                for (int i = 0; i < allSeats.Length && spawned < desiredCount; i++) {
                    if (!car.isSeatFree(allSeats[i])) continue;
                    Ped p = World.CreatePed(PickContractEnemyModel(c.ZoneId), roadPos.Around(2.0f), RelationshipGroup.Criminal);
                    if (!Exists(p)) continue;
                    p.isRequiredForMission = true;
                    p.RelationshipGroup = RelationshipGroup.Criminal;
                    p.ChangeRelationship(RelationshipGroup.Player, Relationship.Hate);
                    p.WillDoDrivebys = true;
                    p.Accuracy = (c.ZoneId == "Alderney" || c.ZoneId == "Algonquin") ? 60 : 48;
                    if (c.ZoneId == "Alderney" || c.ZoneId == "Algonquin") p.Armor = 45;
                    Weapon ew = (isPursuit || i == 0) ? Weapon.SMG_Uzi : PickContractEnemyWeapon(c.ZoneId);
                    GiveWeaponWithAmmo(p, ew, true, 220);
                    p.WarpIntoVehicle(car, allSeats[i]);
                    try { GTA.Native.Function.Call("SET_CHAR_CANT_BE_DRAGGED_OUT", p, true); } catch { }
                    if (isPursuit) {
                        p.BlockPermanentEvents = true;
                        if (i == 0) {
                            IssuePursuitDriverTask(p, car, 26.5f);
                        } else {
                            IssuePursuitPassengerDriveBy(p);
                        }
                    } else {
                        if (i == 0) {
                            try { p.Task.DriveTo(car, targetArea, 24.0f, false); } catch { }
                        } else {
                            try { p.Task.FightAgainst(Player.Character); } catch { }
                        }
                    }
                    c.Enemies.Add(p);
                    c.EnemyWeapons.Add(ew);
                    c.EnemyAssignedVehicles.Add(car);
                    c.EnemyAssignedSeats.Add(allSeats[i]);
                    spawned++;
                    try {
                        Blip eb = p.AttachBlip();
                        if (eb != null) { eb.Color = BlipColor.Red; eb.Scale = 0.65f; SafeSetBlipName(eb, L("Refuerzo", "Backup")); c.EnemyBlips.Add(eb); }
                        else c.EnemyBlips.Add(null);
                    } catch { c.EnemyBlips.Add(null); }
                }

                if (isPursuit) {
                    ShowMessage(L("Vehiculo rival persiguiendote! Tus guardias pueden cubrirte desde el coche.", "Rival pursuit car incoming! Your crew can return drive-by fire."), 4000);
                } else {
                    ShowMessage(L("Llegan refuerzos rivales en coche! Preparate!", "Rival reinforcements arriving by car! Stay sharp!"), 4000);
                }
            } catch { }
        }

        private void IssuePursuitDriverTask(Ped drv, Vehicle car, float speed) {
            if (!Exists(drv) || !Exists(car)) return;
            try {
                car.EngineRunning = true;
                drv.BlockPermanentEvents = true;
                drv.WillDoDrivebys = true;
                drv.Task.DriveTo(car, Player.Character, speed, false, false);
                try { GTA.Native.Function.Call("SET_DRIVE_TASK_DRIVING_STYLE", drv, 2); } catch { }
                try { GTA.Native.Function.Call("SET_DRIVE_TASK_CRUISE_SPEED", drv, speed); } catch { }
            } catch { }
        }

        private void IssuePursuitPassengerDriveBy(Ped pass) {
            if (!Exists(pass) || pass.isDead) return;
            try {
                pass.BlockPermanentEvents = true;
                pass.WillDoDrivebys = true;
                pass.ChangeRelationship(RelationshipGroup.Player, Relationship.Hate);
                GTA.Native.Function.Call("TASK_DRIVE_BY", pass, Player.Character, 0, 0.0f, 0.0f, 0.0f, 70.0f, 85, true, 1);
            } catch { }
        }

        private void DismountPursuitVehicle(Vehicle car) {
            if (!Exists(car)) return;
            VehicleSeat[] seats = new VehicleSeat[] { VehicleSeat.Driver, VehicleSeat.RightFront, VehicleSeat.LeftRear, VehicleSeat.RightRear };
            for (int i = 0; i < seats.Length; i++) {
                try {
                    Ped occ = car.GetPedOnSeat(seats[i]);
                    if (!Exists(occ) || occ.isDead) continue;
                    occ.BlockPermanentEvents = false;
                    try { GTA.Native.Function.Call("SET_CHAR_CANT_BE_DRAGGED_OUT", occ, false); } catch { }
                    occ.ChangeRelationship(RelationshipGroup.Player, Relationship.Hate);
                    if (i == 0 && car.Speed < 12.0f) {
                        try { GTA.Native.Function.Call("SET_CAR_FORWARD_SPEED", car, 0.0f); } catch { }
                    }
                    occ.Task.LeaveVehicle();
                    GTA.Native.Function.Call("SET_CHAR_WILL_USE_COVER", occ, true);
                    occ.Task.FightAgainstHatedTargets(70.0f);
                } catch { }
            }
        }

        private void UpdateContractPursuitVehicles(ActiveContract c, Vector3 playerPos) {
            if (c == null || c.PursuitVehicles.Count == 0) return;

            bool playerInCar = false;
            Vehicle playerVeh = null;
            float playerSpeed = 0.0f;
            try {
                playerInCar = Player.Character.isInVehicle();
                if (playerInCar) {
                    playerVeh = Player.Character.CurrentVehicle;
                    if (Exists(playerVeh)) playerSpeed = playerVeh.Speed;
                }
            } catch { }

            while (c.PursuitStuckMs.Count < c.PursuitVehicles.Count) c.PursuitStuckMs.Add(0.0);

            for (int i = c.PursuitVehicles.Count - 1; i >= 0; i--) {
                Vehicle car = c.PursuitVehicles[i];
                if (!Exists(car) || !car.isAlive || car.isOnFire || !car.isDriveable) {
                    if (Exists(car)) DismountPursuitVehicle(car);
                    c.PursuitVehicles.RemoveAt(i);
                    c.PursuitStuckMs.RemoveAt(i);
                    continue;
                }

                Ped drv = null;
                try { drv = car.GetPedOnSeat(VehicleSeat.Driver); } catch { }
                if (!Exists(drv) || drv.isDead) {
                    DismountPursuitVehicle(car);
                    c.PursuitVehicles.RemoveAt(i);
                    c.PursuitStuckMs.RemoveAt(i);
                    continue;
                }

                float dist = 999f;
                float spd = 0.0f;
                try {
                    dist = car.Position.DistanceTo(playerPos);
                    spd = car.Speed;
                } catch { continue; }

                // Si Niko va a pie y el coche ya llego cerca (<= 20m), frenan y se bajan todos a disparar.
                if (!playerInCar && dist <= 20.0f) {
                    DismountPursuitVehicle(car);
                    c.PursuitVehicles.RemoveAt(i);
                    c.PursuitStuckMs.RemoveAt(i);
                    continue;
                }

                // Si Niko esta en coche y el perseguidor se atasco (>= 3.5s) o quedo lejos (> 145m), recolocarlo detras como en GTA IV base.
                if (spd < 1.8f && dist > 22.0f) c.PursuitStuckMs[i] += 500.0;
                else c.PursuitStuckMs[i] = 0.0;

                if ((dist > 145.0f || c.PursuitStuckMs[i] >= 3500.0) && playerInCar && Exists(playerVeh)) {
                    Vector3 behindProbe = playerVeh.GetOffsetPosition(new Vector3(0.0f, -55.0f, 0.0f));
                    Vector3 nodePos;
                    float nodeH;
                    bool found = TryFindOpenRoadNode(behindProbe, 4.0f, 38.0f, true, out nodePos, out nodeH);
                    if (!found) found = TryFindOpenRoadNode(playerPos, 38.0f, 75.0f, true, out nodePos, out nodeH);
                    if (found && nodePos.DistanceTo(playerPos) >= 32.0f) {
                        try {
                            float hToPlayer = ComputeHeadingFromDelta(playerPos.X - nodePos.X, playerPos.Y - nodePos.Y);
                            if (hToPlayer < 0.0f) hToPlayer += 360.0f;
                            car.Position = new Vector3(nodePos.X, nodePos.Y, nodePos.Z + 0.35f);
                            car.Heading = hToPlayer;
                            GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", car);
                            float matchSpd = ClampFloat(Math.Max(playerSpeed, 15.0f), 15.0f, 23.0f);
                            GTA.Native.Function.Call("SET_CAR_FORWARD_SPEED", car, matchSpd);
                            IssuePursuitDriverTask(drv, car, 27.5f);
                            c.PursuitStuckMs[i] = 0.0;
                            dist = car.Position.DistanceTo(playerPos);
                        } catch { }
                    }
                }

                // Rubber-banding realista (estilo GTA IV base) + drive-by activo para copiloto y traseros.
                float chaseSpeed = (dist > 55.0f) ? 28.5f : ClampFloat(playerSpeed + 6.5f, 18.0f, 26.5f);
                try {
                    GTA.Native.Function.Call("SET_DRIVE_TASK_CRUISE_SPEED", drv, chaseSpeed);
                    if (spd < 1.5f && dist > 16.0f) {
                        IssuePursuitDriverTask(drv, car, chaseSpeed);
                    }
                } catch { }

                if (dist <= 65.0f && (((int)(c.ElapsedMs / 500.0)) % 4 == 0)) {
                    VehicleSeat[] passSeats = new VehicleSeat[] { VehicleSeat.RightFront, VehicleSeat.LeftRear, VehicleSeat.RightRear };
                    for (int ps = 0; ps < passSeats.Length; ps++) {
                        try {
                            Ped pp = car.GetPedOnSeat(passSeats[ps]);
                            if (Exists(pp) && !pp.isDead) IssuePursuitPassengerDriveBy(pp);
                        } catch { }
                    }
                }
            }
        }

        private void SpawnContractLoot(ActiveContract c) {
            if (c == null || c.WaitingLootPickup) return;
            c.WaitingLootPickup = true;
            Vector3 lPos = c.TargetPos;
            try {
                float gz = World.GetGroundZ(lPos);
                if (gz > -50.0f) lPos.Z = gz + 0.1f;
            } catch { }
            try {
                Model boxM = new Model("cardboardbox");
                if (boxM.isValid) {
                    GTA.Object loot = World.CreateObject(boxM, lPos);
                    if (Exists(loot)) {
                        GTA.Native.Function.Call("PLACE_OBJECT_ON_GROUND_PROPERLY", loot);
                        c.LootObject = loot;
                        lPos = loot.Position;
                    }
                }
            } catch { }
            c.CachedLootPos = lPos;
            SafeDeleteBlip(c.ObjectiveBlip);
            c.ObjectiveBlip = null;
            try {
                Blip lb = Blip.AddBlip(lPos);
                if (lb != null) {
                    lb.Color = BlipColor.Green;
                    SafeSetBlipName(lb, L("Botin", "Loot"));
                    c.LootBlip = lb;
                }
            } catch { }
            ShowMessage(L("Zona despejada! Recoge el botin marcado en verde con [" + keyInteractFixer + "].", "Area clear! Pick up the green loot crate with [" + keyInteractFixer + "]."), 4500);
        }

        private void SpawnDefendWave(ActiveContract c) {
            if (c == null) return;
            c.DefendWavesSpawned++;
            int minPay, maxPay, waveCount;
            GetContractPayoutRange(c.ZoneId, ContractType.DefendCargo, out minPay, out maxPay, out waveCount);
            SpawnContractReinforcementCar(c, c.TargetPos, false);

            // Anadir 2 atacantes a pie entrando por el flanco del callejon.
            for (int i = 0; i < Math.Max(2, waveCount - 1); i++) {
                try {
                    double ang = (c.DefendWavesSpawned * 1.4) + (i * 0.9);
                    Vector3 sPos = new Vector3(
                        c.TargetPos.X + (float)(Math.Cos(ang) * 28.0),
                        c.TargetPos.Y + (float)(Math.Sin(ang) * 28.0),
                        c.TargetPos.Z);
                    Vector3 pav = World.GetNextPositionOnPavement(sPos);
                    if (pav != Vector3.Zero && pav.DistanceTo(c.TargetPos) <= 45.0f) sPos = pav;
                    Ped p = World.CreatePed(PickContractEnemyModel(c.ZoneId), sPos, RelationshipGroup.Criminal);
                    if (!Exists(p)) continue;
                    p.isRequiredForMission = true;
                    p.RelationshipGroup = RelationshipGroup.Criminal;
                    p.ChangeRelationship(RelationshipGroup.Player, Relationship.Hate);
                    p.Accuracy = 48;
                    Weapon ew = PickContractEnemyWeapon(c.ZoneId);
                    GiveWeaponWithAmmo(p, ew, true, 160);
                    p.Task.FightAgainstHatedTargets(60.0f);
                    c.Enemies.Add(p);
                    c.EnemyWeapons.Add(ew);
                    Blip eb = p.AttachBlip();
                    if (eb != null) { eb.Color = BlipColor.Red; eb.Scale = 0.65f; c.EnemyBlips.Add(eb); }
                    else c.EnemyBlips.Add(null);
                } catch { }
            }
            ShowMessage(L("Oleada " + c.DefendWavesSpawned + "/3 en camino! Defiende el cargamento!", "Wave " + c.DefendWavesSpawned + "/3 incoming! Hold the cargo!"), 3800);
        }

        private int CountAliveContractEnemies(ActiveContract c) {
            if (c == null) return 0;
            int alive = 0;
            for (int i = c.Enemies.Count - 1; i >= 0; i--) {
                Ped e = c.Enemies[i];
                bool dead = (!Exists(e) || e.isDead);
                if (dead) {
                    if (i < c.EnemyBlips.Count && c.EnemyBlips[i] != null) {
                        SafeDeleteBlip(c.EnemyBlips[i]);
                        c.EnemyBlips[i] = null;
                    }
                } else {
                    alive++;
                }
            }
            return alive;
        }

        private bool SpawnConvoyEncounter(ActiveContract c, Vector3 playerPos) {
            if (c == null) return false;
            Vector3 roadPos;
            float roadHeading;
            if (!TryFindOpenRoadNode(playerPos, 130.0f, 235.0f, true, out roadPos, out roadHeading)) {
                if (!TryFindOpenRoadNode(playerPos, 75.0f, 180.0f, true, out roadPos, out roadHeading)) {
                    return false;
                }
            }

            string mainModelName, mainLabel, escortModelName;
            PickConvoyModels(c.ZoneId, out mainModelName, out mainLabel, out escortModelName);
            c.TargetVehicleLabel = mainLabel;

            try {
                Model mainM = new Model(mainModelName);
                if (!mainM.isValid) mainM = new Model("BURRITO");
                Model escM = new Model(escortModelName);
                if (!escM.isValid) escM = new Model("SULTAN");

                Vehicle mainCar = World.CreateVehicle(mainM, new Vector3(roadPos.X, roadPos.Y, roadPos.Z + 0.3f));
                if (!Exists(mainCar)) return false;
                mainCar.isRequiredForMission = true;
                mainCar.EngineRunning = true;
                mainCar.Heading = roadHeading;
                mainCar.DoorLock = DoorLock.None;
                mainCar.CanBeDamaged = false; // Protegido de choques de trafico NPC hasta que Niko se acerque (<= 55m)
                GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", mainCar);
                c.TargetVehicle = mainCar;
                c.TargetPos = mainCar.Position;
                c.CachedVehicleHealthPct = 100;

                // Coche escolta ~11m detras del vehiculo principal
                Vector3 escortPos = mainCar.GetOffsetPosition(new Vector3(0.0f, -11.5f, 0.2f));
                try {
                    Vector3 est = World.GetNextPositionOnStreet(escortPos);
                    if (est != Vector3.Zero && est.DistanceTo(escortPos) < 12.0f) escortPos = est;
                } catch { }
                Vehicle escCar = World.CreateVehicle(escM, new Vector3(escortPos.X, escortPos.Y, escortPos.Z + 0.3f));
                if (Exists(escCar)) {
                    escCar.isRequiredForMission = true;
                    escCar.EngineRunning = true;
                    escCar.Heading = roadHeading;
                    escCar.CanBeDamaged = false;
                    GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", escCar);
                    c.EscortVehicle = escCar;
                }

                // Ocupantes del vehiculo principal: conductor + copiloto armado (blindados contra bajarse lejos de Niko)
                VehicleSeat[] mainSeats = new VehicleSeat[] { VehicleSeat.Driver, VehicleSeat.RightFront };
                for (int i = 0; i < mainSeats.Length; i++) {
                    if (!mainCar.isSeatFree(mainSeats[i])) continue;
                    Ped p = World.CreatePed(PickContractEnemyModel(c.ZoneId), roadPos.Around(2.0f), RelationshipGroup.Criminal);
                    if (!Exists(p)) continue;
                    p.isRequiredForMission = true;
                    p.BlockPermanentEvents = true;
                    p.RelationshipGroup = RelationshipGroup.Criminal;
                    p.ChangeRelationship(RelationshipGroup.Player, Relationship.Neutral);
                    p.WillDoDrivebys = true;
                    p.Accuracy = (c.ZoneId == "Alderney" || c.ZoneId == "Algonquin") ? 60 : 46;
                    if (c.ZoneId == "Alderney" || c.ZoneId == "Algonquin") p.Armor = 55;
                    Weapon ew = (i == 0) ? Weapon.SMG_Uzi : PickContractEnemyWeapon(c.ZoneId);
                    GiveWeaponWithAmmo(p, ew, true, 200);
                    p.WarpIntoVehicle(mainCar, mainSeats[i]);
                    try { GTA.Native.Function.Call("SET_CHAR_CANT_BE_DRAGGED_OUT", p, true); } catch { }
                    if (i == 0) {
                        try { p.Task.CruiseWithVehicle(mainCar, 11.5f, true); } catch { }
                    }
                    c.Enemies.Add(p);
                    c.EnemyWeapons.Add(ew);
                    c.EnemyAssignedVehicles.Add(mainCar);
                    c.EnemyAssignedSeats.Add(mainSeats[i]);
                    try {
                        Blip eb = p.AttachBlip();
                        if (eb != null) { eb.Color = BlipColor.Red; eb.Scale = 0.65f; SafeSetBlipName(eb, L("Objetivo", "Target")); c.EnemyBlips.Add(eb); }
                        else c.EnemyBlips.Add(null);
                    } catch { c.EnemyBlips.Add(null); }
                }

                // Ocupantes del coche escolta (4 puertas): conductor + 2 o 3 tiradores segun la isla
                if (Exists(escCar)) {
                    bool heavyCrew = (c.ZoneId == "Bohan" || c.ZoneId == "Algonquin" || c.ZoneId == "Alderney");
                    VehicleSeat[] escSeats = (escCar.PassengerSeats >= 3)
                        ? (heavyCrew
                            ? new VehicleSeat[] { VehicleSeat.Driver, VehicleSeat.RightFront, VehicleSeat.LeftRear, VehicleSeat.RightRear }
                            : new VehicleSeat[] { VehicleSeat.Driver, VehicleSeat.RightFront, VehicleSeat.LeftRear })
                        : new VehicleSeat[] { VehicleSeat.Driver, VehicleSeat.RightFront };
                    for (int i = 0; i < escSeats.Length; i++) {
                        if (!escCar.isSeatFree(escSeats[i])) continue;
                        Ped p = World.CreatePed(PickContractEnemyModel(c.ZoneId), escortPos.Around(2.0f), RelationshipGroup.Criminal);
                        if (!Exists(p)) continue;
                        p.isRequiredForMission = true;
                        p.BlockPermanentEvents = true;
                        p.RelationshipGroup = RelationshipGroup.Criminal;
                        p.ChangeRelationship(RelationshipGroup.Player, Relationship.Neutral);
                        p.WillDoDrivebys = true;
                        p.Accuracy = (c.ZoneId == "Alderney" || c.ZoneId == "Algonquin") ? 65 : 52;
                        if (c.ZoneId == "Alderney" || c.ZoneId == "Algonquin") p.Armor = 65;
                        else if (c.ZoneId == "Bohan") p.Armor = 30;
                        Weapon ew = Weapon.SMG_Uzi;
                        GiveWeaponWithAmmo(p, ew, true, 240);
                        p.WarpIntoVehicle(escCar, escSeats[i]);
                        try { GTA.Native.Function.Call("SET_CHAR_CANT_BE_DRAGGED_OUT", p, true); } catch { }
                        if (i == 0) {
                            try {
                                Vector3 followPt = mainCar.GetOffsetPosition(new Vector3(0.0f, -6.0f, 0.0f));
                                GTA.Native.Function.Call(
                                    "TASK_CAR_MISSION_COORS_TARGET_NOT_AGAINST_TRAFFIC",
                                    p, escCar, followPt.X, followPt.Y, followPt.Z,
                                    4, 15.0f, 2, 5, 10);
                            } catch {
                                try { p.Task.CruiseWithVehicle(escCar, 12.0f, true); } catch { }
                            }
                        }
                        c.Enemies.Add(p);
                        c.EnemyWeapons.Add(ew);
                        c.EnemyAssignedVehicles.Add(escCar);
                        c.EnemyAssignedSeats.Add(escSeats[i]);
                        try {
                            Blip eb = p.AttachBlip();
                            if (eb != null) { eb.Color = BlipColor.Red; eb.Scale = 0.65f; SafeSetBlipName(eb, L("Escolta", "Escort")); c.EnemyBlips.Add(eb); }
                            else c.EnemyBlips.Add(null);
                        } catch { c.EnemyBlips.Add(null); }
                    }
                }

                try {
                    Blip mb = mainCar.AttachBlip();
                    if (mb != null) {
                        mb.Color = BlipColor.Orange;
                        mb.RouteActive = true;
                        SafeSetBlipName(mb, L("Convoy", "Convoy"));
                        c.TargetVehicleBlip = mb;
                    }
                } catch { }

                c.InitialEnemyCount = c.Enemies.Count;
                c.EncounterSpawned = true;
                c.HudGraceMs = 500.0;
                return true;
            } catch {
                return false;
            }
        }

        private void UpdateActiveContract(double deltaMs) {
            if (activeContract == null) return;
            ActiveContract c = activeContract;
            c.ElapsedMs += deltaMs;

            if (c.HudGraceMs > 0.0) c.HudGraceMs = Math.Max(0.0, c.HudGraceMs - deltaMs);

            if (c.HasTimer) {
                c.RemainingMs -= deltaMs;
                if (c.RemainingMs <= 0.0) {
                    CancelActiveContract(L("Tiempo agotado! Fallaste la entrega en " + c.LocationLabel + ".", "Time's up! Delivery failed at " + c.LocationLabel + "."));
                    return;
                }
            }

            if (c.Type == ContractType.DefendCargo && c.DefendStarted && c.DefendRemainingMs > 0.0) {
                c.DefendRemainingMs = Math.Max(0.0, c.DefendRemainingMs - deltaMs);
            }
            if (c.PursuitCooldownMs > 0.0) c.PursuitCooldownMs = Math.Max(0.0, c.PursuitCooldownMs - deltaMs);
            if (c.TheftEventTimerMs > 0.0) c.TheftEventTimerMs = Math.Max(0.0, c.TheftEventTimerMs - deltaMs);
            if (c.ConvoyReinforceTimerMs > 0.0) c.ConvoyReinforceTimerMs = Math.Max(0.0, c.ConvoyReinforceTimerMs - deltaMs);

            contractScanMs += deltaMs;
            if (contractScanMs < 500.0) return;
            contractScanMs = 0.0;

            Vector3 playerPos;
            try { playerPos = Player.Character.Position; } catch { return; }
            float dist = playerPos.DistanceTo(c.TargetPos);
            c.CachedDistMeters = (int)Math.Max(0.0f, dist);

            // Actualizar coches perseguidores enemigos (estilo GTA IV base: rubber-band + drive-by + anti-atasco).
            UpdateContractPursuitVehicles(c, playerPos);

            if (Exists(c.BuyerPed) && !c.BuyerPed.isDead) {
                try {
                    Vector3 bp = c.BuyerPed.Position;
                    bp.Z += 1.05f;
                    c.CachedBuyerPos = bp;
                    c.CachedBuyerValid = true;
                } catch { c.CachedBuyerValid = false; }
            } else {
                c.CachedBuyerValid = false;
            }

            if (c.Type == ContractType.ConvoyIntercept) {
                UpdateConvoyContract(c, playerPos);
                return;
            }
            if (c.Type == ContractType.VipEscort) {
                UpdateVipEscortContract(c, playerPos, dist);
                return;
            }

            if (!c.EncounterSpawned && dist <= 70.0f) {
                SpawnContractEncounter(c);
            }
            if (!c.EncounterSpawned) return;

            UpdateContractCampPatrol(c);

            if (c.Type == ContractType.DefendCargo) {
                UpdateDefendCargoContract(c, dist);
            } else if (c.Type == ContractType.VehicleTheft) {
                UpdateVehicleTheftContract(c, playerPos, dist);
            } else if (c.Type == ContractType.Delivery && c.Twist != DeliveryTwist.Ambush && !c.DealBlown) {
                UpdateDeliveryContract(c, dist);
            } else {
                UpdateAssaultContract(c, playerPos, dist);
            }
        }

        private void KeepConvoyEscortInFormation(ActiveContract c, Vector3 cvPos, float cvSpeed, float dConvoy, bool mainAlive, Ped mainDrv) {
            if (c.EnemiesAlerted || !Exists(c.EscortVehicle) || !c.EscortVehicle.isAlive || !mainAlive || !Exists(mainDrv) || mainDrv.isDead) return;
            try {
                c.EscortVehicle.EngineRunning = true;
                Ped escDrv = c.EscortVehicle.GetPedOnSeat(VehicleSeat.Driver);
                if (!Exists(escDrv) || escDrv.isDead) return;

                float gap = c.EscortVehicle.Position.DistanceTo(cvPos);
                if (gap > 65.0f && dConvoy > 60.0f) {
                    Vector3 rePos = c.TargetVehicle.GetOffsetPosition(new Vector3(0.0f, -13.0f, 0.3f));
                    Vector3 st = World.GetNextPositionOnStreet(rePos);
                    if (st != Vector3.Zero && st.DistanceTo(rePos) < 12.0f) rePos = st;
                    c.EscortVehicle.Position = new Vector3(rePos.X, rePos.Y, rePos.Z + 0.3f);
                    c.EscortVehicle.Heading = c.TargetVehicle.Heading;
                    GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", c.EscortVehicle);
                    gap = c.EscortVehicle.Position.DistanceTo(cvPos);
                }

                float escSpeed = (gap > 28.0f) ? 21.0f : ((gap > 15.0f) ? 16.5f : Math.Max(9.0f, cvSpeed + 1.5f));
                Vector3 followPt = c.TargetVehicle.GetOffsetPosition(new Vector3(0.0f, -6.5f, 0.0f));
                bool refreshTick = (((int)(c.ElapsedMs / 500.0)) % 3 == 0);
                if (refreshTick || c.EscortVehicle.Speed < 2.0f) {
                    GTA.Native.Function.Call(
                        "TASK_CAR_MISSION_COORS_TARGET_NOT_AGAINST_TRAFFIC",
                        escDrv, c.EscortVehicle, followPt.X, followPt.Y, followPt.Z,
                        4, escSpeed, 2, 4, 10);
                } else {
                    GTA.Native.Function.Call("SET_DRIVE_TASK_CRUISE_SPEED", escDrv, escSpeed);
                }
            } catch { }
        }

        private void KeepConvoyOccupantsSeatedWhileFar(ActiveContract c, bool mainAlive) {
            for (int ei = 0; ei < c.Enemies.Count; ei++) {
                Ped ep = c.Enemies[ei];
                if (!Exists(ep) || ep.isDead) continue;
                Vehicle av = (ei < c.EnemyAssignedVehicles.Count) ? c.EnemyAssignedVehicles[ei] : null;
                VehicleSeat aSeat = (ei < c.EnemyAssignedSeats.Count) ? c.EnemyAssignedSeats[ei] : VehicleSeat.AnyPassengerSeat;
                if (Exists(av) && av.isAlive) {
                    try {
                        ep.BlockPermanentEvents = true;
                        if (!ep.isInVehicle(av)) {
                            ep.WarpIntoVehicle(av, aSeat);
                            if (aSeat == VehicleSeat.Driver) {
                                if (av == c.TargetVehicle) ep.Task.CruiseWithVehicle(av, 11.5f, true);
                                else if (mainAlive) {
                                    Vector3 fp = c.TargetVehicle.GetOffsetPosition(new Vector3(0.0f, -6.5f, 0.0f));
                                    GTA.Native.Function.Call("TASK_CAR_MISSION_COORS_TARGET_NOT_AGAINST_TRAFFIC", ep, av, fp.X, fp.Y, fp.Z, 4, 16.0f, 2, 4, 10);
                                }
                            }
                        }
                    } catch { }
                }
            }
            c.ConvoyStuckMs = 0.0;
        }

        private bool ShouldTriggerConvoyAlert(ActiveContract c, float dConvoy, int cvHp) {
            if (dConvoy <= 36.0f || cvHp < 950) return true;
            try { if (Player.Character.isShooting) return true; } catch { }
            for (int ei = 0; ei < c.Enemies.Count; ei++) {
                Ped ep = c.Enemies[ei];
                if (!Exists(ep)) continue;
                try {
                    if (ep.isDead || GTA.Native.Function.Call<bool>("HAS_CHAR_BEEN_DAMAGED_BY_CHAR", ep, Player.Character, false)) {
                        return true;
                    }
                } catch { }
            }
            return false;
        }

        private void TriggerConvoyAlertAndFlee(ActiveContract c, bool mainAlive, Ped mainDrv) {
            c.EnemiesAlerted = true;
            c.ConvoyTruckFleeing = true;
            c.ConvoyReinforceTimerMs = 9500.0;

            try { if (Exists(c.TargetVehicle)) c.TargetVehicle.CanBeDamaged = true; } catch { }
            try { if (Exists(c.EscortVehicle)) c.EscortVehicle.CanBeDamaged = true; } catch { }

            // 1) El camion/furgoneta principal acelera para HUIR y su copiloto dispara drive-by.
            if (mainAlive && Exists(mainDrv) && !mainDrv.isDead) {
                try {
                    mainDrv.BlockPermanentEvents = true;
                    mainDrv.ChangeRelationship(RelationshipGroup.Player, Relationship.Hate);
                    mainDrv.Task.CruiseWithVehicle(c.TargetVehicle, 24.0f, false);
                    try { GTA.Native.Function.Call("SET_DRIVE_TASK_DRIVING_STYLE", mainDrv, 2); } catch { }
                    try { GTA.Native.Function.Call("SET_DRIVE_TASK_CRUISE_SPEED", mainDrv, 24.0f); } catch { }
                } catch { }
                try {
                    Ped mainPass = c.TargetVehicle.GetPedOnSeat(VehicleSeat.RightFront);
                    if (Exists(mainPass) && !mainPass.isDead) {
                        IssuePursuitPassengerDriveBy(mainPass);
                    }
                } catch { }
            }

            // 2) El coche escolta rompe formacion y pasa a PERSEGUIR Y ATACAR a Niko!
            if (Exists(c.EscortVehicle) && c.EscortVehicle.isAlive) {
                try {
                    Ped escDrv = c.EscortVehicle.GetPedOnSeat(VehicleSeat.Driver);
                    if (Exists(escDrv) && !escDrv.isDead) {
                        IssuePursuitDriverTask(escDrv, c.EscortVehicle, 26.5f);
                    }
                    VehicleSeat[] ps = new VehicleSeat[] { VehicleSeat.RightFront, VehicleSeat.LeftRear, VehicleSeat.RightRear };
                    for (int k = 0; k < ps.Length; k++) {
                        Ped pp = c.EscortVehicle.GetPedOnSeat(ps[k]);
                        if (Exists(pp) && !pp.isDead) IssuePursuitPassengerDriveBy(pp);
                    }
                    if (!c.PursuitVehicles.Contains(c.EscortVehicle)) {
                        c.PursuitVehicles.Add(c.EscortVehicle);
                        c.PursuitStuckMs.Add(0.0);
                    }
                } catch { }
            }

            ShowMessage(L("Emboscada descubierta! El " + c.TargetVehicleLabel + " HUYE mientras la escolta te ataca!", "Ambush blown! The " + c.TargetVehicleLabel + " is FLEEING while escorts attack you!"), 4400);
            if (activeGuards.Count > 0 && IsGuardAvailable(activeGuards[0])) {
                GuardBanter(activeGuards[0], PickBanter(BanterCombatLines), "GENERIC_INSULT");
            }
        }

        private void UpdateConvoyFleeingAndReinforcements(ActiveContract c, Vector3 playerPos, float dConvoy, float cvSpeed, int cvHp, int aliveCv, bool mainAlive, Ped mainDrv) {
            int maxWaves = (c.ZoneId == "Algonquin" || c.ZoneId == "Alderney") ? 2 : 1;
            if (c.PursuitWavesSpawned < maxWaves && c.ConvoyReinforceTimerMs <= 0.0) {
                c.PursuitWavesSpawned++;
                c.ConvoyReinforceTimerMs = 20000.0;
                SpawnContractReinforcementCar(c, playerPos, true);
            }

            // Mantener al camion huyendo activamente y al copiloto disparando si Niko esta cerca
            if (mainAlive && Exists(mainDrv) && !mainDrv.isDead) {
                try {
                    float fleeSpd = (dConvoy < 45.0f) ? 25.0f : 19.5f;
                    GTA.Native.Function.Call("SET_DRIVE_TASK_CRUISE_SPEED", mainDrv, fleeSpd);
                    if (cvSpeed < 2.0f && dConvoy > 25.0f) {
                        mainDrv.Task.CruiseWithVehicle(c.TargetVehicle, fleeSpd, false);
                    }
                    if (dConvoy <= 55.0f && (((int)(c.ElapsedMs / 500.0)) % 4 == 0)) {
                        Ped mp = c.TargetVehicle.GetPedOnSeat(VehicleSeat.RightFront);
                        if (Exists(mp) && !mp.isDead) IssuePursuitPassengerDriveBy(mp);
                    }
                } catch { }
            }

            bool mainDriverMissing = !mainAlive || !Exists(mainDrv) || mainDrv.isDead;
            if (dConvoy <= 35.0f && cvSpeed < 2.0f) c.ConvoyStuckMs += 500.0;
            else c.ConvoyStuckMs = 0.0;

            // Si el camion fue bloqueado, quedo muy danado o mataste al conductor, bajan sus ocupantes a pelear.
            if (mainDriverMissing || cvHp < 520 || c.ConvoyStuckMs >= 2500.0) {
                c.ConvoyStopped = true;
                c.ConvoyTruckFleeing = false;
                SafeDeleteBlip(c.TargetVehicleBlip);
                c.TargetVehicleBlip = null;
                if (Exists(c.TargetVehicle)) DismountPursuitVehicle(c.TargetVehicle);
                ShowMessage(L("El " + c.TargetVehicleLabel + " se detuvo! Acaba con todos los rivales (" + aliveCv + ").", "The " + c.TargetVehicleLabel + " is stopped! Eliminate all remaining hostiles (" + aliveCv + ")."), 4000);
            }
        }

        private void UpdateConvoyContract(ActiveContract c, Vector3 playerPos) {
            int aliveCv = CountAliveContractEnemies(c);
            c.CachedAliveEnemies = aliveCv;

            // Objetivo principal: con eliminar a todos los ocupantes del convoy se completa el contrato inmediatamente.
            if (aliveCv == 0 && c.Enemies.Count > 0) {
                if ((c.ZoneId == "Algonquin" || c.ZoneId == "Alderney") && !c.ConvoyPoliceAlerted) {
                    c.ConvoyPoliceAlerted = true;
                    try { if (Player.WantedLevel < 2) Player.WantedLevel = 2; } catch { }
                }
                CompleteActiveContract();
                return;
            }

            Vector3 cvPos = c.TargetPos;
            float cvSpeed = 0.0f;
            int cvHp = 1000;
            bool mainAlive = false;
            if (Exists(c.TargetVehicle)) {
                try {
                    cvPos = c.TargetVehicle.Position;
                    cvSpeed = c.TargetVehicle.Speed;
                    cvHp = c.TargetVehicle.Health;
                    mainAlive = c.TargetVehicle.isAlive && cvHp > 0;
                    c.TargetPos = cvPos;
                } catch { }
            } else {
                for (int i = 0; i < c.Enemies.Count; i++) {
                    if (Exists(c.Enemies[i]) && !c.Enemies[i].isDead) {
                        try { cvPos = c.Enemies[i].Position; c.TargetPos = cvPos; } catch { }
                        break;
                    }
                }
            }
            c.CachedVehicleHealthPct = ClampInt(cvHp / 10, 0, 100);
            float dConvoy = playerPos.DistanceTo(cvPos);
            c.CachedDistMeters = (int)Math.Max(0.0f, dConvoy);

            // Activar dano en los coches solo cuando Niko este cerca (<= 55m) para evitar que choques de trafico los rompan lejos.
            bool enableDmg = (dConvoy <= 55.0f) || c.ConvoyStopped;
            try { if (Exists(c.TargetVehicle)) c.TargetVehicle.CanBeDamaged = enableDmg; } catch { }
            try { if (Exists(c.EscortVehicle)) c.EscortVehicle.CanBeDamaged = enableDmg; } catch { }

            if (!c.ConvoyStopped) {
                Ped mainDrv = null;
                if (mainAlive) {
                    try { mainDrv = c.TargetVehicle.GetPedOnSeat(VehicleSeat.Driver); } catch { }
                }

                KeepConvoyEscortInFormation(c, cvPos, cvSpeed, dConvoy, mainAlive, mainDrv);

                if (!c.EnemiesAlerted && dConvoy > 48.0f) {
                    KeepConvoyOccupantsSeatedWhileFar(c, mainAlive);
                    return;
                }

                if (!c.EnemiesAlerted && ShouldTriggerConvoyAlert(c, dConvoy, cvHp)) {
                    TriggerConvoyAlertAndFlee(c, mainAlive, mainDrv);
                }

                if (c.EnemiesAlerted) {
                    UpdateConvoyFleeingAndReinforcements(c, playerPos, dConvoy, cvSpeed, cvHp, aliveCv, mainAlive, mainDrv);
                }
            } else if (Exists(c.TargetVehicle)) {
                VehicleSeat[] ms = new VehicleSeat[] { VehicleSeat.Driver, VehicleSeat.RightFront };
                for (int k = 0; k < ms.Length; k++) {
                    try {
                        Ped mp = c.TargetVehicle.GetPedOnSeat(ms[k]);
                        if (Exists(mp) && !mp.isDead) {
                            mp.BlockPermanentEvents = false;
                            mp.Task.LeaveVehicle();
                            mp.Task.FightAgainstHatedTargets(70.0f);
                        }
                    } catch { }
                }
            }
        }

        private void UpdateVipEscortContract(ActiveContract c, Vector3 playerPos, float dist) {
            if (!Exists(c.VipPed) || c.VipPed.isDead) {
                CancelActiveContract(L("El VIP ha muerto! Escolta fallida.", "The VIP died! Escort failed."));
                return;
            }
            bool playerInCar = false;
            Vehicle pVeh = null;
            try {
                playerInCar = Player.Character.isInVehicle();
                if (playerInCar) pVeh = Player.Character.CurrentVehicle;
            } catch { }

            bool vipInPlayerCar = false;
            try { vipInPlayerCar = playerInCar && pVeh != null && c.VipPed.isInVehicle(pVeh); } catch { }

            if (!c.VipBoarded) {
                if (vipInPlayerCar) {
                    c.VipBoarded = true;
                    try {
                        Blip b = Blip.AddBlip(c.TargetPos);
                        if (b != null) {
                            b.Color = BlipColor.Yellow;
                            SafeSetBlipName(b, L("Destino VIP", "VIP Drop-off"));
                            b.RouteActive = true;
                            c.ObjectiveBlip = b;
                        }
                    } catch { }
                    c.PursuitCooldownMs = 6000.0;
                    ShowMessage(L("VIP a bordo! Llevalo a " + c.LocationLabel + "!", "VIP on board! Drive to " + c.LocationLabel + "!"), 3800);
                } else if (playerInCar && pVeh != null && c.VipPed.Position.DistanceTo(playerPos) <= 22.0f) {
                    try {
                        int maxPass = GetMaxPassengerSeats(pVeh);
                        for (int s = 0; s < maxPass; s++) {
                            Ped occ = pVeh.GetPedOnSeat((VehicleSeat)s);
                            if (occ == null || !Exists(occ)) { c.VipPed.Task.EnterVehicle(pVeh, (VehicleSeat)s); break; }
                        }
                    } catch { }
                } else if (!playerInCar && c.VipPed.Position.DistanceTo(playerPos) > 5.0f) {
                    try { c.VipPed.Task.RunTo(playerPos, true); } catch { }
                }
                return;
            }

            if (c.PursuitWavesSpawned < 2 && c.PursuitCooldownMs <= 0.0 && dist > 80.0f) {
                c.PursuitWavesSpawned++;
                c.PursuitCooldownMs = 22000.0;
                SpawnContractReinforcementCar(c, playerPos, true);
            }

            CountAliveContractEnemies(c);
            float dxVip = playerPos.X - c.TargetPos.X;
            float dyVip = playerPos.Y - c.TargetPos.Y;
            float flatDistVip = (float)Math.Sqrt(dxVip * dxVip + dyVip * dyVip);
            if ((dist <= 18.0f || (flatDistVip <= 16.0f && Math.Abs(playerPos.Z - c.TargetPos.Z) <= 6.5f))
                && c.VipPed.Position.DistanceTo(c.TargetPos) <= 24.0f) {
                try {
                    if (c.VipPed.isInVehicle()) c.VipPed.Task.LeaveVehicle();
                    c.VipPed.SayAmbientSpeech("GENERIC_THANKS");
                } catch { }
                CompleteActiveContract();
            }
        }

        private void UpdateDefendCargoContract(ActiveContract c, float dist) {
            if (!c.DefendStarted) {
                if (dist <= 14.0f) {
                    c.DefendStarted = true;
                    c.DefendRemainingMs = 90000.0;
                    c.DefendNextWaveMs = 2000.0;
                    ShowMessage(L("Defensa iniciada! Protege el cargamento 90s (coloca a tu equipo en Defender).", "Defense started! Hold the cargo for 90s (put your squad in Hold mode)."), 4200);
                }
                return;
            }

            if (dist > 65.0f) {
                CancelActiveContract(L("Abandonaste el cargamento! Encargo fallido.", "You abandoned the cargo! Job failed."));
                return;
            }

            if (c.DefendWavesSpawned < 3 && c.DefendRemainingMs > 0.0) {
                c.DefendNextWaveMs -= 500.0;
                if (c.DefendNextWaveMs <= 0.0) {
                    SpawnDefendWave(c);
                    c.DefendNextWaveMs = 30000.0;
                }
            }

            int aliveDef = CountAliveContractEnemies(c);
            c.CachedAliveEnemies = aliveDef;
            if (c.DefendRemainingMs <= 0.0 && aliveDef == 0) {
                CompleteActiveContract();
            }
        }

        private void UpdateVehicleTheftContract(ActiveContract c, Vector3 playerPos, float dist) {
            if (!Exists(c.TargetVehicle) || !c.TargetVehicle.isAlive || !c.TargetVehicle.isDriveable || c.TargetVehicle.Health <= 0) {
                CancelActiveContract(L("El " + c.TargetVehicleLabel + " fue destruido! Encargo fallido.", "The " + c.TargetVehicleLabel + " was destroyed! Job failed."));
                return;
            }

            int vHp = 1000;
            Vector3 vPos = c.TargetPos;
            float vSpeed = 0.0f;
            bool playerInTarget = false;
            try {
                vHp = c.TargetVehicle.Health;
                vPos = c.TargetVehicle.Position;
                vSpeed = c.TargetVehicle.Speed;
                playerInTarget = Player.Character.isInVehicle(c.TargetVehicle);
            } catch { }
            c.CachedVehicleHealthPct = ClampInt(vHp / 10, 0, 100);
            c.CachedAliveEnemies = CountAliveContractEnemies(c);

            if (!c.EnemiesAlerted && c.Enemies.Count > 0) {
                bool triggerAlert = playerInTarget || (dist <= 22.0f) || (dist <= 55.0f && Player.Character.isShooting);
                if (!triggerAlert) {
                    for (int ei = 0; ei < c.Enemies.Count; ei++) {
                        Ped ep = c.Enemies[ei];
                        if (!Exists(ep) || ep.isDead) { triggerAlert = true; break; }
                        try { if (ep.isInjured || ep.Health < 195) { triggerAlert = true; break; } } catch { }
                    }
                }
                if (triggerAlert) AlertContractEnemies(c);
            }

            if (!c.VehicleStolen) {
                c.CachedDistMeters = (int)Math.Max(0.0f, playerPos.DistanceTo(vPos));
                if (playerInTarget) {
                    c.VehicleStolen = true;
                    if (!c.EnemiesAlerted) AlertContractEnemies(c);
                    try {
                        Blip db = Blip.AddBlip(c.DropoffPos);
                        if (db != null) {
                            db.Color = BlipColor.Yellow;
                            db.RouteActive = true;
                            SafeSetBlipName(db, L("Entrega coche", "Car drop-off"));
                            c.DropoffBlip = db;
                        }
                    } catch { }

                    if (rng.Next(100) < 35) {
                        c.TheftEventTriggered = true;
                        try {
                            int stars = (c.ZoneId == "Algonquin" || c.ZoneId == "Alderney") ? 2 : 1;
                            if (Player.WantedLevel < stars) Player.WantedLevel = stars;
                        } catch { }
                        ShowMessage(L("Salto la alarma del " + c.TargetVehicleLabel + "! Llevalo al punto amarillo cerca del Reclutador!", "Alarm triggered on the " + c.TargetVehicleLabel + "! Deliver it to the yellow drop-off!"), 4500);
                    } else {
                        c.TheftEventTimerMs = 5000.0;
                        ShowMessage(L("Tienes el " + c.TargetVehicleLabel + "! Llevalo sano al punto amarillo cerca del Reclutador.", "You got the " + c.TargetVehicleLabel + "! Bring it clean to the yellow drop-off."), 4500);
                    }
                }
                return;
            }

            float dDrop = vPos.DistanceTo(c.DropoffPos);
            c.CachedDistMeters = (int)Math.Max(0.0f, dDrop);
            if (dDrop <= 65.0f && !Exists(c.BuyerPed)) {
                SpawnTheftDropoffReceiver(c);
            }
            if (!c.TheftEventTriggered && c.TheftEventTimerMs <= 0.0 && dDrop > 90.0f) {
                c.TheftEventTriggered = true;
                SpawnContractReinforcementCar(c, playerPos, true);
            }
            if (dDrop <= 12.0f && vSpeed < 2.5f && !playerInTarget) {
                CompleteActiveContract();
            }
        }

        private void UpdateDeliveryContract(ActiveContract c, float dist) {
            if (c.Twist == DeliveryTwist.PoliceRaid && !c.TwistTriggered && dist <= 32.0f) {
                c.TwistTriggered = true;
                try {
                    int stars = (c.ZoneId == "Algonquin" || c.ZoneId == "Alderney") ? 3 : 2;
                    if (Player.WantedLevel < stars) Player.WantedLevel = stars;
                } catch { }
                ShowMessage(L("Redada policial! Entrega el paquete rapido con [" + keyInteractFixer + "] y escapa!", "Police sting! Hand over the package fast with [" + keyInteractFixer + "] and escape!"), 4500);
                if (activeGuards.Count > 0) GuardBanter(activeGuards[0], PickBanter(BanterCombatLines), "GENERIC_CURSE");
            }

            bool playerAggro = false;
            try {
                if (dist <= 30.0f && Player.Character.isShooting) playerAggro = true;
                else if (dist <= 9.0f && !Player.Character.isInVehicle() && IsFirearmType(Player.Character.Weapons.CurrentType)) {
                    int playerId = GTA.Native.Function.Call<int>("GET_PLAYER_ID");
                    if (Exists(c.BuyerPed) && (GTA.Native.Function.Call<bool>("IS_PLAYER_FREE_AIMING_AT_CHAR", playerId, c.BuyerPed) || GTA.Native.Function.Call<bool>("IS_PLAYER_TARGETTING_CHAR", playerId, c.BuyerPed))) {
                        playerAggro = true;
                    }
                }
            } catch { }
            if (playerAggro) BlowDeliveryDeal(c);
        }

        private void UpdateAssaultContract(ActiveContract c, Vector3 playerPos, float dist) {
            if (c.WaitingLootPickup) {
                c.CachedDistMeters = (int)Math.Max(0.0f, playerPos.DistanceTo(c.CachedLootPos));
                return;
            }
            if (c.Type != ContractType.ClearZone && !(c.Type == ContractType.Delivery && c.Twist == DeliveryTwist.Ambush)) return;

            if (!c.EnemiesAlerted && c.Enemies.Count > 0) {
                bool triggerAlert = (dist <= 22.0f);
                if (!triggerAlert && dist <= 55.0f) {
                    try { if (Player.Character.isShooting) triggerAlert = true; } catch { }
                }
                if (!triggerAlert) {
                    for (int ei = 0; ei < c.Enemies.Count; ei++) {
                        Ped ep = c.Enemies[ei];
                        if (!Exists(ep) || ep.isDead) { triggerAlert = true; break; }
                        try { if (ep.isInjured || ep.Health < 195) { triggerAlert = true; break; } } catch { }
                    }
                }
                if (triggerAlert) AlertContractEnemies(c);
            }

            int alive = CountAliveContractEnemies(c);
            c.CachedAliveEnemies = alive;

            if (c.EnemiesAlerted && !c.ReinforcementsSpawned && c.InitialEnemyCount >= 4 && alive > 0 && alive <= (c.InitialEnemyCount / 2)) {
                c.ReinforcementsSpawned = true;
                SpawnContractReinforcementCar(c, c.TargetPos, false);
            }

            if (c.Type == ContractType.ClearZone && c.EnemiesAlerted && !c.BossFleeing && Exists(c.BossPed) && !c.BossPed.isDead && alive <= Math.Max(2, c.InitialEnemyCount / 2)) {
                c.BossFleeing = true;
                try {
                    c.BossPed.Task.ClearAll();
                    Vehicle escapeCar = null;
                    for (int vi = 0; vi < c.PropVehicles.Count; vi++) {
                        if (Exists(c.PropVehicles[vi]) && c.PropVehicles[vi].isDriveable) { escapeCar = c.PropVehicles[vi]; break; }
                    }
                    if (escapeCar != null) c.BossPed.Task.EnterVehicle(escapeCar, VehicleSeat.Driver);
                    else c.BossPed.Task.FleeFromChar(Player.Character);
                    ShowMessage(L("El lider rival intenta escapar! Detenlo antes de que huya!", "The gang leader is trying to escape! Stop him!"), 4200);
                } catch { }
            }

            if (c.BossFleeing && Exists(c.BossPed) && !c.BossPed.isDead) {
                try {
                    if (c.BossPed.isInVehicle() && c.BossPed.CurrentVehicle.Speed < 2.0f) {
                        c.BossPed.Task.CruiseWithVehicle(c.BossPed.CurrentVehicle, 32.0f, false);
                    }
                    if (c.BossPed.Position.DistanceTo(playerPos) > 180.0f) {
                        CancelActiveContract(L("El lider escapo! Encargo fallido.", "The gang leader escaped! Job failed."));
                        return;
                    }
                } catch { }
            }

            if (alive == 0 && c.Enemies.Count > 0) {
                SpawnContractLoot(c);
            }
        }

        private void AlertContractEnemies(ActiveContract c) {
            if (c == null || c.EnemiesAlerted) return;
            c.EnemiesAlerted = true;
            for (int i = 0; i < c.Enemies.Count; i++) {
                Ped enemy = c.Enemies[i];
                if (!Exists(enemy) || enemy.isDead) continue;
                try {
                    enemy.Task.ClearAll();
                    enemy.ChangeRelationship(RelationshipGroup.Player, Relationship.Hate);
                    if (i < c.EnemyWeapons.Count && IsEquippableWeapon(c.EnemyWeapons[i])) {
                        enemy.Weapons.Select(c.EnemyWeapons[i]);
                    }
                    enemy.SetDefensiveArea(c.TargetPos, 14.0f);
                    GTA.Native.Function.Call("SET_CHAR_WILL_USE_COVER", enemy, true);
                    enemy.Task.FightAgainstHatedTargets(60.0f);
                } catch { }
            }
            ShowMessage(L("Los rivales te vieron! A cubierto!", "Hostiles spotted you! Take cover!"), 3200);
            if (activeGuards.Count > 0 && IsGuardAvailable(activeGuards[0])) {
                GuardBanter(activeGuards[0], PickBanter(BanterCombatLines), "GENERIC_INSULT");
            }
        }

        private bool TryDeliverActiveContract() {
            if (activeContract == null) return false;
            ActiveContract c = activeContract;

            // 0A) Entregar vehiculo robado pulsando E cerca del punto de entrega
            if (c.Type == ContractType.VehicleTheft && c.VehicleStolen && Exists(c.TargetVehicle)) {
                float dDrop = 999f;
                try { dDrop = c.TargetVehicle.Position.DistanceTo(c.DropoffPos); } catch { }
                if (dDrop <= 12.0f) {
                    try {
                        if (Player.Character.isInVehicle(c.TargetVehicle)) {
                            Player.Character.Task.LeaveVehicle(c.TargetVehicle, true);
                        } else {
                            Player.Character.Weapons.Select(Weapon.Unarmed);
                            PlayUpperBodyGiveAnim(Player.Character);
                        }
                    } catch { }
                    CompleteActiveContract();
                    return true;
                }
            }

            // 0B) Saquear parte trasera del convoy con E
            if (c.Type == ContractType.ConvoyIntercept && c.ConvoyLootReady) {
                float dLoot = 999f;
                try { dLoot = Player.Character.Position.DistanceTo(c.CachedConvoyLootPos); } catch { }
                if (dLoot > 4.5f) return false;
                if (Player.Character.isInVehicle()) {
                    ShowMessage(L("Baja del vehiculo para saquear el convoy.", "Exit your vehicle to loot the convoy."), 2500);
                    return true;
                }
                try {
                    Player.Character.Weapons.Select(Weapon.Unarmed);
                    PlayUpperBodyGiveAnim(Player.Character);
                    if ((c.ZoneId == "Algonquin" || c.ZoneId == "Alderney") && !c.ConvoyPoliceAlerted) {
                        c.ConvoyPoliceAlerted = true;
                        if (Player.WantedLevel < 2) Player.WantedLevel = 2;
                    }
                } catch { }
                CompleteActiveContract();
                return true;
            }

            // 1) Recoger botin fisico tras despejar zona / emboscada.
            if (c.WaitingLootPickup) {
                Vector3 lPos = Exists(c.LootObject) ? c.LootObject.Position : c.CachedLootPos;
                float dLoot = 999f;
                try { dLoot = Player.Character.Position.DistanceTo(lPos); } catch { }
                if (dLoot > 3.8f) return false;
                if (Player.Character.isInVehicle()) {
                    ShowMessage(L("Baja del vehiculo para recoger el botin.", "Exit your vehicle to pick up the loot."), 2500);
                    return true;
                }
                try {
                    Player.Character.Weapons.Select(Weapon.Unarmed);
                    PlayUpperBodyGiveAnim(Player.Character);
                } catch { }
                CompleteActiveContract();
                return true;
            }

            // 2) Entrega de paquete al comprador (ambos se orientan frente a frente y hacen animacion de intercambio).
            if (c.Type != ContractType.Delivery || !c.EncounterSpawned) return false;
            if (c.Twist == DeliveryTwist.Ambush || c.DealBlown) return false;

            Vector3 deliverPos = (Exists(c.BuyerPed)) ? c.BuyerPed.Position : c.TargetPos;
            float dist = 999f;
            try { dist = Player.Character.Position.DistanceTo(deliverPos); } catch { }
            if (dist > 4.2f) return false;

            if (Player.Character.isInVehicle()) {
                ShowMessage(L("Baja del vehiculo para entregar el paquete.", "Exit your vehicle to hand over the package."), 2500);
                return true;
            }

            try {
                Player.Character.Weapons.Select(Weapon.Unarmed);
                if (Exists(c.BuyerPed)) {
                    Vector3 toBuyer = c.BuyerPed.Position - Player.Character.Position;
                    if (toBuyer.Length() > 0.1f) Player.Character.Heading = ComputeHeadingFromDelta(toBuyer.X, toBuyer.Y);
                    Vector3 toPlayer = Player.Character.Position - c.BuyerPed.Position;
                    if (toPlayer.Length() > 0.1f) c.BuyerPed.Heading = ComputeHeadingFromDelta(toPlayer.X, toPlayer.Y);
                    c.BuyerPed.Task.ClearAll();
                    PlayUpperBodyGiveAnim(c.BuyerPed);
                    c.BuyerPed.SayAmbientSpeech("GENERIC_THANKS");
                }
                PlayUpperBodyGiveAnim(Player.Character);
            } catch { }

            CompleteActiveContract();
            return true;
        }

        private void CompleteActiveContract() {
            if (activeContract == null) return;
            ActiveContract c = activeContract;
            int baseReward = c.Reward;
            int xp = c.XpReward;
            string loc = c.LocationLabel;
            string typeLabel = GetContractTypeTitle(c.Type);
            ContractType completedType = c.Type;

            // 1) Ajuste por estado del vehiculo en Robo de Vehiculo
            int conditionReward = baseReward;
            string condTag = "";
            if (c.Type == ContractType.VehicleTheft) {
                int pct = ClampInt(c.CachedVehicleHealthPct, 0, 100);
                if (pct >= 85) {
                    conditionReward = baseReward;
                    condTag = L(" | Estado " + pct + "%", " | Cond " + pct + "%");
                } else if (pct >= 50) {
                    int scalePct = 75 + ((pct - 50) * 20 / 34);
                    conditionReward = Math.Max(50, (baseReward * scalePct) / 100);
                    condTag = L(" | Estado " + pct + "% (" + scalePct + "% paga)", " | Cond " + pct + "% (" + scalePct + "% pay)");
                } else {
                    conditionReward = Math.Max(50, baseReward / 2);
                    condTag = L(" | Muy danado " + pct + "% (50% paga)", " | Damaged " + pct + "% (50% pay)");
                }
            }

            // 2) Bono tactico
            int tacticalPct = 0;
            string bonusTag = "";
            if (c.BonusType == ContractBonusType.PristineVehicle && c.Type == ContractType.VehicleTheft && c.CachedVehicleHealthPct >= 85) {
                tacticalPct = 25;
                bonusTag = L(" | Bono Impecable +25%", " | Pristine Bonus +25%");
            } else if (c.BonusType == ContractBonusType.NoGuardDowned && !c.GuardDownedDuringContract && activeGuards.Count > 0) {
                tacticalPct = contractTacticalBonusPct;
                bonusTag = L(" | Bono Sin Bajas +" + tacticalPct + "%", " | No-Downed Bonus +" + tacticalPct + "%");
            } else if (c.BonusType == ContractBonusType.FastClear && c.ElapsedMs <= 240000.0) {
                tacticalPct = contractTacticalBonusPct;
                bonusTag = L(" | Bono Rapidez +" + tacticalPct + "%", " | Fast Bonus +" + tacticalPct + "%");
            }

            // 3) Bono de racha persistente por ranura
            int streakPct = Math.Min(contractMaxStreakBonusPct, Math.Max(0, contractStreak) * contractStreakBonusPct);
            int totalBonusPct = tacticalPct + streakPct;
            int finalReward = conditionReward + ((conditionReward * totalBonusPct) / 100);
            if (finalReward < 25) finalReward = 25;

            contractsCompleted++;
            contractStreak++;
            string streakTag = (streakPct > 0)
                ? L(" | Racha x" + contractStreak + " (+" + streakPct + "%)", " | Streak x" + contractStreak + " (+" + streakPct + "%)")
                : L(" | Racha x" + contractStreak, " | Streak x" + contractStreak);

            // Si es Robo de vehiculo y el receptor esta esperando, entregarle el coche para que se suba y se lo lleve conduciendo.
            if (c.Type == ContractType.VehicleTheft && Exists(c.TargetVehicle) && c.TargetVehicle.isAlive) {
                if (!Exists(c.BuyerPed)) SpawnTheftDropoffReceiver(c);
                if (Exists(c.BuyerPed)) {
                    StartTheftReceiverDriveOff(c.BuyerPed, c.TargetVehicle);
                    c.BuyerPed = null;
                    c.TargetVehicle = null;
                }
            }

            CleanupContractEntities(c);
            activeContract = null;

            try {
                Player.Money += finalReward;
                // Actualizar lastObservedMoney para que la economia de misiones no recorte nuestros propios encargos.
                lastObservedMoney = Player.Money;
            } catch { }

            int rewardedGuards = 0;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;
                AwardGuardXp(g, xp);
                AdjustGuardLoyalty(g, contractLoyaltyBonus, false);
                rewardedGuards++;
            }

            string policeNote = (completedType == ContractType.ConvoyIntercept && c.ConvoyPoliceAlerted)
                ? L(" | Pierde a la policia!", " | Lose the cops!")
                : "";
            string teamMsg = (rewardedGuards > 0) ? (L(" | Equipo +" + xp + " XP", " | Squad +" + xp + " XP")) : "";
            ShowMessage(typeLabel + L(" completado en ", " completed at ") + loc + "! +$" + finalReward + condTag + bonusTag + streakTag + teamMsg + policeNote, 6000);
            if (activeGuards.Count > 0 && IsGuardAvailable(activeGuards[0])) {
                GuardBanter(activeGuards[0], PickBanter(BanterSalaryLines), "GENERIC_YES");
            }
        }

        private void CancelActiveContract(string reason) {
            if (activeContract == null) return;
            bool hadStreak = (contractStreak > 0);
            contractStreak = 0;
            CleanupContractEntities(activeContract);
            activeContract = null;
            if (!string.IsNullOrEmpty(reason)) {
                string streakMsg = hadStreak ? L(" (Racha reiniciada)", " (Streak reset)") : "";
                ShowMessage(reason + streakMsg, 3800);
            }
        }

        private void CleanupContractEntities(ActiveContract c) {
            if (c == null) return;
            SafeDeleteBlip(c.ObjectiveBlip);
            c.ObjectiveBlip = null;
            SafeDeleteBlip(c.LootBlip);
            c.LootBlip = null;
            SafeDeleteBlip(c.VipBlip);
            c.VipBlip = null;
            SafeDeleteBlip(c.TargetVehicleBlip);
            c.TargetVehicleBlip = null;
            SafeDeleteBlip(c.EscortVehicleBlip);
            c.EscortVehicleBlip = null;
            SafeDeleteBlip(c.DropoffBlip);
            c.DropoffBlip = null;
            for (int i = 0; i < c.EnemyBlips.Count; i++) {
                SafeDeleteBlip(c.EnemyBlips[i]);
            }
            c.EnemyBlips.Clear();
            for (int i = 0; i < c.Enemies.Count; i++) {
                try {
                    if (Exists(c.Enemies[i])) {
                        c.Enemies[i].isRequiredForMission = false;
                        c.Enemies[i].NoLongerNeeded();
                    }
                } catch { }
            }
            c.Enemies.Clear();
            c.EnemyWeapons.Clear();
            for (int i = 0; i < c.BuyerEscorts.Count; i++) {
                try {
                    if (Exists(c.BuyerEscorts[i])) {
                        c.BuyerEscorts[i].isRequiredForMission = false;
                        c.BuyerEscorts[i].Task.WanderAround();
                        c.BuyerEscorts[i].NoLongerNeeded();
                    }
                } catch { }
            }
            c.BuyerEscorts.Clear();
            try { if (Exists(c.TargetVehicle)) c.TargetVehicle.NoLongerNeeded(); } catch { }
            c.TargetVehicle = null;
            try { if (Exists(c.EscortVehicle)) c.EscortVehicle.NoLongerNeeded(); } catch { }
            c.EscortVehicle = null;
            for (int i = 0; i < c.PropVehicles.Count; i++) {
                try {
                    if (Exists(c.PropVehicles[i])) {
                        c.PropVehicles[i].NoLongerNeeded();
                    }
                } catch { }
            }
            c.PursuitVehicles.Clear();
            c.PursuitStuckMs.Clear();
            c.PropVehicles.Clear();
            for (int i = 0; i < c.PropObjects.Count; i++) {
                try {
                    if (Exists(c.PropObjects[i])) {
                        c.PropObjects[i].NoLongerNeeded();
                    }
                } catch { }
            }
            c.PropObjects.Clear();
            try {
                if (Exists(c.LootObject)) {
                    c.LootObject.Delete();
                }
            } catch { }
            c.LootObject = null;
            try {
                if (Exists(c.VipPed)) {
                    c.VipPed.isRequiredForMission = false;
                    c.VipPed.Task.WanderAround();
                    c.VipPed.NoLongerNeeded();
                }
            } catch { }
            c.VipPed = null;
            try {
                if (Exists(c.BuyerPed)) {
                    c.BuyerPed.isRequiredForMission = false;
                    c.BuyerPed.Invincible = false;
                    c.BuyerPed.BlockPermanentEvents = false;
                    c.BuyerPed.Task.WanderAround();
                    c.BuyerPed.NoLongerNeeded();
                }
            } catch { }
            c.BuyerPed = null;
            c.BossPed = null;
        }


    }
}
