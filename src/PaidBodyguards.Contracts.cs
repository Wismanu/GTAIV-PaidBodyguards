using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GTA;

namespace PaidBodyguardsMod {

    public partial class PaidBodyguards {

        private ContractSpot[] GetContractSpotsForZone(string zoneId) {
            // Ubicaciones fuera de la calzada (muelles, patios, callejones, almacenes y parkings con cobertura natural).
            if (zoneId == "Bohan") {
                return new ContractSpot[] {
                    new ContractSpot("South Bohan Docks", 435f, 1280f, 6.0f),
                    new ContractSpot("Fortside Courtyard", 710f, 1545f, 17.5f),
                    new ContractSpot("Northern Gardens Projects", 1055f, 1715f, 21.0f),
                    new ContractSpot("Industrial Bohan Yard", 1265f, 1340f, 13.5f),
                    new ContractSpot("Little Bay Parking", 1310f, 1625f, 17.0f)
                };
            }
            if (zoneId == "Algonquin") {
                return new ContractSpot[] {
                    new ContractSpot("Castle Gardens Pier", -255f, -1050f, 5.5f),
                    new ContractSpot("Fishmarket South Docks", 135f, -815f, 5.5f),
                    new ContractSpot("Chinatown Back Alley", 75f, -665f, 14.5f),
                    new ContractSpot("Purgatory Warehouse Yard", -640f, -110f, 6.0f),
                    new ContractSpot("Middle Park Plaza", -285f, 650f, 16.0f),
                    new ContractSpot("Northwood Projects", -275f, 1410f, 21.0f)
                };
            }
            if (zoneId == "Alderney") {
                return new ContractSpot[] {
                    new ContractSpot("Acter Industrial Refinery", -1485f, -315f, 5.0f),
                    new ContractSpot("Tudor Docks", -1540f, -80f, 4.5f),
                    new ContractSpot("Port Tudor Containers", -1390f, -520f, 4.5f),
                    new ContractSpot("Berchem Backlot", -1515f, 555f, 22.0f),
                    new ContractSpot("Leftwood Parking", -1165f, 1125f, 17.5f),
                    new ContractSpot("Westdyke Abandoned Yard", -1385f, 1485f, 23.0f)
                };
            }
            return new ContractSpot[] {
                new ContractSpot("Firefly Island Boardwalk", 1148f, -745f, 9.5f),
                new ContractSpot("BOABO Waterfront Docks", 638f, -150f, 6.2f),
                new ContractSpot("East Hook Warehouse Yard", 765f, -540f, 5.2f),
                new ContractSpot("Outlook Park Courtyard", 1090f, 165f, 29.0f),
                new ContractSpot("Schottler Backlot", 1345f, 115f, 21.5f),
                new ContractSpot("East Island Industrial", 1215f, 535f, 22.0f)
            };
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
                if (zoneId == "Bohan") { minPay = 400; maxPay = 550; enemyCount = 5; }
                else if (zoneId == "Algonquin") { minPay = 600; maxPay = 800; enemyCount = 5; }
                else if (zoneId == "Alderney") { minPay = 750; maxPay = 950; enemyCount = 5; }
                else { minPay = 275; maxPay = 375; enemyCount = 5; }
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
            else { mainModel = "BURRITO"; mainLabel = "Burrito"; escortModel = "SENTINEL"; }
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

            AddMenuEntry(L("Asalto a convoy en movimiento ($", "Moving convoy ambush ($") + cMin + "-$" + cMax + ")", L("Intercepcion en carretera (infinito).\nIntercepta un furgon/blindado con coche escolta armado circulando por " + capturedZone.Id + ", frena el convoy, elimina la escolta y saquea la carga trasera con [" + keyInteractFixer + "].\nPaga base: $" + cMin + "-$" + cMax + " + " + contractXpAssault + " XP | Bono sin bajas (+" + contractTacticalBonusPct + "%).", "Road interception (endless).\nIntercept a moving cargo/armored truck with armed escort in " + capturedZone.Id + ", stop the convoy, eliminate escorts, and loot the rear with [" + keyInteractFixer + "].\nBase pay: $" + cMin + "-$" + cMax + " + " + contractXpAssault + " XP | No-downed bonus (+" + contractTacticalBonusPct + "%)."), true, () => {
                CloseMenu();
                StartRecruiterContract(capturedZone, ContractType.ConvoyIntercept);
            }, System.Drawing.Color.FromArgb(255, 255, 165, 100));
        }

        private void StartRecruiterContract(FixerZone zone, ContractType type) {
            if (zone == null || activeContract != null) return;

            ContractSpot[] spots = GetContractSpotsForZone(zone.Id);
            Vector3 playerPos = Player.Character.Position;
            List<ContractSpot> candidates = new List<ContractSpot>();
            for (int i = 0; i < spots.Length; i++) {
                if (spots[i].Pos.DistanceTo(playerPos) >= 180.0f) {
                    candidates.Add(spots[i]);
                }
            }
            ContractSpot chosen = (candidates.Count > 0) ? candidates[rng.Next(candidates.Count)] : spots[rng.Next(spots.Length)];

            Vector3 targetPos = chosen.Pos;
            try {
                float gz = World.GetGroundZ(targetPos);
                if (gz > -50.0f) targetPos.Z = gz + 0.1f;
            } catch { }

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
                c.DropoffPos = dropPos;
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
                RecruiterSpeak(zone, L("Un " + c.TargetVehicleLabel + " con escolta armada acaba de salir. Frenalos y llevate la carga.", "An escorted " + c.TargetVehicleLabel + " just rolled out. Stop them and grab the cargo."), "GENERIC_YES");
                ShowMessage(L("CONVOY: Intercepta el " + c.TargetVehicleLabel + " y su escolta armada en " + zone.Id + " ($" + reward + ").", "CONVOY: Intercept the " + c.TargetVehicleLabel + " and armed escort in " + zone.Id + " ($" + reward + ")."), 5200);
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

        private Vector3 SnapSpotOffRoad(Vector3 basePos) {
            try {
                Vector3 streetAtBase = World.GetNextPositionOnStreet(basePos);
                float baseRoadDist = (streetAtBase != Vector3.Zero) ? basePos.DistanceTo(streetAtBase) : 20.0f;
                if (baseRoadDist >= 15.0f) return basePos;

                Vector3 best = basePos;
                float bestScore = baseRoadDist;
                for (int k = 0; k < 16; k++) {
                    double ang = k * (Math.PI * 2.0 / 16.0);
                    float radius = (k % 2 == 0) ? 18.0f : 28.0f;
                    Vector3 probe = new Vector3(
                        basePos.X + (float)(Math.Cos(ang) * radius),
                        basePos.Y + (float)(Math.Sin(ang) * radius),
                        basePos.Z);
                    Vector3 pav = World.GetNextPositionOnPavement(probe);
                    if (pav == Vector3.Zero) continue;
                    if (Math.Abs(pav.Z - basePos.Z) > 6.0f) continue;

                    Vector3 st = World.GetNextPositionOnStreet(pav);
                    float rDist = (st != Vector3.Zero) ? pav.DistanceTo(st) : 20.0f;
                    if (rDist < 12.0f) continue;

                    // Bonus si tiene muro/edificio cerca (callejon o patio con cobertura real).
                    float coverBonus = 0.0f;
                    float z = pav.Z + 0.8f;
                    for (int d = 0; d < 4; d++) {
                        double da = d * (Math.PI * 0.5);
                        bool clear = GTA.Native.Function.Call<bool>(
                            "IS_LINE_OF_SIGHT_CLEAR",
                            pav.X, pav.Y, z,
                            pav.X + (float)(Math.Cos(da) * 6.0), pav.Y + (float)(Math.Sin(da) * 6.0), z,
                            true, false, false, true, false);
                        if (!clear) { coverBonus = 6.0f; break; }
                    }

                    float score = Math.Min(35.0f, rDist) + coverBonus;
                    if (score > bestScore) {
                        bestScore = score;
                        best = pav;
                    }
                }
                return best;
            } catch {
                return basePos;
            }
        }

        private void SpawnContractCoverProps(ActiveContract c) {
            string[] coverModels = new string[] { "DYN_ROADBARRIER_LO", "CJ_Dumpster2", "woodenbox", "kb_barrel" };
            for (int pi = 0; pi < 4; pi++) {
                try {
                    Model pm = new Model(coverModels[pi % coverModels.Length]);
                    if (!pm.isValid) continue;
                    double pang = (pi * (Math.PI * 0.5)) + 0.4;
                    float prad = 4.2f + (pi % 2) * 1.6f;
                    Vector3 pPos = new Vector3(
                        c.TargetPos.X + (float)(Math.Cos(pang) * prad),
                        c.TargetPos.Y + (float)(Math.Sin(pang) * prad),
                        c.TargetPos.Z);
                    Vector3 pStreet = World.GetNextPositionOnStreet(pPos);
                    if (pStreet != Vector3.Zero && pPos.DistanceTo(pStreet) < 9.0f) continue;
                    float pgz = World.GetGroundZ(pPos);
                    if (pgz > -50.0f) pPos.Z = pgz + 0.1f;
                    GTA.Object prop = World.CreateObject(pm, pPos);
                    if (Exists(prop)) {
                        try {
                            prop.Heading = (float)(pang * (180.0 / Math.PI));
                            GTA.Native.Function.Call("PLACE_OBJECT_ON_GROUND_PROPERLY", prop);
                        } catch { }
                        c.PropObjects.Add(prop);
                    }
                } catch { }
            }
        }

        private void SpawnContractEncounter(ActiveContract c) {
            if (c == null || c.EncounterSpawned) return;
            c.EncounterSpawned = true;
            c.HudGraceMs = 500.0;

            Vector3 offRoadPos = SnapSpotOffRoad(c.TargetPos);
            if (offRoadPos != Vector3.Zero) {
                c.TargetPos = offRoadPos;
                try {
                    if (c.ObjectiveBlip != null && c.ObjectiveBlip.Exists()) {
                        SafeDeleteBlip(c.ObjectiveBlip);
                        Blip nb = Blip.AddBlip(c.TargetPos);
                        if (nb != null) {
                            nb.Color = (c.Type == ContractType.Delivery) ? BlipColor.Yellow : ((c.Type == ContractType.DefendCargo) ? BlipColor.Orange : BlipColor.Red);
                            SafeSetBlipName(nb, GetContractTypeTitle(c.Type));
                            c.ObjectiveBlip = nb;
                        }
                    }
                } catch { }
            }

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
                    Vector3 pav = World.GetNextPositionOnPavement(c.TargetPos);
                    if (pav != Vector3.Zero && pav.DistanceTo(c.TargetPos) <= 18.0f) bPos = pav;
                } catch { }
                Ped buyer = World.CreatePed(buyerModel, bPos);
                if (!Exists(buyer)) return;

                buyer.BlockPermanentEvents = true;
                buyer.Invincible = true;
                buyer.isRequiredForMission = true;
                buyer.Task.StandStill(-1);
                c.BuyerPed = buyer;
                c.TargetPos = buyer.Position;

                for (int ei = 0; ei < 2; ei++) {
                    try {
                        float ox = (ei == 0) ? -1.8f : 1.8f;
                        Vector3 ep = buyer.GetOffsetPosition(new Vector3(ox, -0.5f, 0.0f));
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
                try {
                    float gz = World.GetGroundZ(carPos);
                    if (gz > -50.0f) carPos.Z = gz + 0.25f;
                } catch { }
                Vehicle targetCar = World.CreateVehicle(tm, carPos);
                if (Exists(targetCar)) {
                    targetCar.Heading = (float)(rng.Next(360));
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
            for (int vi = 0; vi < 2; vi++) {
                try {
                    Model carModel = new Model(gangCarModels[rng.Next(gangCarModels.Length)]);
                    if (!carModel.isValid) continue;
                    float vx = (vi == 0) ? -4.4f : 4.4f;
                    float vy = (vi == 0) ? 2.6f : -2.6f;
                    Vector3 vPos = new Vector3(c.TargetPos.X + vx, c.TargetPos.Y + vy, c.TargetPos.Z);
                    Vector3 vStreet = World.GetNextPositionOnStreet(vPos);
                    if (vStreet != Vector3.Zero && vPos.DistanceTo(vStreet) < 9.5f) continue;
                    float vgz = World.GetGroundZ(vPos);
                    if (vgz > -50.0f) vPos.Z = vgz + 0.2f;
                    Vehicle gCar = World.CreateVehicle(carModel, vPos);
                    if (Exists(gCar)) {
                        gCar.Heading = (vi == 0) ? 35.0f : 215.0f;
                        GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", gCar);
                        c.PropVehicles.Add(gCar);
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

            c.EnemiesAlerted = false;
            c.InitialEnemyCount = 0;
            for (int i = 0; i < enemyCount; i++) {
                try {
                    double ang = i * (Math.PI * 2.0 / Math.Max(1, enemyCount));
                    float rad = 2.0f + (float)(rng.NextDouble() * 3.8);
                    Vector3 ePos = new Vector3(
                        c.TargetPos.X + (float)(Math.Cos(ang) * rad),
                        c.TargetPos.Y + (float)(Math.Sin(ang) * rad),
                        c.TargetPos.Z);
                    try {
                        Vector3 eStreet = World.GetNextPositionOnStreet(ePos);
                        if (eStreet != Vector3.Zero && ePos.DistanceTo(eStreet) < 10.0f) ePos = c.TargetPos.Around(2.0f);
                        float gz = World.GetGroundZ(ePos);
                        if (gz > -50.0f) ePos.Z = gz + 0.1f;
                    } catch { }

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

                    try {
                        Vector3 toCenter = c.TargetPos - ePos;
                        if (toCenter.Length() > 0.1f) enemy.Heading = ComputeHeadingFromDelta(toCenter.X, toCenter.Y);
                    } catch { }

                    Weapon ew = isBoss ? Weapon.Rifle_AK47 : PickContractEnemyWeapon(c.ZoneId);
                    GiveWeaponWithAmmo(enemy, ew, false, 200);
                    try { enemy.Weapons.Select(Weapon.Unarmed); } catch { }

                    try {
                        int act = i % 4;
                        if (act == 0) {
                            if (medicAnimSet == null) medicAnimSet = new AnimationSet("amb@smoking_spliff");
                            enemy.Task.PlayAnimation(medicAnimSet, "create_spliff", 4.0f, AnimationFlags.Unknown05);
                        } else if (act == 1) {
                            if (patientAnimSet == null) patientAnimSet = new AnimationSet("amb@drugd_def");
                            enemy.Task.PlayAnimation(patientAnimSet, "DrugD_Default", 4.0f, AnimationFlags.Unknown05);
                        } else if (act == 2) {
                            enemy.Task.UseMobilePhone(60000);
                        } else {
                            if (leanAnimSet == null) leanAnimSet = new AnimationSet("amb@lean_idles");
                            enemy.Task.PlayAnimation(leanAnimSet, "lean_idle_a", 4.0f, AnimationFlags.Unknown05);
                        }
                    } catch { }

                    c.Enemies.Add(enemy);
                    c.EnemyWeapons.Add(ew);
                    c.InitialEnemyCount++;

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
            Vector3 roadPos;
            float roadHeading;
            if (!TryFindOpenRoadNode(targetArea, 40.0f, 85.0f, true, out roadPos, out roadHeading)) return;

            string[] cars = new string[] { "PMP600", "SCHAFTER", "SENTINEL", "CAVALCADE", "SULTANRS" };
            Vehicle car = null;
            try {
                Model cm = new Model(cars[rng.Next(cars.Length)]);
                if (!cm.isValid) cm = new Model("SENTINEL");
                car = World.CreateVehicle(cm, roadPos);
                if (!Exists(car)) return;
                car.Heading = roadHeading;
                GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", car);
                c.PropVehicles.Add(car);

                int count = isPursuit ? 2 : 3;
                VehicleSeat[] seats = new VehicleSeat[] { VehicleSeat.Driver, VehicleSeat.RightFront, VehicleSeat.LeftRear };
                for (int i = 0; i < count; i++) {
                    Ped p = World.CreatePed(PickContractEnemyModel(c.ZoneId), roadPos.Around(2.0f), RelationshipGroup.Criminal);
                    if (!Exists(p)) continue;
                    p.isRequiredForMission = true;
                    p.RelationshipGroup = RelationshipGroup.Criminal;
                    p.ChangeRelationship(RelationshipGroup.Player, Relationship.Hate);
                    p.WillDoDrivebys = true;
                    p.Accuracy = 48;
                    Weapon ew = isPursuit ? Weapon.SMG_Uzi : PickContractEnemyWeapon(c.ZoneId);
                    GiveWeaponWithAmmo(p, ew, true, 180);
                    p.WarpIntoVehicle(car, seats[i]);
                    if (i == 0) {
                        if (isPursuit) {
                            p.Task.FightAgainst(Player.Character);
                        } else {
                            p.Task.DriveTo(car, targetArea, 24.0f, false);
                        }
                    } else {
                        p.Task.FightAgainst(Player.Character);
                    }
                    c.Enemies.Add(p);
                    c.EnemyWeapons.Add(ew);
                    try {
                        Blip eb = p.AttachBlip();
                        if (eb != null) { eb.Color = BlipColor.Red; eb.Scale = 0.65f; c.EnemyBlips.Add(eb); }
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
                if (!escM.isValid) escM = new Model("SENTINEL");

                Vehicle mainCar = World.CreateVehicle(mainM, new Vector3(roadPos.X, roadPos.Y, roadPos.Z + 0.3f));
                if (!Exists(mainCar)) return false;
                mainCar.Heading = roadHeading;
                mainCar.DoorLock = DoorLock.None;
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
                    escCar.Heading = roadHeading;
                    GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", escCar);
                    c.EscortVehicle = escCar;
                }

                // Ocupantes del vehiculo principal: conductor + copiloto armado
                VehicleSeat[] mainSeats = new VehicleSeat[] { VehicleSeat.Driver, VehicleSeat.RightFront };
                for (int i = 0; i < mainSeats.Length; i++) {
                    Ped p = World.CreatePed(PickContractEnemyModel(c.ZoneId), roadPos.Around(2.0f), RelationshipGroup.Criminal);
                    if (!Exists(p)) continue;
                    p.isRequiredForMission = true;
                    p.RelationshipGroup = RelationshipGroup.Criminal;
                    p.ChangeRelationship(RelationshipGroup.Player, Relationship.Neutral);
                    p.WillDoDrivebys = true;
                    p.Accuracy = (c.ZoneId == "Alderney" || c.ZoneId == "Algonquin") ? 60 : 46;
                    if (c.ZoneId == "Alderney" || c.ZoneId == "Algonquin") p.Armor = 55;
                    Weapon ew = (i == 0) ? Weapon.SMG_Uzi : PickContractEnemyWeapon(c.ZoneId);
                    GiveWeaponWithAmmo(p, ew, true, 200);
                    p.WarpIntoVehicle(mainCar, mainSeats[i]);
                    if (i == 0) {
                        try { p.Task.CruiseWithVehicle(mainCar, 15.0f, true); } catch { }
                    }
                    c.Enemies.Add(p);
                    c.EnemyWeapons.Add(ew);
                    try {
                        Blip eb = p.AttachBlip();
                        if (eb != null) { eb.Color = BlipColor.Red; eb.Scale = 0.62f; SafeSetBlipName(eb, L("Escolta", "Escort")); c.EnemyBlips.Add(eb); }
                        else c.EnemyBlips.Add(null);
                    } catch { c.EnemyBlips.Add(null); }
                }

                // Ocupantes del coche escolta: conductor + 2 tiradores
                if (Exists(escCar)) {
                    VehicleSeat[] escSeats = new VehicleSeat[] { VehicleSeat.Driver, VehicleSeat.RightFront, VehicleSeat.LeftRear };
                    for (int i = 0; i < escSeats.Length; i++) {
                        Ped p = World.CreatePed(PickContractEnemyModel(c.ZoneId), escortPos.Around(2.0f), RelationshipGroup.Criminal);
                        if (!Exists(p)) continue;
                        p.isRequiredForMission = true;
                        p.RelationshipGroup = RelationshipGroup.Criminal;
                        p.ChangeRelationship(RelationshipGroup.Player, Relationship.Neutral);
                        p.WillDoDrivebys = true;
                        p.Accuracy = (c.ZoneId == "Alderney" || c.ZoneId == "Algonquin") ? 62 : 48;
                        if (c.ZoneId == "Alderney" || c.ZoneId == "Algonquin") p.Armor = 55;
                        Weapon ew = (i == 0) ? Weapon.SMG_Uzi : PickContractEnemyWeapon(c.ZoneId);
                        GiveWeaponWithAmmo(p, ew, true, 200);
                        p.WarpIntoVehicle(escCar, escSeats[i]);
                        if (i == 0) {
                            try {
                                GTA.Native.Function.Call("TASK_CAR_MISSION_NOT_AGAINST_TRAFFIC", p, escCar, mainCar, 4, 16.0f, 1, 10, 5);
                            } catch {
                                try { p.Task.CruiseWithVehicle(escCar, 15.0f, true); } catch { }
                            }
                        }
                        c.Enemies.Add(p);
                        c.EnemyWeapons.Add(ew);
                        try {
                            Blip eb = p.AttachBlip();
                            if (eb != null) { eb.Color = BlipColor.Red; eb.Scale = 0.62f; SafeSetBlipName(eb, L("Escolta", "Escort")); c.EnemyBlips.Add(eb); }
                            else c.EnemyBlips.Add(null);
                        } catch { c.EnemyBlips.Add(null); }
                    }
                    try {
                        Blip evb = escCar.AttachBlip();
                        if (evb != null) {
                            evb.Color = BlipColor.Red;
                            evb.Scale = 0.72f;
                            SafeSetBlipName(evb, L("Escolta convoy", "Convoy escort"));
                            c.EscortVehicleBlip = evb;
                        }
                    } catch { }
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

        private void StopConvoyAndDismount(ActiveContract c) {
            if (c == null || c.ConvoyStopped) return;
            c.ConvoyStopped = true;
            c.EnemiesAlerted = true;
            for (int i = 0; i < c.Enemies.Count; i++) {
                Ped e = c.Enemies[i];
                if (!Exists(e) || e.isDead) continue;
                try {
                    e.ChangeRelationship(RelationshipGroup.Player, Relationship.Hate);
                    if (i < c.EnemyWeapons.Count && IsEquippableWeapon(c.EnemyWeapons[i])) {
                        e.Weapons.Select(c.EnemyWeapons[i]);
                    }
                    if (e.isInVehicle()) {
                        Vehicle v = e.CurrentVehicle;
                        if (v != null && Exists(v) && IsPedDriver(e, v)) {
                            try { GTA.Native.Function.Call("TASK_CAR_TEMP_ACTION", e, v, 1, 700); } catch { }
                        }
                        e.Task.LeaveVehicle();
                    }
                    GTA.Native.Function.Call("SET_CHAR_WILL_USE_COVER", e, true);
                    e.Task.FightAgainstHatedTargets(65.0f);
                } catch { }
            }
            ShowMessage(L("Convoy detenido! La escolta baja a defender el cargamento!", "Convoy stopped! Escorts are dismounting to defend the cargo!"), 4200);
            if (activeGuards.Count > 0 && IsGuardAvailable(activeGuards[0])) {
                GuardBanter(activeGuards[0], PickBanter(BanterCombatLines), "GENERIC_INSULT");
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

            contractScanMs += deltaMs;
            if (contractScanMs < 500.0) return;
            contractScanMs = 0.0;

            Vector3 playerPos;
            try { playerPos = Player.Character.Position; } catch { return; }
            float dist = playerPos.DistanceTo(c.TargetPos);
            c.CachedDistMeters = (int)Math.Max(0.0f, dist);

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

        private void UpdateConvoyContract(ActiveContract c, Vector3 playerPos) {
            if (!Exists(c.TargetVehicle) || !c.TargetVehicle.isAlive || c.TargetVehicle.Health <= 0) {
                CancelActiveContract(L("El vehiculo del convoy fue destruido! Encargo fallido.", "The convoy truck was destroyed! Job failed."));
                return;
            }
            Vector3 cvPos = c.TargetPos;
            float cvSpeed = 0.0f;
            int cvHp = 1000;
            try {
                cvPos = c.TargetVehicle.Position;
                cvSpeed = c.TargetVehicle.Speed;
                cvHp = c.TargetVehicle.Health;
                c.TargetPos = cvPos;
                c.CachedConvoyLootPos = c.TargetVehicle.GetOffsetPosition(new Vector3(0.0f, -3.6f, 0.5f));
            } catch { }
            c.CachedVehicleHealthPct = ClampInt(cvHp / 10, 0, 100);
            float dConvoy = playerPos.DistanceTo(cvPos);
            c.CachedDistMeters = (int)Math.Max(0.0f, dConvoy);

            if (c.ConvoyLootReady) {
                c.CachedDistMeters = (int)Math.Max(0.0f, playerPos.DistanceTo(c.CachedConvoyLootPos));
                return;
            }

            int aliveCv = CountAliveContractEnemies(c);
            c.CachedAliveEnemies = aliveCv;

            if (!c.ConvoyStopped) {
                if (!c.EnemiesAlerted && (dConvoy <= 30.0f || cvHp < 950 || (dConvoy <= 55.0f && Player.Character.isShooting))) {
                    c.EnemiesAlerted = true;
                    for (int ei = 0; ei < c.Enemies.Count; ei++) {
                        Ped ep = c.Enemies[ei];
                        if (!Exists(ep) || ep.isDead) continue;
                        try {
                            ep.ChangeRelationship(RelationshipGroup.Player, Relationship.Hate);
                            if (!ep.isInVehicle() || !IsPedDriver(ep, ep.CurrentVehicle)) ep.Task.FightAgainst(Player.Character);
                        } catch { }
                    }
                    ShowMessage(L("La escolta del convoy te detecto! Deten el " + c.TargetVehicleLabel + "!", "Convoy escort spotted you! Stop the " + c.TargetVehicleLabel + "!"), 3600);
                }

                bool driverMissing = true;
                try {
                    Ped drv = c.TargetVehicle.GetPedOnSeat(VehicleSeat.Driver);
                    if (drv != null && Exists(drv) && !drv.isDead) driverMissing = false;
                } catch { }

                if (dConvoy <= 40.0f && cvSpeed < 1.5f) c.ConvoyStuckMs += 500.0;
                else c.ConvoyStuckMs = 0.0;

                if (driverMissing || cvHp < 720 || c.ConvoyStuckMs >= 3000.0) {
                    StopConvoyAndDismount(c);
                }
            } else {
                for (int ei = 0; ei < c.Enemies.Count; ei++) {
                    Ped ep = c.Enemies[ei];
                    if (!Exists(ep) || ep.isDead) continue;
                    try { if (ep.isInVehicle()) ep.Task.LeaveVehicle(); } catch { }
                }
            }

            if (aliveCv == 0 && c.Enemies.Count > 0) {
                c.ConvoyStopped = true;
                c.ConvoyLootReady = true;
                c.WaitingLootPickup = true;
                SafeDeleteBlip(c.TargetVehicleBlip);
                c.TargetVehicleBlip = null;
                SafeDeleteBlip(c.EscortVehicleBlip);
                c.EscortVehicleBlip = null;
                try {
                    Blip lb = Blip.AddBlip(c.CachedConvoyLootPos);
                    if (lb != null) {
                        lb.Color = BlipColor.Green;
                        SafeSetBlipName(lb, L("Carga convoy", "Convoy cargo"));
                        c.LootBlip = lb;
                    }
                } catch { }
                ShowMessage(L("Escolta eliminada! Acercate a la parte trasera del " + c.TargetVehicleLabel + " y pulsa [" + keyInteractFixer + "] para saquear.", "Escort eliminated! Go to the rear of the " + c.TargetVehicleLabel + " and press [" + keyInteractFixer + "] to loot."), 4800);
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
            if (dist <= 16.0f && c.VipPed.Position.DistanceTo(c.TargetPos) <= 22.0f) {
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
