using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GTA;

namespace PaidBodyguardsMod {

    public partial class PaidBodyguards {

        private enum WeaponFamily {
            None = 0,
            Handgun = 1,
            SMG = 2,
            Shotgun = 3,
            Rifle = 4,
            Sniper = 5
        }

        private enum GuardTier {
            Bum,
            Civilian,
            Mechanic,
            Gang,
            Fireman,
            Medic,
            Cop,
            Troop,
            CombatMedic,
            Heavy,
            Sniper,
            Elite
        }

        private enum TacticMode {
            Follow,
            Hold,
            Aggressive,
            Passive
        }

        private enum ThreatLevel {
            None = 0,
            UnarmedAggressor = 1,
            Lethal = 2
        }

        private enum CombatStyleMode {
            Both,
            Ranged,
            Melee
        }

        private enum HealStage {
            None,
            Approaching,
            Animating
        }

        private class GuardContact {
            public int Id;
            public string Name;
            public GuardTier Tier;
            public string RoleName;
            public int ModelHash;
            public string AppearanceData = "";
            public int Health;
            public int MaxHealth;
            public int Armor;
            public int MaxArmor;
            public int Accuracy;
            public bool Helmet;
            public int Salary;
            public int RecruitCost;
            public int Medkits;
            public int MaxMedkits;
            public int RepairKits;
            public int MaxRepairKits;
            public int RepairsDone;
            public int Ammo;
            public int SecondaryAmmo;
            public Weapon PrimaryWeapon;
            public Weapon SecondaryWeapon;
            public Weapon MeleeWeapon;
            public List<GuardWeapon> Arsenal = new List<GuardWeapon>();
            public long IncapacitatedUntilUtcTicks;
            public int Level = 1;
            public int XP = 0;
            public int Loyalty = 65;
            public int Kills = 0;
            public int Knockdowns = 0;
            public int HealsDone = 0;
            public int TimesDowned = 0;
        }

        private class GuardWeapon {
            public Weapon Type;
            public int Ammo;

            public GuardWeapon(Weapon type, int ammo) {
                Type = type;
                Ammo = ammo;
            }
        }

        private class FallenGuardRecord {
            public string Name = "Contacto";
            public string RoleName = "Civil";
            public GuardTier Tier = GuardTier.Civilian;
            public int Level = 1;
            public int XP = 0;
            public int MaxHealth = 180;
            public int MaxArmor = 0;
            public int Accuracy = 35;
            public int Loyalty = 65;
            public int Kills = 0;
            public int Knockdowns = 0;
            public int HealsDone = 0;
            public int TimesDowned = 0;
            public string WeaponsSummary = "Sin arma";
            public string FallenDate = "";
        }

        private enum EscortVehState {
            None = 0,
            SeekingVehicle = 1,
            BoardingPassenger = 2,
            WaitingPassengers = 3,
            Following = 4,
            Exiting = 5,
            EnteringVehicle = 6,
            Parking = 7
        }

        private class GuardEntry {
            public GuardContact Contact;
            public Ped Ped;
            public Blip Blip;
            public Vector3 HoldPosition;
            public bool MeleeWeaponHidden;
            public bool MeleeTaskAssigned;
            public Ped MeleeTarget;
            public double MeleeRetaskTimerMs;
            public int MeleeLastHealth;
            public bool Downed;
            public double DownedRemainingMs;
            public double ReviveGraceMs;
            public bool IndividualHold;
            public Vector3 PreFadePos;
            public bool DrivingToWaypoint;
            public Vector3 DriveTarget;
            public float DriveLastHeading;
            public double DriveControlScanMs;
            public double DriveStraightMs;
            public double DriveStuckMs;
            public double DriveUnstuckMs;
            public double DriveWaypointCheckMs;
            public float DriveCurrentCruiseSpeed;
            public EscortVehState EscortState;
            public Vehicle EscortVehicle;
            public VehicleSeat EscortSeat;
            public bool EscortIsDriver;
            public bool EscortFollowTaskIssued;
            public bool EscortPassengerEnteredIssued;
            public double EscortLeftBehindMs;
            public double EscortRetryCooldownMs;
            public double EscortStateMs;
            public double EscortStuckMs;
            public double EscortOrderRefreshMs;
            public float EscortLastHeading;
            public double ServiceXpMs;
            public double CombatXpMs;
            public string FloatingDialogue;
            public double FloatingDialogueMs;
            public double VehicleYieldMs;
            public double FriendlyFireCooldownMs;
            public double OutOfAmmoBanterMs;
            public Weapon JustEmptiedWeapon;
            public double JustEmptiedWeaponMs;
            public bool ScavengeActive;
            public Ped ScavengeTargetPed;
            public GTA.Object ScavengeTargetObject;
            public Vector3 ScavengeTargetPos;
            public Weapon ScavengeTargetWeapon;
            public double ScavengeTimerMs;
            public double ScavengeCooldownMs;
            public bool RangedNoGunHoldActive;
            public double RangedHoldFollowRefreshMs;
            public double SalaryElapsedMs;
            public bool SalaryWarningShown;
            public double HudSpawnGraceMs;
            public bool HoldIdleAnimActive;
            public double HoldIdleTimerMs;
            public double HoldIdleNextChangeMs;
            public bool HudInVehicle;
            public bool HudAlive;
            public int HudHealth;
            public int HudArmor;
            public Vehicle HudVehicle;
            public Vector3 HudHeadOffset;
            public bool HudHeadValid;
            public bool VehDisciplineLocked;
            public bool HasIndividualTactic;
            public TacticMode IndividualTactic;
            public bool FollowFireLocked;
            public double FollowFireLockMs;
            public bool PassiveHolstered;
        }

        private class WeaponPack {
            public string Label;
            public Weapon Primary;
            public int CostPerGuard;

            public WeaponPack(string label, Weapon primary, int costPerGuard) {
                Label = label;
                Primary = primary;
                CostPerGuard = costPerGuard;
            }
        }

        private class SkinOption {
            public string ModelName;
            public string Label;
            public bool IsFemale;

            public SkinOption(string modelName, string label, bool isFemale) {
                ModelName = modelName;
                Label = label;
                IsFemale = isFemale;
            }
        }

        private class SkinGroup {
            public string NameEs;
            public string NameEn;
            public SkinOption[] Skins;

            public SkinGroup(string nameEs, string nameEn, SkinOption[] skins) {
                NameEs = nameEs;
                NameEn = nameEn;
                Skins = skins;
            }
        }

        private class TaxiArrival {
            public List<GuardEntry> Guards = new List<GuardEntry>();
            public Vehicle Taxi;
            public Ped Driver;
            public Vector3 TargetPos;
            public double ElapsedMs;
            public double StuckMs;
            public bool Exiting;
            public double ExitWaitMs;
        }

        private class PendingHireItem {
            public GuardTier Tier;
            public SkinOption Skin;
            public string AppearanceData = "";
            public string RoleName;
            public int Cost;
        }

        private enum ContractType {
            None,
            Delivery,
            ClearZone,
            VipEscort,
            DefendCargo,
            VehicleTheft,
            ConvoyIntercept
        }

        private enum ContractBonusType {
            None,
            NoGuardDowned,
            PristineVehicle,
            FastClear
        }

        private enum DeliveryTwist {
            Clean,
            Ambush,
            PoliceRaid
        }

        private class ActiveContract {
            public ContractType Type = ContractType.None;
            public DeliveryTwist Twist = DeliveryTwist.Clean;
            public string ZoneId = "Broker";
            public string LocationLabel = "";
            public Vector3 TargetPos = Vector3.Zero;
            public int Reward = 500;
            public int XpReward = 35;
            public double RemainingMs = 0.0;
            public bool HasTimer = false;
            public bool EncounterSpawned = false;
            public bool TwistTriggered = false;
            public bool AmbushCleared = false;
            public Blip ObjectiveBlip = null;
            public Ped BuyerPed = null;
            public List<Ped> BuyerEscorts = new List<Ped>();
            public bool DealBlown = false;
            public List<Ped> Enemies = new List<Ped>();
            public List<Weapon> EnemyWeapons = new List<Weapon>();
            public List<Vehicle> EnemyAssignedVehicles = new List<Vehicle>();
            public List<VehicleSeat> EnemyAssignedSeats = new List<VehicleSeat>();
            public List<bool> EnemyCampWalking = new List<bool>();
            public List<Vector3> EnemyCampWalkTarget = new List<Vector3>();
            public List<double> EnemyCampTimerMs = new List<double>();
            public List<Blip> EnemyBlips = new List<Blip>();
            public int InitialEnemyCount = 0;
            public bool ReinforcementsSpawned = false;
            public Ped BossPed = null;
            public bool BossFleeing = false;
            public GTA.Object LootObject = null;
            public Blip LootBlip = null;
            public bool WaitingLootPickup = false;
            public Ped VipPed = null;
            public Blip VipBlip = null;
            public bool VipBoarded = false;
            public int PursuitWavesSpawned = 0;
            public double PursuitCooldownMs = 0.0;
            public bool DefendStarted = false;
            public double DefendRemainingMs = 90000.0;
            public int DefendWavesSpawned = 0;
            public double DefendNextWaveMs = 0.0;
            public List<Vehicle> PropVehicles = new List<Vehicle>();
            public List<GTA.Object> PropObjects = new List<GTA.Object>();
            public bool EnemiesAlerted = false;
            public double HudGraceMs = 0.0;
            public int CachedAliveEnemies = 0;
            public int CachedDistMeters = 0;
            public Vector3 CachedLootPos = Vector3.Zero;
            // Robo de vehiculo y Asalto a convoy
            public Vehicle TargetVehicle = null;
            public Blip TargetVehicleBlip = null;
            public string TargetVehicleLabel = "";
            public Vehicle EscortVehicle = null;
            public List<Vehicle> ConvoyEscortVehicles = new List<Vehicle>();
            public Blip EscortVehicleBlip = null;
            public Vector3 DropoffPos = Vector3.Zero;
            public Blip DropoffBlip = null;
            public bool VehicleStolen = false;
            public bool TheftEventTriggered = false;
            public double TheftEventTimerMs = 0.0;
            public double TheftEngineDeadMs = 0.0;
            public bool VipSeekingCover = false;
            public double VipCoverTimerMs = 0.0;
            public bool ConvoyStopped = false;
            public bool ConvoyTruckFleeing = false;
            public double ConvoyStuckMs = 0.0;
            public double ConvoyReinforceTimerMs = 0.0;
            public bool ConvoyLootReady = false;
            public bool ConvoyPoliceAlerted = false;
            public List<Vehicle> PursuitVehicles = new List<Vehicle>();
            public List<double> PursuitStuckMs = new List<double>();
            public int CachedVehicleHealthPct = 100;
            // Profundidad: bonos tacticos, tiempo y caches seguros para PerFrameDrawing
            public double ElapsedMs = 0.0;
            public ContractBonusType BonusType = ContractBonusType.None;
            public bool GuardDownedDuringContract = false;
            public Vector3 CachedBuyerPos = Vector3.Zero;
            public bool CachedBuyerValid = false;
            public Vector3 CachedConvoyLootPos = Vector3.Zero;
        }

        private class ContractSpot {
            public string Label;
            public Vector3 Pos;

            public ContractSpot(string label, float x, float y, float z) {
                Label = label;
                Pos = new Vector3(x, y, z);
            }
        }

        private class PendingCarDriveOff {
            public Ped Driver;
            public Vehicle Car;
            public bool EnterIssued;
            public bool Driving;
            public double ElapsedMs;
        }

        private class FixerZone {
            public string Id;
            public string District;
            public string FixerName;
            public string Subtitle;
            public Vector3 Position;
            public float Heading;
            public string FixerModel;
            public string Escort1Model;
            public string Escort2Model;
            public Weapon Escort1Weapon;
            public Weapon Escort2Weapon;
            public GuardTier[] AvailableTiers;
            public int MaxWeaponPackIndex;
            public Blip MapBlip;
            public Ped FixerPed;
            public Ped Escort1;
            public Ped Escort2;
            public bool Spawned;
            public double HudGraceMs;
            public string FloatingDialogue;
            public double FloatingDialogueMs;
            public Vector3 Escort1HomePos;
            public float Escort1HomeHeading;
            public Vector3 Escort2HomePos;
            public float Escort2HomeHeading;
            public double Escort1AnimTimerMs;
            public double Escort2AnimTimerMs;
            public double BossAnimTimerMs;
            public int Escort1AnimMode;
            public int Escort2AnimMode;
            public bool EscortInCombat;
            public bool Escort1Walking;
            public bool Escort2Walking;
            public Vector3 Escort1WalkTarget;
            public Vector3 Escort2WalkTarget;
            public double Escort1WalkTimeoutMs;
            public double Escort2WalkTimeoutMs;
            public Vector3 CachedHudPos;
            public bool CachedHudValid;
        }

        private static readonly string[] MaleNames = new string[] {
            "Viktor", "Marco", "Sergei", "Dante", "Tomas",
            "Alexei", "Rico", "Ivan", "Luka", "Bruno",
            "Milo", "Omar", "Carlos", "Sasha", "Goran",
            "Piotr", "Yuri", "Marek", "Leo", "Anton",
            "Dimitri", "Diego", "Mateo", "Boris", "Hugo",
            "Andrei", "Nikolai", "Pavel", "Vasily", "Oleg",
            "Maxim", "Artem", "Kirill", "Bogdan", "Milan",
            "Dragan", "Zoran", "Stefan", "Filip", "Ilija",
            "Vito", "Sal", "Enzo", "Lorenzo", "Fabio",
            "Matteo", "Gianni", "Rocco", "Carmine", "Vinny",
            "Frankie", "Johnny", "Tommy", "Joey", "Paulie",
            "Sonny", "Eddie", "Ray", "Danny", "Mickey",
            "Sean", "Liam", "Connor", "Kieran", "Declan",
            "Brendan", "Ronan", "Shane", "Owen", "Nolan",
            "Javier", "Rafael", "Hector", "Miguel", "Luis",
            "Andres", "Gabriel", "Emilio", "Esteban", "Raul",
            "Oscar", "Cesar", "Arturo", "Ruben", "Sergio",
            "Marcus", "Devon", "Andre", "Darius", "Malik",
            "Trevor", "Garrett", "Caleb", "Nathan", "Cole",
            "Damian", "Roman", "Vlad", "Bledar", "Kamil"
        };

        private static readonly string[] FemaleNames = new string[] {
            "Elena", "Nadia", "Sofia", "Katya", "Marta",
            "Tania", "Irina", "Vera", "Clara", "Valeria",
            "Anya", "Daria", "Olga", "Svetlana", "Yulia",
            "Alina", "Mila", "Nina", "Polina", "Zoya",
            "Lucia", "Camila", "Carmen", "Rosa", "Isabella",
            "Gabriela", "Andrea", "Paula", "Marina", "Diana",
            "Chiara", "Giulia", "Francesca", "Bianca", "Alessia",
            "Siobhan", "Fiona", "Maeve", "Erin", "Rachel"
        };

        private static readonly string[] BanterCombatLines = new string[] {
            "!Contacto armado!",
            "!Cubranse, abren fuego!",
            "!Tengo blanco a la vista!",
            "!Al suelo, jefe! Yo los cubro.",
            "!Abran fuego!",
            "!Nos emboscaron, posicion!",
            "!Muevanse, no se queden quietos!",
            "!Aqui vienen! !Preparense!",
            "!Te cubro la espalda, jefe!",
            "!Disparen a matar!",
            "!Fuego de supresion!",
            "!Hostiles al frente!",
            "!A trabajar, muchachos!",
            "!Mantengan la cabeza abajo!",
            "!Flanqueenlos, no los dejen respirar!",
            "!Cuidado con los tiros, jefe!",
            "!Ahi estan! !No fallen!",
            "!Empieza la fiesta!"
        };
        private static readonly string[] BanterMeleeCombatLines = new string[] {
            "!Ey! !Quita las manos de encima!",
            "!Quieres pelea?! !Ven aqui!",
            "!Dejamelo a mi, jefe!",
            "!A punos limpios, vamos!",
            "!No te acerques al jefe!",
            "!Te voy a dar una leccion!",
            "!Cuidado, jefe, uno busca pelea!",
            "!Conmigo te las vas a ver!",
            "!Ven aca, idiota!",
            "!Te metiste con el tipo equivocado!",
            "!Aqui mando yo, atras!",
            "!Vamos a arreglar esto a golpes!"
        };
        private static readonly string[] BanterKillLines = new string[] {
            "Uno menos.",
            "Blanco abatido.",
            "Ese no se levanta.",
            "!Tiro limpio!",
            "Despejado por aqui.",
            "Baja confirmada.",
            "Otro que cae.",
            "!Sigue el siguiente!",
            "Asi se hace.",
            "Problema resuelto.",
            "Directo al suelo.",
            "No sabia con quien se metia.",
            "Se acabo para ese.",
            "Menos ruido."
        };
        private static readonly string[] BanterMeleeKillLines = new string[] {
            "Al suelo, a dormir.",
            "Ese no se levanta en un rato.",
            "Uno menos, y sin gastar balas.",
            "Buen golpe, se acabo.",
            "Aprendio la leccion.",
            "Nocaut limpio.",
            "A ver quien sigue.",
            "Problema arreglado a la antigua."
        };
        private static readonly string[] BanterIdleLines = new string[] {
            "Todo tranquilo por aqui, jefe.",
            "Ojos abiertos, esta ciudad no perdona.",
            "Cuando quieras nos movemos.",
            "Todo despejado de momento.",
            "Liberty City nunca duerme...",
            "Si alguien te mira mal, me avisas.",
            "Que buena paga, jefe. Aqui sigo.",
            "Mantengo el perimetro vigilado.",
            "A ver que nos trae el dia.",
            "Arma revisada y lista.",
            "Parece calmado, pero no me fio.",
            "Donde vamos ahora, jefe?",
            "Te cubro las espaldas.",
            "Sin novedades por mi lado.",
            "A veces echo de menos un cafe...",
            "Todo bajo control."
        };
        private static readonly string[] BanterVehicleIdleLines = new string[] {
            "Buen coche, jefe.",
            "A donde nos llevas?",
            "Ojo con la policia en las esquinas.",
            "Voy atento a las ventanillas.",
            "Si nos siguen, yo me encargo.",
            "Que trafico tiene esta ciudad...",
            "Cinturon puesto y arma a mano.",
            "Conduce tranquilo, yo vigilo.",
            "Bonito paseo por Liberty City.",
            "Si hace falta disparar desde aqui, avisa.",
            "Parece que nadie nos sigue.",
            "Pisa el acelerador cuando quieras."
        };
        private static readonly string[] BanterBikeIdleLines = new string[] {
            "!Sujetandome fuerte, jefe!",
            "Buena moto, pero no nos estampes.",
            "El viento en la cara... !dale gas!",
            "Ojo en las curvas, que aqui no hay parachoques.",
            "Agarrado atras y vigilando.",
            "Espero que sepamos caer si chocamos...",
            "Por entre el trafico pasamos rapido.",
            "Buena maquina de dos ruedas, jefe.",
            "Si nos persiguen, en moto los perdemos facil.",
            "Conduce fino, jefe, que vamos en moto."
        };
        private static readonly string[] BanterBoatHeliIdleLines = new string[] {
            "Que vistas de Liberty City desde aqui.",
            "Todo despejado por nuestra ruta.",
            "Buen viaje, jefe. Ojos abiertos.",
            "Atento a cualquier movimiento.",
            "Cuando digas cambiamos de rumbo.",
            "Nadie nos sigue por aqui."
        };
        private static readonly string[] BanterLowHealthLines = new string[] {
            "Estoy tocado, jefe... necesito un respiro.",
            "No aguanto muchos tiros mas.",
            "Un botiquin me vendria de lujo.",
            "Me dieron bien, pero sigo en pie.",
            "Necesito curarme pronto.",
            "Aguanto, pero estoy al limite.",
            "Jefe, estoy bastante herido.",
            "Si tienes un medico cerca, mejor."
        };
        private static readonly string[] BanterDownedLines = new string[] {
            "!Me dieron! !Necesito ayuda!",
            "!Estoy en el suelo, jefe!",
            "!Agh! !No puedo levantarme!",
            "!Medico! !Me alcanzaron!",
            "!Ayuda, me desangro!",
            "!Cubranme, estoy herido!",
            "!Mierda, me dieron fuerte!",
            "!No me dejen aqui!"
        };
        private static readonly string[] BanterHealedLines = new string[] {
            "Como nuevo, gracias.",
            "Ya puedo seguir.",
            "Me salvaste el pellejo.",
            "Buen trabajo, doc.",
            "Listo para volver al fuego.",
            "De vuelta en pie.",
            "Te debo una.",
            "Dolio, pero sigo vivo."
        };
        private static readonly string[] BanterMedicLines = new string[] {
            "Listo, no te muevas tanto.",
            "Vendaje listo, a seguir.",
            "Ya estas estable.",
            "Tranquilo, yo te parcheo.",
            "Ahi tienes, como nuevo.",
            "Intenta esquivarlas la proxima."
        };
        private static readonly string[] BanterHiredLines = new string[] {
            "Listo, jefe. A sus ordenes.",
            "Cuente conmigo.",
            "Donde haga falta, jefe.",
            "Aqui estoy. Cual es el plan?",
            "Pagas bien, asi que te cubro.",
            "Listo para lo que venga.",
            "Reportandome al servicio.",
            "Nadie te toca mientras yo este.",
            "Armado y listo.",
            "Vamos a trabajar."
        };
        private static readonly string[] BanterLevelUpLines = new string[] {
            "Me estoy volviendo bueno en esto.",
            "Cada dia mas fino con el gatillo.",
            "Experiencia ganada a pulso.",
            "Subiendo de categoria, jefe.",
            "Ya no soy ningun novato.",
            "Mejor punteria, mas aguante."
        };
        private static readonly string[] BanterAmmoLines = new string[] {
            "Gracias por las balas, jefe.",
            "Justo lo que necesitaba.",
            "Recargando, gracias.",
            "Con esto aguanto otro asalto.",
            "Buena esa, ya andaba seco.",
            "Municion recibida."
        };
        private static readonly string[] BanterDriveLines = new string[] {
            "Entendido, nos vamos para alla.",
            "Ponte comodo, jefe.",
            "En camino al destino.",
            "Sujetate, conozco un atajo.",
            "Arrancando hacia el punto.",
            "Deja el volante en mis manos."
        };
        private static readonly string[] BanterSalaryLines = new string[] {
            "Pago recibido. Un placer, jefe.",
            "Dinero en mano, lealtad segura.",
            "Gracias por la paga.",
            "Asi da gusto trabajar.",
            "Cuentas claras, jefe.",
            "Vale cada dolar."
        };
        private static readonly string[] BanterFollowLines = new string[] {
            "Te sigo, jefe.",
            "Detras de ti.",
            "Cubriendote el paso.",
            "En formacion."
        };
        private static readonly string[] BanterHoldLines = new string[] {
            "Mantengo esta posicion.",
            "De aqui no paso.",
            "Asegurando el perimetro.",
            "Posicion fija, entendido."
        };
        private static readonly string[] BanterAggressiveLines = new string[] {
            "!Vamos a cazarlos!",
            "Sin piedad, jefe.",
            "Fuego a discrecion.",
            "Hora de limpiar la zona."
        };
        private static readonly string[] BanterPassiveLines = new string[] {
            "Armas abajo, perfil bajo.",
            "Tranquilo, sin disparos.",
            "Entendido, no llamo atencion.",
            "Guardando el arma."
        };
        private static readonly string[] BanterLoyalLines = new string[] {
            "A muerte contigo, jefe.",
            "Cuenta conmigo hasta el final.",
            "Eres el mejor jefe de Liberty City.",
            "No te fallo ni loco, jefe.",
            "Por ti me meto donde haga falta.",
            "Espalda cubierta siempre, jefe.",
            "Con este equipo no nos para nadie.",
            "Lealtad ante todo, jefe."
        };
        private static readonly string[] BanterLowLoyaltyLines = new string[] {
            "No me pagan suficiente para esto...",
            "Un error mas y me largo.",
            "Empiezo a dudar de este trabajo.",
            "Me estas cansando, jefe...",
            "No se cuanto mas aguante aqui.",
            "Demasiado riesgo, poca consideracion.",
            "Ya estoy harto de esto.",
            "Estoy a punto de dejarlo."
        };
        private static readonly string[] BanterFriendlyFireLines = new string[] {
            "!Ey, jefe! !Cuidado donde disparas!",
            "!Soy de los tuyos! !Mira el fuego!",
            "!Me diste, jefe! !Atento!",
            "!Oye! !Dispara a los otros!",
            "!Cuidado con el gatillo!",
            "!Que haces?! !Soy yo!"
        };
        private static readonly string[] BanterDesertLines = new string[] {
            "Se acabo. Me largo de aqui.",
            "Hasta aqui llegue, buscate a otro.",
            "Renuncio. No vale la pena.",
            "Me voy, suerte solo."
        };
        private static readonly string[] BanterWeaponSwitchLines = new string[] {
            "!Sin balas, cambio de arma!",
            "!Cargador vacio, paso a la secundaria!",
            "!Seco! Cambio de arma.",
            "!Me quede sin municion, voy con respaldo!"
        };
        private static readonly string[] BanterOutOfAmmoLines = new string[] {
            "!Sin municion en nada, jefe!",
            "!Seco de balas! !Voy cuerpo a cuerpo!",
            "!Necesito municion urgente!",
            "!Me quede sin balas, jefe!"
        };
        private static readonly string[] BanterScavengeLines = new string[] {
            "Recogi balas del suelo, de vuelta en accion!",
            "Buen hallazgo en el suelo, ya tengo municion!",
            "Tome esto del suelo, listo para seguir disparando!",
            "Ya me arme con lo que dejaron tirado!"
        };
        private static readonly string[] BanterRegroupLines = new string[] {
            "Ya te alcance, jefe.",
            "Perdon por el retraso, ya estoy aqui.",
            "Reagrupado y listo.",
            "Aqui estoy de nuevo, jefe."
        };
        private static readonly string[] BanterEscortCarLines = new string[] {
            "No quepo, cojo un coche y te sigo!",
            "Sin sitio, tomo este vehiculo y voy detras!",
            "Arranca, jefe, agarro un coche y te cubro la espalda!",
            "Voy en otro coche detras de ti!"
        };
        private static readonly string[] RecruiterSaleLines = new string[] {
            "Trato hecho. Cuidate ahi fuera.",
            "Buen negocio, vuelve cuando quieras.",
            "Dinero en mano, personal listo.",
            "Ahi tienes, listo para la accion.",
            "Siempre un placer hacer negocios.",
            "Material de primera, jefe.",
            "Buena eleccion. No te va a fallar.",
            "Cualquier cosa, ya sabes donde encontrarme.",
            "Si necesitas mas gente, pasate por el callejon.",
            "Pagas bien, asi da gusto tratar contigo."
        };

        // English banter pools (auto-selected when GTA IV language is not Spanish)
        private static readonly string[] BanterCombatLinesEn = new string[] {
            "Armed contact!", "Take cover, shots fired!", "Target in sight!",
            "Get down, boss! Covering you!", "Open fire!", "Ambush! Positions!",
            "Keep moving, don't stay still!", "Here they come! Get ready!",
            "I've got your back, boss!", "Shoot to kill!", "Suppressing fire!",
            "Hostiles ahead!", "Time to work, boys!", "Keep your head down!",
            "Flank them, don't let up!", "Watch the crossfire, boss!",
            "There they are! Don't miss!", "Party's starting!"
        };
        private static readonly string[] BanterMeleeCombatLinesEn = new string[] {
            "Hey! Hands off!", "You want a fight?! Come here!", "Leave him to me, boss!",
            "Fists up, let's go!", "Stay away from the boss!", "I'll teach you a lesson!",
            "Watch out boss, guy wants to brawl!", "You're dealing with me now!",
            "Come here, idiot!", "You picked the wrong guy!", "Back off!",
            "Let's settle this the old way!"
        };
        private static readonly string[] BanterKillLinesEn = new string[] {
            "One down.", "Target neutralized.", "He's not getting up.", "Clean shot!",
            "Clear over here.", "Kill confirmed.", "Another one drops.", "Who's next!",
            "That's how it's done.", "Problem solved.", "Straight to the floor.",
            "Messed with the wrong crew.", "He's done.", "Less noise now."
        };
        private static readonly string[] BanterMeleeKillLinesEn = new string[] {
            "Lights out.", "He won't get up anytime soon.", "Down without wasting ammo.",
            "Solid hit, it's over.", "Lesson learned.", "Clean knockout.",
            "Who's next?", "Handled the old-fashioned way."
        };
        private static readonly string[] BanterIdleLinesEn = new string[] {
            "All quiet here, boss.", "Eyes open, this city doesn't forgive.",
            "Ready to move whenever you are.", "Clear for now.", "Liberty City never sleeps...",
            "Anyone gives you trouble, say the word.", "Good pay, boss. I'm right here.",
            "Keeping the perimeter tight.", "Let's see what today brings.",
            "Weapon checked and ready.", "Too quiet... stay sharp.",
            "Where to next, boss?", "Got your back.", "Nothing to report on my end.",
            "Could use a coffee right about now...", "Everything under control."
        };
        private static readonly string[] BanterVehicleIdleLinesEn = new string[] {
            "Nice ride, boss.", "Where are we heading?", "Watch for cops on the corners.",
            "Keeping an eye on the windows.", "Anyone tails us, I'll handle it.",
            "Traffic in this city is brutal...", "Buckled up and ready.",
            "Drive easy, I'm watching.", "Nice cruise through Liberty City.",
            "Need drive-by cover, just say so.", "Looks like nobody's tailing us.",
            "Step on it whenever you're ready."
        };
        private static readonly string[] BanterBikeIdleLinesEn = new string[] {
            "Holding on tight, boss!", "Nice bike, just don't wreck us!",
            "Wind in our face... hit the gas!", "Easy on the turns, no bumper here!",
            "Holding on and watching our six.", "Hope we know how to roll if we crash...",
            "We weave right through traffic on this.", "Sweet two-wheeler, boss.",
            "Easy to lose heat on a bike.", "Smooth driving, boss, we're on a bike."
        };
        private static readonly string[] BanterBoatHeliIdleLinesEn = new string[] {
            "Great view of Liberty City from here.", "Route looks clear.",
            "Smooth ride, boss. Eyes open.", "Watching for any movement.",
            "Say the word to change course.", "Nobody's following us out here."
        };
        private static readonly string[] BanterLowHealthLinesEn = new string[] {
            "I'm hit bad, boss... need a breather.", "Can't take many more hits.",
            "A medkit would be great right now.", "Took a beating, still standing.",
            "Need patching up soon.", "Holding on, but I'm on the edge.",
            "Boss, I'm pretty banged up.", "Got a medic nearby?"
        };
        private static readonly string[] BanterDownedLinesEn = new string[] {
            "I'm hit! Need help!", "I'm down, boss!", "Agh! Can't get up!",
            "Medic! They got me!", "Help, I'm bleeding out!", "Cover me, I'm hit!",
            "Damn, hit hard!", "Don't leave me here!"
        };
        private static readonly string[] BanterHealedLinesEn = new string[] {
            "Good as new, thanks.", "I can keep going.", "Saved my skin.",
            "Nice work, doc.", "Ready to get back in the fight.", "Back on my feet.",
            "I owe you one.", "Hurt like hell, but I'm alive."
        };
        private static readonly string[] BanterMedicLinesEn = new string[] {
            "Done, try not to move so much.", "Bandaged up, keep moving.",
            "You're stable now.", "Hold still, patching you up.",
            "There you go, good as new.", "Try dodging them next time."
        };
        private static readonly string[] BanterHiredLinesEn = new string[] {
            "Ready, boss. On your orders.", "Count on me.", "Wherever you need me, boss.",
            "I'm here. What's the plan?", "You pay well, I've got your back.",
            "Ready for whatever comes.", "Reporting for duty.",
            "Nobody touches you on my watch.", "Locked and loaded.", "Let's get to work."
        };
        private static readonly string[] BanterLevelUpLinesEn = new string[] {
            "Getting pretty good at this.", "Sharper on the trigger every day.",
            "Hard-earned experience.", "Moving up in the world, boss.",
            "Not a rookie anymore.", "Better aim, tougher skin."
        };
        private static readonly string[] BanterAmmoLinesEn = new string[] {
            "Thanks for the ammo, boss.", "Just what I needed.", "Reloading, thanks.",
            "This'll get me through another fight.", "Nice, I was running dry.", "Ammo received."
        };
        private static readonly string[] BanterDriveLinesEn = new string[] {
            "Got it, heading there now.", "Sit back, boss.", "On the way to the destination.",
            "Hold on, I know a shortcut.", "Rolling out to the waypoint.", "Leave the driving to me."
        };
        private static readonly string[] BanterSalaryLinesEn = new string[] {
            "Payment received. Pleasure, boss.", "Cash in hand, loyalty earned.",
            "Thanks for the pay.", "Now this is how you run a crew.",
            "Fair deal, boss.", "Worth every dollar."
        };
        private static readonly string[] BanterFollowLinesEn = new string[] {
            "Right behind you, boss.", "Following your lead.", "Covering your step.", "In formation."
        };
        private static readonly string[] BanterHoldLinesEn = new string[] {
            "Holding this position.", "Not moving an inch.", "Securing the perimeter.", "Position locked, got it."
        };
        private static readonly string[] BanterAggressiveLinesEn = new string[] {
            "Let's hunt them down!", "No mercy, boss.", "Weapons free.", "Time to clear the block."
        };
        private static readonly string[] BanterPassiveLinesEn = new string[] {
            "Weapons down, low profile.", "Easy, no shooting.", "Got it, staying quiet.", "Holstering up."
        };
        private static readonly string[] BanterLoyalLinesEn = new string[] {
            "Ride or die with you, boss.", "Count on me to the end.",
            "Best boss in Liberty City.", "I'll never let you down, boss.",
            "I'd walk through fire for you.", "Always got your six, boss.",
            "Nobody stops this crew.", "Loyalty first, boss."
        };
        private static readonly string[] BanterLowLoyaltyLinesEn = new string[] {
            "Don't get paid enough for this...", "One more mistake and I'm out.",
            "Starting to doubt this gig.", "You're pushing it, boss...",
            "Don't know how much more I'll take.", "Too much risk, too little respect.",
            "I've had about enough.", "Close to walking away."
        };
        private static readonly string[] BanterFriendlyFireLinesEn = new string[] {
            "Hey boss! Watch where you shoot!", "I'm on your side! Check your fire!",
            "You hit me, boss! Watch it!", "Hey! Shoot the other guys!",
            "Watch that trigger!", "What are you doing?! It's me!"
        };
        private static readonly string[] BanterDesertLinesEn = new string[] {
            "I'm done. I'm out of here.", "That's it for me, find someone else.",
            "I quit. Not worth it.", "I'm walking. Good luck alone."
        };
        private static readonly string[] BanterWeaponSwitchLinesEn = new string[] {
            "Out of ammo, switching weapons!", "Mag empty, going to backup!",
            "Dry! Swapping guns.", "No ammo left, pulling secondary!"
        };
        private static readonly string[] BanterOutOfAmmoLinesEn = new string[] {
            "Out of ammo on everything, boss!", "Completely dry! Going melee!",
            "Need ammo ASAP!", "I'm out of bullets, boss!"
        };
        private static readonly string[] BanterScavengeLinesEn = new string[] {
            "Grabbed ammo off the ground, back in the fight!",
            "Found some rounds on the floor, locked and loaded!",
            "Picked up a weapon off the ground, ready to shoot!",
            "Scavenged their gear, I'm back in action!"
        };
        private static readonly string[] BanterRegroupLinesEn = new string[] {
            "Caught up with you, boss.", "Sorry for the delay, I'm here.",
            "Regrouped and ready.", "Back with you, boss."
        };
        private static readonly string[] BanterEscortCarLinesEn = new string[] {
            "No room, grabbing a car to follow you!",
            "Full ride, I'll take a car and stay right behind!",
            "Go ahead boss, taking a car to watch your six!",
            "I'll grab a ride and tail you!"
        };
        private static readonly string[] RecruiterSaleLinesEn = new string[] {
            "Deal's done. Stay safe out there.", "Good business, come back anytime.",
            "Cash in hand, crew ready.", "There you go, ready for action.",
            "Always a pleasure doing business.", "Top shelf gear, boss.",
            "Good choice. Won't let you down.", "Need anything else, you know the alley.",
            "Need more muscle, drop by anytime.", "You pay well, easy to work with you."
        };

        private string languageConfig = "auto";
        private bool useEnglish = false;

        private string L(string es, string en) {
            return useEnglish ? en : es;
        }

        private void DetectGameLanguage() {
            string cfg = (languageConfig ?? "auto").Trim().ToLowerInvariant();
            if (cfg == "en" || cfg == "english" || cfg == "ingles") {
                useEnglish = true;
                return;
            }
            if (cfg == "es" || cfg == "spanish" || cfg == "espanol") {
                useEnglish = false;
                return;
            }
            // auto: GTA IV GET_CURRENT_LANGUAGE() -> 0=EN, 1=FR, 2=DE, 3=IT, 4=ES, 5=RU
            try {
                int langId = GTA.Native.Function.Call<int>("GET_CURRENT_LANGUAGE");
                useEnglish = (langId != 4);
            } catch {
                useEnglish = false;
            }
        }

        private string[] GetEnglishBanterPool(string[] esPool) {
            if (esPool == BanterCombatLines) return BanterCombatLinesEn;
            if (esPool == BanterMeleeCombatLines) return BanterMeleeCombatLinesEn;
            if (esPool == BanterKillLines) return BanterKillLinesEn;
            if (esPool == BanterMeleeKillLines) return BanterMeleeKillLinesEn;
            if (esPool == BanterIdleLines) return BanterIdleLinesEn;
            if (esPool == BanterVehicleIdleLines) return BanterVehicleIdleLinesEn;
            if (esPool == BanterBikeIdleLines) return BanterBikeIdleLinesEn;
            if (esPool == BanterBoatHeliIdleLines) return BanterBoatHeliIdleLinesEn;
            if (esPool == BanterLowHealthLines) return BanterLowHealthLinesEn;
            if (esPool == BanterDownedLines) return BanterDownedLinesEn;
            if (esPool == BanterHealedLines) return BanterHealedLinesEn;
            if (esPool == BanterMedicLines) return BanterMedicLinesEn;
            if (esPool == BanterHiredLines) return BanterHiredLinesEn;
            if (esPool == BanterLevelUpLines) return BanterLevelUpLinesEn;
            if (esPool == BanterAmmoLines) return BanterAmmoLinesEn;
            if (esPool == BanterDriveLines) return BanterDriveLinesEn;
            if (esPool == BanterSalaryLines) return BanterSalaryLinesEn;
            if (esPool == BanterFollowLines) return BanterFollowLinesEn;
            if (esPool == BanterHoldLines) return BanterHoldLinesEn;
            if (esPool == BanterAggressiveLines) return BanterAggressiveLinesEn;
            if (esPool == BanterPassiveLines) return BanterPassiveLinesEn;
            if (esPool == BanterLoyalLines) return BanterLoyalLinesEn;
            if (esPool == BanterLowLoyaltyLines) return BanterLowLoyaltyLinesEn;
            if (esPool == BanterFriendlyFireLines) return BanterFriendlyFireLinesEn;
            if (esPool == BanterDesertLines) return BanterDesertLinesEn;
            if (esPool == BanterWeaponSwitchLines) return BanterWeaponSwitchLinesEn;
            if (esPool == BanterOutOfAmmoLines) return BanterOutOfAmmoLinesEn;
            if (esPool == BanterScavengeLines) return BanterScavengeLinesEn;
            if (esPool == BanterRegroupLines) return BanterRegroupLinesEn;
            if (esPool == BanterEscortCarLines) return BanterEscortCarLinesEn;
            if (esPool == BanterMechanicRepairStartLines) return BanterMechanicRepairStartLinesEn;
            if (esPool == BanterMechanicBikeRepairStartLines) return BanterMechanicBikeRepairStartLinesEn;
            if (esPool == BanterMechanicRepairDoneLines) return BanterMechanicRepairDoneLinesEn;
            if (esPool == BanterVehicleDeliveryLines) return BanterVehicleDeliveryLinesEn;
            if (esPool == BanterBikeDeliveryLines) return BanterBikeDeliveryLinesEn;
            if (esPool == BanterMechanicPurchaseDeliveryLines) return BanterMechanicPurchaseDeliveryLinesEn;
            if (esPool == BanterMechanicBikePurchaseDeliveryLines) return BanterMechanicBikePurchaseDeliveryLinesEn;
            if (esPool == BanterMechanicExternalDeliveryLines) return BanterMechanicExternalDeliveryLinesEn;
            if (esPool == BanterMechanicBikeExternalDeliveryLines) return BanterMechanicBikeExternalDeliveryLinesEn;
            if (esPool == RecruiterSaleLines) return RecruiterSaleLinesEn;
            return esPool;
        }

        private enum RepairStage {
            None,
            DrivingToPlayer,
            ExitingCar,
            ApproachingHood,
            WorkingEngine,
            Leaving
        }

        private class PersonalVehicleData {
            public bool HasVehicle;
            public string ModelName = "";
            public string DisplayName = "";
            public int BaseValue;
            public int Color1Index;
            public int Color2Index;
            public int SpecularIndex;
            public bool HasSavedExtras;
            public int ExtrasMask;
            public bool IsBike;
            public bool IsDestroyed;
            public float EngineHealth = 1000.0f;
            public int BodyHealth = 1000;
            public bool HasLastParkedPos;
            public float LastParkedX;
            public float LastParkedY;
            public float LastParkedZ;
            public float LastParkedHeading;
            public bool PendingDuplicateCleanup;
            public string CleanupModelName = "";
            public int CleanupColor1Index = -1;
            public float CleanupPosX;
            public float CleanupPosY;
            public float CleanupPosZ;
        }

        private class VehicleCatalogItem {
            public string ModelName;
            public string DisplayName;
            public int BasePrice;
            public bool IsBike;
            public string Category;

            public VehicleCatalogItem(string modelName, string displayName, int basePrice, bool isBike, string category) {
                ModelName = modelName;
                DisplayName = displayName;
                BasePrice = basePrice;
                IsBike = isBike;
                Category = category;
            }
        }

        private class VehicleColorOption {
            public string NameEs;
            public string NameEn;
            public ColorIndex Color;

            public VehicleColorOption(string nameEs, string nameEn, ColorIndex color) {
                NameEs = nameEs;
                NameEn = nameEn;
                Color = color;
            }
        }

        private class VehicleHandlingSpecs {
            public float MassKg;
            public float DriveBias;
            public int Gears;
            public float DriveForce;
            public float TopSpeedKmh;
            public float BrakeForce;
            public float TractionMax;
            public int MonetaryValue;
        }

        private class PersonalVehicleDelivery {
            public int SlotIndex = 0;
            public bool FromPurchase = false;
            public Vehicle Vehicle;
            public Ped Driver;
            public GuardContact DriverContact;
            public List<Ped> Passengers = new List<Ped>();
            public List<GuardContact> PassengerContacts = new List<GuardContact>();
            public bool IsExternalMechanic;
            public Blip Blip;
            public Vector3 TargetPos;
            public double ElapsedMs;
            public double StuckMs;
            public Vector3 LastPos;
            public bool Arrived;
            public bool HornSounded;
        }

        private static readonly string[] BanterMechanicRepairStartLines = new string[] {
            "Abro el capo y le echo un ojo al motor.",
            "Dame unos segundos, lo dejo como nuevo.",
            "Traigo la llave inglesa, enseguida arranca fino.",
            "Un poco de mano dura al motor y queda listo."
        };
        private static readonly string[] BanterMechanicRepairStartLinesEn = new string[] {
            "Popping the hood, let me check the engine.",
            "Give me a few seconds, I'll have her purring.",
            "Got my wrench ready, fixing it up now.",
            "Let me tune this engine up, hang tight."
        };
        private static readonly string[] BanterMechanicBikeRepairStartLines = new string[] {
            "Echo un ojo al motor y la cadena de la moto.",
            "Dame unos segundos, dejo esta moto como nueva.",
            "Traigo la llave inglesa, enseguida ruge fino.",
            "Ajusto frenos y motor y queda lista para rodar."
        };
        private static readonly string[] BanterMechanicBikeRepairStartLinesEn = new string[] {
            "Let me check the bike's engine and chain.",
            "Give me a few seconds, I'll have this bike purring.",
            "Got my wrench ready, tuning this bike up now.",
            "Tightening up the engine and brakes, hang tight."
        };
        private static readonly string[] BanterMechanicRepairDoneLines = new string[] {
            "Listo jefe, motor y carroceria al cien!",
            "Como recien salido del taller!",
            "Ya quedo fino, pisa a fondo cuando quieras.",
            "Reparacion terminada, dale gas!"
        };
        private static readonly string[] BanterMechanicRepairDoneLinesEn = new string[] {
            "All fixed boss, good as new!",
            "Fresh out of the shop, ready to roll!",
            "Engine's purring again, hit the gas.",
            "All patched up, she's ready to drive!"
        };
        private static readonly string[] BanterVehicleDeliveryLines = new string[] {
            "Aqui tienes tu coche, jefe.",
            "Te traje la maquina sin un rasguno.",
            "Listo, llaves puestas y listo para rodar."
        };
        private static readonly string[] BanterVehicleDeliveryLinesEn = new string[] {
            "Here's your ride, boss.",
            "Brought your car without a scratch.",
            "Keys are in, she's all yours."
        };
        private static readonly string[] BanterBikeDeliveryLines = new string[] {
            "Aqui tienes tu moto, jefe.",
            "Te traje la moto sin un rasguno.",
            "Lista para rodar, jefe. Buen viaje.",
            "Moto entregada y motor caliente, jefe."
        };
        private static readonly string[] BanterBikeDeliveryLinesEn = new string[] {
            "Here's your bike, boss.",
            "Brought your bike without a scratch.",
            "Fueled up and ready to ride, boss.",
            "Bike delivered and warmed up, boss."
        };
        private static readonly string[] BanterMechanicPurchaseDeliveryLines = new string[] {
            "Recien salido del taller, disfrutalo jefe!",
            "Llaves puestas y deposito lleno. Cuidalo, es una joya!",
            "Aqui tienes tu nueva maquina, ni un rasguno!",
            "Papeles en la guantera y motor a punto. Todo tuyo!",
            "Un capricho sobre ruedas, jefe. Que lo disfrutes!",
            "Entregado en mano y reluciente. Dale gas con cuidado!"
        };
        private static readonly string[] BanterMechanicPurchaseDeliveryLinesEn = new string[] {
            "Fresh out of the dealership, enjoy the ride boss!",
            "Keys in the ignition and a full tank. Treat her right!",
            "Here's your brand new ride, not a single scratch!",
            "Papers in the glovebox and engine purring. All yours!",
            "A real beauty on wheels, boss. Enjoy!",
            "Delivered spotless and ready to roll. Take it easy on the gas!"
        };
        private static readonly string[] BanterMechanicBikePurchaseDeliveryLines = new string[] {
            "Recien salida del taller, disfruta la moto jefe!",
            "Deposito lleno y cadena tensada. Cuidala, es un misil!",
            "Aqui tienes tu nueva moto, ni un rasguno!",
            "Llaves puestas y motor fino. Dale gas con cabeza!",
            "Frenos al cien y neumaticos nuevos. Toda tuya, jefe!",
            "Entregada reluciente, jefe. A devorar asfalto!"
        };
        private static readonly string[] BanterMechanicBikePurchaseDeliveryLinesEn = new string[] {
            "Fresh out of the shop, enjoy the bike boss!",
            "Full tank and tight chain. Treat her right, she flies!",
            "Here's your brand new bike, not a single scratch!",
            "Keys in and engine purring. Take it easy on the throttle!",
            "Fresh tires and sharp brakes. All yours, boss!",
            "Delivered spotless, boss. Hit the road!"
        };
        private static readonly string[] BanterMechanicExternalDeliveryLines = new string[] {
            "Aqui tienes tu coche, jefe. Buen viaje!",
            "Te lo dejo listo y en marcha. Nos vemos!",
            "Entregado sin un rasguno. Llaves puestas!",
            "Todo revisado y listo para rodar, jefe!"
        };
        private static readonly string[] BanterMechanicExternalDeliveryLinesEn = new string[] {
            "Here's your car, boss. Drive safe!",
            "Leaving her running and ready. Catch you later!",
            "Delivered without a scratch. Keys are inside!",
            "Checked over and ready to roll, boss!"
        };
        private static readonly string[] BanterMechanicBikeExternalDeliveryLines = new string[] {
            "Aqui tienes tu moto, jefe. Buen viaje!",
            "Te la dejo lista y en marcha. Nos vemos!",
            "Moto entregada sin un rasguno. Llaves puestas!",
            "Motor revisado y lista para rodar, jefe!"
        };
        private static readonly string[] BanterMechanicBikeExternalDeliveryLinesEn = new string[] {
            "Here's your bike, boss. Ride safe!",
            "Leaving her running and ready. Catch you later!",
            "Bike delivered without a scratch. Keys are in!",
            "Checked over and ready to ride, boss!"
        };


    }

    internal class MenuEntry {
        public string Label;
        public string Info;
        public bool IsAction;
        public Action Execute;
        public System.Drawing.Color LabelColor = System.Drawing.Color.White;
        public bool RequiresConfirm;
    }
}
