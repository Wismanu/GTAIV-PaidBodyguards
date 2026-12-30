using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GTA;

namespace PaidBodyguardsMod {

    public partial class PaidBodyguards {


        private void AddTierSkinGroup(GuardTier tier, string nameEs, string nameEn, SkinOption[] skins) {
            if (skins == null || skins.Length == 0) return;
            List<SkinGroup> groups;
            if (!tierSkinGroups.TryGetValue(tier, out groups) || groups == null) {
                groups = new List<SkinGroup>();
                tierSkinGroups[tier] = groups;
            }
            groups.Add(new SkinGroup(nameEs, nameEn, skins));
        }

        private void RebuildFlatTierSkinsFromGroups() {
            tierSkins.Clear();
            foreach (KeyValuePair<GuardTier, List<SkinGroup>> kv in tierSkinGroups) {
                List<SkinOption> flat = new List<SkinOption>();
                List<SkinGroup> grps = kv.Value;
                if (grps != null) {
                    for (int g = 0; g < grps.Count; g++) {
                        if (grps[g] == null || grps[g].Skins == null) continue;
                        for (int s = 0; s < grps[g].Skins.Length; s++) {
                            flat.Add(grps[g].Skins[s]);
                        }
                    }
                }
                tierSkins[kv.Key] = flat.ToArray();
            }
        }

        private void InitTierSkins() {
            tierSkins.Clear();
            tierSkinGroups.Clear();
            selectedSkinIndexByTier.Clear();
            selectedSkinIndexByGroup.Clear();

            // Skins categorizadas estrictamente por rol y sub-faccion (100% verificadas en peds.ide de GTA IV).
            AddTierSkinGroup(GuardTier.Bum, "Vagabundos", "Bums", new SkinOption[] {
                new SkinOption("M_M_trampblack", "Vagabundo", false),
                new SkinOption("M_M_Genbum_01", "Vagabundo veterano", false),
                new SkinOption("M_M_Loonywhite", "Vagabundo callejero", false),
                new SkinOption("M_M_LoonyBlack", "Vagabundo urbano", false),
                new SkinOption("M_O_street_01", "Indigente mayor", false),
                new SkinOption("M_M_Alcoholic", "Borracho callejero", false),
                new SkinOption("M_M_Crackhead", "Indigente de barrio", false)
            });

            AddTierSkinGroup(GuardTier.Civilian, "Barrio (Hombres)", "Street (Male)", new SkinOption[] {
                new SkinOption("M_Y_GenStreet_11", "Vecino callejero", false),
                new SkinOption("M_Y_GenStreet_16", "Joven de barrio", false),
                new SkinOption("M_Y_GenStreet_20", "Chico urbano", false),
                new SkinOption("M_Y_street_01", "Peaton urbano", false)
            });
            AddTierSkinGroup(GuardTier.Civilian, "Trabajadores", "Workers", new SkinOption[] {
                new SkinOption("M_M_Trucker_01", "Camionero", false),
                new SkinOption("M_Y_construct_01", "Obrero", false)
            });
            AddTierSkinGroup(GuardTier.Civilian, "Mujeres", "Female", new SkinOption[] {
                new SkinOption("F_Y_street_02", "Chica de barrio", true),
                new SkinOption("F_Y_PEastEuro_01", "Vecina Broker", true)
            });

            AddTierSkinGroup(GuardTier.Mechanic, "Mecanicos", "Mechanics", new SkinOption[] {
                new SkinOption("M_Y_Mechanic_02", "Mecanico de taller", false),
                new SkinOption("M_M_Factory_01", "Tecnico industrial", false),
                new SkinOption("M_Y_construct_03", "Especialista de motor", false),
                new SkinOption("M_Y_airworker", "Mecanico de pista", false)
            });

            // Pandillero: 10 facciones completas de GTA IV con TODAS sus skins reales de peds.ide (44 modelos!)
            AddTierSkinGroup(GuardTier.Gang, "Albaneses", "Albanians", new SkinOption[] {
                new SkinOption("M_Y_GAlb_Lo_01", "Albanes #1", false),
                new SkinOption("M_Y_GAlb_Lo_02", "Albanes #2", false),
                new SkinOption("M_Y_GAlb_Lo_03", "Albanes pesado", false),
                new SkinOption("M_Y_GALB_LO_04", "Albanes #4", false)
            });
            AddTierSkinGroup(GuardTier.Gang, "Mafia Rusa", "Russian Mob", new SkinOption[] {
                new SkinOption("M_Y_GRus_Lo_01", "Ruso callejero #1", false),
                new SkinOption("M_Y_GRus_Lo_02", "Ruso callejero #2", false),
                new SkinOption("M_Y_GRus_Hi_02", "Ruso capataz", false),
                new SkinOption("M_O_GRus_Hi_01", "Ruso veterano", false),
                new SkinOption("M_Y_GRu2_Lo_01", "Ruso Bratva #1", false),
                new SkinOption("M_M_GRu2_Lo_02", "Ruso Bratva #2", false),
                new SkinOption("M_M_GRu2_Hi_01", "Ruso Bratva #3", false),
                new SkinOption("M_M_GRu2_Hi_02", "Ruso Bratva veterano", false)
            });
            AddTierSkinGroup(GuardTier.Gang, "Jamaicanos", "Jamaicans", new SkinOption[] {
                new SkinOption("M_Y_GJam_Lo_01", "Jamaicano urbano #1", false),
                new SkinOption("M_Y_GJam_Lo_02", "Jamaicano urbano #2", false),
                new SkinOption("M_M_GJam_Hi_01", "Rasta veterano #1", false),
                new SkinOption("M_M_GJam_Hi_02", "Rasta veterano #2", false),
                new SkinOption("M_M_GJam_Hi_03", "Rasta veterano #3", false)
            });
            AddTierSkinGroup(GuardTier.Gang, "Moteros Lost / AoD", "Bikers (Lost / AoD)", new SkinOption[] {
                new SkinOption("M_Y_GBik_Lo_01", "Motero Lost #1", false),
                new SkinOption("M_Y_GBik_Lo_02", "Motero Lost #2", false),
                new SkinOption("M_M_GBik_Lo_03", "Motero veterano", false),
                new SkinOption("M_Y_GBik02_Lo_02", "Motero joven", false),
                new SkinOption("M_Y_GBik_Hi_01", "Motero AoD #1", false),
                new SkinOption("M_Y_GBik_Hi_02", "Motero AoD pesado", false)
            });
            AddTierSkinGroup(GuardTier.Gang, "Irlandeses", "Irish Mob", new SkinOption[] {
                new SkinOption("M_Y_GIRI_Lo_01", "Irlandes #1", false),
                new SkinOption("M_Y_GIRI_Lo_02", "Irlandes #2", false),
                new SkinOption("M_Y_GIRI_Lo_03", "Irlandes #3", false)
            });
            AddTierSkinGroup(GuardTier.Gang, "Latinos (Spanish Lords)", "Spanish Lords", new SkinOption[] {
                new SkinOption("M_Y_GLAT_Lo_01", "Latino urbano #1", false),
                new SkinOption("M_Y_GLAT_Lo_02", "Latino urbano #2", false),
                new SkinOption("M_Y_GLAT_Hi_01", "Latino veterano #1", false),
                new SkinOption("M_Y_GLAT_Hi_02", "Latino veterano #2", false)
            });
            AddTierSkinGroup(GuardTier.Gang, "Hustlers (North Holland)", "North Holland Hustlers", new SkinOption[] {
                new SkinOption("M_Y_GAfr_Lo_01", "Hustler callejero #1", false),
                new SkinOption("M_Y_GAfr_Lo_02", "Hustler callejero #2", false),
                new SkinOption("M_Y_GAfr_Hi_01", "Hustler jefe", false),
                new SkinOption("M_Y_GAfr_Hi_02", "Hustler pesado", false)
            });
            AddTierSkinGroup(GuardTier.Gang, "Triada", "Triads", new SkinOption[] {
                new SkinOption("M_Y_GTri_Lo_01", "Triada callejero #1", false),
                new SkinOption("M_Y_GTri_Lo_02", "Triada callejero #2", false),
                new SkinOption("M_M_GTri_Hi_01", "Triada capataz", false),
                new SkinOption("M_M_GTri_Hi_02", "Triada pesado", false)
            });
            AddTierSkinGroup(GuardTier.Gang, "Mafia Italiana", "Italian Mafia", new SkinOption[] {
                new SkinOption("M_Y_GMaf_Lo_01", "Soldado Mafia #1", false),
                new SkinOption("M_Y_GMaf_Lo_02", "Soldado Mafia #2", false),
                new SkinOption("M_Y_GMaf_Hi_01", "Capitan Mafia #1", false),
                new SkinOption("M_Y_GMaf_Hi_02", "Capitan Mafia #2", false)
            });
            AddTierSkinGroup(GuardTier.Gang, "Coreanos", "Korean Mob", new SkinOption[] {
                new SkinOption("M_Y_GKor_Lo_01", "Coreano #1", false),
                new SkinOption("M_Y_GKor_Lo_02", "Coreano #2", false)
            });

            AddTierSkinGroup(GuardTier.Fireman, "Bomberos", "Firefighters", new SkinOption[] {
                new SkinOption("M_Y_Fireman", "Bombero FDLC", false),
                new SkinOption("M_Y_construct_02", "Rescatista industrial", false)
            });
            AddTierSkinGroup(GuardTier.Medic, "Medicos", "Medics", new SkinOption[] {
                new SkinOption("M_Y_pmedic", "Paramedico", false),
                new SkinOption("M_M_doctor_01", "Doctor", false),
                new SkinOption("F_Y_Doctor_01", "Doctora", true),
                new SkinOption("F_Y_nurse", "Enfermera", true)
            });
            AddTierSkinGroup(GuardTier.Cop, "Policia", "Police", new SkinOption[] {
                new SkinOption("M_Y_Cop", "Oficial LCPD", false),
                new SkinOption("M_Y_Cop_Traffic", "Policia trafico", false),
                new SkinOption("M_Y_STROOPER", "Policia estatal", false),
                new SkinOption("M_M_FatCop_01", "Veterano LCPD", false)
            });
            AddTierSkinGroup(GuardTier.Troop, "Guardaespaldas", "Bodyguards", new SkinOption[] {
                new SkinOption("M_Y_bouncer_02", "Guardia club", false),
                new SkinOption("M_Y_bouncer_01", "Seguridad privado", false),
                new SkinOption("M_M_securityman", "Agente seguridad", false),
                new SkinOption("M_Y_Hardman_01", "Maton profesional", false),
                new SkinOption("M_Y_Goon_01", "Escolta urbano", false),
                new SkinOption("M_Y_Tough_05", "Guardaespaldas", false)
            });
            AddTierSkinGroup(GuardTier.CombatMedic, "Medicos de Combate", "Combat Medics", new SkinOption[] {
                new SkinOption("M_Y_pmedic", "Sanitario tactico", false),
                new SkinOption("M_M_doctor_01", "Medico de campo", false),
                new SkinOption("F_Y_Doctor_01", "Medica de campo", true),
                new SkinOption("M_Y_clubfit", "Enfermero tactico", false)
            });
            AddTierSkinGroup(GuardTier.Heavy, "Pesados", "Heavies", new SkinOption[] {
                new SkinOption("M_Y_Swat", "Operador NOOSE", false),
                new SkinOption("M_M_EE_Heavy_01", "Pesado Este-Euro", false),
                new SkinOption("M_M_EE_Heavy_02", "Mercenario pesado", false),
                new SkinOption("M_M_FatMob_01", "Tanque de la Mafia", false)
            });

            AddTierSkinGroup(GuardTier.Sniper, "Tiradores Rusos", "Russian Snipers", new SkinOption[] {
                new SkinOption("M_Y_GRus_Hi_02", "Tirador ruso", false),
                new SkinOption("M_O_GRus_Hi_01", "Veterano tirador", false),
                new SkinOption("M_M_GRu2_Hi_02", "Observador Bratva", false)
            });
            AddTierSkinGroup(GuardTier.Sniper, "Sindicatos / Mafia", "Syndicate / Mafia", new SkinOption[] {
                new SkinOption("M_Y_GMaf_Lo_01", "Observador Mafia", false),
                new SkinOption("M_Y_GMaf_Lo_02", "Tirador Mafia", false),
                new SkinOption("M_Y_GKor_Lo_01", "Francotirador coreano", false)
            });
            AddTierSkinGroup(GuardTier.Sniper, "Discretos", "Undercover", new SkinOption[] {
                new SkinOption("M_Y_shady_02", "Tirador discreto", false)
            });

            AddTierSkinGroup(GuardTier.Elite, "Agentes FIB", "FIB Agents", new SkinOption[] {
                new SkinOption("M_M_FBI", "Agente FIB", false)
            });
            AddTierSkinGroup(GuardTier.Elite, "Mafia Italiana", "Italian Mafia", new SkinOption[] {
                new SkinOption("M_Y_GMaf_Hi_01", "Ejecutivo Mafia", false),
                new SkinOption("M_Y_GMaf_Hi_02", "Sicario trajeado", false),
                new SkinOption("M_O_MPMobBoss", "Capo veterano", false)
            });
            AddTierSkinGroup(GuardTier.Elite, "Sindicatos / Triada", "Syndicates / Triads", new SkinOption[] {
                new SkinOption("M_M_GTri_Hi_01", "Elite Triada #1", false),
                new SkinOption("M_M_GTri_Hi_02", "Elite Triada #2", false),
                new SkinOption("M_Y_GAfr_Hi_01", "Operador trajeado", false)
            });
            AddTierSkinGroup(GuardTier.Elite, "Mafia Rusa", "Russian Mob", new SkinOption[] {
                new SkinOption("M_O_GRus_Hi_01", "Jefe ruso", false),
                new SkinOption("M_Y_GRus_Hi_02", "Sicario ruso", false),
                new SkinOption("M_M_GRu2_Hi_01", "Operador Bratva", false)
            });

            RebuildFlatTierSkinsFromGroups();
        }

        private List<SkinGroup> GetSkinGroupsForTier(GuardTier tier) {
            List<SkinGroup> groups;
            if (tierSkinGroups.TryGetValue(tier, out groups) && groups != null && groups.Count > 0) return groups;
            return null;
        }

        private bool HasMultipleSkinGroups(GuardTier tier) {
            List<SkinGroup> groups = GetSkinGroupsForTier(tier);
            return (groups != null && groups.Count > 1);
        }

        private string GetSkinGroupKey(GuardTier tier, int groupIndex) {
            return tier.ToString() + "_" + groupIndex;
        }

        private int GetSelectedSkinIndexInGroup(GuardTier tier, int groupIndex) {
            List<SkinGroup> groups = GetSkinGroupsForTier(tier);
            if (groups == null || groupIndex < 0 || groupIndex >= groups.Count) return 0;
            SkinOption[] skins = groups[groupIndex].Skins;
            if (skins == null || skins.Length == 0) return 0;
            int idx = 0;
            if (selectedSkinIndexByGroup.TryGetValue(GetSkinGroupKey(tier, groupIndex), out idx)) {
                if (idx >= 0 && idx < skins.Length) return idx;
            }
            return 0;
        }

        private SkinOption GetSelectedSkinInGroup(GuardTier tier, int groupIndex) {
            List<SkinGroup> groups = GetSkinGroupsForTier(tier);
            if (groups == null || groupIndex < 0 || groupIndex >= groups.Count) return GetSelectedSkinForTier(tier);
            SkinOption[] skins = groups[groupIndex].Skins;
            if (skins == null || skins.Length == 0) return GetSelectedSkinForTier(tier);
            int idx = GetSelectedSkinIndexInGroup(tier, groupIndex);
            return skins[idx];
        }

        private int GetGroupIndexForSelectedSkin(GuardTier tier) {
            List<SkinGroup> groups = GetSkinGroupsForTier(tier);
            if (groups == null || groups.Count <= 1) return 0;
            int flatIdx = 0;
            if (!selectedSkinIndexByTier.TryGetValue(tier, out flatIdx) || flatIdx < 0) return 0;
            int cursor = 0;
            for (int g = 0; g < groups.Count; g++) {
                int len = (groups[g].Skins != null) ? groups[g].Skins.Length : 0;
                if (flatIdx < cursor + len) {
                    selectedSkinIndexByGroup[GetSkinGroupKey(tier, g)] = flatIdx - cursor;
                    return g;
                }
                cursor += len;
            }
            return 0;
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
                ShowMessage(L("Sal al exterior/callejon para colocar al Reclutador.", "Go outside/alleyway to place the Recruiter."), 3000);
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
            ShowMessage(L("Reclutador de " + closest.Id + " movido a este punto y guardado en INI.", closest.Id + " Recruiter moved here and saved to INI."), 3500);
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
                    ShowMessage(L("Baja del vehiculo para hablar con " + nearInCar.FixerName + ".", "Exit your vehicle to talk to " + nearInCar.FixerName + "."), 2500);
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
            AddMenuEntry(L("Vehiculos (Comprar coche o moto)", "Vehicles (Buy car or bike)"), L("Catalogo de vehiculos exclusivos de " + z.Id + " con vista previa 3D y selector de color.\nNiko puede tener hasta 1 coche y 1 moto personal a la vez (descuento por intercambio al reemplazar el mismo tipo).", "Local vehicle catalog for " + z.Id + " with live 3D preview and paint selector.\nNiko can own 1 personal car and 1 personal bike at a time (trade-in credit when replacing same slot)."), true, () => NavigateMenuTo("fixer_vehicles"), System.Drawing.Color.FromArgb(255, 175, 255, 210));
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

        private int GetFixerHireFirstRoleIndex() {
            return (fixerHireCart.Count > 0) ? 3 : 1;
        }

        private void BuildFixerHireMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu del Reclutador.", "Return to Recruiter menu."), true, () => NavigateMenuTo("fixer_main"), System.Drawing.Color.FromArgb(255, 200, 212, 226));
            if (activeFixerZone == null || activeFixerZone.AvailableTiers == null) return;

            int playerCash = cachedMenuPlayerMoney;
            try {
                playerCash = Player.Money;
                cachedMenuPlayerMoney = playerCash;
            } catch { }

            FixerZone capturedZone = activeFixerZone;
            int freeLeft = Math.Max(0, GetRemainingGuardSlots() - fixerHireCart.Count);
            int cartCost = GetFixerCartTotalCost();
            if (fixerHireCart.Count > 0) {
                AddMenuEntry(
                    L("Confirmar y pedir taxi (", "Confirm & call taxi (") + fixerHireCart.Count + (fixerHireCart.Count == 1 ? L(" guardia", " guard") : L(" guardias", " guards")) + " - $" + cartCost.ToString("N0", CultureInfo.InvariantCulture) + ")",
                    L("Pedido actual (llegaran juntos en 1 taxi):\n", "Current order (arriving together in 1 taxi):\n") + BuildFixerCartSummary() + L("\n\nPlazas libres restantes: " + freeLeft + " | Enter para confirmar y pagar $" + cartCost + ".", "\n\nFree slots remaining: " + freeLeft + " | Enter to confirm & pay $" + cartCost + "."),
                    true,
                    () => ConfirmFixerHireCart(capturedZone),
                    System.Drawing.Color.FromArgb(255, 120, 255, 145),
                    true);
                AddMenuEntry(L("Vaciar pedido", "Clear order"), L("Elimina los guardias del pedido actual sin cobrar nada.", "Removes all guards from current order with no charge."), true, () => {
                    fixerHireCart.Clear();
                    BuildMenuEntries();
                    RequestGuardShowroomPreviewForSelection(true);
                }, System.Drawing.Color.FromArgb(255, 255, 175, 125));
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
                bool affordable = (playerCash >= (cartCost + cost));

                string label = roleName + " ($" + cost.ToString("N0", CultureInfo.InvariantCulture) + ") [" + skinCount + " skins]";
                string weaponsText = GetShortWeaponName(w1) + (IsEquippableWeapon(w2) ? (" + " + GetShortWeaponName(w2)) : "");
                string info = roleName + " - " + extra
                    + L("\nApariencias exclusivas disponibles: ", "\nAvailable exclusive skins: ") + skinCount
                    + L(" | Huecos libres: ", " | Free slots: ") + freeLeft
                    + "\n\nHP " + maxHp + L(" | Chaleco ", " | Armor ") + maxArm + L(" | Prec ", " | Acc ") + acc + "%"
                    + L("\nSueldo: $" + sal + " cada " + salaryIntervalMinutes + " min", "\nSalary: $" + sal + " every " + salaryIntervalMinutes + " min")
                    + L("\nArmas: ", "\nWeapons: ") + weaponsText
                    + L("\n\nPulsa Enter para elegir skin y sumar al pedido del taxi.", "\n\nPress Enter to pick a skin and add to your taxi order.");

                System.Drawing.Color rowCol = affordable
                    ? System.Drawing.Color.FromArgb(255, 245, 250, 255)
                    : System.Drawing.Color.FromArgb(255, 190, 155, 155);

                GuardTier capturedTier = tier;
                AddMenuEntry(label, info, true, () => {
                    fixerSelectedTier = capturedTier;
                    if (HasMultipleSkinGroups(capturedTier)) {
                        fixerSelectedSkinGroupIndex = GetGroupIndexForSelectedSkin(capturedTier);
                        NavigateMenuTo("fixer_skin_group");
                    } else {
                        fixerSelectedSkinGroupIndex = 0;
                        NavigateMenuTo("fixer_skin");
                    }
                }, rowCol, false);
            }
        }

        private void BuildFixerSkinGroupMenuEntries() {
            AddMenuEntry(L("< Volver a roles", "< Back to roles"), L("Volver a la lista de roles del Reclutador.", "Return to Recruiter roles list."), true, () => NavigateMenuTo("fixer_hire"), System.Drawing.Color.FromArgb(255, 200, 212, 226));
            if (activeFixerZone == null) return;

            int playerCash = cachedMenuPlayerMoney;
            try {
                playerCash = Player.Money;
                cachedMenuPlayerMoney = playerCash;
            } catch { }

            string roleName, extra;
            int cost, maxHp, maxArm, acc, sal, kits;
            Weapon w1, w2;
            bool helmet;
            GetTierPreviewStats(fixerSelectedTier, out roleName, out cost, out maxHp, out maxArm, out acc, out sal, out kits, out w1, out w2, out helmet, out extra);

            List<SkinGroup> groups = GetSkinGroupsForTier(fixerSelectedTier);
            if (groups == null || groups.Count == 0) return;

            bool affordable = (playerCash >= (GetFixerCartTotalCost() + cost));
            System.Drawing.Color rowCol = affordable
                ? System.Drawing.Color.FromArgb(255, 232, 246, 255)
                : System.Drawing.Color.FromArgb(255, 190, 155, 155);

            for (int g = 0; g < groups.Count; g++) {
                SkinGroup grp = groups[g];
                int capturedG = g;
                int skCount = (grp.Skins != null) ? grp.Skins.Length : 0;
                string gName = useEnglish ? grp.NameEn : grp.NameEs;
                string label = (g + 1) + ". " + gName + " [" + skCount + " skins]";
                string info = gName + " (" + roleName + ")" + L("\nPulsa Enter para ver las ", "\nPress Enter to browse all ") + skCount + L(" skins de esta categoria.", " skins in this category.");
                AddMenuEntry(label, info, true, () => {
                    fixerSelectedSkinGroupIndex = capturedG;
                    NavigateMenuTo("fixer_skin");
                }, rowCol, false);
            }
        }

        private void BuildFixerSkinMenuEntries() {
            bool hasGroups = HasMultipleSkinGroups(fixerSelectedTier);
            AddMenuEntry(
                hasGroups ? L("< Volver a categorias", "< Back to categories") : L("< Volver a roles", "< Back to roles"),
                hasGroups ? L("Volver a las facciones/categorias de este rol.", "Return to categories for this role.") : L("Volver a la lista de roles del Reclutador.", "Return to Recruiter roles list."),
                true,
                () => NavigateMenuTo(hasGroups ? "fixer_skin_group" : "fixer_hire"),
                System.Drawing.Color.FromArgb(255, 200, 212, 226));
            if (activeFixerZone == null) return;

            int playerCash = cachedMenuPlayerMoney;
            try {
                playerCash = Player.Money;
                cachedMenuPlayerMoney = playerCash;
            } catch { }

            string roleName, extra;
            int cost, maxHp, maxArm, acc, sal, kits;
            Weapon w1, w2;
            bool helmet;
            GetTierPreviewStats(fixerSelectedTier, out roleName, out cost, out maxHp, out maxArm, out acc, out sal, out kits, out w1, out w2, out helmet, out extra);

            SkinOption[] skins = null;
            List<SkinGroup> groups = GetSkinGroupsForTier(fixerSelectedTier);
            if (groups != null && groups.Count > 0) {
                int gIdx = fixerSelectedSkinGroupIndex;
                if (gIdx < 0 || gIdx >= groups.Count) gIdx = 0;
                skins = groups[gIdx].Skins;
            }
            if (skins == null || skins.Length == 0) {
                if (!tierSkins.TryGetValue(fixerSelectedTier, out skins) || skins == null || skins.Length == 0) {
                    skins = new SkinOption[] { new SkinOption("M_Y_BOUNCER_02", L("Estandar", "Standard"), false) };
                }
            }

            int freeLeft = Math.Max(0, GetRemainingGuardSlots() - fixerHireCart.Count);
            bool affordable = (playerCash >= (GetFixerCartTotalCost() + cost));
            bool autoConfirmOnAdd = (freeLeft <= 1 || (fixerHireCart.Count + 1) >= 3);
            string actionHint = autoConfirmOnAdd
                ? L("\n\nEnter: sumar y pedir taxi de inmediato (ultimo hueco).", "\n\nEnter: add & dispatch taxi immediately (last slot).")
                : L("\n\nEnter: anadir al pedido del taxi (puedes sumar mas o confirmar despues).", "\n\nEnter: add to taxi order (add more or confirm right after).");

            System.Drawing.Color skinRowCol = affordable
                ? System.Drawing.Color.FromArgb(255, 225, 244, 255)
                : System.Drawing.Color.FromArgb(255, 190, 155, 155);

            string weaponsText = GetShortWeaponName(w1) + (IsEquippableWeapon(w2) ? (" + " + GetShortWeaponName(w2)) : "");
            for (int i = 0; i < skins.Length; i++) {
                SkinOption sk = skins[i];
                int capturedIdx = i;
                int capturedGrp = fixerSelectedSkinGroupIndex;
                GuardTier capturedTier = fixerSelectedTier;
                FixerZone capturedZone = activeFixerZone;
                SkinOption capturedSkin = sk;
                string genderLabel = sk.IsFemale ? L("Femenina", "Female") : L("Masculina", "Male");
                string label = (i + 1) + ". " + sk.Label + " ($" + cost.ToString("N0", CultureInfo.InvariantCulture) + ")";
                string info = L("Anadir ", "Add ") + roleName + " - " + sk.Label
                    + L("\nModelo: ", "\nModel: ") + sk.ModelName + " (" + genderLabel + ")"
                    + "\n\nHP " + maxHp + L(" | Chaleco ", " | Armor ") + maxArm + L(" | Prec ", " | Acc ") + acc + "%"
                    + L("\nSueldo: $" + sal + " cada " + salaryIntervalMinutes + " min", "\nSalary: $" + sal + " every " + salaryIntervalMinutes + " min")
                    + L("\nArmas: ", "\nWeapons: ") + weaponsText
                    + actionHint;
                AddMenuEntry(label, info, true, () => {
                    selectedSkinIndexByGroup[GetSkinGroupKey(capturedTier, capturedGrp)] = capturedIdx;
                    AddGuardToFixerCart(capturedTier, capturedZone, capturedSkin);
                }, skinRowCol, false);
            }
        }

        // =========================================================================
        // Variantes de Apariencia de Ped (componentes 0..10 + accesorios 0..2)
        // =========================================================================

        private string CapturePedAppearanceString(Ped p) {
            if (!Exists(p)) return "";
            StringBuilder sb = new StringBuilder(96);
            for (int c = 0; c <= 10; c++) {
                if (c > 0) sb.Append(',');
                int d = 0;
                int t = 0;
                try { d = GTA.Native.Function.Call<int>("GET_CHAR_DRAWABLE_VARIATION", p, c); } catch { }
                try { t = GTA.Native.Function.Call<int>("GET_CHAR_TEXTURE_VARIATION", p, c); } catch { }
                sb.Append(d).Append(':').Append(t);
            }
            sb.Append('|');
            for (int slot = 0; slot <= 2; slot++) {
                if (slot > 0) sb.Append(',');
                int propIdx = -1;
                try {
                    GTA.Native.Pointer pi = typeof(int);
                    GTA.Native.Function.Call("GET_CHAR_PROP_INDEX", p, slot, pi);
                    propIdx = (int)pi;
                } catch { propIdx = -1; }
                sb.Append(propIdx);
            }
            return sb.ToString();
        }

        private void ApplyPedAppearanceString(Ped p, string data) {
            if (!Exists(p) || string.IsNullOrEmpty(data)) return;
            try {
                string[] parts = data.Split('|');
                if (parts.Length >= 1 && !string.IsNullOrEmpty(parts[0])) {
                    string[] comps = parts[0].Split(',');
                    int count = Math.Min(11, comps.Length);
                    for (int c = 0; c < count; c++) {
                        string[] dt = comps[c].Split(':');
                        if (dt.Length < 2) continue;
                        int d, t;
                        if (!int.TryParse(dt[0], out d) || !int.TryParse(dt[1], out t)) continue;
                        if (d < 0 || t < 0) continue;
                        int numD = 0;
                        try { numD = GTA.Native.Function.Call<int>("GET_NUMBER_OF_CHAR_DRAWABLE_VARIATIONS", p, c); } catch { numD = 0; }
                        if (numD <= 0 || d >= numD) continue;
                        int numT = 0;
                        try { numT = GTA.Native.Function.Call<int>("GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS", p, c, d); } catch { numT = 0; }
                        if (numT <= 0 || t >= numT) t = 0;
                        try { GTA.Native.Function.Call("SET_CHAR_COMPONENT_VARIATION", p, c, d, t); } catch { }
                    }
                }
                if (parts.Length >= 2 && !string.IsNullOrEmpty(parts[1])) {
                    string[] props = parts[1].Split(',');
                    int pCount = Math.Min(3, props.Length);
                    for (int slot = 0; slot < pCount; slot++) {
                        int propIdx;
                        if (!int.TryParse(props[slot], out propIdx)) continue;
                        if (propIdx >= 0) {
                            try { GTA.Native.Function.Call("SET_CHAR_PROP_INDEX", p, slot, propIdx); } catch { }
                        } else {
                            try { GTA.Native.Function.Call("CLEAR_CHAR_PROP", p, slot); } catch { }
                        }
                    }
                }
            } catch { }
        }

        private void ProbeGuardShowroomVariantPresets(Ped p) {
            guardShowroomVariantPresets.Clear();
            guardShowroomVariantIndex = 0;
            if (!Exists(p)) return;

            string initial = CapturePedAppearanceString(p);
            if (!string.IsNullOrEmpty(initial)) {
                guardShowroomVariantPresets.Add(initial);
            }

            // Verificar si este modelo de ped tiene mas de 1 variacion real de ropa/cara/texturas.
            bool hasVariations = false;
            for (int c = 0; c <= 10; c++) {
                int numD = 0;
                try { numD = GTA.Native.Function.Call<int>("GET_NUMBER_OF_CHAR_DRAWABLE_VARIATIONS", p, c); } catch { }
                if (numD > 1) { hasVariations = true; break; }
                if (numD == 1) {
                    int numT = 0;
                    try { numT = GTA.Native.Function.Call<int>("GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS", p, c, 0); } catch { }
                    if (numT > 1) { hasVariations = true; break; }
                }
            }

            if (hasVariations) {
                for (int attempt = 0; attempt < 16 && guardShowroomVariantPresets.Count < 8; attempt++) {
                    try { GTA.Native.Function.Call("SET_CHAR_RANDOM_COMPONENT_VARIATION", p); } catch { break; }
                    string sig = CapturePedAppearanceString(p);
                    if (string.IsNullOrEmpty(sig)) continue;
                    bool exists = false;
                    for (int k = 0; k < guardShowroomVariantPresets.Count; k++) {
                        if (guardShowroomVariantPresets[k] == sig) { exists = true; break; }
                    }
                    if (!exists) guardShowroomVariantPresets.Add(sig);
                }
                if (guardShowroomVariantPresets.Count > 0) {
                    ApplyPedAppearanceString(p, guardShowroomVariantPresets[0]);
                }
            }
        }

        private void CycleGuardShowroomVariant(int delta) {
            if (!Exists(guardShowroomPed)) return;
            if (guardShowroomVariantPresets.Count <= 1) {
                ShowMessage(L("Esta skin no tiene variantes extra de ropa/cara.", "This skin has no extra outfit/face variants."), 2000);
                return;
            }
            guardShowroomVariantIndex = (guardShowroomVariantIndex + delta) % guardShowroomVariantPresets.Count;
            if (guardShowroomVariantIndex < 0) guardShowroomVariantIndex += guardShowroomVariantPresets.Count;
            ApplyPedAppearanceString(guardShowroomPed, guardShowroomVariantPresets[guardShowroomVariantIndex]);
            try { guardShowroomPed.ForceHelmet(guardShowroomActiveHelmet); } catch { }
        }

        private string GetCurrentGuardVariantLabel(out bool hasVariants) {
            if (guardShowroomVariantPresets == null || guardShowroomVariantPresets.Count <= 1) {
                hasVariants = false;
                return L("Estandar (unica)", "Standard (single)");
            }
            hasVariants = true;
            int idx = guardShowroomVariantIndex;
            if (idx < 0 || idx >= guardShowroomVariantPresets.Count) idx = 0;
            return L("Estilo ", "Style ") + (idx + 1) + "/" + guardShowroomVariantPresets.Count;
        }

        // =========================================================================
        // Vista Previa 3D en Vivo de Companeros (E > Contratar personal / Skins)
        // =========================================================================

        private void CycleSelectedRoleSkinInHireMenu(int delta) {
            if (activeFixerZone == null) return;
            if (menuView == "fixer_skin_group") {
                List<SkinGroup> groups = GetSkinGroupsForTier(fixerSelectedTier);
                int gIdx = menuSelectedIndex - 1;
                if (groups == null || gIdx < 0 || gIdx >= groups.Count) return;
                SkinOption[] skins = groups[gIdx].Skins;
                if (skins == null || skins.Length <= 1) return;
                string key = GetSkinGroupKey(fixerSelectedTier, gIdx);
                int cur = GetSelectedSkinIndexInGroup(fixerSelectedTier, gIdx);
                cur = (cur + delta) % skins.Length;
                if (cur < 0) cur += skins.Length;
                selectedSkinIndexByGroup[key] = cur;
                confirmPendingIndex = -1;
                RequestGuardShowroomPreviewForSelection(true);
                RefreshMenuEntryInfo();
                return;
            }

            if (activeFixerZone.AvailableTiers == null) return;
            int roleIdx = menuSelectedIndex - GetFixerHireFirstRoleIndex();
            if (roleIdx < 0 || roleIdx >= activeFixerZone.AvailableTiers.Length) return;

            GuardTier tier = activeFixerZone.AvailableTiers[roleIdx];
            SkinOption[] allSkins;
            if (!tierSkins.TryGetValue(tier, out allSkins) || allSkins == null || allSkins.Length <= 1) return;

            int idx = 0;
            if (selectedSkinIndexByTier.TryGetValue(tier, out idx)) {
                idx = (idx + delta) % allSkins.Length;
                if (idx < 0) idx += allSkins.Length;
            } else {
                idx = (delta >= 0) ? 1 : (allSkins.Length - 1);
            }
            selectedSkinIndexByTier[tier] = idx;
            confirmPendingIndex = -1;
            RequestGuardShowroomPreviewForSelection(true);
            RefreshMenuEntryInfo();
        }

        private bool GetGuardShowroomTargetForSelection(out GuardTier tier, out SkinOption skin, out Weapon weapon, out bool helmet) {
            tier = GuardTier.Civilian;
            skin = null;
            weapon = Weapon.Unarmed;
            helmet = false;
            if (activeFixerZone == null) return false;

            if (menuView == "fixer_skin_group") {
                tier = fixerSelectedTier;
                List<SkinGroup> groups = GetSkinGroupsForTier(tier);
                if (groups == null || groups.Count == 0) return false;
                int gIdx = menuSelectedIndex - 1;
                if (gIdx < 0 || gIdx >= groups.Count) gIdx = Math.Max(0, Math.Min(fixerSelectedSkinGroupIndex, groups.Count - 1));
                skin = GetSelectedSkinInGroup(tier, gIdx);
            } else if (menuView == "fixer_skin") {
                tier = fixerSelectedTier;
                SkinOption[] skins = null;
                List<SkinGroup> groups = GetSkinGroupsForTier(tier);
                if (groups != null && groups.Count > 0) {
                    int gIdx = fixerSelectedSkinGroupIndex;
                    if (gIdx < 0 || gIdx >= groups.Count) gIdx = 0;
                    skins = groups[gIdx].Skins;
                }
                if (skins == null || skins.Length == 0) tierSkins.TryGetValue(tier, out skins);
                if (skins != null && skins.Length > 0) {
                    int idx = menuSelectedIndex - 1;
                    if (idx >= 0 && idx < skins.Length) skin = skins[idx];
                    else skin = skins[0];
                }
            } else if (menuView == "fixer_hire") {
                if (activeFixerZone.AvailableTiers == null || activeFixerZone.AvailableTiers.Length == 0) return false;
                int roleIdx = menuSelectedIndex - GetFixerHireFirstRoleIndex();
                if (roleIdx >= 0 && roleIdx < activeFixerZone.AvailableTiers.Length) {
                    tier = activeFixerZone.AvailableTiers[roleIdx];
                    skin = GetSelectedSkinForTier(tier);
                } else if (fixerHireCart.Count > 0) {
                    PendingHireItem last = fixerHireCart[fixerHireCart.Count - 1];
                    tier = last.Tier;
                    skin = last.Skin;
                } else {
                    tier = activeFixerZone.AvailableTiers[0];
                    skin = GetSelectedSkinForTier(tier);
                }
            } else {
                return false;
            }

            if (skin == null || string.IsNullOrEmpty(skin.ModelName)) return false;

            string rName, extra;
            int cost, hp, arm, acc, sal, kits;
            Weapon w1, w2;
            bool hel;
            GetTierPreviewStats(tier, out rName, out cost, out hp, out arm, out acc, out sal, out kits, out w1, out w2, out hel, out extra);
            weapon = w1;
            helmet = hel;
            return true;
        }

        private void RequestGuardShowroomPreviewForSelection(bool immediate) {
            if (!menuOpen || (menuView != "fixer_hire" && menuView != "fixer_skin_group" && menuView != "fixer_skin")) {
                StopGuardShowroomPreview(true);
                return;
            }

            GuardTier tier;
            SkinOption skin;
            Weapon weapon;
            bool helmet;
            if (!GetGuardShowroomTargetForSelection(out tier, out skin, out weapon, out helmet)) return;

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

            guardShowroomDesiredModel = skin.ModelName;
            guardShowroomDesiredWeapon = weapon;
            guardShowroomDesiredHelmet = helmet;

            bool sameActive = Exists(guardShowroomPed)
                && string.Equals(guardShowroomActiveModel, skin.ModelName, StringComparison.OrdinalIgnoreCase)
                && guardShowroomActiveWeapon == weapon
                && guardShowroomActiveHelmet == helmet;

            if (immediate || string.IsNullOrEmpty(guardShowroomActiveModel)) {
                guardShowroomSwitchDebounceMs = 0.0;
                BeginAsyncGuardShowroomModelLoad(skin.ModelName, weapon, helmet);
            } else if (!sameActive) {
                guardShowroomSwitchDebounceMs = 160.0;
            }
        }

        private void ReleasePendingGuardShowroomModel() {
            if (guardShowroomLoadingHash != 0) {
                try { GTA.Native.Function.Call("MARK_MODEL_AS_NO_LONGER_NEEDED", guardShowroomLoadingHash); } catch { }
                guardShowroomLoadingHash = 0;
            }
            guardShowroomLoadingModelName = "";
            guardShowroomLoadingElapsedMs = 0.0;
        }

        private void BeginAsyncGuardShowroomModelLoad(string modelName, Weapon weapon, bool helmet) {
            if (string.IsNullOrEmpty(modelName) || showroomSpotPos == Vector3.Zero) return;
            if (Exists(guardShowroomPed)
                && string.Equals(guardShowroomActiveModel, modelName, StringComparison.OrdinalIgnoreCase)
                && guardShowroomActiveWeapon == weapon
                && guardShowroomActiveHelmet == helmet) {
                ReleasePendingGuardShowroomModel();
                PositionShowroomCameraForPed();
                return;
            }
            if (guardShowroomLoadingHash != 0 && string.Equals(guardShowroomLoadingModelName, modelName, StringComparison.OrdinalIgnoreCase)) {
                return;
            }

            ReleasePendingGuardShowroomModel();
            try {
                Model m = new Model(modelName);
                if (!m.isValid) return;
                int hash = m.Hash;
                if (hash == 0) return;

                bool alreadyLoaded = false;
                try { alreadyLoaded = GTA.Native.Function.Call<bool>("HAS_MODEL_LOADED", hash); } catch { }
                if (alreadyLoaded) {
                    SpawnLoadedGuardShowroomPed(m, modelName, hash, weapon, helmet);
                } else {
                    GTA.Native.Function.Call("REQUEST_MODEL", hash);
                    guardShowroomLoadingHash = hash;
                    guardShowroomLoadingModelName = modelName;
                    guardShowroomLoadingElapsedMs = 0.0;
                }
            } catch {
                ReleasePendingGuardShowroomModel();
            }
        }

        private void PositionShowroomCameraForPed() {
            if (showroomSpotPos == Vector3.Zero) return;
            try {
                float camDist = 4.65f;
                float camHeight = 1.65f;
                float fx = -(float)Math.Cos(showroomCamAngleRad);
                float fy = -(float)Math.Sin(showroomCamAngleRad);
                Vector3 camPos = new Vector3(
                    showroomSpotPos.X - (fx * camDist),
                    showroomSpotPos.Y - (fy * camDist),
                    showroomSpotPos.Z + camHeight);

                // Encuadrar al companero de cuerpo completo en el cuadrante inferior derecho (debajo de la ficha).
                Vector3 right = new Vector3(fy, -fx, 0.0f);
                float leftShift = camDist * 0.25f;
                float upShift = 1.85f;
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

        private void SpawnLoadedGuardShowroomPed(Model m, string modelName, int modelHash, Weapon weapon, bool helmet) {
            if (showroomSpotPos == Vector3.Zero) return;

            if (Exists(guardShowroomPed)) {
                try {
                    guardShowroomPed.isRequiredForMission = false;
                    guardShowroomPed.Delete();
                } catch { }
            }
            guardShowroomPed = null;
            guardShowroomActiveModel = "";

            try {
                Ped p = World.CreatePed(m, new Vector3(showroomSpotPos.X, showroomSpotPos.Y, showroomSpotPos.Z + 0.05f));
                try { GTA.Native.Function.Call("MARK_MODEL_AS_NO_LONGER_NEEDED", modelHash); } catch { }
                if (!Exists(p)) return;

                p.isRequiredForMission = true;
                p.BlockPermanentEvents = true;
                p.WillUseCarsInCombat = false;
                try { GTA.Native.Function.Call("SET_CHAR_INVINCIBLE", p, true); } catch { }
                try { GTA.Native.Function.Call("SET_CHAR_COLLISION", p, false); } catch { }
                try { GTA.Native.Function.Call("SET_CHAR_HEADING", p, guardShowroomHeading); } catch { }
                try { GTA.Native.Function.Call("FREEZE_CHAR_POSITION", p, true); } catch { }
                try { p.Task.StandStill(-1); } catch { }
                try { p.ForceHelmet(helmet); } catch { }
                try {
                    if (IsEquippableWeapon(weapon)) {
                        p.Weapons.FromType(weapon).Ammo = 60;
                        p.Weapons.Select(weapon);
                    }
                } catch { }

                guardShowroomPed = p;
                guardShowroomActiveModel = modelName;
                guardShowroomActiveWeapon = weapon;
                guardShowroomActiveHelmet = helmet;
                ProbeGuardShowroomVariantPresets(p);
                try { p.ForceHelmet(helmet); } catch { }
                PositionShowroomCameraForPed();
            } catch {
                try { GTA.Native.Function.Call("MARK_MODEL_AS_NO_LONGER_NEEDED", modelHash); } catch { }
                guardShowroomPed = null;
                guardShowroomActiveModel = "";
            }
        }

        private void UpdateGuardShowroomPreview(double deltaMs) {
            if (!menuOpen || (menuView != "fixer_hire" && menuView != "fixer_skin_group" && menuView != "fixer_skin")) {
                StopGuardShowroomPreview(true);
                return;
            }

            if (showroomSpotPos == Vector3.Zero) {
                RequestGuardShowroomPreviewForSelection(true);
                return;
            }

            bool needSwap = !string.IsNullOrEmpty(guardShowroomDesiredModel)
                && (!string.Equals(guardShowroomActiveModel, guardShowroomDesiredModel, StringComparison.OrdinalIgnoreCase)
                    || guardShowroomActiveWeapon != guardShowroomDesiredWeapon
                    || guardShowroomActiveHelmet != guardShowroomDesiredHelmet)
                && !string.Equals(guardShowroomLoadingModelName, guardShowroomDesiredModel, StringComparison.OrdinalIgnoreCase);

            if (needSwap) {
                if (guardShowroomSwitchDebounceMs > 0.0) {
                    guardShowroomSwitchDebounceMs = Math.Max(0.0, guardShowroomSwitchDebounceMs - deltaMs);
                }
                if (guardShowroomSwitchDebounceMs <= 0.0) {
                    BeginAsyncGuardShowroomModelLoad(guardShowroomDesiredModel, guardShowroomDesiredWeapon, guardShowroomDesiredHelmet);
                }
            }

            if (guardShowroomLoadingHash != 0) {
                guardShowroomLoadingElapsedMs += deltaMs;
                bool loaded = false;
                try { loaded = GTA.Native.Function.Call<bool>("HAS_MODEL_LOADED", guardShowroomLoadingHash); } catch { }
                if (loaded) {
                    int readyHash = guardShowroomLoadingHash;
                    string readyName = guardShowroomLoadingModelName;
                    guardShowroomLoadingHash = 0;
                    guardShowroomLoadingModelName = "";
                    guardShowroomLoadingElapsedMs = 0.0;
                    try {
                        Model m = new Model(readyHash);
                        SpawnLoadedGuardShowroomPed(m, readyName, readyHash, guardShowroomDesiredWeapon, guardShowroomDesiredHelmet);
                    } catch {
                        try { GTA.Native.Function.Call("MARK_MODEL_AS_NO_LONGER_NEEDED", readyHash); } catch { }
                    }
                } else if (guardShowroomLoadingElapsedMs >= 3500.0) {
                    ReleasePendingGuardShowroomModel();
                }
            }

            if (Exists(guardShowroomPed)) {
                guardShowroomHeading = (guardShowroomHeading + (22.0f * (float)(deltaMs / 1000.0))) % 360.0f;
                try {
                    GTA.Native.Function.Call("SET_CHAR_HEADING", guardShowroomPed, guardShowroomHeading);
                } catch { }
            }
        }

        private void StopGuardShowroomPreview(bool destroyCamera) {
            ReleasePendingGuardShowroomModel();
            if (destroyCamera && showroomCamera != null) {
                try { if (showroomCamera.isActive) showroomCamera.Deactivate(); } catch { }
                try { showroomCamera.Delete(); } catch { }
                showroomCamera = null;
                showroomSpotPos = Vector3.Zero;
            }
            if (Exists(guardShowroomPed)) {
                try {
                    guardShowroomPed.isRequiredForMission = false;
                    guardShowroomPed.Delete();
                } catch { }
            }
            guardShowroomPed = null;
            guardShowroomActiveModel = "";
            guardShowroomDesiredModel = "";
            guardShowroomActiveWeapon = Weapon.Unarmed;
            guardShowroomDesiredWeapon = Weapon.Unarmed;
            guardShowroomActiveHelmet = false;
            guardShowroomDesiredHelmet = false;
            guardShowroomSwitchDebounceMs = 0.0;
            guardShowroomVariantPresets.Clear();
            guardShowroomVariantIndex = 0;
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

        private void AddGuardToFixerCart(GuardTier tier, FixerZone zone, SkinOption explicitSkin) {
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

            SkinOption skin = (explicitSkin != null) ? explicitSkin : GetSelectedSkinForTier(tier);
            string capturedAppearance = "";
            if (Exists(guardShowroomPed) && string.Equals(guardShowroomActiveModel, skin.ModelName, StringComparison.OrdinalIgnoreCase)) {
                capturedAppearance = CapturePedAppearanceString(guardShowroomPed);
            }

            PendingHireItem item = new PendingHireItem();
            item.Tier = tier;
            item.Skin = skin;
            item.AppearanceData = capturedAppearance;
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
            RequestGuardShowroomPreviewForSelection(true);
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
                contact.AppearanceData = it.AppearanceData ?? "";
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
