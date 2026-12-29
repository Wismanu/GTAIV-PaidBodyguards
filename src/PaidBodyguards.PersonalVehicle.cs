using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using GTA;

namespace PaidBodyguardsMod {

    public partial class PaidBodyguards {

        private void InitPersonalVehicleCatalog() {
            vehicleColorPalette.Clear();
            vehicleColorPalette.Add(new VehicleColorOption("Negro", "Black", ColorIndex.Black));
            vehicleColorPalette.Add(new VehicleColorOption("Blanco", "White", ColorIndex.FrostWhite));
            vehicleColorPalette.Add(new VehicleColorOption("Plata", "Silver", ColorIndex.SilverPoly));
            vehicleColorPalette.Add(new VehicleColorOption("Gris Grafito", "Graphite Gray", ColorIndex.AnthraciteGrayPoly));
            vehicleColorPalette.Add(new VehicleColorOption("Rojo Formula", "Formula Red", ColorIndex.FormulaRed));
            vehicleColorPalette.Add(new VehicleColorOption("Rojo Vino", "Cabernet Red", ColorIndex.MediumCabernetSolid));
            vehicleColorPalette.Add(new VehicleColorOption("Azul Medianoche", "Midnight Blue", ColorIndex.MidnightBlue));
            vehicleColorPalette.Add(new VehicleColorOption("Azul Electrico", "Ultra Blue", ColorIndex.UltraBluePoly));
            vehicleColorPalette.Add(new VehicleColorOption("Verde Oscuro", "Dark Green", ColorIndex.DarkGreenPoly));
            vehicleColorPalette.Add(new VehicleColorOption("Amarillo Racing", "Race Yellow", ColorIndex.RaceYellowSolid));
            vehicleColorPalette.Add(new VehicleColorOption("Naranja", "Orange", ColorIndex.LammyOrange));
            vehicleColorPalette.Add(new VehicleColorOption("Beige Arena", "Champagne", ColorIndex.LightChampagnePoly));
            selectedVehicleColorIndex = 0;

            fixerVehicleCatalog.Clear();

            // Broker: inicios en Hove Beach — motos ligeras, usados de barrio y primeros 4 puertas ($850 - $9,500)
            fixerVehicleCatalog["Broker"] = new List<VehicleCatalogItem> {
                new VehicleCatalogItem("faggio", "Faggio", 850, true, L("Scooter urbano (2 plazas)", "City scooter (2-seat)")),
                new VehicleCatalogItem("emperor2", "Albany Emperor (Usado)", 1400, false, L("Sedan viejo de barrio (4 plazas)", "Beater sedan (4-seat)")),
                new VehicleCatalogItem("sabre2", "Declasse Sabre (Usado)", 1900, false, L("Coupe gastado (2 plazas)", "Beater coupe (2-seat)")),
                new VehicleCatalogItem("ingot", "Vulcar Ingot", 2400, false, L("Familiar economico (4 plazas)", "Budget wagon (4-seat)")),
                new VehicleCatalogItem("manana", "Albany Manana", 2900, false, L("Clasico retro (2 plazas)", "Retro classic (2-seat)")),
                new VehicleCatalogItem("lokus", "Emperor Lokus", 3500, false, L("Sedan practico (4 plazas)", "Practical sedan (4-seat)")),
                new VehicleCatalogItem("willard", "Willard", 4200, false, L("Sedan clasico (4 plazas)", "Classic sedan (4-seat)")),
                new VehicleCatalogItem("blista", "Dinka Blista Compact", 4800, false, L("Compacto agil (2 plazas)", "Agile compact (2-seat)")),
                new VehicleCatalogItem("sanchez", "Maibatsu Sanchez", 5400, true, L("Moto cross (2 plazas)", "Dirt bike (2-seat)")),
                new VehicleCatalogItem("hakumai", "Dinka Hakumai", 6000, false, L("Sedan japones (4 plazas)", "Japanese sedan (4-seat)")),
                new VehicleCatalogItem("primo", "Albany Primo", 6800, false, L("Sedan 4 puertas (4 plazas)", "4-door sedan (4-seat)")),
                new VehicleCatalogItem("futo", "Karin Futo", 7800, false, L("Coupe callejero drift (2 plazas)", "Street drift coupe (2-seat)")),
                new VehicleCatalogItem("vigero", "Declasse Vigero", 9500, false, L("Muscle clasico (2 plazas)", "Classic muscle (2-seat)"))
            };

            // Bohan: gama media — muscle cars, deportivos callejeros, sedanes de banda y primeros SUV ($10,500 - $28,000)
            fixerVehicleCatalog["Bohan"] = new List<VehicleCatalogItem> {
                new VehicleCatalogItem("uranus", "Vapid Uranus", 10500, false, L("Coupe turbo retro (2 plazas)", "Retro turbo coupe (2-seat)")),
                new VehicleCatalogItem("admiral", "Dundreary Admiral", 11500, false, L("Sedan amplio clasico (4 plazas)", "Full-size sedan (4-seat)")),
                new VehicleCatalogItem("chavos", "Dinka Chavos", 12500, false, L("Sedan callejero (4 plazas)", "Street sedan (4-seat)")),
                new VehicleCatalogItem("ruiner", "Imponte Ruiner", 13500, false, L("Muscle T-top (2 plazas)", "T-top muscle (2-seat)")),
                new VehicleCatalogItem("pcj", "Shitzu PCJ 600", 14500, true, L("Moto deportiva (2 plazas)", "Sport bike (2-seat)")),
                new VehicleCatalogItem("dukes", "Imponte Dukes", 15500, false, L("Muscle americano (2 plazas)", "American muscle (2-seat)")),
                new VehicleCatalogItem("rancher", "Declasse Rancher", 16500, false, L("4x4 robusto (2 plazas)", "Rugged 4x4 (2-seat)")),
                new VehicleCatalogItem("bobber", "Freeway Bobber", 17500, true, L("Moto chopper clasica (2 plazas)", "Classic chopper (2-seat)")),
                new VehicleCatalogItem("sabregt", "Declasse Sabre GT", 19000, false, L("Muscle V8 potente (2 plazas)", "Fast V8 muscle (2-seat)")),
                new VehicleCatalogItem("sentinel", "Ubermacht Sentinel", 20500, false, L("Coupe deportivo (2 plazas)", "Sport coupe (2-seat)")),
                new VehicleCatalogItem("schafter", "Benefactor Schafter", 22000, false, L("Sedan ejecutivo mafia (4 plazas)", "Executive 4-door (4-seat)")),
                new VehicleCatalogItem("landstalker", "Dundreary Landstalker", 24500, false, L("SUV familiar 4x4 (4 plazas)", "4x4 SUV (4-seat)")),
                new VehicleCatalogItem("sultan", "Karin Sultan", 28000, false, L("Sedan deportivo AWD (4 plazas)", "AWD sport sedan (4-seat)"))
            };

            // Algonquin: gama alta — ejecutivos, SUVs de lujo, deportivos europeos y Gran Turismo ($26,000 - $98,000)
            fixerVehicleCatalog["Algonquin"] = new List<VehicleCatalogItem> {
                new VehicleCatalogItem("oracle", "Ubermacht Oracle", 26000, false, L("Sedan ejecutivo deportivo (4 plazas)", "Sport executive sedan (4-seat)")),
                new VehicleCatalogItem("nrg900", "Shitzu NRG 900", 28000, true, L("Supermoto de carreras (2 plazas)", "Racing superbike (2-seat)")),
                new VehicleCatalogItem("feltzer", "Benefactor Feltzer", 31000, false, L("Roadster aleman (2 plazas)", "German roadster (2-seat)")),
                new VehicleCatalogItem("pmp600", "Schyster PMP 600", 34000, false, L("Sedan pesado de lujo (4 plazas)", "Heavy luxury sedan (4-seat)")),
                new VehicleCatalogItem("rebla", "Ubermacht Rebla", 36000, false, L("SUV urbano de lujo (4 plazas)", "Luxury urban SUV (4-seat)")),
                new VehicleCatalogItem("stretch", "Dundreary Stretch", 40000, false, L("Limusina ejecutiva (4 plazas)", "Executive limousine (4-seat)")),
                new VehicleCatalogItem("cavalcade", "Albany Cavalcade", 44000, false, L("SUV de lujo VIP (4 plazas)", "VIP luxury SUV (4-seat)")),
                new VehicleCatalogItem("huntley", "Vapid Huntley Sport", 48000, false, L("SUV deportivo 4x4 (4 plazas)", "Sport luxury SUV (4-seat)")),
                new VehicleCatalogItem("coquette", "Invetero Coquette", 54000, false, L("Deportivo V8 (2 plazas)", "V8 sports car (2-seat)")),
                new VehicleCatalogItem("comet", "Pfister Comet", 66000, false, L("Deportivo aleman (2 plazas)", "German sports car (2-seat)")),
                new VehicleCatalogItem("banshee", "Bravado Banshee", 78000, false, L("Super coupe V10 (2 plazas)", "V10 super coupe (2-seat)")),
                new VehicleCatalogItem("cognoscenti", "Enus Cognoscenti", 88000, false, L("Berlina presidencial (4 plazas)", "Presidential saloon (4-seat)")),
                new VehicleCatalogItem("supergt", "Dewbauchee SuperGT", 98000, false, L("Gran Turismo britanico (2 plazas)", "British Grand Tourer (2-seat)"))
            };

            // Alderney: endgame — choppers, rally turbo, tacticos y superdeportivos elite ($32,000 - $135,000)
            fixerVehicleCatalog["Alderney"] = new List<VehicleCatalogItem> {
                new VehicleCatalogItem("zombieb", "Western Zombie", 32000, true, L("Chopper personalizada (2 plazas)", "Custom chopper (2-seat)")),
                new VehicleCatalogItem("hellfury", "Western Hellfury", 35000, true, L("Moto custom de banda (2 plazas)", "Gang custom bike (2-seat)")),
                new VehicleCatalogItem("pres", "Albany Presidente", 38000, false, L("Sedan deportivo mafia (4 plazas)", "Mafia sport sedan (4-seat)")),
                new VehicleCatalogItem("stalion", "Classique Stallion", 40000, false, L("Muscle clasico restaurado (2 plazas)", "Restored classic muscle (2-seat)")),
                new VehicleCatalogItem("sultanrs", "Karin Sultan RS", 46000, false, L("Rally turbo competicion (2 plazas)", "Turbo rally car (2-seat)")),
                new VehicleCatalogItem("fxt", "Albany Cavalcade FXT", 52000, false, L("Pick-up SUV de lujo (4 plazas)", "Luxury SUT pickup (4-seat)")),
                new VehicleCatalogItem("patriot", "Mammoth Patriot", 58000, false, L("Todoterreno tactico (4 plazas)", "Tactical 4x4 SUV (4-seat)")),
                new VehicleCatalogItem("comet", "Pfister Comet", 66000, false, L("Deportivo aleman (2 plazas)", "German sports car (2-seat)")),
                new VehicleCatalogItem("banshee", "Bravado Banshee", 78000, false, L("Super coupe V10 (2 plazas)", "V10 super coupe (2-seat)")),
                new VehicleCatalogItem("cognoscenti", "Enus Cognoscenti", 88000, false, L("Berlina presidencial (4 plazas)", "Presidential saloon (4-seat)")),
                new VehicleCatalogItem("supergt", "Dewbauchee SuperGT", 98000, false, L("Gran Turismo britanico (2 plazas)", "British Grand Tourer (2-seat)")),
                new VehicleCatalogItem("turismo", "Grotti Turismo", 115000, false, L("Superdeportivo italiano (2 plazas)", "Italian supercar (2-seat)")),
                new VehicleCatalogItem("infernus", "Pegassi Infernus", 135000, false, L("Hiperdeportivo V12 (2 plazas)", "V12 hypercar (2-seat)"))
            };
        }

        private void LoadHandlingValuesFromGameData() {
            handlingValuesByModel.Clear();
            try {
                string handlingPath = Path.Combine(Game.InstallFolder, "common\\data\\handling.dat");
                string vehIdePath = Path.Combine(Game.InstallFolder, "common\\data\\vehicles.ide");

                Dictionary<string, int> byHandlingId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                if (File.Exists(handlingPath)) {
                    string[] lines = File.ReadAllLines(handlingPath);
                    for (int i = 0; i < lines.Length; i++) {
                        string line = lines[i].Trim();
                        if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("!") || line.StartsWith("$") || line.StartsWith("%")) continue;
                        string[] p = line.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        if (p.Length < 34) continue;
                        int val;
                        if (int.TryParse(p[33], out val) && val > 0) {
                            byHandlingId[p[0].Trim()] = val;
                            handlingValuesByModel[p[0].Trim()] = val;
                        }
                    }
                }

                if (File.Exists(vehIdePath)) {
                    string[] lines = File.ReadAllLines(vehIdePath);
                    for (int i = 0; i < lines.Length; i++) {
                        string line = lines[i].Trim();
                        if (line.Length == 0 || line.StartsWith("#") || line == "cars" || line == "end") continue;
                        string[] p = line.Split(',');
                        if (p.Length < 4) continue;
                        string modelName = p[0].Trim();
                        string handlingId = p[3].Trim();
                        int val;
                        if (byHandlingId.TryGetValue(handlingId, out val) && val > 0) {
                            handlingValuesByModel[modelName] = val;
                        }
                    }
                }
            } catch { }
        }

        private int GetVehicleMarketValue(Vehicle veh, int knownBaseValue) {
            if (knownBaseValue > 0) return knownBaseValue;
            if (Exists(veh)) {
                try {
                    string name = SafeTrim(veh.Name);
                    int val;
                    if (name.Length > 0 && handlingValuesByModel.TryGetValue(name, out val) && val > 0) {
                        return val;
                    }
                } catch { }
            }
            return 20000;
        }

        private float GetVehicleDamageRatio(Vehicle veh) {
            if (!Exists(veh)) return 1.0f;
            float engineDmg = 0.0f;
            float bodyDmg = 0.0f;
            float tireDmg = 0.0f;
            try {
                float eh = veh.EngineHealth;
                if (eh < 0.0f) eh = 0.0f;
                if (eh > 1000.0f) eh = 1000.0f;
                engineDmg = 1.0f - (eh / 1000.0f);
            } catch { }
            try {
                float bh = veh.Health;
                if (bh < 0.0f) bh = 0.0f;
                if (bh > 1000.0f) bh = 1000.0f;
                bodyDmg = 1.0f - (bh / 1000.0f);
            } catch { }
            try {
                VehicleWheel[] wheels = new VehicleWheel[] { VehicleWheel.FrontLeft, VehicleWheel.FrontRight, VehicleWheel.RearLeft, VehicleWheel.RearRight };
                for (int i = 0; i < wheels.Length; i++) {
                    if (veh.IsTireBurst(wheels[i])) tireDmg += 0.08f;
                }
            } catch { }

            float combined = Math.Max(engineDmg, bodyDmg * 0.85f) + tireDmg;
            if (combined < 0.0f) combined = 0.0f;
            if (combined > 1.0f) combined = 1.0f;
            return combined;
        }

        private int CalculateVehicleRepairCost(Vehicle veh, int knownBaseValue, bool isDestroyed) {
            int baseVal = GetVehicleMarketValue(veh, knownBaseValue);
            if (isDestroyed) {
                return Math.Max(150, (int)Math.Round(baseVal * (destroyedRecoveryPct / 100.0)));
            }
            float dmg = GetVehicleDamageRatio(veh);
            if (dmg < 0.02f) return 0;
            int raw = (int)Math.Round(baseVal * (0.012 + 0.068 * dmg));
            int maxCap = Math.Max(150, (int)Math.Round(baseVal * 0.09));
            int minFee = Math.Min(120, Math.Max(50, (int)Math.Round(baseVal * 0.03)));
            return ClampInt(raw, minFee, maxCap);
        }

        private bool CanDoMechanic(GuardContact c) {
            return c != null && c.Tier == GuardTier.Mechanic;
        }

        private bool IsGuardAvailableMechanic(GuardEntry g) {
            return IsGuardAvailable(g) && CanDoMechanic(g.Contact);
        }

        private bool IsGuardRepairing(GuardEntry g) {
            return g != null && repairStage != RepairStage.None && !repairIsExternal && repairGuard == g;
        }

        private GuardEntry FindActiveMechanicGuard(bool requireKits) {
            GuardEntry sel = GetSelectedGuard();
            if (IsGuardAvailableMechanic(sel) && (!requireKits || sel.Contact.RepairKits > 0)) {
                return sel;
            }
            GuardEntry best = null;
            float bestDist = 9999f;
            Vector3 pPos = Vector3.Zero;
            try { pPos = Player.Character.Position; } catch { }
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailableMechanic(g)) continue;
                if (requireKits && g.Contact.RepairKits <= 0) continue;
                float d = 0f;
                try { d = g.Ped.Position.DistanceTo(pPos); } catch { }
                if (d < bestDist) {
                    bestDist = d;
                    best = g;
                }
            }
            return best;
        }

        private Vehicle GetPlayerTargetVehicleForRepair() {
            try {
                if (Player.Character.isInVehicle()) {
                    Vehicle cv = Player.Character.CurrentVehicle;
                    if (Exists(cv)) return cv;
                }
            } catch { }

            try {
                Vector3 pPos = Player.Character.Position;
                if (Exists(activePersonalVehicle) && activePersonalVehicle.Position.DistanceTo(pPos) <= 5.5f) {
                    return activePersonalVehicle;
                }
                Vehicle near = World.GetClosestVehicle(pPos, 4.5f);
                if (Exists(near)) return near;
            } catch { }
            return null;
        }

        private bool IsBikeVehicle(Vehicle v) {
            if (!Exists(v)) return false;
            try { return v.Model.isBike; } catch { }
            return false;
        }

        private void ApplyPersonalVehicleColors(Vehicle v, PersonalVehicleData data) {
            if (!Exists(v) || data == null) return;
            try {
                int c1 = data.Color1Index;
                int c2 = data.Color2Index;
                int spec = data.SpecularIndex;
                GTA.Native.Function.Call("CHANGE_CAR_COLOUR", v, c1, c2);
                GTA.Native.Function.Call("SET_EXTRA_CAR_COLOURS", v, spec, c2);
            } catch { }
        }

        private void EnsurePersonalVehicleBlip(Vehicle v) {
            if (!Exists(v)) {
                SafeDeleteBlip(personalVehicleBlip);
                personalVehicleBlip = null;
                return;
            }
            bool playerInside = false;
            try { playerInside = Player.Character.isInVehicle(v); } catch { }
            if (playerInside) {
                // Mientras Niko conduce su propio coche, ocultar el blip para no tapar la flecha del jugador (estilo GTA V).
                if (personalVehicleBlip != null) {
                    SafeDeleteBlip(personalVehicleBlip);
                    personalVehicleBlip = null;
                }
                return;
            }
            try {
                Vector3 vPos = v.Position;
                if (personalVehicleBlip != null && personalVehicleBlip.Exists()) {
                    if (personalVehicleBlip.Position.DistanceTo(vPos) > 3.0f) {
                        personalVehicleBlip.Position = vPos;
                    }
                    return;
                }
                // Usar Blip.AddBlip (ADD_BLIP_FOR_COORD) igual que los Reclutadores para garantizar que GTA IV dibuje el sprite Building_Garage.
                personalVehicleBlip = Blip.AddBlip(vPos);
                if (personalVehicleBlip != null && personalVehicleBlip.Exists()) {
                    personalVehicleBlip.Icon = BlipIcon.Building_Garage;
                    personalVehicleBlip.Display = BlipDisplay.ArrowAndMap;
                    personalVehicleBlip.ShowOnlyWhenNear = false;
                    personalVehicleBlip.Friendly = true;
                    string label = string.IsNullOrEmpty(personalVehicle.DisplayName) ? L("Mi Vehiculo", "My Vehicle") : personalVehicle.DisplayName;
                    SafeSetBlipName(personalVehicleBlip, label);
                }
            } catch { }
        }

        private void CleanupPersonalVehicleTransientEntities() {
            CancelMechanicRepair();
            if (activeVehicleDelivery != null) {
                SafeDeleteBlip(activeVehicleDelivery.Blip);
                if (activeVehicleDelivery.IsExternalMechanic) SafeDeletePed(activeVehicleDelivery.Driver);
                else if (Exists(activeVehicleDelivery.Driver) && !IsGuardActive(activeVehicleDelivery.Driver)) SafeDeletePed(activeVehicleDelivery.Driver);
                try { if (Exists(activeVehicleDelivery.Vehicle)) activeVehicleDelivery.Vehicle.Delete(); } catch { }
                activeVehicleDelivery = null;
            }
            SafeDeleteBlip(personalVehicleBlip);
            personalVehicleBlip = null;
            activePersonalVehicle = null;
        }

        private void CycleSelectedVehicleColor(int delta) {
            if (vehicleColorPalette.Count == 0) return;
            selectedVehicleColorIndex = (selectedVehicleColorIndex + delta) % vehicleColorPalette.Count;
            if (selectedVehicleColorIndex < 0) selectedVehicleColorIndex += vehicleColorPalette.Count;
            confirmPendingIndex = -1;
            RefreshMenuEntryInfo();
        }

        private VehicleColorOption GetSelectedVehicleColor() {
            if (vehicleColorPalette.Count == 0) return new VehicleColorOption("Negro", "Black", ColorIndex.Black);
            if (selectedVehicleColorIndex < 0 || selectedVehicleColorIndex >= vehicleColorPalette.Count) selectedVehicleColorIndex = 0;
            return vehicleColorPalette[selectedVehicleColorIndex];
        }

        private int GetPersonalVehicleTradeInValue() {
            if (personalVehicle == null || !personalVehicle.HasVehicle || personalVehicle.BaseValue <= 0) return 0;
            int pct = personalVehicle.IsDestroyed ? Math.Max(15, vehicleTradeInPct / 2) : vehicleTradeInPct;
            return (int)Math.Round(personalVehicle.BaseValue * (pct / 100.0));
        }

        private void BuyPersonalVehicleFromRecruiter(FixerZone zone, VehicleCatalogItem item) {
            if (item == null) return;
            if (activeVehicleDelivery != null) {
                ShowMessage(L("Ya hay una entrega de vehiculo en camino.", "A vehicle delivery is already on the way."), 2600);
                return;
            }

            int tradeIn = GetPersonalVehicleTradeInValue();
            int netCost = Math.Max(0, item.BasePrice - tradeIn);
            if (!CanAfford(netCost)) return;

            Player.Money -= netCost;

            bool hadPrevUnloadedParked = (personalVehicle != null && personalVehicle.HasVehicle && !personalVehicle.IsDestroyed
                && personalVehicle.HasLastParkedPos && !Exists(activePersonalVehicle));
            string prevModelName = hadPrevUnloadedParked ? personalVehicle.ModelName : "";
            int prevColor1 = hadPrevUnloadedParked ? personalVehicle.Color1Index : -1;
            float prevParkX = hadPrevUnloadedParked ? personalVehicle.LastParkedX : 0.0f;
            float prevParkY = hadPrevUnloadedParked ? personalVehicle.LastParkedY : 0.0f;
            float prevParkZ = hadPrevUnloadedParked ? personalVehicle.LastParkedZ : 0.0f;

            // Eliminar instancia fisica anterior si existia (regla de vehiculo unico).
            SafeDeleteBlip(personalVehicleBlip);
            personalVehicleBlip = null;
            if (Exists(activePersonalVehicle)) {
                try {
                    if (!Player.Character.isInVehicle(activePersonalVehicle)) {
                        activePersonalVehicle.isRequiredForMission = false;
                        activePersonalVehicle.Delete();
                    } else {
                        activePersonalVehicle.isRequiredForMission = false;
                        activePersonalVehicle.NoLongerNeeded();
                    }
                } catch { }
            }
            activePersonalVehicle = null;

            VehicleColorOption col = GetSelectedVehicleColor();
            personalVehicle = new PersonalVehicleData();
            personalVehicle.HasVehicle = true;
            personalVehicle.ModelName = item.ModelName;
            personalVehicle.DisplayName = item.DisplayName;
            personalVehicle.BaseValue = item.BasePrice;
            personalVehicle.Color1Index = col.Color.Index;
            personalVehicle.Color2Index = col.Color.Index;
            personalVehicle.SpecularIndex = col.Color.Index;
            personalVehicle.IsBike = item.IsBike;
            personalVehicle.IsDestroyed = false;
            personalVehicle.EngineHealth = 1000.0f;
            personalVehicle.BodyHealth = 1000;
            if (hadPrevUnloadedParked && !string.IsNullOrEmpty(prevModelName)) {
                personalVehicle.PendingDuplicateCleanup = true;
                personalVehicle.CleanupModelName = prevModelName;
                personalVehicle.CleanupColor1Index = prevColor1;
                personalVehicle.CleanupPosX = prevParkX;
                personalVehicle.CleanupPosY = prevParkY;
                personalVehicle.CleanupPosZ = prevParkZ;
            }

            CloseMenu();

            try {
                if (zone != null && Exists(zone.FixerPed) && !zone.FixerPed.isDead) {
                    zone.FixerPed.Task.ClearAll();
                    zone.FixerPed.Task.UseMobilePhone(2500);
                }
            } catch { }

            RecruiterSpeak(zone, L("Trato hecho! Ahora mismo te traen tu " + item.DisplayName + ".", "Deal! Sending your " + item.DisplayName + " right over."), "GENERIC_YES");
            string tradeNote = (tradeIn > 0) ? (L(" (intercambio -$", " (trade-in -$") + tradeIn + ")") : "";
            ShowMessage(L("Comprado: ", "Purchased: ") + item.DisplayName + " (-$" + netCost + ")" + tradeNote, 3600);

            RequestPersonalVehicleDelivery(true);
        }

        private GuardContact FindBestDeliveryContact() {
            GuardContact fallback = null;
            for (int i = 0; i < roster.Count; i++) {
                GuardContact c = roster[i];
                if (c == null || IsContactActive(c) || IsIncapacitated(c) || pendingCallContacts.Contains(c) || recruiterCallingContacts.Contains(c)) continue;
                if (CanDoMechanic(c)) return c;
                if (fallback == null) fallback = c;
            }
            return fallback;
        }

        private void RequestPersonalVehicleDelivery(bool fromPurchase) {
            if (personalVehicle == null || !personalVehicle.HasVehicle) {
                ShowMessage(L("No tienes vehiculo personal. Compra uno en cualquier Reclutador.", "You don't own a personal vehicle. Buy one from any Recruiter."), 3200);
                return;
            }
            if (personalVehicle.IsDestroyed) {
                int recCost = CalculateVehicleRepairCost(null, personalVehicle.BaseValue, true);
                ShowMessage(L("Tu " + personalVehicle.DisplayName + " esta DESTRUIDO! Recuperalo por $" + recCost + " en F10 > Vehiculos.", "Your " + personalVehicle.DisplayName + " is DESTROYED! Recover it for $" + recCost + " in F10 > Vehicles."), 3800);
                return;
            }
            if (activeVehicleDelivery != null) {
                ShowMessage(L("Tu " + personalVehicle.DisplayName + " ya viene en camino.", "Your " + personalVehicle.DisplayName + " is already on the way."), 2600);
                return;
            }

            Vector3 playerPos = Vector3.Zero;
            try { playerPos = Player.Character.Position; } catch { return; }

            // Antes de spawnear una entrega nueva, verificar si el coche guardado por GTA IV ya esta aparcado cerca (evita duplicados en pisos francos).
            if (!fromPurchase && !Exists(activePersonalVehicle)) {
                TryAdoptSavedPersonalVehicle(playerPos, 85.0f);
            }

            if (!fromPurchase && Exists(activePersonalVehicle)) {
                float d = 999f;
                try { d = activePersonalVehicle.Position.DistanceTo(playerPos); } catch { }
                if (d <= 65.0f && activePersonalVehicle.isAlive && activePersonalVehicle.isDriveable) {
                    EnsurePersonalVehicleBlip(activePersonalVehicle);
                    ShowMessage(L("Tu " + personalVehicle.DisplayName + " ya esta cerca (" + (int)d + "m). Marcado en el mapa.", "Your " + personalVehicle.DisplayName + " is already nearby (" + (int)d + "m). Marked on map."), 3000);
                    return;
                }
                // Si estaba abandonado lejos y Niko no va dentro, limpiar instancia previa antes de traerlo.
                try {
                    if (!Player.Character.isInVehicle(activePersonalVehicle)) {
                        SafeDeleteBlip(personalVehicleBlip);
                        personalVehicleBlip = null;
                        activePersonalVehicle.isRequiredForMission = false;
                        activePersonalVehicle.Delete();
                        activePersonalVehicle = null;
                    }
                } catch { }
            } else if (!fromPurchase && personalVehicle.HasLastParkedPos) {
                // Si el jugador pide su coche desde lejos tras recargar partida, limpiar la posicion aparcada anterior
                // y programar limpieza de cualquier copia vieja en la plaza del piso franco para evitar duplicados.
                personalVehicle.PendingDuplicateCleanup = true;
                personalVehicle.CleanupModelName = personalVehicle.ModelName;
                personalVehicle.CleanupColor1Index = personalVehicle.Color1Index;
                personalVehicle.CleanupPosX = personalVehicle.LastParkedX;
                personalVehicle.CleanupPosY = personalVehicle.LastParkedY;
                personalVehicle.CleanupPosZ = personalVehicle.LastParkedZ;
                personalVehicle.HasLastParkedPos = false;
            }

            Vector3 spawnPos;
            float spawnHeading;
            if (!TryFindOpenRoadNodeFacingTarget(playerPos, 35.0f, 95.0f, true, playerPos, out spawnPos, out spawnHeading)) {
                spawnPos = World.GetNextPositionOnStreet(playerPos.Around(40.0f));
                spawnHeading = ComputeHeadingFromDelta(playerPos.X - spawnPos.X, playerPos.Y - spawnPos.Y);
                if (spawnHeading < 0.0f) spawnHeading += 360.0f;
            }
            if (spawnPos == Vector3.Zero) {
                ShowMessage(L("No se encontro una calle despejada cercana para entregar tu vehiculo.", "No clear street found nearby to deliver your vehicle."), 3000);
                return;
            }

            Model vehModel = new Model(personalVehicle.ModelName);
            if (!vehModel.isValid) {
                ShowMessage(L("Modelo de vehiculo invalido: ", "Invalid vehicle model: ") + personalVehicle.ModelName, 3000);
                return;
            }

            Vehicle veh = null;
            Ped driver = null;
            try {
                veh = World.CreateVehicle(vehModel, spawnPos);
                if (!Exists(veh)) {
                    ShowMessage(L("No se pudo crear tu vehiculo en este momento. Intenta de nuevo.", "Could not spawn your vehicle right now. Try again."), 2800);
                    return;
                }
                veh.isRequiredForMission = true;
                veh.PreviouslyOwnedByPlayer = true;
                veh.Heading = spawnHeading;
                try { GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", veh); } catch { }
                ApplyPersonalVehicleColors(veh, personalVehicle);
                try {
                    veh.EngineHealth = ClampFloat(personalVehicle.EngineHealth, 350.0f, 1000.0f);
                    veh.Health = ClampInt(personalVehicle.BodyHealth, 350, 1000);
                } catch { }

                // Regla automatica: si hay hueco en equipo y contacto libre (priorizando Mecanico), lo trae y se une; si no, Mecanico externo.
                GuardContact chosenContact = (GetRemainingGuardSlots() > 0) ? FindBestDeliveryContact() : null;
                bool isExternal = (chosenContact == null);

                if (!isExternal) {
                    Model pm = new Model(chosenContact.ModelHash);
                    driver = SpawnPedWithFallback(pm, spawnPos.Around(2.0f));
                } else {
                    Model mechModel = new Model("M_Y_Mechanic_02");
                    if (!mechModel.isValid) mechModel = new Model("M_M_Factory_01");
                    driver = SpawnPedWithFallback(mechModel, spawnPos.Around(2.0f));
                }

                if (!Exists(driver)) {
                    try { veh.Delete(); } catch { }
                    return;
                }

                driver.isRequiredForMission = true;
                driver.BlockPermanentEvents = true;
                driver.RelationshipGroup = RelationshipGroup.Player;
                driver.WarpIntoVehicle(veh, VehicleSeat.Driver);

                Vector3 dropPos;
                float dropHeading;
                if (!TryFindOpenRoadNode(playerPos, 0.0f, 38.0f, false, out dropPos, out dropHeading)) {
                    dropPos = World.GetNextPositionOnStreet(playerPos);
                    if (dropPos == Vector3.Zero || dropPos.DistanceTo(playerPos) > 45.0f) dropPos = playerPos;
                }

                try {
                    GTA.Native.Function.Call(
                        "TASK_CAR_MISSION_COORS_TARGET_NOT_AGAINST_TRAFFIC",
                        driver, veh, dropPos.X, dropPos.Y, dropPos.Z, 4, 24.0f, 2, 7, 10);
                } catch {
                    try { driver.Task.DriveTo(veh, dropPos, 24.0f, true); } catch { }
                }

                PersonalVehicleDelivery del = new PersonalVehicleDelivery();
                del.Vehicle = veh;
                del.Driver = driver;
                del.DriverContact = chosenContact;
                del.IsExternalMechanic = isExternal;
                del.TargetPos = dropPos;
                del.LastPos = spawnPos;
                del.ElapsedMs = 0.0;
                del.StuckMs = 0.0;
                try {
                    del.Blip = veh.AttachBlip();
                    if (del.Blip != null && del.Blip.Exists()) {
                        del.Blip.Icon = BlipIcon.Building_Garage;
                        del.Blip.Friendly = true;
                        SafeSetBlipName(del.Blip, personalVehicle.DisplayName);
                    }
                } catch { }

                activeVehicleDelivery = del;

                if (!isExternal) {
                    ShowMessage(chosenContact.Name + " (" + chosenContact.RoleName + ")" + L(" te trae tu " + personalVehicle.DisplayName + " y se unira al equipo...", " is bringing your " + personalVehicle.DisplayName + " and joining your squad..."), 4000);
                } else {
                    ShowMessage(L("El Mecanico externo te trae tu " + personalVehicle.DisplayName + " (equipo lleno / sin contactos libres)...", "External Mechanic is delivering your " + personalVehicle.DisplayName + "..."), 3800);
                }
            } catch {
                SafeDeletePed(driver);
                try { if (Exists(veh)) veh.Delete(); } catch { }
            }
        }

        private void UpdatePersonalVehicleDelivery(double deltaMs) {
            if (activeVehicleDelivery == null) return;
            PersonalVehicleDelivery d = activeVehicleDelivery;
            d.ElapsedMs += deltaMs;

            if (!Exists(d.Vehicle) || !d.Vehicle.isAlive) {
                SafeDeleteBlip(d.Blip);
                if (Exists(d.Driver)) {
                    try { d.Driver.isRequiredForMission = false; d.Driver.NoLongerNeeded(); } catch { }
                }
                activeVehicleDelivery = null;
                ShowMessage(L("La entrega de tu vehiculo se cancelo.", "Your vehicle delivery was canceled."), 2600);
                return;
            }

            Vector3 pPos = Vector3.Zero;
            Vector3 vPos = Vector3.Zero;
            try {
                pPos = Player.Character.Position;
                vPos = d.Vehicle.Position;
            } catch { return; }

            if (!d.Arrived) {
                float distToTarget = vPos.DistanceTo(d.TargetPos);
                float distToPlayer = vPos.DistanceTo(pPos);
                float moved = vPos.DistanceTo(d.LastPos);
                d.LastPos = vPos;

                if (moved < 0.35f) d.StuckMs += deltaMs;
                else d.StuckMs = 0.0;

                // Desaceleracion suave al acercarse para no pasarse de largo.
                if (distToTarget < 24.0f && Exists(d.Driver)) {
                    try { GTA.Native.Function.Call("SET_DRIVE_TASK_CRUISE_SPEED", d.Driver, 8.0f); } catch { }
                }

                // Fallback limpio si el coche se queda atascado lejos en el trafico.
                if (d.StuckMs >= 6500.0 && distToPlayer > 22.0f) {
                    Vector3 nearStreet;
                    float nearH;
                    if (TryFindOpenRoadNode(pPos, 10.0f, 26.0f, true, out nearStreet, out nearH)) {
                        try {
                            d.Vehicle.Position = nearStreet;
                            d.Vehicle.Heading = nearH;
                            GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", d.Vehicle);
                            d.StuckMs = 0.0;
                            vPos = nearStreet;
                            distToPlayer = vPos.DistanceTo(pPos);
                            distToTarget = 0f;
                        } catch { }
                    }
                }

                bool reached = (distToTarget <= 12.5f) || (distToPlayer <= 14.0f) || (d.ElapsedMs >= 26000.0);
                if (reached) {
                    d.Arrived = true;
                    d.ElapsedMs = 0.0;
                    if (!d.HornSounded) {
                        d.HornSounded = true;
                        try { d.Vehicle.SoundHorn(450); } catch { }
                    }
                    if (Exists(d.Driver)) {
                        try {
                            d.Driver.Task.ClearAll();
                            d.Driver.Task.LeaveVehicle(d.Vehicle, true);
                        } catch { }
                    }
                }
                return;
            }

            // Esperar a que el conductor salga del coche (o 2.5s max) para completar la entrega.
            bool stillInCar = false;
            try { stillInCar = Exists(d.Driver) && d.Driver.isInVehicle(d.Vehicle); } catch { }
            if (stillInCar && d.ElapsedMs < 2500.0) return;

            FinishPersonalVehicleDelivery(d);
        }

        private void FinishPersonalVehicleDelivery(PersonalVehicleDelivery d) {
            SafeDeleteBlip(d.Blip);
            activeVehicleDelivery = null;

            activePersonalVehicle = d.Vehicle;
            try {
                activePersonalVehicle.isRequiredForMission = true;
                activePersonalVehicle.PreviouslyOwnedByPlayer = true;
                activePersonalVehicle.DoorLock = DoorLock.None;
            } catch { }
            EnsurePersonalVehicleBlip(activePersonalVehicle);

            if (Exists(d.Driver) && !d.Driver.isDead) {
                if (!d.IsExternalMechanic && d.DriverContact != null && GetRemainingGuardSlots() > 0 && !IsContactActive(d.DriverContact)) {
                    GiveGuardArsenal(d.Driver, d.DriverContact, true);
                    GuardEntry ge = ActivateGuardPed(d.Driver, d.DriverContact, false);
                    if (ge != null) {
                        try {
                            ge.Ped.BlockPermanentEvents = false;
                            EnsureGuardInPlayerGroup(ge, 6);
                        } catch { }
                        ApplyTacticToGuard(ge, currentTactic);
                        GuardBanter(ge, PickBanter(BanterVehicleDeliveryLines), "GENERIC_HI");
                        ShowMessage(d.DriverContact.Name + L(" entrego tu " + personalVehicle.DisplayName + " y se unio al equipo.", " delivered your " + personalVehicle.DisplayName + " and joined the squad."), 3800);
                    }
                } else {
                    try {
                        d.Driver.isRequiredForMission = false;
                        d.Driver.BlockPermanentEvents = false;
                        d.Driver.Task.ClearAll();
                        d.Driver.Task.WanderAround();
                        d.Driver.SayAmbientSpeech("GENERIC_BYE");
                        d.Driver.NoLongerNeeded();
                    } catch { }
                    ShowMessage(L("Tu " + personalVehicle.DisplayName + " fue entregado por el Mecanico.", "Your " + personalVehicle.DisplayName + " was delivered by the Mechanic."), 3400);
                }
            }
        }

        private bool IsSameVehicle(Vehicle a, Vehicle b) {
            if (a == null || b == null) return false;
            try { if (object.ReferenceEquals(a, b)) return true; } catch { }
            try { if (a.Equals(b)) return true; } catch { }
            try {
                int ha = a.GetHashCode();
                int hb = b.GetHashCode();
                if (ha != 0 && hb != 0 && ha == hb) return true;
            } catch { }
            return false;
        }

        private bool DoesVehicleMatchPersonalRecord(Vehicle v, string modelName, int expectedColor1, bool requireColorMatch) {
            if (!Exists(v) || string.IsNullOrEmpty(modelName)) return false;
            try { if (!v.isAlive) return false; } catch { return false; }
            if (IsSameVehicle(v, activePersonalVehicle)) return false;
            if (IsSameVehicle(v, repairTargetVehicle)) return false;
            if (activeVehicleDelivery != null && IsSameVehicle(v, activeVehicleDelivery.Vehicle)) return false;
            if (activeContract != null) {
                if (IsSameVehicle(v, activeContract.TargetVehicle) || IsSameVehicle(v, activeContract.EscortVehicle)) return false;
                for (int i = 0; i < activeContract.PropVehicles.Count; i++) {
                    if (IsSameVehicle(v, activeContract.PropVehicles[i])) return false;
                }
                for (int i = 0; i < activeContract.PursuitVehicles.Count; i++) {
                    if (IsSameVehicle(v, activeContract.PursuitVehicles[i])) return false;
                }
                for (int i = 0; i < activeContract.ConvoyEscortVehicles.Count; i++) {
                    if (IsSameVehicle(v, activeContract.ConvoyEscortVehicles[i])) return false;
                }
            }
            for (int i = 0; i < activeGuards.Count; i++) {
                if (IsSameVehicle(v, activeGuards[i].EscortVehicle)) return false;
            }

            try {
                Model targetModel = new Model(modelName);
                if (!targetModel.isValid || v.Model != targetModel) return false;
            } catch { return false; }

            // Nunca tocar ni adoptar un coche que este conduciendo un NPC de trafico.
            try {
                Ped drv = v.GetPedOnSeat(VehicleSeat.Driver);
                if (Exists(drv) && drv != Player.Character) return false;
            } catch { }

            if (requireColorMatch && expectedColor1 >= 0) {
                try {
                    int c1 = v.Color.Index;
                    if (c1 >= 0 && c1 != expectedColor1) return false;
                } catch { }
            }
            return true;
        }

        private bool TryAdoptSavedPersonalVehicle(Vector3 playerPos, float maxSearchRadius) {
            if (personalVehicle == null || !personalVehicle.HasVehicle || personalVehicle.IsDestroyed) return false;
            if (activeVehicleDelivery != null || Exists(activePersonalVehicle)) return false;

            Vehicle best = null;
            float bestDist = 9999f;

            // 1) Busqueda precisa en la ultima posicion guardada (plaza de aparcamiento del piso franco).
            if (personalVehicle.HasLastParkedPos) {
                Vector3 savedPos = new Vector3(personalVehicle.LastParkedX, personalVehicle.LastParkedY, personalVehicle.LastParkedZ);
                if (playerPos.DistanceTo(savedPos) <= Math.Max(maxSearchRadius, 85.0f)) {
                    try {
                        Vehicle[] nearSaved = World.GetVehicles(savedPos, 18.0f);
                        if (nearSaved != null) {
                            for (int i = 0; i < nearSaved.Length; i++) {
                                Vehicle cand = nearSaved[i];
                                if (!DoesVehicleMatchPersonalRecord(cand, personalVehicle.ModelName, personalVehicle.Color1Index, true)) continue;
                                float d = cand.Position.DistanceTo(savedPos);
                                if (d < bestDist) {
                                    bestDist = d;
                                    best = cand;
                                }
                            }
                        }
                    } catch { }
                }
            }

            // 2) Respaldo para partidas antiguas (sin LastParkedPos aun): si Niko se sube a su coche aparcado del mismo modelo y color.
            if (!Exists(best) && !personalVehicle.HasLastParkedPos) {
                try {
                    if (Player.Character.isInVehicle()) {
                        Vehicle cur = Player.Character.CurrentVehicle;
                        if (DoesVehicleMatchPersonalRecord(cur, personalVehicle.ModelName, personalVehicle.Color1Index, true)) {
                            best = cur;
                        }
                    }
                } catch { }
            }

            if (!Exists(best)) return false;

            activePersonalVehicle = best;
            try {
                activePersonalVehicle.isRequiredForMission = true;
                activePersonalVehicle.PreviouslyOwnedByPlayer = true;
                activePersonalVehicle.DoorLock = DoorLock.None;
                Vector3 bp = activePersonalVehicle.Position;
                personalVehicle.HasLastParkedPos = true;
                personalVehicle.LastParkedX = bp.X;
                personalVehicle.LastParkedY = bp.Y;
                personalVehicle.LastParkedZ = bp.Z;
            } catch { }
            personalVehicle.PendingDuplicateCleanup = false;
            EnsurePersonalVehicleBlip(activePersonalVehicle);
            return true;
        }

        private void TryCleanupPendingParkedDuplicate(Vector3 playerPos) {
            if (personalVehicle == null || !personalVehicle.PendingDuplicateCleanup) return;
            if (repairStage != RepairStage.None) return;
            if (string.IsNullOrEmpty(personalVehicle.CleanupModelName)) {
                personalVehicle.PendingDuplicateCleanup = false;
                return;
            }

            Vector3 cleanPos = new Vector3(personalVehicle.CleanupPosX, personalVehicle.CleanupPosY, personalVehicle.CleanupPosZ);
            float distToSpot = playerPos.DistanceTo(cleanPos);
            if (distToSpot > 60.0f) return;

            bool deletedAny = false;
            try {
                Vehicle[] nearSpot = World.GetVehicles(cleanPos, 16.0f);
                if (nearSpot != null) {
                    for (int i = 0; i < nearSpot.Length; i++) {
                        Vehicle cand = nearSpot[i];
                        if (!DoesVehicleMatchPersonalRecord(cand, personalVehicle.CleanupModelName, personalVehicle.CleanupColor1Index, true)) continue;
                        bool playerInCand = false;
                        try { playerInCand = Player.Character.isInVehicle(cand); } catch { }
                        if (playerInCand) continue;
                        try {
                            cand.isRequiredForMission = false;
                            cand.Delete();
                            deletedAny = true;
                        } catch { }
                    }
                }
            } catch { }

            // Si ya borramos la copia vieja o ya estamos encima de la plaza (<= 22m) y no habia ningun duplicado, limpiar bandera.
            if (deletedAny || distToSpot <= 22.0f) {
                personalVehicle.PendingDuplicateCleanup = false;
            }
        }

        private bool TryRestoreParkedPersonalVehicle(Vector3 playerPos) {
            if (personalVehicle == null || !personalVehicle.HasVehicle || personalVehicle.IsDestroyed || !personalVehicle.HasLastParkedPos) return false;
            if (activeVehicleDelivery != null || Exists(activePersonalVehicle)) return false;

            Vector3 savedPos = new Vector3(personalVehicle.LastParkedX, personalVehicle.LastParkedY, personalVehicle.LastParkedZ);
            if (playerPos.DistanceTo(savedPos) > 75.0f) return false;

            // Verificar que el suelo en el aparcamiento ya tenga colision cargada.
            float gz = -999.0f;
            try { gz = World.GetGroundZ(new Vector3(savedPos.X, savedPos.Y, savedPos.Z + 2.0f)); } catch { }
            if (gz <= -50.0f) return false;

            Vector3 spawnPos = new Vector3(savedPos.X, savedPos.Y, gz + 0.25f);
            float spawnHeading = personalVehicle.LastParkedHeading;

            // Si otro vehiculo ya ocupa exactamente la plaza, desplazar suavemente al punto libre cercano sin encimarlos.
            try {
                Vehicle blocking = World.GetClosestVehicle(spawnPos, 3.2f);
                if (Exists(blocking)) {
                    Vector3 altPos;
                    float altHeading;
                    if (TryFindOpenRoadNode(spawnPos, 4.0f, 18.0f, true, out altPos, out altHeading)) {
                        spawnPos = new Vector3(altPos.X, altPos.Y, altPos.Z + 0.25f);
                        spawnHeading = altHeading;
                    } else {
                        return false;
                    }
                }
            } catch { }

            try {
                Model vehModel = new Model(personalVehicle.ModelName);
                if (!vehModel.isValid) return false;
                Vehicle v = World.CreateVehicle(vehModel, spawnPos);
                if (!Exists(v)) return false;
                v.Heading = spawnHeading;
                try { GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", v); } catch { }
                ApplyPersonalVehicleColors(v, personalVehicle);
                try {
                    v.EngineHealth = ClampFloat(personalVehicle.EngineHealth, 350.0f, 1000.0f);
                    v.Health = ClampInt(personalVehicle.BodyHealth, 350, 1000);
                } catch { }
                v.isRequiredForMission = true;
                v.PreviouslyOwnedByPlayer = true;
                v.DoorLock = DoorLock.None;

                activePersonalVehicle = v;
                personalVehicle.PendingDuplicateCleanup = false;
                EnsurePersonalVehicleBlip(activePersonalVehicle);
                return true;
            } catch {
                return false;
            }
        }

        private void UpdatePersonalVehicleState(double deltaMs) {
            if (personalVehicle == null || !personalVehicle.HasVehicle) return;
            personalVehScanMs += deltaMs;
            if (personalVehScanMs < 500.0) return;
            personalVehScanMs = 0.0;

            Vector3 playerPos = Vector3.Zero;
            try { playerPos = Player.Character.Position; } catch { }

            // Limpiar copia duplicada pendiente en piso franco si Niko vuelve a pasar por alli.
            if (personalVehicle.PendingDuplicateCleanup && playerPos != Vector3.Zero) {
                TryCleanupPendingParkedDuplicate(playerPos);
            }

            if (!Exists(activePersonalVehicle)) {
                SafeDeleteBlip(personalVehicleBlip);
                personalVehicleBlip = null;
                activePersonalVehicle = null;
                // Al recargar partida: primero adoptar si ya existe en el mundo; si GTA IV no lo guardo por ser coche de script,
                // restaurarlo exactamente donde quedo aparcado al acercarse (cero duplicados).
                if (!personalVehicle.IsDestroyed && activeVehicleDelivery == null && playerPos != Vector3.Zero) {
                    if (!TryAdoptSavedPersonalVehicle(playerPos, 75.0f)) {
                        TryRestoreParkedPersonalVehicle(playerPos);
                    }
                }
                return;
            }

            if (personalVehicle.IsDestroyed) return;

            bool dead = false;
            bool inWater = false;
            try {
                if (!activePersonalVehicle.isAlive || activePersonalVehicle.isOnFire || activePersonalVehicle.EngineHealth <= -350.0f) {
                    dead = true;
                }
                if (!dead) {
                    inWater = GTA.Native.Function.Call<bool>("IS_CAR_IN_WATER", activePersonalVehicle);
                }
            } catch { }

            if (dead || inWater) {
                personalVehicle.IsDestroyed = true;
                personalVehicle.EngineHealth = 0.0f;
                personalVehicle.BodyHealth = 0;
                personalVehicle.HasLastParkedPos = false;
                SafeDeleteBlip(personalVehicleBlip);
                personalVehicleBlip = null;
                try { activePersonalVehicle.isRequiredForMission = false; } catch { }
                int recCost = CalculateVehicleRepairCost(null, personalVehicle.BaseValue, true);
                ShowMessage(L("Tu " + personalVehicle.DisplayName + " fue DESTRUIDO! Llama al taller para recuperarlo ($" + recCost + ") en F10 > Vehiculos.", "Your " + personalVehicle.DisplayName + " was DESTROYED! Recover it ($" + recCost + ") in F10 > Vehicles."), 5000);
                return;
            }

            try {
                personalVehicle.EngineHealth = ClampFloat(activePersonalVehicle.EngineHealth, 0.0f, 1000.0f);
                personalVehicle.BodyHealth = ClampInt(activePersonalVehicle.Health, 0, 1000);
                Vector3 vPos = activePersonalVehicle.Position;
                personalVehicle.HasLastParkedPos = true;
                personalVehicle.LastParkedX = vPos.X;
                personalVehicle.LastParkedY = vPos.Y;
                personalVehicle.LastParkedZ = vPos.Z;
                personalVehicle.LastParkedHeading = activePersonalVehicle.Heading;
                int curC1 = activePersonalVehicle.Color.Index;
                if (curC1 >= 0) personalVehicle.Color1Index = curC1;
            } catch { }
            EnsurePersonalVehicleBlip(activePersonalVehicle);
        }

        private void RecoverDestroyedPersonalVehicle() {
            if (personalVehicle == null || !personalVehicle.HasVehicle || !personalVehicle.IsDestroyed) return;
            int cost = CalculateVehicleRepairCost(null, personalVehicle.BaseValue, true);
            if (!CanAfford(cost)) return;

            Player.Money -= cost;
            personalVehicle.IsDestroyed = false;
            personalVehicle.EngineHealth = 1000.0f;
            personalVehicle.BodyHealth = 1000;
            personalVehicle.HasLastParkedPos = false;

            if (Exists(activePersonalVehicle)) {
                try {
                    activePersonalVehicle.isRequiredForMission = false;
                    activePersonalVehicle.Delete();
                } catch { }
                activePersonalVehicle = null;
            }
            SafeDeleteBlip(personalVehicleBlip);
            personalVehicleBlip = null;

            ShowMessage(L("Taller: tu " + personalVehicle.DisplayName + " fue reconstruido (-$" + cost + "). Ya puedes pedir que te lo traigan.", "Shop: your " + personalVehicle.DisplayName + " has been rebuilt (-$" + cost + "). Ready for delivery."), 4200);
        }

        // =========================================================================
        // Reparacion de vehiculos (Companero Mecanico o Mecanico externo)
        // =========================================================================

        private void TryMechanicRepairHotkey() {
            if (repairStage != RepairStage.None) {
                ShowMessage(L("Ya hay una reparacion en curso...", "A repair is already in progress..."), 2000);
                return;
            }
            Vehicle target = GetPlayerTargetVehicleForRepair();
            if (!Exists(target)) {
                ShowMessage(L("Subete o acercate al vehiculo que quieres reparar.", "Get in or stand next to the vehicle you want to repair."), 2600);
                return;
            }

            GuardEntry mech = FindActiveMechanicGuard(false);
            if (mech != null) {
                TryStartGuardMechanicRepair(target, true);
                return;
            }

            int extCost = CalculateVehicleRepairCost(target, (target == activePersonalVehicle ? personalVehicle.BaseValue : 0), false);
            if (extCost <= 0) {
                ShowMessage(L("El vehiculo esta en buen estado, no necesita reparacion.", "This vehicle is in good shape and doesn't need repairs."), 2400);
            } else {
                ShowMessage(L("No llevas un companero Mecanico. Llama al Mecanico externo ($" + extCost + ") en F10 > Vehiculos.", "No Mechanic guard active. Call external Mechanic ($" + extCost + ") in F10 > Vehicles."), 3400);
            }
        }

        private void TryStartGuardMechanicRepair(Vehicle targetVeh, bool allowPartsFallback) {
            if (repairStage != RepairStage.None) {
                ShowMessage(L("Ya hay una reparacion en curso...", "A repair is already in progress..."), 2000);
                return;
            }
            if (!Exists(targetVeh) || !targetVeh.isAlive) {
                ShowMessage(L("No hay un vehiculo valido para reparar.", "No valid vehicle to repair."), 2400);
                return;
            }
            float spd = 0f;
            try { spd = targetVeh.Speed; } catch { }
            if (spd > 1.8f) {
                ShowMessage(L("Deten el vehiculo por completo antes de pedir al Mecanico que abra el capo.", "Stop the vehicle completely before asking the Mechanic to pop the hood."), 2800);
                return;
            }
            if (GetVehicleDamageRatio(targetVeh) < 0.02f) {
                ShowMessage(L("El vehiculo ya esta en perfecto estado.", "The vehicle is already in top condition."), 2200);
                return;
            }

            GuardEntry mech = FindActiveMechanicGuard(true);
            bool useKit = (mech != null);
            int partsCost = 0;

            if (mech == null) {
                mech = FindActiveMechanicGuard(false);
                if (mech == null) {
                    ShowMessage(L("No tienes ningun companero Mecanico activo en el equipo.", "You have no active Mechanic guard in your squad."), 2600);
                    return;
                }
                if (!allowPartsFallback) {
                    ShowMessage(mech.Contact.Name + L(" no tiene kits de reparacion. Recargalos en un Reclutador.", " is out of repair kits. Refill them at a Recruiter."), 3000);
                    return;
                }
                int fullCost = CalculateVehicleRepairCost(targetVeh, (targetVeh == activePersonalVehicle ? personalVehicle.BaseValue : 0), false);
                partsCost = Math.Max(60, (int)Math.Round(fullCost * 0.35));
                if (!CanAfford(partsCost)) return;
            }

            repairIsExternal = false;
            repairGuard = mech;
            repairTargetVehicle = targetVeh;
            repairTargetLockedByUs = !IsSameVehicle(targetVeh, activePersonalVehicle);
            if (repairTargetLockedByUs) {
                try { targetVeh.isRequiredForMission = true; } catch { }
            }
            repairConsumeKit = useKit;
            repairPendingCost = partsCost;
            repairStageElapsedMs = 0.0;
            repairGuardWasInGroup = false;
            try { repairGuardWasInGroup = Player.Group.isMember(mech.Ped); } catch { }

            RemoveGuardFromPlayerGroup(mech);
            try { mech.Ped.BlockPermanentEvents = true; } catch { }

            bool inCar = false;
            try { inCar = mech.Ped.isInVehicle(); } catch { }
            if (inCar) {
                repairStage = RepairStage.ExitingCar;
                try {
                    mech.Ped.Task.ClearAll();
                    mech.Ped.Task.LeaveVehicle();
                } catch { }
            } else {
                BeginApproachingHood(mech.Ped, targetVeh);
            }

            GuardBanter(mech, PickBanter(BanterMechanicRepairStartLines), "GENERIC_YES");
            string costTag = useKit
                ? L(" (1 kit)", " (1 kit)")
                : (L(" (sin kits: piezas $", " (no kits: parts $") + partsCost + ")");
            ShowMessage(mech.Contact.Name + L(" va a revisar el motor", " is heading to the hood") + costTag + "...", 2800);
        }

        private void TryCallExternalMechanicRepair(Vehicle targetVeh) {
            if (repairStage != RepairStage.None) {
                ShowMessage(L("Ya hay una reparacion en curso...", "A repair is already in progress..."), 2000);
                return;
            }
            if (!Exists(targetVeh) || !targetVeh.isAlive) {
                ShowMessage(L("Subete o acercate al vehiculo dañado que quieres reparar.", "Get in or stand near the damaged vehicle you want repaired."), 2600);
                return;
            }
            float spd = 0f;
            try { spd = targetVeh.Speed; } catch { }
            if (spd > 1.8f) {
                ShowMessage(L("Deten el coche antes de llamar al Mecanico externo.", "Stop the car before calling the external Mechanic."), 2600);
                return;
            }
            int cost = CalculateVehicleRepairCost(targetVeh, (targetVeh == activePersonalVehicle ? personalVehicle.BaseValue : 0), false);
            if (cost <= 0) {
                ShowMessage(L("Este vehiculo no necesita reparacion.", "This vehicle doesn't need repair."), 2200);
                return;
            }
            if (!CanAfford(cost)) return;

            Vector3 vPos = Vector3.Zero;
            try { vPos = targetVeh.Position; } catch { return; }

            Vector3 spawnPos;
            float spawnH;
            if (!TryFindOpenRoadNodeFacingTarget(vPos, 32.0f, 85.0f, true, vPos, out spawnPos, out spawnH)) {
                spawnPos = World.GetNextPositionOnStreet(vPos.Around(35.0f));
                spawnH = ComputeHeadingFromDelta(vPos.X - spawnPos.X, vPos.Y - spawnPos.Y);
                if (spawnH < 0.0f) spawnH += 360.0f;
            }
            if (spawnPos == Vector3.Zero) {
                ShowMessage(L("No se encontro carretera cercana para la furgoneta del Mecanico.", "No nearby road found for the Mechanic van."), 2800);
                return;
            }

            Model vanModel = new Model("BURRITO");
            if (!vanModel.isValid) vanModel = new Model("PONY");
            if (!vanModel.isValid) vanModel = new Model("BOBCAT");

            Vehicle van = null;
            Ped mechPed = null;
            try {
                van = World.CreateVehicle(vanModel, spawnPos);
                if (!Exists(van)) return;
                van.isRequiredForMission = true;
                van.Heading = spawnH;
                try { GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", van); } catch { }

                Model pm = new Model("M_Y_Mechanic_02");
                if (!pm.isValid) pm = new Model("M_M_Factory_01");
                mechPed = SpawnPedWithFallback(pm, spawnPos.Around(2.0f));
                if (!Exists(mechPed)) {
                    try { van.Delete(); } catch { }
                    return;
                }
                mechPed.isRequiredForMission = true;
                mechPed.BlockPermanentEvents = true;
                mechPed.RelationshipGroup = RelationshipGroup.Player;
                mechPed.WarpIntoVehicle(van, VehicleSeat.Driver);

                Vector3 stopPos;
                float stopH;
                if (!TryFindOpenRoadNode(vPos, 0.0f, 25.0f, false, out stopPos, out stopH)) stopPos = vPos;

                try {
                    GTA.Native.Function.Call(
                        "TASK_CAR_MISSION_COORS_TARGET_NOT_AGAINST_TRAFFIC",
                        mechPed, van, stopPos.X, stopPos.Y, stopPos.Z, 4, 23.0f, 2, 8, 10);
                } catch {
                    try { mechPed.Task.DriveTo(van, stopPos, 23.0f, true); } catch { }
                }

                repairIsExternal = true;
                repairExternalPed = mechPed;
                repairExternalVan = van;
                repairTargetVehicle = targetVeh;
                repairTargetLockedByUs = !IsSameVehicle(targetVeh, activePersonalVehicle);
                if (repairTargetLockedByUs) {
                    try { targetVeh.isRequiredForMission = true; } catch { }
                }
                repairPendingCost = cost;
                repairConsumeKit = false;
                repairStageElapsedMs = 0.0;
                repairStage = RepairStage.DrivingToPlayer;

                try {
                    repairExternalBlip = van.AttachBlip();
                    if (repairExternalBlip != null && repairExternalBlip.Exists()) {
                        repairExternalBlip.Color = BlipColor.Orange;
                        repairExternalBlip.Scale = 0.8f;
                        SafeSetBlipName(repairExternalBlip, L("Mecanico", "Mechanic"));
                    }
                } catch { }

                ShowMessage(L("Mecanico externo en camino (tarifa estimada: $", "External Mechanic on the way (estimated fee: $") + cost + L("). Manten el coche detenido.", "). Keep the vehicle stopped."), 4000);
            } catch {
                SafeDeletePed(mechPed);
                try { if (Exists(van)) van.Delete(); } catch { }
            }
        }

        private Vector3 ComputeHoodRepairPosition(Vehicle v) {
            try {
                if (IsBikeVehicle(v)) {
                    return v.GetOffsetPosition(new Vector3(1.15f, 0.1f, 0.0f));
                }
                float frontDist = 2.45f;
                try {
                    Vector3 dims = v.Model.GetDimensions();
                    if (dims.Y > 1.5f) {
                        frontDist = ClampFloat((dims.Y * 0.5f) + 0.55f, 2.05f, 3.35f);
                    }
                } catch { }
                Vector3 hoodPt = v.GetOffsetPosition(new Vector3(0.0f, frontDist, 0.0f));
                try {
                    float gz = World.GetGroundZ(new Vector3(hoodPt.X, hoodPt.Y, hoodPt.Z + 1.5f));
                    if (gz > -50.0f && Math.Abs(gz - hoodPt.Z) <= 2.0f) hoodPt.Z = gz + 0.1f;
                } catch { }
                return hoodPt;
            } catch {
                return v.Position;
            }
        }

        private bool IsPedDirectlyInFrontOfHood(Ped p, Vehicle v, Vector3 hoodPos) {
            if (!Exists(p) || !Exists(v)) return false;
            try {
                if (IsBikeVehicle(v)) return p.Position.DistanceTo(hoodPos) <= 1.15f;
                Vector3 pPos = p.Position;
                if (pPos.DistanceTo(hoodPos) > 0.85f) return false;
                Vector3 vPos = v.Position;
                double rad = v.Heading * (Math.PI / 180.0);
                float fwdX = -(float)Math.Sin(rad);
                float fwdY = (float)Math.Cos(rad);
                float dx = pPos.X - vPos.X;
                float dy = pPos.Y - vPos.Y;
                float len = (float)Math.Sqrt(dx * dx + dy * dy);
                if (len < 0.5f) return false;
                float dot = (dx * fwdX + dy * fwdY) / len;
                return dot >= 0.85f;
            } catch {
                return false;
            }
        }

        private void BeginApproachingHood(Ped mechPed, Vehicle targetVeh) {
            repairStage = RepairStage.ApproachingHood;
            repairStageElapsedMs = 0.0;
            repairHoodPos = ComputeHoodRepairPosition(targetVeh);
            try { GTA.Native.Function.Call("REQUEST_ANIMS", "amb@default"); } catch { }
            if (repairAnimSetName.Length > 0 && !string.Equals(repairAnimSetName, "amb@default", StringComparison.OrdinalIgnoreCase)) {
                try { GTA.Native.Function.Call("REQUEST_ANIMS", repairAnimSetName); } catch { }
            }
            try {
                mechPed.Task.ClearAll();
                mechPed.Task.RunTo(repairHoodPos, true);
            } catch { }
        }

        private void BeginWorkingOnEngine(Ped mechPed, Vehicle targetVeh) {
            repairStage = RepairStage.WorkingEngine;
            repairStageElapsedMs = 0.0;
            repairHoodPos = ComputeHoodRepairPosition(targetVeh);

            try {
                mechPed.Task.ClearAll();
                mechPed.Weapons.Select(Weapon.Unarmed);
                // Asegurar que quede exactamente centrado delante del capo (nunca a un costado).
                if (!IsBikeVehicle(targetVeh) && !IsPedDirectlyInFrontOfHood(mechPed, targetVeh, repairHoodPos)) {
                    mechPed.Position = repairHoodPos;
                }
                Vector3 toCar = targetVeh.Position - mechPed.Position;
                mechPed.Heading = ComputeHeadingFromDelta(toCar.X, toCar.Y);
            } catch { }

            if (!IsBikeVehicle(targetVeh)) {
                try { GTA.Native.Function.Call("OPEN_CAR_DOOR", targetVeh, 4); } catch { }
            }

            // 1) Escenario oficial de GTA IV (Ambient.dat): NPC revisando coche averiado frente al capo abierto.
            bool scenarioStarted = false;
            try {
                GTA.Native.Function.Call("TASK_START_SCENARIO_IN_PLACE", mechPed, "Vehicle_InspectingBrokenDownVehicle", 0);
                scenarioStarted = true;
            } catch { }

            // 2) Respaldo garantizado con el diccionario real amb@default / Boot_Default (Ambient.dat L180).
            if (!scenarioStarted) {
                PlayMechanicFallbackHoodAnim(mechPed);
            }

            ShowMessage(L("Reparando motor y carroceria...", "Repairing engine & bodywork..."), (int)(repairDurationSec * 1000.0f));
        }

        private void PlayMechanicFallbackHoodAnim(Ped mechPed) {
            if (!Exists(mechPed)) return;
            try {
                string setName = (repairAnimSetName.Length > 0) ? repairAnimSetName : "amb@default";
                string clipName = (repairAnimClipName.Length > 0) ? repairAnimClipName : "Boot_Default";
                GTA.Native.Function.Call("REQUEST_ANIMS", setName);
                if (mechanicAnimSet == null) {
                    mechanicAnimSet = new AnimationSet(setName);
                }
                if (mechanicAnimSet != null) {
                    mechPed.Task.PlayAnimation(mechanicAnimSet, clipName, 4.0f, AnimationFlags.Unknown12 | AnimationFlags.Unknown06);
                }
            } catch { }
        }

        private void CompleteVehicleRepair(Vehicle v) {
            if (!Exists(v)) return;
            try {
                // FIX_CAR (v.Repair) en GTA IV repara de una sola vez motor, carroceria, ruedas, deposito y cierra el capo sin tocar indices de ruedas inexistentes.
                GTA.Native.Function.Call("FIX_CAR", v);
                v.EngineHealth = 1000.0f;
                v.Health = 1000;
                v.Wash();
            } catch { }

            if (IsSameVehicle(v, activePersonalVehicle) && personalVehicle != null && personalVehicle.HasVehicle) {
                personalVehicle.EngineHealth = 1000.0f;
                personalVehicle.BodyHealth = 1000;
                personalVehicle.IsDestroyed = false;
            }
        }

        private void UpdateExternalMechanicArrival(Ped mechPed) {
            Vector3 vanPos = Vector3.Zero;
            Vector3 tgtPos = Vector3.Zero;
            try {
                vanPos = Exists(repairExternalVan) ? repairExternalVan.Position : mechPed.Position;
                tgtPos = repairTargetVehicle.Position;
            } catch { CancelMechanicRepair(); return; }

            float d = vanPos.DistanceTo(tgtPos);
            if (d <= 15.0f || repairStageElapsedMs >= 24000.0) {
                if (d > 22.0f && Exists(repairExternalVan)) {
                    Vector3 nearSt;
                    float nearH;
                    if (TryFindOpenRoadNode(tgtPos, 8.0f, 20.0f, true, out nearSt, out nearH)) {
                        try {
                            repairExternalVan.Position = nearSt;
                            repairExternalVan.Heading = nearH;
                            GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", repairExternalVan);
                        } catch { }
                    }
                }
                repairStage = RepairStage.ExitingCar;
                repairStageElapsedMs = 0.0;
                try {
                    mechPed.Task.ClearAll();
                    mechPed.Task.LeaveVehicle();
                } catch { }
            }
        }

        private void FinishEngineRepairWork(Ped mechPed) {
            CompleteVehicleRepair(repairTargetVehicle);
            if (repairTargetLockedByUs && Exists(repairTargetVehicle) && !IsSameVehicle(repairTargetVehicle, activePersonalVehicle)) {
                try { repairTargetVehicle.isRequiredForMission = false; } catch { }
            }
            repairTargetLockedByUs = false;

            if (repairIsExternal) {
                if (repairPendingCost > 0) {
                    Player.Money = Math.Max(0, Player.Money - repairPendingCost);
                }
                ShowMessage(L("Mecanico externo: vehiculo reparado (-$" + repairPendingCost + ").", "External Mechanic: vehicle repaired (-$" + repairPendingCost + ")."), 3600);
                SafeDeleteBlip(repairExternalBlip);
                repairExternalBlip = null;
                repairStage = RepairStage.Leaving;
                repairStageElapsedMs = 0.0;
                try {
                    mechPed.Task.ClearAll();
                    mechPed.SayAmbientSpeech("GENERIC_BYE");
                    if (Exists(repairExternalVan) && repairExternalVan.isAlive) {
                        mechPed.Task.EnterVehicle(repairExternalVan, VehicleSeat.Driver);
                    } else {
                        mechPed.isRequiredForMission = false;
                        mechPed.BlockPermanentEvents = false;
                        mechPed.Task.WanderAround();
                        mechPed.NoLongerNeeded();
                        ResetRepairStateFields();
                    }
                } catch {
                    CancelMechanicRepair();
                }
                return;
            }

            GuardEntry g = repairGuard;
            if (g != null && g.Contact != null) {
                if (repairConsumeKit) {
                    g.Contact.RepairKits = Math.Max(0, g.Contact.RepairKits - 1);
                } else if (repairPendingCost > 0) {
                    Player.Money = Math.Max(0, Player.Money - repairPendingCost);
                }
                g.Contact.RepairsDone++;
                AwardGuardXp(g, xpPerMechanicRepair);
                AdjustGuardLoyalty(g, loyaltyDeltaRepair, false);
                GuardBanter(g, PickBanter(BanterMechanicRepairDoneLines), "GENERIC_YES");
                string info = repairConsumeKit
                    ? (L(" (kits restantes: ", " (kits left: ") + g.Contact.RepairKits + ")")
                    : (" (-$" + repairPendingCost + ")");
                ShowMessage(g.Contact.Name + L(" reparo tu vehiculo", " repaired your vehicle") + info + ".", 3400);
            }
            RestoreGuardAfterRepair();
            ResetRepairStateFields();
        }

        private void UpdateExternalMechanicDeparture(Ped mechPed) {
            bool backInVan = false;
            try { backInVan = Exists(repairExternalVan) && mechPed.isInVehicle(repairExternalVan); } catch { }
            if (backInVan || repairStageElapsedMs >= 6000.0) {
                try {
                    mechPed.isRequiredForMission = false;
                    mechPed.BlockPermanentEvents = false;
                    if (backInVan && Exists(repairExternalVan)) {
                        mechPed.Task.CruiseWithVehicle(repairExternalVan, 15.0f, true);
                        repairExternalVan.isRequiredForMission = false;
                        repairExternalVan.NoLongerNeeded();
                    } else {
                        mechPed.Task.WanderAround();
                    }
                    mechPed.NoLongerNeeded();
                } catch { }
                ResetRepairStateFields();
            }
        }

        private void UpdateMechanicRepair(double deltaMs) {
            if (repairStage == RepairStage.None) return;
            repairStageElapsedMs += deltaMs;

            Ped mechPed = repairIsExternal ? repairExternalPed : (repairGuard != null ? repairGuard.Ped : null);
            if (!Exists(mechPed) || mechPed.isDead || !Exists(repairTargetVehicle) || !repairTargetVehicle.isAlive) {
                CancelMechanicRepair();
                return;
            }

            // Si el coche empezo a moverse rapido durante la reparacion, cancelar limpiamente.
            float targetSpd = 0f;
            try { targetSpd = repairTargetVehicle.Speed; } catch { }
            if (repairStage != RepairStage.DrivingToPlayer && repairStage != RepairStage.Leaving && targetSpd > 3.5f) {
                ShowMessage(L("Reparacion cancelada: moviste el vehiculo.", "Repair canceled: vehicle moved."), 2600);
                CancelMechanicRepair();
                return;
            }

            if (repairStage == RepairStage.DrivingToPlayer) {
                UpdateExternalMechanicArrival(mechPed);
                return;
            }

            if (repairStage == RepairStage.ExitingCar) {
                bool inVeh = false;
                try { inVeh = mechPed.isInVehicle(); } catch { }
                if (!inVeh || repairStageElapsedMs >= 2600.0) {
                    BeginApproachingHood(mechPed, repairTargetVehicle);
                }
                return;
            }

            if (repairStage == RepairStage.ApproachingHood) {
                repairHoodPos = ComputeHoodRepairPosition(repairTargetVehicle);
                float d = 999f;
                try { d = mechPed.Position.DistanceTo(repairHoodPos); } catch { }
                bool positionedInFront = IsPedDirectlyInFrontOfHood(mechPed, repairTargetVehicle, repairHoodPos);
                if (positionedInFront || repairStageElapsedMs >= 8000.0) {
                    BeginWorkingOnEngine(mechPed, repairTargetVehicle);
                } else if (((int)repairStageElapsedMs % 1200) < 300) {
                    try {
                        if (d <= 2.8f) mechPed.Task.GoTo(repairHoodPos);
                        else mechPed.Task.RunTo(repairHoodPos, true);
                    } catch { }
                }
                return;
            }

            if (repairStage == RepairStage.WorkingEngine) {
                // Si el escenario no engancho en los primeros 500ms (p.ej. modelo ped especial), reproducir amb@default / Boot_Default.
                if (repairStageElapsedMs >= 500.0 && repairStageElapsedMs < 850.0) {
                    bool usingScen = false;
                    try { usingScen = GTA.Native.Function.Call<bool>("IS_CHAR_USING_ANY_SCENARIO", mechPed); } catch { }
                    if (!usingScen) {
                        PlayMechanicFallbackHoodAnim(mechPed);
                    }
                }
                if (repairStageElapsedMs >= repairDurationSec * 1000.0) {
                    FinishEngineRepairWork(mechPed);
                }
                return;
            }

            if (repairStage == RepairStage.Leaving) {
                UpdateExternalMechanicDeparture(mechPed);
            }
        }

        private void RestoreGuardAfterRepair() {
            if (repairGuard == null || !Exists(repairGuard.Ped) || repairGuard.Ped.isDead) return;
            try {
                repairGuard.Ped.Task.ClearAll();
                repairGuard.Ped.BlockPermanentEvents = false;
                if (IsFirearmType(repairGuard.Contact.PrimaryWeapon)) {
                    repairGuard.Ped.Weapons.Select(repairGuard.Contact.PrimaryWeapon);
                }
                if (repairGuardWasInGroup && !repairGuard.IndividualHold && currentTactic != TacticMode.Hold) {
                    EnsureGuardInPlayerGroup(repairGuard, 6);
                }
                ApplyTacticToGuard(repairGuard, repairGuard.IndividualHold ? TacticMode.Hold : currentTactic);
            } catch { }
        }

        private void CancelMechanicRepair() {
            if (Exists(repairTargetVehicle)) {
                if (!IsBikeVehicle(repairTargetVehicle)) {
                    try { GTA.Native.Function.Call("SHUT_CAR_DOOR", repairTargetVehicle, 4); } catch { }
                }
                if (repairTargetLockedByUs && !IsSameVehicle(repairTargetVehicle, activePersonalVehicle)) {
                    try { repairTargetVehicle.isRequiredForMission = false; } catch { }
                }
            }
            repairTargetLockedByUs = false;
            if (!repairIsExternal) {
                RestoreGuardAfterRepair();
            } else {
                SafeDeleteBlip(repairExternalBlip);
                repairExternalBlip = null;
                try {
                    if (Exists(repairExternalPed)) {
                        repairExternalPed.isRequiredForMission = false;
                        repairExternalPed.BlockPermanentEvents = false;
                        repairExternalPed.Task.WanderAround();
                        repairExternalPed.NoLongerNeeded();
                    }
                    if (Exists(repairExternalVan)) {
                        repairExternalVan.isRequiredForMission = false;
                        repairExternalVan.NoLongerNeeded();
                    }
                } catch { }
            }
            ResetRepairStateFields();
        }

        private void ResetRepairStateFields() {
            repairStage = RepairStage.None;
            repairIsExternal = false;
            repairGuard = null;
            repairExternalPed = null;
            repairExternalVan = null;
            repairExternalBlip = null;
            repairTargetVehicle = null;
            repairTargetLockedByUs = false;
            repairPendingCost = 0;
            repairConsumeKit = false;
            repairGuardWasInGroup = false;
            repairStageElapsedMs = 0.0;
            repairHoodPos = Vector3.Zero;
        }

        private void BuyRepairKitForGuard(int guardIndex) {
            if (guardIndex < 0 || guardIndex >= activeGuards.Count) return;
            GuardEntry g = activeGuards[guardIndex];
            if (!IsGuardAvailableMechanic(g)) {
                ShowMessage(L("Solo un companero Mecanico puede llevar kits de reparacion.", "Only a Mechanic guard can carry repair kits."), 2600);
                return;
            }
            int maxKits = Math.Max(initialRepairKits, g.Contact.MaxRepairKits);
            if (g.Contact.RepairKits >= maxKits) {
                ShowMessage(g.Contact.Name + L(" ya lleva el maximo de kits (", " already has max repair kits (") + maxKits + ").", 2400);
                return;
            }
            if (!CanAfford(costRepairKit)) return;
            Player.Money -= costRepairKit;
            g.Contact.MaxRepairKits = maxKits;
            g.Contact.RepairKits++;
            ShowMessage(g.Contact.Name + L(" +1 kit de reparacion (", " +1 repair kit (") + g.Contact.RepairKits + "/" + maxKits + ") (-$" + costRepairKit + ")", 2800);
        }

        // =========================================================================
        // Menus de Catalogo de Vehiculos (Reclutador) y Vehiculo Personal (F10)
        // =========================================================================

        private void BuildFixerVehiclesMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu del Reclutador.", "Return to Recruiter menu."), true, () => NavigateMenuTo("fixer_main"));
            if (activeFixerZone == null) return;

            FixerZone zone = activeFixerZone;
            List<VehicleCatalogItem> list;
            if (!fixerVehicleCatalog.TryGetValue(zone.Id, out list) || list == null || list.Count == 0) {
                AddMenuEntry(L("(Sin vehiculos en esta zona)", "(No vehicles in this zone)"), "", false, null);
                return;
            }

            VehicleColorOption col = GetSelectedVehicleColor();
            string colorName = useEnglish ? col.NameEn : col.NameEs;
            int tradeIn = GetPersonalVehicleTradeInValue();

            AddMenuEntry(
                L("Color elegido: < ", "Selected color: < ") + colorName + " >",
                L("Usa Izquierda / Derecha (o NumPad4 / NumPad6) para cambiar el color antes de comprar.\nRegla: Niko solo puede tener 1 vehiculo personal a la vez.", "Use Left / Right (or NumPad4 / NumPad6) to change paint color before buying.\nRule: Niko can own only 1 personal vehicle at a time.")
                    + (personalVehicle.HasVehicle ? (L("\n\nVehiculo actual: ", "\n\nCurrent vehicle: ") + personalVehicle.DisplayName + L(" (valor de intercambio: -$", " (trade-in value: -$") + tradeIn + ")") : ""),
                false,
                null,
                System.Drawing.Color.FromArgb(255, 255, 225, 130));

            for (int i = 0; i < list.Count; i++) {
                VehicleCatalogItem item = list[i];
                int netCost = Math.Max(0, item.BasePrice - tradeIn);
                bool ownedSame = personalVehicle.HasVehicle && string.Equals(personalVehicle.ModelName, item.ModelName, StringComparison.OrdinalIgnoreCase);
                string tag = ownedSame ? L(" [ACTUAL]", " [OWNED]") : "";
                string label = item.DisplayName + " ($" + netCost + ")" + tag;

                StringBuilder info = new StringBuilder();
                info.AppendLine(item.DisplayName + " — " + item.Category);
                info.AppendLine(L("Precio de catalogo: $", "Catalog price: $") + item.BasePrice);
                if (tradeIn > 0) {
                    info.AppendLine(L("Descuento intercambio (" + personalVehicle.DisplayName + "): -$" + tradeIn, "Trade-in credit (" + personalVehicle.DisplayName + "): -$" + tradeIn));
                    info.AppendLine(L("Total a pagar: $", "Net price: $") + netCost);
                }
                info.AppendLine(L("Color: ", "Color: ") + colorName + L(" (Izq/Der para cambiar)", " (Left/Right to change)"));
                info.AppendLine(L("Recuperacion si se destruye: $", "Destroyed recovery fee: $") + CalculateVehicleRepairCost(null, item.BasePrice, true));
                info.AppendLine();
                info.Append(L("Al comprar, el vehiculo llega conducido hasta ti (por un companero libre o el Mecanico externo).", "Upon purchase, the vehicle is driven right to you (by a free squad member or external Mechanic)."));

                VehicleCatalogItem captured = item;
                AddMenuEntry(
                    label,
                    info.ToString(),
                    true,
                    () => BuyPersonalVehicleFromRecruiter(zone, captured),
                    ownedSame ? System.Drawing.Color.FromArgb(255, 160, 255, 160) : System.Drawing.Color.White,
                    personalVehicle.HasVehicle);
            }
        }

        private void BuildPersonalVehicleSubmenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu de Vehiculos.", "Return to Vehicles menu."), true, () => NavigateMenuTo("vehiculos"));

            if (personalVehicle == null || !personalVehicle.HasVehicle) {
                AddMenuEntry(
                    L("Sin vehiculo personal", "No personal vehicle"),
                    L("Todavia no has comprado un vehiculo propio.\nVisita cualquier Reclutador en el mapa y entra en 'Vehiculos (Comprar coche propio)'.", "You don't own a personal vehicle yet.\nVisit any Recruiter on the map and open 'Vehicles (Buy personal car)'."),
                    false,
                    null,
                    System.Drawing.Color.FromArgb(255, 220, 190, 130));
            } else {
                string statusText = personalVehicle.IsDestroyed
                    ? L("DESTRUIDO (requiere recuperacion)", "DESTROYED (needs recovery)")
                    : (Exists(activePersonalVehicle) ? L("En la ciudad (marcado en el mapa)", "In the world (marked on map)") : L("En garaje (listo para entrega)", "In garage (ready for delivery)"));

                StringBuilder stInfo = new StringBuilder();
                stInfo.AppendLine(L("Modelo: ", "Model: ") + personalVehicle.DisplayName + " ($" + personalVehicle.BaseValue + ")");
                stInfo.AppendLine(L("Estado: ", "Status: ") + statusText);
                if (!personalVehicle.IsDestroyed) {
                    int hpPct = ClampInt((int)Math.Round(personalVehicle.EngineHealth / 10.0f), 0, 100);
                    stInfo.AppendLine(L("Motor: ", "Engine: ") + hpPct + "%");
                }
                stInfo.AppendLine(L("Ranura guardada: ", "Save slot: ") + activeRosterSlot);
                AddMenuEntry(
                    personalVehicle.DisplayName + " [" + (personalVehicle.IsDestroyed ? L("DESTRUIDO", "DESTROYED") : L("OK", "OK")) + "]",
                    stInfo.ToString(),
                    false,
                    null,
                    personalVehicle.IsDestroyed ? System.Drawing.Color.FromArgb(255, 255, 130, 130) : System.Drawing.Color.FromArgb(255, 160, 240, 255));

                if (personalVehicle.IsDestroyed) {
                    int recCost = CalculateVehicleRepairCost(null, personalVehicle.BaseValue, true);
                    AddMenuEntry(
                        L("Recuperar vehiculo destruido ($", "Recover destroyed vehicle ($") + recCost + ")",
                        L("Paga al taller para reconstruir tu " + personalVehicle.DisplayName + " (" + destroyedRecoveryPct + "% del valor real) y volver a tenerlo disponible.", "Pay the shop to rebuild your " + personalVehicle.DisplayName + " (" + destroyedRecoveryPct + "% of real value) so you can call it again."),
                        true,
                        () => { RecoverDestroyedPersonalVehicle(); BuildMenuEntries(); },
                        System.Drawing.Color.FromArgb(255, 255, 200, 110),
                        true);
                } else {
                    GuardContact deliveryMate = (GetRemainingGuardSlots() > 0) ? FindBestDeliveryContact() : null;
                    string whoText = (deliveryMate != null)
                        ? (L("Lo traera ", "Delivered by ") + deliveryMate.Name + " (" + deliveryMate.RoleName + ")" + L(" y se unira al equipo.", " who will join your squad."))
                        : L("Equipo lleno o sin contactos libres: lo traera el Mecanico externo y luego se ira.", "Squad full or no free contacts: external Mechanic will deliver it and leave.");
                    AddMenuEntry(
                        L("Pedir entrega de mi vehiculo", "Call personal vehicle delivery"),
                        whoText,
                        true,
                        () => { CloseMenu(); RequestPersonalVehicleDelivery(false); },
                        System.Drawing.Color.FromArgb(255, 140, 255, 165));
                }
            }

            Vehicle target = GetPlayerTargetVehicleForRepair();
            GuardEntry mechGuard = FindActiveMechanicGuard(false);
            int extCost = Exists(target) ? CalculateVehicleRepairCost(target, (target == activePersonalVehicle ? personalVehicle.BaseValue : 0), false) : 0;

            if (mechGuard != null) {
                int partsFallback = (extCost > 0) ? Math.Max(60, (int)Math.Round(extCost * 0.35)) : 0;
                string mechLabel = (mechGuard.Contact.RepairKits > 0)
                    ? (L("Reparar coche actual (", "Repair current car (") + mechGuard.Contact.Name + " - " + mechGuard.Contact.RepairKits + " kits)")
                    : (L("Reparar coche actual (", "Repair current car (") + mechGuard.Contact.Name + " - $" + partsFallback + ")");
                AddMenuEntry(
                    mechLabel,
                    L("Tu companero Mecanico abrira el capo y arreglara el motor del vehiculo detenido (Tecla rapida: ", "Your Mechanic guard will pop the hood and repair the stopped vehicle (Hotkey: ") + keyMechanicRepair + ").",
                    true,
                    () => { CloseMenu(); TryStartGuardMechanicRepair(GetPlayerTargetVehicleForRepair(), true); },
                    System.Drawing.Color.FromArgb(255, 150, 235, 255));
            }

            string extLabel = (extCost > 0)
                ? (L("Llamar Mecanico externo ($", "Call external Mechanic ($") + extCost + ")")
                : L("Llamar Mecanico externo (sin dano)", "Call external Mechanic (no damage)");
            AddMenuEntry(
                extLabel,
                L("Un Mecanico externo llega en furgoneta, abre el capo, repara el motor y cobra segun el valor real del coche y el dano actual.", "An external Mechanic arrives by van, pops the hood, fixes the engine, and charges realistically based on vehicle value and damage."),
                true,
                () => { CloseMenu(); TryCallExternalMechanicRepair(GetPlayerTargetVehicleForRepair()); },
                System.Drawing.Color.FromArgb(255, 255, 220, 130));
        }

    }
}
