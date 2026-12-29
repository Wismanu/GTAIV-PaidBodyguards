using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GTA;

namespace PaidBodyguardsMod {

    public partial class PaidBodyguards {


        private void InitTierSkins() {
            tierSkins.Clear();
            selectedSkinIndexByTier.Clear();

            // Skins categorizadas estrictamente por tipo (los de nivel bajo no aparecen en intermedios/altos).
            tierSkins[GuardTier.Bum] = new SkinOption[] {
                new SkinOption("M_M_trampblack", "Vagabundo", false),
                new SkinOption("M_M_Genbum_01", "Vagabundo veterano", false),
                new SkinOption("M_M_Loonywhite", "Vagabundo callejero", false),
                new SkinOption("M_M_LoonyBlack", "Vagabundo urbano", false),
                new SkinOption("M_O_street_01", "Indigente mayor", false)
            };
            tierSkins[GuardTier.Civilian] = new SkinOption[] {
                new SkinOption("M_Y_GenStreet_11", "Vecino callejero", false),
                new SkinOption("M_Y_GenStreet_16", "Joven de barrio", false),
                new SkinOption("M_Y_GenStreet_20", "Chico urbano", false),
                new SkinOption("M_M_Trucker_01", "Camionero", false),
                new SkinOption("M_Y_construct_01", "Obrero", false),
                new SkinOption("F_Y_street_02", "Chica de barrio", true),
                new SkinOption("F_Y_PEastEuro_01", "Vecina Broker", true)
            };
            tierSkins[GuardTier.Mechanic] = new SkinOption[] {
                new SkinOption("M_Y_Mechanic_02", "Mecanico de taller", false),
                new SkinOption("M_M_Factory_01", "Tecnico industrial", false),
                new SkinOption("M_Y_construct_03", "Especialista de motor", false),
                new SkinOption("M_Y_airworker", "Mecanico de pista", false)
            };
            tierSkins[GuardTier.Gang] = new SkinOption[] {
                new SkinOption("M_Y_GAlb_Lo_01", "Albanes", false),
                new SkinOption("M_Y_GRus_Lo_01", "Mafia Rusa", false),
                new SkinOption("M_Y_GJam_Lo_01", "Jamaicano", false),
                new SkinOption("M_Y_GBik_Lo_01", "Motero Lost", false),
                new SkinOption("M_Y_GIRI_Lo_01", "Pandillero Irlandes", false),
                new SkinOption("M_Y_GLAT_Lo_01", "Pandillero Latino", false),
                new SkinOption("M_Y_GAfr_Lo_01", "Hustler callejero", false),
                new SkinOption("M_Y_GTri_Lo_01", "Triada", false)
            };
            tierSkins[GuardTier.Fireman] = new SkinOption[] {
                new SkinOption("M_Y_Fireman", "Bombero FDLC", false),
                new SkinOption("M_Y_construct_02", "Rescatista industrial", false)
            };
            tierSkins[GuardTier.Medic] = new SkinOption[] {
                new SkinOption("M_Y_pmedic", "Paramedico", false),
                new SkinOption("F_Y_Doctor_01", "Doctora", true),
                new SkinOption("F_Y_nurse", "Enfermera", true)
            };
            tierSkins[GuardTier.Cop] = new SkinOption[] {
                new SkinOption("M_Y_Cop", "Oficial LCPD", false),
                new SkinOption("M_Y_Cop_Traffic", "Policia trafico", false),
                new SkinOption("M_Y_STROOPER", "Policia estatal", false),
                new SkinOption("M_M_FatCop_01", "Veterano LCPD", false)
            };
            tierSkins[GuardTier.Troop] = new SkinOption[] {
                new SkinOption("M_Y_bouncer_02", "Guardia club", false),
                new SkinOption("M_Y_bouncer_01", "Seguridad privado", false),
                new SkinOption("M_M_securityman", "Agente seguridad", false),
                new SkinOption("M_Y_Hardman_01", "Maton profesional", false),
                new SkinOption("M_Y_Goon_01", "Escolta urbano", false),
                new SkinOption("M_Y_Tough_05", "Guardaespaldas", false)
            };
            tierSkins[GuardTier.CombatMedic] = new SkinOption[] {
                new SkinOption("M_Y_pmedic", "Sanitario tactico", false),
                new SkinOption("F_Y_Doctor_01", "Medica de campo", true),
                new SkinOption("M_Y_clubfit", "Enfermero tactico", false)
            };
            tierSkins[GuardTier.Heavy] = new SkinOption[] {
                new SkinOption("M_Y_Swat", "Operador NOOSE", false),
                new SkinOption("M_M_EE_Heavy_01", "Pesado Este-Euro", false),
                new SkinOption("M_M_EE_Heavy_02", "Mercenario pesado", false),
                new SkinOption("M_M_FatMob_01", "Tanque de la Mafia", false)
            };
            tierSkins[GuardTier.Sniper] = new SkinOption[] {
                new SkinOption("M_Y_GRus_Hi_02", "Tirador ruso", false),
                new SkinOption("M_O_GRus_Hi_01", "Veterano tirador", false),
                new SkinOption("M_Y_GMaf_Lo_01", "Observador", false),
                new SkinOption("M_Y_shady_02", "Tirador discreto", false),
                new SkinOption("M_Y_GKor_Lo_01", "Francotirador tactico", false)
            };
            tierSkins[GuardTier.Elite] = new SkinOption[] {
                new SkinOption("M_M_FBI", "Agente FIB", false),
                new SkinOption("M_Y_GMaf_Hi_01", "Ejecutivo Mafia", false),
                new SkinOption("M_Y_GMaf_Hi_02", "Sicario trajeado", false),
                new SkinOption("M_O_MPMobBoss", "Capo veterano", false),
                new SkinOption("M_Y_GAfr_Hi_01", "Operador trajeado", false),
                new SkinOption("M_M_GTri_Hi_01", "Elite Triada", false)
            };
        }

        private SkinOption GetSelectedSkinForTier(GuardTier tier) {
            SkinOption[] list;
            if (!tierSkins.TryGetValue(tier, out list) || list == null || list.Length == 0) {
                return new SkinOption("M_Y_BOUNCER_02", "Estandar", false);
            }
            int idx = 0;
            if (selectedSkinIndexByTier.ContainsKey(tier)) idx = selectedSkinIndexByTier[tier];
            if (idx < 0 || idx >= list.Length) idx = 0;
            return list[idx];
        }

        private void InitFixerZones() {
            fixerZones.Clear();

            // 1) Broker (Hove Beach - Barrio ruso / reclutas iniciales)
            FixerZone broker = new FixerZone();
            broker.Id = "Broker";
            broker.District = L("Broker (Callejon Hove Beach)", "Broker (Hove Beach Alley)");
            broker.FixerName = L("Boris 'El Contacto'", "Boris 'The Contact'");
            broker.Subtitle = L("Reclutas de barrio, mecanico y suministros iniciales", "Neighborhood recruits, mechanic & starter gear");
            broker.Position = new Vector3(929.4f, -511.9f, 14.9f);
            broker.Heading = 266.5f;
            broker.FixerModel = "M_O_GRus_Hi_01";
            broker.Escort1Model = "M_Y_GRus_Lo_01";
            broker.Escort2Model = "M_Y_GRus_Hi_02";
            broker.Escort1Weapon = Weapon.SMG_Uzi;
            broker.Escort2Weapon = Weapon.Handgun_Glock;
            broker.AvailableTiers = new GuardTier[] { GuardTier.Bum, GuardTier.Civilian, GuardTier.Mechanic, GuardTier.Fireman, GuardTier.Medic };
            broker.MaxWeaponPackIndex = 2; // Pistola, Deagle, SMG
            fixerZones.Add(broker);

            // 2) Bohan (South Bohan - Pandillas callejeras / Spanish Lords & Hustlers)
            FixerZone bohan = new FixerZone();
            bohan.Id = "Bohan";
            bohan.District = L("Bohan (Callejon South Bohan)", "Bohan (South Bohan Alley)");
            bohan.FixerName = L("Hector 'El Jefe'", "Hector 'The Boss'");
            bohan.Subtitle = L("Pandilleros, tacticos urbanos y armamento medio", "Street muscle, urban specialists & mid-tier gear");
            bohan.Position = new Vector3(573.5f, 1425.0f, 14.3f);
            bohan.Heading = 180.0f;
            bohan.FixerModel = "M_Y_GLAT_Hi_01";
            bohan.Escort1Model = "M_Y_GLAT_Lo_01";
            bohan.Escort2Model = "M_Y_GAfr_Lo_01";
            bohan.Escort1Weapon = Weapon.SMG_MP5;
            bohan.Escort2Weapon = Weapon.Shotgun_Basic;
            bohan.AvailableTiers = new GuardTier[] { GuardTier.Gang, GuardTier.Mechanic, GuardTier.Cop, GuardTier.Troop, GuardTier.CombatMedic };
            bohan.MaxWeaponPackIndex = 4; // hasta Escopeta y AK-47
            fixerZones.Add(bohan);

            // 3) Algonquin (Centro - Mafia italiana y operaciones de alto nivel)
            FixerZone algonquin = new FixerZone();
            algonquin.Id = "Algonquin";
            algonquin.District = L("Algonquin (Callejon Chinatown)", "Algonquin (Chinatown Alley)");
            algonquin.FixerName = L("Marco 'El Trajeado'", "Marco 'The Suit'");
            algonquin.Subtitle = L("Sicarios profesionales, Francotiradores y Elite", "Professional hitmen, Snipers & Elite crew");
            algonquin.Position = new Vector3(114.5f, -582.0f, 14.8f);
            algonquin.Heading = 270.0f;
            algonquin.FixerModel = "M_O_MPMobBoss";
            algonquin.Escort1Model = "M_Y_GMaf_Hi_01";
            algonquin.Escort2Model = "M_M_FatMob_01";
            algonquin.Escort1Weapon = Weapon.Rifle_M4;
            algonquin.Escort2Weapon = Weapon.Handgun_DesertEagle;
            algonquin.AvailableTiers = new GuardTier[] { GuardTier.Troop, GuardTier.CombatMedic, GuardTier.Sniper, GuardTier.Elite };
            algonquin.MaxWeaponPackIndex = 99; // todos los paquetes
            fixerZones.Add(algonquin);

            // 4) Alderney (Acter Industrial - Contratistas pesados y mercenarios)
            FixerZone alderney = new FixerZone();
            alderney.Id = "Alderney";
            alderney.District = L("Alderney (Callejon Acter)", "Alderney (Acter Industrial Alley)");
            alderney.FixerName = L("Sergei 'El Tactico'", "Sergei 'The Tactician'");
            alderney.Subtitle = L("Mercenarios pesados, Francotiradores y Elite industrial", "Heavy mercenaries, Snipers & industrial Elite");
            alderney.Position = new Vector3(-1265.0f, 240.0f, 10.2f);
            alderney.Heading = 0.0f;
            alderney.FixerModel = "M_M_GunNut_01";
            alderney.Escort1Model = "M_M_EE_Heavy_01";
            alderney.Escort2Model = "M_Y_GBik_Hi_01";
            alderney.Escort1Weapon = Weapon.Rifle_M4;
            alderney.Escort2Weapon = Weapon.Shotgun_Baretta;
            alderney.AvailableTiers = new GuardTier[] { GuardTier.Mechanic, GuardTier.Heavy, GuardTier.Sniper, GuardTier.Elite };
            alderney.MaxWeaponPackIndex = 99;
            fixerZones.Add(alderney);

            LoadRecruiterPositionsFromIni();
        }

        private void LoadRecruiterPositionsFromIni() {
            try {
                SettingsFile cfg = this.Settings;
                for (int i = 0; i < fixerZones.Count; i++) {
                    FixerZone z = fixerZones[i];
                    string raw = cfg.GetValueString(z.Id, "Reclutadores", "");
                    if (string.IsNullOrEmpty(raw)) continue;
                    string[] parts = raw.Split(',');
                    if (parts.Length >= 3) {
                        float x, y, zv, h = z.Heading;
                        if (float.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out x)
                            && float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out y)
                            && float.TryParse(parts[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out zv)) {
                            if (parts.Length >= 4) {
                                float.TryParse(parts[3].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out h);
                            }
                            z.Position = new Vector3(x, y, zv);
                            z.Heading = h;
                        }
                    }
                }
            } catch { }
        }

        private string GetIslandIdForPosition(Vector3 pos) {
            if (pos.X < -780.0f) return "Alderney";
            if (pos.X >= 240.0f && pos.Y >= 1080.0f) return "Bohan";
            if (pos.X >= 450.0f) return "Broker";
            return "Algonquin";
        }

        private void MoveClosestRecruiterHere() {
            if (fixerZones.Count == 0) return;
            if (IsPlayerInInterior()) {
                ShowMessage("Sal al exterior/callejon para colocar al Reclutador.", 3000);
                return;
            }
            Vector3 pos;
            float heading = 0.0f;
            try {
                pos = Player.Character.Position;
                heading = Player.Character.Heading;
            } catch { return; }

            string curIsland = GetIslandIdForPosition(pos);
            FixerZone closest = null;
            for (int i = 0; i < fixerZones.Count; i++) {
                if (fixerZones[i].Id == curIsland) {
                    closest = fixerZones[i];
                    break;
                }
            }
            if (closest == null) {
                closest = fixerZones[0];
                float bestDist = pos.DistanceTo(closest.Position);
                for (int i = 1; i < fixerZones.Count; i++) {
                    float d = pos.DistanceTo(fixerZones[i].Position);
                    if (d < bestDist) {
                        bestDist = d;
                        closest = fixerZones[i];
                    }
                }
            }

            DespawnFixerZone(closest);
            if (closest.MapBlip != null) {
                SafeDeleteBlip(closest.MapBlip);
                closest.MapBlip = null;
            }
            closest.Position = pos;
            closest.Heading = heading;

            string serialized = pos.X.ToString("0.0", CultureInfo.InvariantCulture) + ","
                + pos.Y.ToString("0.0", CultureInfo.InvariantCulture) + ","
                + pos.Z.ToString("0.0", CultureInfo.InvariantCulture) + ","
                + heading.ToString("0.0", CultureInfo.InvariantCulture);
            PersistIniSetting("Reclutadores", closest.Id, serialized);
            ShowMessage("Reclutador de " + closest.Id + " movido a este punto y guardado en INI.", 3500);
        }

        private void SafeSetBlipName(Blip b, string name) {
            if (b == null) return;
            try {
                if (string.IsNullOrEmpty(name)) name = "Blip";
                if (name.Length > 20) name = name.Substring(0, 20);
                b.Name = name;
            } catch { }
        }

        private void UpdateFixerZones(double deltaMs) {
            if (fixerZones.Count == 0) return;

            for (int i = 0; i < fixerZones.Count; i++) {
                if (fixerZones[i].HudGraceMs > 0.0) {
                    fixerZones[i].HudGraceMs = Math.Max(0.0, fixerZones[i].HudGraceMs - deltaMs);
                }
                if (fixerZones[i].FloatingDialogueMs > 0.0) {
                    fixerZones[i].FloatingDialogueMs -= deltaMs;
                    if (fixerZones[i].FloatingDialogueMs <= 0.0) {
                        fixerZones[i].FloatingDialogueMs = 0.0;
                        fixerZones[i].FloatingDialogue = null;
                    }
                }
            }

            // No crear blips ni spawnear Fixers durante los primeros 4s de carga o en fades/cinematicas.
            if (economyWarmupMs < 3000.0 || isCinematicActive) return;

            fixerScanMs += deltaMs;
            if (fixerScanMs < 1200.0) return;
            fixerScanMs = 0.0;

            Vector3 playerPos;
            try { playerPos = Player.Character.Position; } catch { return; }
            bool inInterior = IsPlayerInInterior();
            string currentIsland = GetIslandIdForPosition(playerPos);

            for (int i = 0; i < fixerZones.Count; i++) {
                FixerZone z = fixerZones[i];
                float dist = playerPos.DistanceTo(z.Position);

                // Blip estilo piso franco: visible en el mapa solo para la isla actual (y en el radar al acercarse).
                bool onCurrentIsland = (z.Id == currentIsland);
                if (onCurrentIsland) {
                    try {
                        if (z.MapBlip == null || !z.MapBlip.Exists()) {
                            Blip b = Blip.AddBlip(z.Position);
                            if (b != null) {
                                b.Icon = BlipIcon.Person_Male;
                                b.Color = BlipColor.Yellow;
                                b.Display = BlipDisplay.ArrowAndMap;
                                b.ShowOnlyWhenNear = true;
                                SafeSetBlipName(b, L("Reclutador", "Recruiter"));
                                b.Friendly = true;
                                z.MapBlip = b;
                            }
                        }
                    } catch { }
                } else if (z.MapBlip != null) {
                    SafeDeleteBlip(z.MapBlip);
                    z.MapBlip = null;
                }

                // No spawnear Fixers mientras Niko esta dentro de un interior/piso franco.
                if (!z.Spawned && !inInterior && dist <= 55.0f) {
                    SpawnFixerZone(z);
                } else if (z.Spawned && dist >= 85.0f) {
                    DespawnFixerZone(z);
                } else if (z.Spawned) {
                    if (!Exists(z.FixerPed) || z.FixerPed.isDead) {
                        DespawnFixerZone(z);
                    } else {
                        try {
                            Vector3 fPos = z.FixerPed.Position;
                            fPos.Z += 1.08f;
                            z.CachedHudPos = fPos;
                            z.CachedHudValid = true;
                        } catch {
                            z.CachedHudValid = false;
                        }
                        UpdateFixerZoneAmbientAnims(z, 1200.0, playerPos);
                    }
                }
            }
            bool anySp = false;
            for (int i = 0; i < fixerZones.Count; i++) {
                if (fixerZones[i].Spawned) { anySp = true; break; }
            }
            anyFixerSpawned = anySp;
        }

        private void ConfigureFixerNpc(Ped p, Weapon w, float heading, bool isBoss) {
            if (!Exists(p)) return;
            try {
                if (!isBoss) {
                    try { GTA.Native.Function.Call("SET_CHAR_RANDOM_COMPONENT_VARIATION", p); } catch { }
                }
                p.Heading = heading;
                p.Invincible = isBoss;
                p.BlockPermanentEvents = true;
                p.RelationshipGroup = RelationshipGroup.Player;
                p.ChangeRelationship(RelationshipGroup.Player, Relationship.Companion);
                p.CantBeDamagedByRelationshipGroup(RelationshipGroup.Player, true);
                p.isRequiredForMission = true;
                if (!isBoss && IsEquippableWeapon(w)) {
                    GiveWeaponWithAmmo(p, w, false, 120);
                }
                p.Task.StandStill(-1);
            } catch { }
        }

        private int PlayFixerEscortAmbientAnim(Ped p, Weapon escortWeapon, Vector3 homePos, float homeHeading, int avoidMode) {
            if (!Exists(p) || p.isDead || p.isInVehicle()) return avoidMode;
            try {
                float leanHeading;
                bool canLean = TryFindNearbyWallOrCarHeading(p.Position, out leanHeading);

                // Modos: 0 = vigilancia armada firme, 1 = fumar, 2 = telefono, 3 = postura relajada de callejon, 4 = recostado en pared/coche
                List<int> pool = new List<int>();
                pool.Add(0);
                pool.Add(1);
                pool.Add(2);
                pool.Add(3);
                if (canLean) {
                    pool.Add(4);
                    pool.Add(4); // ligera preferencia si realmente tiene pared/columna/coche al lado
                }

                int mode = pool[rng.Next(pool.Count)];
                if (mode == avoidMode && pool.Count > 1) {
                    for (int tries = 0; tries < 5 && mode == avoidMode; tries++) {
                        mode = pool[rng.Next(pool.Count)];
                    }
                }

                p.BlockPermanentEvents = true;
                p.Task.ClearAll();
                if (mode == 0) {
                    // Vigilancia armada en su puesto (sin pasear ni alejarse)
                    try { p.Heading = homeHeading; } catch { }
                    if (IsEquippableWeapon(escortWeapon)) {
                        try { p.Weapons.Select(escortWeapon); } catch { }
                    }
                    p.Task.StandStill(-1);
                } else if (mode == 1) {
                    p.Weapons.Select(Weapon.Unarmed);
                    try { p.Heading = homeHeading; } catch { }
                    if (medicAnimSet == null) {
                        medicAnimSet = new AnimationSet(string.IsNullOrEmpty(animMedicSetName) ? "amb@smoking_spliff" : animMedicSetName);
                    }
                    string clip = string.IsNullOrEmpty(animMedicClipName) ? "create_spliff" : animMedicClipName;
                    p.Task.PlayAnimation(medicAnimSet, clip, 4.0f, AnimationFlags.Unknown05);
                } else if (mode == 2) {
                    p.Weapons.Select(Weapon.Unarmed);
                    try { p.Heading = homeHeading; } catch { }
                    p.Task.UseMobilePhone(14000);
                } else if (mode == 3) {
                    p.Weapons.Select(Weapon.Unarmed);
                    try { p.Heading = homeHeading; } catch { }
                    if (patientAnimSet == null) {
                        patientAnimSet = new AnimationSet(string.IsNullOrEmpty(animPatientSetName) ? "amb@drugd_def" : animPatientSetName);
                    }
                    string rClip = string.IsNullOrEmpty(animPatientClipName) ? "DrugD_Default" : animPatientClipName;
                    p.Task.PlayAnimation(patientAnimSet, rClip, 4.0f, AnimationFlags.Unknown05);
                } else {
                    p.Weapons.Select(Weapon.Unarmed);
                    try { p.Heading = leanHeading; } catch { }
                    if (leanAnimSet == null) leanAnimSet = new AnimationSet("amb@lean_idles");
                    p.Task.PlayAnimation(leanAnimSet, "lean_idle_a", 4.0f, AnimationFlags.Unknown05);
                }
                return mode;
            } catch {
                return avoidMode;
            }
        }

        private void PlayFixerBossAmbientAnim(FixerZone z) {
            if (z == null || !Exists(z.FixerPed) || z.FixerPed.isDead) return;
            if (recruiterCallPending && recruiterCallingZone == z) return;
            if (menuOpen && activeFixerZone == z) return;
            try {
                float leanHeading;
                bool canLean = TryFindNearbyWallOrCarHeading(z.FixerPed.Position, out leanHeading);
                int choice = rng.Next(canLean ? 3 : 2); // 0 postura jefe relajada, 1 telefono, 2 recostado en pared
                z.FixerPed.BlockPermanentEvents = true;
                z.FixerPed.Task.ClearAll();
                z.FixerPed.Weapons.Select(Weapon.Unarmed);
                if (choice == 0) {
                    try { z.FixerPed.Heading = z.Heading; } catch { }
                    if (patientAnimSet == null) {
                        patientAnimSet = new AnimationSet(string.IsNullOrEmpty(animPatientSetName) ? "amb@drugd_def" : animPatientSetName);
                    }
                    string rClip = string.IsNullOrEmpty(animPatientClipName) ? "DrugD_Default" : animPatientClipName;
                    z.FixerPed.Task.PlayAnimation(patientAnimSet, rClip, 4.0f, AnimationFlags.Unknown05);
                } else if (choice == 1) {
                    try { z.FixerPed.Heading = z.Heading; } catch { }
                    z.FixerPed.Task.UseMobilePhone(11000);
                } else {
                    try { z.FixerPed.Heading = leanHeading; } catch { }
                    if (leanAnimSet == null) leanAnimSet = new AnimationSet("amb@lean_idles");
                    z.FixerPed.Task.PlayAnimation(leanAnimSet, "lean_idle_a", 4.0f, AnimationFlags.Unknown05);
                }
            } catch { }
        }

        private bool TryPickFixerPatrolPoint(FixerZone z, Ped escort, Ped otherEscort, out Vector3 dest) {
            dest = z.Position;
            if (z == null || !Exists(escort)) return false;
            Vector3 bossPos = Exists(z.FixerPed) ? z.FixerPed.Position : z.Position;
            Vector3 escPos = escort.Position;
            Vector3 otherPos = Exists(otherEscort) ? otherEscort.Position : Vector3.Zero;

            // 1) Puntos libres por el patio/callejon (3m a 12m); el navmesh de GTA IV rodea esquinas/vallas automaticamente.
            for (int attempt = 0; attempt < 12; attempt++) {
                double ang = rng.NextDouble() * Math.PI * 2.0;
                float radius = 3.0f + (float)(rng.NextDouble() * 9.0);
                Vector3 cand = new Vector3(
                    bossPos.X + (float)(Math.Cos(ang) * radius),
                    bossPos.Y + (float)(Math.Sin(ang) * radius),
                    bossPos.Z);
                try {
                    float gz = World.GetGroundZ(cand);
                    if (gz <= -50.0f || Math.Abs(gz - bossPos.Z) > 2.6f) continue;
                    cand.Z = gz + 0.1f;

                    if (cand.DistanceTo(escPos) < 2.2f) continue;
                    if (cand.DistanceTo(bossPos) < 2.0f) continue;
                    if (otherPos != Vector3.Zero && cand.DistanceTo(otherPos) < 2.2f) continue;

                    // Validar/ajustar punto seguro caminable con nativa oficial de GTA IV GET_SAFE_POSITION_FOR_CHAR (0x5D877285).
                    GTA.Native.Pointer sx = new GTA.Native.Pointer(typeof(float));
                    GTA.Native.Pointer sy = new GTA.Native.Pointer(typeof(float));
                    GTA.Native.Pointer sz = new GTA.Native.Pointer(typeof(float));
                    bool safeOk = GTA.Native.Function.Call<bool>("GET_SAFE_POSITION_FOR_CHAR", cand.X, cand.Y, cand.Z, true, sx, sy, sz);
                    if (safeOk) {
                        Vector3 safePt = new Vector3((float)sx, (float)sy, (float)sz);
                        if (safePt.DistanceTo(bossPos) >= 2.0f && safePt.DistanceTo(bossPos) <= 12.5f && Math.Abs(safePt.Z - bossPos.Z) <= 2.6f) {
                            cand = safePt;
                        }
                    }

                    // En los primeros intentos exigir continuidad de suelo despejada desde el jefe.
                    if (attempt < 6) {
                        if (!IsLineClearEnv(new Vector3(bossPos.X, bossPos.Y, bossPos.Z + 0.9f), new Vector3(cand.X, cand.Y, cand.Z + 0.9f), false, false)) continue;
                    }

                    dest = cand;
                    return true;
                } catch { }
            }

            // 2) Fallback: punto de acera/patio navegable cercano (<= 12m)
            for (int attempt = 0; attempt < 4; attempt++) {
                try {
                    Vector3 probe = bossPos.Around(4.0f + (float)(rng.NextDouble() * 7.5));
                    Vector3 pav = World.GetNextPositionOnPavement(probe);
                    if (pav != Vector3.Zero && pav.DistanceTo(bossPos) >= 2.2f && pav.DistanceTo(bossPos) <= 12.5f && pav.DistanceTo(escPos) >= 2.0f && Math.Abs(pav.Z - bossPos.Z) <= 2.6f) {
                        dest = pav;
                        return true;
                    }
                } catch { }
            }
            return false;
        }

        private void UpdateSingleFixerEscort(
            FixerZone z, Ped escort, Ped otherEscort, Weapon escortWeapon, Vector3 homePos, float homeHeading,
            ref bool isWalking, ref Vector3 walkTarget, ref double walkTimeoutMs,
            ref double animTimerMs, ref int myAnimMode, int otherAnimMode, double stepMs) {
            if (!Exists(escort) || escort.isDead || escort.isInVehicle()) return;

            Vector3 bossPos = Exists(z.FixerPed) ? z.FixerPed.Position : z.Position;
            float distFromBoss = 0.0f;
            try { distFromBoss = escort.Position.DistanceTo(bossPos); } catch { return; }

            // Si se alejo demasiado (> 15m), regresar tranquilamente a la zona del reclutador
            if (distFromBoss > 15.0f && !isWalking) {
                isWalking = true;
                walkTarget = homePos;
                walkTimeoutMs = 9500.0;
                try {
                    escort.BlockPermanentEvents = true;
                    escort.Task.ClearAll();
                    escort.Task.GoTo(walkTarget);
                } catch { }
                return;
            }

            if (isWalking) {
                walkTimeoutMs -= stepMs;
                float distToTarget = 999f;
                try { distToTarget = escort.Position.DistanceTo(walkTarget); } catch { }
                if (distToTarget <= 1.35f || walkTimeoutMs <= 0.0) {
                    isWalking = false;
                    walkTimeoutMs = 0.0;
                    float standHeading = homeHeading;
                    try {
                        Vector3 away = escort.Position - bossPos;
                        if (away.Length() > 0.3f) {
                            standHeading = ComputeHeadingFromDelta(away.X, away.Y);
                        }
                    } catch { }
                    myAnimMode = PlayFixerEscortAmbientAnim(escort, escortWeapon, escort.Position, standHeading, otherAnimMode);
                    animTimerMs = 6000.0 + rng.Next(6500);
                }
                return;
            }

            animTimerMs -= stepMs;
            if (animTimerMs <= 0.0) {
                // 80% patrulla libre a otro punto (3-12m) y luego animacion; 20% cambia animacion aqui
                Vector3 nextSpot;
                if (rng.Next(100) < 80 && TryPickFixerPatrolPoint(z, escort, otherEscort, out nextSpot)) {
                    isWalking = true;
                    walkTarget = nextSpot;
                    walkTimeoutMs = 9500.0;
                    try {
                        escort.BlockPermanentEvents = true;
                        escort.Task.ClearAll();
                        if (rng.Next(100) < 40 && IsEquippableWeapon(escortWeapon)) {
                            escort.Weapons.Select(escortWeapon);
                        } else {
                            escort.Weapons.Select(Weapon.Unarmed);
                        }
                        escort.Task.GoTo(nextSpot);
                    } catch {
                        isWalking = false;
                    }
                } else {
                    float standHeading = homeHeading;
                    try {
                        Vector3 away = escort.Position - bossPos;
                        if (away.Length() > 0.3f) standHeading = ComputeHeadingFromDelta(away.X, away.Y);
                    } catch { }
                    myAnimMode = PlayFixerEscortAmbientAnim(escort, escortWeapon, escort.Position, standHeading, otherAnimMode);
                    animTimerMs = 6000.0 + rng.Next(6500);
                }
            }
        }

        private void UpdateFixerZoneAmbientAnims(FixerZone z, double stepMs, Vector3 playerPos) {
            if (z == null || !z.Spawned) return;

            // Si hay un hostil combatiendo cerca del reclutador, las escoltas desenfundan y defienden el puesto.
            Ped threat = null;
            try { threat = FindHostilePedNear(z.Position, 16.0f, false); } catch { }
            if (threat != null) {
                if (!z.EscortInCombat) {
                    z.EscortInCombat = true;
                    z.Escort1Walking = false;
                    z.Escort2Walking = false;
                    Ped[] escorts = new Ped[] { z.Escort1, z.Escort2 };
                    Weapon[] weapons = new Weapon[] { z.Escort1Weapon, z.Escort2Weapon };
                    for (int k = 0; k < escorts.Length; k++) {
                        Ped ep = escorts[k];
                        if (!Exists(ep) || ep.isDead) continue;
                        try {
                            ep.BlockPermanentEvents = false;
                            ep.Task.ClearAll();
                            if (IsEquippableWeapon(weapons[k])) ep.Weapons.Select(weapons[k]);
                            ep.Task.FightAgainstHatedTargets(26.0f);
                        } catch { }
                    }
                }
                return;
            } else if (z.EscortInCombat) {
                z.EscortInCombat = false;
                z.Escort1Walking = false;
                z.Escort2Walking = false;
                z.Escort1AnimTimerMs = 0.0;
                z.Escort2AnimTimerMs = 0.0;
            }

            // Actualizar escolta 1 y escolta 2 (patrulla libre 3-12m + ciclo dinamico de animaciones)
            UpdateSingleFixerEscort(
                z, z.Escort1, z.Escort2, z.Escort1Weapon, z.Escort1HomePos, z.Escort1HomeHeading,
                ref z.Escort1Walking, ref z.Escort1WalkTarget, ref z.Escort1WalkTimeoutMs,
                ref z.Escort1AnimTimerMs, ref z.Escort1AnimMode, z.Escort2AnimMode, stepMs);

            UpdateSingleFixerEscort(
                z, z.Escort2, z.Escort1, z.Escort2Weapon, z.Escort2HomePos, z.Escort2HomeHeading,
                ref z.Escort2Walking, ref z.Escort2WalkTarget, ref z.Escort2WalkTimeoutMs,
                ref z.Escort2AnimTimerMs, ref z.Escort2AnimMode, z.Escort1AnimMode, stepMs);

            // Postura ambiental del propio reclutador cuando no esta llamando por telefono ni hablando en el menu
            if (Exists(z.FixerPed) && !z.FixerPed.isDead) {
                bool busyWithPlayer = (menuOpen && activeFixerZone == z) || (recruiterCallPending && recruiterCallingZone == z);
                if (!busyWithPlayer) {
                    z.BossAnimTimerMs -= stepMs;
                    if (z.BossAnimTimerMs <= 0.0) {
                        PlayFixerBossAmbientAnim(z);
                        z.BossAnimTimerMs = 16000.0 + rng.Next(14000);
                    }
                }
            }
        }

        private void SpawnFixerZone(FixerZone z) {
            if (z == null || z.Spawned) return;
            try {
                // Usar exactamente las coordenadas del callejon (NO GetNextPositionOnPavement, que los sacaria a la avenida).
                Vector3 basePos = z.Position;
                try {
                    float gz = World.GetGroundZ(basePos);
                    if (gz > -50.0f) basePos.Z = gz + 0.1f;
                } catch { }

                Model bossModel = ParseModel(z.FixerModel, "M_Y_BOUNCER_01");
                Ped boss = SpawnPedWithFallback(bossModel, basePos);
                if (!Exists(boss)) return;
                ConfigureFixerNpc(boss, Weapon.Unarmed, z.Heading, true);

                Model esc1Model = ParseModel(z.Escort1Model, "M_Y_GRus_Lo_01");
                Model esc2Model = ParseModel(z.Escort2Model, "M_Y_GRus_Hi_02");
                Vector3 leftPos = boss.GetOffsetPosition(new Vector3(-2.15f, -0.55f, 0.0f));
                Vector3 rightPos = boss.GetOffsetPosition(new Vector3(2.25f, 0.35f, 0.0f));
                float leftHeading = (z.Heading + 18.0f) % 360.0f;
                float rightHeading = (z.Heading - 22.0f + 360.0f) % 360.0f;
                Ped e1 = SpawnPedWithFallback(esc1Model, leftPos);
                Ped e2 = SpawnPedWithFallback(esc2Model, rightPos);
                ConfigureFixerNpc(e1, z.Escort1Weapon, leftHeading, false);
                ConfigureFixerNpc(e2, z.Escort2Weapon, rightHeading, false);

                z.FixerPed = boss;
                z.Escort1 = e1;
                z.Escort2 = e2;
                z.CachedHudPos = new Vector3(basePos.X, basePos.Y, basePos.Z + 1.08f);
                z.CachedHudValid = true;
                z.Escort1HomePos = Exists(e1) ? e1.Position : leftPos;
                z.Escort1HomeHeading = leftHeading;
                z.Escort2HomePos = Exists(e2) ? e2.Position : rightPos;
                z.Escort2HomeHeading = rightHeading;
                z.EscortInCombat = false;
                z.Escort1Walking = false;
                z.Escort2Walking = false;
                z.Escort1WalkTimeoutMs = 0.0;
                z.Escort2WalkTimeoutMs = 0.0;
                z.Spawned = true;
                z.HudGraceMs = 600.0;

                // Arrancar escalonados para que los escoltas salgan a rondar enseguida al acercarse Niko
                z.Escort1AnimMode = PlayFixerEscortAmbientAnim(e1, z.Escort1Weapon, z.Escort1HomePos, z.Escort1HomeHeading, -1);
                z.Escort2AnimMode = PlayFixerEscortAmbientAnim(e2, z.Escort2Weapon, z.Escort2HomePos, z.Escort2HomeHeading, z.Escort1AnimMode);
                z.Escort1AnimTimerMs = 2000.0 + rng.Next(1500);
                z.Escort2AnimTimerMs = 5500.0 + rng.Next(2500);
                PlayFixerBossAmbientAnim(z);
                z.BossAnimTimerMs = 14000.0 + rng.Next(10000);
            } catch {
                DespawnFixerZone(z);
            }
        }

        private void DespawnFixerZone(FixerZone z) {
            if (z == null) return;
            SafeDeletePed(z.FixerPed);
            SafeDeletePed(z.Escort1);
            SafeDeletePed(z.Escort2);
            z.FixerPed = null;
            z.Escort1 = null;
            z.Escort2 = null;
            z.Spawned = false;
            z.CachedHudValid = false;
            if (activeFixerZone == z && menuOpen && menuView.StartsWith("fixer_")) {
                CloseMenu();
            }
        }

        private FixerZone FindNearestFixerZone(float maxDist) {
            Vector3 pPos;
            try { pPos = Player.Character.Position; } catch { return null; }
            FixerZone best = null;
            float bestDist = maxDist;
            for (int i = 0; i < fixerZones.Count; i++) {
                FixerZone z = fixerZones[i];
                if (!z.Spawned || !Exists(z.FixerPed) || z.FixerPed.isDead) continue;
                float d = pPos.DistanceTo(z.FixerPed.Position);
                if (d <= bestDist) {
                    bestDist = d;
                    best = z;
                }
            }
            return best;
        }

        private void RecruiterSpeak(FixerZone z, string text, string speech) {
            if (z == null || !z.Spawned || !Exists(z.FixerPed)) return;
            if (!string.IsNullOrEmpty(text)) {
                z.FloatingDialogue = text;
                z.FloatingDialogueMs = 4000.0;
            }
            try { if (!string.IsNullOrEmpty(speech)) z.FixerPed.SayAmbientSpeech(speech); } catch { }
        }


        private void TryInteractWithNearbyFixer() {
            if (Player.Character.isInVehicle()) {
                FixerZone nearInCar = FindNearestFixerZone(5.0f);
                if (nearInCar != null) {
                    ShowMessage("Baja del vehiculo para hablar con " + nearInCar.FixerName + ".", 2500);
                }
                return;
            }
            FixerZone z = FindNearestFixerZone(3.8f);
            if (z == null) return;
            activeFixerZone = z;
            menuView = "fixer_main";
            menuSelectedIndex = 0;
            confirmPendingIndex = -1;
            BuildMenuEntries();
            menuOpen = true;
            SetMenuControlLock(true);
            try {
                if (Exists(z.FixerPed)) {
                    z.FixerPed.Task.ClearAll();
                    z.FixerPed.Task.TurnTo(Player.Character);
                    z.FixerPed.SayAmbientSpeech("GENERIC_HI");
                }
            } catch { }
        }

        private int GetFixerCartTotalCost() {
            int total = 0;
            for (int i = 0; i < fixerHireCart.Count; i++) total += fixerHireCart[i].Cost;
            return total;
        }

        private string BuildFixerCartSummary() {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < fixerHireCart.Count; i++) {
                PendingHireItem it = fixerHireCart[i];
                if (i > 0) sb.Append("\n");
                sb.Append((i + 1) + ". " + it.RoleName + " - " + it.Skin.Label + " ($" + it.Cost + ")");
            }
            return sb.ToString();
        }

        private void BuildFixerMainMenuEntries() {
            if (activeFixerZone == null) { CloseMenu(); return; }
            FixerZone z = activeFixerZone;
            if (fixerHireCart.Count > 0) {
                int total = GetFixerCartTotalCost();
                AddMenuEntry(
                    L("Confirmar y pedir taxi (", "Confirm & call taxi (") + fixerHireCart.Count + (fixerHireCart.Count == 1 ? L(" guardia", " guard") : L(" guardias", " guards")) + " - $" + total + ")",
                    L("El reclutador hara 1 sola llamada y llegaran juntos en el mismo taxi:\n", "The recruiter makes 1 call and they arrive together in the same taxi:\n") + BuildFixerCartSummary(),
                    true,
                    () => ConfirmFixerHireCart(z),
                    System.Drawing.Color.FromArgb(255, 120, 255, 145),
                    true);
            }
            string cartHint = (fixerHireCart.Count > 0) ? (" [" + fixerHireCart.Count + L(" en pedido]", " in order]")) : (" (" + z.AvailableTiers.Length + L(" roles)", " roles)"));
            AddMenuEntry(L("Contratar personal", "Hire crew") + cartHint, z.FixerName + "\n" + z.Subtitle + L("\n\nEnter: elegir roles/skins (puedes sumar hasta 3 para que lleguen en el mismo taxi).", "\n\nEnter: pick roles/skins (add up to 3 to arrive together in one taxi)."), true, () => NavigateMenuTo("fixer_hire"), System.Drawing.Color.FromArgb(255, 140, 235, 255));
            AddMenuEntry(L("Vehiculos (Comprar coche propio)", "Vehicles (Buy personal car)"), L("Catalogo de vehiculos exclusivos de " + z.Id + " con selector de color.\nNiko solo puede tener 1 vehiculo propio a la vez (descuento por intercambio si ya tienes uno).", "Local vehicle catalog for " + z.Id + " with paint selector.\nNiko can own 1 personal vehicle at a time (trade-in credit if replacing)."), true, () => NavigateMenuTo("fixer_vehicles"), System.Drawing.Color.FromArgb(255, 175, 255, 210));
            AddMenuEntry(L("Comprar suministros y armamento", "Buy weapons & supplies"), L("Compra armas de esta zona para tus companeros, municion, botiquines y kits de reparacion.", "Buy local weapons for your guards, ammo refills, medkits, and repair kits."), true, () => NavigateMenuTo("fixer_supplies"), System.Drawing.Color.FromArgb(255, 255, 220, 130));
            string contractTag = (activeContract != null) ? L(" [ACTIVO]", " [ACTIVE]") : L(" (infinitos)", " (endless)");
            AddMenuEntry(L("Encargos y contratos", "Contracts & Jobs") + contractTag, L("Trabajos infinitos estilo Little Jacob en " + z.Id + ": entregas de contrabando (con posibles emboscadas/redadas) y asaltos a bandas.\nGana dinero, XP y lealtad para tu equipo.", "Endless Little Jacob-style jobs in " + z.Id + ": contraband deliveries (with possible ambushes/raids) and gang clearouts.\nEarn cash, XP, and loyalty for your crew."), true, () => NavigateMenuTo("fixer_contracts"), System.Drawing.Color.FromArgb(255, 140, 255, 165));
            AddMenuEntry(L("Despedirse / Cerrar", "Leave / Close"), L("Cerrar conversacion con ", "End conversation with ") + z.FixerName + (fixerHireCart.Count > 0 ? L(" (descarta el pedido sin cobrar).", " (discards pending order without charging).") : "."), true, CloseMenu);
        }

        private void GetTierPreviewStats(GuardTier tier, out string roleName, out int cost, out int maxHp, out int maxArm, out int acc, out int sal, out int kits, out Weapon w1, out Weapon w2, out bool helmet, out string extra) {
            roleName = L("Civil", "Civilian"); cost = costRecruitCivilian; maxHp = healthCivilian; maxArm = armorCivilian; acc = accuracyCivilian; sal = salaryCivilian; kits = 0; w1 = weaponCivilian; w2 = Weapon.Unarmed; helmet = false; extra = L("Basico", "Basic");
            switch (tier) {
                case GuardTier.Bum:
                    roleName = L("Vagabundo", "Bum"); cost = costRecruitBum; maxHp = healthBum; maxArm = armorBum; acc = accuracyBum; sal = salaryBum; w1 = weaponBum; w2 = Weapon.Unarmed; extra = L("El mas barato (melee)", "Cheapest muscle (melee)"); break;
                case GuardTier.Mechanic:
                    roleName = L("Mecanico", "Mechanic"); cost = costRecruitMechanic; maxHp = healthMechanic; maxArm = armorMechanic; acc = accuracyMechanic; sal = salaryMechanic; w1 = weaponMechanic; w2 = Weapon.Unarmed; extra = L("Repara vehiculos (" + initialRepairKits + " kits) y entrega tu coche", "Repairs vehicles (" + initialRepairKits + " kits) & delivers your car"); break;
                case GuardTier.Gang:
                    roleName = L("Pandillero", "Gangster"); cost = costRecruitGang; maxHp = healthGang; maxArm = armorGang; acc = accuracyGang; sal = salaryGang; w1 = weaponGang; w2 = Weapon.Handgun_Glock; extra = L("Callejero armado", "Armed street fighter"); break;
                case GuardTier.Fireman:
                    roleName = L("Bombero", "Fireman"); cost = costRecruitFireman; maxHp = healthFireman; maxArm = armorFireman; acc = accuracyFireman; sal = salaryFireman; w1 = weaponFireman; w2 = Weapon.Unarmed; extra = L("Inmune al fuego", "Fireproof"); break;
                case GuardTier.Medic:
                    roleName = L("Medico", "Medic"); cost = costRecruitMedic; maxHp = healthMedic; maxArm = armorMedic; acc = accuracyMedic; sal = salaryMedic; kits = initialMedkits; w1 = weaponMedic; extra = L("Cura y reanima (" + initialMedkits + " kits)", "Heals & revives (" + initialMedkits + " kits)"); break;
                case GuardTier.Cop:
                    roleName = L("Policia", "Cop"); cost = costRecruitProfessional; maxHp = healthProfessional; maxArm = armorProfessional; acc = accuracyProfessional; sal = salaryProfessional; w1 = weaponCop; w2 = Weapon.Shotgun_Basic; extra = L("Tactico urbano", "Urban tactical"); break;
                case GuardTier.Troop:
                    roleName = L("Guardaespaldas", "Bodyguard"); cost = costHireTroop; maxHp = healthTroop; maxArm = armorTroop; acc = accuracyTroop; sal = salaryTroop; w1 = weaponTroop1; w2 = weaponTroop2; helmet = helmetTroop; extra = L("Guardia estandar", "Standard guard"); break;
                case GuardTier.CombatMedic:
                    roleName = L("Medico C.", "Combat Medic"); cost = costHireCombatMedic; maxHp = healthCombatMedic; maxArm = armorCombatMedic; acc = accuracyCombatMedic; sal = salaryCombatMedic; kits = Math.Min(10, initialMedkits + 1); w1 = weaponCombatMedic1; w2 = weaponCombatMedic2; helmet = helmetCombatMedic; extra = L("Sanitario armado (" + kits + " kits)", "Armed medic (" + kits + " kits)"); break;
                case GuardTier.Heavy:
                    roleName = L("Pesado", "Heavy"); cost = costHireHeavy; maxHp = healthHeavy; maxArm = armorHeavy; acc = accuracyHeavy; sal = salaryHeavy; w1 = weaponHeavy1; w2 = weaponHeavy2; helmet = helmetHeavy; extra = L("Tanque con casco", "Armored tank"); break;
                case GuardTier.Sniper:
                    roleName = L("Francotirador", "Sniper"); cost = costHireSniper; maxHp = healthSniper; maxArm = armorSniper; acc = accuracySniper; sal = salarySniper; w1 = weaponSniper1; w2 = weaponSniper2; helmet = helmetSniper; extra = L("Precision maxima", "Max accuracy"); break;
                case GuardTier.Elite:
                    roleName = "Elite"; cost = costHireElite; maxHp = healthElite; maxArm = armorElite; acc = accuracyElite; sal = salaryElite; kits = initialMedkits; w1 = weaponElite1; w2 = weaponElite2; helmet = helmetElite; extra = L("Operador completo + cura", "Full operator + medic"); break;
            }
        }

        private void BuildFixerHireMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu del Reclutador.", "Return to Recruiter menu."), true, () => NavigateMenuTo("fixer_main"));
            if (activeFixerZone == null || activeFixerZone.AvailableTiers == null) return;

            FixerZone capturedZone = activeFixerZone;
            int freeLeft = Math.Max(0, GetRemainingGuardSlots() - fixerHireCart.Count);
            if (fixerHireCart.Count > 0) {
                int total = GetFixerCartTotalCost();
                AddMenuEntry(
                    L("Confirmar y pedir taxi (", "Confirm & call taxi (") + fixerHireCart.Count + (fixerHireCart.Count == 1 ? L(" guardia", " guard") : L(" guardias", " guards")) + " - $" + total + ")",
                    L("Pedido actual (llegaran juntos en 1 taxi):\n", "Current order (arriving together in 1 taxi):\n") + BuildFixerCartSummary() + L("\n\nPlazas libres restantes: " + freeLeft + " | Enter para confirmar y pagar $" + total + ".", "\n\nFree slots remaining: " + freeLeft + " | Enter to confirm & pay $" + total + "."),
                    true,
                    () => ConfirmFixerHireCart(capturedZone),
                    System.Drawing.Color.FromArgb(255, 120, 255, 145),
                    true);
                AddMenuEntry(L("Vaciar pedido", "Clear order"), L("Elimina los guardias del pedido actual sin cobrar nada.", "Removes all guards from current order with no charge."), true, () => {
                    fixerHireCart.Clear();
                    BuildMenuEntries();
                }, System.Drawing.Color.FromArgb(255, 255, 180, 130));
            }

            for (int i = 0; i < activeFixerZone.AvailableTiers.Length; i++) {
                GuardTier tier = activeFixerZone.AvailableTiers[i];
                string roleName, extra;
                int cost, maxHp, maxArm, acc, sal, kits;
                Weapon w1, w2;
                bool helmet;
                GetTierPreviewStats(tier, out roleName, out cost, out maxHp, out maxArm, out acc, out sal, out kits, out w1, out w2, out helmet, out extra);

                SkinOption[] allSkins = tierSkins.ContainsKey(tier) ? tierSkins[tier] : null;
                int skinCount = (allSkins != null) ? allSkins.Length : 1;

                string label = roleName + " ($" + cost + ") [" + skinCount + " skins]";
                string weaponsText = GetShortWeaponName(w1) + (IsEquippableWeapon(w2) ? (" + " + GetShortWeaponName(w2)) : "");
                string info = roleName + " - " + extra
                    + L("\nApariencias exclusivas disponibles: ", "\nAvailable exclusive skins: ") + skinCount
                    + L(" | Huecos libres: ", " | Free slots: ") + freeLeft
                    + "\n\nHP " + maxHp + L(" | Chaleco ", " | Armor ") + maxArm + L(" | Prec ", " | Acc ") + acc + "%"
                    + L("\nSueldo: $" + sal + " cada " + salaryIntervalMinutes + " min", "\nSalary: $" + sal + " every " + salaryIntervalMinutes + " min")
                    + L("\nArmas: ", "\nWeapons: ") + weaponsText
                    + L("\n\nPulsa Enter para elegir skin y sumar al pedido del taxi.", "\n\nPress Enter to pick a skin and add to your taxi order.");

                GuardTier capturedTier = tier;
                AddMenuEntry(label, info, true, () => { fixerSelectedTier = capturedTier; NavigateMenuTo("fixer_skin"); }, System.Drawing.Color.White, false);
            }
        }

        private void BuildFixerSkinMenuEntries() {
            AddMenuEntry(L("< Volver a roles", "< Back to roles"), L("Volver a la lista de roles del Reclutador.", "Return to Recruiter roles list."), true, () => NavigateMenuTo("fixer_hire"));
            if (activeFixerZone == null) return;

            string roleName, extra;
            int cost, maxHp, maxArm, acc, sal, kits;
            Weapon w1, w2;
            bool helmet;
            GetTierPreviewStats(fixerSelectedTier, out roleName, out cost, out maxHp, out maxArm, out acc, out sal, out kits, out w1, out w2, out helmet, out extra);

            SkinOption[] skins;
            if (!tierSkins.TryGetValue(fixerSelectedTier, out skins) || skins == null || skins.Length == 0) {
                skins = new SkinOption[] { new SkinOption("M_Y_BOUNCER_02", L("Estandar", "Standard"), false) };
            }

            int freeLeft = Math.Max(0, GetRemainingGuardSlots() - fixerHireCart.Count);
            bool autoConfirmOnAdd = (freeLeft <= 1 || (fixerHireCart.Count + 1) >= 3);
            string actionHint = autoConfirmOnAdd
                ? L("\n\nEnter: sumar y pedir taxi de inmediato (ultimo hueco).", "\n\nEnter: add & dispatch taxi immediately (last slot).")
                : L("\n\nEnter: anadir al pedido del taxi (puedes sumar mas o confirmar despues).", "\n\nEnter: add to taxi order (add more or confirm right after).");

            string weaponsText = GetShortWeaponName(w1) + (IsEquippableWeapon(w2) ? (" + " + GetShortWeaponName(w2)) : "");
            for (int i = 0; i < skins.Length; i++) {
                SkinOption sk = skins[i];
                int capturedIdx = i;
                GuardTier capturedTier = fixerSelectedTier;
                FixerZone capturedZone = activeFixerZone;
                string genderLabel = sk.IsFemale ? L("Femenina", "Female") : L("Masculina", "Male");
                string label = (i + 1) + ". " + sk.Label + " ($" + cost + ")";
                string info = L("Anadir ", "Add ") + roleName + " - " + sk.Label
                    + L("\nModelo: ", "\nModel: ") + sk.ModelName + " (" + genderLabel + ")"
                    + "\n\nHP " + maxHp + L(" | Chaleco ", " | Armor ") + maxArm + L(" | Prec ", " | Acc ") + acc + "%"
                    + L("\nSueldo: $" + sal + " cada " + salaryIntervalMinutes + " min", "\nSalary: $" + sal + " every " + salaryIntervalMinutes + " min")
                    + L("\nArmas: ", "\nWeapons: ") + weaponsText
                    + actionHint;
                AddMenuEntry(label, info, true, () => {
                    selectedSkinIndexByTier[capturedTier] = capturedIdx;
                    AddGuardToFixerCart(capturedTier, capturedZone);
                }, System.Drawing.Color.FromArgb(255, 175, 235, 255), false);
            }
        }

        private void ExecuteRecruiterPurchase(Action purchaseAction, bool rebuildMenu) {
            if (purchaseAction == null) return;
            int before = Player.Money;
            purchaseAction();
            if (Player.Money < before) {
                RecruiterSpeak(activeFixerZone, PickBanter(RecruiterSaleLines), "GENERIC_THANKS");
            }
            if (rebuildMenu) BuildMenuEntries();
        }

        private void BuildFixerSuppliesMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu del Reclutador.", "Return to Recruiter menu."), true, () => NavigateMenuTo("fixer_main"));
            if (activeFixerZone == null) return;

            CleanupGuards();
            SyncActiveContacts();
            int totalAmmoCost = GetTotalAmmoPackCost();
            string ammoBreakdown = BuildAmmoRefillBreakdown();
            int missingKits = CountMissingMedkits();
            int totalKitCost = missingKits * costMedkitRefill;

            if (activeGuards.Count == 0) {
                AddMenuEntry(L("(Sin companeros activos)", "(No active guards)"), L("Contrata o llama a un companero para comprarle armas en esta zona.", "Hire or call a bodyguard to buy local weapons for them."), false, null, System.Drawing.Color.FromArgb(255, 190, 190, 190));
            } else {
                for (int i = 0; i < activeGuards.Count; i++) {
                    GuardEntry g = activeGuards[i];
                    int capturedIdx = i;
                    string label = (i + 1) + ". " + g.Contact.Name + " (" + g.Contact.RoleName + ")";
                    string info = L("Comprar armas para ", "Buy weapons for ") + g.Contact.Name + L(" con ", " with ") + activeFixerZone.FixerName
                        + L("\nArsenal actual: ", "\nCurrent loadout: ") + BuildArsenalSummary(g.Contact)
                        + L("\nEspacios de fuego: ", "\nFirearm slots: ") + (g.Contact.Arsenal != null ? g.Contact.Arsenal.Count : 0) + "/" + maxArsenal
                        + L("\n\nPulsa Enter para ver las armas disponibles con este reclutador.", "\n\nPress Enter to browse available weapons with this recruiter.");
                    AddMenuEntry(label, info, true, () => {
                        fixerSupplyGuardIndex = capturedIdx;
                        NavigateMenuTo("fixer_guard_weapons");
                    }, System.Drawing.Color.FromArgb(255, 160, 235, 255));
                }
            }

            string ammoInfo = L("Repone un cargador/paquete realista por cada arma con espacio libre (precio proporcional segun calibre y balas faltantes).", "Refills one realistic ammo pack per weapon with room left (proportionally priced by caliber and missing rounds).")
                + L("\nGuardias necesitando municion: ", "\nGuards needing ammo: ") + CountGuardsNeedingAmmo()
                + (!string.IsNullOrEmpty(ammoBreakdown) ? ("\n\n" + ammoBreakdown) : L("\n\nTodo el equipo tiene la municion llena.", "\n\nAll squad weapons are full."));
            AddMenuEntry(L("Comprar municion ($", "Buy ammo ($") + totalAmmoCost + ")", ammoInfo, true, () => ExecuteRecruiterPurchase(TryBuyAmmo, true), System.Drawing.Color.White, true);
            AddMenuEntry(L("Recargar botiquines ($", "Refill medkits ($") + totalKitCost + ")", L("Recarga botiquines de medicos/elites. Faltan: ", "Refill medkits for medics/elites. Missing: ") + missingKits + ".", true, () => ExecuteRecruiterPurchase(TryRefillMedkits, true), System.Drawing.Color.White, true);
        }

        private void BuildFixerGuardWeaponsMenuEntries() {
            AddMenuEntry(L("< Volver a suministros", "< Back to supplies"), L("Volver a la lista de companeros y suministros.", "Return to guard list and supplies."), true, () => NavigateMenuTo("fixer_supplies"));
            if (activeFixerZone == null) return;

            CleanupGuards();
            if (fixerSupplyGuardIndex < 0 || fixerSupplyGuardIndex >= activeGuards.Count) {
                AddMenuEntry(L("(Companero no disponible)", "(Guard unavailable)"), L("Ese companero ya no esta activo.", "That bodyguard is no longer active."), false, null);
                return;
            }

            GuardEntry g = activeGuards[fixerSupplyGuardIndex];
            EnsureArsenalFromLegacy(g.Contact);
            string meleeSlot = IsEquippableWeapon(g.Contact.MeleeWeapon) ? GetShortWeaponName(g.Contact.MeleeWeapon) : L("vacio", "empty");
            AddMenuEntry(L("Arsenal: ", "Loadout: ") + BuildArsenalSummary(g.Contact), g.Contact.Name + " (" + g.Contact.RoleName + ")" + L("\nArmas de fuego: ", "\nFirearms: ") + g.Contact.Arsenal.Count + "/" + maxArsenal + " | Melee: " + meleeSlot + (CanDoMechanic(g.Contact) ? (L("\nKits de reparacion: ", "\nRepair kits: ") + g.Contact.RepairKits + "/" + Math.Max(initialRepairKits, g.Contact.MaxRepairKits)) : "") + L("\nContacto: ", "\nContact: ") + activeFixerZone.FixerName, false, null, System.Drawing.Color.FromArgb(255, 255, 225, 140));

            if (CanDoMechanic(g.Contact)) {
                int maxRk = Math.Max(initialRepairKits, g.Contact.MaxRepairKits);
                AddMenuEntry(
                    L("Kit de reparacion +1 ($", "Repair Kit +1 ($") + costRepairKit + ") [" + g.Contact.RepairKits + "/" + maxRk + "]",
                    L("Recarga 1 kit de reparacion de motor para " + g.Contact.Name + " (permite reparar coches sin coste de piezas).", "Refill 1 engine repair kit for " + g.Contact.Name + " (allows free field car repairs)."),
                    true,
                    () => ExecuteRecruiterPurchase(() => BuyRepairKitForGuard(fixerSupplyGuardIndex), true),
                    System.Drawing.Color.FromArgb(255, 150, 255, 190));
            }

            int maxPackIdx = Math.Min(weaponPacks.Count - 1, activeFixerZone.MaxWeaponPackIndex);
            for (int i = 0; i <= maxPackIdx; i++) {
                WeaponPack wp = weaponPacks[i];
                Weapon capturedW = wp.Primary;
                int capturedCost = wp.CostPerGuard;
                string capturedLabel = wp.Label;
                AddMenuEntry(capturedLabel + " ($" + capturedCost + ")", L("Compra y equipa " + capturedLabel + " a " + g.Contact.Name + " con municion inicial.", "Buy and equip " + capturedLabel + " for " + g.Contact.Name + " with starting ammo."), true, () => ExecuteRecruiterPurchase(() => BuyWeaponForGuard(fixerSupplyGuardIndex, capturedW, capturedCost), true), System.Drawing.Color.White, true);
            }

            AddMenuEntry(L("Bate de beisbol ($", "Baseball Bat ($") + costMeleeBat + ")", L("Arma melee para el espacio extra de ", "Melee weapon for ") + g.Contact.Name + ".", true, () => ExecuteRecruiterPurchase(() => BuyWeaponForGuard(fixerSupplyGuardIndex, Weapon.Melee_BaseballBat, costMeleeBat), true), System.Drawing.Color.White, true);
            AddMenuEntry(L("Cuchillo ($", "Knife ($") + costMeleeKnife + ")", L("Arma melee para el espacio extra de ", "Melee weapon for ") + g.Contact.Name + ".", true, () => ExecuteRecruiterPurchase(() => BuyWeaponForGuard(fixerSupplyGuardIndex, Weapon.Melee_Knife, costMeleeKnife), true), System.Drawing.Color.White, true);
        }

        private void AddGuardToFixerCart(GuardTier tier, FixerZone zone) {
            if (recruiterCallPending) {
                ShowMessage(L("El Reclutador ya esta haciendo una llamada...", "The Recruiter is already making a call..."), 2400);
                return;
            }
            int freeSlots = GetRemainingGuardSlots();
            if (freeSlots - fixerHireCart.Count <= 0) {
                ShowMessage(L("No quedan huecos libres en tu equipo (" + activeGuards.Count + "/" + maxGuards + ").", "No free squad slots left (" + activeGuards.Count + "/" + maxGuards + ")."), 3000);
                return;
            }
            if (fixerHireCart.Count >= 3) {
                ShowMessage(L("Maximo 3 guardias por taxi. Confirma el pedido arriba.", "Max 3 guards per taxi. Confirm your order above."), 2800);
                NavigateMenuTo("fixer_hire");
                return;
            }

            string roleName, extra;
            int cost, maxHp, maxArm, acc, sal, kits;
            Weapon w1, w2;
            bool helmet;
            GetTierPreviewStats(tier, out roleName, out cost, out maxHp, out maxArm, out acc, out sal, out kits, out w1, out w2, out helmet, out extra);

            int projectedTotal = GetFixerCartTotalCost() + cost;
            if (!CanAfford(projectedTotal)) return;

            SkinOption skin = GetSelectedSkinForTier(tier);
            PendingHireItem item = new PendingHireItem();
            item.Tier = tier;
            item.Skin = skin;
            item.RoleName = roleName;
            item.Cost = cost;
            fixerHireCart.Add(item);

            if (fixerHireCart.Count >= 3 || (freeSlots - fixerHireCart.Count) <= 0) {
                ConfirmFixerHireCart(zone);
                return;
            }

            ShowMessage(L("Anadido al taxi: ", "Added to taxi order: ") + roleName + " (" + fixerHireCart.Count + "/" + Math.Min(3, freeSlots) + L("). Suma otro o confirma arriba.", "). Add more or confirm above."), 2800);
            NavigateMenuTo("fixer_hire");
            menuSelectedIndex = 1;
        }

        private void ConfirmFixerHireCart(FixerZone zone) {
            if (recruiterCallPending) {
                ShowMessage(L("El Reclutador ya esta llamando a tus contactos...", "The Recruiter is already calling your contacts..."), 2400);
                return;
            }
            if (fixerHireCart.Count == 0) return;

            int freeSlots = GetRemainingGuardSlots();
            if (freeSlots <= 0) {
                HasFreeSlot();
                return;
            }

            int countToHire = Math.Min(fixerHireCart.Count, Math.Min(freeSlots, 3));
            int totalCost = 0;
            for (int i = 0; i < countToHire; i++) totalCost += fixerHireCart[i].Cost;
            if (!CanAfford(totalCost)) return;

            List<GuardContact> hiredBatch = new List<GuardContact>();
            for (int i = 0; i < countToHire; i++) {
                PendingHireItem it = fixerHireCart[i];
                string roleName, extra;
                int cost, maxHp, maxArm, acc, sal, kits;
                Weapon w1, w2;
                bool helmet;
                GetTierPreviewStats(it.Tier, out roleName, out cost, out maxHp, out maxArm, out acc, out sal, out kits, out w1, out w2, out helmet, out extra);

                Model model = ParseModel(it.Skin.ModelName, "M_Y_BOUNCER_02");
                if (!model.isValid) model = new Model("M_Y_BOUNCER_02");

                GuardContact contact = new GuardContact();
                contact.Id = nextContactId++;
                contact.Name = GenerateUniqueName(it.Skin.ModelName, it.Skin.IsFemale ? Gender.Female : Gender.Male);
                contact.Tier = it.Tier;
                contact.RoleName = roleName;
                contact.ModelHash = model.Hash;
                contact.MaxHealth = maxHp;
                contact.Health = maxHp;
                contact.MaxArmor = maxArm;
                contact.Armor = maxArm;
                contact.Accuracy = acc;
                contact.Loyalty = initialLoyalty;
                contact.Helmet = helmet;
                contact.Salary = sal;
                contact.RecruitCost = cost;
                contact.Medkits = kits;
                contact.MaxMedkits = kits;
                contact.RepairKits = (it.Tier == GuardTier.Mechanic) ? initialRepairKits : 0;
                contact.MaxRepairKits = (it.Tier == GuardTier.Mechanic) ? initialRepairKits : 0;
                contact.PrimaryWeapon = w1;
                contact.SecondaryWeapon = w2;
                contact.Ammo = GetInitialAmmoForWeapon(w1);
                contact.SecondaryAmmo = IsEquippableWeapon(w2) ? GetInitialAmmoForWeapon(w2) : 0;

                AddContactToRosterIfFits(contact);
                hiredBatch.Add(contact);
            }

            Player.Money -= totalCost;
            SaveRosterIfEnabled();

            recruiterCallingContacts.Clear();
            for (int i = 0; i < hiredBatch.Count; i++) recruiterCallingContacts.Add(hiredBatch[i]);
            recruiterCallingZone = zone;
            recruiterCallPending = true;
            recruiterCallRemainingMs = 2500.0;

            CloseMenu();

            try {
                if (zone != null && Exists(zone.FixerPed) && !zone.FixerPed.isDead) {
                    zone.FixerPed.Task.ClearAll();
                    zone.FixerPed.Task.UseMobilePhone(2800);
                }
            } catch { }

            string names = JoinContactNames(hiredBatch);
            if (hiredBatch.Count == 1) {
                RecruiterSpeak(zone, L("Dame un segundo, llamo a " + names + " para que venga en taxi.", "Give me a sec, calling " + names + " to come by taxi."), "GENERIC_YES");
            } else {
                RecruiterSpeak(zone, L("Dame un segundo, llamo a " + names + " para que vengan juntos en taxi.", "Give me a sec, calling " + names + " to come together in one taxi."), "GENERIC_YES");
            }
            ShowMessage((zone != null ? zone.FixerName : L("Reclutador", "Recruiter")) + L(" esta llamando a ", " is calling ") + names + " (-$" + totalCost + ")", 3800);
        }

        private void CompletePendingRecruiterCall() {
            List<GuardContact> batch = new List<GuardContact>();
            for (int i = 0; i < recruiterCallingContacts.Count; i++) batch.Add(recruiterCallingContacts[i]);
            FixerZone zone = recruiterCallingZone;
            recruiterCallPending = false;
            recruiterCallRemainingMs = 0.0;
            recruiterCallingContacts.Clear();
            recruiterCallingZone = null;

            try {
                if (zone != null && Exists(zone.FixerPed) && !zone.FixerPed.isDead) {
                    zone.FixerPed.Task.StandStill(-1);
                }
            } catch { }

            if (batch.Count == 0) return;
            if (!Player.isPlaying || !Exists(Player.Character) || !Player.Character.isAlive) return;

            Vector3 playerPos = Player.Character.Position;
            if (TrySpawnContactsInTaxi(batch, playerPos, false, true)) {
                RecruiterSpeak(zone, PickBanter(RecruiterSaleLines), "GENERIC_THANKS");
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
                GiveGuardArsenal(spawned, c, true);
                GuardEntry entry = ActivateGuardPed(spawned, c, true);
                if (entry == null) {
                    SafeDeletePed(spawned);
                    continue;
                }
                entry.HudSpawnGraceMs = 500.0;
                if (firstEntry == null) firstEntry = entry;
                arrived++;
            }
            if (arrived > 0) {
                ShowMessage(JoinContactNames(batch) + L(" llego y se unio a tu equipo.", " arrived and joined your squad."), 3800);
                RecruiterSpeak(zone, PickBanter(RecruiterSaleLines), "GENERIC_THANKS");
                if (firstEntry != null) GuardBanter(firstEntry, PickBanter(BanterHiredLines), "GENERIC_THANKS");
            }
        }


    }
}
