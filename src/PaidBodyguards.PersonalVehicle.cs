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
            handlingSpecsByModel.Clear();
            try {
                string handlingPath = Path.Combine(Game.InstallFolder, "common\\data\\handling.dat");
                string vehIdePath = Path.Combine(Game.InstallFolder, "common\\data\\vehicles.ide");

                Dictionary<string, int> byHandlingId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                Dictionary<string, VehicleHandlingSpecs> specsByHandlingId = new Dictionary<string, VehicleHandlingSpecs>(StringComparer.OrdinalIgnoreCase);
                if (File.Exists(handlingPath)) {
                    string[] lines = File.ReadAllLines(handlingPath);
                    for (int i = 0; i < lines.Length; i++) {
                        string line = lines[i].Trim();
                        if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("!") || line.StartsWith("$") || line.StartsWith("%")) continue;
                        string[] p = line.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        if (p.Length < 34) continue;
                        string hid = p[0].Trim();
                        int val;
                        if (int.TryParse(p[33], out val) && val > 0) {
                            byHandlingId[hid] = val;
                            handlingValuesByModel[hid] = val;
                        }
                        VehicleHandlingSpecs sp = new VehicleHandlingSpecs();
                        float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out sp.MassKg);
                        float.TryParse(p[7], NumberStyles.Float, CultureInfo.InvariantCulture, out sp.DriveBias);
                        int.TryParse(p[8], out sp.Gears);
                        float.TryParse(p[9], NumberStyles.Float, CultureInfo.InvariantCulture, out sp.DriveForce);
                        float.TryParse(p[11], NumberStyles.Float, CultureInfo.InvariantCulture, out sp.TopSpeedKmh);
                        float.TryParse(p[12], NumberStyles.Float, CultureInfo.InvariantCulture, out sp.BrakeForce);
                        float.TryParse(p[16], NumberStyles.Float, CultureInfo.InvariantCulture, out sp.TractionMax);
                        sp.MonetaryValue = val;
                        specsByHandlingId[hid] = sp;
                        handlingSpecsByModel[hid] = sp;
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
                        VehicleHandlingSpecs sp;
                        if (specsByHandlingId.TryGetValue(handlingId, out sp)) {
                            handlingSpecsByModel[modelName] = sp;
                        }
                    }
                }
            } catch { }
        }

        private int CalcStatScore10(float value, float minVal, float maxVal) {
            if (maxVal <= minVal) return 5;
            float norm = (value - minVal) / (maxVal - minVal);
            if (norm < 0.0f) norm = 0.0f;
            if (norm > 1.0f) norm = 1.0f;
            return ClampInt((int)Math.Round(1.0 + norm * 9.0), 1, 10);
        }

        private string FormatStatBar10(float value, float minVal, float maxVal) {
            int score = CalcStatScore10(value, minVal, maxVal);
            StringBuilder sb = new StringBuilder(16);
            sb.Append('[');
            for (int i = 0; i < 10; i++) sb.Append(i < score ? '|' : '.');
            sb.Append("] ").Append(score).Append("/10");
            return sb.ToString();
        }

        private System.Drawing.Color GetColorSwatchDisplayColor(ColorIndex color) {
            int ci = color.Index;
            if (ci == ColorIndex.Black.Index) return System.Drawing.Color.FromArgb(255, 175, 185, 200);
            if (ci == ColorIndex.FrostWhite.Index) return System.Drawing.Color.FromArgb(255, 250, 252, 255);
            if (ci == ColorIndex.SilverPoly.Index) return System.Drawing.Color.FromArgb(255, 210, 222, 235);
            if (ci == ColorIndex.AnthraciteGrayPoly.Index) return System.Drawing.Color.FromArgb(255, 165, 175, 190);
            if (ci == ColorIndex.FormulaRed.Index) return System.Drawing.Color.FromArgb(255, 255, 90, 90);
            if (ci == ColorIndex.MediumCabernetSolid.Index) return System.Drawing.Color.FromArgb(255, 230, 88, 125);
            if (ci == ColorIndex.MidnightBlue.Index) return System.Drawing.Color.FromArgb(255, 115, 170, 255);
            if (ci == ColorIndex.UltraBluePoly.Index) return System.Drawing.Color.FromArgb(255, 80, 210, 255);
            if (ci == ColorIndex.DarkGreenPoly.Index) return System.Drawing.Color.FromArgb(255, 100, 220, 135);
            if (ci == ColorIndex.RaceYellowSolid.Index) return System.Drawing.Color.FromArgb(255, 255, 232, 85);
            if (ci == ColorIndex.LammyOrange.Index) return System.Drawing.Color.FromArgb(255, 255, 165, 70);
            if (ci == ColorIndex.LightChampagnePoly.Index) return System.Drawing.Color.FromArgb(255, 238, 216, 165);
            return System.Drawing.Color.FromArgb(255, 255, 225, 130);
        }

        private string BuildVehicleSpecsBlock(VehicleCatalogItem item) {
            if (item == null) return "";
            VehicleHandlingSpecs sp;
            if (!handlingSpecsByModel.TryGetValue(item.ModelName, out sp) || sp == null || sp.TopSpeedKmh <= 1.0f) {
                return "";
            }
            string driveLabel;
            if (item.IsBike) {
                driveLabel = L("Trasera (Moto)", "Rear (Bike)");
            } else if (sp.DriveBias >= 0.9f) {
                driveLabel = L("Delantera (FWD)", "Front (FWD)");
            } else if (sp.DriveBias <= 0.1f) {
                driveLabel = L("Trasera (RWD)", "Rear (RWD)");
            } else {
                driveLabel = L("Total (AWD/4x4)", "All-Wheel (AWD)");
            }

            int kmh = Math.Max(40, (int)Math.Round(sp.TopSpeedKmh));
            string accelBar = FormatStatBar10(sp.DriveForce, 0.11f, 0.27f);
            string gripBar = FormatStatBar10(sp.TractionMax, 0.85f, 1.50f);
            string brakeBar = FormatStatBar10(sp.BrakeForce, 0.16f, 0.45f);
            int mass = Math.Max(100, (int)Math.Round(sp.MassKg));

            StringBuilder sb = new StringBuilder();
            sb.AppendLine(L("Vel. max: ", "Top speed: ") + kmh + " km/h  |  " + L("Traccion: ", "Drive: ") + driveLabel);
            sb.AppendLine(L("Aceleracion: ", "Accel: ") + accelBar + "  |  " + L("Peso: ", "Mass: ") + mass + " kg");
            sb.Append(L("Manejo: ", "Handling: ") + gripBar + "  |  " + L("Frenos: ", "Brakes: ") + brakeBar);
            return sb.ToString();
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

        private int GetPersonalVehicleSlotForBike(bool isBike) {
            return isBike ? PersonalSlotBike : PersonalSlotCar;
        }

        private PersonalVehicleData GetPersonalSlot(int slot) {
            if (personalVehicles == null || personalVehicles.Length < 2) {
                personalVehicles = new PersonalVehicleData[] { new PersonalVehicleData(), new PersonalVehicleData() };
            }
            if (slot < 0 || slot >= personalVehicles.Length) slot = PersonalSlotCar;
            if (personalVehicles[slot] == null) personalVehicles[slot] = new PersonalVehicleData();
            return personalVehicles[slot];
        }

        private bool IsAnyPersonalVehicle(Vehicle v) {
            if (v == null || activePersonalVehicles == null) return false;
            for (int i = 0; i < activePersonalVehicles.Length; i++) {
                if (IsSameVehicle(v, activePersonalVehicles[i])) return true;
            }
            return false;
        }

        private int FindPersonalVehicleSlotForEntity(Vehicle v) {
            if (v == null || activePersonalVehicles == null) return -1;
            for (int i = 0; i < activePersonalVehicles.Length; i++) {
                if (IsSameVehicle(v, activePersonalVehicles[i])) return i;
            }
            return -1;
        }

        private int GetPersonalVehicleBaseValueForEntity(Vehicle v) {
            int slot = FindPersonalVehicleSlotForEntity(v);
            if (slot < 0) return 0;
            PersonalVehicleData pv = GetPersonalSlot(slot);
            return (pv != null && pv.HasVehicle) ? pv.BaseValue : 0;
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
                Vehicle bestPersonal = null;
                float bestDist = 5.5f;
                for (int i = 0; i < activePersonalVehicles.Length; i++) {
                    Vehicle pv = activePersonalVehicles[i];
                    if (Exists(pv)) {
                        float d = pv.Position.DistanceTo(pPos);
                        if (d <= bestDist) {
                            bestDist = d;
                            bestPersonal = pv;
                        }
                    }
                }
                if (Exists(bestPersonal)) return bestPersonal;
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

        private int ReadVehicleExtrasMask(Vehicle v) {
            if (!Exists(v)) return 0;
            int mask = 0;
            for (int e = 1; e <= 9; e++) {
                try {
                    if (GTA.Native.Function.Call<bool>("IS_VEHICLE_EXTRA_TURNED_ON", v, e)) {
                        mask |= (1 << (e - 1));
                    }
                } catch { }
            }
            return mask;
        }

        private void ApplyVehicleExtrasMask(Vehicle v, int mask) {
            if (!Exists(v)) return;
            for (int e = 1; e <= 9; e++) {
                bool wantOn = ((mask & (1 << (e - 1))) != 0);
                try {
                    GTA.Native.Function.Call("TURN_OFF_VEHICLE_EXTRA", v, e, !wantOn);
                } catch { }
            }
        }

        private void AddUniqueShowroomExtraPreset(int mask, string label) {
            for (int i = 0; i < showroomExtraPresets.Count; i++) {
                if (showroomExtraPresets[i] == mask) return;
            }
            showroomExtraPresets.Add(mask);
            showroomExtraPresetLabels.Add(label);
        }

        private void ProbeShowroomVehicleExtraPresets(Vehicle v) {
            showroomExtraPresets.Clear();
            showroomExtraPresetLabels.Clear();
            showroomExtraPresetIndex = 0;
            if (!Exists(v)) return;

            int initialMask = ReadVehicleExtrasMask(v);
            int availableMask = initialMask;
            for (int e = 1; e <= 9; e++) {
                int bit = (1 << (e - 1));
                if ((initialMask & bit) != 0) continue;
                try {
                    GTA.Native.Function.Call("TURN_OFF_VEHICLE_EXTRA", v, e, false);
                    if (GTA.Native.Function.Call<bool>("IS_VEHICLE_EXTRA_TURNED_ON", v, e)) {
                        availableMask |= bit;
                    }
                    GTA.Native.Function.Call("TURN_OFF_VEHICLE_EXTRA", v, e, true);
                } catch { }
            }
            ApplyVehicleExtrasMask(v, initialMask);

            if (availableMask == 0) return;

            if (initialMask == 0) {
                AddUniqueShowroomExtraPreset(0, L("Limpio (sin extras)", "Clean (stock)"));
            } else {
                AddUniqueShowroomExtraPreset(initialMask, L("De fabrica", "Factory"));
                AddUniqueShowroomExtraPreset(0, L("Limpio (sin extras)", "Clean (stock)"));
            }

            int styleNum = 1;
            for (int e = 1; e <= 9; e++) {
                int bit = (1 << (e - 1));
                if ((availableMask & bit) == 0) continue;
                AddUniqueShowroomExtraPreset(bit, L("Estilo ", "Style ") + styleNum);
                styleNum++;
            }
            AddUniqueShowroomExtraPreset(availableMask, L("Completo (todos)", "Full (all extras)"));
        }

        private void CycleShowroomVehicleExtraPreset(int delta) {
            if (!Exists(showroomPreviewVehicle)) return;
            if (showroomExtraPresets.Count <= 1) {
                ShowMessage(L("Este vehiculo no tiene variantes extra de carroceria.", "This vehicle has no extra body variants."), 2000);
                return;
            }
            showroomExtraPresetIndex = (showroomExtraPresetIndex + delta) % showroomExtraPresets.Count;
            if (showroomExtraPresetIndex < 0) showroomExtraPresetIndex += showroomExtraPresets.Count;
            ApplyVehicleExtrasMask(showroomPreviewVehicle, showroomExtraPresets[showroomExtraPresetIndex]);
        }

        private string GetCurrentShowroomVariantLabel(out bool hasVariants) {
            if (showroomExtraPresets == null || showroomExtraPresets.Count <= 1) {
                hasVariants = false;
                return L("Estandar (unica)", "Standard (single)");
            }
            hasVariants = true;
            int idx = showroomExtraPresetIndex;
            if (idx < 0 || idx >= showroomExtraPresets.Count) idx = 0;
            return showroomExtraPresetLabels[idx] + " (" + (idx + 1) + "/" + showroomExtraPresets.Count + ")";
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

        private void EnsurePersonalVehicleBlip(int slot, Vehicle v) {
            if (slot < 0 || slot >= personalVehicleBlips.Length) return;
            if (!Exists(v)) {
                SafeDeleteBlip(personalVehicleBlips[slot]);
                personalVehicleBlips[slot] = null;
                return;
            }
            bool playerInside = false;
            try { playerInside = Player.Character.isInVehicle(v); } catch { }
            if (playerInside) {
                // Mientras Niko conduce ese vehiculo, ocultar su blip para no tapar la flecha del jugador (estilo GTA V).
                if (personalVehicleBlips[slot] != null) {
                    SafeDeleteBlip(personalVehicleBlips[slot]);
                    personalVehicleBlips[slot] = null;
                }
                return;
            }
            try {
                Vector3 vPos = v.Position;
                Blip curBlip = personalVehicleBlips[slot];
                if (curBlip != null && curBlip.Exists()) {
                    if (curBlip.Position.DistanceTo(vPos) > 3.0f) {
                        curBlip.Position = vPos;
                    }
                    return;
                }
                // Usar Blip.AddBlip (ADD_BLIP_FOR_COORD) igual que los Reclutadores para garantizar que GTA IV dibuje el sprite Building_Garage.
                curBlip = Blip.AddBlip(vPos);
                personalVehicleBlips[slot] = curBlip;
                if (curBlip != null && curBlip.Exists()) {
                    curBlip.Icon = BlipIcon.Building_Garage;
                    curBlip.Display = BlipDisplay.ArrowAndMap;
                    curBlip.ShowOnlyWhenNear = false;
                    // No usar curBlip.Friendly = true porque en GTA IV sobrescribe Blip.Color con el verde-azulado fijo de aliado.
                    curBlip.Color = (slot == PersonalSlotBike) ? BlipColor.Orange : BlipColor.Cyan;
                    PersonalVehicleData pv = GetPersonalSlot(slot);
                    string fallbackName = (slot == PersonalSlotBike) ? L("Mi Moto", "My Bike") : L("Mi Coche", "My Car");
                    string baseName = string.IsNullOrEmpty(pv.DisplayName) ? fallbackName : pv.DisplayName;
                    string label = (slot == PersonalSlotBike) ? (L("Moto: ", "Bike: ") + baseName) : baseName;
                    SafeSetBlipName(curBlip, label);
                }
            } catch { }
        }

        private int GetActiveVehicleDeliveryCrewCount() {
            if (activeVehicleDelivery == null || activeVehicleDelivery.IsExternalMechanic) return 0;
            int count = (activeVehicleDelivery.DriverContact != null) ? 1 : 0;
            if (activeVehicleDelivery.PassengerContacts != null) {
                count += activeVehicleDelivery.PassengerContacts.Count;
            }
            return count;
        }

        private bool IsContactInActiveVehicleDelivery(GuardContact c) {
            if (c == null || activeVehicleDelivery == null || activeVehicleDelivery.IsExternalMechanic) return false;
            if (activeVehicleDelivery.DriverContact == c) return true;
            if (activeVehicleDelivery.PassengerContacts != null && activeVehicleDelivery.PassengerContacts.Contains(c)) return true;
            return false;
        }

        private int GetPersonalVehicleSeatCapacity(PersonalVehicleData pv) {
            if (pv == null) return 2;
            if (pv.IsBike) return 2;
            if (!string.IsNullOrEmpty(pv.ModelName)) {
                foreach (KeyValuePair<string, List<VehicleCatalogItem>> kv in fixerVehicleCatalog) {
                    List<VehicleCatalogItem> list = kv.Value;
                    if (list == null) continue;
                    for (int i = 0; i < list.Count; i++) {
                        VehicleCatalogItem it = list[i];
                        if (it != null && string.Equals(it.ModelName, pv.ModelName, StringComparison.OrdinalIgnoreCase)) {
                            string cat = it.Category ?? "";
                            if (cat.IndexOf("4 plazas", StringComparison.OrdinalIgnoreCase) >= 0 || cat.IndexOf("4-seat", StringComparison.OrdinalIgnoreCase) >= 0) {
                                return 4;
                            }
                            if (cat.IndexOf("2 plazas", StringComparison.OrdinalIgnoreCase) >= 0 || cat.IndexOf("2-seat", StringComparison.OrdinalIgnoreCase) >= 0) {
                                return 2;
                            }
                        }
                    }
                }
            }
            return 2;
        }

        private void CleanupPersonalVehicleTransientEntities() {
            CancelMechanicRepair();
            if (activeVehicleDelivery != null) {
                SafeDeleteBlip(activeVehicleDelivery.Blip);
                if (activeVehicleDelivery.IsExternalMechanic) SafeDeletePed(activeVehicleDelivery.Driver);
                else if (Exists(activeVehicleDelivery.Driver) && !IsGuardActive(activeVehicleDelivery.Driver)) SafeDeletePed(activeVehicleDelivery.Driver);
                if (activeVehicleDelivery.Passengers != null) {
                    for (int i = 0; i < activeVehicleDelivery.Passengers.Count; i++) {
                        Ped pp = activeVehicleDelivery.Passengers[i];
                        if (Exists(pp) && !IsGuardActive(pp)) SafeDeletePed(pp);
                    }
                }
                try { if (Exists(activeVehicleDelivery.Vehicle)) activeVehicleDelivery.Vehicle.Delete(); } catch { }
                activeVehicleDelivery = null;
            }
            for (int i = 0; i < personalVehicleBlips.Length; i++) {
                SafeDeleteBlip(personalVehicleBlips[i]);
                personalVehicleBlips[i] = null;
                activePersonalVehicles[i] = null;
            }
        }

        private void CycleSelectedVehicleColor(int delta) {
            if (vehicleColorPalette.Count == 0) return;
            selectedVehicleColorIndex = (selectedVehicleColorIndex + delta) % vehicleColorPalette.Count;
            if (selectedVehicleColorIndex < 0) selectedVehicleColorIndex += vehicleColorPalette.Count;
            confirmPendingIndex = -1;
            ApplyShowroomPreviewColor();
            RefreshMenuEntryInfo();
        }

        // =========================================================================
        // Vista Previa 3D en Vivo (Showroom) para Catalogo de Vehiculos (0 KB extra)
        // =========================================================================

        private void LoadShowroomSpotsFromIni() {
            customShowroomPosByZone.Clear();
            customShowroomCamAngleByZone.Clear();
            try {
                SettingsFile cfg = this.Settings;
                string[] zones = new string[] { "Broker", "Bohan", "Algonquin", "Alderney" };
                for (int i = 0; i < zones.Length; i++) {
                    string zId = zones[i];
                    string raw = SafeTrim(cfg.GetValueString(zId, "ShowroomVehiculos", ""));
                    if (string.IsNullOrEmpty(raw)) continue;
                    string[] p = raw.Split(',');
                    if (p.Length < 3) continue;
                    float x, y, z, angDeg = 0.0f;
                    if (float.TryParse(p[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out x)
                        && float.TryParse(p[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out y)
                        && float.TryParse(p[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out z)) {
                        if (p.Length >= 4) {
                            float.TryParse(p[3].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out angDeg);
                        }
                        customShowroomPosByZone[zId] = new Vector3(x, y, z);
                        customShowroomCamAngleByZone[zId] = (float)(angDeg * (Math.PI / 180.0));
                    }
                }
            } catch { }
        }

        private FixerZone GetClosestFixerZoneToPlayer() {
            if (fixerZones == null || fixerZones.Count == 0) return null;
            Vector3 pPos = Vector3.Zero;
            try { pPos = Player.Character.Position; } catch { return fixerZones[0]; }
            FixerZone best = fixerZones[0];
            float bestD = float.MaxValue;
            for (int i = 0; i < fixerZones.Count; i++) {
                FixerZone z = fixerZones[i];
                if (z == null) continue;
                float d = pPos.DistanceTo(z.Position);
                if (d < bestD) { bestD = d; best = z; }
            }
            return best;
        }

        private void SetClosestShowroomSpotHere() {
            FixerZone z = GetClosestFixerZoneToPlayer();
            if (z == null) return;
            Vector3 pPos;
            try { pPos = Player.Character.Position; } catch { return; }

            float groundZ = pPos.Z;
            try {
                float gz = World.GetGroundZ(new Vector3(pPos.X, pPos.Y, pPos.Z + 1.5f));
                if (gz > 0.5f && Math.Abs(gz - pPos.Z) <= 3.5f) groundZ = gz;
            } catch { }
            Vector3 spot = new Vector3(pPos.X, pPos.Y, groundZ);

            // Guardar el angulo desde el coche hacia la camara actual de Niko para replicar exactamente el fondo y encuadre que ves.
            float camAngleRad = 0.0f;
            bool gotCam = false;
            try {
                Camera cam = Game.CurrentCamera;
                if (cam != null) {
                    Vector3 toCam = cam.Position - pPos;
                    if ((toCam.X * toCam.X + toCam.Y * toCam.Y) > 0.05f) {
                        camAngleRad = (float)Math.Atan2(toCam.Y, toCam.X);
                        gotCam = true;
                    }
                }
            } catch { }
            if (!gotCam) {
                try {
                    double hRad = (Player.Character.Heading + 180.0) * (Math.PI / 180.0);
                    camAngleRad = (float)Math.Atan2(Math.Cos(hRad), -Math.Sin(hRad));
                } catch { camAngleRad = 0.0f; }
            }

            float camAngleDeg = (float)(camAngleRad * (180.0 / Math.PI));
            while (camAngleDeg < 0.0f) camAngleDeg += 360.0f;
            while (camAngleDeg >= 360.0f) camAngleDeg -= 360.0f;

            customShowroomPosByZone[z.Id] = spot;
            customShowroomCamAngleByZone[z.Id] = camAngleRad;

            string iniVal = spot.X.ToString("0.0", CultureInfo.InvariantCulture) + ", "
                + spot.Y.ToString("0.0", CultureInfo.InvariantCulture) + ", "
                + spot.Z.ToString("0.0", CultureInfo.InvariantCulture) + ", "
                + camAngleDeg.ToString("0.0", CultureInfo.InvariantCulture);
            PersistIniSetting("ShowroomVehiculos", z.Id, iniVal);

            float distToFixer = spot.DistanceTo(z.Position);
            string distNote = (distToFixer > 120.0f)
                ? L(" (aviso: esta a " + (int)distToFixer + "m del Reclutador)", " (note: " + (int)distToFixer + "m from Recruiter)")
                : "";
            ShowMessage(L("Showroom 3D de " + z.Id + " fijado aqui! Guardado en PaidBodyguards.ini", "3D Showroom for " + z.Id + " set here! Saved to PaidBodyguards.ini") + distNote, 3800);
        }

        private bool FindShowroomPreviewSpot(FixerZone zone, out Vector3 spotPos, out float camAngleRad) {
            spotPos = Vector3.Zero;
            camAngleRad = 0.0f;

            // Prioridad 1: punto personalizado guardado por el jugador para esta isla en [ShowroomVehiculos].
            if (zone != null && customShowroomPosByZone.TryGetValue(zone.Id, out spotPos) && spotPos != Vector3.Zero) {
                float savedAng;
                if (customShowroomCamAngleByZone.TryGetValue(zone.Id, out savedAng)) {
                    camAngleRad = savedAng;
                } else {
                    TryFindClearShowroomCamAngle(spotPos, out camAngleRad);
                }
                return true;
            }

            Vector3 anchor = (zone != null) ? zone.Position : Vector3.Zero;
            if (anchor == Vector3.Zero) {
                try { anchor = Player.Character.Position; } catch { return false; }
            }

            float[] radii = new float[] { 20.0f, 32.0f };
            for (int r = 0; r < radii.Length; r++) {
                float rad = radii[r];
                for (int k = 0; k < 4; k++) {
                    double a = k * (Math.PI / 2.0);
                    Vector3 probe = new Vector3(anchor.X + (float)Math.Cos(a) * rad, anchor.Y + (float)Math.Sin(a) * rad, anchor.Z + 1.0f);
                    Vector3 st = Vector3.Zero;
                    try { st = World.GetNextPositionOnStreet(probe); } catch { continue; }
                    if (st == Vector3.Zero || st.Z <= 1.0f) continue;
                    float dist = st.DistanceTo(anchor);
                    if (dist < 10.0f || dist > 55.0f) continue;
                    try {
                        float gz = World.GetGroundZ(new Vector3(st.X, st.Y, st.Z + 2.0f));
                        if (gz > 1.0f && Math.Abs(gz - st.Z) <= 3.5f) st.Z = gz;
                    } catch { }

                    // Evitar coches estorbando justo en el punto de exhibicion.
                    try {
                        Vehicle blocker = World.GetClosestVehicle(st, 5.2f);
                        if (Exists(blocker)) continue;
                    } catch { }

                    // Verificar que existe al menos un angulo de camara despejado a 6.5m sin muros.
                    float clearAngle;
                    if (TryFindClearShowroomCamAngle(st, out clearAngle)) {
                        spotPos = st;
                        camAngleRad = clearAngle;
                        return true;
                    }
                }
            }

            // Respaldo: calle mas cercana aunque haya trafico alrededor.
            try {
                Vector3 fb = World.GetNextPositionOnStreet(anchor.Around(18.0f));
                if (fb != Vector3.Zero && fb.Z > 1.0f) {
                    float gz = World.GetGroundZ(new Vector3(fb.X, fb.Y, fb.Z + 2.0f));
                    if (gz > 1.0f && Math.Abs(gz - fb.Z) <= 3.5f) fb.Z = gz;
                    spotPos = fb;
                    TryFindClearShowroomCamAngle(fb, out camAngleRad);
                    return true;
                }
            } catch { }
            return false;
        }

        private bool TryFindClearShowroomCamAngle(Vector3 spot, out float angleRad) {
            angleRad = 0.0f;
            for (int k = 0; k < 4; k++) {
                float a = (float)(k * (Math.PI / 2.0));
                float cx = spot.X + (float)Math.Cos(a) * 6.5f;
                float cy = spot.Y + (float)Math.Sin(a) * 6.5f;
                float cz = spot.Z + 2.0f;
                bool blocked = false;
                try {
                    blocked = GTA.Native.Function.Call<bool>(
                        "IS_AREA_OCCUPIED",
                        cx - 0.8f, cy - 0.8f, cz - 0.6f,
                        cx + 0.8f, cy + 0.8f, cz + 0.8f,
                        true, false, false, true, false);
                } catch { blocked = false; }
                if (!blocked) {
                    angleRad = a;
                    return true;
                }
            }
            return false;
        }

        private VehicleCatalogItem GetShowroomCatalogItemForMenuSelection() {
            if (activeFixerZone == null) return null;
            List<VehicleCatalogItem> list;
            if (!fixerVehicleCatalog.TryGetValue(activeFixerZone.Id, out list) || list == null || list.Count == 0) return null;
            // Entradas 0 = < Volver, 1 = Color elegido, 2..N = vehiculos del catalogo.
            int itemIdx = menuSelectedIndex - 2;
            if (itemIdx >= 0 && itemIdx < list.Count) return list[itemIdx];
            // En < Volver o Color elegido: mantener el ultimo coche activo (o el primero) para ver los colores en vivo.
            if (!string.IsNullOrEmpty(showroomActiveModel)) {
                for (int i = 0; i < list.Count; i++) {
                    if (string.Equals(list[i].ModelName, showroomActiveModel, StringComparison.OrdinalIgnoreCase)) return list[i];
                }
            }
            return list[0];
        }

        private void RequestShowroomPreviewForCurrentMenuSelection(bool immediate) {
            if (!menuOpen || menuView != "fixer_vehicles") {
                StopVehicleShowroomPreview(true);
                return;
            }
            VehicleCatalogItem item = GetShowroomCatalogItemForMenuSelection();
            if (item == null || string.IsNullOrEmpty(item.ModelName)) return;

            if (showroomSpotPos == Vector3.Zero) {
                Vector3 sp;
                float ang;
                if (FindShowroomPreviewSpot(activeFixerZone, out sp, out ang)) {
                    showroomSpotPos = sp;
                    showroomCamAngleRad = ang;
                } else {
                    return;
                }
            }

            showroomDesiredModel = item.ModelName;
            if (immediate || string.IsNullOrEmpty(showroomActiveModel)) {
                showroomSwitchDebounceMs = 0.0;
                BeginAsyncShowroomModelLoad(item.ModelName);
            } else if (!string.Equals(showroomActiveModel, item.ModelName, StringComparison.OrdinalIgnoreCase)) {
                showroomSwitchDebounceMs = 180.0;
            }
        }

        private void ReleasePendingShowroomModel() {
            if (showroomLoadingModelHash != 0) {
                try { GTA.Native.Function.Call("MARK_MODEL_AS_NO_LONGER_NEEDED", showroomLoadingModelHash); } catch { }
                showroomLoadingModelHash = 0;
            }
            showroomLoadingModelName = "";
            showroomLoadingElapsedMs = 0.0;
        }

        private void BeginAsyncShowroomModelLoad(string modelName) {
            if (string.IsNullOrEmpty(modelName) || showroomSpotPos == Vector3.Zero) return;
            if (Exists(showroomPreviewVehicle) && string.Equals(showroomActiveModel, modelName, StringComparison.OrdinalIgnoreCase)) {
                ReleasePendingShowroomModel();
                ApplyShowroomPreviewColor();
                PositionShowroomCameraForVehicle(showroomPreviewVehicle);
                return;
            }
            if (showroomLoadingModelHash != 0 && string.Equals(showroomLoadingModelName, modelName, StringComparison.OrdinalIgnoreCase)) {
                return;
            }

            ReleasePendingShowroomModel();
            try {
                Model m = new Model(modelName);
                if (!m.isValid) return;
                int hash = m.Hash;
                if (hash == 0) return;

                // Carga 100% asincrona (cero congelacion del hilo del script mientras GTA IV hace streaming del .wft/.wtd).
                bool alreadyLoaded = false;
                try { alreadyLoaded = GTA.Native.Function.Call<bool>("HAS_MODEL_LOADED", hash); } catch { }
                if (alreadyLoaded) {
                    SpawnLoadedShowroomVehicle(m, modelName, hash);
                } else {
                    GTA.Native.Function.Call("REQUEST_MODEL", hash);
                    showroomLoadingModelHash = hash;
                    showroomLoadingModelName = modelName;
                    showroomLoadingElapsedMs = 0.0;
                }
            } catch {
                ReleasePendingShowroomModel();
            }
        }

        private void ApplyShowroomPreviewColor() {
            if (!Exists(showroomPreviewVehicle)) return;
            VehicleColorOption col = GetSelectedVehicleColor();
            int cIdx = col.Color.Index;
            try {
                GTA.Native.Function.Call("CHANGE_CAR_COLOUR", showroomPreviewVehicle, cIdx, cIdx);
                GTA.Native.Function.Call("SET_EXTRA_CAR_COLOURS", showroomPreviewVehicle, cIdx, cIdx);
            } catch { }
        }

        private void PositionShowroomCameraForVehicle(Vehicle veh) {
            if (!Exists(veh) || showroomSpotPos == Vector3.Zero) return;
            try {
                Vector3 dim = new Vector3(2.0f, 4.4f, 1.5f);
                try {
                    Vector3 d = veh.Model.GetDimensions();
                    if (d.X > 0.3f && d.Y > 0.5f && d.Z > 0.3f) dim = d;
                } catch { }

                float radius = (float)Math.Sqrt((dim.X * dim.X) + (dim.Y * dim.Y)) * 0.5f;
                float camDist = ClampFloat(radius * 2.55f, 4.2f, 9.5f);
                float camHeight = ClampFloat((dim.Z * 0.90f) + 0.65f, 1.30f, 2.75f);

                float fx = -(float)Math.Cos(showroomCamAngleRad);
                float fy = -(float)Math.Sin(showroomCamAngleRad);
                Vector3 camPos = new Vector3(
                    showroomSpotPos.X - (fx * camDist),
                    showroomSpotPos.Y - (fy * camDist),
                    showroomSpotPos.Z + camHeight);

                // Desplazar ligeramente el punto LookAt a la izquierda y arriba para que el coche quede encuadrado
                // en el cuadrante inferior derecho (debajo de la ficha tecnica y libre de la lista del menu a la izquierda).
                Vector3 right = new Vector3(fy, -fx, 0.0f);
                float leftShift = camDist * 0.25f;
                float upShift = (camDist * 0.14f) + (dim.Z * 0.45f);
                Vector3 lookTarget = new Vector3(
                    showroomSpotPos.X - (right.X * leftShift),
                    showroomSpotPos.Y - (right.Y * leftShift),
                    showroomSpotPos.Z + upShift);

                if (showroomCamera == null) {
                    showroomCamera = new Camera();
                }
                showroomCamera.Position = camPos;
                showroomCamera.FOV = 46.0f;
                showroomCamera.LookAt(lookTarget);
                if (!showroomCamera.isActive) {
                    showroomCamera.Activate();
                }
            } catch { }
        }

        private void SpawnLoadedShowroomVehicle(Model m, string modelName, int modelHash) {
            if (showroomSpotPos == Vector3.Zero) return;

            if (Exists(showroomPreviewVehicle)) {
                try {
                    showroomPreviewVehicle.isRequiredForMission = false;
                    showroomPreviewVehicle.Delete();
                } catch { }
            }
            showroomPreviewVehicle = null;
            showroomActiveModel = "";

            try {
                Vehicle v = World.CreateVehicle(m, new Vector3(showroomSpotPos.X, showroomSpotPos.Y, showroomSpotPos.Z + 0.35f));
                // Liberar inmediatamente la reserva del modelo en streaming para no saturar la memoria de vehiculos de GTA IV.
                try { GTA.Native.Function.Call("MARK_MODEL_AS_NO_LONGER_NEEDED", modelHash); } catch { }
                if (!Exists(v)) return;

                v.isRequiredForMission = true;
                v.DoorLock = DoorLock.ImpossibleToOpen;
                try { GTA.Native.Function.Call("SET_CAR_COLLISION", v, false); } catch { }
                try { GTA.Native.Function.Call("SET_CAR_CAN_BE_DAMAGED", v, false); } catch { }
                try { GTA.Native.Function.Call("SET_VEHICLE_DIRT_LEVEL", v, 0.0f); } catch { }
                try { GTA.Native.Function.Call("SET_CAR_HEADING", v, showroomHeading); } catch { }
                try { GTA.Native.Function.Call("FREEZE_CAR_POSITION", v, true); } catch { }
                try { v.EngineRunning = true; } catch { }

                showroomPreviewVehicle = v;
                showroomActiveModel = modelName;
                ApplyShowroomPreviewColor();
                ProbeShowroomVehicleExtraPresets(v);
                PositionShowroomCameraForVehicle(v);
            } catch {
                try { GTA.Native.Function.Call("MARK_MODEL_AS_NO_LONGER_NEEDED", modelHash); } catch { }
                showroomPreviewVehicle = null;
                showroomActiveModel = "";
            }
        }

        private void UpdateVehicleShowroomPreview(double deltaMs) {
            if (!menuOpen || menuView != "fixer_vehicles") {
                StopVehicleShowroomPreview(true);
                return;
            }

            if (showroomSpotPos == Vector3.Zero) {
                RequestShowroomPreviewForCurrentMenuSelection(true);
                return;
            }

            // 1) Si el usuario cambio de vehiculo en la lista, esperar debounce corto y pedir carga asincrona.
            if (!string.IsNullOrEmpty(showroomDesiredModel)
                && !string.Equals(showroomActiveModel, showroomDesiredModel, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(showroomLoadingModelName, showroomDesiredModel, StringComparison.OrdinalIgnoreCase)) {
                if (showroomSwitchDebounceMs > 0.0) {
                    showroomSwitchDebounceMs = Math.Max(0.0, showroomSwitchDebounceMs - deltaMs);
                }
                if (showroomSwitchDebounceMs <= 0.0) {
                    BeginAsyncShowroomModelLoad(showroomDesiredModel);
                }
            }

            // 2) Comprobar carga asincrona sin bloquear el juego: solo spawnea cuando HAS_MODEL_LOADED == true.
            if (showroomLoadingModelHash != 0) {
                showroomLoadingElapsedMs += deltaMs;
                bool loaded = false;
                try { loaded = GTA.Native.Function.Call<bool>("HAS_MODEL_LOADED", showroomLoadingModelHash); } catch { }
                if (loaded) {
                    int readyHash = showroomLoadingModelHash;
                    string readyName = showroomLoadingModelName;
                    showroomLoadingModelHash = 0;
                    showroomLoadingModelName = "";
                    showroomLoadingElapsedMs = 0.0;
                    try {
                        Model m = new Model(readyHash);
                        SpawnLoadedShowroomVehicle(m, readyName, readyHash);
                    } catch {
                        try { GTA.Native.Function.Call("MARK_MODEL_AS_NO_LONGER_NEEDED", readyHash); } catch { }
                    }
                } else if (showroomLoadingElapsedMs >= 3500.0) {
                    ReleasePendingShowroomModel();
                }
            }

            if (Exists(showroomPreviewVehicle)) {
                // Rotacion lenta 360 grados estilo concesionario (~24 grados/seg).
                showroomHeading = (showroomHeading + (24.0f * (float)(deltaMs / 1000.0))) % 360.0f;
                try {
                    GTA.Native.Function.Call("SET_CAR_HEADING", showroomPreviewVehicle, showroomHeading);
                } catch { }
            }
        }

        private void StopVehicleShowroomPreview(bool destroyCamera) {
            ReleasePendingShowroomModel();
            if (destroyCamera && showroomCamera != null) {
                try { if (showroomCamera.isActive) showroomCamera.Deactivate(); } catch { }
                try { showroomCamera.Delete(); } catch { }
                showroomCamera = null;
                showroomSpotPos = Vector3.Zero;
            }
            if (Exists(showroomPreviewVehicle)) {
                try {
                    showroomPreviewVehicle.isRequiredForMission = false;
                    showroomPreviewVehicle.Delete();
                } catch { }
            }
            showroomPreviewVehicle = null;
            showroomActiveModel = "";
            showroomDesiredModel = "";
            showroomSwitchDebounceMs = 0.0;
            showroomExtraPresets.Clear();
            showroomExtraPresetLabels.Clear();
            showroomExtraPresetIndex = 0;
        }

        private VehicleColorOption GetSelectedVehicleColor() {
            if (vehicleColorPalette.Count == 0) return new VehicleColorOption("Negro", "Black", ColorIndex.Black);
            if (selectedVehicleColorIndex < 0 || selectedVehicleColorIndex >= vehicleColorPalette.Count) selectedVehicleColorIndex = 0;
            return vehicleColorPalette[selectedVehicleColorIndex];
        }

        private int GetPersonalVehicleTradeInValue(int slot) {
            PersonalVehicleData pv = GetPersonalSlot(slot);
            if (pv == null || !pv.HasVehicle || pv.BaseValue <= 0) return 0;
            int pct = pv.IsDestroyed ? Math.Max(15, vehicleTradeInPct / 2) : vehicleTradeInPct;
            return (int)Math.Round(pv.BaseValue * (pct / 100.0));
        }

        private void BuyPersonalVehicleFromRecruiter(FixerZone zone, VehicleCatalogItem item) {
            if (item == null) return;
            if (activeVehicleDelivery != null) {
                ShowMessage(L("Ya hay una entrega de vehiculo en camino.", "A vehicle delivery is already on the way."), 2600);
                return;
            }

            int slot = GetPersonalVehicleSlotForBike(item.IsBike);
            PersonalVehicleData prevData = GetPersonalSlot(slot);
            int tradeIn = GetPersonalVehicleTradeInValue(slot);
            int netCost = Math.Max(0, item.BasePrice - tradeIn);
            if (!CanAfford(netCost)) return;

            Player.Money -= netCost;
            bool capturedHasExtras = Exists(showroomPreviewVehicle) && string.Equals(showroomActiveModel, item.ModelName, StringComparison.OrdinalIgnoreCase);
            int capturedExtrasMask = capturedHasExtras ? ReadVehicleExtrasMask(showroomPreviewVehicle) : 0;
            StopVehicleShowroomPreview(true);

            bool hadPrevUnloadedParked = (prevData != null && prevData.HasVehicle && !prevData.IsDestroyed
                && prevData.HasLastParkedPos && !Exists(activePersonalVehicles[slot]));
            string prevModelName = hadPrevUnloadedParked ? prevData.ModelName : "";
            int prevColor1 = hadPrevUnloadedParked ? prevData.Color1Index : -1;
            float prevParkX = hadPrevUnloadedParked ? prevData.LastParkedX : 0.0f;
            float prevParkY = hadPrevUnloadedParked ? prevData.LastParkedY : 0.0f;
            float prevParkZ = hadPrevUnloadedParked ? prevData.LastParkedZ : 0.0f;

            // Eliminar instancia fisica anterior solo de ESTE slot (coche o moto); el otro slot permanece intacto.
            SafeDeleteBlip(personalVehicleBlips[slot]);
            personalVehicleBlips[slot] = null;
            if (Exists(activePersonalVehicles[slot])) {
                try {
                    if (!Player.Character.isInVehicle(activePersonalVehicles[slot])) {
                        activePersonalVehicles[slot].isRequiredForMission = false;
                        activePersonalVehicles[slot].Delete();
                    } else {
                        activePersonalVehicles[slot].isRequiredForMission = false;
                        activePersonalVehicles[slot].NoLongerNeeded();
                    }
                } catch { }
            }
            activePersonalVehicles[slot] = null;

            VehicleColorOption col = GetSelectedVehicleColor();
            PersonalVehicleData fresh = new PersonalVehicleData();
            fresh.HasVehicle = true;
            fresh.ModelName = item.ModelName;
            fresh.DisplayName = item.DisplayName;
            fresh.BaseValue = item.BasePrice;
            fresh.Color1Index = col.Color.Index;
            fresh.Color2Index = col.Color.Index;
            fresh.SpecularIndex = col.Color.Index;
            fresh.HasSavedExtras = capturedHasExtras;
            fresh.ExtrasMask = capturedExtrasMask;
            fresh.IsBike = item.IsBike;
            fresh.IsDestroyed = false;
            fresh.EngineHealth = 1000.0f;
            fresh.BodyHealth = 1000;
            if (hadPrevUnloadedParked && !string.IsNullOrEmpty(prevModelName)) {
                fresh.PendingDuplicateCleanup = true;
                fresh.CleanupModelName = prevModelName;
                fresh.CleanupColor1Index = prevColor1;
                fresh.CleanupPosX = prevParkX;
                fresh.CleanupPosY = prevParkY;
                fresh.CleanupPosZ = prevParkZ;
            }
            personalVehicles[slot] = fresh;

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

            RequestPersonalVehicleDelivery(slot, true, null);
        }

        private bool PreparePersonalVehicleSlotForDelivery(int slot, bool fromPurchase, PersonalVehicleData pv, Vector3 playerPos) {
            if (fromPurchase) return true;

            // Antes de spawnear una entrega nueva, verificar si el vehiculo guardado por GTA IV ya esta aparcado cerca (evita duplicados en pisos francos).
            if (!Exists(activePersonalVehicles[slot])) {
                TryAdoptSavedPersonalVehicle(slot, playerPos, 85.0f);
            }

            if (Exists(activePersonalVehicles[slot])) {
                float d = 999f;
                try { d = activePersonalVehicles[slot].Position.DistanceTo(playerPos); } catch { }
                if (d <= 65.0f && activePersonalVehicles[slot].isAlive && activePersonalVehicles[slot].isDriveable) {
                    EnsurePersonalVehicleBlip(slot, activePersonalVehicles[slot]);
                    ShowMessage(L("Tu " + pv.DisplayName + " ya esta cerca (" + (int)d + "m). Marcado en el mapa.", "Your " + pv.DisplayName + " is already nearby (" + (int)d + "m). Marked on map."), 3000);
                    return false;
                }
                // Si estaba abandonado lejos y Niko no va dentro, limpiar instancia previa de este slot antes de traerlo.
                try {
                    if (!Player.Character.isInVehicle(activePersonalVehicles[slot])) {
                        SafeDeleteBlip(personalVehicleBlips[slot]);
                        personalVehicleBlips[slot] = null;
                        SafeDeleteVehicle(activePersonalVehicles[slot]);
                        activePersonalVehicles[slot] = null;
                    }
                } catch { }
            } else if (pv.HasLastParkedPos) {
                // Si el jugador pide su vehiculo desde lejos tras recargar partida, limpiar la posicion aparcada anterior
                // y programar limpieza de cualquier copia vieja en la plaza del piso franco para evitar duplicados.
                pv.PendingDuplicateCleanup = true;
                pv.CleanupModelName = pv.ModelName;
                pv.CleanupColor1Index = pv.Color1Index;
                pv.CleanupPosX = pv.LastParkedX;
                pv.CleanupPosY = pv.LastParkedY;
                pv.CleanupPosZ = pv.LastParkedZ;
                pv.HasLastParkedPos = false;
            }
            return true;
        }

        private bool SpawnPersonalVehicleDeliveryCrew(
            Vehicle veh,
            Vector3 spawnPos,
            bool isBike,
            bool fromPurchase,
            List<GuardContact> explicitCrew,
            out Ped driver,
            out GuardContact chosenContact,
            out List<Ped> spawnedPassengers,
            out List<GuardContact> passengerContacts,
            out bool isExternal) {
            driver = null;
            chosenContact = null;
            spawnedPassengers = new List<Ped>();
            passengerContacts = new List<GuardContact>();

            List<GuardContact> validCrew = new List<GuardContact>();
            if (!fromPurchase && explicitCrew != null && explicitCrew.Count > 0) {
                int freeSlots = GetRemainingGuardSlots();
                for (int i = 0; i < explicitCrew.Count && validCrew.Count < freeSlots; i++) {
                    GuardContact c = explicitCrew[i];
                    if (c == null || IsContactActive(c) || IsIncapacitated(c) || pendingCallContacts.Contains(c) || recruiterCallingContacts.Contains(c)) continue;
                    if (!validCrew.Contains(c)) validCrew.Add(c);
                }
            }

            List<GuardContact> extraContacts = new List<GuardContact>();
            if (validCrew.Count > 0) {
                int driverIdx = 0;
                for (int i = 0; i < validCrew.Count; i++) {
                    if (CanDoMechanic(validCrew[i])) { driverIdx = i; break; }
                }
                chosenContact = validCrew[driverIdx];
                for (int i = 0; i < validCrew.Count; i++) {
                    if (i != driverIdx) extraContacts.Add(validCrew[i]);
                }
            }

            isExternal = (chosenContact == null);
            if (!isExternal) {
                driver = SpawnPedWithFallback(new Model(chosenContact.ModelHash), spawnPos.Around(2.0f));
                if (Exists(driver) && !string.IsNullOrEmpty(chosenContact.AppearanceData)) {
                    ApplyPedAppearanceString(driver, chosenContact.AppearanceData);
                }
            } else {
                Model mechModel = new Model("M_Y_Mechanic_02");
                if (!mechModel.isValid) mechModel = new Model("M_M_Factory_01");
                driver = SpawnPedWithFallback(mechModel, spawnPos.Around(2.0f));
            }

            if (!Exists(driver)) return false;

            driver.isRequiredForMission = true;
            driver.BlockPermanentEvents = true;
            driver.RelationshipGroup = RelationshipGroup.Player;
            driver.WarpIntoVehicle(veh, VehicleSeat.Driver);

            if (!isExternal && extraContacts.Count > 0) {
                int maxPassSeats = 1;
                try { maxPassSeats = Math.Max(0, veh.PassengerSeats); } catch { maxPassSeats = isBike ? 1 : 3; }
                VehicleSeat[] seats = new VehicleSeat[] {
                    VehicleSeat.RightFront,
                    VehicleSeat.LeftRear,
                    VehicleSeat.RightRear
                };
                int seatCap = Math.Min(maxPassSeats, seats.Length);
                for (int i = 0; i < extraContacts.Count && spawnedPassengers.Count < seatCap; i++) {
                    GuardContact pc = extraContacts[i];
                    Ped pp = SpawnPedWithFallback(new Model(pc.ModelHash), spawnPos.Around(2.5f));
                    if (!Exists(pp)) continue;
                    if (!string.IsNullOrEmpty(pc.AppearanceData)) {
                        ApplyPedAppearanceString(pp, pc.AppearanceData);
                    }
                    pp.isRequiredForMission = true;
                    pp.BlockPermanentEvents = true;
                    pp.RelationshipGroup = RelationshipGroup.Player;
                    try { pp.WarpIntoVehicle(veh, seats[spawnedPassengers.Count]); } catch { }
                    spawnedPassengers.Add(pp);
                    passengerContacts.Add(pc);
                }
            }
            return true;
        }

        private void RequestPersonalVehicleDelivery(int slot, bool fromPurchase, List<GuardContact> explicitCrew) {
            PersonalVehicleData pv = GetPersonalSlot(slot);
            bool isBike = (slot == PersonalSlotBike) || (pv != null && pv.IsBike);
            if (pv == null || !pv.HasVehicle) {
                string typeText = isBike ? L("moto personal", "personal bike") : L("coche personal", "personal car");
                ShowMessage(L("No tienes " + typeText + ". Compra uno en cualquier Reclutador.", "You don't own a " + typeText + ". Buy one from any Recruiter."), 3200);
                return;
            }
            if (pv.IsDestroyed) {
                int recCost = CalculateVehicleRepairCost(null, pv.BaseValue, true);
                ShowMessage(L("Tu " + pv.DisplayName + " esta DESTRUIDO! Recuperalo por $" + recCost + " en F10 > Vehiculos.", "Your " + pv.DisplayName + " is DESTROYED! Recover it for $" + recCost + " in F10 > Vehicles."), 3800);
                return;
            }
            if (activeVehicleDelivery != null) {
                ShowMessage(L("Ya hay una entrega de vehiculo en camino.", "A vehicle delivery is already on the way."), 2600);
                return;
            }

            Vector3 playerPos = Vector3.Zero;
            try { playerPos = Player.Character.Position; } catch { return; }

            if (!PreparePersonalVehicleSlotForDelivery(slot, fromPurchase, pv, playerPos)) return;

            Vector3 spawnPos;
            float spawnHeading;
            if (!FindStreetSpawnFacingPoint(playerPos, 35.0f, 95.0f, 40.0f, out spawnPos, out spawnHeading)) {
                ShowMessage(L("No se encontro una calle despejada cercana para entregar tu vehiculo.", "No clear street found nearby to deliver your vehicle."), 3000);
                return;
            }

            Model vehModel = new Model(pv.ModelName);
            if (!vehModel.isValid) {
                ShowMessage(L("Modelo de vehiculo invalido: ", "Invalid vehicle model: ") + pv.ModelName, 3000);
                return;
            }

            Vehicle veh = null;
            Ped driver = null;
            List<Ped> spawnedPassengers = new List<Ped>();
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
                ApplyPersonalVehicleColors(veh, pv);
                if (pv.HasSavedExtras) ApplyVehicleExtrasMask(veh, pv.ExtrasMask);
                try {
                    veh.EngineHealth = ClampFloat(pv.EngineHealth, 350.0f, 1000.0f);
                    veh.Health = ClampInt(pv.BodyHealth, 350, 1000);
                } catch { }

                GuardContact chosenContact;
                List<GuardContact> passengerContacts;
                bool isExternal;
                if (!SpawnPersonalVehicleDeliveryCrew(veh, spawnPos, isBike, fromPurchase, explicitCrew, out driver, out chosenContact, out spawnedPassengers, out passengerContacts, out isExternal)) {
                    SafeDeleteVehicle(veh);
                    return;
                }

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
                del.SlotIndex = slot;
                del.FromPurchase = fromPurchase;
                del.Vehicle = veh;
                del.Driver = driver;
                del.DriverContact = chosenContact;
                del.Passengers = spawnedPassengers;
                del.PassengerContacts = passengerContacts;
                del.IsExternalMechanic = isExternal;
                del.TargetPos = dropPos;
                del.LastPos = spawnPos;
                del.ElapsedMs = 0.0;
                del.StuckMs = 0.0;
                try {
                    del.Blip = veh.AttachBlip();
                    if (del.Blip != null && del.Blip.Exists()) {
                        del.Blip.Icon = BlipIcon.Building_Garage;
                        del.Blip.Color = (slot == PersonalSlotBike) ? BlipColor.Orange : BlipColor.Cyan;
                        string delLabel = (slot == PersonalSlotBike) ? (L("Moto: ", "Bike: ") + pv.DisplayName) : pv.DisplayName;
                        SafeSetBlipName(del.Blip, delLabel);
                    }
                } catch { }

                activeVehicleDelivery = del;

                if (!isExternal) {
                    List<GuardContact> allArriving = new List<GuardContact>();
                    allArriving.Add(chosenContact);
                    for (int i = 0; i < passengerContacts.Count; i++) allArriving.Add(passengerContacts[i]);
                    if (allArriving.Count == 1) {
                        ShowMessage(chosenContact.Name + " (" + chosenContact.RoleName + ")" + L(" te trae tu " + pv.DisplayName + " y se unira al equipo...", " is bringing your " + pv.DisplayName + " and joining your squad..."), 4000);
                    } else {
                        ShowMessage(JoinContactNames(allArriving) + L(" te traen tu " + pv.DisplayName + " y se uniran al equipo...", " are bringing your " + pv.DisplayName + " and joining your squad..."), 4200);
                    }
                } else if (fromPurchase) {
                    string newWord = isBike ? L("tu nueva ", "your new ") : L("tu nuevo ", "your new ");
                    ShowMessage(L("El Mecanico del concesionario te trae ", "The dealership Mechanic is delivering ") + newWord + pv.DisplayName + "...", 3800);
                } else {
                    ShowMessage(L("El Mecanico externo (NPC) te trae tu " + pv.DisplayName + "...", "External Mechanic (NPC) is delivering your " + pv.DisplayName + "..."), 3800);
                }
            } catch {
                SafeDeletePed(driver);
                for (int i = 0; i < spawnedPassengers.Count; i++) SafeDeletePed(spawnedPassengers[i]);
                SafeDeleteVehicle(veh);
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
                if (d.Passengers != null) {
                    for (int i = 0; i < d.Passengers.Count; i++) {
                        Ped pp = d.Passengers[i];
                        if (Exists(pp)) {
                            try { pp.isRequiredForMission = false; pp.NoLongerNeeded(); } catch { }
                        }
                    }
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
                    if (d.Passengers != null) {
                        for (int i = 0; i < d.Passengers.Count; i++) {
                            Ped pp = d.Passengers[i];
                            if (!Exists(pp)) continue;
                            try {
                                pp.Task.ClearAll();
                                pp.Task.LeaveVehicle(d.Vehicle, true);
                            } catch { }
                        }
                    }
                }
                return;
            }

            // Esperar a que conductor y pasajeros salgan del vehiculo (o 2.8s max) para completar la entrega.
            bool stillInCar = false;
            try { stillInCar = Exists(d.Driver) && d.Driver.isInVehicle(d.Vehicle); } catch { }
            if (!stillInCar && d.Passengers != null) {
                for (int i = 0; i < d.Passengers.Count; i++) {
                    Ped pp = d.Passengers[i];
                    try {
                        if (Exists(pp) && pp.isInVehicle(d.Vehicle)) { stillInCar = true; break; }
                    } catch { }
                }
            }
            if (stillInCar && d.ElapsedMs < 2800.0) return;

            FinishPersonalVehicleDelivery(d);
        }

        private void FinishPersonalVehicleDelivery(PersonalVehicleDelivery d) {
            SafeDeleteBlip(d.Blip);
            activeVehicleDelivery = null;

            int slot = (d.SlotIndex == PersonalSlotBike) ? PersonalSlotBike : PersonalSlotCar;
            PersonalVehicleData pv = GetPersonalSlot(slot);
            bool isBike = (slot == PersonalSlotBike) || (pv != null && pv.IsBike);

            activePersonalVehicles[slot] = d.Vehicle;
            try {
                activePersonalVehicles[slot].isRequiredForMission = true;
                activePersonalVehicles[slot].PreviouslyOwnedByPlayer = true;
                activePersonalVehicles[slot].DoorLock = DoorLock.None;
            } catch { }
            EnsurePersonalVehicleBlip(slot, activePersonalVehicles[slot]);

            if (!d.IsExternalMechanic) {
                List<GuardContact> joinedContacts = new List<GuardContact>();
                GuardEntry driverGuard = null;

                if (Exists(d.Driver) && !d.Driver.isDead && d.DriverContact != null && GetRemainingGuardSlots() > 0 && !IsContactActive(d.DriverContact)) {
                    GiveGuardArsenal(d.Driver, d.DriverContact, true);
                    GuardEntry ge = ActivateGuardPed(d.Driver, d.DriverContact, false);
                    if (ge != null) {
                        try {
                            ge.Ped.BlockPermanentEvents = false;
                            EnsureGuardInPlayerGroup(ge, 6);
                        } catch { }
                        ApplyTacticToGuard(ge, currentTactic);
                        driverGuard = ge;
                        joinedContacts.Add(d.DriverContact);
                    }
                } else if (Exists(d.Driver) && !IsGuardActive(d.Driver)) {
                    try { d.Driver.isRequiredForMission = false; d.Driver.NoLongerNeeded(); } catch { }
                }

                if (d.Passengers != null && d.PassengerContacts != null) {
                    int pCount = Math.Min(d.Passengers.Count, d.PassengerContacts.Count);
                    for (int i = 0; i < pCount; i++) {
                        Ped pp = d.Passengers[i];
                        GuardContact pc = d.PassengerContacts[i];
                        if (Exists(pp) && !pp.isDead && pc != null && GetRemainingGuardSlots() > 0 && !IsContactActive(pc)) {
                            GiveGuardArsenal(pp, pc, true);
                            GuardEntry pge = ActivateGuardPed(pp, pc, false);
                            if (pge != null) {
                                try {
                                    pge.Ped.BlockPermanentEvents = false;
                                    EnsureGuardInPlayerGroup(pge, 6);
                                } catch { }
                                ApplyTacticToGuard(pge, currentTactic);
                                if (driverGuard == null) driverGuard = pge;
                                joinedContacts.Add(pc);
                            }
                        } else if (Exists(pp) && !IsGuardActive(pp)) {
                            try { pp.isRequiredForMission = false; pp.NoLongerNeeded(); } catch { }
                        }
                    }
                }

                if (driverGuard != null) {
                    GuardBanter(driverGuard, PickBanter(isBike ? BanterBikeDeliveryLines : BanterVehicleDeliveryLines), "GENERIC_HI");
                }
                if (joinedContacts.Count == 1) {
                    ShowMessage(joinedContacts[0].Name + L(" entrego tu " + pv.DisplayName + " y se unio al equipo.", " delivered your " + pv.DisplayName + " and joined the squad."), 3800);
                } else if (joinedContacts.Count > 1) {
                    ShowMessage(JoinContactNames(joinedContacts) + L(" entregaron tu " + pv.DisplayName + " y se unieron al equipo.", " delivered your " + pv.DisplayName + " and joined the squad."), 4000);
                }
            } else if (Exists(d.Driver) && !d.Driver.isDead) {
                string[] banterPool;
                if (isBike) {
                    banterPool = d.FromPurchase ? BanterMechanicBikePurchaseDeliveryLines : BanterMechanicBikeExternalDeliveryLines;
                } else {
                    banterPool = d.FromPurchase ? BanterMechanicPurchaseDeliveryLines : BanterMechanicExternalDeliveryLines;
                }
                string mechLine = PickBanter(banterPool);
                try {
                    d.Driver.isRequiredForMission = false;
                    d.Driver.BlockPermanentEvents = false;
                    d.Driver.Task.ClearAll();
                    d.Driver.Task.WanderAround();
                    d.Driver.SayAmbientSpeech(d.FromPurchase ? "GENERIC_HI" : "GENERIC_BYE");
                    d.Driver.NoLongerNeeded();
                } catch { }
                externalDeliveryTalkPed = d.Driver;
                externalDeliveryDialogue = mechLine;
                externalDeliveryDialogueMs = 4500.0;
                cachedExtDeliveryValid = false;
                try {
                    Vector3 dp = d.Driver.Position;
                    cachedExtDeliveryPos = new Vector3(dp.X, dp.Y, dp.Z + 1.05f);
                    cachedExtDeliveryValid = true;
                } catch { }
                ShowMessage(L("Mecanico: \"", "Mechanic: \"") + mechLine + "\"", 4200);
            }
        }

        private void UpdateExternalDeliveryDialogue(double deltaMs) {
            if (externalDeliveryDialogueMs <= 0.0) return;
            externalDeliveryDialogueMs -= deltaMs;
            if (externalDeliveryDialogueMs <= 0.0 || !Exists(externalDeliveryTalkPed) || externalDeliveryTalkPed.isDead) {
                externalDeliveryDialogueMs = 0.0;
                externalDeliveryTalkPed = null;
                externalDeliveryDialogue = "";
                cachedExtDeliveryValid = false;
                return;
            }
            try {
                Vector3 p = externalDeliveryTalkPed.Position;
                cachedExtDeliveryPos = new Vector3(p.X, p.Y, p.Z + 1.05f);
                cachedExtDeliveryValid = true;
            } catch {
                cachedExtDeliveryValid = false;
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
            if (IsAnyPersonalVehicle(v)) return false;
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

        private bool TryAdoptSavedPersonalVehicle(int slot, Vector3 playerPos, float maxSearchRadius) {
            PersonalVehicleData pv = GetPersonalSlot(slot);
            if (pv == null || !pv.HasVehicle || pv.IsDestroyed) return false;
            if ((activeVehicleDelivery != null && activeVehicleDelivery.SlotIndex == slot) || Exists(activePersonalVehicles[slot])) return false;

            Vehicle best = null;
            float bestDist = 9999f;

            // 1) Busqueda precisa en la ultima posicion guardada (plaza de aparcamiento del piso franco).
            if (pv.HasLastParkedPos) {
                Vector3 savedPos = new Vector3(pv.LastParkedX, pv.LastParkedY, pv.LastParkedZ);
                if (playerPos.DistanceTo(savedPos) <= Math.Max(maxSearchRadius, 85.0f)) {
                    try {
                        Vehicle[] nearSaved = World.GetVehicles(savedPos, 18.0f);
                        if (nearSaved != null) {
                            for (int i = 0; i < nearSaved.Length; i++) {
                                Vehicle cand = nearSaved[i];
                                if (!DoesVehicleMatchPersonalRecord(cand, pv.ModelName, pv.Color1Index, true)) continue;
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

            // 2) Respaldo para partidas antiguas (sin LastParkedPos aun): si Niko se sube a su vehiculo aparcado del mismo modelo y color.
            if (!Exists(best) && !pv.HasLastParkedPos) {
                try {
                    if (Player.Character.isInVehicle()) {
                        Vehicle cur = Player.Character.CurrentVehicle;
                        if (DoesVehicleMatchPersonalRecord(cur, pv.ModelName, pv.Color1Index, true)) {
                            best = cur;
                        }
                    }
                } catch { }
            }

            if (!Exists(best)) return false;

            activePersonalVehicles[slot] = best;
            try {
                best.isRequiredForMission = true;
                best.PreviouslyOwnedByPlayer = true;
                best.DoorLock = DoorLock.None;
                Vector3 bp = best.Position;
                pv.HasLastParkedPos = true;
                pv.LastParkedX = bp.X;
                pv.LastParkedY = bp.Y;
                pv.LastParkedZ = bp.Z;
            } catch { }
            pv.PendingDuplicateCleanup = false;
            EnsurePersonalVehicleBlip(slot, best);
            return true;
        }

        private void TryCleanupPendingParkedDuplicate(int slot, Vector3 playerPos) {
            PersonalVehicleData pv = GetPersonalSlot(slot);
            if (pv == null || !pv.PendingDuplicateCleanup) return;
            if (repairStage != RepairStage.None) return;
            if (string.IsNullOrEmpty(pv.CleanupModelName)) {
                pv.PendingDuplicateCleanup = false;
                return;
            }

            Vector3 cleanPos = new Vector3(pv.CleanupPosX, pv.CleanupPosY, pv.CleanupPosZ);
            float distToSpot = playerPos.DistanceTo(cleanPos);
            if (distToSpot > 60.0f) return;

            bool deletedAny = false;
            try {
                Vehicle[] nearSpot = World.GetVehicles(cleanPos, 16.0f);
                if (nearSpot != null) {
                    for (int i = 0; i < nearSpot.Length; i++) {
                        Vehicle cand = nearSpot[i];
                        if (!DoesVehicleMatchPersonalRecord(cand, pv.CleanupModelName, pv.CleanupColor1Index, true)) continue;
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
                pv.PendingDuplicateCleanup = false;
            }
        }

        private bool TryFindAdjacentClearParkingSpot(Vector3 savedPos, float savedHeading, bool isBike, out Vector3 clearPos) {
            clearPos = Vector3.Zero;
            float fx, fy;
            HeadingToForward2D(savedHeading, out fx, out fy);
            float rx = fy;
            float ry = -fx;

            float clearRadius = isBike ? 1.15f : 2.6f;
            float[] sideDists = isBike ? new float[] { 1.6f, -1.6f, 2.4f, -2.4f } : new float[] { 3.0f, -3.0f, 4.2f, -4.2f };
            float[] fwdDists = isBike ? new float[] { 0.0f, 2.2f, -2.2f, 3.6f, -3.6f } : new float[] { 0.0f, 5.2f, -5.2f };

            for (int fi = 0; fi < fwdDists.Length; fi++) {
                for (int si = 0; si < sideDists.Length; si++) {
                    float f = fwdDists[fi];
                    float s = sideDists[si];
                    Vector3 cand = new Vector3(
                        savedPos.X + (fx * f) + (rx * s),
                        savedPos.Y + (fy * f) + (ry * s),
                        savedPos.Z);
                    float gz = -999.0f;
                    try { gz = World.GetGroundZ(new Vector3(cand.X, cand.Y, cand.Z + 2.0f)); } catch { }
                    if (gz <= -50.0f || Math.Abs(gz - savedPos.Z) > 2.5f) continue;
                    Vector3 testPos = new Vector3(cand.X, cand.Y, gz + 0.25f);
                    Vehicle blocker = null;
                    try { blocker = World.GetClosestVehicle(testPos, clearRadius); } catch { }
                    if (Exists(blocker)) continue;
                    clearPos = testPos;
                    return true;
                }
            }
            return false;
        }

        private bool TryRestoreParkedPersonalVehicle(int slot, Vector3 playerPos) {
            PersonalVehicleData pv = GetPersonalSlot(slot);
            if (pv == null || !pv.HasVehicle || pv.IsDestroyed || !pv.HasLastParkedPos) return false;
            if ((activeVehicleDelivery != null && activeVehicleDelivery.SlotIndex == slot) || Exists(activePersonalVehicles[slot])) return false;
            if (IsPlayerInInterior()) return false;

            Vector3 savedPos = new Vector3(pv.LastParkedX, pv.LastParkedY, pv.LastParkedZ);
            if (playerPos.DistanceTo(savedPos) > 75.0f) return false;

            // Verificar que el suelo en el aparcamiento ya tenga colision cargada.
            float gz = -999.0f;
            try { gz = World.GetGroundZ(new Vector3(savedPos.X, savedPos.Y, savedPos.Z + 2.0f)); } catch { }
            if (gz <= -50.0f) return false;

            Vector3 spawnPos = new Vector3(savedPos.X, savedPos.Y, gz + 0.25f);
            float spawnHeading = pv.LastParkedHeading;

            // Radio compacto (1.15m en moto / 2.6m en coche) para permitir aparcar dos vehiculos muy cerca en la misma plaza.
            // Si otro vehiculo ocupa exactamente el punto, buscar primero un hueco pegado en la misma plaza antes de buscar calle cercana.
            float blockRadius = pv.IsBike ? 1.15f : 2.6f;
            try {
                Vehicle blocking = World.GetClosestVehicle(spawnPos, blockRadius);
                if (Exists(blocking)) {
                    Vector3 adjPos;
                    if (TryFindAdjacentClearParkingSpot(savedPos, spawnHeading, pv.IsBike, out adjPos)) {
                        spawnPos = adjPos;
                    } else {
                        Vector3 altPos;
                        float altHeading;
                        if (TryFindOpenRoadNode(spawnPos, 4.0f, 22.0f, true, out altPos, out altHeading)) {
                            spawnPos = new Vector3(altPos.X, altPos.Y, altPos.Z + 0.25f);
                            spawnHeading = altHeading;
                        } else {
                            return false;
                        }
                    }
                }
            } catch { }

            try {
                Model vehModel = new Model(pv.ModelName);
                if (!vehModel.isValid) return false;
                Vehicle v = World.CreateVehicle(vehModel, spawnPos);
                if (!Exists(v)) return false;
                v.Heading = spawnHeading;
                try { GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", v); } catch { }
                ApplyPersonalVehicleColors(v, pv);
                if (pv.HasSavedExtras) ApplyVehicleExtrasMask(v, pv.ExtrasMask);
                try {
                    v.EngineHealth = ClampFloat(pv.EngineHealth, 350.0f, 1000.0f);
                    v.Health = ClampInt(pv.BodyHealth, 350, 1000);
                } catch { }
                v.isRequiredForMission = true;
                v.PreviouslyOwnedByPlayer = true;
                v.DoorLock = DoorLock.None;

                activePersonalVehicles[slot] = v;
                pv.PendingDuplicateCleanup = false;
                EnsurePersonalVehicleBlip(slot, v);
                return true;
            } catch {
                return false;
            }
        }

        private void UpdatePersonalVehicleState(double deltaMs) {
            bool anyOwned = GetPersonalSlot(PersonalSlotCar).HasVehicle || GetPersonalSlot(PersonalSlotBike).HasVehicle;
            if (!anyOwned) return;
            personalVehScanMs += deltaMs;
            if (personalVehScanMs < 500.0) return;
            personalVehScanMs = 0.0;

            Vector3 playerPos = Vector3.Zero;
            try { playerPos = Player.Character.Position; } catch { }

            for (int slot = 0; slot < 2; slot++) {
                UpdatePersonalVehicleSlotState(slot, playerPos);
            }
        }

        private void UpdatePersonalVehicleSlotState(int slot, Vector3 playerPos) {
            PersonalVehicleData pv = GetPersonalSlot(slot);
            if (pv == null || !pv.HasVehicle) return;

            // Limpiar copia duplicada pendiente en piso franco si Niko vuelve a pasar por alli.
            if (pv.PendingDuplicateCleanup && playerPos != Vector3.Zero) {
                TryCleanupPendingParkedDuplicate(slot, playerPos);
            }

            Vehicle activeVeh = activePersonalVehicles[slot];
            if (!Exists(activeVeh)) {
                SafeDeleteBlip(personalVehicleBlips[slot]);
                personalVehicleBlips[slot] = null;
                activePersonalVehicles[slot] = null;
                // Al recargar partida: primero adoptar si ya existe en el mundo; si GTA IV no lo guardo por ser vehiculo de script,
                // restaurarlo exactamente donde quedo aparcado al acercarse (cero duplicados).
                bool deliveringThisSlot = (activeVehicleDelivery != null && activeVehicleDelivery.SlotIndex == slot);
                if (!pv.IsDestroyed && !deliveringThisSlot && playerPos != Vector3.Zero) {
                    if (!TryAdoptSavedPersonalVehicle(slot, playerPos, 75.0f)) {
                        TryRestoreParkedPersonalVehicle(slot, playerPos);
                    }
                }
                return;
            }

            if (pv.IsDestroyed) return;

            bool dead = false;
            bool inWater = false;
            try {
                if (!activeVeh.isAlive || activeVeh.isOnFire || activeVeh.EngineHealth <= -350.0f) {
                    dead = true;
                }
                if (!dead) {
                    inWater = GTA.Native.Function.Call<bool>("IS_CAR_IN_WATER", activeVeh);
                }
            } catch { }

            if (dead || inWater) {
                pv.IsDestroyed = true;
                pv.EngineHealth = 0.0f;
                pv.BodyHealth = 0;
                pv.HasLastParkedPos = false;
                SafeDeleteBlip(personalVehicleBlips[slot]);
                personalVehicleBlips[slot] = null;
                try { activeVeh.isRequiredForMission = false; } catch { }
                int recCost = CalculateVehicleRepairCost(null, pv.BaseValue, true);
                ShowMessage(L("Tu " + pv.DisplayName + " fue DESTRUIDO! Llama al taller para recuperarlo ($" + recCost + ") en F10 > Vehiculos.", "Your " + pv.DisplayName + " was DESTROYED! Recover it ($" + recCost + ") in F10 > Vehicles."), 5000);
                return;
            }

            try {
                pv.EngineHealth = ClampFloat(activeVeh.EngineHealth, 0.0f, 1000.0f);
                pv.BodyHealth = ClampInt(activeVeh.Health, 0, 1000);
                Vector3 vPos = activeVeh.Position;
                pv.HasLastParkedPos = true;
                pv.LastParkedX = vPos.X;
                pv.LastParkedY = vPos.Y;
                pv.LastParkedZ = vPos.Z;
                pv.LastParkedHeading = activeVeh.Heading;
                int curC1 = activeVeh.Color.Index;
                if (curC1 >= 0) pv.Color1Index = curC1;
                if (!pv.HasSavedExtras) {
                    pv.ExtrasMask = ReadVehicleExtrasMask(activeVeh);
                    pv.HasSavedExtras = true;
                }
            } catch { }
            EnsurePersonalVehicleBlip(slot, activeVeh);
        }

        private void RecoverDestroyedPersonalVehicle(int slot) {
            PersonalVehicleData pv = GetPersonalSlot(slot);
            if (pv == null || !pv.HasVehicle || !pv.IsDestroyed) return;
            int cost = CalculateVehicleRepairCost(null, pv.BaseValue, true);
            if (!CanAfford(cost)) return;

            Player.Money -= cost;
            pv.IsDestroyed = false;
            pv.EngineHealth = 1000.0f;
            pv.BodyHealth = 1000;
            pv.HasLastParkedPos = false;

            if (Exists(activePersonalVehicles[slot])) {
                try {
                    activePersonalVehicles[slot].isRequiredForMission = false;
                    activePersonalVehicles[slot].Delete();
                } catch { }
                activePersonalVehicles[slot] = null;
            }
            SafeDeleteBlip(personalVehicleBlips[slot]);
            personalVehicleBlips[slot] = null;

            ShowMessage(L("Taller: tu " + pv.DisplayName + " fue reconstruido (-$" + cost + "). Ya puedes pedir que te lo traigan.", "Shop: your " + pv.DisplayName + " has been rebuilt (-$" + cost + "). Ready for delivery."), 4200);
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

            int extCost = CalculateVehicleRepairCost(target, GetPersonalVehicleBaseValueForEntity(target), false);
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
                ShowMessage(L("Deten el vehiculo por completo antes de pedir al Mecanico que lo repare.", "Stop the vehicle completely before asking the Mechanic to repair it."), 2800);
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
                int fullCost = CalculateVehicleRepairCost(targetVeh, GetPersonalVehicleBaseValueForEntity(targetVeh), false);
                partsCost = Math.Max(60, (int)Math.Round(fullCost * 0.35));
                if (!CanAfford(partsCost)) return;
            }

            repairIsExternal = false;
            repairGuard = mech;
            repairTargetVehicle = targetVeh;
            repairTargetLockedByUs = !IsAnyPersonalVehicle(targetVeh);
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

            GuardBanter(mech, PickBanter(IsBikeVehicle(targetVeh) ? BanterMechanicBikeRepairStartLines : BanterMechanicRepairStartLines), "GENERIC_YES");
            string costTag = useKit
                ? L(" (1 kit)", " (1 kit)")
                : (L(" (sin kits: piezas $", " (no kits: parts $") + partsCost + ")");
            ShowMessage(mech.Contact.Name + L(" va a revisar el motor", " is heading to check the engine") + costTag + "...", 2800);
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
            int cost = CalculateVehicleRepairCost(targetVeh, GetPersonalVehicleBaseValueForEntity(targetVeh), false);
            if (cost <= 0) {
                ShowMessage(L("Este vehiculo no necesita reparacion.", "This vehicle doesn't need repair."), 2200);
                return;
            }
            if (!CanAfford(cost)) return;

            Vector3 vPos = Vector3.Zero;
            try { vPos = targetVeh.Position; } catch { return; }

            Vector3 spawnPos;
            float spawnH;
            if (!FindStreetSpawnFacingPoint(vPos, 32.0f, 85.0f, 35.0f, out spawnPos, out spawnH)) {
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
                repairTargetLockedByUs = !IsAnyPersonalVehicle(targetVeh);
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

            int pSlot = FindPersonalVehicleSlotForEntity(v);
            if (pSlot >= 0) {
                PersonalVehicleData pv = GetPersonalSlot(pSlot);
                if (pv != null && pv.HasVehicle) {
                    pv.EngineHealth = 1000.0f;
                    pv.BodyHealth = 1000;
                    pv.IsDestroyed = false;
                }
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
            if (repairTargetLockedByUs && Exists(repairTargetVehicle) && !IsAnyPersonalVehicle(repairTargetVehicle)) {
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
                if (repairTargetLockedByUs && !IsAnyPersonalVehicle(repairTargetVehicle)) {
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
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu del Reclutador.", "Return to Recruiter menu."), true, () => NavigateMenuTo("fixer_main"), System.Drawing.Color.FromArgb(255, 200, 212, 226));
            if (activeFixerZone == null) return;

            FixerZone zone = activeFixerZone;
            List<VehicleCatalogItem> list;
            if (!fixerVehicleCatalog.TryGetValue(zone.Id, out list) || list == null || list.Count == 0) {
                AddMenuEntry(L("(Sin vehiculos en esta zona)", "(No vehicles in this zone)"), "", false, null);
                return;
            }

            int playerCash = cachedMenuPlayerMoney;
            try {
                playerCash = Player.Money;
                cachedMenuPlayerMoney = playerCash;
            } catch { }

            VehicleColorOption col = GetSelectedVehicleColor();
            string colorName = useEnglish ? col.NameEn : col.NameEs;
            PersonalVehicleData carSlot = GetPersonalSlot(PersonalSlotCar);
            PersonalVehicleData bikeSlot = GetPersonalSlot(PersonalSlotBike);
            int carTradeIn = GetPersonalVehicleTradeInValue(PersonalSlotCar);
            int bikeTradeIn = GetPersonalVehicleTradeInValue(PersonalSlotBike);

            StringBuilder colorInfo = new StringBuilder();
            colorInfo.Append(L("Usa Izquierda / Derecha (o NumPad4 / NumPad6) para cambiar el color antes de comprar.\nGaraje: Niko puede tener 1 coche y 1 moto personal a la vez.\nConsejo: puedes elegir el lugar exacto de esta vista previa 3D en F10 > Ajustes del mod > Fijar punto de showroom.", "Use Left / Right (or NumPad4 / NumPad6) to change paint color before buying.\nGarage: Niko can own 1 personal car and 1 personal bike at once.\nTip: set your own 3D showroom spot anytime via F10 > Mod Settings > Set showroom spot here."));
            if (carSlot.HasVehicle) {
                colorInfo.Append(L("\n\nCoche actual: ", "\n\nCurrent car: ") + carSlot.DisplayName + L(" (intercambio: -$", " (trade-in: -$") + carTradeIn + ")");
            }
            if (bikeSlot.HasVehicle) {
                colorInfo.Append(L("\nMoto actual: ", "\nCurrent bike: ") + bikeSlot.DisplayName + L(" (intercambio: -$", " (trade-in: -$") + bikeTradeIn + ")");
            }

            AddMenuEntry(
                L("Color elegido: < ", "Selected color: < ") + colorName + " >",
                colorInfo.ToString(),
                false,
                null,
                GetColorSwatchDisplayColor(col.Color));

            for (int i = 0; i < list.Count; i++) {
                VehicleCatalogItem item = list[i];
                int itemSlot = GetPersonalVehicleSlotForBike(item.IsBike);
                PersonalVehicleData slotData = GetPersonalSlot(itemSlot);
                int tradeIn = GetPersonalVehicleTradeInValue(itemSlot);
                int netCost = Math.Max(0, item.BasePrice - tradeIn);
                bool ownedSame = slotData.HasVehicle && string.Equals(slotData.ModelName, item.ModelName, StringComparison.OrdinalIgnoreCase);
                bool affordable = (playerCash >= netCost);
                string tag = ownedSame ? L(" [ACTUAL]", " [OWNED]") : "";
                string label = item.DisplayName + " ($" + netCost.ToString("N0", CultureInfo.InvariantCulture) + ")" + tag;

                StringBuilder info = new StringBuilder();
                info.AppendLine(item.DisplayName + " — " + item.Category);
                string specs = BuildVehicleSpecsBlock(item);
                if (!string.IsNullOrEmpty(specs)) {
                    info.AppendLine(specs);
                }
                if (tradeIn > 0) {
                    info.AppendLine(L("Catalogo: $", "Catalog: $") + item.BasePrice + L(" | Intercambio: -$", " | Trade-in: -$") + tradeIn + L(" | Total: $", " | Net: $") + netCost);
                } else {
                    info.AppendLine(L("Precio: $", "Price: $") + item.BasePrice + L(" | Recuperacion destruido: $", " | Destroyed recovery: $") + CalculateVehicleRepairCost(null, item.BasePrice, true));
                }
                info.Append(L("Color: ", "Color: ") + colorName + L(" (Izq/Der cambia en vivo)", " (Left/Right live preview)"));

                System.Drawing.Color rowCol = ownedSame
                    ? System.Drawing.Color.FromArgb(255, 130, 255, 160)
                    : (affordable ? System.Drawing.Color.FromArgb(255, 245, 250, 255) : System.Drawing.Color.FromArgb(255, 190, 155, 155));

                VehicleCatalogItem captured = item;
                AddMenuEntry(
                    label,
                    info.ToString(),
                    true,
                    () => BuyPersonalVehicleFromRecruiter(zone, captured),
                    rowCol,
                    slotData.HasVehicle);
            }
        }

        private void AddPersonalVehicleSlotMenuEntries(int slot) {
            PersonalVehicleData pv = GetPersonalSlot(slot);
            bool isBikeSlot = (slot == PersonalSlotBike);
            string slotTag = isBikeSlot ? L("[MOTO] ", "[BIKE] ") : L("[COCHE] ", "[CAR] ");

            if (pv == null || !pv.HasVehicle) {
                AddMenuEntry(
                    slotTag + (isBikeSlot ? L("Sin moto personal", "No personal bike") : L("Sin coche personal", "No personal car")),
                    isBikeSlot
                        ? L("Todavia no tienes moto personal.\nVisita cualquier Reclutador en el mapa y compra una moto en 'Vehiculos' (no reemplaza tu coche).", "You don't own a personal bike yet.\nVisit any Recruiter on the map and buy a bike in 'Vehicles' (does not replace your car).")
                        : L("Todavia no tienes coche personal.\nVisita cualquier Reclutador en el mapa y compra un coche en 'Vehiculos' (no reemplaza tu moto).", "You don't own a personal car yet.\nVisit any Recruiter on the map and buy a car in 'Vehicles' (does not replace your bike)."),
                    false,
                    null,
                    System.Drawing.Color.FromArgb(255, 215, 190, 135));
                return;
            }

            Vehicle activeVeh = activePersonalVehicles[slot];
            string statusText = pv.IsDestroyed
                ? L("DESTRUIDO (requiere recuperacion)", "DESTROYED (needs recovery)")
                : (Exists(activeVeh)
                    ? L("En la ciudad (marcado en el mapa)", "In the world (marked on map)")
                    : (pv.HasLastParkedPos
                        ? L("Aparcado (reaparece al acercarte o pide entrega)", "Parked (restores nearby or call delivery)")
                        : L("En garaje (listo para entrega)", "In garage (ready for delivery)")));

            StringBuilder stInfo = new StringBuilder();
            stInfo.AppendLine(L("Slot: ", "Slot: ") + (isBikeSlot ? L("Moto personal", "Personal bike") : L("Coche personal", "Personal car")));
            stInfo.AppendLine(L("Modelo: ", "Model: ") + pv.DisplayName + " ($" + pv.BaseValue.ToString("N0", CultureInfo.InvariantCulture) + ")");
            stInfo.AppendLine(L("Estado: ", "Status: ") + statusText);
            if (!pv.IsDestroyed) {
                int hpPct = ClampInt((int)Math.Round(pv.EngineHealth / 10.0f), 0, 100);
                stInfo.AppendLine(L("Motor: ", "Engine: ") + hpPct + "%");
                if (pv.HasLastParkedPos) {
                    stInfo.AppendLine(L("Coords aparcado: ", "Parked coords: ") + pv.LastParkedX.ToString("0", CultureInfo.InvariantCulture) + ", " + pv.LastParkedY.ToString("0", CultureInfo.InvariantCulture));
                }
            }
            stInfo.AppendLine(L("Ranura guardada: ", "Save slot: ") + activeRosterSlot);

            AddMenuEntry(
                slotTag + pv.DisplayName + " [" + (pv.IsDestroyed ? L("DESTRUIDO", "DESTROYED") : L("OK", "OK")) + "]",
                stInfo.ToString(),
                false,
                null,
                pv.IsDestroyed ? System.Drawing.Color.FromArgb(255, 255, 130, 130) : System.Drawing.Color.FromArgb(255, 160, 240, 255));

            int capturedSlot = slot;
            if (pv.IsDestroyed) {
                int recCost = CalculateVehicleRepairCost(null, pv.BaseValue, true);
                AddMenuEntry(
                    (isBikeSlot ? L("  Recuperar moto destruida ($", "  Recover destroyed bike ($") : L("  Recuperar coche destruido ($", "  Recover destroyed car ($")) + recCost.ToString("N0", CultureInfo.InvariantCulture) + ")",
                    L("Paga al taller para reconstruir tu " + pv.DisplayName + " (" + destroyedRecoveryPct + "% del valor real) y volver a tenerlo disponible.", "Pay the shop to rebuild your " + pv.DisplayName + " (" + destroyedRecoveryPct + "% of real value) so you can call it again."),
                    true,
                    () => { RecoverDestroyedPersonalVehicle(capturedSlot); BuildMenuEntries(); },
                    System.Drawing.Color.FromArgb(255, 255, 200, 110),
                    true);
            } else {
                int seatCap = GetPersonalVehicleSeatCapacity(pv);
                int maxCrew = Math.Min(Math.Min(GetRemainingGuardSlots(), seatCap), maxGuards);
                string crewHint = (maxCrew > 0)
                    ? L("Elige quien lo trae: el Mecanico externo (NPC, entrega y se va) o de 1 a " + maxCrew + " companero(s) de tu agenda (llegaran juntos en el vehiculo y se uniran al equipo).", "Choose who delivers it: External Mechanic (NPC, drops it off and leaves) or 1-" + maxCrew + " roster guard(s) who arrive inside and join your squad.")
                    : L("Elige entrega con el Mecanico externo (NPC, entrega y se va). Tu equipo esta lleno para sumar companeros.", "Choose delivery via External Mechanic (NPC, drops it off and leaves). Your squad is currently full.");
                AddMenuEntry(
                    isBikeSlot ? L("  Pedir entrega de mi moto", "  Call my bike delivery") : L("  Pedir entrega de mi coche", "  Call my car delivery"),
                    crewHint + L("\nPlazas del vehiculo: ", "\nVehicle seats: ") + seatCap + L("\n(No borra ni mueve tu otro vehiculo personal aparcado.)", "\n(Does not delete or move your other parked personal vehicle.)"),
                    true,
                    () => {
                        pendingDeliverySlot = capturedSlot;
                        deliveryQueuedContactIds.Clear();
                        NavigateMenuTo("personal_vehicle_delivery");
                    },
                    System.Drawing.Color.FromArgb(255, 140, 255, 165));
            }
        }

        private string BuildQueuedDeliveryNames(List<GuardContact> res) {
            List<GuardContact> picked = new List<GuardContact>();
            for (int i = 0; i < deliveryQueuedContactIds.Count; i++) {
                int qid = deliveryQueuedContactIds[i];
                for (int r = 0; r < res.Count; r++) {
                    if (res[r].Id == qid) { picked.Add(res[r]); break; }
                }
            }
            return JoinContactNames(picked);
        }

        private void ToggleDeliveryContactSelection(int contactId, int maxCrew) {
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
            if (deliveryQueuedContactIds.Contains(contactId)) {
                deliveryQueuedContactIds.Remove(contactId);
                BuildMenuEntries();
                return;
            }
            int freeSlots = GetRemainingGuardSlots();
            if (freeSlots <= 0) {
                HasFreeSlot();
                return;
            }
            if (maxCrew <= 1 && deliveryQueuedContactIds.Count == 0) {
                List<GuardContact> single = new List<GuardContact>();
                single.Add(target);
                deliveryQueuedContactIds.Clear();
                CloseMenu();
                RequestPersonalVehicleDelivery(pendingDeliverySlot, false, single);
                return;
            }
            if (deliveryQueuedContactIds.Count >= maxCrew) {
                ShowMessage(L("Maximo " + maxCrew + " companero(s) en este vehiculo. Pulsa 'Pedir entrega con seleccionados' arriba.", "Max " + maxCrew + " guard(s) in this vehicle. Select 'Deliver with selected' above."), 2800);
                return;
            }
            deliveryQueuedContactIds.Add(contactId);
            BuildMenuEntries();
        }

        private void DispatchSelectedDeliveryContacts() {
            if (deliveryQueuedContactIds.Count == 0) return;
            List<GuardContact> res = GetReserveContacts();
            List<GuardContact> batch = new List<GuardContact>();
            for (int i = 0; i < deliveryQueuedContactIds.Count; i++) {
                int qid = deliveryQueuedContactIds[i];
                for (int r = 0; r < res.Count; r++) {
                    if (res[r].Id == qid && !IsIncapacitated(res[r])) {
                        batch.Add(res[r]);
                        break;
                    }
                }
            }
            deliveryQueuedContactIds.Clear();
            if (batch.Count == 0) {
                BuildMenuEntries();
                return;
            }
            CloseMenu();
            RequestPersonalVehicleDelivery(pendingDeliverySlot, false, batch);
        }

        private void DispatchBatchAvailableDeliveryContacts(int maxToBring) {
            List<GuardContact> res = GetReserveContacts();
            List<GuardContact> batch = new List<GuardContact>();
            // Priorizar Mecanico primero, luego el resto disponibles hasta llenar plazas.
            for (int i = 0; i < res.Count && batch.Count < maxToBring; i++) {
                if (!IsIncapacitated(res[i]) && CanDoMechanic(res[i])) batch.Add(res[i]);
            }
            for (int i = 0; i < res.Count && batch.Count < maxToBring; i++) {
                if (!IsIncapacitated(res[i]) && !batch.Contains(res[i])) batch.Add(res[i]);
            }
            deliveryQueuedContactIds.Clear();
            if (batch.Count == 0) return;
            CloseMenu();
            RequestPersonalVehicleDelivery(pendingDeliverySlot, false, batch);
        }

        private void BuildPersonalVehicleDeliveryMenuEntries() {
            PersonalVehicleData pv = GetPersonalSlot(pendingDeliverySlot);
            if (pv == null || !pv.HasVehicle || pv.IsDestroyed) {
                deliveryQueuedContactIds.Clear();
                NavigateMenuTo("personal_vehicle");
                return;
            }

            List<GuardContact> res = GetReserveContacts();
            for (int k = deliveryQueuedContactIds.Count - 1; k >= 0; k--) {
                int qid = deliveryQueuedContactIds[k];
                bool valid = false;
                for (int r = 0; r < res.Count; r++) {
                    if (res[r].Id == qid && !IsIncapacitated(res[r])) { valid = true; break; }
                }
                if (!valid) deliveryQueuedContactIds.RemoveAt(k);
            }

            int seatCap = GetPersonalVehicleSeatCapacity(pv);
            int freeSlots = GetRemainingGuardSlots();
            int maxCrew = Math.Min(Math.Min(freeSlots, seatCap), maxGuards);
            int availCount = 0;
            for (int i = 0; i < res.Count; i++) {
                if (!IsIncapacitated(res[i])) availCount++;
            }

            int capturedSlot = pendingDeliverySlot;
            string vehWord = pv.IsBike ? L("moto", "bike") : L("coche", "car");

            AddMenuEntry(
                L("< Volver a Mis vehiculos", "< Back to My vehicles"),
                L("Volver a la lista de tus vehiculos personales.", "Return to your personal vehicles list."),
                true,
                () => { deliveryQueuedContactIds.Clear(); NavigateMenuTo("personal_vehicle"); },
                System.Drawing.Color.FromArgb(255, 200, 212, 226));

            AddMenuEntry(
                L("Mecanico externo (NPC) - solo entrega", "External Mechanic (NPC) - delivery only"),
                L("Vehiculo: ", "Vehicle: ") + pv.DisplayName
                    + L("\nConductor: Mecanico externo (NPC)\nCoste: Gratis\n\nEl Mecanico del taller conduce tu " + vehWord + " hasta tu posicion, te entrega las llaves y se marcha a pie.\nNo ocupa hueco en tu equipo.", "\nDriver: External Mechanic (NPC)\nCost: Free\n\nThe shop Mechanic drives your " + vehWord + " to you, hands over the keys, and leaves on foot.\nDoes not use any squad slot."),
                true,
                () => { deliveryQueuedContactIds.Clear(); CloseMenu(); RequestPersonalVehicleDelivery(capturedSlot, false, null); },
                System.Drawing.Color.FromArgb(255, 255, 218, 120));

            if (deliveryQueuedContactIds.Count > 0) {
                string qNames = BuildQueuedDeliveryNames(res);
                AddMenuEntry(
                    L("Pedir entrega con seleccionados (", "Deliver with selected (") + deliveryQueuedContactIds.Count + "/" + Math.Max(1, maxCrew) + ")",
                    L("Vehiculo: ", "Vehicle: ") + pv.DisplayName + " (" + seatCap + L(" plazas)", " seats)")
                        + L("\nTripulacion elegida: ", "\nSelected crew: ") + qNames
                        + L("\n\nLlegaran juntos en tu " + vehWord + " (si elegiste un Mecanico, el conducira) y todos se uniran al equipo al llegar.", "\n\nThey will arrive together in your " + vehWord + " (Mechanic drives if selected) and all join your squad upon arrival."),
                    true,
                    DispatchSelectedDeliveryContacts,
                    System.Drawing.Color.FromArgb(255, 120, 255, 145));

                AddMenuEntry(
                    L("Limpiar seleccion", "Clear selection"),
                    L("Desmarca todos los companeros elegidos para esta entrega.", "Clear all selected companions for this delivery."),
                    true,
                    () => { deliveryQueuedContactIds.Clear(); BuildMenuEntries(); },
                    System.Drawing.Color.FromArgb(255, 255, 190, 130));
            } else {
                int quickBatch = Math.Min(availCount, maxCrew);
                if (quickBatch >= 2) {
                    AddMenuEntry(
                        L("Traer con equipo disponible (", "Bring with available squad (") + quickBatch + L(" en vehiculo)", " in vehicle)"),
                        L("Envia a los " + quickBatch + " primeros companeros disponibles de tu agenda (priorizando tu Mecanico al volante) dentro de tu " + pv.DisplayName + ".", "Dispatches the first " + quickBatch + " available roster guards (prioritizing your Mechanic as driver) inside your " + pv.DisplayName + "."),
                        true,
                        () => DispatchBatchAvailableDeliveryContacts(quickBatch),
                        System.Drawing.Color.FromArgb(255, 130, 235, 255));
                }
            }

            if (res.Count == 0) {
                AddMenuEntry(
                    L("(Sin companeros en agenda)", "(No reserve contacts)"),
                    L("No tienes companeros en reserva.\nPuedes usar 'Mecanico externo (NPC)' arriba para recibir tu " + vehWord + ".", "You have no reserve contacts.\nUse 'External Mechanic (NPC)' above to get your " + vehWord + " delivered."),
                    false,
                    null,
                    System.Drawing.Color.FromArgb(255, 190, 198, 210));
                return;
            }

            for (int i = 0; i < res.Count; i++) {
                GuardContact c = res[i];
                int capturedId = c.Id;
                int capturedMax = maxCrew;
                bool queued = deliveryQueuedContactIds.Contains(c.Id);
                bool incap = IsIncapacitated(c);
                string remaining = incap ? FormatRemaining(GetIncapacitatedRemaining(c)) : "";
                string lvTag = enableLevels ? (" Lv." + ClampInt(c.Level, 1, maxLevel)) : "";
                string stateTag = incap ? (" [INCAP " + remaining + "]") : (queued ? L(" [ELEGIDO]", " [SELECTED]") : "");
                string label = (i + 1) + ". " + c.Name + lvTag + " (" + c.RoleName + ")" + stateTag;

                string armas = BuildContactWeaponsText(c);
                string headerNote;
                if (incap) {
                    headerNote = L("Estado: INCAPACITADO\nDisponible en: " + remaining + "\nNo puede entregar el vehiculo hasta recuperarse.", "Status: INCAPACITATED\nAvailable in: " + remaining + "\nCannot deliver until recovered.");
                } else if (maxCrew <= 0) {
                    headerNote = L("Equipo lleno (" + activeGuards.Count + "/" + maxGuards + ").\nUsa 'Mecanico externo (NPC)' arriba o despide a un guardia activo.", "Squad full (" + activeGuards.Count + "/" + maxGuards + ").\nUse 'External Mechanic (NPC)' above or dismiss an active guard.");
                } else if (maxCrew == 1) {
                    headerNote = L("Enter: pedir que " + c.Name + " te traiga tu " + pv.DisplayName + " y se una al equipo (1 hueco libre).", "Enter: have " + c.Name + " deliver your " + pv.DisplayName + " and join your squad (1 slot free).");
                } else {
                    headerNote = L("Enter: marcar/desmarcar para traer tu " + pv.DisplayName + " (hasta " + maxCrew + " plazas libres).\nLuego pulsa 'Pedir entrega con seleccionados' arriba.", "Enter: toggle to deliver your " + pv.DisplayName + " (up to " + maxCrew + " seats/slots).\nThen select 'Deliver with selected' above.");
                }

                string info = headerNote
                    + "\n\n" + c.Name + " (" + c.RoleName + ")"
                    + "\nHP " + c.Health + "/" + c.MaxHealth
                    + L(" | Chal ", " | Armor ") + c.Armor + "/" + c.MaxArmor
                    + L("\nArmas: ", "\nWeapons: ") + armas
                    + L("\nPlazas vehiculo: ", "\nVehicle seats: ") + seatCap + L(" | Huecos equipo: ", " | Free slots: ") + freeSlots;

                System.Drawing.Color col = incap
                    ? System.Drawing.Color.FromArgb(255, 255, 110, 110)
                    : (queued
                        ? System.Drawing.Color.FromArgb(255, 120, 255, 145)
                        : (CanDoMechanic(c) ? System.Drawing.Color.FromArgb(255, 165, 235, 255) : System.Drawing.Color.White));

                AddMenuEntry(label, info, true, () => ToggleDeliveryContactSelection(capturedId, capturedMax), col);
            }
        }

        private void BuildPersonalVehicleSubmenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu de Vehiculos.", "Return to Vehicles menu."), true, () => NavigateMenuTo("vehiculos"));

            AddPersonalVehicleSlotMenuEntries(PersonalSlotCar);
            AddPersonalVehicleSlotMenuEntries(PersonalSlotBike);

            Vehicle target = GetPlayerTargetVehicleForRepair();
            GuardEntry mechGuard = FindActiveMechanicGuard(false);
            int extCost = Exists(target) ? CalculateVehicleRepairCost(target, GetPersonalVehicleBaseValueForEntity(target), false) : 0;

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
