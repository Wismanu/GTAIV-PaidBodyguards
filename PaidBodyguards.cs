using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GTA;

namespace PaidBodyguardsMod {

    public class PaidBodyguards : Script {

        private enum GuardTier {
            Civilian,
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

        private class GuardEntry {
            public GuardContact Contact;
            public Ped Ped;
            public Blip Blip;
            public Vector3 HoldPosition;
            public bool MeleeWeaponHidden;
            public bool MeleeTaskAssigned;
            public Ped MeleeTarget;
            public bool Downed;
            public double DownedRemainingMs;
            public double ReviveGraceMs;
            public bool IndividualHold;
            public bool DrivingToWaypoint;
            public Vector3 DriveTarget;
            public double ServiceXpMs;
            public double CombatXpMs;
            public string FloatingDialogue;
            public double FloatingDialogueMs;
            public double VehicleYieldMs;
            public double FriendlyFireCooldownMs;
            public double OutOfAmmoBanterMs;
            public double SalaryElapsedMs;
            public bool SalaryWarningShown;
            public double HudSpawnGraceMs;
            public bool HoldIdleAnimActive;
            public double HoldIdleTimerMs;
            public double HoldIdleNextChangeMs;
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

        private static readonly string[] MaleNames = new string[] {
            "Viktor", "Marco", "Sergei", "Dante", "Tomas",
            "Alexei", "Rico", "Ivan", "Luka", "Bruno",
            "Milo", "Omar", "Carlos", "Sasha", "Goran",
            "Piotr", "Yuri", "Marek", "Leo", "Anton",
            "Dimitri", "Diego", "Mateo", "Boris", "Hugo"
        };

        private static readonly string[] FemaleNames = new string[] {
            "Elena", "Nadia", "Sofia", "Katya", "Marta",
            "Tania", "Irina", "Vera", "Clara", "Valeria"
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
        private static readonly string[] BanterRegroupLines = new string[] {
            "Ya te alcance, jefe.",
            "Perdon por el retraso, ya estoy aqui.",
            "Reagrupado y listo.",
            "Aqui estoy de nuevo, jefe."
        };

        #region Estado y configuracion

        // Runtime state
        private List<GuardEntry> activeGuards = new List<GuardEntry>();
        private List<GuardContact> roster = new List<GuardContact>();
        private List<FallenGuardRecord> fallenRoster = new List<FallenGuardRecord>();
        private int nextContactId = 1;
        private int selectedReserveIndex = 0;
        private TacticMode currentTactic = TacticMode.Follow;
        private CombatStyleMode combatStyle = CombatStyleMode.Both;
        private int selectedWeaponPack = 0;
        private List<WeaponPack> weaponPacks = new List<WeaponPack>();
        private DateTime lastTickUtc = DateTime.UtcNow;
        private bool startupNoticeShown = false;
        private int startupWaitTicks = 0;
        private bool callPending = false;
        private double callRemainingMs = 0.0;
        private GuardContact callingContact = null;
        private Ped pendingRecruitPed = null;
        private double pendingRecruitMsLeft = 0.0;
        private bool playerMeleeActive = false;
        private double meleeScanMs = 0.0;
        private double defensiveRefreshElapsedMs = 0.0;
        private Random rng = new Random();
        private string rosterPath = "";

        // Field medic state
        private HealStage healStage = HealStage.None;
        private GuardEntry healMedic = null;
        private GuardEntry healTargetGuard = null;
        private bool healTargetIsPlayer = false;
        private double healStageElapsedMs = 0.0;
        private double medicCooldownMs = 0.0;
        private bool healMedicWasInGroup = false;
        private AnimationSet medicAnimSet = null;
        private AnimationSet patientAnimSet = null;
        private AnimationFlags upperBodyAnimFlags = AnimationFlags.Unknown12 | AnimationFlags.Unknown11 | AnimationFlags.Unknown09;

        // Downed / revive state
        private GuardEntry reviveVictim = null;
        private GuardEntry reviveRescuer = null;
        private bool reviveByPlayer = false;
        private int reviveStage = 0; // 0 none, 1 approaching, 2 cpr-in, 3 cpr-loop, 4 cpr-out
        private double reviveStageElapsedMs = 0.0;
        private bool reviveRescuerWasInGroup = false;
        private double playerReviveCooldownMs = 0.0;
        private AnimationSet reviveAnimSet = null;
        private string reviveAnimSetName = "medic";
        private string reviveCprInClip = "medic_cpr_in";
        private string reviveCprLoopClip = "medic_cpr_loop";
        private string reviveCprOutClip = "medic_cpr_out";
        private double cprInSec = 2.0;
        private double cprLoopSec = 6.0;
        private double cprOutSec = 2.0;
        private int reviveWindowSec = 180;
        private float playerReviveDistance = 2.5f;
        private int playerReviveCooldownSec = 15;
        private int medicalCostThreshold = 750;
        private AnimationSet giveAnimSet = null;

        // Keys
        private Keys keyRecruit = Keys.NumPad0;
        private Keys keyHireTroop = Keys.F12;
        private Keys keyHireElite = Keys.F11;
        private Keys keyHeal = Keys.F6;
        private Keys keyMedicHeal = Keys.NumPad6;
        private Keys keyTactic = Keys.NumPad3;
        private Keys keyDismiss = Keys.F7;
        private Keys keyCall = Keys.NumPad1;
        private Keys keyCycleWeapon = Keys.D0;
        private Keys keyBuyWeapon = Keys.D9;
        private Keys keyBuyAmmo = Keys.NumPad9;
        private Keys keyShareAmmo = Keys.NumPad7;
        private Keys keyRevive = Keys.J;
        private Keys keyChangeSeat = Keys.NumPad8;
        private Keys keyMakeDriver = Keys.NumPad5;
        private Keys keyTakeWheel = Keys.NumPad4;
        private Keys keyDriveWaypoint = Keys.NumPad2;
        private Keys keyDriveSpeed = Keys.Add;
        private bool fastDrivingMode = false;
        private Keys keyToggleHud = Keys.F9;
        private Keys keyMenu = Keys.F10;
        private Keys keySelectGuard = Keys.Decimal;
        private Keys keyTacticSelected = Keys.Divide;
        private Keys keyCombatStyle = Keys.Multiply;
        private Keys keyUnbug = Keys.F8;

        // Menu (overlay por teclado, sin mouse)
        private bool menuOpen = false;
        private int menuSelectedIndex = 0;
        private int confirmPendingIndex = -1;
        private string menuView = "main"; // main, agenda, contratar, suministros, acciones, equipo, estado, guard_actions
        private int menuSelectedGuardIndex = -1;
        private List<MenuEntry> menuEntries = new List<MenuEntry>();
        private bool menuControlLocked = false;

        // Seleccion de guardia activo (para ordenes rapidas)
        private int selectedGuardIndex = -1;

        // HUD de companeros
        private bool showGuardHud = true;
        private int maxArsenal = 4;
        private bool fireDisciplineEnabled = true;
        private bool banterEnabled = true;
        private int groupFormation = -1;
        private float groupFormationSpacing = 3.0f;
        private bool fireDisciplineActive = false;
        private double banterCooldownMs = 0.0;
        private double ambientBanterCooldownMs = 35000.0;
        private List<string> recentBanterLines = new List<string>();
        private bool lastGuardsInCombat = false;
        private float guardHudMaxDistance = 35.0f;
        private GTA.Font guardHudFont = null;
        private GTA.Font guardDialogueFont = null;

        // Ceder asiento / grupo a personajes de historia (Roman, Little Jacob, etc.)
        private double storyYieldScanMs = 0.0;
        private double storyControlLockMs = 0.0;
        private double cinematicGraceMs = 0.0;
        private bool isCinematicActive = false;

        // IA de combate: cambio automatico de arma sin municion y auto-reagrupe de rezagados
        private bool enableAutoRegroup = true;
        private float autoRegroupDistance = 85.0f;
        private double weaponSwitchScanMs = 0.0;
        private double autoRegroupScanMs = 0.0;

        // Economia realista progresiva (apagada por defecto)
        private bool enableMissionEconomy = false;
        private int economyFreeTierMax = 1000;
        private int economyMidTierMax = 5000;
        private int economyMidTierCutPct = 35;
        private int economyHighTierMax = 25000;
        private int economyHighTierCutPct = 55;
        private int economyTopTierCutPct = 75;
        private int economyLoyaltyBonus = 3;
        private int lastObservedMoney = -1;
        private double economyWarmupMs = 0.0;

        // Sistema de niveles y XP
        private bool enableLevels = true;
        private int maxLevel = 10;
        private int xpBasePerLevel = 500;
        private int levelBonusHealth = 15;
        private int levelBonusAccuracy = 5;
        private int levelBonusArmor = 5;
        private int salaryDiscountLevel5Pct = 10;
        private int xpPerMinuteService = 2;
        private int xpPerCombatInterval = 5;
        private int xpPerNearbyKill = 20;
        private int xpPerMedicHeal = 17;
        private int xpPerStabilize = 35;
        private int xpPerSalaryCycle = 25;
        private int xpPenaltyDowned = 20;
        private double killScanElapsedMs = 0.0;
        private double recentCombatTailMs = 0.0;
        private List<int> countedDeadPeds = new List<int>();
        private List<int> countedKnockdownPeds = new List<int>();

        // Sistema de moral y lealtad (0-100)
        private bool enableLoyalty = true;
        private int initialLoyalty = 65;
        private int loyaltyHighThreshold = 80;
        private int loyaltyHighAccuracyBonus = 5;
        private int loyaltyLowThreshold = 30;
        private int loyaltyDeltaSalary = 5;
        private int loyaltyDeltaHeal = 10;
        private int loyaltyDeltaStabilize = 12;
        private int loyaltyDeltaAmmo = 4;
        private int loyaltyDeltaLevelUp = 8;
        private int loyaltyDeltaFriendlyFire = -10;
        private int loyaltyDeltaDowned = -5;

        // Game save detection (autosave / savehouse)
        private List<string> saveWatchDirs = new List<string>();
        private DateTime lastKnownGameSaveWriteUtc = DateTime.MinValue;
        private double saveCheckElapsedMs = 0.0;
        private bool saveMonitorInitialized = false;
        private double syncElapsedMs = 0.0;

        // Ammo transfer anim state
        private GuardEntry ammoAnimGuard = null;
        private double ammoAnimRemainingMs = 0.0;
        private Weapon ammoAnimPlayerWeapon = Weapon.Unarmed;
        private Weapon ammoAnimGuardWeapon = Weapon.Unarmed;
        private AnimationSet leanAnimSet = null;

        // Prices
        private int costRecruitCivilian = 250;
        private int costRecruitGang = 500;
        private int costRecruitFireman = 600;
        private int costRecruitMedic = 750;
        private int costRecruitProfessional = 1000;
        private int costHireTroop = 1500;
        private int costHireCombatMedic = 1800;
        private int costHireHeavy = 2400;
        private int costHireSniper = 2600;
        private int costHireElite = 3000;
        private int costHealPerGuard = 200;
        private int costMedkitRefill = 150;
        private int costMeleeBat = 100;
        private int costMeleeKnife = 200;
        private int costRecall = 0;
        private int costAmmoPack = 100;

        // Ammo config
        private bool enableLimitedAmmo = true;
        private int ammoInitial = 60;
        private int ammoMax = 180;
        // Capacidad por familia de arma (las automaticas aguantan mas).
        private int ammoMaxPistol = 120;
        private int ammoMaxSMG = 250;
        private int ammoMaxShotgun = 60;
        private int ammoMaxRifle = 300;
        private int ammoMaxSniper = 40;
        private int ammoPerPurchase = 60;
        private int ammoShareMax = 30;
        private int ammoCostPistol = 35;
        private int ammoCostDeagle = 100;
        private int ammoCostSMG = 100;
        private int ammoCostShotgun = 100;
        private int ammoCostAK47 = 80;
        private int ammoCostM4 = 100;

        // Medic config
        private bool enableAutoMedicHeal = true;
        private int emergencyHealthThreshold = 135;
        private int initialMedkits = 3;
        private int medicCooldownSec = 15;
        private float medicMaxDistance = 25.0f;
        private float healAnimDurationSec = 2.5f;
        private bool medicCanHealGuards = true;
        private string animMedicSetName = "amb@smoking_spliff";
        private string animMedicClipName = "create_spliff";
        private string animPatientSetName = "amb@drugd_def";
        private string animPatientClipName = "DrugD_Default";

        // Salary
        private bool enableSalary = true;
        private int salaryIntervalMinutes = 15;
        private int salaryCivilian = 50;
        private int salaryGang = 90;
        private int salaryFireman = 100;
        private int salaryMedic = 110;
        private int salaryProfessional = 130;
        private int salaryTroop = 165;
        private int salaryCombatMedic = 150;
        private int salaryHeavy = 210;
        private int salarySniper = 220;
        private int salaryElite = 250;
        private bool warnBeforeSalary = true;

        // Persistence
        private bool enablePersistence = true;
        private int maxContacts = 12;
        private int autoSaveIntervalSec = 5;

        // Squad stats
        private int maxGuards = 3;
        private float recruitRadius = 6.0f;
        private bool giveWeaponToRecruit = true;
        private Weapon weaponCivilian = Weapon.Handgun_Glock;
        private Weapon weaponGang = Weapon.SMG_Uzi;
        private Weapon weaponFireman = Weapon.Melee_BaseballBat;
        private Weapon weaponMedic = Weapon.Handgun_Glock;
        private Weapon weaponCop = Weapon.Handgun_Glock;
        private Weapon weaponTroop1 = Weapon.SMG_MP5;
        private Weapon weaponTroop2 = Weapon.Handgun_Glock;
        private Weapon weaponCombatMedic1 = Weapon.SMG_Uzi;
        private Weapon weaponCombatMedic2 = Weapon.Handgun_Glock;
        private Weapon weaponHeavy1 = Weapon.Shotgun_Baretta;
        private Weapon weaponHeavy2 = Weapon.Handgun_DesertEagle;
        private Weapon weaponSniper1 = Weapon.SniperRifle_M40A1;
        private Weapon weaponSniper2 = Weapon.SMG_MP5;
        private Weapon weaponElite1 = Weapon.Rifle_M4;
        private Weapon weaponElite2 = Weapon.Handgun_DesertEagle;
        private string modelTroopStr = "M_Y_BOUNCER_02";
        private string modelCombatMedicStr = "M_M_PARAMEDIC";
        private string modelHeavyStr = "M_Y_SWAT";
        private string modelSniperStr = "M_M_GUNNUT_01";
        private string modelEliteStr = "M_M_FBI";

        private int healthCivilian = 180;
        private int armorCivilian = 0;
        private int healthGang = 260;
        private int armorGang = 25;
        private int healthFireman = 300;
        private int armorFireman = 30;
        private int healthMedic = 240;
        private int armorMedic = 15;
        private int healthProfessional = 330;
        private int armorProfessional = 60;
        private int healthTroop = 400;
        private int armorTroop = 100;
        private int healthCombatMedic = 320;
        private int armorCombatMedic = 50;
        private int healthHeavy = 750;
        private int armorHeavy = 100;
        private int healthSniper = 380;
        private int armorSniper = 80;
        private int healthElite = 600;
        private int armorElite = 100;

        private bool helmetTroop = false;
        private bool helmetCombatMedic = false;
        private bool helmetHeavy = true;
        private bool helmetSniper = false;
        private bool helmetElite = false;

        private int accuracyCivilian = 35;
        private int accuracyGang = 50;
        private int accuracyFireman = 45;
        private int accuracyMedic = 40;
        private int accuracyProfessional = 65;
        private int accuracyTroop = 72;
        private int accuracyCombatMedic = 55;
        private int accuracyHeavy = 70;
        private int accuracySniper = 95;
        private int accuracyElite = 90;

        private BlipColor blipFollow = BlipColor.Cyan;
        private BlipColor blipHold = BlipColor.Orange;
        private BlipColor blipAggressive = BlipColor.LightRed;
        private BlipColor blipPassive = BlipColor.White;
        private bool showStartupHelp = true;

        public PaidBodyguards() {
            try {
                rosterPath = Path.Combine(Game.InstallFolder, "scripts\\PaidBodyguards_Roster.ini");
                LoadConfig();
                if (enablePersistence) {
                    LoadRoster();
                }
                InitSaveMonitor();
            } catch (Exception ex) {
                try { Game.DisplayText("PaidBodyguards: error de config: " + ex.Message, 6000); } catch { }
            }
            Interval = 250;
            this.KeyDown += new GTA.KeyEventHandler(this.OnKeyDown);
            this.Tick += new EventHandler(this.OnTick);
            this.PerFrameDrawing += new GTA.GraphicsEventHandler(this.OnPerFrameDrawing);
        }

        private void LoadConfig() {
            SettingsFile cfg = this.Settings;

            // Keys
            keyRecruit = cfg.GetValueKey("Reclutar", "Teclas", Keys.NumPad0);
            keyHireTroop = cfg.GetValueKey("ContratarTropa", "Teclas", Keys.F12);
            keyHireElite = cfg.GetValueKey("ContratarElite", "Teclas", Keys.F11);
            keyHeal = cfg.GetValueKey("CurarEquipo", "Teclas", Keys.F6);
            keyMedicHeal = cfg.GetValueKey("PedirCuracionMedico", "Teclas", Keys.NumPad6);
            keyTactic = cfg.GetValueKey("CambiarTactica", "Teclas", Keys.NumPad3);
            keyDismiss = cfg.GetValueKey("DespedirEquipo", "Teclas", Keys.F7);
            keyCall = cfg.GetValueKey("LlamarContacto", "Teclas", Keys.NumPad1);
            keyCycleWeapon = cfg.GetValueKey("ElegirArmamento", "Teclas", Keys.D0);
            keyBuyWeapon = cfg.GetValueKey("ComprarArmamento", "Teclas", Keys.D9);
            keyBuyAmmo = cfg.GetValueKey("ComprarMunicion", "Teclas", Keys.NumPad9);
            keyShareAmmo = cfg.GetValueKey("CederMunicion", "Teclas", Keys.NumPad7);
            keyRevive = cfg.GetValueKey("Reanimar", "Teclas", Keys.J);
            keyChangeSeat = cfg.GetValueKey("CambiarAsiento", "Teclas", Keys.NumPad8);
            keyMakeDriver = cfg.GetValueKey("PonerConductor", "Teclas", Keys.NumPad5);
            keyTakeWheel = cfg.GetValueKey("TomarVolante", "Teclas", Keys.NumPad4);
            keyDriveWaypoint = cfg.GetValueKey("ConducirWaypoint", "Teclas", Keys.NumPad2);
            keyDriveSpeed = cfg.GetValueKey("CambiarVelocidadConduccion", "Teclas", Keys.Add);
            keyToggleHud = cfg.GetValueKey("AlternarHUD", "Teclas", Keys.F9);
            keyMenu = cfg.GetValueKey("Menu", "Teclas", Keys.F10);
            keySelectGuard = cfg.GetValueKey("SeleccionarGuardiaSiguiente", "Teclas", Keys.Decimal);
            keyTacticSelected = cfg.GetValueKey("CambiarTacticaSeleccionado", "Teclas", Keys.Divide);
            keyCombatStyle = cfg.GetValueKey("CambiarEstiloCombate", "Teclas", Keys.Multiply);
            keyUnbug = cfg.GetValueKey("DesbugearJugador", "Teclas", Keys.F8);

            // Prices
            costRecruitCivilian = Math.Max(0, cfg.GetValueInteger("ReclutarCivil", "Precios", 250));
            costRecruitGang = Math.Max(0, cfg.GetValueInteger("ReclutarPandillero", "Precios", 500));
            costRecruitFireman = Math.Max(0, cfg.GetValueInteger("ReclutarBombero", "Precios", 600));
            costRecruitMedic = Math.Max(0, cfg.GetValueInteger("ReclutarMedico", "Precios", 750));
            costRecruitProfessional = Math.Max(0, cfg.GetValueInteger("ReclutarProfesional", "Precios", 1000));
            costHireTroop = Math.Max(0, cfg.GetValueInteger("ContratarTropa", "Precios", 1500));
            costHireCombatMedic = Math.Max(0, cfg.GetValueInteger("ContratarMedicoCombate", "Precios", 1800));
            costHireHeavy = Math.Max(0, cfg.GetValueInteger("ContratarPesado", "Precios", 2400));
            costHireSniper = Math.Max(0, cfg.GetValueInteger("ContratarFrancotirador", "Precios", 2600));
            costHireElite = Math.Max(0, cfg.GetValueInteger("ContratarElite", "Precios", 3000));
            costHealPerGuard = Math.Max(0, cfg.GetValueInteger("CurarPorGuardia", "Precios", 200));
            costMedkitRefill = Math.Max(0, cfg.GetValueInteger("CostoBotiquin", "Precios", 150));
            costRecall = Math.Max(0, cfg.GetValueInteger("CostoLlamada", "Precios", 0));
            costAmmoPack = Math.Max(0, cfg.GetValueInteger("CostoPaqueteMunicion", "Precios", 100));

            // Ammo
            enableLimitedAmmo = cfg.GetValueBool("ActivarMunicionLimitada", "Municion", true);
            ammoMax = ClampInt(cfg.GetValueInteger("MunicionMaxima", "Municion", 180), 1, 30000);
            ammoInitial = ClampInt(cfg.GetValueInteger("MunicionInicial", "Municion", 60), 0, ammoMax);
            ammoPerPurchase = ClampInt(cfg.GetValueInteger("MunicionPorPaquete", "Municion", 60), 1, ammoMax);
            ammoShareMax = ClampInt(cfg.GetValueInteger("MaxBalasCeder", "Municion", 30), 0, ammoMax);

            // Capacidad por familia (fallback a los valores globales).
            ammoMaxPistol = ClampInt(cfg.GetValueInteger("MunicionMaximaPistola", "Municion", ammoMax), 1, 30000);
            ammoMaxSMG = ClampInt(cfg.GetValueInteger("MunicionMaximaSMG", "Municion", ammoMax + 70), 1, 30000);
            ammoMaxShotgun = ClampInt(cfg.GetValueInteger("MunicionMaximaEscopeta", "Municion", 60), 1, 30000);
            ammoMaxRifle = ClampInt(cfg.GetValueInteger("MunicionMaximaRifle", "Municion", ammoMax + 120), 1, 30000);
            ammoMaxSniper = ClampInt(cfg.GetValueInteger("MunicionMaximaSniper", "Municion", 40), 1, 30000);
            ammoCostPistol = Math.Max(0, cfg.GetValueInteger("CostoMunicionPistola", "Municion", 35));
            ammoCostDeagle = Math.Max(0, cfg.GetValueInteger("CostoMunicionDesertEagle", "Municion", 100));
            ammoCostSMG = Math.Max(0, cfg.GetValueInteger("CostoMunicionSMG", "Municion", 100));
            ammoCostShotgun = Math.Max(0, cfg.GetValueInteger("CostoMunicionEscopeta", "Municion", 100));
            ammoCostAK47 = Math.Max(0, cfg.GetValueInteger("CostoMunicionAK47", "Municion", 80));
            ammoCostM4 = Math.Max(0, cfg.GetValueInteger("CostoMunicionM4", "Municion", 100));

            // Precios armas (referencia Ammu-Nation GTA IV)
            int costPistol = Math.Max(0, cfg.GetValueInteger("ArmaPistola", "Precios", 600));
            int costDeagle = Math.Max(0, cfg.GetValueInteger("ArmaDesertEagle", "Precios", 1500));
            int costSMG = Math.Max(0, cfg.GetValueInteger("ArmaSMG", "Precios", 1200));
            int costShotgun = Math.Max(0, cfg.GetValueInteger("ArmaEscopeta", "Precios", 2500));
            int costAK47 = Math.Max(0, cfg.GetValueInteger("ArmaAK47", "Precios", 3500));
            int costM4 = Math.Max(0, cfg.GetValueInteger("ArmaM4", "Precios", 5000));
            costMeleeBat = Math.Max(0, cfg.GetValueInteger("ArmaPalo", "Precios", 100));
            costMeleeKnife = Math.Max(0, cfg.GetValueInteger("ArmaCuchillo", "Precios", 200));

            weaponPacks.Clear();
            weaponPacks.Add(new WeaponPack("Pistola Glock", Weapon.Handgun_Glock, costPistol));
            weaponPacks.Add(new WeaponPack("Desert Eagle", Weapon.Handgun_DesertEagle, costDeagle));
            weaponPacks.Add(new WeaponPack("Subfusil MP5", Weapon.SMG_MP5, costSMG));
            weaponPacks.Add(new WeaponPack("Escopeta de combate", Weapon.Shotgun_Baretta, costShotgun));
            weaponPacks.Add(new WeaponPack("Rifle AK-47", Weapon.Rifle_AK47, costAK47));
            weaponPacks.Add(new WeaponPack("Rifle M4", Weapon.Rifle_M4, costM4));

            // Medic
            enableAutoMedicHeal = cfg.GetValueBool("CuracionAutomatica", "Medico", true);
            emergencyHealthThreshold = ClampInt(cfg.GetValueInteger("UmbralEmergencia", "Medico", 135), 110, 195);
            initialMedkits = ClampInt(cfg.GetValueInteger("BotiquinesIniciales", "Medico", 3), 1, 10);
            medicCooldownSec = ClampInt(cfg.GetValueInteger("CooldownSegundos", "Medico", 15), 2, 180);
            medicMaxDistance = ClampFloat(cfg.GetValueFloat("DistanciaMaxima", "Medico", 25.0f), 5.0f, 60.0f);
            healAnimDurationSec = ClampFloat(cfg.GetValueFloat("DuracionAnimSeg", "Medico", 2.5f), 0.5f, 8.0f);
            medicCanHealGuards = cfg.GetValueBool("CurarGuardiasHeridos", "Medico", true);
            animMedicSetName = SafeTrim(cfg.GetValueString("AnimMedicoSet", "Medico", "amb@smoking_spliff"));
            animMedicClipName = SafeTrim(cfg.GetValueString("AnimMedicoClip", "Medico", "create_spliff"));
            animPatientSetName = SafeTrim(cfg.GetValueString("AnimPacienteSet", "Medico", "amb@drugd_def"));
            animPatientClipName = SafeTrim(cfg.GetValueString("AnimPacienteClip", "Medico", "DrugD_Default"));

            if (animMedicSetName.Length > 0 && animMedicClipName.Length > 0) {
                try { medicAnimSet = new AnimationSet(animMedicSetName); } catch { medicAnimSet = null; }
            }
            if (animPatientSetName.Length > 0 && animPatientClipName.Length > 0) {
                try { patientAnimSet = new AnimationSet(animPatientSetName); } catch { patientAnimSet = null; }
            }

            // Downed / revive config
            medicalCostThreshold = Math.Max(0, cfg.GetValueInteger("CosteMinimoSanitario", "Medico", 750));
            reviveWindowSec = ClampInt(cfg.GetValueInteger("TiempoReanimacionSeg", "Medico", 180), 5, 600);
            playerReviveDistance = ClampFloat(cfg.GetValueFloat("DistanciaReanimar", "Medico", 2.5f), 1.0f, 8.0f);
            playerReviveCooldownSec = ClampInt(cfg.GetValueInteger("CooldownReanimarSeg", "Medico", 15), 0, 300);
            cprInSec = ClampFloat(cfg.GetValueFloat("DuracionCPRInSeg", "Medico", 2.0f), 0.2f, 10.0f);
            cprLoopSec = ClampFloat(cfg.GetValueFloat("DuracionCPRLoopSeg", "Medico", 6.0f), 0.2f, 30.0f);
            cprOutSec = ClampFloat(cfg.GetValueFloat("DuracionCPROutSeg", "Medico", 2.0f), 0.2f, 10.0f);
            reviveAnimSetName = SafeTrim(cfg.GetValueString("AnimReanimarSet", "Medico", "medic"));
            reviveCprInClip = SafeTrim(cfg.GetValueString("AnimReanimarIn", "Medico", "medic_cpr_in"));
            reviveCprLoopClip = SafeTrim(cfg.GetValueString("AnimReanimarLoop", "Medico", "medic_cpr_loop"));
            reviveCprOutClip = SafeTrim(cfg.GetValueString("AnimReanimarOut", "Medico", "medic_cpr_out"));
            if (reviveAnimSetName.Length > 0) {
                try { reviveAnimSet = new AnimationSet(reviveAnimSetName); } catch { reviveAnimSet = null; }
            }
            try { giveAnimSet = new AnimationSet("mp_common"); } catch { giveAnimSet = null; }

            // Salary
            enableSalary = cfg.GetValueBool("ActivarSueldo", "Sueldos", true);
            salaryIntervalMinutes = Math.Max(1, cfg.GetValueInteger("IntervaloMinutos", "Sueldos", 15));
            salaryCivilian = Math.Max(0, cfg.GetValueInteger("SueldoCivil", "Sueldos", 50));
            salaryGang = Math.Max(0, cfg.GetValueInteger("SueldoPandillero", "Sueldos", 90));
            salaryFireman = Math.Max(0, cfg.GetValueInteger("SueldoBombero", "Sueldos", 100));
            salaryMedic = Math.Max(0, cfg.GetValueInteger("SueldoMedico", "Sueldos", 110));
            salaryProfessional = Math.Max(0, cfg.GetValueInteger("SueldoProfesional", "Sueldos", 130));
            salaryTroop = Math.Max(0, cfg.GetValueInteger("SueldoTropa", "Sueldos", 165));
            salaryCombatMedic = Math.Max(0, cfg.GetValueInteger("SueldoMedicoCombate", "Sueldos", 150));
            salaryHeavy = Math.Max(0, cfg.GetValueInteger("SueldoPesado", "Sueldos", 210));
            salarySniper = Math.Max(0, cfg.GetValueInteger("SueldoFrancotirador", "Sueldos", 220));
            salaryElite = Math.Max(0, cfg.GetValueInteger("SueldoElite", "Sueldos", 250));
            warnBeforeSalary = cfg.GetValueBool("AvisarAntes", "Sueldos", true);

            // Persistence
            enablePersistence = cfg.GetValueBool("GuardarSobrevivientes", "Agenda", true);
            maxContacts = ClampInt(cfg.GetValueInteger("MaximoContactos", "Agenda", 12), 1, 50);
            autoSaveIntervalSec = ClampInt(cfg.GetValueInteger("IntervaloGuardadoSeg", "Agenda", 5), 2, 60);

            // Squad
            maxGuards = ClampInt(cfg.GetValueInteger("MaximoGuardias", "Equipo", 3), 1, 7);
            recruitRadius = ClampFloat(cfg.GetValueFloat("RadioReclutar", "Equipo", 6.0f), 2.0f, 20.0f);
            giveWeaponToRecruit = cfg.GetValueBool("DarArmaARecluta", "Equipo", true);

            weaponCivilian = ParseWeapon(cfg.GetValueString("ArmaCivil", "Equipo", "Handgun_Glock"), Weapon.Handgun_Glock);
            weaponGang = ParseWeapon(cfg.GetValueString("ArmaPandillero", "Equipo", "SMG_Uzi"), Weapon.SMG_Uzi);
            weaponFireman = ParseWeapon(cfg.GetValueString("ArmaBombero", "Equipo", "Melee_BaseballBat"), Weapon.Melee_BaseballBat);
            weaponMedic = ParseWeapon(cfg.GetValueString("ArmaMedico", "Equipo", "Handgun_Glock"), Weapon.Handgun_Glock);
            weaponCop = ParseWeapon(cfg.GetValueString("ArmaPolicia", "Equipo", "Handgun_Glock"), Weapon.Handgun_Glock);
            weaponTroop1 = ParseWeapon(cfg.GetValueString("ArmaTropa1", "Equipo", "SMG_MP5"), Weapon.SMG_MP5);
            weaponTroop2 = ParseWeapon(cfg.GetValueString("ArmaTropa2", "Equipo", "Handgun_Glock"), Weapon.Handgun_Glock);
            weaponCombatMedic1 = ParseWeapon(cfg.GetValueString("ArmaMedicoCombate1", "Equipo", "SMG_Uzi"), Weapon.SMG_Uzi);
            weaponCombatMedic2 = ParseWeapon(cfg.GetValueString("ArmaMedicoCombate2", "Equipo", "Handgun_Glock"), Weapon.Handgun_Glock);
            weaponHeavy1 = ParseWeapon(cfg.GetValueString("ArmaPesado1", "Equipo", "Shotgun_Baretta"), Weapon.Shotgun_Baretta);
            weaponHeavy2 = ParseWeapon(cfg.GetValueString("ArmaPesado2", "Equipo", "Handgun_DesertEagle"), Weapon.Handgun_DesertEagle);
            weaponSniper1 = ParseWeapon(cfg.GetValueString("ArmaFrancotirador1", "Equipo", "SniperRifle_M40A1"), Weapon.SniperRifle_M40A1);
            weaponSniper2 = ParseWeapon(cfg.GetValueString("ArmaFrancotirador2", "Equipo", "SMG_MP5"), Weapon.SMG_MP5);
            weaponElite1 = ParseWeapon(cfg.GetValueString("ArmaElite1", "Equipo", "Rifle_M4"), Weapon.Rifle_M4);
            weaponElite2 = ParseWeapon(cfg.GetValueString("ArmaElite2", "Equipo", "Handgun_DesertEagle"), Weapon.Handgun_DesertEagle);

            modelTroopStr = cfg.GetValueString("ModeloTropa", "Equipo", "M_Y_BOUNCER_02");
            modelCombatMedicStr = cfg.GetValueString("ModeloMedicoCombate", "Equipo", "M_M_PARAMEDIC");
            modelHeavyStr = cfg.GetValueString("ModeloPesado", "Equipo", "M_Y_SWAT");
            modelSniperStr = cfg.GetValueString("ModeloFrancotirador", "Equipo", "M_M_GUNNUT_01");
            modelEliteStr = cfg.GetValueString("ModeloElite", "Equipo", "M_M_FBI");

            healthCivilian = ClampInt(cfg.GetValueInteger("VidaCivil", "Equipo", 180), 130, 2000);
            armorCivilian = ClampInt(cfg.GetValueInteger("BlindajeCivil", "Equipo", 0), 0, 200);
            healthGang = ClampInt(cfg.GetValueInteger("VidaPandillero", "Equipo", 260), 130, 2000);
            armorGang = ClampInt(cfg.GetValueInteger("BlindajePandillero", "Equipo", 25), 0, 200);
            healthFireman = ClampInt(cfg.GetValueInteger("VidaBombero", "Equipo", 300), 130, 2000);
            armorFireman = ClampInt(cfg.GetValueInteger("BlindajeBombero", "Equipo", 30), 0, 200);
            healthMedic = ClampInt(cfg.GetValueInteger("VidaMedico", "Equipo", 240), 130, 2000);
            armorMedic = ClampInt(cfg.GetValueInteger("BlindajeMedico", "Equipo", 15), 0, 200);
            healthProfessional = ClampInt(cfg.GetValueInteger("VidaProfesional", "Equipo", 330), 130, 2000);
            armorProfessional = ClampInt(cfg.GetValueInteger("BlindajeProfesional", "Equipo", 60), 0, 200);
            healthTroop = ClampInt(cfg.GetValueInteger("VidaTropa", "Equipo", 400), 130, 2000);
            armorTroop = ClampInt(cfg.GetValueInteger("BlindajeTropa", "Equipo", 100), 0, 200);
            healthCombatMedic = ClampInt(cfg.GetValueInteger("VidaMedicoCombate", "Equipo", 320), 130, 2000);
            armorCombatMedic = ClampInt(cfg.GetValueInteger("BlindajeMedicoCombate", "Equipo", 50), 0, 200);
            healthHeavy = ClampInt(cfg.GetValueInteger("VidaPesado", "Equipo", 750), 130, 2000);
            armorHeavy = ClampInt(cfg.GetValueInteger("BlindajePesado", "Equipo", 100), 0, 200);
            healthSniper = ClampInt(cfg.GetValueInteger("VidaFrancotirador", "Equipo", 380), 130, 2000);
            armorSniper = ClampInt(cfg.GetValueInteger("BlindajeFrancotirador", "Equipo", 80), 0, 200);
            healthElite = ClampInt(cfg.GetValueInteger("VidaElite", "Equipo", 600), 130, 2000);
            armorElite = ClampInt(cfg.GetValueInteger("BlindajeElite", "Equipo", 100), 0, 200);

            helmetTroop = cfg.GetValueBool("CascoTropa", "Equipo", false);
            helmetCombatMedic = cfg.GetValueBool("CascoMedicoCombate", "Equipo", false);
            helmetHeavy = cfg.GetValueBool("CascoPesado", "Equipo", true);
            helmetSniper = cfg.GetValueBool("CascoFrancotirador", "Equipo", false);
            helmetElite = cfg.GetValueBool("CascoElite", "Equipo", false);

            accuracyCivilian = ClampInt(cfg.GetValueInteger("PrecisionCivil", "Equipo", 35), 0, 100);
            accuracyGang = ClampInt(cfg.GetValueInteger("PrecisionPandillero", "Equipo", 50), 0, 100);
            accuracyFireman = ClampInt(cfg.GetValueInteger("PrecisionBombero", "Equipo", 45), 0, 100);
            accuracyMedic = ClampInt(cfg.GetValueInteger("PrecisionMedico", "Equipo", 40), 0, 100);
            accuracyProfessional = ClampInt(cfg.GetValueInteger("PrecisionProfesional", "Equipo", 65), 0, 100);
            accuracyTroop = ClampInt(cfg.GetValueInteger("PrecisionTropa", "Equipo", 72), 0, 100);
            accuracyCombatMedic = ClampInt(cfg.GetValueInteger("PrecisionMedicoCombate", "Equipo", 55), 0, 100);
            accuracyHeavy = ClampInt(cfg.GetValueInteger("PrecisionPesado", "Equipo", 70), 0, 100);
            accuracySniper = ClampInt(cfg.GetValueInteger("PrecisionFrancotirador", "Equipo", 95), 0, 100);
            accuracyElite = ClampInt(cfg.GetValueInteger("PrecisionElite", "Equipo", 90), 0, 100);

            blipFollow = ParseBlipColor(cfg.GetValueString("ColorBlipSeguir", "Equipo", "Cyan"), BlipColor.Cyan);
            blipHold = ParseBlipColor(cfg.GetValueString("ColorBlipDefender", "Equipo", "Orange"), BlipColor.Orange);
            blipAggressive = ParseBlipColor(cfg.GetValueString("ColorBlipAgresivo", "Equipo", "LightRed"), BlipColor.LightRed);
            blipPassive = ParseBlipColor(cfg.GetValueString("ColorBlipPasivo", "Equipo", "White"), BlipColor.White);
            showGuardHud = cfg.GetValueBool("MostrarInfoGuardias", "Equipo", true);
            fireDisciplineEnabled = cfg.GetValueBool("DisciplinaDeFuego", "Equipo", true);
            banterEnabled = cfg.GetValueBool("BanterGuardias", "Equipo", true);
            maxArsenal = ClampInt(cfg.GetValueInteger("MaximoArmasGuardia", "Equipo", 4), 1, 7);
            groupFormation = cfg.GetValueInteger("FormacionEquipo", "Equipo", -1);
            groupFormationSpacing = cfg.GetValueFloat("EspaciadoFormacion", "Equipo", 3.0f);
            enableAutoRegroup = cfg.GetValueBool("AutoReagruparRezagados", "Equipo", true);
            autoRegroupDistance = ClampFloat(cfg.GetValueFloat("DistanciaAutoReagrupe", "Equipo", 85.0f), 35.0f, 250.0f);
            guardHudMaxDistance = ClampFloat(cfg.GetValueFloat("DistanciaInfoGuardias", "Equipo", 35.0f), 5.0f, 120.0f);

            showStartupHelp = cfg.GetValueBool("MostrarAyudaAlIniciar", "Equipo", true);

            // Niveles y XP
            enableLevels = cfg.GetValueBool("ActivarNiveles", "Niveles", true);
            maxLevel = ClampInt(cfg.GetValueInteger("NivelMaximo", "Niveles", 10), 2, 50);
            xpBasePerLevel = ClampInt(cfg.GetValueInteger("XpBasePorNivel", "Niveles", 500), 50, 10000);
            levelBonusHealth = ClampInt(cfg.GetValueInteger("BonoVidaPorNivel", "Niveles", 15), 0, 100);
            levelBonusAccuracy = ClampInt(cfg.GetValueInteger("BonoPrecisionPorNivel", "Niveles", 5), 0, 25);
            levelBonusArmor = ClampInt(cfg.GetValueInteger("BonoBlindajePorNivel", "Niveles", 5), 0, 25);
            salaryDiscountLevel5Pct = ClampInt(cfg.GetValueInteger("DescuentoSueldoNivel5", "Niveles", 10), 0, 50);
            xpPerMinuteService = ClampInt(cfg.GetValueInteger("XpPorMinutoServicio", "Niveles", 2), 0, 500);
            xpPerCombatInterval = ClampInt(cfg.GetValueInteger("XpPorCombate15s", "Niveles", 5), 0, 500);
            xpPerNearbyKill = ClampInt(cfg.GetValueInteger("XpPorBajaCercana", "Niveles", 20), 0, 1000);
            xpPerMedicHeal = ClampInt(cfg.GetValueInteger("XpPorCurar", "Niveles", 17), 0, 500);
            xpPerStabilize = ClampInt(cfg.GetValueInteger("XpPorEstabilizar", "Niveles", 35), 0, 500);
            xpPerSalaryCycle = ClampInt(cfg.GetValueInteger("XpPorCicloSueldo", "Niveles", 25), 0, 1000);
            xpPenaltyDowned = ClampInt(cfg.GetValueInteger("PenalizacionXpCaida", "Niveles", 20), 0, 1000);

            // Moral y Lealtad
            enableLoyalty = cfg.GetValueBool("ActivarLealtad", "Lealtad", true);
            initialLoyalty = ClampInt(cfg.GetValueInteger("LealtadInicial", "Lealtad", 65), 10, 100);
            loyaltyHighThreshold = ClampInt(cfg.GetValueInteger("UmbralLealtadAlta", "Lealtad", 80), 50, 100);
            loyaltyHighAccuracyBonus = ClampInt(cfg.GetValueInteger("BonoPrecisionLealtadAlta", "Lealtad", 5), 0, 25);
            loyaltyLowThreshold = ClampInt(cfg.GetValueInteger("UmbralLealtadBaja", "Lealtad", 30), 5, 60);
            loyaltyDeltaSalary = ClampInt(cfg.GetValueInteger("LealtadPorSueldo", "Lealtad", 5), -50, 50);
            loyaltyDeltaHeal = ClampInt(cfg.GetValueInteger("LealtadPorCuracion", "Lealtad", 10), -50, 50);
            loyaltyDeltaStabilize = ClampInt(cfg.GetValueInteger("LealtadPorEstabilizar", "Lealtad", 12), -50, 50);
            loyaltyDeltaAmmo = ClampInt(cfg.GetValueInteger("LealtadPorMunicion", "Lealtad", 4), -50, 50);
            loyaltyDeltaLevelUp = ClampInt(cfg.GetValueInteger("LealtadPorSubirNivel", "Lealtad", 8), -50, 50);
            loyaltyDeltaFriendlyFire = ClampInt(cfg.GetValueInteger("LealtadPorFuegoAmigo", "Lealtad", -10), -50, 0);
            loyaltyDeltaDowned = ClampInt(cfg.GetValueInteger("LealtadPorCaer", "Lealtad", -5), -50, 0);

            // Economia realista progresiva (opcional, apagada por defecto)
            enableMissionEconomy = cfg.GetValueBool("ReducirPagaMisiones", "Economia", false);
            economyFreeTierMax = ClampInt(cfg.GetValueInteger("TramoLibreHasta", "Economia", 1000), 100, 100000);
            economyMidTierMax = ClampInt(cfg.GetValueInteger("TramoMedioHasta", "Economia", 5000), economyFreeTierMax + 100, 500000);
            economyMidTierCutPct = ClampInt(cfg.GetValueInteger("RecorteTramoMedioPct", "Economia", 35), 0, 90);
            economyHighTierMax = ClampInt(cfg.GetValueInteger("TramoAltoHasta", "Economia", 25000), economyMidTierMax + 100, 2000000);
            economyHighTierCutPct = ClampInt(cfg.GetValueInteger("RecorteTramoAltoPct", "Economia", 55), 0, 90);
            economyTopTierCutPct = ClampInt(cfg.GetValueInteger("RecorteTramoMuyAltoPct", "Economia", 75), 0, 95);
            economyLoyaltyBonus = ClampInt(cfg.GetValueInteger("BonoLealtadReparto", "Economia", 3), 0, 25);
        }

        #endregion

        #region Tick, input y menu

        private void OnTick(object sender, EventArgs e) {
            try {
                DateTime now = DateTime.UtcNow;
                double deltaMs = (now - lastTickUtc).TotalMilliseconds;
                lastTickUtc = now;

                // Clamp delta so pauses/alt-tabs never accumulate billing or timers
                if (deltaMs < 0.0) deltaMs = 0.0;
                if (deltaMs > 2000.0) deltaMs = 2000.0;

                if (!Player.isPlaying || !Exists(Player.Character)) {
                    if (menuOpen) CloseMenu();
                    lastObservedMoney = -1;
                    economyWarmupMs = 0.0;
                    return;
                }

                if (showStartupHelp && !startupNoticeShown) {
                    startupWaitTicks++;
                    if (startupWaitTicks >= 20) {
                        startupNoticeShown = true;
                        int savedCount = GetReserveContacts().Count;
                        if (enablePersistence && savedCount > 0) {
                            ShowMessage("PaidBodyguards activo | " + savedCount + " contacto(s) en agenda | " + keyMenu + ": menu | " + keyCall + ": llamar", 5500);
                        } else {
                            ShowMessage("PaidBodyguards activo | " + keyMenu + ": menu | " + keyRecruit + ": reclutar apuntado | " + keyMedicHeal + ": medico", 5000);
                        }
                    }
                }

                // Clean up dead or removed bodyguards (permadeath removes them from agenda)
                CleanupGuards();

                if (!Player.Character.isAlive) {
                    if (menuOpen) CloseMenu();
                    CancelPendingCall();
                    CancelMedicHeal();
                    pendingRecruitPed = null;
                    pendingRecruitMsLeft = 0.0;
                    lastObservedMoney = -1;
                    economyWarmupMs = 0.0;
                    return;
                }

                if (medicCooldownMs > 0.0) {
                    medicCooldownMs = Math.Max(0.0, medicCooldownMs - deltaMs);
                }

                // Pending phone call completion
                if (callPending) {
                    callRemainingMs -= deltaMs;
                    if (callRemainingMs <= 0.0) {
                        CompletePendingCall();
                    }
                }

                // Pending recruit confirmation (Num0 dos veces)
                if (pendingRecruitPed != null) {
                    pendingRecruitMsLeft -= deltaMs;
                    if (pendingRecruitMsLeft <= 0.0 || !IsValidRecruitCandidate(pendingRecruitPed)) {
                        pendingRecruitPed = null;
                        pendingRecruitMsLeft = 0.0;
                    }
                }

                // Field medic healing state machine
                if (healStage != HealStage.None) {
                    UpdateMedicHeal(deltaMs);
                } else if (enableAutoMedicHeal && medicCooldownMs <= 0.0 && Player.Character.Health > 100 && Player.Character.Health <= emergencyHealthThreshold) {
                    TryStartMedicHeal(true);
                }

                // Reanimacion de guardias caidos y cooldown del jugador
                if (playerReviveCooldownMs > 0.0) {
                    playerReviveCooldownMs = Math.Max(0.0, playerReviveCooldownMs - deltaMs);
                }

                // Restaurar armas y tactica tras animacion de ceder municion
                if (ammoAnimRemainingMs > 0.0) {
                    ammoAnimRemainingMs -= deltaMs;
                    if (ammoAnimRemainingMs <= 0.0) {
                        GuardEntry ag = ammoAnimGuard;
                        Weapon restorePlayerW = ammoAnimPlayerWeapon;
                        Weapon restoreGuardW = ammoAnimGuardWeapon;
                        ammoAnimGuard = null;
                        ammoAnimRemainingMs = 0.0;
                        ammoAnimPlayerWeapon = Weapon.Unarmed;
                        ammoAnimGuardWeapon = Weapon.Unarmed;
                        try {
                            if (restorePlayerW != Weapon.Unarmed && !Player.Character.isInVehicle()) {
                                Player.Character.Weapons.Select(restorePlayerW);
                            }
                        } catch { }
                        if (ag != null && Exists(ag.Ped) && !ag.Ped.isDead) {
                            try {
                                ag.Ped.Task.ClearAll();
                                if (combatStyle != CombatStyleMode.Melee && IsEquippableWeapon(restoreGuardW)) {
                                    ag.Ped.Weapons.Select(restoreGuardW);
                                }
                                ApplyTacticToGuard(ag, ag.IndividualHold ? TacticMode.Hold : currentTactic);
                            } catch { }
                        }
                    }
                }

                UpdateDownedGuards(deltaMs);
                UpdateRevive(deltaMs);

                // Melee fists and Defender cover are refreshed while guards are active
                UpdateMeleeCombat(deltaMs);
                if (!playerMeleeActive) {
                    UpdateDefensiveMode(deltaMs);
                }
                UpdateCinematicState();
                UpdateDrivingGuards();
                UpdateStoryNpcVehicleYield(deltaMs);
                UpdateFireDiscipline();
                UpdateGuardBanter(deltaMs);
                UpdateGuardProgression(deltaMs);
                UpdateGuardLoyalty(deltaMs);
                UpdateCombatWeaponSwitch(deltaMs);
                UpdateAutoRegroupStragglers(deltaMs);

                // Guardar agenda solo cuando el juego guarda partida (autosave/casa).
                if (enablePersistence) {
                    CheckGameSaveAndPersist(deltaMs);
                }

                UpdateIncapacitatedRecoveries();
                UpdateMissionEconomy(deltaMs);

                // Sincronizar estado real (HP/armadura/municion) para HUD y agenda.
                if (activeGuards.Count > 0) {
                    syncElapsedMs += deltaMs;
                    double syncIntervalMs = autoSaveIntervalSec * 1000.0;
                    if (syncIntervalMs < 1000.0) syncIntervalMs = 1000.0;
                    if (syncElapsedMs >= syncIntervalMs) {
                        syncElapsedMs = 0.0;
                        SyncActiveContacts();
                    }
                } else {
                    syncElapsedMs = 0.0;
                }

                // Salary processing (individual per guard) only while active guards exist
                if (activeGuards.Count == 0) {
                    return;
                }

                if (enableSalary) {
                    UpdateIndividualSalaries(deltaMs);
                }
            } catch {
                // Prevent transient game errors from killing the script thread
            }
        }

        private void OnKeyDown(object sender, GTA.KeyEventArgs e) {
            try {
                if (!Player.isPlaying || !Exists(Player.Character) || !Player.Character.isAlive) return;

                // Menu overlay por teclado (sin mouse / sin GTA.Forms).
                if (menuOpen) {
                    if (e.Key == keyUnbug) {
                        TryUnbugPlayer();
                        return;
                    }
                    if (e.Key == keyMenu) {
                        CloseMenu();
                        return;
                    }
                    if (e.Key == Keys.Escape || e.Key == Keys.Space || e.Key == Keys.Back) {
                        confirmPendingIndex = -1;
                        if (menuView != "main") {
                            menuView = "main";
                            menuSelectedIndex = 0;
                            RefreshMenuEntryInfo();
                        } else {
                            CloseMenu();
                        }
                        return;
                    }
                    if (e.Key == Keys.Up || e.Key == Keys.NumPad8) {
                        MoveMenuSelection(-1);
                        return;
                    }
                    if (e.Key == Keys.Down || e.Key == Keys.NumPad2) {
                        MoveMenuSelection(1);
                        return;
                    }
                    if (e.Key == Keys.Enter || e.Key == Keys.Return) {
                        ExecuteSelectedMenuEntry();
                        return;
                    }
                    if (e.Key == Keys.Delete && menuView == "agenda") {
                        DeleteSelectedAgendaContact();
                        return;
                    }
                    if (e.Key == Keys.Delete && menuView == "caidos") {
                        DeleteSelectedFallenRecord();
                        return;
                    }
                    // Atajos 1-9: saltar a una opcion de la lista.
                    if (e.Key >= Keys.D1 && e.Key <= Keys.D9) {
                        int idx = (int)(e.Key - Keys.D1);
                        if (idx < menuEntries.Count) {
                            menuSelectedIndex = idx;
                            confirmPendingIndex = -1;
                            RefreshMenuEntryInfo();
                        }
                        return;
                    }
                    // Ignorar otras teclas mientras el menu esta abierto.
                    return;
                }

                if (e.Key == keyMenu) {
                    OpenMenu();
                } else if (e.Key == keyRevive) {
                    TryPlayerRevive();
                } else if (e.Key == keyRecruit) {
                    TryRecruitFromMenu();
                } else if (e.Key == keyShareAmmo) {
                    TryShareAmmo();
                } else if (e.Key == keyBuyAmmo) {
                    TryBuyAmmo();
                } else if (e.Key == keyMedicHeal) {
                    TryStartMedicHeal(false);
                } else if (e.Key == keyTactic) {
                    CycleTactic();
                } else if (e.Key == keySelectGuard) {
                    CycleSelectedGuard();
                } else if (e.Key == keyTacticSelected) {
                    CycleSelectedGuardTactic();
                } else if (e.Key == keyCombatStyle) {
                    CycleCombatStyle();
                } else if (e.Key == keyCall) {
                    StartCallSelectedContact();
                } else if (e.Key == keyChangeSeat) {
                    TryChangeSeat();
                } else if (e.Key == keyMakeDriver) {
                    TryMakeDriverHotkey();
                } else if (e.Key == keyTakeWheel) {
                    TryTakeWheelHotkey();
                } else if (e.Key == keyDriveWaypoint) {
                    TryDriveWaypointHotkey();
                } else if (e.Key == keyDriveSpeed) {
                    ToggleDrivingSpeed();
                } else if (e.Key == keyToggleHud) {
                    ToggleGuardHud();
                } else if (e.Key == keyUnbug) {
                    TryUnbugPlayer();
                }
            } catch (Exception ex) {
                ShowMessage("Error PaidBodyguards: " + ex.Message, 4000);
            }
        }

        private bool SelectGuardForVehicleAction(Vehicle veh, bool includeDriver) {
            GuardEntry g = GetSelectedGuardInVehicle(veh, includeDriver);
            if (g == null) return false;
            int idx = activeGuards.IndexOf(g);
            if (idx >= 0) selectedGuardIndex = idx;
            return true;
        }

        private void TryMakeDriverHotkey() {
            CleanupGuards();
            if (!Player.Character.isInVehicle()) { ShowMessage("Debes estar en un vehiculo.", 2500); return; }
            Vehicle veh = Player.Character.CurrentVehicle;
            if (veh == null) return;
            if (!SelectGuardForVehicleAction(veh, true)) { ShowMessage("No hay guardia en tu vehiculo.", 2500); return; }
            TryMakeSelectedGuardDriver();
        }

        private void TryTakeWheelHotkey() {
            CleanupGuards();
            if (!Player.Character.isInVehicle()) { ShowMessage("Debes estar en un vehiculo.", 2500); return; }
            Vehicle veh = Player.Character.CurrentVehicle;
            if (veh == null) return;
            if (!SelectGuardForVehicleAction(veh, true)) { ShowMessage("No hay guardia en tu vehiculo.", 2500); return; }
            TryTakeBackDriverSeat();
        }

        private void TryDriveWaypointHotkey() {
            CleanupGuards();
            GuardEntry g = GetSelectedGuard();
            if (g != null && g.DrivingToWaypoint) { CancelSelectedGuardDriving(true); return; }
            if (!Player.Character.isInVehicle()) { ShowMessage("Debes estar en un vehiculo con el guardia conductor.", 2500); return; }
            Vehicle veh = Player.Character.CurrentVehicle;
            if (veh == null) return;
            if (!SelectGuardForVehicleAction(veh, true)) { ShowMessage("No hay guardia en tu vehiculo.", 2500); return; }
            TryDriveSelectedToWaypoint();
        }

        private void PersistIniSetting(string section, string key, string value) {
            // Escritura manual de solo esa clave para no perder comentarios del INI.
            try {
                string path = Path.Combine(Game.InstallFolder, "scripts\\PaidBodyguards.ini");
                if (!File.Exists(path)) return;
                string[] lines = File.ReadAllLines(path);
                bool inSection = false;
                for (int i = 0; i < lines.Length; i++) {
                    string t = lines[i].Trim();
                    if (t.StartsWith("[")) {
                        inSection = t.Equals("[" + section + "]", StringComparison.OrdinalIgnoreCase);
                        continue;
                    }
                    if (inSection && t.StartsWith(key, StringComparison.OrdinalIgnoreCase)) {
                        lines[i] = key + "=" + value;
                        File.WriteAllLines(path, lines);
                        return;
                    }
                }
            } catch { }
        }

        private void ToggleGuardHud() {
            showGuardHud = !showGuardHud;
            ShowMessage(showGuardHud ? "HUD de equipo: visible." : "HUD de equipo: oculto.", 1800);
            PersistIniSetting("Equipo", "MostrarInfoGuardias", showGuardHud ? "true" : "false");
        }

        private bool IsFirearmType(Weapon w) {
            string n = w.ToString();
            return n.StartsWith("Handgun_") || n.StartsWith("SMG_") || n.StartsWith("Shotgun_")
                || n.StartsWith("Rifle_") || n.StartsWith("SniperRifle_");
        }

        private bool IsArmedWithGun(Ped p) {
            if (!Exists(p)) return false;
            try { return IsFirearmType(p.Weapons.CurrentType); } catch { }
            return false;
        }

        private void UpdateFireDiscipline() {
            bool shouldHold = false;
            bool busy = playerMeleeActive;
            try { if (Player.Character.isInCombat) busy = true; } catch { }
            if (fireDisciplineEnabled && !busy) {
                try {
                    Ped t = Player.GetTargetedPed();
                    if (t != null && Exists(t) && !t.isDead && !t.isInCombat && !Player.Group.isMember(t) && !IsArmedWithGun(t)) {
                        shouldHold = true;
                    }
                } catch { }
            }

            if (shouldHold == fireDisciplineActive) return;
            fireDisciplineActive = shouldHold;

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g) || g.DrivingToWaypoint) continue;
                if (shouldHold) {
                    try { g.Ped.Task.ClearAll(); } catch { }
                    try { g.Ped.BlockPermanentEvents = true; } catch { }
                } else {
                    try { g.Ped.BlockPermanentEvents = false; } catch { }
                    ApplyTacticToGuard(g, currentTactic);
                }
            }

            if (shouldHold) ShowMessage("Disciplina de fuego: guardias en espera.", 1800);
        }

        private void GuardBanter(GuardEntry g, string text, string speech) {
            if (!banterEnabled || g == null || !Exists(g.Ped)) return;
            if (!string.IsNullOrEmpty(text)) {
                g.FloatingDialogue = text;
                g.FloatingDialogueMs = 3500.0;
            }
            if (banterCooldownMs > 0.0) return;
            banterCooldownMs = 9000.0;
            if (!showGuardHud && !string.IsNullOrEmpty(text)) ShowMessage(g.Contact.Name + ": " + text, 2400);
            try { if (!string.IsNullOrEmpty(speech)) g.Ped.SayAmbientSpeech(speech); } catch { }
        }

        private string PickBanter(string[] lines) {
            if (lines == null || lines.Length == 0) return "";
            if (lines.Length == 1) return lines[0];

            // Evitar repetir cualquiera de las ultimas frases usadas.
            List<string> fresh = new List<string>();
            for (int i = 0; i < lines.Length; i++) {
                if (!recentBanterLines.Contains(lines[i])) {
                    fresh.Add(lines[i]);
                }
            }
            string picked = (fresh.Count > 0) ? fresh[rng.Next(fresh.Count)] : lines[rng.Next(lines.Length)];
            recentBanterLines.Add(picked);
            if (recentBanterLines.Count > 10) {
                recentBanterLines.RemoveAt(0);
            }
            return picked;
        }

        private void UpdateGuardBanter(double deltaMs) {
            if (banterCooldownMs > 0.0) banterCooldownMs = Math.Max(0.0, banterCooldownMs - deltaMs);

            bool anyCombat = false;
            GuardEntry fighter = null;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (g.FloatingDialogueMs > 0.0) {
                    g.FloatingDialogueMs -= deltaMs;
                    if (g.FloatingDialogueMs <= 0.0) {
                        g.FloatingDialogueMs = 0.0;
                        g.FloatingDialogue = null;
                    }
                }
                if (g.HudSpawnGraceMs > 0.0) {
                    g.HudSpawnGraceMs = Math.Max(0.0, g.HudSpawnGraceMs - deltaMs);
                }
                if (!Exists(g.Ped) || g.Ped.isDead) continue;
                bool inCombat = false;
                try { inCombat = g.Ped.isInCombat; } catch { }
                if (inCombat) { anyCombat = true; if (fighter == null) fighter = g; }
            }
            if (anyCombat && !lastGuardsInCombat && fighter != null) {
                bool isMeleeFight = (combatStyle == CombatStyleMode.Melee) || playerMeleeActive || fighter.MeleeWeaponHidden;
                if (!isMeleeFight) {
                    try {
                        if (!IsFirearmType(fighter.Ped.Weapons.CurrentType)) isMeleeFight = true;
                        else if (FindArmedHostileNear(fighter.Ped.Position, 25.0f) == null) isMeleeFight = true;
                    } catch { }
                }
                string[] pool = isMeleeFight ? BanterMeleeCombatLines : BanterCombatLines;
                GuardBanter(fighter, PickBanter(pool), "GENERIC_INSULT");
            }
            lastGuardsInCombat = anyCombat;

            // Comentarios ambientales variados cuando no hay combate (patrulla, coche o poca vida).
            if (!banterEnabled || activeGuards.Count == 0 || anyCombat) return;
            ambientBanterCooldownMs -= deltaMs;
            if (ambientBanterCooldownMs > 0.0) return;
            ambientBanterCooldownMs = 45000.0 + rng.Next(35000); // 45-80s

            List<GuardEntry> candidates = new List<GuardEntry>();
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;
                if (g.FloatingDialogueMs > 0.0) continue;
                try {
                    if (g.Ped.Position.DistanceTo(Player.Character.Position) <= guardHudMaxDistance) {
                        candidates.Add(g);
                    }
                } catch { }
            }
            if (candidates.Count == 0) return;

            GuardEntry speaker = candidates[rng.Next(candidates.Count)];
            int hp = speaker.Contact.Health;
            int maxHp = Math.Max(1, speaker.Contact.MaxHealth);
            try { hp = speaker.Ped.Health; } catch { }
            bool inVeh = false;
            try { inVeh = speaker.Ped.isInVehicle(); } catch { }

            if (hp > 100 && (float)(hp - 100) / Math.Max(1.0f, (float)(maxHp - 100)) <= 0.4f) {
                GuardBanter(speaker, PickBanter(BanterLowHealthLines), "PAIN_LOW");
            } else if (enableLoyalty && speaker.Contact.Loyalty < loyaltyLowThreshold) {
                GuardBanter(speaker, PickBanter(BanterLowLoyaltyLines), "GENERIC_CURSE");
            } else if (enableLoyalty && speaker.Contact.Loyalty >= loyaltyHighThreshold && rng.Next(100) < 45) {
                GuardBanter(speaker, PickBanter(BanterLoyalLines), "GENERIC_HI");
            } else if (inVeh) {
                Vehicle v = null;
                try { v = speaker.Ped.CurrentVehicle; } catch { }
                bool isBike = false;
                bool isBoatOrHeli = false;
                if (v != null && Exists(v)) {
                    try { isBike = v.Model.isBike; } catch { }
                    try { isBoatOrHeli = v.Model.isBoat || v.Model.isHelicopter; } catch { }
                }
                if (isBike) {
                    GuardBanter(speaker, PickBanter(BanterBikeIdleLines), "GENERIC_HI");
                } else if (isBoatOrHeli) {
                    GuardBanter(speaker, PickBanter(BanterBoatHeliIdleLines), "GENERIC_HI");
                } else {
                    GuardBanter(speaker, PickBanter(BanterVehicleIdleLines), "GENERIC_HI");
                }
            } else {
                GuardBanter(speaker, PickBanter(BanterIdleLines), "GENERIC_HI");
            }
        }

        private int GetEffectiveAccuracy(GuardContact c) {
            if (c == null) return 50;
            int acc = ClampInt(c.Accuracy, 0, 100);
            if (enableLoyalty && c.Loyalty >= loyaltyHighThreshold) {
                acc = ClampInt(acc + loyaltyHighAccuracyBonus, 0, 100);
            }
            return acc;
        }

        private void SyncGuardAccuracy(GuardEntry g) {
            if (g == null || g.Contact == null || !Exists(g.Ped) || g.Ped.isDead) return;
            try { g.Ped.Accuracy = GetEffectiveAccuracy(g.Contact); } catch { }
        }

        private string GetLoyaltyLabel(int loyalty) {
            if (loyalty >= loyaltyHighThreshold) return "Alta (+" + loyaltyHighAccuracyBonus + " Prec)";
            if (loyalty < loyaltyLowThreshold) return "Baja";
            return "Normal";
        }

        private void AdjustGuardLoyalty(GuardEntry g, int delta, bool allowDesert) {
            if (!enableLoyalty || g == null || g.Contact == null || delta == 0) return;
            int prev = ClampInt(g.Contact.Loyalty, 0, 100);
            int next = ClampInt(prev + delta, 0, 100);
            g.Contact.Loyalty = next;

            bool prevHigh = (prev >= loyaltyHighThreshold);
            bool nextHigh = (next >= loyaltyHighThreshold);
            if (prevHigh != nextHigh) {
                SyncGuardAccuracy(g);
                if (nextHigh) {
                    ShowMessage(g.Contact.Name + " alcanzo Lealtad Alta (" + next + "% | +" + loyaltyHighAccuracyBonus + " precision).", 3500);
                    GuardBanter(g, PickBanter(BanterLoyalLines), "GENERIC_THANKS");
                }
            }

            if (allowDesert && next <= 0) {
                DesertGuard(g);
            }
        }

        private void AdjustContactLoyalty(GuardContact c, int delta) {
            if (!enableLoyalty || c == null || delta == 0) return;
            c.Loyalty = ClampInt(c.Loyalty + delta, 0, 100);
        }

        private void DesertGuard(GuardEntry g) {
            if (g == null) return;
            if (healMedic == g || healTargetGuard == g) CancelMedicHeal();
            if (reviveVictim == g || reviveRescuer == g) CancelRevive(false);

            string name = g.Contact.Name;
            GuardBanter(g, PickBanter(BanterDesertLines), "GENERIC_CURSE");
            ReleaseGuardPed(g);
            activeGuards.Remove(g);
            roster.Remove(g.Contact);
            if (selectedGuardIndex >= activeGuards.Count) selectedGuardIndex = activeGuards.Count - 1;
            ShowMessage(name + " perdio toda lealtad (0%) y abandono tu equipo para siempre.", 4500);
        }

        private void UpdateGuardLoyalty(double deltaMs) {
            if (!enableLoyalty || activeGuards.Count == 0) return;

            bool playerShooting = false;
            Ped targeted = null;
            try { playerShooting = Player.Character.isShooting; } catch { }
            if (playerShooting) {
                try { targeted = Player.GetTargetedPed(); } catch { }
            }

            for (int i = activeGuards.Count - 1; i >= 0; i--) {
                if (i >= activeGuards.Count) continue;
                GuardEntry g = activeGuards[i];
                if (g.FriendlyFireCooldownMs > 0.0) {
                    g.FriendlyFireCooldownMs = Math.Max(0.0, g.FriendlyFireCooldownMs - deltaMs);
                }

                // Fuego amigo: el jugador dispara apuntando directamente a su propio guardia.
                if (playerShooting && g.FriendlyFireCooldownMs <= 0.0 && IsGuardAvailable(g) && targeted != null && IsSamePed(targeted, g.Ped)) {
                    g.FriendlyFireCooldownMs = 4000.0;
                    GuardBanter(g, PickBanter(BanterFriendlyFireLines), "GENERIC_CURSE");
                    AdjustGuardLoyalty(g, loyaltyDeltaFriendlyFire, true);
                }
            }
        }

        private void RegroupGuards(int specificIndex) {
            CleanupGuards();
            if (activeGuards.Count == 0) {
                ShowMessage("No tienes guardias activos para reagrupar.", 2500);
                return;
            }
            if (IsPlayerInInterior()) {
                ShowMessage("Sal al exterior para reagrupar guardias.", 3000);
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

                try {
                    if (Player.Group.MemberCount < 6 && !Player.Group.isMember(g.Ped)) {
                        Player.Group.AddMember(g.Ped, true);
                    }
                    g.Ped.BlockPermanentEvents = false;
                } catch { }
                ApplyTacticToGuard(g, currentTactic);
                if (firstMoved == null) firstMoved = g;
                moved++;
            }

            if (moved > 0) {
                ShowMessage("Reagrupados " + moved + " guardia(s) cerca de ti.", 2500);
                if (firstMoved != null) GuardBanter(firstMoved, PickBanter(BanterFollowLines), "GENERIC_YES");
            } else {
                ShowMessage("Ningun guardia disponible para reagrupar.", 2500);
            }
        }

        private void ToggleAutoRegroup() {
            enableAutoRegroup = !enableAutoRegroup;
            ShowMessage("Auto-reagrupar rezagados: " + (enableAutoRegroup ? "ON (" + (int)autoRegroupDistance + "m)" : "OFF"), 2200);
            PersistIniSetting("Equipo", "AutoReagruparRezagados", enableAutoRegroup ? "true" : "false");
            BuildMenuEntries();
        }

        private void ToggleMissionEconomy() {
            enableMissionEconomy = !enableMissionEconomy;
            try { lastObservedMoney = Player.Money; } catch { lastObservedMoney = -1; }
            ShowMessage("Economia misiones (progresiva): " + (enableMissionEconomy ? "ON" : "OFF"), 2500);
            PersistIniSetting("Economia", "ReducirPagaMisiones", enableMissionEconomy ? "true" : "false");
            BuildMenuEntries();
        }

        private int ComputeProgressiveMissionCut(int payout) {
            if (payout <= economyFreeTierMax) return 0;

            double cut = 0.0;
            int b1 = Math.Min(payout, economyMidTierMax) - economyFreeTierMax;
            if (b1 > 0) cut += b1 * (economyMidTierCutPct / 100.0);

            int b2 = Math.Min(payout, economyHighTierMax) - economyMidTierMax;
            if (b2 > 0) cut += b2 * (economyHighTierCutPct / 100.0);

            int b3 = payout - economyHighTierMax;
            if (b3 > 0) cut += b3 * (economyTopTierCutPct / 100.0);

            int totalCut = (int)Math.Round(cut);
            int maxAllowedCut = Math.Max(0, payout - economyFreeTierMax);
            if (totalCut > maxAllowedCut) totalCut = maxAllowedCut;
            return Math.Max(0, totalCut);
        }

        private void UpdateMissionEconomy(double deltaMs) {
            int curMoney;
            try { curMoney = Player.Money; } catch { return; }

            // Esperar 3s tras carga/reaparicion antes de vigilar ingresos para no reaccionar a cargas de partida.
            if (economyWarmupMs < 3000.0) {
                economyWarmupMs += deltaMs;
                lastObservedMoney = curMoney;
                return;
            }

            if (lastObservedMoney < 0) {
                lastObservedMoney = curMoney;
                return;
            }

            if (!enableMissionEconomy) {
                lastObservedMoney = curMoney;
                return;
            }

            int delta = curMoney - lastObservedMoney;
            if (delta > economyFreeTierMax) {
                int cut = ComputeProgressiveMissionCut(delta);
                if (cut > 0 && cut < delta) {
                    int adjusted = curMoney - cut;
                    int net = delta - cut;
                    try {
                        Player.Money = adjusted;
                        lastObservedMoney = adjusted;

                        int rewardedGuards = 0;
                        if (enableLoyalty && economyLoyaltyBonus > 0 && activeGuards.Count > 0) {
                            for (int i = 0; i < activeGuards.Count; i++) {
                                GuardEntry g = activeGuards[i];
                                if (!IsGuardAvailable(g)) continue;
                                AdjustGuardLoyalty(g, economyLoyaltyBonus, false);
                                rewardedGuards++;
                            }
                        }

                        if (rewardedGuards > 0) {
                            ShowMessage("Reparto botin/gastos: -$" + cut + " (neto $" + net + ") | Equipo +" + economyLoyaltyBonus + " lealtad.", 4200);
                        } else {
                            ShowMessage("Economia progresiva: ajuste -$" + cut + " (neto $" + net + ").", 3800);
                        }
                        return;
                    } catch { }
                }
            }

            lastObservedMoney = curMoney;
        }

        private void UpdateCombatWeaponSwitch(double deltaMs) {
            if (!enableLimitedAmmo || activeGuards.Count == 0 || playerMeleeActive) {
                weaponSwitchScanMs = 0.0;
                return;
            }

            for (int i = 0; i < activeGuards.Count; i++) {
                if (activeGuards[i].OutOfAmmoBanterMs > 0.0) {
                    activeGuards[i].OutOfAmmoBanterMs = Math.Max(0.0, activeGuards[i].OutOfAmmoBanterMs - deltaMs);
                }
            }

            weaponSwitchScanMs += deltaMs;
            if (weaponSwitchScanMs < 800.0) return;
            weaponSwitchScanMs = 0.0;

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g) || g.MeleeWeaponHidden || g.DrivingToWaypoint) continue;

                try {
                    SyncGuardAmmoFromPed(g);
                    Weapon cur = g.Ped.Weapons.Current;
                    if (!IsEquippableWeapon(cur)) continue;

                    int curAmmo = ReadWeaponAmmo(g.Ped, cur);
                    if (curAmmo != 0) continue;

                    // Buscar otra arma de fuego en su arsenal que aun tenga municion.
                    Weapon nextWeapon = Weapon.Unarmed;
                    int nextAmmo = 0;
                    for (int ai = 0; ai < g.Contact.Arsenal.Count; ai++) {
                        GuardWeapon gw = g.Contact.Arsenal[ai];
                        if (gw == null || gw.Type == cur || !IsEquippableWeapon(gw.Type)) continue;
                        if (gw.Ammo > 0) {
                            nextWeapon = gw.Type;
                            nextAmmo = gw.Ammo;
                            break;
                        }
                    }

                    if (nextWeapon != Weapon.Unarmed) {
                        g.Ped.Weapons.Select(nextWeapon);
                        g.Contact.PrimaryWeapon = nextWeapon;
                        g.Contact.Ammo = nextAmmo;
                        if (g.OutOfAmmoBanterMs <= 0.0) {
                            g.OutOfAmmoBanterMs = 10000.0;
                            GuardBanter(g, PickBanter(BanterWeaponSwitchLines), "GENERIC_CURSE");
                            ShowMessage(g.Contact.Name + " se quedo sin balas en " + GetShortWeaponName(cur) + " -> cambia a " + GetShortWeaponName(nextWeapon) + ".", 2800);
                        }
                    } else {
                        // Sin municion en ninguna arma de fuego: pasar a melee o punos.
                        Weapon melee = (g.Contact.MeleeWeapon != Weapon.Unarmed && g.Contact.MeleeWeapon.ToString().StartsWith("Melee_"))
                            ? g.Contact.MeleeWeapon
                            : Weapon.Unarmed;
                        g.Ped.Weapons.Select(melee);
                        if (g.OutOfAmmoBanterMs <= 0.0) {
                            g.OutOfAmmoBanterMs = 15000.0;
                            GuardBanter(g, PickBanter(BanterOutOfAmmoLines), "GENERIC_CURSE");
                            ShowMessage(g.Contact.Name + " sin municion! (Cede con " + keyShareAmmo + " o compra con " + keyBuyAmmo + ")", 3200);
                        }
                    }
                } catch { }
            }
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
                if (!IsGuardAvailable(g) || g.IndividualHold || g.DrivingToWaypoint || g.VehicleYieldMs > 0.0) continue;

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

                try {
                    if (Player.Group.MemberCount < 6 && !Player.Group.isMember(g.Ped)) {
                        Player.Group.AddMember(g.Ped, true);
                    }
                    g.Ped.BlockPermanentEvents = false;
                } catch { }
                ApplyTacticToGuard(g, currentTactic);
                GuardBanter(g, PickBanter(BanterRegroupLines), "GENERIC_HI");
                regrouped++;
            }

            if (regrouped == 1) {
                ShowMessage("1 guardia rezagado se reagrupo contigo.", 2200);
            } else if (regrouped > 1) {
                ShowMessage(regrouped + " guardias rezagados se reagruparon contigo.", 2200);
            }
        }

        private void UpdateCinematicState() {
            bool active = false;
            try { if (GTA.Native.Function.Call<bool>("IS_SCREEN_FADED_OUT")) active = true; } catch { }
            if (!active) { try { if (GTA.Native.Function.Call<bool>("IS_SCREEN_FADING_OUT")) active = true; } catch { } }
            if (!active) { try { if (GTA.Native.Function.Call<bool>("IS_SCREEN_FADING_IN")) active = true; } catch { } }
            if (!active && !menuOpen) {
                try {
                    if (!Player.CanControlCharacter && !HasNonGuardInPlayerGroup()) {
                        active = true;
                    }
                } catch { }
            }
            isCinematicActive = active;
        }

        private bool IsPlayerInInterior() {
            // 1) IS_INTERIOR_SCENE es la comprobacion mas directa en GTA IV.
            try {
                if (GTA.Native.Function.Call<bool>("IS_INTERIOR_SCENE")) return true;
            } catch { }
            // 2) GET_ROOM_KEY_FROM_CHAR devuelve != 0 dentro de cualquier habitacion (incl. pisos francos).
            try {
                int roomKey = GTA.Native.Function.Call<int>("GET_ROOM_KEY_FROM_CHAR", Player.Character);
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
                            try {
                                // Dejar siempre margen en Player.Group para personajes de historia.
                                if (Player.Group.MemberCount < 5 && !Player.Group.isMember(g.Ped)) {
                                    Player.Group.AddMember(g.Ped, true);
                                }
                            } catch { }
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
                        ShowMessage(g.Contact.Name + " cede el asiento para tu acompanante.", 2500);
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
                    ShowMessage("Tus guardias ceden paso temporalmente para la mision/encuentro.", 3000);
                }
            }
        }

        private int GetXpForNextLevel(int level) {
            if (level >= maxLevel) return 0;
            return Math.Max(50, xpBasePerLevel * Math.Max(1, level));
        }

        private string GetGuardRankTitle(int level) {
            if (level >= 9) return "Leyenda";
            if (level >= 6) return "Experto";
            if (level >= 3) return "Veterano";
            return "Novato";
        }

        private string BuildLevelXpText(GuardContact c) {
            if (c == null) return "Lv.1 Novato";
            int lv = ClampInt(c.Level, 1, maxLevel);
            string rank = GetGuardRankTitle(lv);
            if (lv >= maxLevel) return "Lv." + lv + " " + rank + " (MAX)";
            int needed = GetXpForNextLevel(lv);
            return "Lv." + lv + " " + rank + " (" + Math.Max(0, c.XP) + "/" + needed + " XP)";
        }

        private int GetEffectiveSalary(GuardContact c) {
            if (c == null) return 0;
            int baseSal = Math.Max(0, c.Salary);
            if (enableLevels && salaryDiscountLevel5Pct > 0 && c.Level >= 5) {
                return Math.Max(0, (int)Math.Round(baseSal * (100 - salaryDiscountLevel5Pct) / 100.0));
            }
            return baseSal;
        }

        private void AwardGuardXp(GuardEntry g, int amount) {
            if (!enableLevels || g == null || g.Contact == null || amount <= 0) return;
            GuardContact c = g.Contact;
            if (c.Level < 1) c.Level = 1;
            if (c.Level >= maxLevel) {
                c.XP = 0;
                return;
            }

            c.XP = Math.Max(0, c.XP) + amount;
            bool leveledUp = false;
            int startLevel = c.Level;

            while (c.Level < maxLevel) {
                int needed = GetXpForNextLevel(c.Level);
                if (c.XP < needed) break;
                c.XP -= needed;
                c.Level++;
                leveledUp = true;

                c.MaxHealth = ClampInt(c.MaxHealth + levelBonusHealth, 130, 2000);
                c.Health = Math.Min(c.MaxHealth, Math.Max(105, c.Health) + levelBonusHealth);
                c.MaxArmor = ClampInt(c.MaxArmor + levelBonusArmor, 0, 100);
                c.Armor = Math.Min(c.MaxArmor, Math.Max(0, c.Armor) + levelBonusArmor);
                c.Accuracy = ClampInt(c.Accuracy + levelBonusAccuracy, 0, 100);

                if (Exists(g.Ped) && !g.Ped.isDead) {
                    try {
                        g.Ped.MaxHealth = c.MaxHealth;
                        if (g.Ped.Health > 100) {
                            g.Ped.Health = Math.Min(c.MaxHealth, g.Ped.Health + levelBonusHealth);
                        }
                        g.Ped.Armor = Math.Min(c.MaxArmor, Math.Max(0, g.Ped.Armor) + levelBonusArmor);
                        g.Ped.Accuracy = GetEffectiveAccuracy(c);
                    } catch { }
                }
            }

            if (c.Level >= maxLevel) {
                c.XP = 0;
            }

            if (leveledUp) {
                string discountNote = (startLevel < 5 && c.Level >= 5 && salaryDiscountLevel5Pct > 0)
                    ? (" | -" + salaryDiscountLevel5Pct + "% sueldo")
                    : "";
                ShowMessage(c.Name + " subio a Nivel " + c.Level + "! (+" + levelBonusHealth + " HP, +" + levelBonusAccuracy + " Prec, +" + levelBonusArmor + " Chal" + discountNote + ")", 4500);
                GuardBanter(g, "Lv." + c.Level + "! " + PickBanter(BanterLevelUpLines), "GENERIC_CHEER");
                AdjustGuardLoyalty(g, loyaltyDeltaLevelUp, false);
            }
        }

        private void PenalizeGuardXp(GuardContact c, int penalty) {
            if (!enableLevels || c == null || penalty <= 0) return;
            c.XP = Math.Max(0, c.XP - penalty);
        }

        private void UpdateGuardProgression(double deltaMs) {
            if (!enableLevels || activeGuards.Count == 0) {
                killScanElapsedMs = 0.0;
                return;
            }

            bool anyCombat = false;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;

                // XP pasiva minima por minuto de servicio activo
                if (xpPerMinuteService > 0) {
                    g.ServiceXpMs += deltaMs;
                    if (g.ServiceXpMs >= 60000.0) {
                        g.ServiceXpMs -= 60000.0;
                        AwardGuardXp(g, xpPerMinuteService);
                    }
                }

                // XP por combate activo (cada 15s en tiroteo o pelea melee real)
                bool inCombat = false;
                try { inCombat = g.Ped.isInCombat || g.Ped.isShooting || g.Ped.isInMeleeCombat || g.MeleeTaskAssigned; } catch { }
                if (inCombat) {
                    anyCombat = true;
                    if (xpPerCombatInterval > 0) {
                        g.CombatXpMs += deltaMs;
                        if (g.CombatXpMs >= 15000.0) {
                            g.CombatXpMs -= 15000.0;
                            AwardGuardXp(g, xpPerCombatInterval);
                        }
                    }
                }
            }

            // Deteccion ligera de bajas e incapacitaciones (tiroteo o melee) con cola de 4s tras terminar el combate.
            if (xpPerNearbyKill <= 0) return;
            bool playerCombat = false;
            try { playerCombat = Player.Character.isInCombat || Player.Character.isInMeleeCombat; } catch { }
            if (anyCombat || playerCombat) {
                recentCombatTailMs = 4000.0;
            } else if (recentCombatTailMs > 0.0) {
                recentCombatTailMs = Math.Max(0.0, recentCombatTailMs - deltaMs);
            } else {
                killScanElapsedMs = 0.0;
                return;
            }

            killScanElapsedMs += deltaMs;
            if (killScanElapsedMs < 1000.0) return;
            killScanElapsedMs = 0.0;

            try {
                Ped[] nearby = World.GetPeds(Player.Character.Position, 35.0f);
                if (nearby == null) return;
                for (int i = 0; i < nearby.Length; i++) {
                    Ped p = nearby[i];
                    if (!Exists(p) || p == Player.Character || IsGuardActive(p)) continue;
                    bool isDead = false;
                    bool isInjured = false;
                    try {
                        isDead = p.isDead;
                        if (!isDead) isInjured = p.isInjured;
                    } catch { }
                    if (!isDead && !isInjured) continue;

                    int handle = p.GetHashCode();
                    if (isDead && countedDeadPeds.Contains(handle)) continue;
                    if (isInjured && (countedKnockdownPeds.Contains(handle) || countedDeadPeds.Contains(handle))) continue;

                    // Atribucion exacta e independiente: comprobar primero que guardia le hizo dano o lo derribo en melee.
                    GuardEntry bestGuard = null;
                    float bestDist = 30.0f;
                    Vector3 deadPos = p.Position;
                    for (int gi = 0; gi < activeGuards.Count; gi++) {
                        GuardEntry g = activeGuards[gi];
                        if (!IsGuardAvailable(g)) continue;
                        bool damagedByGuard = false;
                        try {
                            damagedByGuard = GTA.Native.Function.Call<bool>("HAS_CHAR_BEEN_DAMAGED_BY_CHAR", p, g.Ped, false);
                        } catch { }
                        if (!damagedByGuard && g.MeleeTarget != null && IsSamePed(g.MeleeTarget, p)) {
                            damagedByGuard = true;
                        }
                        if (!damagedByGuard) continue;
                        float d = g.Ped.Position.DistanceTo(deadPos);
                        if (d < bestDist) {
                            bestDist = d;
                            bestGuard = g;
                        }
                    }

                    // Si ningun guardia figura directamente como atacante, verificar si es combatiente (ignorar civiles random muertos por Niko).
                    if (bestGuard == null) {
                        bool isCombatant = false;
                        try {
                            PedType pt = p.PedType;
                            if (pt == PedType.Cop || pt == PedType.AlbanianGang || pt == PedType.AngelsOfDeath || pt == PedType.TheLost
                                || pt == PedType.ItalianMafia || pt == PedType.RussianMob || pt == PedType.Gang_RussianGang
                                || pt == PedType.Gang_IrishGang || pt == PedType.Gang_Jamaican || pt == PedType.Gang_AfricanAmerican
                                || pt == PedType.Gang_Korean || pt == PedType.Gang_ChineseJapanese || pt == PedType.Gang_PuertoRican
                                || pt == PedType.Dealer || pt == PedType.Criminal) {
                                isCombatant = true;
                            } else if (p.Weapons.Current != Weapon.Unarmed) {
                                isCombatant = true;
                            }
                        } catch { }

                        bool damagedByPlayer = false;
                        try {
                            damagedByPlayer = GTA.Native.Function.Call<bool>("HAS_CHAR_BEEN_DAMAGED_BY_CHAR", p, Player.Character, false);
                        } catch { }

                        if (isCombatant && !damagedByPlayer) {
                            for (int gi = 0; gi < activeGuards.Count; gi++) {
                                GuardEntry g = activeGuards[gi];
                                if (!IsGuardAvailable(g)) continue;
                                bool gCombat = false;
                                try { gCombat = g.Ped.isInCombat || g.Ped.isShooting || g.Ped.isInMeleeCombat; } catch { }
                                if (!gCombat) continue;
                                float d = g.Ped.Position.DistanceTo(deadPos);
                                if (d < bestDist) {
                                    bestDist = d;
                                    bestGuard = g;
                                }
                            }
                        }
                    }

                    bool alreadyGotKnockdownXp = countedKnockdownPeds.Contains(handle);
                    if (isDead) {
                        countedDeadPeds.Add(handle);
                        if (countedDeadPeds.Count > 120) countedDeadPeds.RemoveRange(0, 60);
                    } else {
                        countedKnockdownPeds.Add(handle);
                        if (countedKnockdownPeds.Count > 120) countedKnockdownPeds.RemoveRange(0, 60);
                    }

                    if (bestGuard != null) {
                        if (isDead) {
                            bestGuard.Contact.Kills++;
                        } else {
                            bestGuard.Contact.Knockdowns++;
                        }
                        if (!alreadyGotKnockdownXp) {
                            AwardGuardXp(bestGuard, xpPerNearbyKill);
                        }
                        if (bestGuard.FloatingDialogueMs <= 0.0) {
                            bool meleeKill = !isDead || (combatStyle == CombatStyleMode.Melee) || bestGuard.MeleeWeaponHidden;
                            if (!meleeKill) {
                                try {
                                    if (!IsFirearmType(bestGuard.Ped.Weapons.CurrentType)) meleeKill = true;
                                } catch { }
                            }
                            string[] killPool = meleeKill ? BanterMeleeKillLines : BanterKillLines;
                            GuardBanter(bestGuard, PickBanter(killPool), "GENERIC_INSULT");
                        }
                    }
                }
            } catch { }
        }

        private void ApplyGroupFormation() {
            if (groupFormation < 0) return;
            try {
                Player.Group.Formation = groupFormation;
                Player.Group.FormationSpacing = Math.Max(0.5f, groupFormationSpacing);
            } catch { }
        }

        private string GetFormationLabel() {
            return groupFormation < 0 ? "Auto" : groupFormation.ToString();
        }

        private void CycleGroupFormation() {
            groupFormation++;
            if (groupFormation > 4) groupFormation = -1;
            ApplyGroupFormation();
            if (groupFormation >= 0) {
                for (int i = 0; i < activeGuards.Count; i++) ApplyTacticToGuard(activeGuards[i], currentTactic);
            }
            ShowMessage("Formacion de equipo: " + GetFormationLabel() + (groupFormation < 0 ? "" : " (espaciado " + groupFormationSpacing + ")"), 2200);
            PersistIniSetting("Equipo", "FormacionEquipo", groupFormation.ToString());
            BuildMenuEntries();
        }

        private void ToggleFireDiscipline() {
            fireDisciplineEnabled = !fireDisciplineEnabled;
            if (!fireDisciplineEnabled && fireDisciplineActive) UpdateFireDiscipline();
            ShowMessage("Disciplina de fuego: " + (fireDisciplineEnabled ? "ON" : "OFF"), 1800);
            PersistIniSetting("Equipo", "DisciplinaDeFuego", fireDisciplineEnabled ? "true" : "false");
            BuildMenuEntries();
        }

        private void ToggleBanter() {
            banterEnabled = !banterEnabled;
            ShowMessage("Comentarios de guardias: " + (banterEnabled ? "ON" : "OFF"), 1800);
            PersistIniSetting("Equipo", "BanterGuardias", banterEnabled ? "true" : "false");
            BuildMenuEntries();
        }

        private void TryUnbugPlayer() {
            try {
                // Cerrar menu y restaurar control primero.
                try { CloseMenu(); } catch { menuOpen = false; menuControlLocked = false; }
                try { Player.CanControlCharacter = true; } catch { }
                menuControlLocked = false;

                // Limpiar tareas/estado de movimiento del jugador (tecla manual de emergencia).
                try { Player.Character.Task.ClearAll(); } catch { }
                try { Player.Character.FreezePosition = false; } catch { }
                try { GTA.Native.Function.Call("SET_PLAYER_CONTROL", Player, true); } catch { }

                // Si quedo tirado fuera del coche, al menos recuperar control y animacion.
                try {
                    if (Exists(Player.Character) && !Player.Character.isDead) {
                        GTA.Native.Function.Call("CLEAR_CHAR_TASKS_IMMEDIATELY", Player.Character);
                    }
                } catch { }

                ShowMessage("Jugador reseteado (control restaurado).", 2000);
            } catch (Exception ex) {
                try { Player.CanControlCharacter = true; } catch { }
                ShowMessage("No se pudo desbugear: " + ex.Message, 3000);
            }
        }

        private void OpenMenu() {
            menuView = "main";
            menuSelectedIndex = 0;
            confirmPendingIndex = -1;
            RefreshMenuEntryInfo();
            menuOpen = true;
            SetMenuControlLock(true);
        }

        internal void CloseMenu() {
            menuOpen = false;
            menuView = "main";
            confirmPendingIndex = -1;
            SetMenuControlLock(false);
        }

        private void SetMenuControlLock(bool locked) {
            try {
                if (locked) {
                    if (!menuControlLocked) {
                        Player.CanControlCharacter = false;
                        menuControlLocked = true;
                    }
                } else {
                    if (menuControlLocked) {
                        Player.CanControlCharacter = true;
                        menuControlLocked = false;
                    }
                }
            } catch {
                menuControlLocked = locked;
            }
        }

        private void ToggleMenu() {
            if (menuOpen) {
                CloseMenu();
            } else {
                OpenMenu();
            }
        }

        private void MoveMenuSelection(int delta) {
            if (menuEntries.Count <= 0) return;
            int count = menuEntries.Count;
            menuSelectedIndex = (menuSelectedIndex + delta) % count;
            if (menuSelectedIndex < 0) menuSelectedIndex += count;
            confirmPendingIndex = -1;
        }

        private void ExecuteSelectedMenuEntry() {
            RefreshMenuEntryInfo();
            if (menuEntries.Count <= 0) return;
            if (menuSelectedIndex < 0 || menuSelectedIndex >= menuEntries.Count) menuSelectedIndex = 0;

            MenuEntry entry = menuEntries[menuSelectedIndex];
            if (entry == null || !entry.IsAction || entry.Execute == null) {
                return;
            }

            // Acciones delicadas: primer Enter pide confirmacion, segundo la ejecuta.
            if (entry.RequiresConfirm && confirmPendingIndex != menuSelectedIndex) {
                confirmPendingIndex = menuSelectedIndex;
                ShowMessage((entry.Label ?? "Accion") + ": pulsa Enter de nuevo para confirmar.", 2500);
                return;
            }
            confirmPendingIndex = -1;

            try {
                entry.Execute();
            } catch (Exception ex) {
                ShowMessage("Menu: error al ejecutar: " + ex.Message, 3000);
            }

            // Refrescar textos dinamicos tras la accion.
            RefreshMenuEntryInfo();
            if (menuSelectedIndex >= menuEntries.Count) menuSelectedIndex = Math.Max(0, menuEntries.Count - 1);
        }

        // Layout del menu (unidades de pantalla).
        private const float MenuPanelX = 0.10f;
        private const float MenuPanelY = 0.09f;
        private const float MenuPanelW = 0.80f;
        private const float MenuPanelH = 0.80f;
        private const float MenuPadX = 0.02f;
        private const float MenuTitleY = 0.018f;
        private const float MenuTitleH = 0.042f;
        private const float MenuStatusY = 0.062f;
        private const float MenuStatusH = 0.030f;
        private const float MenuHelpY = 0.092f;
        private const float MenuHelpH = 0.028f;
        private const float MenuListY = 0.132f;
        private const float MenuListW = 0.34f;
        private const float MenuRowH = 0.030f;
        private const int MenuMaxVisibleRows = 18;
        private const float MenuInfoGapX = 0.02f;
        private const float MenuInfoBottom = 0.185f;
        private const float MenuScrollH = 0.03f;

        // HUD de equipo (abajo-derecha).
        private const float HudPanelW = 0.31f;
        private const float HudRowH = 0.044f;
        private const float HudRowHWithXp = 0.058f;
        private const float HudMarginRight = 0.02f;
        private const float HudMarginBottom = 0.06f;
        private const int HudMaxGuards = 3;

        private GTA.Font menuTitleFont = null;
        private GTA.Font menuBodyFont = null;
        private GTA.Font menuHintFont = null;
        private GTA.Font menuInfoFont = null;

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
            if (guardDialogueFont == null) {
                guardDialogueFont = new GTA.Font(0.0175f, FontScaling.ScreenUnits);
                guardDialogueFont.Effect = FontEffect.Edge;
                guardDialogueFont.EffectSize = 1;
                guardDialogueFont.EffectColor = System.Drawing.Color.Black;
            }
        }

        private bool WorldToScreen(Vector3 worldPos, out float sx, out float sy, out float dist) {
            sx = 0.0f;
            sy = 0.0f;
            dist = 0.0f;
            try {
                Camera cam = Game.CurrentCamera;
                if (cam == null) return false;

                Vector3 camPos = cam.Position;
                Vector3 forward = cam.Direction;
                if (forward.Length() < 0.0001f) return false;
                forward.Normalize();

                Vector3 worldUp = new Vector3(0.0f, 0.0f, 1.0f);
                Vector3 right = Vector3.Cross(forward, worldUp);
                if (right.Length() < 0.0001f) return false;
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

                Vector3 rel = worldPos - camPos;
                float depth = Vector3.Dot(rel, forward);
                if (depth <= 0.15f) return false;

                float xCam = Vector3.Dot(rel, right);
                float yCam = Vector3.Dot(rel, up);

                float fovDeg = cam.FOV;
                if (fovDeg < 10.0f || fovDeg > 140.0f) fovDeg = 45.0f;
                float tanHalfV = (float)Math.Tan((fovDeg * (Math.PI / 180.0)) * 0.5);
                System.Drawing.Size res = Game.Resolution;
                float aspect = (res.Height > 0) ? ((float)res.Width / (float)res.Height) : (16.0f / 9.0f);
                float tanHalfH = tanHalfV * aspect;

                sx = 0.5f + (xCam / (depth * tanHalfH)) * 0.5f;
                sy = 0.5f - (yCam / (depth * tanHalfV)) * 0.5f;
                dist = depth;

                return sx >= -0.05f && sx <= 1.05f && sy >= -0.05f && sy <= 1.05f;
            } catch {
                return false;
            }
        }

        private void DrawGuardHud(GTA.GraphicsEventArgs e) {
            if (!showGuardHud || menuOpen || isCinematicActive) return;
            if (activeGuards.Count == 0) return;

            EnsureGuardHudFont();
            e.Graphics.Scaling = FontScaling.ScreenUnits;

            if (selectedGuardIndex >= activeGuards.Count) selectedGuardIndex = -1;
            float boxW = 0.34f;
            float lineH = 0.0132f;
            float dialogueLineH = 0.0185f;

            // Info y dialogos flotantes encima de cada companero (solo DrawText con borde, cero rectangulos = cero parpadeo).
            int guardCount = activeGuards.Count;
            for (int i = 0; i < guardCount; i++) {
                if (i >= activeGuards.Count) break;
                GuardEntry g = activeGuards[i];
                if (g == null || g.HudSpawnGraceMs > 0.0 || !Exists(g.Ped)) continue;
                bool dead = false;
                try { dead = g.Ped.isDead; } catch { dead = true; }
                if (dead) continue;

                // Usar Position + offset en Z en lugar de GetBonePosition desde PerFrameDrawing
                // para evitar crashes intermitentes en peds recien spawneados bajo DXVK.
                Vector3 headPos;
                try {
                    headPos = g.Ped.Position;
                    headPos.Z += 1.05f;
                } catch {
                    continue;
                }

                float sx, sy, dist;
                if (!WorldToScreen(headPos, out sx, out sy, out dist)) continue;
                if (dist > guardHudMaxDistance) continue;

                int hp = Math.Max(0, g.Contact.Health);
                int maxHp = Math.Max(1, g.Contact.MaxHealth);
                int armor = Math.Max(0, g.Contact.Armor);
                try { hp = Math.Max(0, g.Ped.Health); } catch { }
                try { armor = Math.Max(0, g.Ped.Armor); } catch { }

                string ammoText = enableLimitedAmmo ? (Math.Max(0, g.Contact.Ammo).ToString() + "/" + GetMaxAmmoForWeapon(g.Contact.PrimaryWeapon).ToString()) : "inf";
                bool wounded = IsGuardWounded(hp, maxHp);
                string status = g.Downed ? "CAIDO" : (wounded ? "HERIDO" : "OK");
                if (g.IndividualHold && !g.Downed) status += "/HOLD";
                if (g.DrivingToWaypoint) status += "/WP";

                int lv = ClampInt(g.Contact.Level, 1, maxLevel);
                string sel = (i == selectedGuardIndex) ? "> " : "";
                string lvTag = enableLevels ? (" Lv." + lv) : "";
                string line1 = sel + g.Contact.Name + lvTag + " (" + g.Contact.RoleName + ") [" + status + "]";
                string line2 = "HP " + hp + "/" + maxHp + "  CH " + armor + "/" + g.Contact.MaxArmor + "  Mun " + ammoText;
                string line3 = "";
                if (enableLevels) {
                    line3 = "XP " + ((lv >= maxLevel) ? "MAX" : (Math.Max(0, g.Contact.XP) + "/" + GetXpForNextLevel(lv)));
                }
                if (enableLoyalty) {
                    int loy = ClampInt(g.Contact.Loyalty, 0, 100);
                    string loyTag = "Leal " + loy + "%" + (loy >= loyaltyHighThreshold ? "*" : "");
                    line3 = (line3.Length > 0) ? (line3 + "  " + loyTag) : loyTag;
                }
                if (g.Contact.Kills > 0) {
                    string killTag = "Bajas " + g.Contact.Kills;
                    line3 = (line3.Length > 0) ? (line3 + "  " + killTag) : killTag;
                }
                if (g.Contact.Knockdowns > 0) {
                    string kdTag = "Derrib " + g.Contact.Knockdowns;
                    line3 = (line3.Length > 0) ? (line3 + "  " + kdTag) : kdTag;
                }
                bool hasLine3 = line3.Length > 0;

                bool hasDialogue = !string.IsNullOrEmpty(g.FloatingDialogue) && g.FloatingDialogueMs > 0.0;
                int infoLines = 2 + (hasLine3 ? 1 : 0);
                float totalH = (infoLines * lineH) + (hasDialogue ? dialogueLineH : 0.0f);
                float topY = sy - totalH;
                float leftX = sx - (boxW * 0.5f);

                System.Drawing.Color headerColor = System.Drawing.Color.FromArgb(255, 110, 240, 110);
                if (g.Downed) headerColor = System.Drawing.Color.FromArgb(255, 255, 90, 80);
                else if (wounded) headerColor = System.Drawing.Color.FromArgb(255, 255, 220, 90);
                if (i == selectedGuardIndex && !g.Downed) headerColor = System.Drawing.Color.FromArgb(255, 110, 225, 255);

                float curY = topY;
                if (hasDialogue) {
                    e.Graphics.DrawText("\"" + g.FloatingDialogue + "\"", new System.Drawing.RectangleF(leftX, curY, boxW, dialogueLineH + 0.004f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(255, 255, 240, 120), guardDialogueFont);
                    curY += dialogueLineH;
                }
                e.Graphics.DrawText(line1, new System.Drawing.RectangleF(leftX, curY, boxW, lineH + 0.003f), TextAlignment.Center | TextAlignment.Top, headerColor, guardHudFont);
                curY += lineH;
                e.Graphics.DrawText(line2, new System.Drawing.RectangleF(leftX, curY, boxW, lineH + 0.003f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.White, guardHudFont);
                curY += lineH;
                if (hasLine3) {
                    System.Drawing.Color line3Color = System.Drawing.Color.FromArgb(255, 165, 215, 255);
                    if (enableLoyalty && g.Contact.Loyalty < loyaltyLowThreshold) line3Color = System.Drawing.Color.FromArgb(255, 255, 150, 120);
                    e.Graphics.DrawText(line3, new System.Drawing.RectangleF(leftX, curY, boxW, lineH + 0.003f), TextAlignment.Center | TextAlignment.Top, line3Color, guardHudFont);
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
            string packName = "-";
            if (weaponPacks.Count > 0 && selectedWeaponPack >= 0 && selectedWeaponPack < weaponPacks.Count) {
                packName = weaponPacks[selectedWeaponPack].Label;
            }
            string money = "0";
            try { money = Player.Money.ToString(); } catch { }
            string selName = "-";
            GuardEntry sel = GetSelectedGuard();
            if (sel != null) selName = sel.Contact.Name;
            return "$" + money + " | Activos " + activeGuards.Count + "/" + maxGuards + " | Reserva " + reserveCount + " (Incap " + incapCount + ") | Tactica " + GetTacticLabel(currentTactic) + " | Sel " + selName + " | Kits " + kits;
        }

        private void OnPerFrameDrawing(object sender, GTA.GraphicsEventArgs e) {
            try {
                if (!Player.isPlaying || !Exists(Player.Character)) return;
                DrawGuardHud(e);

                if (!menuOpen) return;
                if (menuEntries.Count <= 0) return;
                if (menuSelectedIndex < 0 || menuSelectedIndex >= menuEntries.Count) menuSelectedIndex = 0;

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
                if (menuView == "agenda") title = "PAID BODYGUARDS - AGENDA";
                else if (menuView == "contratar") title = "PAID BODYGUARDS - RECLUTAR Y CONTRATAR";
                else if (menuView == "suministros") title = "PAID BODYGUARDS - SUMINISTROS";
                else if (menuView == "acciones") title = "PAID BODYGUARDS - ORDENES Y COMBATE";
                else if (menuView == "vehiculos") title = "PAID BODYGUARDS - VEHICULOS";
                else if (menuView == "ajustes") title = "PAID BODYGUARDS - AJUSTES DEL MOD";
                else if (menuView == "info") title = "PAID BODYGUARDS - INFO Y CONTROLES";
                else if (menuView == "caidos") title = "PAID BODYGUARDS - CAIDOS EN COMBATE";
                else if (menuView == "equipo") title = "PAID BODYGUARDS - EQUIPO";
                else if (menuView == "guard_actions") {
                    title = "PAID BODYGUARDS - ORDEN INDIVIDUAL";
                    try {
                        if (menuSelectedGuardIndex >= 0 && menuSelectedGuardIndex < activeGuards.Count) {
                            title += " > " + activeGuards[menuSelectedGuardIndex].Contact.Name;
                        }
                    } catch { }
                }
                else if (menuView == "arsenal") title = "PAID BODYGUARDS - ARSENAL";
                else if (menuView == "controles") title = "PAID BODYGUARDS - CONTROLES";
                else if (menuView == "estado") title = "PAID BODYGUARDS - RESUMEN";
                e.Graphics.DrawText(title, new System.Drawing.RectangleF(innerX, panelY + MenuTitleY, innerW, MenuTitleH), TextAlignment.Left | TextAlignment.VerticalCenter, menuTitleFont);

                string status = BuildMenuStatusLine();
                e.Graphics.DrawText(status, new System.Drawing.RectangleF(innerX, panelY + MenuStatusY, innerW, MenuStatusH), TextAlignment.Left | TextAlignment.VerticalCenter, menuHintFont);

                string help = "Arriba/Abajo mover (1-9 salta)  |  Enter seleccionar  |  Esc/Back volver  |  F10 cerrar";
                if (menuView == "agenda") help = "Arriba/Abajo mover  |  Enter llamar  |  Supr borrar  |  Esc/Back volver  |  F10 cerrar";
                else if (menuView == "caidos") help = "Arriba/Abajo mover  |  Supr borrar registro  |  Esc/Back volver  |  F10 cerrar";
                e.Graphics.DrawText(help, new System.Drawing.RectangleF(innerX, panelY + MenuHelpY, innerW, MenuHelpH), TextAlignment.Left | TextAlignment.VerticalCenter, menuHintFont);

                float listX = innerX;
                float listY = panelY + MenuListY;
                float listW = MenuListW;
                float rowH = MenuRowH;
                int maxVisible = MenuMaxVisibleRows;
                int total = menuEntries.Count;
                if (total < maxVisible) maxVisible = total;

                int start = 0;
                if (total > maxVisible) {
                    start = menuSelectedIndex - (maxVisible / 2);
                    int maxStart = total - maxVisible;
                    if (start < 0) start = 0;
                    if (start > maxStart) start = maxStart;
                }

                for (int i = 0; i < maxVisible; i++) {
                    int idx = start + i;
                    if (idx < 0 || idx >= total) break;
                    MenuEntry entry = menuEntries[idx];
                    bool selected = (idx == menuSelectedIndex);
                    System.Drawing.RectangleF row = new System.Drawing.RectangleF(listX, listY + (i * rowH), listW, rowH);
                    string prefix = selected ? "> " : "  ";
                    string label = prefix + TruncateMenuText(entry.Label ?? "", 34);
                    System.Drawing.Color color = entry.LabelColor;
                    if (selected && entry.RequiresConfirm && confirmPendingIndex == idx) {
                        color = System.Drawing.Color.Orange;
                        label = prefix + "CONFIRMAR: " + TruncateMenuText(entry.Label ?? "", 24);
                    }
                    e.Graphics.DrawText(label, row, TextAlignment.Left | TextAlignment.VerticalCenter, color, menuBodyFont);
                }

                float infoX = listX + listW + MenuInfoGapX;
                float infoY = listY;
                float infoW = innerW - listW - MenuInfoGapX;
                float infoH = panelH - MenuInfoBottom;

                MenuEntry selectedEntry = menuEntries[menuSelectedIndex];
                string header = (selectedEntry.Label ?? "") + "  [" + (menuSelectedIndex + 1) + "/" + total + "]";
                string infoText = header + "\n\n" + (selectedEntry.Info ?? "");
                if (selectedEntry.IsAction) infoText += "\n\nEnter: ejecutar";
                if (selectedEntry.RequiresConfirm) {
                    infoText += (confirmPendingIndex == menuSelectedIndex) ? "\n\nEnter de nuevo para CONFIRMAR (Esc cancela)." : "\n\nRequiere confirmacion.";
                }
                e.Graphics.DrawText(infoText, new System.Drawing.RectangleF(infoX, infoY, infoW, infoH), TextAlignment.Left | TextAlignment.Top, menuInfoFont);

                if (total > maxVisible) {
                    string scrollText = "Mostrando " + (start + 1) + "-" + (start + maxVisible) + " de " + total;
                    e.Graphics.DrawText(scrollText, new System.Drawing.RectangleF(listX, panelY + panelH - 0.04f, listW, MenuScrollH), TextAlignment.Left | TextAlignment.VerticalCenter, menuHintFont);
                }
            } catch {
                // No romper el render del juego por un error de dibujo del menu.
            }
        }

        internal void RefreshMenuEntryInfo() {
            // Recalcula textos dinamicos (Equipo/Agenda/Estado, etc.).
            BuildMenuEntries();
        }

        private void BuildMenuEntries() {
            menuEntries.Clear();
            if (menuView == "agenda") {
                BuildAgendaMenuEntries();
            } else if (menuView == "contratar") {
                BuildContratarMenuEntries();
            } else if (menuView == "suministros") {
                BuildSuministrosMenuEntries();
            } else if (menuView == "acciones") {
                BuildAccionesMenuEntries();
            } else if (menuView == "vehiculos") {
                BuildVehiculosMenuEntries();
            } else if (menuView == "ajustes") {
                BuildAjustesMenuEntries();
            } else if (menuView == "info") {
                BuildInfoMenuEntries();
            } else if (menuView == "caidos") {
                BuildCaidosMenuEntries();
            } else if (menuView == "equipo") {
                BuildEquipoMenuEntries();
            } else if (menuView == "guard_actions") {
                BuildGuardActionsMenuEntries();
            } else if (menuView == "arsenal") {
                BuildArsenalMenuEntries();
            } else if (menuView == "controles") {
                BuildControlesMenuEntries();
            } else if (menuView == "estado") {
                BuildEstadoMenuEntries();
            } else {
                BuildMainMenuEntries();
            }

            if (menuSelectedIndex >= menuEntries.Count) menuSelectedIndex = Math.Max(0, menuEntries.Count - 1);
            if (menuSelectedIndex < 0) menuSelectedIndex = 0;
        }

        private void NavigateMenuTo(string view) {
            menuView = view;
            menuSelectedIndex = 0;
            confirmPendingIndex = -1;
            BuildMenuEntries();
        }

        private void AddMenuNavEntry(string label, string info, string view) {
            AddMenuEntry(label, info, true, () => NavigateMenuTo(view));
        }

        private void AddMenuEntry(string label, string info, bool isAction, Action execute) {
            AddMenuEntry(label, info, isAction, execute, System.Drawing.Color.White, false);
        }

        private void AddMenuEntry(string label, string info, bool isAction, Action execute, System.Drawing.Color color) {
            AddMenuEntry(label, info, isAction, execute, color, false);
        }

        private void AddMenuEntry(string label, string info, bool isAction, Action execute, System.Drawing.Color color, bool requiresConfirm) {
            MenuEntry e = new MenuEntry();
            e.Label = label;
            e.Info = info;
            e.IsAction = isAction;
            e.Execute = execute;
            e.LabelColor = color;
            e.RequiresConfirm = requiresConfirm;
            menuEntries.Add(e);
        }

        private void BuildMainMenuEntries() {
            int reserveCount = GetReserveContacts().Count;
            int incapCount = 0;
            List<GuardContact> res = GetReserveContacts();
            for (int i = 0; i < res.Count; i++) { if (IsIncapacitated(res[i])) incapCount++; }
            string equipoLabel = "Equipo (" + activeGuards.Count + "/" + maxGuards + ")";
            string agendaLabel = "Agenda (" + reserveCount + ")";
            string packLabel = (weaponPacks.Count > 0 && selectedWeaponPack >= 0 && selectedWeaponPack < weaponPacks.Count) ? weaponPacks[selectedWeaponPack].Label : "-";

            AddMenuEntry(equipoLabel, "Guardias activos, stats, arsenal y ordenes individuales.", true, () => NavigateMenuTo("equipo"));
            AddMenuEntry(agendaLabel, "Contactos en reserva (Enter llamar, Supr borrar). Incapacitados: " + incapCount + ".", true, () => NavigateMenuTo("agenda"));
            AddMenuEntry("Reclutar y Contratar", "Reclutar peatones apuntados o contratar Tropa, Medico, Pesado, Francotirador o Elite.", true, () => NavigateMenuTo("contratar"));
            AddMenuEntry("Ordenes y Combate", "Tactica global, estilo de combate, formacion, curacion, estabilizar, reagrupar y despedir.", true, () => NavigateMenuTo("acciones"));
            AddMenuEntry("Vehiculos", "Asientos, poner conductor, retomar volante y conducir al waypoint.", true, () => NavigateMenuTo("vehiculos"));
            AddMenuEntry("Suministros", "Armamento, ceder/comprar municion y botiquines. Paquete actual: " + packLabel + ".", true, () => NavigateMenuTo("suministros"));
            AddMenuEntry("Ajustes del mod", "HUD, disciplina de fuego, comentarios, auto-reagrupe, economia de misiones y desbugear.", true, () => NavigateMenuTo("ajustes"));
            AddMenuEntry("Info y Controles", "Resumen del equipo, registro de caidos en combate (" + fallenRoster.Count + ") y teclas rapidas.", true, () => NavigateMenuTo("info"));
            AddMenuEntry("Cerrar", "Cerrar el menu (F10 / Esc).", true, CloseMenu);
        }

        private void BuildAgendaMenuEntries() {
            List<GuardContact> res = GetReserveContacts();
            AddMenuEntry("< Volver", "Volver al menu principal (Esc/Backspace).", true, () => NavigateMenuTo("main"));

            if (res.Count == 0) {
                AddMenuEntry("(Agenda vacia)", "No hay contactos en reserva. Los guardias despedidos/sobrevivientes aparecen aqui.", false, null);
                return;
            }

            for (int i = 0; i < res.Count; i++) {
                GuardContact c = res[i];
                int idx = i;
                string armas = BuildContactWeaponsText(c);
                string kitText = CanDoMedical(c) ? (" | Kits " + c.Medkits + "/" + c.MaxMedkits) : "";
                bool incap = IsIncapacitated(c);
                string remaining = incap ? FormatRemaining(GetIncapacitatedRemaining(c)) : "";
                string lvTag = enableLevels ? (" Lv." + ClampInt(c.Level, 1, maxLevel)) : "";
                string loyInfo = enableLoyalty ? ("\nLealtad: " + ClampInt(c.Loyalty, 0, 100) + "% (" + GetLoyaltyLabel(c.Loyalty) + ")") : "";
                string lvInfo = enableLevels ? ("\nNivel: " + BuildLevelXpText(c) + " | Prec: " + GetEffectiveAccuracy(c) + "%") : ("\nPrec: " + GetEffectiveAccuracy(c) + "%");
                string label = (idx + 1) + ". " + c.Name + lvTag + " (" + c.RoleName + ")" + (incap ? " [INCAP " + remaining + "]" : " [$" + costRecall + "]");
                string info = (incap
                    ? "Estado: INCAPACITADO\nDisponible en: " + remaining + "\nNo se puede llamar hasta recuperarse.\nSupr: eliminar contacto.\nEsc/Backspace: volver.\n\n"
                    : "Enter: llamar (costo $" + costRecall + ").\nSupr: eliminar contacto.\nEsc/Backspace: volver.\n\n")
                    + c.Name + " (" + c.RoleName + ")" + lvInfo + loyInfo
                    + "\nHP " + c.Health + "/" + c.MaxHealth
                    + " | Chal " + c.Armor + "/" + c.MaxArmor
                    + kitText
                    + "\nArma: " + armas
                    + "\nMunicion: " + (enableLimitedAmmo ? (c.Ammo + "/" + GetMaxAmmoForWeapon(c.PrimaryWeapon)) : "inf")
                    + "\nSueldo: $" + GetEffectiveSalary(c)
                    + "\nHistorial: Bajas " + c.Kills + " | Derribados " + c.Knockdowns + " | Curas " + c.HealsDone + " | Caidas " + c.TimesDowned;
                AddMenuEntry(label, info, true, () => { CallReserveContactByIndex(idx); }, incap ? System.Drawing.Color.FromArgb(255, 255, 110, 110) : System.Drawing.Color.White);
            }
        }

        private void BuildContratarMenuEntries() {
            AddMenuEntry("< Volver", "Volver al menu principal.", true, () => NavigateMenuTo("main"));
            AddMenuEntry("Reclutar peaton apuntado", "Recluta al peaton al que apuntas (o el mas cercano valido). Tecla rapida: " + keyRecruit + ".", true, () => { CloseMenu(); TryRecruitFromMenu(); }, System.Drawing.Color.FromArgb(255, 190, 235, 255));
            AddMenuEntry("Contratar Tropa ($" + costHireTroop + ")", "Guardia estandar.\nHP " + healthTroop + " | Chal " + armorTroop + " | Prec " + accuracyTroop + "% | Sueldo $" + salaryTroop + "\nArmas: " + GetShortWeaponName(weaponTroop1) + " + " + GetShortWeaponName(weaponTroop2), true, () => TryHireGuardCore(GuardTier.Troop), System.Drawing.Color.White, true);
            AddMenuEntry("Contratar Medico Combate ($" + costHireCombatMedic + ")", "Sanitario armado con " + (initialMedkits + 1) + " botiquines. Cura y estabiliza al equipo.\nHP " + healthCombatMedic + " | Chal " + armorCombatMedic + " | Prec " + accuracyCombatMedic + "% | Sueldo $" + salaryCombatMedic + "\nArmas: " + GetShortWeaponName(weaponCombatMedic1) + " + " + GetShortWeaponName(weaponCombatMedic2), true, () => TryHireGuardCore(GuardTier.CombatMedic), System.Drawing.Color.FromArgb(255, 130, 240, 150), true);
            AddMenuEntry("Contratar Pesado ($" + costHireHeavy + ")", "Especialista tanque con casco y escopeta de combate.\nHP " + healthHeavy + " | Chal " + armorHeavy + " | Prec " + accuracyHeavy + "% | Sueldo $" + salaryHeavy + "\nArmas: " + GetShortWeaponName(weaponHeavy1) + " + " + GetShortWeaponName(weaponHeavy2), true, () => TryHireGuardCore(GuardTier.Heavy), System.Drawing.Color.FromArgb(255, 255, 210, 120), true);
            AddMenuEntry("Contratar Francotirador ($" + costHireSniper + ")", "Tirador de precision maxima para cobertura.\nHP " + healthSniper + " | Chal " + armorSniper + " | Prec " + accuracySniper + "% | Sueldo $" + salarySniper + "\nArmas: " + GetShortWeaponName(weaponSniper1) + " + " + GetShortWeaponName(weaponSniper2), true, () => TryHireGuardCore(GuardTier.Sniper), System.Drawing.Color.FromArgb(255, 140, 210, 255), true);
            AddMenuEntry("Contratar Elite ($" + costHireElite + ")", "Operador elite completo (tambien cura/reanima).\nHP " + healthElite + " | Chal " + armorElite + " | Prec " + accuracyElite + "% | Sueldo $" + salaryElite + "\nArmas: " + GetShortWeaponName(weaponElite1) + " + " + GetShortWeaponName(weaponElite2), true, () => TryHireGuardCore(GuardTier.Elite), System.Drawing.Color.FromArgb(255, 255, 190, 255), true);
        }

        private void BuildSuministrosMenuEntries() {
            AddMenuEntry("< Volver", "Volver al menu principal.", true, () => NavigateMenuTo("main"));

            string packName = "-";
            int packCost = 0;
            if (weaponPacks.Count > 0 && selectedWeaponPack >= 0 && selectedWeaponPack < weaponPacks.Count) {
                packName = weaponPacks[selectedWeaponPack].Label;
                packCost = weaponPacks[selectedWeaponPack].CostPerGuard;
            }
            int totalPackCost = packCost * activeGuards.Count;
            int totalAmmoCost = GetTotalAmmoPackCost();
            int missingKits = CountMissingMedkits();
            int totalKitCost = missingKits * costMedkitRefill;

            AddMenuEntry("Elegir armamento: " + packName, "Cicla el paquete de armamento ($" + packCost + " c/u). Tecla rapida: " + keyCycleWeapon + ".", true, () => { CycleWeaponPack(); BuildMenuEntries(); });
            AddMenuEntry("Comprar armamento ($" + totalPackCost + ")", "Compra y equipa '" + packName + "' a todo el equipo ($" + packCost + " x " + activeGuards.Count + "). Tecla: " + keyBuyWeapon + ".", true, TryBuySelectedWeaponPack, System.Drawing.Color.White, true);
            AddMenuEntry("Ceder municion de mi arma", "Cede balas de tu arma actual al guardia seleccionado o cercano que la use. Tecla: " + keyShareAmmo + ".", true, () => { CloseMenu(); TryShareAmmo(); });
            AddMenuEntry("Comprar municion ($" + totalAmmoCost + ")", "Repone municion al equipo (precio por arma, estilo Ammu-Nation). Necesitan: " + CountGuardsNeedingAmmo() + ". Tecla: " + keyBuyAmmo + ".", true, TryBuyAmmo, System.Drawing.Color.White, true);
            AddMenuEntry("Recargar botiquines ($" + totalKitCost + ")", "Recarga botiquines de medicos/elites. Faltan: " + missingKits + ".", true, TryRefillMedkits, System.Drawing.Color.White, true);
        }

        private void BuildAccionesMenuEntries() {
            AddMenuEntry("< Volver", "Volver al menu principal.", true, () => NavigateMenuTo("main"));
            AddMenuEntry("Tactica global: " + GetTacticLabel(currentTactic), "Cicla tactica (Seguir / Defender / Agresivo / Pasivo). Tecla rapida: " + keyTactic + ".", true, () => { CycleTactic(); BuildMenuEntries(); });
            AddMenuEntry("Estilo de combate: " + GetCombatStyleLabel(combatStyle), "Cicla el estilo de pelea del equipo: Ambos / A distancia / Melee. Tecla rapida: " + keyCombatStyle + ".", true, () => { CycleCombatStyle(); BuildMenuEntries(); });
            AddMenuEntry("Formacion equipo: " + GetFormationLabel(), "Cicla la formacion nativa del grupo (Auto / 0-4). Aplica a la tactica Seguir.", true, CycleGroupFormation);
            AddMenuEntry("Reagrupar equipo (desatascar)", "Trae a todos los guardias activos cerca de ti (o los sube a tu coche si hay espacio). Util si se quedan trabados.", true, () => { CloseMenu(); RegroupGuards(-1); });
            AddMenuEntry("Pedir curacion (medico/elite)", "Solicita curacion medica a distancia. Tecla rapida: " + keyMedicHeal + ".", true, () => TryStartMedicHeal(false));
            AddMenuEntry("Curar equipo", "Un medico o elite cura a alguien (tu o guardia mas herido). Tecla rapida: " + keyHeal + ".", true, TryHealSquad);
            AddMenuEntry("Estabilizar guardia caido", "Estabiliza al guardia caido cercano para que no muera (incapacitado 15 min). Tecla rapida: " + keyRevive + ".", true, TryPlayerRevive);
            AddMenuEntry("Despedir seleccionado", "Despide al guardaespaldas seleccionado/cercano (vuelve a la agenda). Tecla: " + keyDismiss + ".", true, DismissClosestGuard, System.Drawing.Color.FromArgb(255, 255, 160, 120), true);
            AddMenuEntry("Despedir todos", "Despide a todos los guardaespaldas activos (vuelven a la agenda).", true, DismissAllGuards, System.Drawing.Color.FromArgb(255, 255, 160, 120), true);
        }

        private void BuildVehiculosMenuEntries() {
            AddMenuEntry("< Volver", "Volver al menu principal.", true, () => NavigateMenuTo("main"));
            AddMenuEntry("Cambiar asiento", "Mueve al guardia seleccionado (o uno del coche) al siguiente asiento libre. Tecla: " + keyChangeSeat + ".", true, () => { CloseMenu(); TryChangeSeat(); });
            AddMenuEntry("Poner guardia como conductor", "Intercambia asientos y pone al guardia seleccionado al volante. Tecla: " + keyMakeDriver + ".", true, () => { CloseMenu(); TryMakeDriverHotkey(); });
            AddMenuEntry("Tomar el volante", "Vuelves al asiento de conductor y el guardia pasa a pasajero. Tecla: " + keyTakeWheel + ".", true, () => { CloseMenu(); TryTakeWheelHotkey(); });
            AddMenuEntry("Conducir al waypoint", "El guardia conductor conduce al punto marcado en el mapa. Tecla: " + keyDriveWaypoint + ".", true, () => { CloseMenu(); TryDriveSelectedToWaypoint(); });
            AddMenuEntry("Velocidad conduccion: " + (fastDrivingMode ? "Rapida" : "Normal"), "Alterna entre conduccion normal (respeta trafico) y rapida (estilo taxi apurado). Tecla: " + keyDriveSpeed + ".", true, () => { ToggleDrivingSpeed(); BuildMenuEntries(); });
            AddMenuEntry("Cancelar conduccion", "Detiene la conduccion al waypoint del guardia seleccionado.", true, () => { CancelSelectedGuardDriving(true); BuildMenuEntries(); });
        }

        private void BuildAjustesMenuEntries() {
            AddMenuEntry("< Volver", "Volver al menu principal.", true, () => NavigateMenuTo("main"));
            AddMenuEntry("HUD sobre companeros: " + (showGuardHud ? "ON" : "OFF"), "Muestra u oculta la info y dialogos flotantes encima de cada guardia. Tecla: " + keyToggleHud + ".", true, () => { ToggleGuardHud(); BuildMenuEntries(); });
            AddMenuEntry("Disciplina de fuego: " + (fireDisciplineEnabled ? "ON" : "OFF"), "Si apuntas a un civil desarmado, los guardias contienen el fuego.", true, ToggleFireDiscipline);
            AddMenuEntry("Comentarios y dialogos: " + (banterEnabled ? "ON" : "OFF"), "Frases flotantes y voces al combatir, curarse, patrullar o cobrar.", true, ToggleBanter);
            AddMenuEntry("Auto-reagrupar rezagados: " + (enableAutoRegroup ? "ON" : "OFF"), "Si un guardia queda a mas de " + (int)autoRegroupDistance + "m (fuera de HOLD, cinematicas e interiores), se reagrupa solo.", true, ToggleAutoRegroup);
            AddMenuEntry("Economia misiones (progresiva): " + (enableMissionEconomy ? "ON" : "OFF"), "Tramos progresivos: 0% hasta $" + economyFreeTierMax + " | -" + economyMidTierCutPct + "% hasta $" + economyMidTierMax + " | -" + economyHighTierCutPct + "% hasta $" + economyHighTierMax + " | -" + economyTopTierCutPct + "% mas de $" + economyHighTierMax + " (+" + economyLoyaltyBonus + " lealtad al equipo activo). Apagado por defecto.", true, ToggleMissionEconomy);
            AddMenuEntry("Desbugear jugador (emergencia)", "Restaura control del jugador y limpia tareas si quedaste trabado. Tecla: " + keyUnbug + ".", true, TryUnbugPlayer, System.Drawing.Color.FromArgb(255, 255, 210, 120));
        }

        private void BuildInfoMenuEntries() {
            AddMenuEntry("< Volver", "Volver al menu principal.", true, () => NavigateMenuTo("main"));
            AddMenuEntry("Resumen del equipo", "Estado general: dinero, activos, reserva, sueldos y armas.", true, () => NavigateMenuTo("estado"));
            AddMenuEntry("Caidos en combate (" + fallenRoster.Count + ")", "Memorial de companeros fallecidos con sus estadisticas finales (se guarda con tu partida).", true, () => NavigateMenuTo("caidos"), System.Drawing.Color.FromArgb(255, 255, 160, 150));
            AddMenuEntry("Controles y teclas rapidas", "Lista completa de todas las teclas configuradas en PaidBodyguards.ini.", true, () => NavigateMenuTo("controles"));
        }

        private void BuildCaidosMenuEntries() {
            AddMenuEntry("< Volver", "Volver a Info y Controles.", true, () => NavigateMenuTo("info"));
            if (fallenRoster.Count == 0) {
                AddMenuEntry("(Sin caidos registrados)", "Aun no ha muerto ningun companero en servicio.", false, null);
                return;
            }
            for (int i = 0; i < fallenRoster.Count; i++) {
                FallenGuardRecord f = fallenRoster[i];
                int lv = ClampInt(f.Level, 1, maxLevel);
                string rank = GetGuardRankTitle(lv);
                string label = (i + 1) + ". " + f.Name + " Lv." + lv + " (" + f.RoleName + ") | Bajas " + f.Kills;
                string dateLine = string.IsNullOrEmpty(f.FallenDate) ? "" : ("\nFecha: " + f.FallenDate);
                string info = f.Name + " (" + f.RoleName + ") - CAIDO EN COMBATE" + dateLine
                    + "\nNivel final: Lv." + lv + " " + rank + " (" + f.XP + " XP)"
                    + "\nStats finales: HP Max " + f.MaxHealth + " | Chal " + f.MaxArmor + " | Prec " + f.Accuracy + "% | Leal " + f.Loyalty + "%"
                    + "\nHistorial: Bajas " + f.Kills + " | Derribados " + f.Knockdowns + " | Curas " + f.HealsDone + " | Veces caido " + f.TimesDowned
                    + "\nArmamento: " + f.WeaponsSummary
                    + "\n\nSupr: borrar este registro (se persiste al guardar partida).";
                AddMenuEntry(label, info, false, null, System.Drawing.Color.FromArgb(255, 225, 155, 150));
            }
        }

        private void DeleteSelectedFallenRecord() {
            int idx = menuSelectedIndex - 1;
            if (idx < 0 || idx >= fallenRoster.Count) {
                ShowMessage("Selecciona un registro para borrarlo.", 2000);
                return;
            }
            string name = fallenRoster[idx].Name;
            fallenRoster.RemoveAt(idx);
            ShowMessage("Registro de " + name + " eliminado (se guardara al guardar partida).", 2500);
            BuildMenuEntries();
            if (menuSelectedIndex >= menuEntries.Count) menuSelectedIndex = Math.Max(0, menuEntries.Count - 1);
        }

        private void RecordFallenGuard(GuardContact c) {
            if (!enablePersistence || c == null) return;
            FallenGuardRecord rec = new FallenGuardRecord();
            rec.Name = string.IsNullOrEmpty(c.Name) ? "Contacto" : c.Name;
            rec.RoleName = string.IsNullOrEmpty(c.RoleName) ? "Civil" : c.RoleName;
            rec.Tier = c.Tier;
            rec.Level = ClampInt(c.Level, 1, maxLevel);
            rec.XP = Math.Max(0, c.XP);
            rec.MaxHealth = Math.Max(100, c.MaxHealth);
            rec.MaxArmor = Math.Max(0, c.MaxArmor);
            rec.Accuracy = ClampInt(GetEffectiveAccuracy(c), 0, 100);
            rec.Loyalty = ClampInt(c.Loyalty, 0, 100);
            rec.Kills = Math.Max(0, c.Kills);
            rec.Knockdowns = Math.Max(0, c.Knockdowns);
            rec.HealsDone = Math.Max(0, c.HealsDone);
            rec.TimesDowned = Math.Max(0, c.TimesDowned);
            rec.WeaponsSummary = BuildContactWeaponsText(c);
            rec.FallenDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            fallenRoster.Insert(0, rec);
            if (fallenRoster.Count > 50) {
                fallenRoster.RemoveRange(50, fallenRoster.Count - 50);
            }
        }

        private void BuildEquipoMenuEntries() {
            AddMenuEntry("< Volver", "Volver al menu principal.", true, () => NavigateMenuTo("main"));
            CleanupGuards();
            if (activeGuards.Count == 0) {
                AddMenuEntry("(Sin guardaespaldas activos)", "No hay guardias activos. Recluta o llama desde la agenda.", false, null);
                return;
            }

            bool anyOverride = false;
            for (int i = 0; i < activeGuards.Count; i++) { if (activeGuards[i].IndividualHold) { anyOverride = true; break; } }
            if (anyOverride) {
                AddMenuEntry("Quitar overrides individuales", "Devuelve a todos los guardias a la tactica global actual.", true, () => {
                    for (int i = 0; i < activeGuards.Count; i++) { activeGuards[i].IndividualHold = false; ApplyTacticToGuard(activeGuards[i], currentTactic); }
                    ShowMessage("Overrides individuales quitados.", 2000);
                    BuildMenuEntries();
                });
            }

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                int idx = i;
                string label = (i + 1) + ". " + BuildGuardShortLabel(g);
                string info = BuildGuardDetailInfo(g) + "\n\nEnter: ver ordenes individuales para este guardia.";
                AddMenuEntry(label, info, true, () => { menuSelectedGuardIndex = idx; NavigateMenuTo("guard_actions"); }, GetGuardStateColor(g));
            }
        }

        private void BuildGuardActionsMenuEntries() {
            AddMenuEntry("< Volver", "Volver a la lista del equipo.", true, () => { menuView = "equipo"; menuSelectedIndex = Math.Max(0, menuSelectedGuardIndex); BuildMenuEntries(); });
            CleanupGuards();
            if (menuSelectedGuardIndex < 0 || menuSelectedGuardIndex >= activeGuards.Count) {
                AddMenuEntry("(Guardia no disponible)", "Ese guardia ya no esta activo.", false, null);
                return;
            }
            GuardEntry g = activeGuards[menuSelectedGuardIndex];
            AddMenuEntry("Info: " + BuildGuardShortLabel(g), BuildGuardDetailInfo(g), false, null);
            AddMenuEntry("Arsenal: " + BuildArsenalSummary(g.Contact), "Armas del guardia. Enter para dar, comprar o recuperar armas.", true, () => NavigateMenuTo("arsenal"));
            AddMenuEntry("Ven a mi", "Le ordena reagruparse hacia tu posicion.", true, () => { OrderGuardComeToPlayer(menuSelectedGuardIndex); });
            AddMenuEntry("Reagrupar / traer aqui (desatascar)", "Teletransporta a este guardia cerca de ti (o lo sube al coche) si se quedo atascado.", true, () => { int gi = menuSelectedGuardIndex; CloseMenu(); RegroupGuards(gi); });
            AddMenuEntry("Mantener posicion aqui (solo este)", "Este guardia defiende su posicion actual (override individual).", true, () => { OrderGuardHoldHere(menuSelectedGuardIndex); });
            AddMenuEntry("Reanudar tactica global (este)", "Quita override individual y vuelve a la tactica global.", true, () => { OrderGuardResumeGlobal(menuSelectedGuardIndex); });
            AddMenuEntry("Curar a este", "Pide a un medico/elite que atienda a este guardia.", true, () => { OrderHealSpecificGuard(menuSelectedGuardIndex); });
            AddMenuEntry("Poner como conductor", "Pone a este guardia como conductor del vehiculo actual (intercambia asientos).", true, () => { menuSelectedGuardIndex = Math.Max(-1, menuSelectedGuardIndex); selectedGuardIndex = menuSelectedGuardIndex; TryMakeSelectedGuardDriver(); BuildMenuEntries(); });
            AddMenuEntry("Volver a conducir (tomar volante)", "Tu vuelves al asiento de conductor y el guardia pasa a pasajero.", true, () => { selectedGuardIndex = menuSelectedGuardIndex; TryTakeBackDriverSeat(); BuildMenuEntries(); });
            AddMenuEntry("Conducir al waypoint", "El guardia (conductor) conduce al punto marcado en el mapa.", true, () => { selectedGuardIndex = menuSelectedGuardIndex; TryDriveSelectedToWaypoint(); BuildMenuEntries(); });
            AddMenuEntry("Velocidad conduccion: " + (fastDrivingMode ? "Rapida" : "Normal"), "Alterna entre conduccion normal y rapida (estilo taxi apurado). Tecla: " + keyDriveSpeed + ".", true, () => { ToggleDrivingSpeed(); BuildMenuEntries(); });
            AddMenuEntry("Cancelar conduccion", "Cancela la conduccion al waypoint de este guardia.", true, () => { selectedGuardIndex = menuSelectedGuardIndex; CancelSelectedGuardDriving(true); BuildMenuEntries(); });
            AddMenuEntry("Despedir este", "Despide a este guardia (vuelve a la agenda).", true, () => { DismissSpecificGuard(menuSelectedGuardIndex); }, System.Drawing.Color.FromArgb(255, 255, 160, 120), true);
        }

        private void BuildArsenalMenuEntries() {
            AddMenuEntry("< Volver", "Volver a las ordenes del guardia.", true, () => { menuView = "guard_actions"; menuSelectedIndex = 0; BuildMenuEntries(); });
            CleanupGuards();
            if (menuSelectedGuardIndex < 0 || menuSelectedGuardIndex >= activeGuards.Count) {
                AddMenuEntry("(Guardia no disponible)", "Ese guardia ya no esta activo.", false, null);
                return;
            }
            GuardEntry g = activeGuards[menuSelectedGuardIndex];
            EnsureArsenalFromLegacy(g.Contact);

            string meleeSlot = IsEquippableWeapon(g.Contact.MeleeWeapon) ? GetShortWeaponName(g.Contact.MeleeWeapon) : "vacio";
            AddMenuEntry("Resumen: " + BuildArsenalSummary(g.Contact), "Armas de fuego: max " + maxArsenal + " (una por tipo). Espacio melee: " + meleeSlot + ".", false, null);

            Weapon current = Weapon.Unarmed;
            int curAmmo = 0;
            try {
                current = Player.Character.Weapons.CurrentType;
                GTA.value.Weapon slot = Player.Character.Weapons.FromType(current);
                if (slot != null && slot.isPresent) curAmmo = Math.Max(0, slot.Ammo);
            } catch { }
            string curName = IsEquippableWeapon(current) ? GetShortWeaponName(current) : "(ninguna)";
            AddMenuEntry("Dar mi arma actual: " + curName, "Le entregas " + curName + " (" + curAmmo + ") al guardia y TU LA PIERDES.", true, () => { GivePlayerWeaponToGuard(menuSelectedGuardIndex); BuildMenuEntries(); }, System.Drawing.Color.White, true);

            for (int i = 0; i < weaponPacks.Count; i++) {
                WeaponPack wp = weaponPacks[i];
                AddMenuEntry("Comprar " + wp.Label + " ($" + wp.CostPerGuard + ")", "Compra y equipa " + wp.Label + " a este guardia.", true, () => { BuyWeaponForGuard(menuSelectedGuardIndex, wp.Primary, wp.CostPerGuard); BuildMenuEntries(); }, System.Drawing.Color.White, true);
            }
            AddMenuEntry("Comprar Palo ($" + costMeleeBat + ")", "Arma melee para el espacio extra.", true, () => { BuyWeaponForGuard(menuSelectedGuardIndex, Weapon.Melee_BaseballBat, costMeleeBat); BuildMenuEntries(); });
            AddMenuEntry("Comprar Cuchillo ($" + costMeleeKnife + ")", "Arma melee para el espacio extra.", true, () => { BuyWeaponForGuard(menuSelectedGuardIndex, Weapon.Melee_Knife, costMeleeKnife); BuildMenuEntries(); });

            for (int i = 0; i < g.Contact.Arsenal.Count; i++) {
                GuardWeapon gw = g.Contact.Arsenal[i];
                if (gw == null) continue;
                Weapon w = gw.Type;
                AddMenuEntry("Recuperar " + GetShortWeaponName(w) + " (" + gw.Ammo + ")", "Le quitas esa arma al guardia y la recuperas tu.", true, () => { TakeWeaponFromGuard(menuSelectedGuardIndex, w); BuildMenuEntries(); });
            }
            if (IsEquippableWeapon(g.Contact.MeleeWeapon)) {
                AddMenuEntry("Recuperar " + GetShortWeaponName(g.Contact.MeleeWeapon) + " (melee)", "Recuperas el arma melee del guardia.", true, () => { TakeMeleeFromGuard(menuSelectedGuardIndex); BuildMenuEntries(); });
            }
        }

        private GuardEntry GetGuardAt(int idx) {
            CleanupGuards();
            if (idx < 0 || idx >= activeGuards.Count) return null;
            GuardEntry g = activeGuards[idx];
            if (g == null || !Exists(g.Ped) || g.Ped.isDead) return null;
            return g;
        }

        private void GivePlayerWeaponToGuard(int guardIndex) {
            GuardEntry g = GetGuardAt(guardIndex);
            if (g == null) { ShowMessage("Guardia no disponible.", 2200); return; }

            Weapon w = Weapon.Unarmed;
            int ammo = 0;
            try {
                w = Player.Character.Weapons.CurrentType;
                GTA.value.Weapon slot = Player.Character.Weapons.FromType(w);
                if (slot != null && slot.isPresent) ammo = Math.Max(0, slot.Ammo);
            } catch { }
            if (!IsEquippableWeapon(w)) { ShowMessage("No llevas un arma equipada para entregar.", 2500); return; }

            bool isMelee = w.ToString().StartsWith("Melee_");
            if (isMelee) {
                g.Contact.MeleeWeapon = w;
            } else if (!AddWeaponToArsenal(g.Contact, w, ammo)) {
                ShowMessage("El arsenal de " + g.Contact.Name + " esta lleno (" + maxArsenal + ").", 2600);
                return;
            }

            GiveWeaponWithAmmo(g.Ped, w, false, isMelee ? 1 : ammo);
            // Inmersivo: si le das tu arma, la pierdes.
            try {
                GTA.value.Weapon slot = Player.Character.Weapons.FromType(w);
                if (slot != null) slot.Remove();
            } catch { }
            SaveRosterIfEnabled();
            ShowMessage("Entregaste " + GetShortWeaponName(w) + " a " + g.Contact.Name + ".", 3200);
        }

        private void BuyWeaponForGuard(int guardIndex, Weapon w, int cost) {
            GuardEntry g = GetGuardAt(guardIndex);
            if (g == null) { ShowMessage("Guardia no disponible.", 2200); return; }
            if (!CanAfford(cost)) return;

            bool isMelee = w.ToString().StartsWith("Melee_");
            if (isMelee) {
                g.Contact.MeleeWeapon = w;
            } else if (!AddWeaponToArsenal(g.Contact, w, GetInitialAmmoForWeapon(w))) {
                ShowMessage("El arsenal de " + g.Contact.Name + " esta lleno (" + maxArsenal + ").", 2600);
                return;
            }

            Player.Money -= cost;
            GiveWeaponWithAmmo(g.Ped, w, true, isMelee ? 1 : GetInitialAmmoForWeapon(w));
            SaveRosterIfEnabled();
            ShowMessage("Compraste " + GetShortWeaponName(w) + " para " + g.Contact.Name + " (-$" + cost + ").", 3200);
        }

        private void TakeWeaponFromGuard(int guardIndex, Weapon w) {
            GuardEntry g = GetGuardAt(guardIndex);
            if (g == null) return;
            int ammo = RemoveWeaponFromArsenal(g.Contact, w);
            try {
                GTA.value.Weapon slot = g.Ped.Weapons.FromType(w);
                if (slot != null) slot.Remove();
            } catch { }
            GiveWeaponWithAmmo(Player.Character, w, false, ammo);
            SaveRosterIfEnabled();
            ShowMessage("Recuperaste " + GetShortWeaponName(w) + " (" + ammo + ").", 3000);
        }

        private void TakeMeleeFromGuard(int guardIndex) {
            GuardEntry g = GetGuardAt(guardIndex);
            if (g == null) return;
            Weapon w = g.Contact.MeleeWeapon;
            if (!IsEquippableWeapon(w)) return;
            g.Contact.MeleeWeapon = Weapon.Unarmed;
            try {
                GTA.value.Weapon slot = g.Ped.Weapons.FromType(w);
                if (slot != null) slot.Remove();
            } catch { }
            GiveWeaponWithAmmo(Player.Character, w, false, 1);
            SaveRosterIfEnabled();
            ShowMessage("Recuperaste " + GetShortWeaponName(w) + ".", 2800);
        }

        private bool IsGuardWounded(int hp, int maxHp) {
            int effectiveMax = Math.Max(1, maxHp - 100);
            int effectiveHp = Math.Max(0, hp - 100);
            return (effectiveHp * 2) < effectiveMax;
        }

        private System.Drawing.Color GetGuardStateColor(GuardEntry g) {
            if (g == null) return System.Drawing.Color.White;
            if (g.Downed) return System.Drawing.Color.FromArgb(255, 255, 90, 90);
            if (g.DrivingToWaypoint) return System.Drawing.Color.FromArgb(255, 120, 200, 255);
            int hp = g.Contact.Health;
            int maxHp = Math.Max(1, g.Contact.MaxHealth);
            try { if (Exists(g.Ped)) hp = g.Ped.Health; } catch { }
            if (IsGuardWounded(hp, maxHp)) return System.Drawing.Color.FromArgb(255, 255, 210, 90);
            return System.Drawing.Color.FromArgb(255, 150, 255, 150);
        }

        private string BuildGuardShortLabel(GuardEntry g) {
            string state = "OK";
            int hp = g.Contact.Health;
            int maxHp = Math.Max(1, g.Contact.MaxHealth);
            int ammo = Math.Max(0, g.Contact.Ammo);
            if (Exists(g.Ped)) {
                try { hp = g.Ped.Health; } catch { }
            }
            if (g.Downed) state = "CAIDO";
            else if (IsGuardWounded(hp, maxHp)) state = "HERIDO";
            if (g.IndividualHold) state += "/HOLD";
            string ammoText = enableLimitedAmmo ? (ammo.ToString() + "/" + GetMaxAmmoForWeapon(g.Contact.PrimaryWeapon).ToString()) : "inf";
            string lvTag = enableLevels ? (" Lv." + ClampInt(g.Contact.Level, 1, maxLevel)) : "";
            return g.Contact.Name + lvTag + " (" + g.Contact.RoleName + ") [" + state + "] HP" + hp + " Mun" + ammoText;
        }

        private string BuildGuardDetailInfo(GuardEntry g) {
            int hp = g.Contact.Health;
            int maxHp = g.Contact.MaxHealth;
            int armor = g.Contact.Armor;
            int maxArmor = g.Contact.MaxArmor;
            int ammo = g.Contact.Ammo;
            if (Exists(g.Ped)) {
                try { hp = g.Ped.Health; } catch { }
                try { armor = g.Ped.Armor; } catch { }
            }
            string weapon = BuildArsenalSummary(g.Contact);
            string ammoText = enableLimitedAmmo ? (ammo.ToString() + "/" + GetMaxAmmoForWeapon(g.Contact.PrimaryWeapon).ToString()) : "∞";
            string kits = CanDoMedical(g.Contact) ? (" | Kits " + g.Contact.Medkits + "/" + g.Contact.MaxMedkits) : "";
            string loyText = enableLoyalty ? ("\nLealtad: " + ClampInt(g.Contact.Loyalty, 0, 100) + "% (" + GetLoyaltyLabel(g.Contact.Loyalty) + ")") : "";
            string salTime = "";
            if (enableSalary) {
                int secsLeft = (int)Math.Max(0, (salaryIntervalMinutes * 60000.0 - g.SalaryElapsedMs) / 1000.0);
                salTime = " (en " + (secsLeft / 60) + "m" + (secsLeft % 60).ToString("00") + "s)";
            }
            string lvLine = enableLevels ? ("\nNivel: " + BuildLevelXpText(g.Contact) + " | Prec: " + GetEffectiveAccuracy(g.Contact) + "% | Sueldo: $" + GetEffectiveSalary(g.Contact) + salTime) : ("\nPrec: " + GetEffectiveAccuracy(g.Contact) + "% | Sueldo: $" + GetEffectiveSalary(g.Contact) + salTime);
            string down = g.Downed ? ("\nEstado: CAIDO (" + Math.Max(0, (int)Math.Ceiling(g.DownedRemainingMs / 1000.0)) + "s para estabilizar)") : "";
            string ovr = g.IndividualHold ? "\nOverride: Mantener posicion (individual)" : "\nTactica global: " + GetTacticLabel(currentTactic);
            return g.Contact.Name + " (" + g.Contact.RoleName + ")" + lvLine + loyText
                + "\nHistorial: Bajas " + g.Contact.Kills + " | Derribados " + g.Contact.Knockdowns + " | Curas " + g.Contact.HealsDone + " | Caidas " + g.Contact.TimesDowned
                + "\nHP: " + hp + "/" + maxHp
                + " | Chaleco: " + armor + "/" + maxArmor
                + "\nArma: " + weapon + " | Municion: " + ammoText + kits
                + down + ovr;
        }

        private void BuildControlesMenuEntries() {
            AddMenuEntry("< Volver", "Volver al menu principal.", true, () => NavigateMenuTo("main"));

            AddMenuEntry("Menu: " + keyMenu, "Abre o cierra este menu.", false, null);
            AddMenuEntry("Navegacion menu", "Arriba/Abajo (o NumPad8/NumPad2): mover seleccion.\n1-9: saltar a opcion.\nEnter: seleccionar/ejecutar.\nEsc/Backspace: volver.\nSupr (en Agenda): borrar contacto.\n" + keyMenu + ": cerrar menu.", false, null);
            AddMenuEntry("Desbugear jugador: " + keyUnbug, "Tecla de emergencia: cierra el menu, restaura control del jugador y limpia tareas si quedaste bugueado.", false, null);
            AddMenuEntry("Seleccionar guardia: " + keySelectGuard, "Cicla el guardia seleccionado. El HUD lo marca con '>'.\nLas ordenes rapidas priorizan al guardia seleccionado.", false, null);
            AddMenuEntry("Tactica global: " + keyTactic, "Cambia la tactica global del equipo: Seguir / Defender / Agresivo / Pasivo.", false, null);
            AddMenuEntry("Tactica individual: " + keyTacticSelected, "Cambia la tactica solo del guardia seleccionado (ciclo individual).", false, null);
            AddMenuEntry("Estilo de combate: " + keyCombatStyle, "Cicla el estilo de pelea del equipo: Ambos / A distancia / Melee.", false, null);
            AddMenuEntry("Reclutar apuntado: " + keyRecruit, "1ra pulsacion: muestra info del objetivo apuntado/cercano.\n2da pulsacion (mismo objetivo): confirma el reclutamiento.", false, null);
            AddMenuEntry("Llamar contacto: " + keyCall, "Llama al contacto seleccionado de la agenda/reserva (si esta disponible).", false, null);
            AddMenuEntry("Pedir curacion: " + keyMedicHeal, "Pide curacion a un Medico/Elite cercano (te cura a ti o a un guardia herido).", false, null);
            AddMenuEntry("Ceder municion: " + keyShareAmmo, "Cede municion de tu arma actual al guardia seleccionado (o cercano) que la use.", false, null);
            AddMenuEntry("Comprar municion: " + keyBuyAmmo, "Compra/reabastece municion para guardias que la necesiten (costo segun arma).", false, null);
            AddMenuEntry("Cambiar asiento: " + keyChangeSeat, "Mueve al guardia seleccionado (o uno del coche) al siguiente asiento libre.", false, null);
            AddMenuEntry("Poner como conductor: " + keyMakeDriver, "Pone al guardia del coche como conductor (intercambia asientos con el conductor actual).", false, null);
            AddMenuEntry("Tomar el volante: " + keyTakeWheel, "Vuelves al asiento de conductor y el guardia pasa a pasajero.", false, null);
            AddMenuEntry("Conducir al waypoint: " + keyDriveWaypoint, "El guardia conductor va al punto marcado. Si ya va, cancela la conduccion.", false, null);
            AddMenuEntry("Velocidad conduccion: " + keyDriveSpeed, "Alterna entre conduccion Normal (trafico) y Rapida (estilo taxi apurado).", false, null);
            AddMenuEntry("Mostrar/ocultar HUD: " + keyToggleHud, "Muestra u oculta el panel de Equipo (se recuerda entre sesiones).", false, null);
            AddMenuEntry("Estabilizar/reanimar: " + keyRevive, "Estabiliza a un guardia caido cercano. Queda incapacitado 15 min (no muere).", false, null);
            AddMenuEntry("Elegir armamento: " + keyCycleWeapon, "Cicla el paquete de armamento seleccionado (solo selecciona, no compra).", false, null);
            AddMenuEntry("Comprar armamento: " + keyBuyWeapon, "Compra/equipa el paquete de armamento seleccionado al equipo.", false, null);
            AddMenuEntry("Curar equipo: " + keyHeal, "Curacion rapida del equipo (requiere Medico/Elite con botiquines).", false, null);
            AddMenuEntry("Despedir guardia: " + keyDismiss, "Despide al guardia seleccionado (o mas cercano) y lo envia a la agenda.", false, null);
            AddMenuEntry("Contratar tropa/elite: " + keyHireTroop + " / " + keyHireElite, "Contrata una Tropa o Elite rapidamente (tambien disponible en Contratar).", false, null);
            AddMenuEntry("Acciones por menu (sin tecla)", "En Equipo > [guardia]: Arsenal (dar/comprar/recuperar armas), Poner como conductor, Volver a conducir (tomar volante), Conducir al waypoint, Cancelar conduccion, Cambiar asiento, Despedir.\nEn Acciones de equipo: curar, tactica, formacion, disciplina de fuego, comentarios.", false, null);
            AddMenuEntry("Nota", "Puedes cambiar teclas en PaidBodyguards.ini [Teclas] y recargar scripts/reiniciar el juego.", false, null);
        }

        private void BuildEstadoMenuEntries() {
            AddMenuEntry("< Volver", "Volver al menu principal.", true, () => NavigateMenuTo("main"));
            AddMenuEntry("Resumen", BuildEstadoInfo() + "\n\nEquipo:\n" + BuildEquipoInfo() + "\n\nTeclas rapidas: " + keyRecruit + " reclutar apuntado, " + keyShareAmmo + " ceder municion, " + keyBuyAmmo + " comprar municion, " + keyMedicHeal + " medico, " + keyTactic + " tactica, " + keyCall + " llamar contacto, " + keyRevive + " reanimar, " + keyMenu + " menu.", false, null);
        }

        private void CallReserveContactByIndex(int reserveIndex) {
            List<GuardContact> res = GetReserveContacts();
            if (reserveIndex < 0 || reserveIndex >= res.Count) {
                ShowMessage("Ese contacto ya no esta disponible.", 2500);
                RefreshMenuEntryInfo();
                return;
            }
            GuardContact c = res[reserveIndex];
            if (IsIncapacitated(c)) {
                ShowIncapacitatedMessage(c);
                RefreshMenuEntryInfo();
                return;
            }
            selectedReserveIndex = reserveIndex;
            // Cerrar menu para devolver control al jugador durante la llamada/animacion.
            CloseMenu();
            StartCallSelectedContact();
        }

        private void DeleteSelectedAgendaContact() {
            // menuSelectedIndex 0 = "< Volver", contactos empiezan en 1
            int reserveIndex = menuSelectedIndex - 1;
            List<GuardContact> res = GetReserveContacts();
            if (reserveIndex < 0 || reserveIndex >= res.Count) {
                ShowMessage("Selecciona un contacto para borrarlo.", 2200);
                return;
            }
            selectedReserveIndex = reserveIndex;
            RemoveSelectedReserveContact();
            RefreshMenuEntryInfo();
            if (menuSelectedIndex >= menuEntries.Count) menuSelectedIndex = Math.Max(0, menuEntries.Count - 1);
        }

        private string BuildEquipoInfo() {
            List<string> lines = new List<string>();
            if (activeGuards.Count == 0) {
                return "Sin guardias activos.";
            }
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!Exists(g.Ped) || g.Ped.isDead) continue;
                string state = g.Downed ? " (Caido)" : "";
                string armas = "";
                if (IsEquippableWeapon(g.Contact.PrimaryWeapon)) {
                    armas += GetShortWeaponName(g.Contact.PrimaryWeapon);
                }
                if (IsEquippableWeapon(g.Contact.SecondaryWeapon) && g.Contact.SecondaryWeapon != g.Contact.PrimaryWeapon) {
                    if (armas.Length > 0) armas += ", ";
                    armas += GetShortWeaponName(g.Contact.SecondaryWeapon);
                }
                if (armas.Length == 0) armas = "Sin arma";
                int hp = Math.Max(0, g.Ped.Health);
                int maxHp = Math.Max(0, g.Contact.MaxHealth);
                int chal = Math.Max(0, g.Ped.Armor);
                int maxChal = Math.Max(0, g.Contact.MaxArmor);
                string lvTag = enableLevels ? (" Lv." + ClampInt(g.Contact.Level, 1, maxLevel)) : "";
                lines.Add(g.Contact.Name + lvTag + " (" + g.Contact.RoleName + ") HP " + hp + "/" + maxHp + " Chal " + chal + "/" + maxChal + " | Arma: " + armas + state);
            }
            return string.Join("\n", lines.ToArray());
        }

        private string BuildAgendaInfo() {
            List<GuardContact> res = GetReserveContacts();
            if (res.Count == 0) {
                return "Agenda vacia.";
            }
            List<string> lines = new List<string>();
            for (int i = 0; i < res.Count; i++) {
                GuardContact c = res[i];
                string armas = BuildContactWeaponsText(c);
                string lvTag = enableLevels ? (" Lv." + ClampInt(c.Level, 1, maxLevel)) : "";
                lines.Add(c.Name + lvTag + " (" + c.RoleName + ") HP " + c.Health + "/" + c.MaxHealth + " Chal " + c.Armor + "/" + c.MaxArmor + " | Arma: " + armas);
            }
            return string.Join("\n", lines.ToArray());
        }

        private string BuildEstadoInfo() {
            int reserveCount = GetReserveContacts().Count;
            int incapCount = 0;
            List<GuardContact> res = GetReserveContacts();
            for (int ri = 0; ri < res.Count; ri++) {
                if (IsIncapacitated(res[ri])) incapCount++;
            }
            int totalKits = 0;
            int medicCount = 0;
            for (int i = 0; i < activeGuards.Count; i++) {
                if (CanDoMedical(activeGuards[i].Contact)) {
                    medicCount++;
                    totalKits += activeGuards[i].Contact.Medkits;
                }
            }
            string msg = "Act " + activeGuards.Count + "/" + maxGuards + " | Ag:" + reserveCount + " | Incap:" + incapCount + " | " + GetTacticLabel(currentTactic);
            if (medicCount > 0) {
                msg += " | Kits:" + totalKits;
            }
            if (enableLimitedAmmo && activeGuards.Count > 0) {
                int totalAmmo = 0;
                for (int i = 0; i < activeGuards.Count; i++) {
                    totalAmmo += Math.Max(0, activeGuards[i].Contact.Ammo);
                }
                msg += " | Mun:" + totalAmmo;
            }
            return msg;
        }

        #endregion

        #region Medico

        private void TryStartMedicHeal(bool isAutoEmergency) {
            TryStartMedicHealForTarget(null, isAutoEmergency);
        }

        private void TryStartMedicHealForTarget(GuardEntry forcedTarget, bool isAutoEmergency) {
            CleanupGuards();
            if (reviveVictim != null) {
                ShowMessage("Ya hay una reanimacion en curso.", 2500);
                return;
            }
            if (healStage != HealStage.None) {
                if (!isAutoEmergency) {
                    ShowMessage("El medico ya esta atendiendo una curacion...", 2000);
                }
                return;
            }

            if (medicCooldownMs > 0.0) {
                if (!isAutoEmergency) {
                    int secsLeft = (int)Math.Ceiling(medicCooldownMs / 1000.0);
                    ShowMessage("Medico preparando equipo (" + secsLeft + "s).", 2500);
                }
                return;
            }

            List<GuardEntry> medics = new List<GuardEntry>();
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry m = activeGuards[i];
                if (IsGuardAvailableMedic(m)) medics.Add(m);
            }

            if (medics.Count == 0) {
                if (!isAutoEmergency) {
                    ShowMessage("No tienes medico o elite disponible para curar.", 3800);
                }
                return;
            }

            // Pick target: forced target, then player, then wounded guard (manual).
            bool targetIsPlayer = false;
            GuardEntry targetGuard = null;
            if (forcedTarget != null && Exists(forcedTarget.Ped) && !forcedTarget.Ped.isDead && !forcedTarget.Downed) {
                targetGuard = forcedTarget;
            } else if (Player.Character.Health < 190) {
                targetIsPlayer = true;
            } else if (!isAutoEmergency && medicCanHealGuards) {
                targetGuard = FindMostWoundedGuard();
            }

            if (!targetIsPlayer && targetGuard == null) {
                if (!isAutoEmergency) {
                    ShowMessage("Nadie necesita primeros auxilios ahora.", 2500);
                }
                return;
            }

            Ped targetPed = targetIsPlayer ? Player.Character : targetGuard.Ped;
            Vector3 targetPos = targetPed.Position;

            // Find closest medic with medkits within medicMaxDistance
            GuardEntry chosenMedic = null;
            float bestDist = medicMaxDistance + 0.01f;
            bool anyHasMedkit = false;

            for (int i = 0; i < medics.Count; i++) {
                GuardEntry m = medics[i];
                if (m == targetGuard) continue; // Prefer another medic if healing a medic
                if (m.Contact.Medkits <= 0) continue;
                anyHasMedkit = true;
                float d = m.Ped.Position.DistanceTo(targetPos);
                if (d < bestDist) {
                    bestDist = d;
                    chosenMedic = m;
                }
            }

            // Allow a medic to heal himself if no other medic is available
            if (chosenMedic == null && !targetIsPlayer && targetGuard != null && CanDoMedical(targetGuard.Contact) && targetGuard.Contact.Medkits > 0 && !targetGuard.Downed) {
                anyHasMedkit = true;
                chosenMedic = targetGuard;
            }

            if (chosenMedic == null) {
                if (!isAutoEmergency) {
                    if (!anyHasMedkit) {
                        ShowMessage("Sin botiquines. Recargalos en " + keyMenu + " > Gestion > Recargar botiquines ($" + costMedkitRefill + " c/u).", 3800);
                    } else {
                        ShowMessage("El medico esta demasiado lejos (max " + (int)medicMaxDistance + "m).", 3000);
                    }
                }
                return;
            }

            healMedic = chosenMedic;
            healTargetGuard = targetGuard;
            healTargetIsPlayer = targetIsPlayer;
            healStageElapsedMs = 0.0;
            healMedicWasInGroup = false;

            try {
                healMedicWasInGroup = Player.Group.isMember(chosenMedic.Ped);
            } catch {
            }

            string targetLabel = targetIsPlayer ? "ti" : targetGuard.Contact.Name;
            if (isAutoEmergency) {
                ShowMessage("Emergencia! " + chosenMedic.Contact.Name + " viene a curarte!", 3000);
            } else {
                ShowMessage(chosenMedic.Contact.Name + " va a atender a " + targetLabel + "...", 2500);
            }

            bool selfHeal = (!targetIsPlayer && chosenMedic == targetGuard);
            bool inVeh = false;
            try {
                inVeh = chosenMedic.Ped.isInVehicle() || targetPed.isInVehicle();
            } catch {
            }

            if (selfHeal || inVeh || chosenMedic.Ped.Position.DistanceTo(targetPos) <= 2.4f) {
                BeginMedicHealAnimation();
            } else {
                healStage = HealStage.Approaching;
                try {
                    if (healMedicWasInGroup) {
                        Player.Group.RemoveMember(chosenMedic.Ped);
                    }
                    chosenMedic.Ped.Task.ClearAll();
                    chosenMedic.Ped.Task.RunTo(targetPos, true);
                } catch {
                    BeginMedicHealAnimation();
                }
            }
        }

        private void BeginMedicHealAnimation() {
            if (healMedic == null || !Exists(healMedic.Ped) || healMedic.Ped.isDead) {
                CancelMedicHeal();
                return;
            }

            Ped patientPed = healTargetIsPlayer ? Player.Character : (healTargetGuard != null ? healTargetGuard.Ped : null);
            if (!Exists(patientPed) || patientPed.isDead || (healTargetGuard != null && healTargetGuard.Downed)) {
                CancelMedicHeal();
                return;
            }

            healStage = HealStage.Animating;
            healStageElapsedMs = 0.0;

            bool selfHeal = (!healTargetIsPlayer && healMedic == healTargetGuard);
            bool medicInVeh = false;
            bool patientInVeh = false;
            try {
                medicInVeh = healMedic.Ped.isInVehicle();
                patientInVeh = patientPed.isInVehicle();
            } catch {
            }

            if (!medicInVeh) {
                try {
                    if (!selfHeal && !patientInVeh) {
                        healMedic.Ped.Task.TurnTo(patientPed);
                    }
                    if (medicAnimSet != null && animMedicClipName.Length > 0) {
                        healMedic.Ped.Task.PlayAnimation(medicAnimSet, animMedicClipName, 4.0f, upperBodyAnimFlags);
                    }
                } catch {
                }
            }

            if (!selfHeal && !patientInVeh) {
                try {
                    if (!medicInVeh) {
                        patientPed.Task.TurnTo(healMedic.Ped);
                    }
                    if (patientAnimSet != null && animPatientClipName.Length > 0) {
                        patientPed.Task.PlayAnimation(patientAnimSet, animPatientClipName, 4.0f, upperBodyAnimFlags);
                    }
                } catch {
                }
            }
        }

        private void UpdateMedicHeal(double deltaMs) {
            if (healMedic == null || !Exists(healMedic.Ped) || healMedic.Ped.isDead) {
                CancelMedicHeal();
                return;
            }

            Ped patientPed = healTargetIsPlayer ? Player.Character : (healTargetGuard != null ? healTargetGuard.Ped : null);
            if (!Exists(patientPed) || patientPed.isDead || (healTargetGuard != null && healTargetGuard.Downed)) {
                CancelMedicHeal();
                return;
            }

            healStageElapsedMs += deltaMs;

            if (healStage == HealStage.Approaching) {
                float dist = healMedic.Ped.Position.DistanceTo(patientPed.Position);
                if (dist <= 2.4f) {
                    BeginMedicHealAnimation();
                    return;
                }
                if (healStageElapsedMs >= 8000.0) {
                    ShowMessage(healMedic.Contact.Name + " no pudo alcanzarte a tiempo.", 2500);
                    CancelMedicHeal();
                    return;
                }
                // Update run destination periodically so the medic tracks a moving player
                try {
                    if (((int)healStageElapsedMs % 1000) < 260 && !healMedic.Ped.isInVehicle()) {
                        healMedic.Ped.Task.RunTo(patientPed.Position, true);
                    }
                } catch {
                }
            } else if (healStage == HealStage.Animating) {
                if (healStageElapsedMs >= (healAnimDurationSec * 1000.0)) {
                    CompleteMedicHeal();
                }
            }
        }

        private void CompleteMedicHeal() {
            GuardEntry medic = healMedic;
            GuardEntry targetGuard = healTargetGuard;
            bool targetIsPlayer = healTargetIsPlayer;
            bool restoreGroup = healMedicWasInGroup;

            ResetHealState();

            if (medic == null || !Exists(medic.Ped) || medic.Ped.isDead) return;
            Ped patientPed = targetIsPlayer ? Player.Character : (targetGuard != null ? targetGuard.Ped : null);
            if (!Exists(patientPed) || patientPed.isDead) {
                RestoreMedicAfterHeal(medic, restoreGroup);
                return;
            }

            // Spend 1 medkit
            if (medic.Contact.Medkits <= 0) {
                RestoreMedicAfterHeal(medic, restoreGroup);
                return;
            }
            medic.Contact.Medkits--;
            medicCooldownMs = medicCooldownSec * 1000.0;

            string healedLabel;
            if (targetIsPlayer) {
                try {
                    if (Player.Character.Health < 200) {
                        Player.Character.Health = 200;
                    }
                    if (!Player.Character.isInVehicle()) {
                        Player.Character.Task.ClearAll();
                    }
                } catch {
                }
                healedLabel = "Te ha curado " + medic.Contact.Name;
            } else {
                try {
                    targetGuard.Ped.MaxHealth = targetGuard.Contact.MaxHealth;
                    targetGuard.Ped.Health = targetGuard.Contact.MaxHealth;
                    targetGuard.Contact.Health = targetGuard.Contact.MaxHealth;
                    if (!targetGuard.Ped.isInVehicle()) {
                        targetGuard.Ped.Task.ClearAll();
                    }
                } catch {
                }
                healedLabel = medic.Contact.Name + " curo a " + targetGuard.Contact.Name;
            }

            RestoreMedicAfterHeal(medic, restoreGroup);
            medic.Contact.HealsDone++;
            AwardGuardXp(medic, xpPerMedicHeal);
            SaveRosterIfEnabled();

            string kitInfo = " (botiquines: " + medic.Contact.Medkits + "/" + medic.Contact.MaxMedkits + ")";
            if (medic.Contact.Medkits == 0) {
                kitInfo = " (sin botiquines! Recarga en menu Gestion)";
            }
            ShowMessage(healedLabel + kitInfo, 3800);
            GuardBanter(medic, PickBanter(BanterMedicLines), "GENERIC_HI");
            if (targetGuard != null) {
                GuardBanter(targetGuard, PickBanter(BanterHealedLines), "GENERIC_THANKS");
                AdjustGuardLoyalty(targetGuard, loyaltyDeltaHeal, false);
            }
        }

        private void CancelMedicHeal() {
            GuardEntry medic = healMedic;
            bool restoreGroup = healMedicWasInGroup;
            ResetHealState();
            if (medic != null && Exists(medic.Ped) && !medic.Ped.isDead) {
                RestoreMedicAfterHeal(medic, restoreGroup);
            }
        }

        private void RestoreMedicAfterHeal(GuardEntry medic, bool restoreGroup) {
            try {
                if (!Exists(medic.Ped) || medic.Ped.isDead) return;
                if (!medic.Ped.isInVehicle()) {
                    medic.Ped.Task.ClearAll();
                }
                if (restoreGroup && currentTactic != TacticMode.Hold && !Player.Group.isMember(medic.Ped)) {
                    Player.Group.AddMember(medic.Ped, true);
                }
                ApplyTacticToGuard(medic, currentTactic);
            } catch {
            }
        }

        private void ResetHealState() {
            healStage = HealStage.None;
            healMedic = null;
            healTargetGuard = null;
            healTargetIsPlayer = false;
            healStageElapsedMs = 0.0;
            healMedicWasInGroup = false;
        }

        private GuardEntry FindMostWoundedGuard() {
            GuardEntry worst = null;
            int worstRatio = 101;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!Exists(g.Ped) || g.Ped.isDead || g.Downed) continue;
                if (g.Ped.Health >= (g.Contact.MaxHealth - 15)) continue;
                int ratio = (g.Contact.MaxHealth > 0) ? (g.Ped.Health * 100 / g.Contact.MaxHealth) : 100;
                if (ratio < worstRatio) {
                    worstRatio = ratio;
                    worst = g;
                }
            }
            return worst;
        }

        private void TryRefillMedkits() {
            CleanupGuards();
            List<GuardEntry> needy = new List<GuardEntry>();
            int totalMissing = 0;

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (CanDoMedical(g.Contact) && g.Contact.Medkits < g.Contact.MaxMedkits) {
                    needy.Add(g);
                    totalMissing += (g.Contact.MaxMedkits - g.Contact.Medkits);
                }
            }

            if (totalMissing == 0) {
                bool hasMedic = false;
                for (int i = 0; i < activeGuards.Count; i++) {
                    if (CanDoMedical(activeGuards[i].Contact)) { hasMedic = true; break; }
                }
                ShowMessage(hasMedic ? "Botiquines al maximo (sin costo)." : "No tienes medico o elite activo.", 2800);
                return;
            }

            int bought = 0;
            int spent = 0;
            for (int i = 0; i < needy.Count; i++) {
                GuardEntry g = needy[i];
                while (g.Contact.Medkits < g.Contact.MaxMedkits && Player.Money >= costMedkitRefill) {
                    Player.Money -= costMedkitRefill;
                    g.Contact.Medkits++;
                    bought++;
                    spent += costMedkitRefill;
                }
            }

            if (bought == 0) {
                ShowMessage("Dinero insuficiente ($" + costMedkitRefill + " por botiquin).", 3200);
                return;
            }

            SaveRosterIfEnabled();
            if (bought < totalMissing) {
                ShowMessage("Recargados " + bought + "/" + totalMissing + " botiquines (-$" + spent + ", sin mas dinero).", 3500);
            } else {
                ShowMessage("Recargados " + bought + " botiquin(es) (-$" + spent + ").", 3500);
            }
        }

        #endregion

        #region Reclutamiento y contratacion

        private bool HasFreeSlot() {
            CleanupGuards();
            int effectiveCount = activeGuards.Count + (callPending ? 1 : 0);
            if (effectiveCount >= maxGuards) {
                ShowMessage("Equipo lleno (" + activeGuards.Count + "/" + maxGuards + "). Despide uno desde " + keyMenu + " > Gestion.", 3500);
                return false;
            }
            if (currentTactic != TacticMode.Hold && Player.Group.MemberCount >= 7) {
                ShowMessage("El grupo de GTA IV alcanzo su limite de 7 miembros.", 3500);
                return false;
            }
            return true;
        }

        private bool CanAfford(int amount) {
            if (Player.Money < amount) {
                ShowMessage("Dinero insuficiente ($" + Player.Money + " / necesitas $" + amount + ")", 3500);
                return false;
            }
            return true;
        }


        private void TryRecruitFromMenu() {
            Ped candidate = FindRecruitCandidate();
            if (!IsValidRecruitCandidate(candidate)) {
                pendingRecruitPed = null;
                pendingRecruitMsLeft = 0.0;
                ShowMessage("Apunta a un peaton para reclutarlo (debe estar a pie y cerca).", 3000);
                return;
            }

            if (pendingRecruitPed != null && Exists(pendingRecruitPed) && pendingRecruitPed.Equals(candidate) && pendingRecruitMsLeft > 0.0) {
                pendingRecruitPed = null;
                pendingRecruitMsLeft = 0.0;
                TryHireCandidate(candidate);
                return;
            }

            pendingRecruitPed = candidate;
            pendingRecruitMsLeft = 8000.0;
            ShowRecruitCandidateInfo(candidate);
        }

        private void ShowRecruitCandidateInfo(Ped candidate) {
            if (!IsValidRecruitCandidate(candidate)) return;

            GuardTier tier;
            string role;
            int cost;
            int maxHp;
            int maxArm;
            int accuracy;
            int salary;
            int medkits;
            Weapon defaultWeapon;
            GetRecruitStats(candidate.PedType, out tier, out role, out cost, out maxHp, out maxArm, out accuracy, out salary, out medkits, out defaultWeapon);

            Weapon primary = Weapon.Unarmed;
            Weapon secondary = Weapon.Unarmed;
            DetectPedWeapons(candidate, out primary, out secondary);
            if (primary == Weapon.Unarmed && giveWeaponToRecruit) primary = defaultWeapon;
            string weapons = GetShortWeaponName(primary);
            if (IsEquippableWeapon(secondary) && secondary != primary) weapons += "/" + GetShortWeaponName(secondary);

            string medText = (CanDoMedical(new GuardContact { Tier = tier, RecruitCost = cost })) ? (" | Kits " + medkits) : "";
            ShowMessage("Objetivo: " + role + " | $" + cost + " | HP " + maxHp + " | Chal " + maxArm + " | Prec " + accuracy + " | Sueldo $" + salary + medText + " | Arma " + weapons + "\nPulsa " + keyRecruit + " otra vez para contratar (8s).", 5500);
        }

        private void TryHireCandidate(Ped candidate) {
            if (!HasFreeSlot()) return;
            if (!IsValidRecruitCandidate(candidate)) {
                ShowMessage("Ese objetivo ya no es valido.", 2500);
                return;
            }

            GuardTier tier;
            string role;
            int cost;
            int maxHp;
            int maxArm;
            int accuracy;
            int salary;
            int medkits;
            Weapon defaultWeapon;
            GetRecruitStats(candidate.PedType, out tier, out role, out cost, out maxHp, out maxArm, out accuracy, out salary, out medkits, out defaultWeapon);

            if (!CanAfford(cost)) return;

            Weapon primary = Weapon.Unarmed;
            Weapon secondary = Weapon.Unarmed;
            DetectPedWeapons(candidate, out primary, out secondary);
            if (primary == Weapon.Unarmed && giveWeaponToRecruit) {
                primary = defaultWeapon;
            }

            Gender gender = Gender.Male;
            try {
                gender = candidate.Gender;
            } catch {
            }

            GuardContact contact = new GuardContact();
            contact.Id = nextContactId++;
            contact.Name = GenerateUniqueName(gender);
            contact.Tier = tier;
            contact.RoleName = role;
            contact.ModelHash = candidate.Model.Hash;
            contact.Health = maxHp;
            contact.MaxHealth = maxHp;
            contact.Armor = maxArm;
            contact.MaxArmor = maxArm;
            contact.Accuracy = accuracy;
            contact.Loyalty = initialLoyalty;
            contact.Helmet = false;
            contact.Salary = salary;
            contact.RecruitCost = GetRecruitCostByTier(tier);
            contact.Medkits = medkits;
            contact.MaxMedkits = medkits;
            contact.Ammo = GetInitialAmmoForWeapon(primary);
            contact.SecondaryAmmo = IsEquippableWeapon(secondary) ? GetInitialAmmoForWeapon(secondary) : 0;
            contact.PrimaryWeapon = primary;
            contact.SecondaryWeapon = secondary;
            GiveGuardArsenal(candidate, contact, true);

            GuardEntry entry = ActivateGuardPed(candidate, contact, true);
            if (entry == null) {
                ShowMessage("No se pudo reclutar al objetivo (no se cobro nada).", 3000);
                return;
            }

            Player.Money -= cost;
            AddContactToRosterIfFits(contact);
            SaveRosterIfEnabled();

            string extra = "";
            if (CanDoMedical(contact)) {
                extra = ", " + medkits + " botiquines (curacion: " + keyMedicHeal + " / menu)";
            } else if (tier == GuardTier.Fireman) {
                extra = ", ignifugo";
            }
            ShowMessage(contact.Name + " (" + role + ", HP " + contact.MaxHealth + ", Chal " + contact.MaxArmor + extra + ") -$" + cost, 4200);
            GuardBanter(entry, PickBanter(BanterHiredLines), "GENERIC_THANKS");
        }

        private void GetRecruitStats(PedType type, out GuardTier tier, out string role, out int cost, out int maxHp, out int maxArm, out int accuracy, out int salary, out int medkits, out Weapon defaultWeapon) {
            medkits = 0;
            switch (type) {
                case PedType.Cop:
                    tier = GuardTier.Cop;
                    role = "Policia";
                    cost = costRecruitProfessional;
                    maxHp = healthProfessional;
                    maxArm = armorProfessional;
                    accuracy = accuracyProfessional;
                    salary = salaryProfessional;
                    medkits = initialMedkits;
                    defaultWeapon = weaponCop;
                    return;

                case PedType.Paramedic:
                    tier = GuardTier.Medic;
                    role = "Medico";
                    cost = costRecruitMedic;
                    maxHp = healthMedic;
                    maxArm = armorMedic;
                    accuracy = accuracyMedic;
                    salary = salaryMedic;
                    medkits = initialMedkits;
                    defaultWeapon = weaponMedic;
                    return;

                case PedType.Fireman:
                    tier = GuardTier.Fireman;
                    role = "Bombero";
                    cost = costRecruitFireman;
                    maxHp = healthFireman;
                    maxArm = armorFireman;
                    accuracy = accuracyFireman;
                    salary = salaryFireman;
                    defaultWeapon = weaponFireman;
                    return;

                case PedType.AlbanianGang:
                case PedType.AngelsOfDeath:
                case PedType.TheLost:
                case PedType.ItalianMafia:
                case PedType.RussianMob:
                case PedType.Gang_RussianGang:
                case PedType.Gang_IrishGang:
                case PedType.Gang_Jamaican:
                case PedType.Gang_AfricanAmerican:
                case PedType.Gang_Korean:
                case PedType.Gang_ChineseJapanese:
                case PedType.Gang_PuertoRican:
                case PedType.Dealer:
                case PedType.Criminal:
                    tier = GuardTier.Gang;
                    role = "Mercenario";
                    cost = costRecruitGang;
                    maxHp = healthGang;
                    maxArm = armorGang;
                    accuracy = accuracyGang;
                    salary = salaryGang;
                    defaultWeapon = weaponGang;
                    return;

                default:
                    tier = GuardTier.Civilian;
                    role = "Civil";
                    cost = costRecruitCivilian;
                    maxHp = healthCivilian;
                    maxArm = armorCivilian;
                    accuracy = accuracyCivilian;
                    salary = salaryCivilian;
                    defaultWeapon = weaponCivilian;
                    return;
            }
        }

        private void DetectPedWeapons(Ped p, out Weapon primary, out Weapon secondary) {
            primary = Weapon.Unarmed;
            secondary = Weapon.Unarmed;
            try {
                Weapon cur = p.Weapons.CurrentType;
                if (IsEquippableWeapon(cur)) {
                    primary = cur;
                }

                WeaponSlot[] prioritySlots = new WeaponSlot[] {
                    WeaponSlot.Rifle,
                    WeaponSlot.Shotgun,
                    WeaponSlot.SMG,
                    WeaponSlot.Sniper,
                    WeaponSlot.Handgun
                };

                for (int i = 0; i < prioritySlots.Length; i++) {
                    GTA.value.Weapon slotW = p.Weapons.inSlot(prioritySlots[i]);
                    if (slotW != null && slotW.isPresent && IsEquippableWeapon(slotW.Type)) {
                        if (primary == Weapon.Unarmed) {
                            primary = slotW.Type;
                        } else if (slotW.Type != primary && secondary == Weapon.Unarmed) {
                            secondary = slotW.Type;
                        }
                    }
                }
            } catch {
            }
        }


        private void TryHireGuardCore(GuardTier tier) {
            if (!HasFreeSlot()) return;
            if (IsPlayerInInterior()) {
                ShowMessage("Sal al exterior para contratar guardaespaldas.", 3200);
                return;
            }

            int cost = GetRecruitCostByTier(tier);
            if (!CanAfford(cost)) return;

            string modelStr = modelTroopStr;
            string roleName = "Guardaespaldas";
            int maxHp = healthTroop;
            int maxArm = armorTroop;
            int acc = accuracyTroop;
            bool helmet = helmetTroop;
            int sal = salaryTroop;
            int kits = 0;
            Weapon w1 = weaponTroop1;
            Weapon w2 = weaponTroop2;

            if (tier == GuardTier.Elite) {
                modelStr = modelEliteStr;
                roleName = "Elite";
                maxHp = healthElite;
                maxArm = armorElite;
                acc = accuracyElite;
                helmet = helmetElite;
                sal = salaryElite;
                kits = initialMedkits;
                w1 = weaponElite1;
                w2 = weaponElite2;
            } else if (tier == GuardTier.CombatMedic) {
                modelStr = modelCombatMedicStr;
                roleName = "Medico C.";
                maxHp = healthCombatMedic;
                maxArm = armorCombatMedic;
                acc = accuracyCombatMedic;
                helmet = helmetCombatMedic;
                sal = salaryCombatMedic;
                kits = Math.Min(10, initialMedkits + 1);
                w1 = weaponCombatMedic1;
                w2 = weaponCombatMedic2;
            } else if (tier == GuardTier.Heavy) {
                modelStr = modelHeavyStr;
                roleName = "Pesado";
                maxHp = healthHeavy;
                maxArm = armorHeavy;
                acc = accuracyHeavy;
                helmet = helmetHeavy;
                sal = salaryHeavy;
                kits = 0;
                w1 = weaponHeavy1;
                w2 = weaponHeavy2;
            } else if (tier == GuardTier.Sniper) {
                modelStr = modelSniperStr;
                roleName = "Francotirador";
                maxHp = healthSniper;
                maxArm = armorSniper;
                acc = accuracySniper;
                helmet = helmetSniper;
                sal = salarySniper;
                kits = 0;
                w1 = weaponSniper1;
                w2 = weaponSniper2;
            }

            Model model = ParseModel(modelStr, "M_Y_BOUNCER_02");
            if (!model.isValid) {
                model = new Model("M_Y_BOUNCER_02");
            }

            Vector3 spawnPos = Player.Character.Position.Around(3.0f);
            Ped spawned = SpawnPedWithFallback(model, spawnPos);
            if (!Exists(spawned)) {
                ShowMessage("No se pudo crear el guardaespaldas (no se cobro nada).", 3500);
                return;
            }

            try {
                spawned.CurrentRoom = Player.Character.CurrentRoom;
            } catch {
            }

            GuardContact contact = new GuardContact();
            contact.Id = nextContactId++;
            contact.Name = GenerateUniqueName(Gender.Male);
            contact.Tier = tier;
            contact.RoleName = roleName;
            contact.ModelHash = spawned.Model.Hash;
            contact.MaxHealth = maxHp;
            contact.Health = contact.MaxHealth;
            contact.MaxArmor = maxArm;
            contact.Armor = contact.MaxArmor;
            contact.Accuracy = acc;
            contact.Loyalty = initialLoyalty;
            contact.Helmet = helmet;
            contact.Salary = sal;
            contact.RecruitCost = cost;
            contact.Medkits = kits;
            contact.MaxMedkits = kits;
            contact.PrimaryWeapon = w1;
            contact.SecondaryWeapon = w2;
            contact.Ammo = GetInitialAmmoForWeapon(contact.PrimaryWeapon);
            contact.SecondaryAmmo = IsEquippableWeapon(contact.SecondaryWeapon) ? GetInitialAmmoForWeapon(contact.SecondaryWeapon) : 0;

            GiveGuardArsenal(spawned, contact, true);

            GuardEntry entry = ActivateGuardPed(spawned, contact, true);
            if (entry == null) {
                SafeDeletePed(spawned);
                ShowMessage("No se pudo registrar el guardaespaldas (no se cobro nada).", 3500);
                return;
            }
            entry.HudSpawnGraceMs = 500.0;

            Player.Money -= cost;
            AddContactToRosterIfFits(contact);
            SaveRosterIfEnabled();

            string extra = CanDoMedical(contact) ? (", " + kits + " botiquines") : "";
            ShowMessage(contact.Name + " (" + contact.RoleName + ", HP " + contact.MaxHealth + ", Chal " + contact.MaxArmor + extra + ") -$" + cost, 4000);
            GuardBanter(entry, PickBanter(BanterHiredLines), "GENERIC_THANKS");
        }

        private Ped SpawnPedWithFallback(Model model, Vector3 pos) {
            Ped spawned = null;
            if (model.isValid) {
                try {
                    spawned = World.CreatePed(model, pos, RelationshipGroup.Player);
                } catch {
                    spawned = null;
                }
            }

            if (!Exists(spawned)) {
                Model fallback = new Model("M_Y_BOUNCER_02");
                if (fallback.Hash != model.Hash) {
                    try {
                        spawned = World.CreatePed(fallback, pos, RelationshipGroup.Player);
                    } catch {
                        spawned = null;
                    }
                }
            }
            return spawned;
        }

        private GuardEntry ActivateGuardPed(Ped p, GuardContact contact, bool isFreshContract) {
            if (!Exists(p)) return null;

            p.isRequiredForMission = true;
            p.MaxHealth = contact.MaxHealth;

            if (isFreshContract) {
                p.Health = contact.MaxHealth;
                p.Armor = contact.MaxArmor;
                int actualMaxHp = p.Health;
                if (actualMaxHp >= 130) {
                    contact.MaxHealth = actualMaxHp;
                    contact.Health = actualMaxHp;
                } else {
                    contact.Health = contact.MaxHealth;
                }
                int actualMaxArm = p.Armor;
                if (actualMaxArm < 0) actualMaxArm = 0;
                contact.MaxArmor = actualMaxArm;
                contact.Armor = actualMaxArm;
            } else {
                int targetHp = ClampInt(contact.Health, 105, contact.MaxHealth);
                int targetArm = ClampInt(contact.Armor, 0, Math.Max(0, contact.MaxArmor));
                p.Health = targetHp;
                p.Armor = targetArm;
            }

            p.Money = 0;
            p.Accuracy = GetEffectiveAccuracy(contact);
            p.ForceHelmet(contact.Helmet);
            p.WillDoDrivebys = true;
            p.PriorityTargetForEnemies = true;
            p.DuckWhenAimedAtByGroupMember = false;
            p.CanSwitchWeapons = true;
            p.SetPathfinding(true, true, true);
            p.RelationshipGroup = RelationshipGroup.Player;
            p.ChangeRelationship(RelationshipGroup.Player, Relationship.Companion);
            p.CantBeDamagedByRelationshipGroup(RelationshipGroup.Player, true);
            p.AlwaysDiesOnLowHealth = false;
            try {
                GTA.Native.Function.Call("SET_CHAR_WILL_MOVE_WHEN_INJURED", p, false);
            } catch {
            }

            if (contact.Tier == GuardTier.Fireman) {
                try {
                    p.FireDamageMultiplier = 0.0f;
                    p.MakeProofTo(false, true, false, false, false);
                } catch {
                }
            }

            Blip b = null;
            try {
                b = p.AttachBlip();
                b.Friendly = true;
                b.Scale = 0.65f;
                b.Color = GetBlipColorForGuard(contact, currentTactic);
                b.Name = contact.Name + " (" + contact.RoleName + ")";
            } catch {
                b = null;
            }

            GuardEntry entry = new GuardEntry();
            entry.Contact = contact;
            entry.Ped = p;
            entry.Blip = b;
            activeGuards.Add(entry);

            ApplyTacticToGuard(entry, currentTactic);
            return entry;
        }

        private int GetMaxAmmoForWeapon(Weapon w) {
            string n = w.ToString();
            if (n.StartsWith("Handgun_")) return ammoMaxPistol;
            if (n.StartsWith("SMG_")) return ammoMaxSMG;
            if (n.StartsWith("Shotgun_")) return ammoMaxShotgun;
            if (n.StartsWith("SniperRifle_")) return ammoMaxSniper;
            if (n.StartsWith("Rifle_")) return ammoMaxRifle;
            return ammoMax;
        }

        private int GetInitialAmmoForWeapon(Weapon w) {
            int max = GetMaxAmmoForWeapon(w);
            return ClampInt((int)(max * 0.35f), 1, max);
        }

        private int GetPackAmmoForWeapon(Weapon w) {
            int max = GetMaxAmmoForWeapon(w);
            return ClampInt(Math.Max(ammoPerPurchase, (int)(max * 0.45f)), 1, max);
        }

        private int GetWeaponRank(Weapon w) {
            string n = w.ToString();
            if (n.StartsWith("Rifle_")) return 5;
            if (n.StartsWith("SniperRifle_")) return 4;
            if (n.StartsWith("Shotgun_")) return 3;
            if (n.StartsWith("SMG_")) return 2;
            if (n.StartsWith("Handgun_")) return 1;
            return 0;
        }

        private void EnsureArsenalFromLegacy(GuardContact c) {
            if (c == null) return;
            if (c.Arsenal == null) c.Arsenal = new List<GuardWeapon>();
            if (c.Arsenal.Count > 0) return;
            if (IsEquippableWeapon(c.PrimaryWeapon)) c.Arsenal.Add(new GuardWeapon(c.PrimaryWeapon, c.Ammo));
            if (IsEquippableWeapon(c.SecondaryWeapon) && c.SecondaryWeapon != c.PrimaryWeapon) c.Arsenal.Add(new GuardWeapon(c.SecondaryWeapon, c.SecondaryAmmo));
        }

        private GuardWeapon FindArsenalWeapon(GuardContact c, Weapon w) {
            if (c == null || c.Arsenal == null) return null;
            for (int i = 0; i < c.Arsenal.Count; i++) {
                if (c.Arsenal[i] != null && c.Arsenal[i].Type == w) return c.Arsenal[i];
            }
            return null;
        }

        private void SyncPrimarySecondary(GuardContact c) {
            if (c == null) return;
            EnsureArsenalFromLegacy(c);
            Weapon best = Weapon.Unarmed;
            Weapon second = Weapon.Unarmed;
            int bestRank = -1;
            int secondRank = -1;
            GuardWeapon bestGw = null;
            GuardWeapon secondGw = null;
            for (int i = 0; i < c.Arsenal.Count; i++) {
                GuardWeapon gw = c.Arsenal[i];
                if (gw == null || !IsEquippableWeapon(gw.Type)) continue;
                int rank = GetWeaponRank(gw.Type);
                if (rank > bestRank) {
                    second = best; secondRank = bestRank; secondGw = bestGw;
                    best = gw.Type; bestRank = rank; bestGw = gw;
                } else if (rank > secondRank && gw.Type != best) {
                    second = gw.Type; secondRank = rank; secondGw = gw;
                }
            }
            c.PrimaryWeapon = best;
            c.SecondaryWeapon = second;
            if (bestGw != null) c.Ammo = bestGw.Ammo;
            if (secondGw != null) c.SecondaryAmmo = secondGw.Ammo;
        }

        private bool AddWeaponToArsenal(GuardContact c, Weapon w, int ammo) {
            if (c == null || !IsEquippableWeapon(w)) return false;
            EnsureArsenalFromLegacy(c);
            GuardWeapon existing = FindArsenalWeapon(c, w);
            if (existing != null) {
                existing.Ammo = ClampInt(existing.Ammo + ammo, 0, GetMaxAmmoForWeapon(w));
                SyncPrimarySecondary(c);
                return true;
            }
            if (c.Arsenal.Count >= maxArsenal) return false;
            c.Arsenal.Add(new GuardWeapon(w, ClampInt(ammo, 0, GetMaxAmmoForWeapon(w))));
            SyncPrimarySecondary(c);
            return true;
        }

        private int RemoveWeaponFromArsenal(GuardContact c, Weapon w) {
            if (c == null || c.Arsenal == null) return 0;
            int ammo = 0;
            for (int i = c.Arsenal.Count - 1; i >= 0; i--) {
                if (c.Arsenal[i] != null && c.Arsenal[i].Type == w) {
                    ammo = c.Arsenal[i].Ammo;
                    c.Arsenal.RemoveAt(i);
                }
            }
            SyncPrimarySecondary(c);
            return ammo;
        }

        private void GiveGuardArsenal(Ped p, GuardContact c, bool selectPrimary) {
            if (!Exists(p) || c == null) return;
            EnsureArsenalFromLegacy(c);
            bool selected = false;
            for (int i = 0; i < c.Arsenal.Count; i++) {
                GuardWeapon gw = c.Arsenal[i];
                if (gw == null || !IsEquippableWeapon(gw.Type)) continue;
                bool sel = selectPrimary && !selected && gw.Type == c.PrimaryWeapon;
                GiveWeaponWithAmmo(p, gw.Type, sel, gw.Ammo);
                if (sel) selected = true;
            }
            if (IsEquippableWeapon(c.MeleeWeapon)) {
                GiveWeaponWithAmmo(p, c.MeleeWeapon, false, 1);
            }
            if (selectPrimary && !selected) {
                try { if (IsEquippableWeapon(c.PrimaryWeapon)) p.Weapons.Select(c.PrimaryWeapon); } catch { }
            }
        }

        private void SaveGuardArsenalAmmo(GuardEntry g) {
            if (g == null || g.Contact == null) return;
            EnsureArsenalFromLegacy(g.Contact);
            for (int i = 0; i < g.Contact.Arsenal.Count; i++) {
                GuardWeapon gw = g.Contact.Arsenal[i];
                if (gw == null) continue;
                int a = ReadWeaponAmmoRaw(g.Ped, gw.Type);
                if (a >= 0) gw.Ammo = a;
            }
            SyncPrimarySecondary(g.Contact);
        }

        private string BuildArsenalSummary(GuardContact c) {
            if (c == null) return "-";
            EnsureArsenalFromLegacy(c);
            List<string> parts = new List<string>();
            for (int i = 0; i < c.Arsenal.Count; i++) {
                if (c.Arsenal[i] == null) continue;
                parts.Add(GetShortWeaponName(c.Arsenal[i].Type));
            }
            if (IsEquippableWeapon(c.MeleeWeapon)) parts.Add(GetShortWeaponName(c.MeleeWeapon));
            return parts.Count == 0 ? "-" : string.Join(", ", parts.ToArray());
        }

        private string BuildArsenalString(GuardContact c) {
            if (c == null || c.Arsenal == null) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < c.Arsenal.Count; i++) {
                GuardWeapon gw = c.Arsenal[i];
                if (gw == null || !IsEquippableWeapon(gw.Type)) continue;
                if (sb.Length > 0) sb.Append("|");
                sb.Append(gw.Type.ToString()).Append(":").Append(gw.Ammo);
            }
            return sb.ToString();
        }

        private List<GuardWeapon> ParseArsenal(string val) {
            List<GuardWeapon> list = new List<GuardWeapon>();
            if (string.IsNullOrEmpty(val)) return list;
            string[] parts = val.Split(new char[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length && list.Count < 7; i++) {
                string[] kv = parts[i].Split(':');
                if (kv.Length < 1) continue;
                Weapon w = ParseWeapon(kv[0].Trim(), Weapon.Unarmed);
                if (!IsEquippableWeapon(w)) continue;
                int ammo = 0;
                if (kv.Length > 1) int.TryParse(kv[1].Trim(), out ammo);
                list.Add(new GuardWeapon(w, ClampInt(ammo, 0, GetMaxAmmoForWeapon(w))));
            }
            return list;
        }

        private void GiveWeaponWithAmmo(Ped p, Weapon w, bool select) {
            GiveWeaponWithAmmo(p, w, select, enableLimitedAmmo ? GetInitialAmmoForWeapon(w) : 30000);
        }

        private void GiveWeaponWithAmmo(Ped p, Weapon w, bool select, int ammo) {
            if (!Exists(p)) return;
            if (!IsEquippableWeapon(w)) return;
            try {
                GTA.value.Weapon slot = p.Weapons.FromType(w);
                if (slot == null) return;
                slot.Ammo = enableLimitedAmmo ? ClampInt(ammo, 0, GetMaxAmmoForWeapon(w)) : 30000;
                if (select) {
                    p.Weapons.Select(w);
                }
            } catch {
            }
        }

        private void ApplyWeaponAmmo(Ped p, Weapon w, int ammo) {
            if (!enableLimitedAmmo || !Exists(p)) return;
            if (!IsEquippableWeapon(w)) return;
            try {
                GTA.value.Weapon slot = p.Weapons.FromType(w);
                if (slot != null && slot.isPresent) {
                    slot.Ammo = ClampInt(ammo, 0, GetMaxAmmoForWeapon(w));
                }
            } catch {
            }
        }

        private int ReadWeaponAmmo(Ped p, Weapon w) {
            if (!enableLimitedAmmo) return -1;
            return ReadWeaponAmmoRaw(p, w);
        }

        private int ReadWeaponAmmoRaw(Ped p, Weapon w) {
            if (!Exists(p)) return -1;
            if (!IsEquippableWeapon(w)) return -1;
            try {
                GTA.value.Weapon slot = p.Weapons.FromType(w);
                if (slot == null || !slot.isPresent) return -1;
                return Math.Max(0, slot.Ammo);
            } catch {
                return -1;
            }
        }

        private Ped FindRecruitCandidate() {
            Ped playerPed = Player.Character;
            float maxDist = Math.Max(recruitRadius, 15.0f);

            try {
                Ped targeted = Player.GetTargetedPed();
                if (IsValidRecruitCandidate(targeted) && targeted.Position.DistanceTo(playerPed.Position) <= maxDist) {
                    return targeted;
                }
            } catch {
            }

            // Fallback nativo: algunos casos no devuelven GetTargetedPed() pero si apuntan.
            try {
                Ped[] nearby = World.GetPeds(playerPed.Position, maxDist);
                if (nearby != null) {
                    for (int i = 0; i < nearby.Length; i++) {
                        Ped p = nearby[i];
                        if (!IsValidRecruitCandidate(p)) continue;
                        if (p.Position.DistanceTo(playerPed.Position) > maxDist) continue;
                        bool aiming = false;
                        try {
                            int playerId = GTA.Native.Function.Call<int>("GET_PLAYER_ID");
                            aiming = GTA.Native.Function.Call<bool>("IS_PLAYER_FREE_AIMING_AT_CHAR", playerId, p);
                            if (!aiming) aiming = GTA.Native.Function.Call<bool>("IS_PLAYER_TARGETTING_CHAR", playerId, p);
                        } catch { }
                        if (aiming) return p;
                    }
                }
            } catch {
            }

            // Sin fallback al mas cercano: el reclutamiento requiere apuntar al objetivo.
            return null;
        }

        private bool IsValidRecruitCandidate(Ped p) {
            if (!Exists(p)) return false;
            if (p.Equals(Player.Character)) return false;
            if (p.isDead) return false;
            if (IsGuardActive(p)) return false;
            if (Player.Group.isMember(p)) return false;
            return true;
        }

        private GuardEntry FindGuardByPed(Ped p) {
            if (!Exists(p)) return null;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (g != null && Exists(g.Ped) && IsSamePed(g.Ped, p)) return g;
            }
            return null;
        }

        private bool IsGuardActive(Ped p) {
            return FindGuardByPed(p) != null;
        }

        private GuardEntry FindClosestActiveGuard(Vector3 origin) {
            GuardEntry best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!Exists(g.Ped) || g.Ped.isDead) continue;
                float d = g.Ped.Position.DistanceTo(origin);
                if (d < bestDist) {
                    bestDist = d;
                    best = g;
                }
            }
            return best;
        }

        private GuardEntry FindTargetedOrClosestGuard() {
            try {
                Ped targeted = Player.GetTargetedPed();
                GuardEntry g = FindGuardByPed(targeted);
                if (g != null && !g.Ped.isDead) return g;
            } catch {
            }
            return FindClosestActiveGuard(Player.Character.Position);
        }

        private bool IsContactActive(GuardContact c) {
            for (int i = 0; i < activeGuards.Count; i++) {
                if (activeGuards[i].Contact == c) return true;
            }
            return false;
        }

        #endregion

        #region Agenda y persistencia

        private bool IsIncapacitated(GuardContact c) {
            if (c == null) return false;
            return c.IncapacitatedUntilUtcTicks > DateTime.UtcNow.Ticks;
        }

        private TimeSpan GetIncapacitatedRemaining(GuardContact c) {
            if (c == null) return TimeSpan.Zero;
            long ticks = c.IncapacitatedUntilUtcTicks - DateTime.UtcNow.Ticks;
            if (ticks <= 0) return TimeSpan.Zero;
            return new TimeSpan(ticks);
        }

        private string FormatRemaining(TimeSpan ts) {
            if (ts.TotalSeconds < 0) ts = TimeSpan.Zero;
            int totalMinutes = (int)Math.Floor(ts.TotalMinutes);
            int seconds = ts.Seconds;
            return totalMinutes.ToString("00") + ":" + seconds.ToString("00");
        }

        private void UpdateIncapacitatedRecoveries() {
            if (roster == null || roster.Count == 0) return;
            long now = DateTime.UtcNow.Ticks;
            for (int i = 0; i < roster.Count; i++) {
                GuardContact c = roster[i];
                if (c == null) continue;
                if (c.IncapacitatedUntilUtcTicks > 0 && c.IncapacitatedUntilUtcTicks <= now) {
                    c.IncapacitatedUntilUtcTicks = 0;
                    ShowMessage(c.Name + " ya esta disponible para llamar.", 3500);
                }
            }
        }

        private void SetIncapacitated(GuardContact c, int minutes) {
            if (c == null) return;
            if (minutes <= 0) {
                c.IncapacitatedUntilUtcTicks = 0;
                return;
            }
            c.IncapacitatedUntilUtcTicks = DateTime.UtcNow.AddMinutes(minutes).Ticks;
        }

        private void ShowIncapacitatedMessage(GuardContact c) {
            if (c == null) return;
            ShowMessage(c.Name + " esta incapacitado. Disponible en " + FormatRemaining(GetIncapacitatedRemaining(c)) + ".", 3500);
        }

        private string BuildContactWeaponsText(GuardContact c) {
            if (c == null) return "Sin arma";
            string armas = BuildArsenalSummary(c);
            return armas == "-" ? "Sin arma" : armas;
        }

        private List<GuardContact> GetReserveContacts() {
            List<GuardContact> res = new List<GuardContact>();
            for (int i = 0; i < roster.Count; i++) {
                if (!IsContactActive(roster[i]) && roster[i] != callingContact) {
                    res.Add(roster[i]);
                }
            }
            return res;
        }

        private void AddContactToRosterIfFits(GuardContact c) {
            if (!enablePersistence) return;
            if (roster.Contains(c)) return;
            if (roster.Count >= maxContacts) {
                for (int i = 0; i < roster.Count; i++) {
                    if (!IsContactActive(roster[i])) {
                        roster.RemoveAt(i);
                        break;
                    }
                }
            }
            if (roster.Count < maxContacts) {
                roster.Add(c);
            }
        }

        private void CycleSelectedReserveContact() {
            List<GuardContact> res = GetReserveContacts();
            if (res.Count == 0) {
                ShowMessage("Agenda vacia (no hay sobrevivientes en reserva).", 3000);
                return;
            }
            selectedReserveIndex = (selectedReserveIndex + 1) % res.Count;
            GuardContact c = res[selectedReserveIndex];
            string extra = CanDoMedical(c) ? (" | Kits " + c.Medkits + "/" + c.MaxMedkits) : "";
            ShowMessage("Agenda [" + (selectedReserveIndex + 1) + "/" + res.Count + "]: " + c.Name + " (" + c.RoleName + ") | HP " + c.Health + "/" + c.MaxHealth + " Chal " + c.Armor + extra + " | " + GetShortWeaponName(c.PrimaryWeapon), 4500);
        }

        private void RemoveSelectedReserveContact() {
            List<GuardContact> res = GetReserveContacts();
            if (res.Count == 0) {
                ShowMessage("No hay contactos en reserva para borrar.", 2500);
                return;
            }
            if (selectedReserveIndex >= res.Count) selectedReserveIndex = 0;
            GuardContact c = res[selectedReserveIndex];
            roster.Remove(c);
            SaveRosterIfEnabled();
            selectedReserveIndex = 0;
            ShowMessage(c.Name + " eliminado de tu agenda.", 3000);
        }

        private void StartCallSelectedContact() {
            if (!enablePersistence) {
                ShowMessage("La agenda de sobrevivientes esta desactivada en el INI.", 3000);
                return;
            }
            if (callPending) {
                ShowMessage("Ya estas llamando a " + (callingContact != null ? callingContact.Name : "un contacto") + "...", 2000);
                return;
            }
            if (!HasFreeSlot()) return;
            if (IsPlayerInInterior()) {
                ShowMessage("Sal al exterior para llamar a un contacto.", 3200);
                return;
            }

            List<GuardContact> res = GetReserveContacts();
            if (res.Count == 0) {
                ShowMessage("No tienes contactos sobrevivientes en reserva.", 3000);
                return;
            }

            if (costRecall > 0 && !CanAfford(costRecall)) return;

            if (selectedReserveIndex >= res.Count) selectedReserveIndex = 0;
            GuardContact selected = res[selectedReserveIndex];
            if (IsIncapacitated(selected)) {
                ShowIncapacitatedMessage(selected);
                return;
            }
            callingContact = selected;
            callPending = true;
            callRemainingMs = 2000.0;

            try {
                if (!Player.Character.isInVehicle()) {
                    Player.Character.Task.UseMobilePhone(2000);
                }
            } catch {
            }

            ShowMessage("Llamando a " + callingContact.Name + " (" + callingContact.RoleName + ")...", 2200);
        }

        private void CompletePendingCall() {
            GuardContact c = callingContact;
            callPending = false;
            callRemainingMs = 0.0;
            callingContact = null;

            if (c == null) return;
            if (!Player.isPlaying || !Exists(Player.Character) || !Player.Character.isAlive) return;
            if (!HasFreeSlot()) return;
            if (IsPlayerInInterior()) {
                ShowMessage("Llamada cancelada: sal al exterior para recibir a " + c.Name + ".", 3500);
                return;
            }
            if (costRecall > 0 && !CanAfford(costRecall)) return;

            Vector3 spawnPos = FindRecallSpawnPosition(Player.Character.Position);
            Model model = new Model(c.ModelHash);
            Ped spawned = SpawnPedWithFallback(model, spawnPos);
            if (!Exists(spawned)) {
                ShowMessage(c.Name + " no pudo llegar (intenta en otro sitio).", 3000);
                return;
            }

            try {
                spawned.CurrentRoom = Player.Character.CurrentRoom;
            } catch {
            }

            GiveGuardArsenal(spawned, c, true);

            GuardEntry entry = ActivateGuardPed(spawned, c, false);
            if (entry == null) {
                SafeDeletePed(spawned);
                ShowMessage("No se pudo llamar a " + c.Name + ".", 3000);
                return;
            }
            entry.HudSpawnGraceMs = 500.0;

            if (costRecall > 0) {
                Player.Money -= costRecall;
            }

            try {
                if (spawnPos.DistanceTo(Player.Character.Position) > 6.0f && currentTactic == TacticMode.Follow) {
                    spawned.Task.RunTo(Player.Character.Position);
                }
            } catch {
            }

            string costText = (costRecall > 0) ? (" (-$" + costRecall + ")") : "";
            string kitText = CanDoMedical(c) ? (" | Kits " + c.Medkits + "/" + c.MaxMedkits) : "";
            ShowMessage(c.Name + " llego" + costText + " | HP " + c.Health + "/" + c.MaxHealth + " Chal " + c.Armor + kitText + " | " + GetShortWeaponName(c.PrimaryWeapon), 4200);
            GuardBanter(entry, PickBanter(BanterHiredLines), "GENERIC_HI");
            selectedReserveIndex = 0;
        }

        private void CancelPendingCall() {
            callPending = false;
            callRemainingMs = 0.0;
            callingContact = null;
        }

        private Vector3 FindRecallSpawnPosition(Vector3 playerPos) {
            try {
                Vector3 candidate = playerPos.Around(14.0f);
                Vector3 pavement = World.GetNextPositionOnPavement(candidate);
                float d = pavement.DistanceTo(playerPos);
                if (d >= 5.0f && d <= 26.0f && Math.Abs(pavement.Z - playerPos.Z) <= 5.0f) {
                    return pavement;
                }
            } catch {
            }
            return playerPos.Around(4.0f);
        }

        private void SyncGuardAmmoFromPed(GuardEntry g) {
            if (!enableLimitedAmmo || g == null || !Exists(g.Ped) || g.Ped.isDead) return;
            try {
                EnsureArsenalFromLegacy(g.Contact);
                for (int i = 0; i < g.Contact.Arsenal.Count; i++) {
                    GuardWeapon gw = g.Contact.Arsenal[i];
                    if (gw == null) continue;
                    int a = ReadWeaponAmmo(g.Ped, gw.Type);
                    if (a >= 0) gw.Ammo = Math.Min(a, GetMaxAmmoForWeapon(gw.Type));
                }
                SyncPrimarySecondary(g.Contact);
            } catch { }
        }

        private void SyncActiveContacts() {
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!Exists(g.Ped) || g.Ped.isDead) continue;
                try {
                    int hp = g.Ped.Health;
                    if (hp >= 105) {
                        g.Contact.Health = Math.Min(hp, g.Contact.MaxHealth);
                    }
                    int arm = g.Ped.Armor;
                    if (arm >= 0) {
                        g.Contact.Armor = Math.Min(arm, Math.Max(0, g.Contact.MaxArmor));
                    }
                    SyncGuardAmmoFromPed(g);
                } catch {
                }
            }
        }

        private void SyncActiveContactsAndSave() {
            // Compatibilidad interna: no escribir a disco fuera del guardado del juego.
            if (!enablePersistence) return;
            SyncActiveContacts();
        }

        private void SaveRosterIfEnabled() {
            // Persistencia en disco solo cuando el juego guarda partida (autosave/casa).
            // Aqui solo sincronizamos datos en memoria.
            if (!enablePersistence) return;
            SyncActiveContacts();
        }

        private void InitSaveMonitor() {
            saveWatchDirs.Clear();
            try {
                // Ruta OneDrive indicada por el usuario
                saveWatchDirs.Add(@"C:\Users\luism\OneDrive\Documents\Rockstar Games\GTA IV");

                string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (!string.IsNullOrEmpty(docs)) {
                    saveWatchDirs.Add(Path.Combine(docs, @"Rockstar Games\GTA IV"));
                }

                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (!string.IsNullOrEmpty(localApp)) {
                    saveWatchDirs.Add(Path.Combine(localApp, @"Rockstar Games\GTA IV"));
                }

                // Expandir a subcarpetas hasta 2 niveles (incluyendo Profiles\<ProfileID>\SGTA4xx y savegames).
                List<string> expanded = new List<string>();
                for (int i = 0; i < saveWatchDirs.Count; i++) {
                    string baseDir = saveWatchDirs[i];
                    AddSaveWatchDir(expanded, baseDir);
                    AddSaveWatchDir(expanded, Path.Combine(baseDir, "savegames"));
                    AddSaveWatchDir(expanded, Path.Combine(baseDir, "Profiles"));

                    try {
                        if (Directory.Exists(baseDir)) {
                            string[] subs = Directory.GetDirectories(baseDir);
                            for (int s = 0; s < subs.Length; s++) {
                                string sub = subs[s];
                                AddSaveWatchDir(expanded, sub);
                                AddSaveWatchDir(expanded, Path.Combine(sub, "savegames"));
                                try {
                                    string[] sub2 = Directory.GetDirectories(sub);
                                    for (int s2 = 0; s2 < sub2.Length; s2++) {
                                        AddSaveWatchDir(expanded, sub2[s2]);
                                    }
                                } catch {
                                }
                            }
                        }
                    } catch {
                    }
                }
                saveWatchDirs = expanded;

                lastKnownGameSaveWriteUtc = GetLatestGameSaveWriteUtc();
                saveMonitorInitialized = true;
            } catch {
                saveMonitorInitialized = true;
            }
        }

        private void AddSaveWatchDir(List<string> list, string dir) {
            try {
                if (string.IsNullOrEmpty(dir)) return;
                string full = Path.GetFullPath(dir);
                if (!Directory.Exists(full)) return;
                for (int i = 0; i < list.Count; i++) {
                    if (string.Equals(list[i], full, StringComparison.OrdinalIgnoreCase)) return;
                }
                list.Add(full);
            } catch {
            }
        }

        private DateTime GetLatestGameSaveWriteUtc() {
            DateTime latest = DateTime.MinValue;
            for (int i = 0; i < saveWatchDirs.Count; i++) {
                string dir = saveWatchDirs[i];
                try {
                    if (!Directory.Exists(dir)) continue;
                    string[] files = Directory.GetFiles(dir);
                    for (int f = 0; f < files.Length; f++) {
                        string name = Path.GetFileName(files[f]);
                        // GTA IV save files suelen llamarse SGTA4xx; aceptamos tambien otros por si acaso.
                        bool looksSave = (name != null && name.ToUpperInvariant().StartsWith("SGTA"));
                        if (!looksSave) continue;
                        DateTime wt = File.GetLastWriteTimeUtc(files[f]);
                        if (wt > latest) latest = wt;
                    }
                } catch {
                }
            }
            return latest;
        }

        private void CheckGameSaveAndPersist(double deltaMs) {
            if (!enablePersistence) return;
            if (!saveMonitorInitialized) InitSaveMonitor();

            saveCheckElapsedMs += deltaMs;
            if (saveCheckElapsedMs < 2000.0) return;
            saveCheckElapsedMs = 0.0;

            DateTime latest = GetLatestGameSaveWriteUtc();
            if (latest == DateTime.MinValue) return;

            if (lastKnownGameSaveWriteUtc == DateTime.MinValue) {
                lastKnownGameSaveWriteUtc = latest;
                return;
            }

            if (latest > lastKnownGameSaveWriteUtc) {
                lastKnownGameSaveWriteUtc = latest;
                try {
                    SyncActiveContacts();
                    SaveRoster();
                    ShowMessage("Agenda guardada con la partida.", 1800);
                } catch {
                }
            }
        }

        private void SaveRoster() {
            try {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("; Agenda persistente de PaidBodyguards (no editar mientras juegas)");
                sb.AppendLine("[Meta]");
                sb.AppendLine("NextId=" + nextContactId);
                sb.AppendLine();

                for (int i = 0; i < roster.Count; i++) {
                    GuardContact c = roster[i];
                    sb.AppendLine("[Contacto_" + i + "]");
                    sb.AppendLine("Id=" + c.Id);
                    sb.AppendLine("Name=" + SanitizeValue(c.Name));
                    sb.AppendLine("Tier=" + c.Tier.ToString());
                    sb.AppendLine("RoleName=" + SanitizeValue(c.RoleName));
                    sb.AppendLine("ModelHash=" + c.ModelHash);
                    sb.AppendLine("Health=" + c.Health);
                    sb.AppendLine("MaxHealth=" + c.MaxHealth);
                    sb.AppendLine("Armor=" + c.Armor);
                    sb.AppendLine("MaxArmor=" + c.MaxArmor);
                    sb.AppendLine("Accuracy=" + c.Accuracy);
                    sb.AppendLine("Helmet=" + (c.Helmet ? "true" : "false"));
                    sb.AppendLine("Salary=" + c.Salary);
                    sb.AppendLine("RecruitCost=" + c.RecruitCost);
                    sb.AppendLine("Medkits=" + c.Medkits);
                    sb.AppendLine("MaxMedkits=" + c.MaxMedkits);
                    sb.AppendLine("Ammo=" + c.Ammo);
                    sb.AppendLine("SecondaryAmmo=" + c.SecondaryAmmo);
                    sb.AppendLine("PrimaryWeapon=" + c.PrimaryWeapon.ToString());
                    sb.AppendLine("SecondaryWeapon=" + c.SecondaryWeapon.ToString());
                    sb.AppendLine("MeleeWeapon=" + c.MeleeWeapon.ToString());
                    EnsureArsenalFromLegacy(c);
                    sb.AppendLine("Arsenal=" + BuildArsenalString(c));
                    sb.AppendLine("IncapacitatedUntilUtcTicks=" + c.IncapacitatedUntilUtcTicks.ToString());
                    sb.AppendLine("Level=" + ClampInt(c.Level, 1, maxLevel));
                    sb.AppendLine("XP=" + Math.Max(0, c.XP));
                    sb.AppendLine("Loyalty=" + ClampInt(c.Loyalty, 0, 100));
                    sb.AppendLine("Kills=" + Math.Max(0, c.Kills));
                    sb.AppendLine("Knockdowns=" + Math.Max(0, c.Knockdowns));
                    sb.AppendLine("HealsDone=" + Math.Max(0, c.HealsDone));
                    sb.AppendLine("TimesDowned=" + Math.Max(0, c.TimesDowned));
                    sb.AppendLine();
                }

                for (int i = 0; i < fallenRoster.Count; i++) {
                    FallenGuardRecord f = fallenRoster[i];
                    sb.AppendLine("[Caido_" + i + "]");
                    sb.AppendLine("Name=" + SanitizeValue(f.Name));
                    sb.AppendLine("RoleName=" + SanitizeValue(f.RoleName));
                    sb.AppendLine("Tier=" + f.Tier.ToString());
                    sb.AppendLine("Level=" + ClampInt(f.Level, 1, maxLevel));
                    sb.AppendLine("XP=" + Math.Max(0, f.XP));
                    sb.AppendLine("MaxHealth=" + f.MaxHealth);
                    sb.AppendLine("MaxArmor=" + f.MaxArmor);
                    sb.AppendLine("Accuracy=" + ClampInt(f.Accuracy, 0, 100));
                    sb.AppendLine("Loyalty=" + ClampInt(f.Loyalty, 0, 100));
                    sb.AppendLine("Kills=" + Math.Max(0, f.Kills));
                    sb.AppendLine("Knockdowns=" + Math.Max(0, f.Knockdowns));
                    sb.AppendLine("HealsDone=" + Math.Max(0, f.HealsDone));
                    sb.AppendLine("TimesDowned=" + Math.Max(0, f.TimesDowned));
                    sb.AppendLine("WeaponsSummary=" + SanitizeValue(f.WeaponsSummary));
                    sb.AppendLine("FallenDate=" + SanitizeValue(f.FallenDate));
                    sb.AppendLine();
                }

                File.WriteAllText(rosterPath, sb.ToString(), Encoding.ASCII);
            } catch {
            }
        }

        private void LoadRoster() {
            roster.Clear();
            fallenRoster.Clear();
            if (!File.Exists(rosterPath)) return;

            try {
                string[] lines = File.ReadAllText(rosterPath, Encoding.ASCII).Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None);
                string section = "";
                GuardContact current = null;
                FallenGuardRecord currentFallen = null;

                for (int i = 0; i < lines.Length; i++) {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line.StartsWith(";")) continue;

                    if (line.StartsWith("[") && line.EndsWith("]")) {
                        if (current != null && current.ModelHash != 0) {
                            roster.Add(current);
                        }
                        if (currentFallen != null && !string.IsNullOrEmpty(currentFallen.Name)) {
                            fallenRoster.Add(currentFallen);
                        }
                        current = null;
                        currentFallen = null;
                        section = line.Substring(1, line.Length - 2).Trim();
                        if (section.StartsWith("Contacto_")) {
                            current = new GuardContact();
                            current.Name = "Contacto";
                            current.Tier = GuardTier.Civilian;
                            current.RoleName = "Civil";
                            current.MaxHealth = healthCivilian;
                            current.Health = healthCivilian;
                            current.Ammo = ammoInitial;
                            current.SecondaryAmmo = Math.Max(0, ammoInitial / 2);
                            current.PrimaryWeapon = Weapon.Unarmed;
                            current.SecondaryWeapon = Weapon.Unarmed;
                            current.Level = 1;
                            current.XP = 0;
                            current.Loyalty = initialLoyalty;
                            current.Kills = 0;
                            current.Knockdowns = 0;
                            current.HealsDone = 0;
                            current.TimesDowned = 0;
                        } else if (section.StartsWith("Caido_")) {
                            currentFallen = new FallenGuardRecord();
                        }
                        continue;
                    }

                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();

                    if (section == "Meta" && key == "NextId") {
                        int parsedId;
                        if (int.TryParse(val, out parsedId) && parsedId > 0) {
                            nextContactId = parsedId;
                        }
                    } else if (current != null) {
                        ApplyContactField(current, key, val);
                    } else if (currentFallen != null) {
                        ApplyFallenField(currentFallen, key, val);
                    }
                }

                if (current != null && current.ModelHash != 0) {
                    roster.Add(current);
                }
                if (currentFallen != null && !string.IsNullOrEmpty(currentFallen.Name)) {
                    fallenRoster.Add(currentFallen);
                }

                for (int i = 0; i < roster.Count; i++) {
                    GuardContact c = roster[i];
                    if (c.RecruitCost <= 0) {
                        c.RecruitCost = GetRecruitCostByTier(c.Tier);
                    }
                    if (CanDoMedical(c) && c.MaxMedkits <= 0) {
                        c.MaxMedkits = initialMedkits;
                    }
                    // Compatibilidad: rosters viejos sin Arsenal.
                    EnsureArsenalFromLegacy(c);
                }

                for (int i = 0; i < roster.Count; i++) {
                    if (roster[i].Id >= nextContactId) {
                        nextContactId = roster[i].Id + 1;
                    }
                }
            } catch {
            }
        }

        private void ApplyContactField(GuardContact c, string key, string val) {
            int n;
            bool b;
            switch (key) {
                case "Id":
                    if (int.TryParse(val, out n)) c.Id = n;
                    break;
                case "Name":
                    if (val.Length > 0) c.Name = val;
                    break;
                case "Tier":
                    try {
                        c.Tier = (GuardTier)Enum.Parse(typeof(GuardTier), val, true);
                    } catch {
                    }
                    break;
                case "RoleName":
                    if (val.Length > 0) c.RoleName = val;
                    break;
                case "ModelHash":
                    if (int.TryParse(val, out n)) c.ModelHash = n;
                    break;
                case "Health":
                    if (int.TryParse(val, out n)) c.Health = Math.Max(105, n);
                    break;
                case "MaxHealth":
                    if (int.TryParse(val, out n)) c.MaxHealth = ClampInt(n, 130, 2000);
                    break;
                case "Armor":
                    if (int.TryParse(val, out n)) c.Armor = ClampInt(n, 0, 200);
                    break;
                case "MaxArmor":
                    if (int.TryParse(val, out n)) c.MaxArmor = ClampInt(n, 0, 200);
                    break;
                case "Accuracy":
                    if (int.TryParse(val, out n)) c.Accuracy = ClampInt(n, 0, 100);
                    break;
                case "Helmet":
                    if (bool.TryParse(val, out b)) c.Helmet = b;
                    break;
                case "Salary":
                    if (int.TryParse(val, out n)) c.Salary = Math.Max(0, n);
                    break;
                case "RecruitCost":
                    if (int.TryParse(val, out n)) c.RecruitCost = Math.Max(0, n);
                    break;
                case "Medkits":
                    if (int.TryParse(val, out n)) c.Medkits = ClampInt(n, 0, 10);
                    break;
                case "MaxMedkits":
                    if (int.TryParse(val, out n)) c.MaxMedkits = ClampInt(n, 0, 10);
                    break;
                case "Ammo":
                    if (int.TryParse(val, out n)) c.Ammo = ClampInt(n, 0, ammoMax);
                    break;
                case "SecondaryAmmo":
                    if (int.TryParse(val, out n)) c.SecondaryAmmo = ClampInt(n, 0, ammoMax);
                    break;
                case "PrimaryWeapon":
                    c.PrimaryWeapon = ParseWeapon(val, Weapon.Unarmed);
                    break;
                case "SecondaryWeapon":
                    c.SecondaryWeapon = ParseWeapon(val, Weapon.Unarmed);
                    break;
                case "MeleeWeapon":
                    c.MeleeWeapon = ParseWeapon(val, Weapon.Unarmed);
                    break;
                case "Arsenal":
                    c.Arsenal = ParseArsenal(val);
                    break;
                case "IncapacitatedUntilUtcTicks":
                    long incap = 0;
                    if (long.TryParse(val, out incap)) c.IncapacitatedUntilUtcTicks = incap;
                    break;
                case "Level":
                    if (int.TryParse(val, out n)) c.Level = ClampInt(n, 1, maxLevel);
                    break;
                case "XP":
                    if (int.TryParse(val, out n)) c.XP = Math.Max(0, n);
                    break;
                case "Loyalty":
                    if (int.TryParse(val, out n)) c.Loyalty = ClampInt(n, 0, 100);
                    break;
                case "Kills":
                    if (int.TryParse(val, out n)) c.Kills = Math.Max(0, n);
                    break;
                case "Knockdowns":
                    if (int.TryParse(val, out n)) c.Knockdowns = Math.Max(0, n);
                    break;
                case "HealsDone":
                    if (int.TryParse(val, out n)) c.HealsDone = Math.Max(0, n);
                    break;
                case "TimesDowned":
                    if (int.TryParse(val, out n)) c.TimesDowned = Math.Max(0, n);
                    break;
            }
        }

        private void ApplyFallenField(FallenGuardRecord f, string key, string val) {
            int n;
            switch (key) {
                case "Name": if (val.Length > 0) f.Name = val; break;
                case "RoleName": if (val.Length > 0) f.RoleName = val; break;
                case "Tier":
                    try { f.Tier = (GuardTier)Enum.Parse(typeof(GuardTier), val, true); } catch { }
                    break;
                case "Level": if (int.TryParse(val, out n)) f.Level = ClampInt(n, 1, maxLevel); break;
                case "XP": if (int.TryParse(val, out n)) f.XP = Math.Max(0, n); break;
                case "MaxHealth": if (int.TryParse(val, out n)) f.MaxHealth = ClampInt(n, 100, 2000); break;
                case "MaxArmor": if (int.TryParse(val, out n)) f.MaxArmor = ClampInt(n, 0, 200); break;
                case "Accuracy": if (int.TryParse(val, out n)) f.Accuracy = ClampInt(n, 0, 100); break;
                case "Loyalty": if (int.TryParse(val, out n)) f.Loyalty = ClampInt(n, 0, 100); break;
                case "Kills": if (int.TryParse(val, out n)) f.Kills = Math.Max(0, n); break;
                case "Knockdowns": if (int.TryParse(val, out n)) f.Knockdowns = Math.Max(0, n); break;
                case "HealsDone": if (int.TryParse(val, out n)) f.HealsDone = Math.Max(0, n); break;
                case "TimesDowned": if (int.TryParse(val, out n)) f.TimesDowned = Math.Max(0, n); break;
                case "WeaponsSummary": if (val.Length > 0) f.WeaponsSummary = val; break;
                case "FallenDate": f.FallenDate = val; break;
            }
        }

        private string GenerateUniqueName(Gender gender) {
            string[] pool = (gender == Gender.Female) ? FemaleNames : MaleNames;
            List<string> available = new List<string>();
            for (int i = 0; i < pool.Length; i++) {
                if (!IsNameUsed(pool[i])) {
                    available.Add(pool[i]);
                }
            }
            if (available.Count > 0) {
                return available[rng.Next(available.Count)];
            }
            return pool[rng.Next(pool.Length)] + " #" + nextContactId;
        }

        private bool IsNameUsed(string name) {
            for (int i = 0; i < roster.Count; i++) {
                if (string.Equals(roster[i].Name, name, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        #endregion

        #region Caidos y reanimacion

        private void UpdateDownedGuards(double deltaMs) {
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!Exists(g.Ped)) continue;
                if (g.ReviveGraceMs > 0.0) {
                    g.ReviveGraceMs = Math.Max(0.0, g.ReviveGraceMs - deltaMs);
                }
                bool dead = false;
                bool injured = false;
                try {
                    dead = g.Ped.isDead;
                    injured = g.Ped.isInjured;
                } catch {
                    continue;
                }

                if (dead) {
                    if (reviveVictim == g || reviveRescuer == g) CancelRevive(false);
                    g.Downed = false;
                    g.DownedRemainingMs = -1.0;
                    g.ReviveGraceMs = 0.0;
                    continue;
                }

                if (injured && !g.Downed) {
                    if (g.ReviveGraceMs > 0.0) {
                        continue;
                    }
                    g.Downed = true;
                    g.DownedRemainingMs = reviveWindowSec * 1000.0;
                    g.Contact.TimesDowned++;
                    try { g.Ped.Task.ClearAll(); } catch {
                    }
                    AdjustGuardLoyalty(g, loyaltyDeltaDowned, false);
                    GuardBanter(g, PickBanter(BanterDownedLines), "PAIN_LOW");
                    ShowMessage(g.Contact.Name + " ha caido. Tienes " + reviveWindowSec + "s para estabilizarlo (tecla " + keyRevive + "). Quedara incapacitado 15 min.", 4500);
                    if (g.Blip != null) {
                        try { g.Blip.Color = BlipColor.Red; } catch {
                        }
                    }
                } else if (!injured && g.Downed) {
                    g.Downed = false;
                    g.DownedRemainingMs = -1.0;
                    if (g.Blip != null) {
                        try { g.Blip.Color = GetBlipColorForGuard(g.Contact, currentTactic); } catch {
                        }
                    }
                }

                if (g.Downed) {
                    g.DownedRemainingMs -= deltaMs;
                    if (g.DownedRemainingMs <= 0.0) {
                        ShowMessage(g.Contact.Name + " no pudo ser estabilizado a tiempo.", 3500);
                        g.Downed = false;
                        g.DownedRemainingMs = -1.0;
                        try { g.Ped.Health = -100; } catch {
                        }
                        if (reviveVictim == g || reviveRescuer == g) CancelRevive(false);
                    }
                }
            }

            if (reviveVictim == null && healStage == HealStage.None) {
                for (int i = 0; i < activeGuards.Count; i++) {
                    GuardEntry g = activeGuards[i];
                    if (g.Downed && Exists(g.Ped) && !g.Ped.isDead) {
                        TryStartAutoRevive(g);
                        break;
                    }
                }
            }
        }

        private void TryStartAutoRevive(GuardEntry victim) {
            if (reviveVictim != null || !victim.Downed || !Exists(victim.Ped) || victim.Ped.isDead) return;

            GuardEntry best = null;
            float bestDist = medicMaxDistance + 0.01f;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry c = activeGuards[i];
                if (c == victim || !IsGuardAvailableMedic(c)) continue;
                if (c.Contact.Medkits <= 0) continue;
                if (c.Ped.isInVehicle()) continue;
                if (c.Contact.Name == victim.Contact.Name) continue;
                float d = c.Ped.Position.DistanceTo(victim.Ped.Position);
                if (d < bestDist) {
                    bestDist = d;
                    best = c;
                }
            }
            if (best == null) return;

            reviveVictim = victim;
            reviveRescuer = best;
            reviveByPlayer = false;
            reviveStage = 1;
            reviveStageElapsedMs = 0.0;
            reviveRescuerWasInGroup = false;
            try { reviveRescuerWasInGroup = Player.Group.isMember(best.Ped); } catch {
            }
            try { if (reviveRescuerWasInGroup) Player.Group.RemoveMember(best.Ped); } catch {
            }
            try {
                if (!best.Ped.isInVehicle()) {
                    best.Ped.Task.ClearAll();
                    best.Ped.Task.RunTo(victim.Ped.Position, true);
                } else {
                    best.Ped.Task.ClearAll();
                }
            } catch {
            }
            ShowMessage(best.Contact.Name + " va a reanimar a " + victim.Contact.Name + "...", 2500);
        }

        private Ped ReviveMoverPed() {
            if (reviveByPlayer) return Player.Character;
            if (reviveRescuer != null && Exists(reviveRescuer.Ped)) return reviveRescuer.Ped;
            return null;
        }

        private void PlayReviveClip(Ped p, string clip) {
            if (reviveAnimSet == null || string.IsNullOrEmpty(clip) || p == null) return;
            try {
                p.Task.PlayAnimation(reviveAnimSet, clip, 4.0f);
            } catch {
            }
        }

        private void StartCprStage() {
            reviveStage = 2;
            reviveStageElapsedMs = 0.0;
            Ped p = ReviveMoverPed();
            if (p != null) {
                try { p.Task.TurnTo(reviveVictim.Ped); } catch {
                }
                PlayReviveClip(p, reviveCprInClip);
            }
        }

        private void UpdateRevive(double deltaMs) {
            if (reviveVictim == null) return;
            GuardEntry victim = reviveVictim;
            if (!Exists(victim.Ped) || victim.Ped.isDead || !victim.Downed) {
                CancelRevive(false);
                return;
            }
            Ped mover = ReviveMoverPed();
            if (mover == null || (!reviveByPlayer && (reviveRescuer == null || !Exists(reviveRescuer.Ped) || reviveRescuer.Ped.isDead || reviveRescuer.Contact.Medkits <= 0))) {
                CancelRevive(false);
                return;
            }

            reviveStageElapsedMs += deltaMs;
            if (reviveStage == 1) {
                if (mover != null && victim.Ped.Position.DistanceTo(mover.Position) <= 2.4f) {
                    StartCprStage();
                    return;
                }
                if (reviveStageElapsedMs >= 8000.0) {
                    ShowMessage("El reanimador no alcanzo al guardia caido.", 3500);
                    CancelRevive(false);
                    return;
                }
                try {
                    if (((int)reviveStageElapsedMs % 1000) < 260) {
                        mover.Task.RunTo(victim.Ped.Position, true);
                    }
                } catch {
                }
                return;
            }

            if (reviveStage == 2) {
                if (reviveStageElapsedMs >= cprInSec * 1000.0) {
                    reviveStage = 3;
                    reviveStageElapsedMs = 0.0;
                    Ped p = ReviveMoverPed();
                    PlayReviveClip(p, reviveCprLoopClip);
                }
            } else if (reviveStage == 3) {
                if (reviveStageElapsedMs >= cprLoopSec * 1000.0) {
                    reviveStage = 4;
                    reviveStageElapsedMs = 0.0;
                    Ped p = ReviveMoverPed();
                    PlayReviveClip(p, reviveCprOutClip);
                }
            } else if (reviveStage == 4) {
                if (reviveStageElapsedMs >= cprOutSec * 1000.0) {
                    CompleteRevive();
                }
            }
        }

        private void CompleteRevive() {
            GuardEntry victim = reviveVictim;
            GuardEntry rescuer = reviveRescuer;
            bool byPlayer = reviveByPlayer;
            bool restoreGroup = reviveRescuerWasInGroup;
            ResetReviveState();

            if (victim == null) return;

            // Estabilizar: evita la muerte, pero deja incapacitado 15 minutos.
            StabilizeGuard(victim, byPlayer, rescuer, restoreGroup);
        }

        private void StabilizeGuard(GuardEntry victim, bool byPlayer, GuardEntry rescuer, bool restoreGroup) {
            if (victim == null) return;

            GuardContact c = victim.Contact;
            int incapMinutes = 15;
            SetIncapacitated(c, incapMinutes);
            PenalizeGuardXp(c, xpPenaltyDowned);
            c.Health = c.MaxHealth;
            c.Armor = c.MaxArmor;

            try { SafeDeleteBlip(victim.Blip); } catch { }
            victim.Blip = null;
            victim.Downed = false;
            victim.DownedRemainingMs = -1.0;
            victim.ReviveGraceMs = 0.0;

            try {
                if (Exists(victim.Ped)) {
                    if (Player.Group.isMember(victim.Ped)) {
                        Player.Group.RemoveMember(victim.Ped);
                    }
                    victim.Ped.isRequiredForMission = false;
                    victim.Ped.NoLongerNeeded();
                }
            } catch { }

            // Quitar de activos pero mantener en roster (incapacitado).
            activeGuards.Remove(victim);

            if (byPlayer) {
                AdjustContactLoyalty(c, loyaltyDeltaStabilize);
                playerReviveCooldownMs = playerReviveCooldownSec * 1000.0;
                ShowMessage("Estabilizaste a " + c.Name + ". Incapacitado por " + incapMinutes + " min (queda en agenda).", 4500);
            } else if (rescuer != null && Exists(rescuer.Ped) && !rescuer.Ped.isDead) {
                AdjustContactLoyalty(c, loyaltyDeltaHeal);
                if (rescuer.Contact.Medkits > 0) rescuer.Contact.Medkits--;
                medicCooldownMs = medicCooldownSec * 1000.0;
                if (restoreGroup) {
                    try {
                        if (!Player.Group.isMember(rescuer.Ped)) Player.Group.AddMember(rescuer.Ped, true);
                    } catch { }
                }
                try { if (!rescuer.Ped.isInVehicle()) rescuer.Ped.Task.ClearAll(); } catch { }
                ApplyTacticToGuard(rescuer, currentTactic);
                rescuer.Contact.HealsDone++;
                AwardGuardXp(rescuer, xpPerStabilize);
                ShowMessage(rescuer.Contact.Name + " estabilizo a " + c.Name + ". Incapacitado por " + incapMinutes + " min (botiquin: " + rescuer.Contact.Medkits + "/" + rescuer.Contact.MaxMedkits + ").", 5000);
            } else {
                ShowMessage(c.Name + " estabilizado. Incapacitado por " + incapMinutes + " min.", 4000);
            }

            SaveRosterIfEnabled();
        }

        private void CancelRevive(bool showMessage) {
            GuardEntry rescuer = reviveRescuer;
            bool restoreGroup = reviveRescuerWasInGroup;
            bool byPlayer = reviveByPlayer;
            ResetReviveState();
            if (!byPlayer && rescuer != null && Exists(rescuer.Ped) && !rescuer.Ped.isDead) {
                try { if (!rescuer.Ped.isInVehicle()) rescuer.Ped.Task.ClearAll(); } catch {
                }
                if (restoreGroup) {
                    try {
                        if (!Player.Group.isMember(rescuer.Ped)) Player.Group.AddMember(rescuer.Ped, true);
                    } catch {
                    }
                }
                ApplyTacticToGuard(rescuer, currentTactic);
            }
            if (byPlayer) {
                try { Player.Character.Task.ClearAll(); } catch {
                }
            }
            if (showMessage) ShowMessage("Reanimacion cancelada.", 2500);
        }

        private void ResetReviveState() {
            reviveVictim = null;
            reviveRescuer = null;
            reviveByPlayer = false;
            reviveStage = 0;
            reviveStageElapsedMs = 0.0;
            reviveRescuerWasInGroup = false;
        }

        private void TryPlayerRevive() {
            CleanupGuards();
            if (reviveVictim != null && reviveByPlayer) {
                ShowMessage("Ya estas estabilizando a " + reviveVictim.Contact.Name + "...", 2000);
                return;
            }
            if (playerReviveCooldownMs > 0.0) {
                int secs = (int)Math.Ceiling(playerReviveCooldownMs / 1000.0);
                ShowMessage("Debes esperar " + secs + "s para la proxima estabilizacion.", 2500);
                return;
            }
            if (Player.Character.isInVehicle()) {
                ShowMessage("Sal del vehiculo para estabilizar.", 2500);
                return;
            }

            float maxDist = Math.Max(playerReviveDistance, 4.0f);
            GuardEntry target = null;
            float bestDist = maxDist + 0.01f;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!g.Downed || !Exists(g.Ped) || g.Ped.isDead) continue;
                float d = Player.Character.Position.DistanceTo(g.Ped.Position);
                if (d <= bestDist) {
                    bestDist = d;
                    target = g;
                }
            }
            if (target == null) {
                ShowMessage("Acercate a un guardia caido (max " + maxDist.ToString("0.0") + " m).", 2500);
                return;
            }

            // Si un medico IA estaba intentando llegar, el jugador toma el relevo al instante.
            if (reviveVictim != null && !reviveByPlayer) {
                CancelRevive(false);
            }

            // Misma secuencia CPR que usan medicos/elites, pero iniciada por el jugador.
            reviveVictim = target;
            reviveRescuer = null;
            reviveByPlayer = true;
            reviveRescuerWasInGroup = false;
            reviveStage = 2;
            reviveStageElapsedMs = 0.0;
            try {
                Player.Character.Weapons.Select(Weapon.Unarmed);
                Player.Character.Task.ClearAll();
                Player.Character.Task.TurnTo(target.Ped);
            } catch { }
            PlayReviveClip(Player.Character, reviveCprInClip);
            ShowMessage("Estabilizando a " + target.Contact.Name + "...", 2500);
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
                Ped driver = GTA.Native.Function.Call<Ped>("GET_DRIVER_OF_CAR", veh);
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
                Ped driver = GTA.Native.Function.Call<Ped>("GET_DRIVER_OF_CAR", veh);
                if (driver != null && driver.Exists()) return IsSamePed(driver, ped);
            } catch { }
            try {
                // Fallback para firmas SHDN que exponen el ped por parametro out.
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

            // 2) Retorno directo (algunas firmas SHDN / nativas)
            try {
                Ped occupant = GTA.Native.Function.Call<Ped>("GET_CHAR_IN_CAR_PASSENGER_SEAT", veh, seat);
                if (occupant != null && occupant.Exists()) return occupant;
            } catch { }

            // 3) Parametro out pointer (Ped)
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
                if (maxPassengers < 1) maxPassengers = GTA.Native.Function.Call<int>("GET_MAXIMUM_NUMBER_OF_PASSENGERS", veh);
            } catch {
                try { maxPassengers = GTA.Native.Function.Call<int>("GET_MAXIMUM_NUMBER_OF_PASSENGERS", veh); } catch { maxPassengers = 3; }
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
                p = GTA.Native.Function.Call<Vector3>("GET_BLIP_COORDS", blip);
                return true;
            } catch { }
            try {
                GTA.Native.Pointer px = new GTA.Native.Pointer(typeof(float));
                GTA.Native.Pointer py = new GTA.Native.Pointer(typeof(float));
                GTA.Native.Pointer pz = new GTA.Native.Pointer(typeof(float));
                GTA.Native.Function.Call("GET_BLIP_COORDS", blip, px, py, pz);
                p = new Vector3((float)px, (float)py, (float)pz);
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

        private bool AssignDriveToWaypointTask(GuardEntry g, Vehicle veh, Vector3 dest) {
            if (g == null || !Exists(g.Ped) || veh == null || !Exists(veh)) return false;
            float speed = fastDrivingMode ? 34.0f : 16.0f;
            bool obeyTraffic = !fastDrivingMode;
            int driveStyle = fastDrivingMode ? 2 : 1;
            try { g.Ped.BlockPermanentEvents = true; } catch { }
            try { g.Ped.Task.ClearAll(); } catch { }
            try {
                g.Ped.Task.DriveTo(veh, dest, speed, obeyTraffic);
                return true;
            } catch {
                try {
                    GTA.Native.Function.Call("TASK_CAR_DRIVE_TO_COORD", g.Ped, veh, dest.X, dest.Y, dest.Z, speed, 0, 0, driveStyle, 10.0f, -1);
                    return true;
                } catch {
                    return false;
                }
            }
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
            string modeLabel = fastDrivingMode ? "RAPIDA (prisa / sin semaforos)" : "NORMAL (respetando trafico)";
            ShowMessage("Conduccion: " + modeLabel, 2600);
            if (speaker != null) {
                GuardBanter(speaker, fastDrivingMode ? "!Agarrate fuerte, pisando a fondo!" : "Entendido, vamos mas tranquilos.", "GENERIC_YES");
            }
        }

        private void TryDriveSelectedToWaypoint() {
            CleanupGuards();
            GuardEntry g = GetSelectedGuard();
            if (g == null || !Exists(g.Ped) || g.Ped.isDead || g.Downed) {
                ShowMessage("Selecciona un guardia valido primero (. del numpad).", 2500);
                return;
            }
            if (!g.Ped.isInVehicle()) {
                ShowMessage(g.Contact.Name + " debe estar en un vehiculo.", 2500);
                return;
            }
            Vehicle veh = g.Ped.CurrentVehicle;
            if (veh == null) { ShowMessage("No hay vehiculo.", 2000); return; }
            if (!IsPedDriver(g.Ped, veh)) {
                ShowMessage(g.Contact.Name + " debe ser el conductor. Usa 'Poner como conductor'.", 3000);
                return;
            }
            Vector3 dest;
            if (!TryGetWaypointPosition(out dest)) {
                ShowMessage("No se pudo detectar el waypoint. Marca un destino en el mapa y reintenta." + (waypointDiag.Length > 0 ? " [" + waypointDiag + "]" : ""), 4500);
                return;
            }

            g.DrivingToWaypoint = true;
            g.DriveTarget = dest;
            g.IndividualHold = false;
            GuardBanter(g, PickBanter(BanterDriveLines), "GENERIC_YES");
            if (!AssignDriveToWaypointTask(g, veh, dest)) {
                g.DrivingToWaypoint = false;
                ShowMessage("No se pudo iniciar la conduccion al waypoint.", 3000);
                return;
            }
            ShowMessage(g.Contact.Name + " conduce al waypoint (" + (fastDrivingMode ? "Rapida" : "Normal") + " | " + keyDriveSpeed + ": cambiar).", 3200);
        }

        private void UpdateDrivingGuards() {
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!g.DrivingToWaypoint) continue;
                if (!Exists(g.Ped) || g.Ped.isDead || g.Downed) { g.DrivingToWaypoint = false; continue; }
                if (!g.Ped.isInVehicle()) { g.DrivingToWaypoint = false; try { g.Ped.BlockPermanentEvents = false; } catch { } ApplyTacticToGuard(g, currentTactic); continue; }
                Vehicle veh = null;
                try { veh = g.Ped.CurrentVehicle; } catch { veh = null; }
                if (veh == null || !IsPedDriver(g.Ped, veh)) { g.DrivingToWaypoint = false; try { g.Ped.BlockPermanentEvents = false; } catch { } ApplyTacticToGuard(g, currentTactic); continue; }

                float dist = 0.0f;
                try { dist = g.Ped.Position.DistanceTo(g.DriveTarget); } catch { dist = 9999f; }
                if (dist <= 25.0f) {
                    g.DrivingToWaypoint = false;
                    try { g.Ped.BlockPermanentEvents = false; } catch { }
                    try { g.Ped.Task.ClearAll(); } catch { }
                    ApplyTacticToGuard(g, currentTactic);
                    ShowMessage(g.Contact.Name + " llego al destino.", 3000);
                }
            }
        }

        private void CancelSelectedGuardDriving(bool showMsg) {
            GuardEntry g = GetSelectedGuard();
            if (g == null) { if (showMsg) ShowMessage("No hay guardia seleccionado.", 2000); return; }
            if (!g.DrivingToWaypoint) { if (showMsg) ShowMessage(g.Contact.Name + " no esta conduciendo al waypoint.", 2000); return; }
            g.DrivingToWaypoint = false;
            try { g.Ped.BlockPermanentEvents = false; } catch { }
            try { g.Ped.Task.ClearAll(); } catch { }
            ApplyTacticToGuard(g, currentTactic);
            if (showMsg) ShowMessage("Conduccion cancelada para " + g.Contact.Name + ".", 2000);
        }

        private void TryTakeBackDriverSeat() {
            CleanupGuards();
            GuardEntry g = GetSelectedGuard();
            if (g == null || !Exists(g.Ped) || g.Ped.isDead || g.Downed) {
                ShowMessage("Selecciona un guardia valido primero (. del numpad).", 2500);
                return;
            }
            if (!Player.Character.isInVehicle()) {
                ShowMessage("Debes estar en el vehiculo para tomar el volante.", 2500);
                return;
            }
            Vehicle veh = Player.Character.CurrentVehicle;
            if (veh == null) { ShowMessage("No hay vehiculo actual.", 2500); return; }
            try { if (!g.Ped.isInVehicle(veh)) { ShowMessage(g.Contact.Name + " no esta en tu vehiculo.", 2500); return; } } catch { return; }

            if (!IsPedDriver(g.Ped, veh)) {
                ShowMessage(g.Contact.Name + " no esta conduciendo.", 2200);
                return;
            }

            try {
                int maxPassengers = GetMaxPassengerSeats(veh);

                // Si el jugador ya conduce, nada que hacer.
                if (IsPedDriver(Player.Character, veh)) {
                    ShowMessage("Ya estas conduciendo.", 2000);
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
                    ShowMessage("No hay asiento libre para mover a " + g.Contact.Name + ".", 2500);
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

                ShowMessage(wasDriving ? "Conduccion cancelada. Volviste a conducir." : "Volviste a conducir.", 2500);
            } catch (Exception ex) {
                ShowMessage("No se pudo tomar el volante: " + ex.Message, 3000);
            }
        }

        private void TryMakeSelectedGuardDriver() {
            CleanupGuards();
            GuardEntry g = GetSelectedGuard();
            if (g == null || !Exists(g.Ped) || g.Ped.isDead || g.Downed) {
                ShowMessage("Selecciona un guardia valido primero (. del numpad).", 2500);
                return;
            }
            if (!Player.Character.isInVehicle()) {
                ShowMessage("Debes estar en un vehiculo para asignar conductor.", 2500);
                return;
            }
            Vehicle veh = Player.Character.CurrentVehicle;
            if (veh == null) { ShowMessage("No hay vehiculo actual.", 2500); return; }
            try { if (!g.Ped.isInVehicle(veh)) { ShowMessage(g.Contact.Name + " no esta en tu vehiculo.", 2500); return; } } catch { return; }

            if (IsPedDriver(g.Ped, veh)) {
                ShowMessage(g.Contact.Name + " ya es el conductor.", 2000);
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
                        ShowMessage("No se pudo detectar el asiento de " + g.Contact.Name + ". Cambialo de asiento primero.", 3000);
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
                ShowMessage(g.Contact.Name + " ahora es el conductor.", 2500);
            } catch (Exception ex) {
                ShowMessage("No se pudo asignar conductor: " + ex.Message, 3000);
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
                ShowMessage("No hay asiento libre para mover al jugador.", 2500);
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
                    ShowMessage("No hay asiento libre para sacar al conductor actual.", 2500);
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
                ShowMessage("Debes estar dentro de un vehiculo para cambiar de asiento.", 2500);
                return;
            }
            Vehicle veh = Player.Character.CurrentVehicle;
            if (veh == null) {
                ShowMessage("No hay vehiculo actual.", 2500);
                return;
            }

            GuardEntry chosen = GetSelectedGuardInVehicle(veh, false);
            if (chosen == null) {
                ShowMessage("No hay guardia en tu coche que pueda cambiar de asiento.", 2500);
                return;
            }

            if (WarpGuardToNextPassengerSeat(chosen, veh)) {
                ShowMessage(chosen.Contact.Name + " cambio de asiento.", 1800);
            } else {
                int maxPassengers = GetMaxPassengerSeats(veh);
                if (maxPassengers <= 1) {
                    ShowMessage("Este vehiculo no tiene otro asiento de pasajero para " + chosen.Contact.Name + ".", 2600);
                } else {
                    ShowMessage("No hay otro asiento de pasajero libre para " + chosen.Contact.Name + ".", 2600);
                }
            }
        }

        #endregion

        #region Acciones de equipo

        private void TryHealSquad() {
            CleanupGuards();
            if (activeGuards.Count == 0) {
                ShowMessage("No tienes guardaespaldas activos.", 2500);
                return;
            }

            // Solo Medicos y Elites pueden curar.
            List<GuardEntry> medics = GetAvailableMedicsWithMedkits();
            if (medics.Count == 0) {
                ShowMessage("No tienes medico o elite con botiquines disponible para curar.", 3500);
                return;
            }

            List<GuardEntry> injured = new List<GuardEntry>();
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;
                bool needsHp = g.Ped.Health < (g.Contact.MaxHealth - 15);
                bool needsArmor = g.Contact.MaxArmor > 0 && g.Ped.Armor < (g.Contact.MaxArmor - 10);
                if (needsHp || needsArmor) {
                    injured.Add(g);
                }
            }

            if (injured.Count == 0) {
                ShowMessage("Todo tu equipo esta al maximo (sin costo).", 2500);
                return;
            }

            injured.Sort(delegate(GuardEntry a, GuardEntry b) {
                int ratioA = (a.Contact.MaxHealth > 0) ? (a.Ped.Health * 100 / a.Contact.MaxHealth) : 100;
                int ratioB = (b.Contact.MaxHealth > 0) ? (b.Ped.Health * 100 / b.Contact.MaxHealth) : 100;
                return ratioA.CompareTo(ratioB);
            });

            int healed = 0;
            int totalSpent = 0;
            for (int i = 0; i < injured.Count; i++) {
                if (Player.Money < costHealPerGuard) break;
                // consumir 1 botiquin de un medico/elite disponible
                GuardEntry medic = null;
                for (int m = 0; m < medics.Count; m++) {
                    if (medics[m].Contact.Medkits > 0) { medic = medics[m]; break; }
                }
                if (medic == null) break;

                GuardEntry g = injured[i];
                Player.Money -= costHealPerGuard;
                medic.Contact.Medkits = Math.Max(0, medic.Contact.Medkits - 1);
                g.Ped.MaxHealth = g.Contact.MaxHealth;
                g.Ped.Health = g.Contact.MaxHealth;
                g.Ped.Armor = g.Contact.MaxArmor;
                g.Contact.Health = g.Contact.MaxHealth;
                g.Contact.Armor = g.Contact.MaxArmor;
                healed++;
                totalSpent += costHealPerGuard;
            }

            if (healed > 0) {
                SaveRosterIfEnabled();
            }

            if (healed == 0) {
                ShowMessage("No se pudo curar (dinero o botiquines insuficientes).", 3500);
            } else if (healed < injured.Count) {
                ShowMessage("Curados " + healed + "/" + injured.Count + " heridos (-$" + totalSpent + ", botiquines limitados/dinero).", 3500);
            } else {
                ShowMessage("Equipo curado (" + healed + " guardias, -$" + totalSpent + ").", 3500);
            }
        }

        private bool IsGuardAvailable(GuardEntry g) {
            return g != null && Exists(g.Ped) && !g.Ped.isDead && !g.Downed;
        }

        private bool IsGuardAvailableMedic(GuardEntry g) {
            return IsGuardAvailable(g) && CanDoMedical(g.Contact);
        }

        private List<GuardEntry> GetAvailableMedicsWithMedkits() {
            List<GuardEntry> medics = new List<GuardEntry>();
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (IsGuardAvailableMedic(g) && g.Contact.Medkits > 0) medics.Add(g);
            }
            return medics;
        }

        private void EnsureSelectedGuardValid() {
            CleanupGuards();
            if (activeGuards.Count == 0) { selectedGuardIndex = -1; return; }
            if (selectedGuardIndex < 0 || selectedGuardIndex >= activeGuards.Count) selectedGuardIndex = 0;
            if (!Exists(activeGuards[selectedGuardIndex].Ped) || activeGuards[selectedGuardIndex].Ped.isDead) {
                int start = selectedGuardIndex;
                for (int i = 0; i < activeGuards.Count; i++) {
                    int idx = (start + i + 1) % activeGuards.Count;
                    if (Exists(activeGuards[idx].Ped) && !activeGuards[idx].Ped.isDead) { selectedGuardIndex = idx; return; }
                }
                selectedGuardIndex = -1;
            }
        }

        private GuardEntry GetSelectedGuard() {
            EnsureSelectedGuardValid();
            if (selectedGuardIndex < 0 || selectedGuardIndex >= activeGuards.Count) return null;
            return activeGuards[selectedGuardIndex];
        }

        private GuardEntry GetSelectedOrTargetedClosestGuard() {
            GuardEntry selected = GetSelectedGuard();
            if (IsGuardAvailable(selected)) return selected;
            return FindTargetedOrClosestGuard();
        }

        private void CycleSelectedGuard() {
            CleanupGuards();
            if (activeGuards.Count == 0) {
                selectedGuardIndex = -1;
                ShowMessage("No hay guardias activos para seleccionar.", 2000);
                return;
            }
            EnsureSelectedGuardValid();
            if (selectedGuardIndex < 0) selectedGuardIndex = 0;
            else selectedGuardIndex = (selectedGuardIndex + 1) % activeGuards.Count;
            GuardEntry g = GetSelectedGuard();
            if (g != null) ShowMessage("Seleccionado: " + g.Contact.Name + " (" + g.Contact.RoleName + ")", 1800);
        }

        private void CycleSelectedGuardTactic() {
            GuardEntry g = GetSelectedGuard();
            if (g == null) {
                ShowMessage("No hay guardia seleccionado.", 2000);
                return;
            }
            if (!Exists(g.Ped) || g.Ped.isDead || g.Downed) {
                ShowMessage("El guardia seleccionado no puede recibir ordenes ahora.", 2200);
                return;
            }

            TacticMode next = TacticMode.Follow;
            // Ciclo individual: Follow -> Hold -> Aggressive -> Passive -> Follow
            TacticMode current = g.IndividualHold ? TacticMode.Hold : currentTactic;
            if (current == TacticMode.Follow) next = TacticMode.Hold;
            else if (current == TacticMode.Hold) next = TacticMode.Aggressive;
            else if (current == TacticMode.Aggressive) next = TacticMode.Passive;
            else next = TacticMode.Follow;

            g.IndividualHold = (next == TacticMode.Hold);
            ApplyTacticToGuard(g, next);
            // No romper el comportamiento global del resto si solo este queda en Hold.
            if (currentTactic != TacticMode.Hold) {
                try { SetGroupFollowNever(false); } catch { }
                try {
                    if (currentTactic == TacticMode.Follow) { Player.Group.SeparationRange = 40.0f; Player.Group.FormationSpacing = 2.0f; }
                    else if (currentTactic == TacticMode.Aggressive) { Player.Group.SeparationRange = 65.0f; Player.Group.FormationSpacing = 3.0f; }
                    else { Player.Group.SeparationRange = 35.0f; Player.Group.FormationSpacing = 2.0f; }
                } catch { }
            }
            ShowMessage(g.Contact.Name + " -> " + GetTacticLabel(next) + " (individual)", 2200);
        }

        private void CycleTactic() {
            CleanupGuards();
            CancelMedicHeal();
            if (currentTactic == TacticMode.Follow) {
                currentTactic = TacticMode.Hold;
            } else if (currentTactic == TacticMode.Hold) {
                currentTactic = TacticMode.Aggressive;
            } else if (currentTactic == TacticMode.Aggressive) {
                currentTactic = TacticMode.Passive;
            } else {
                currentTactic = TacticMode.Follow;
            }

            if (currentTactic == TacticMode.Follow) {
                Player.Group.SeparationRange = 40.0f;
                Player.Group.FormationSpacing = 2.0f;
            } else if (currentTactic == TacticMode.Hold) {
                Player.Group.SeparationRange = 1000.0f;
                Player.Group.FormationSpacing = 4.0f;
            } else if (currentTactic == TacticMode.Aggressive) {
                Player.Group.SeparationRange = 65.0f;
                Player.Group.FormationSpacing = 3.0f;
            } else {
                Player.Group.SeparationRange = 35.0f;
                Player.Group.FormationSpacing = 2.0f;
            }

            for (int i = 0; i < activeGuards.Count; i++) {
                activeGuards[i].IndividualHold = false;
                ApplyTacticToGuard(activeGuards[i], currentTactic);
            }

            if (activeGuards.Count > 0) {
                GuardEntry speaker = GetSelectedGuard() ?? activeGuards[0];
                string[] tLines = BanterFollowLines;
                if (currentTactic == TacticMode.Hold) tLines = BanterHoldLines;
                else if (currentTactic == TacticMode.Aggressive) tLines = BanterAggressiveLines;
                else if (currentTactic == TacticMode.Passive) tLines = BanterPassiveLines;
                GuardBanter(speaker, PickBanter(tLines), "GENERIC_YES");
            }

            ShowMessage("Orden: " + GetTacticLabel(currentTactic) + " (" + activeGuards.Count + " guardias)", 3000);
        }

        private string GetCombatStyleLabel(CombatStyleMode style) {
            if (style == CombatStyleMode.Ranged) return "A distancia";
            if (style == CombatStyleMode.Melee) return "Melee";
            return "Ambos";
        }

        private void CycleCombatStyle() {
            if (combatStyle == CombatStyleMode.Both) {
                combatStyle = CombatStyleMode.Ranged;
            } else if (combatStyle == CombatStyleMode.Ranged) {
                combatStyle = CombatStyleMode.Melee;
            } else {
                combatStyle = CombatStyleMode.Both;
            }

            if (combatStyle == CombatStyleMode.Ranged || combatStyle == CombatStyleMode.Both) {
                ExitMeleeMode();
            } else if (combatStyle == CombatStyleMode.Melee) {
                for (int i = 0; i < activeGuards.Count; i++) {
                    GuardEntry g = activeGuards[i];
                    if (!IsGuardAvailable(g)) continue;
                    if (!g.MeleeWeaponHidden) {
                        SaveGuardArsenalAmmo(g);
                        g.MeleeWeaponHidden = true;
                        g.MeleeTaskAssigned = false;
                        try {
                            g.Ped.BlockWeaponSwitching = true;
                            g.Ped.Weapons.RemoveAll();
                        } catch { }
                        EquipMeleeLoadout(g);
                    }
                }
            }

            string label = GetCombatStyleLabel(combatStyle);
            ShowMessage("Estilo de combate: " + label + " (" + activeGuards.Count + " guardias)", 2800);
            if (activeGuards.Count > 0) {
                GuardEntry speaker = GetSelectedGuard() ?? activeGuards[0];
                if (IsGuardAvailable(speaker)) {
                    string line = (combatStyle == CombatStyleMode.Melee)
                        ? "A punos y cuerpo a cuerpo, jefe."
                        : (combatStyle == CombatStyleMode.Ranged ? "Solo fuego a distancia, entendido." : "Combate mixto, como haga falta.");
                    GuardBanter(speaker, line, "GENERIC_YES");
                }
            }
        }

        private void UpdateMeleeCombat(double deltaMs) {
            bool playerInMelee = false;
            try {
                playerInMelee = Player.Character.isInMeleeCombat;
            } catch {
                playerInMelee = false;
            }
            playerMeleeActive = playerInMelee;

            // Escaneo cada 250 ms para no saturar el script con World.GetPeds cada frame.
            meleeScanMs += deltaMs;
            if (meleeScanMs < 250.0) return;
            meleeScanMs = 0.0;

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!Exists(g.Ped) || g.Ped.isDead || g.Downed) continue;

                if (combatStyle == CombatStyleMode.Ranged) {
                    if (g.MeleeWeaponHidden) ExitGuardMelee(g);
                    continue;
                }

                if (combatStyle == CombatStyleMode.Melee) {
                    if (!g.MeleeWeaponHidden) {
                        SaveGuardArsenalAmmo(g);
                        g.MeleeWeaponHidden = true;
                        g.MeleeTaskAssigned = false;
                        try {
                            g.Ped.BlockWeaponSwitching = true;
                            g.Ped.Weapons.RemoveAll();
                        } catch { }
                        EquipMeleeLoadout(g);
                    }
                    Ped meleeTarget = FindHostilePedNear(g.Ped.Position, 16.0f, false);
                    if (meleeTarget == null) meleeTarget = FindHostilePedNear(Player.Character.Position, 16.0f, true);
                    if (meleeTarget != null) {
                        UpdateGuardMelee(g, meleeTarget);
                    } else {
                        // Mantener arma melee equipada sin devolver armas de fuego.
                        g.MeleeTarget = null;
                        g.MeleeTaskAssigned = false;
                        try {
                            g.Ped.BlockPermanentEvents = false;
                            if (IsFirearmType(g.Ped.Weapons.CurrentType)) {
                                g.Ped.Weapons.RemoveAll();
                                EquipMeleeLoadout(g);
                            }
                        } catch { }
                    }
                    continue;
                }

                Ped target = FindMeleeTargetForGuard(g, playerInMelee);
                if (target != null) {
                    UpdateGuardMelee(g, target);
                } else {
                    ExitGuardMelee(g);
                }
            }
        }

        private Ped FindMeleeTargetForGuard(GuardEntry g, bool playerInMelee) {
            Ped target = null;
            try {
                Ped near = FindHostilePedNear(g.Ped.Position, 12.0f, false);
                if (near != null && !IsArmedWithGun(near)) target = near;
            } catch {
            }

            if (target == null && playerInMelee) {
                try {
                    Ped t = FindHostilePedNear(Player.Character.Position, 12.0f, true);
                    if (t != null && !IsArmedWithGun(t)) target = t;
                } catch {
                }
            }

            // No pelear a melee si hay un enemigo armado cerca: prioriza sobrevivir.
            if (target != null && FindArmedHostileNear(g.Ped.Position, 25.0f) != null) return null;
            return target;
        }

        private Ped FindArmedHostileNear(Vector3 origin, float radius) {
            try {
                Ped[] nearby = World.GetPeds(origin, radius);
                if (nearby == null) return null;
                for (int i = 0; i < nearby.Length; i++) {
                    Ped p = nearby[i];
                    if (!IsHostileCandidate(p)) continue;
                    if (IsArmedWithGun(p)) return p;
                }
            } catch {
            }
            return null;
        }

        private void EquipMeleeLoadout(GuardEntry g) {
            try {
                if (IsEquippableWeapon(g.Contact.MeleeWeapon)) {
                    GiveWeaponWithAmmo(g.Ped, g.Contact.MeleeWeapon, true, 1);
                } else {
                    g.Ped.Weapons.Select(Weapon.Unarmed);
                }
            } catch {
            }
        }

        private void UpdateGuardMelee(GuardEntry g, Ped target) {
            bool entering = !g.MeleeWeaponHidden;
            if (entering) {
                SaveGuardArsenalAmmo(g);
                g.MeleeWeaponHidden = true;
                g.MeleeTaskAssigned = false;
                try {
                    g.Ped.BlockWeaponSwitching = true;
                    g.Ped.BlockPermanentEvents = true;
                    g.Ped.Weapons.RemoveAll();
                } catch {
                }
                EquipMeleeLoadout(g);
                if (g.FloatingDialogueMs <= 0.0) {
                    GuardBanter(g, PickBanter(BanterMeleeCombatLines), "GENERIC_INSULT");
                }
            } else {
                // Evitar que reaparezca un arma de fuego mientras esta en melee.
                try {
                    Weapon current = g.Ped.Weapons.CurrentType;
                    if (IsFirearmType(current)) {
                        g.Ped.Weapons.RemoveAll();
                        EquipMeleeLoadout(g);
                    }
                } catch {
                }
            }

            bool currentTargetGone = g.MeleeTarget != null && (!Exists(g.MeleeTarget) || g.MeleeTarget.isDead);
            bool targetChanged = false;
            if (g.MeleeTarget == null && target != null) {
                targetChanged = true;
            } else if (g.MeleeTarget != null && target != null) {
                targetChanged = !IsSamePed(g.MeleeTarget, target);
            } else if (g.MeleeTarget != null && target == null) {
                targetChanged = true;
            }

            if (entering || !g.MeleeTaskAssigned || currentTargetGone || targetChanged) {
                g.MeleeTarget = target;
                g.MeleeTaskAssigned = true;
                try { g.Ped.Task.ClearAll(); } catch { }
                try {
                    g.Ped.Task.FightAgainst(target);
                } catch {
                    try { g.Ped.Task.FightAgainstHatedTargets(10.0f); } catch { }
                }
            }
        }

        private void ExitGuardMelee(GuardEntry g) {
            if (g == null || !g.MeleeWeaponHidden || !Exists(g.Ped)) return;
            try {
                g.Ped.BlockWeaponSwitching = false;
                g.Ped.BlockPermanentEvents = false;
            } catch {
            }
            GiveGuardArsenal(g.Ped, g.Contact, true);
            g.MeleeTarget = null;
            g.MeleeTaskAssigned = false;
            g.MeleeWeaponHidden = false;
            ApplyTacticToGuard(g, currentTactic);
        }

        private void ExitMeleeMode() {
            playerMeleeActive = false;
            for (int i = 0; i < activeGuards.Count; i++) {
                ExitGuardMelee(activeGuards[i]);
            }
        }

        private Ped FindHostilePedNear(Vector3 origin, float radius, bool preferTargeted) {
            if (preferTargeted) {
                try {
                    Ped targeted = Player.GetTargetedPed();
                    if (IsHostileCandidate(targeted) && targeted.Position.DistanceTo(origin) <= Math.Max(radius, 15.0f)) {
                        return targeted;
                    }
                } catch {
                }
            }

            Ped[] nearby = null;
            try {
                nearby = World.GetPeds(origin, radius);
            } catch {
                return null;
            }
            if (nearby == null) return null;

            Ped best = null;
            float bestDist = radius + 0.01f;
            for (int i = 0; i < nearby.Length; i++) {
                Ped p = nearby[i];
                if (!IsHostileCandidate(p)) continue;
                float d = p.Position.DistanceTo(origin);
                if (d < bestDist) {
                    bestDist = d;
                    best = p;
                }
            }
            return best;
        }

        private bool IsHostileCandidate(Ped p) {
            if (!Exists(p) || p.isDead) return false;
            try {
                if (p.Equals(Player.Character)) return false;
            } catch {
                return false;
            }
            if (IsGuardActive(p)) return false;
            try {
                if (Player.Group.isMember(p)) return false;
            } catch {
            }
            try {
                if (p.RelationshipGroup == RelationshipGroup.Player) return false;
            } catch {
            }
            try {
                if (p.isInCombat) return true;
            } catch { }
            try {
                if (p.isShooting) return true;
            } catch { }
            try {
                if (p.isInMeleeCombat) return true;
            } catch { }
            return false;
        }

        private void UpdateDefensiveMode(double deltaMs) {
            bool anyHold = (currentTactic == TacticMode.Hold);
            if (!anyHold) {
                for (int i = 0; i < activeGuards.Count; i++) {
                    if (activeGuards[i].IndividualHold) { anyHold = true; break; }
                }
            }
            if (!anyHold) {
                defensiveRefreshElapsedMs = 0.0;
                return;
            }

            defensiveRefreshElapsedMs += deltaMs;
            bool refresh = defensiveRefreshElapsedMs >= 1200.0;
            if (refresh) {
                defensiveRefreshElapsedMs = 0.0;
            }

            if (currentTactic == TacticMode.Hold) {
                try {
                    SetGroupFollowNever(true);
                    Player.Group.SeparationRange = 1000.0f;
                } catch {
                }
            }

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!Exists(g.Ped) || g.Ped.isDead || g.Downed) continue;
                bool hold = (currentTactic == TacticMode.Hold) || g.IndividualHold;
                if (!hold) continue;

                try {
                    // Mientras este en Defender (global o individual), sacarlo temporalmente de Player.Group
                    // para que la IA de grupo de GTA IV nunca lo haga correr hacia Niko al terminar una animacion.
                    if (Player.Group.isMember(g.Ped)) {
                        Player.Group.RemoveMember(g.Ped);
                    }
                } catch {
                }

                if (g.HoldPosition == Vector3.Zero) {
                    g.HoldPosition = g.Ped.Position;
                }

                try {
                    g.Ped.SetDefensiveArea(g.HoldPosition, 15.0f);
                    if (refresh) {
                        OrderDefensiveCover(g);
                    }
                } catch {
                }
            }
        }

        private void StopHoldIdleAnim(GuardEntry g) {
            if (g == null) return;
            bool wasIdle = g.HoldIdleAnimActive;
            g.HoldIdleAnimActive = false;
            g.HoldIdleTimerMs = 0.0;
            g.HoldIdleNextChangeMs = 0.0;
            if (!wasIdle || !Exists(g.Ped) || g.Ped.isDead) return;
            try {
                if (!g.Ped.isInVehicle()) {
                    g.Ped.Task.ClearAll();
                }
                if (combatStyle != CombatStyleMode.Melee && !g.MeleeWeaponHidden && IsEquippableWeapon(g.Contact.PrimaryWeapon)) {
                    g.Ped.Weapons.Select(g.Contact.PrimaryWeapon);
                }
            } catch { }
        }

        private bool TryFindNearbyWallOrCarHeading(Vector3 origin, out float faceAwayHeading) {
            faceAwayHeading = 0.0f;
            // 1) Coche aparcado muy cerca (<= 2.2m)
            try {
                Vehicle nearVeh = World.GetClosestVehicle(origin, 2.2f);
                if (nearVeh != null && Exists(nearVeh) && nearVeh.Speed < 0.4f) {
                    Vector3 away = origin - nearVeh.Position;
                    if (away.Length() > 0.1f) {
                        faceAwayHeading = (float)(Math.Atan2(-away.X, away.Y) * (180.0 / Math.PI));
                        return true;
                    }
                }
            } catch { }

            // 2) Pared o columna real a <= 1.35m usando IS_LINE_OF_SIGHT_CLEAR en 8 direcciones a altura del pecho.
            try {
                float z = origin.Z + 0.45f;
                for (int k = 0; k < 8; k++) {
                    double angle = k * (Math.PI / 4.0);
                    float dx = (float)Math.Cos(angle);
                    float dy = (float)Math.Sin(angle);
                    bool wallDirClear = GTA.Native.Function.Call<bool>(
                        "IS_LINE_OF_SIGHT_CLEAR",
                        origin.X, origin.Y, z,
                        origin.X + dx * 1.35f, origin.Y + dy * 1.35f, z,
                        true, true, false, true, false);
                    if (wallDirClear) continue;

                    // Comprobar que el lado opuesto esta despejado para no recostarse contra nada raro.
                    bool frontDirClear = GTA.Native.Function.Call<bool>(
                        "IS_LINE_OF_SIGHT_CLEAR",
                        origin.X, origin.Y, z,
                        origin.X - dx * 1.35f, origin.Y - dy * 1.35f, z,
                        true, false, false, false, false);
                    if (!frontDirClear) continue;

                    // Mirar en direccion opuesta a la pared (-dx, -dy) -> espalda apoyada en la pared.
                    float ax = -dx;
                    float ay = -dy;
                    faceAwayHeading = (float)(Math.Atan2(-ax, ay) * (180.0 / Math.PI));
                    return true;
                }
            } catch { }

            return false;
        }

        private void StartHoldIdleAnim(GuardEntry g) {
            if (g == null || !Exists(g.Ped) || g.Ped.isDead || g.Ped.isInVehicle()) return;
            g.HoldIdleAnimActive = true;
            g.HoldIdleNextChangeMs = 14000.0 + rng.Next(12000);

            // Solo recostarse si hay una pared, columna o coche aparcado real justo al lado.
            float leanHeading;
            bool canLean = TryFindNearbyWallOrCarHeading(g.Ped.Position, out leanHeading);

            int choice = rng.Next(canLean ? 4 : 3); // 0 telefono, 1 fumar, 2 postura relajada de pie, 3 recostado (pared/columna/coche)
            if (canLean && rng.Next(100) < 45) choice = 3; // Priorizar recostarse cuando realmente esta junto a pared/coche.
            try {
                g.Ped.Task.ClearAll();
                if (choice == 0) {
                    // Usar telefono movil (prop real de GTA IV)
                    g.Ped.Weapons.Select(Weapon.Unarmed);
                    g.Ped.Task.UseMobilePhone(14000);
                } else if (choice == 1) {
                    // Fumar / liar cigarro (natural de pie en cualquier sitio)
                    g.Ped.Weapons.Select(Weapon.Unarmed);
                    if (giveAnimSet == null) {
                        giveAnimSet = new AnimationSet(string.IsNullOrEmpty(animMedicSetName) ? "amb@smoking_spliff" : animMedicSetName);
                    }
                    string clip = string.IsNullOrEmpty(animMedicClipName) ? "create_spliff" : animMedicClipName;
                    g.Ped.Task.PlayAnimation(giveAnimSet, clip, 4.0f, AnimationFlags.Unknown05);
                } else if (choice == 2) {
                    // Postura relajada de pie (nunca recostado en el aire)
                    g.Ped.Weapons.Select(Weapon.Unarmed);
                    if (patientAnimSet == null) {
                        patientAnimSet = new AnimationSet(string.IsNullOrEmpty(animPatientSetName) ? "amb@drugd_def" : animPatientSetName);
                    }
                    string rClip = string.IsNullOrEmpty(animPatientClipName) ? "DrugD_Default" : animPatientClipName;
                    g.Ped.Task.PlayAnimation(patientAnimSet, rClip, 4.0f, AnimationFlags.Unknown05);
                } else {
                    // Recostarse con la espalda apoyada en la pared/columna/coche detectado
                    g.Ped.Weapons.Select(Weapon.Unarmed);
                    try { g.Ped.Heading = leanHeading; } catch { }
                    if (leanAnimSet == null) leanAnimSet = new AnimationSet("amb@lean_idles");
                    g.Ped.Task.PlayAnimation(leanAnimSet, "lean_idle_a", 4.0f, AnimationFlags.Unknown05);
                }
            } catch {
                try { g.Ped.Task.GuardCurrentPosition(); } catch { }
            }
        }

        private void OrderDefensiveCover(GuardEntry g) {
            if (!Exists(g.Ped)) return;
            if (ammoAnimGuard == g) return;
            try {
                bool inCombat = false;
                try { inCombat = g.Ped.isInCombat || Player.Character.isInCombat; } catch { }
                Ped hostile = FindHostilePedNear(g.Ped.Position, 30.0f, false);
                if (hostile == null) {
                    hostile = FindHostilePedNear(Player.Character.Position, 20.0f, false);
                }
                if (hostile != null || inCombat) {
                    StopHoldIdleAnim(g);
                    if (hostile != null) {
                        // Defender: mantiene posicion pero responde a amenazas cercanas (quien te ataque o los ataque).
                        g.Ped.Task.ClearAll();
                        g.Ped.Task.FightAgainst(hostile, 10000);
                    }
                } else if (!g.Ped.isInVehicle() && healStage == HealStage.None && reviveStage == 0) {
                    // Si alguien lo empujo o se alejo de su punto de defensa, volver a HoldPosition antes de animar.
                    float distFromHold = (g.HoldPosition != Vector3.Zero) ? g.Ped.Position.DistanceTo(g.HoldPosition) : 0.0f;
                    if (distFromHold > 1.8f && distFromHold < 25.0f) {
                        g.HoldIdleAnimActive = false;
                        g.HoldIdleTimerMs = 0.0;
                        try {
                            g.Ped.Task.ClearAll();
                            g.Ped.Task.GoTo(g.HoldPosition);
                        } catch { }
                        return;
                    }

                    // Sin combate en modo Defender: alternar animaciones ambientales en su punto asignado.
                    if (!g.HoldIdleAnimActive) {
                        g.HoldIdleTimerMs += 1200.0;
                        if (g.HoldIdleTimerMs >= 3600.0) {
                            StartHoldIdleAnim(g);
                        } else {
                            g.Ped.Task.GuardCurrentPosition();
                        }
                    } else {
                        g.HoldIdleNextChangeMs -= 1200.0;
                        if (g.HoldIdleNextChangeMs <= 0.0) {
                            StartHoldIdleAnim(g);
                        }
                    }
                } else {
                    StopHoldIdleAnim(g);
                    g.Ped.Task.GuardCurrentPosition();
                }
            } catch {
            }
        }

        private void SetGroupFollowNever(bool never) {
            try {
                GTA.Native.Function.Call("SET_PLAYER_GROUP_TO_FOLLOW_NEVER", 0, never);
            } catch {
            }
        }

        private void ApplyTacticToGuard(GuardEntry g, TacticMode mode) {
            if (!Exists(g.Ped)) return;
            if (g.DrivingToWaypoint) return;
            if (mode != TacticMode.Hold) {
                StopHoldIdleAnim(g);
            }
            try {
                if (g.Blip != null && g.Blip.Exists()) {
                    g.Blip.Color = GetBlipColorForGuard(g.Contact, mode);
                }
            } catch {
            }

            try {
                if (mode == TacticMode.Follow) {
                    if (!Player.Group.isMember(g.Ped)) {
                        Player.Group.AddMember(g.Ped, true);
                    }
                    SetGroupFollowNever(false);
                    Player.Group.SeparationRange = 40.0f;
                    ApplyGroupFormation();
                    g.Ped.BlockPermanentEvents = false;
                    g.Ped.Task.ClearAll();
                    try {
                        GTA.Native.Function.Call("SET_CHAR_WILL_USE_COVER", g.Ped, false);
                    } catch {
                    }
                } else if (mode == TacticMode.Hold) {
                    // Mantener al guardia en el grupo evita que el jugador pueda apuntarlo/agarrarlo.
                    if (!Player.Group.isMember(g.Ped)) {
                        Player.Group.AddMember(g.Ped, true);
                    }
                    SetGroupFollowNever(true);
                    Player.Group.SeparationRange = 1000.0f;
                    g.HoldPosition = g.Ped.Position;
                    g.Ped.BlockPermanentEvents = false;
                    g.Ped.Task.ClearAll();
                    g.Ped.SetDefensiveArea(g.HoldPosition, 15.0f);
                    try {
                        GTA.Native.Function.Call("SET_CHAR_WILL_USE_COVER", g.Ped, true);
                    } catch {
                    }
                    g.Ped.Task.GuardCurrentPosition();
                    OrderDefensiveCover(g);
                } else if (mode == TacticMode.Aggressive) {
                    if (!Player.Group.isMember(g.Ped)) {
                        Player.Group.AddMember(g.Ped, true);
                    }
                    SetGroupFollowNever(false);
                    Player.Group.SeparationRange = 65.0f;
                    g.Ped.BlockPermanentEvents = false;
                    g.Ped.Task.ClearAll();
                    g.Ped.Task.FightAgainstHatedTargets(50.0f);
                    try {
                        GTA.Native.Function.Call("SET_CHAR_WILL_USE_COVER", g.Ped, false);
                    } catch {
                    }
                } else {
                    // Pasivo/Discreto: siguen al jugador pero no inician peleas.
                    if (!Player.Group.isMember(g.Ped)) {
                        Player.Group.AddMember(g.Ped, true);
                    }
                    SetGroupFollowNever(false);
                    Player.Group.SeparationRange = 35.0f;
                    g.Ped.BlockPermanentEvents = true;
                    g.Ped.Task.ClearAll();
                    try {
                        GTA.Native.Function.Call("SET_CHAR_WILL_USE_COVER", g.Ped, false);
                    } catch {
                    }
                }
            } catch {
            }
        }

        private void CycleWeaponPack() {
            if (weaponPacks.Count == 0) return;
            selectedWeaponPack = (selectedWeaponPack + 1) % weaponPacks.Count;
            WeaponPack wp = weaponPacks[selectedWeaponPack];
            int total = wp.CostPerGuard * activeGuards.Count;
            if (activeGuards.Count > 0) {
                ShowMessage("Armamento: " + wp.Label + " ($" + wp.CostPerGuard + " c/u = $" + total + ") | Menu Gestion: comprar armamento / " + keyBuyAmmo + ": municion", 4000);
            } else {
                ShowMessage("Armamento seleccionado: " + wp.Label + " ($" + wp.CostPerGuard + " c/u)", 3000);
            }
        }

        private int CountGuardsNeedingAmmo() {
            if (!enableLimitedAmmo) return 0;
            int n = 0;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;
                bool needsPrimary = IsEquippableWeapon(g.Contact.PrimaryWeapon) && g.Contact.Ammo < ammoMax;
                bool needsSecondary = IsEquippableWeapon(g.Contact.SecondaryWeapon) && g.Contact.SecondaryAmmo < ammoMax;
                if (needsPrimary || needsSecondary) n++;
            }
            return n;
        }

        private int CountMissingMedkits() {
            int missing = 0;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!CanDoMedical(g.Contact)) continue;
                if (g.Contact.MaxMedkits > g.Contact.Medkits) missing += (g.Contact.MaxMedkits - g.Contact.Medkits);
            }
            return missing;
        }

        private int GetAmmoPackCostForWeapon(Weapon w) {
            if (w == Weapon.Handgun_Glock) return ammoCostPistol;
            if (w == Weapon.Handgun_DesertEagle) return ammoCostDeagle;
            if (w == Weapon.SMG_Uzi || w == Weapon.SMG_MP5) return ammoCostSMG;
            if (w == Weapon.Shotgun_Basic || w == Weapon.Shotgun_Baretta) return ammoCostShotgun;
            if (w == Weapon.Rifle_AK47) return ammoCostAK47;
            if (w == Weapon.Rifle_M4) return ammoCostM4;
            return costAmmoPack;
        }

        private int GetTotalAmmoPackCost() {
            if (!enableLimitedAmmo) return 0;
            int total = 0;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                if (!IsGuardAvailable(g)) continue;
                bool needsPrimary = IsEquippableWeapon(g.Contact.PrimaryWeapon) && g.Contact.Ammo < ammoMax;
                bool needsSecondary = IsEquippableWeapon(g.Contact.SecondaryWeapon) && g.Contact.SecondaryAmmo < ammoMax;
                if (needsPrimary || needsSecondary) total += GetAmmoPackCostForWeapon(g.Contact.PrimaryWeapon);
            }
            return total;
        }

        private void TryBuyAmmo() {
            CleanupGuards();
            if (playerMeleeActive) {
                ShowMessage("Termina la pelea cuerpo a cuerpo antes de comprar municion.", 3000);
                return;
            }
            if (!enableLimitedAmmo) {
                ShowMessage("La municion limitada esta desactivada en el INI.", 3000);
                return;
            }
            if (activeGuards.Count == 0) {
                ShowMessage("No tienes guardaespaldas a los que recargar.", 2500);
                return;
            }

            SyncActiveContacts();
            List<GuardEntry> needy = new List<GuardEntry>();
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                bool needsPrimary = IsEquippableWeapon(g.Contact.PrimaryWeapon) && g.Contact.Ammo < GetMaxAmmoForWeapon(g.Contact.PrimaryWeapon);
                bool needsSecondary = IsEquippableWeapon(g.Contact.SecondaryWeapon) && g.Contact.SecondaryAmmo < GetMaxAmmoForWeapon(g.Contact.SecondaryWeapon);
                if (needsPrimary || needsSecondary) {
                    needy.Add(g);
                }
            }

            if (needy.Count == 0) {
                ShowMessage("Todo el equipo tiene la municion llena.", 3000);
                return;
            }

            int totalCost = 0;
            for (int i = 0; i < needy.Count; i++) totalCost += GetAmmoPackCostForWeapon(needy[i].Contact.PrimaryWeapon);
            if (!CanAfford(totalCost)) return;

            Player.Money -= totalCost;
            for (int i = 0; i < needy.Count; i++) {
                GuardContact c = needy[i].Contact;
                c.Ammo = ClampInt(c.Ammo + GetPackAmmoForWeapon(c.PrimaryWeapon), 0, GetMaxAmmoForWeapon(c.PrimaryWeapon));
                c.SecondaryAmmo = ClampInt(c.SecondaryAmmo + GetPackAmmoForWeapon(c.SecondaryWeapon), 0, GetMaxAmmoForWeapon(c.SecondaryWeapon));
                GuardWeapon packPrimary = FindArsenalWeapon(c, c.PrimaryWeapon);
                if (packPrimary != null) packPrimary.Ammo = c.Ammo;
                GuardWeapon packSecondary = FindArsenalWeapon(c, c.SecondaryWeapon);
                if (packSecondary != null) packSecondary.Ammo = c.SecondaryAmmo;
                ApplyWeaponAmmo(needy[i].Ped, c.PrimaryWeapon, c.Ammo);
                ApplyWeaponAmmo(needy[i].Ped, c.SecondaryWeapon, c.SecondaryAmmo);
            }
            SaveRosterIfEnabled();
            ShowMessage("Municion repuesta a " + needy.Count + " guardia(s) (-$" + totalCost + ").", 3500);
        }

        private void TryShareAmmo() {
            CleanupGuards();
            if (playerMeleeActive) {
                ShowMessage("Termina la pelea cuerpo a cuerpo antes de ceder municion.", 3000);
                return;
            }
            if (!enableLimitedAmmo) {
                ShowMessage("La municion limitada esta desactivada en el INI.", 3000);
                return;
            }
            if (activeGuards.Count == 0) {
                ShowMessage("No tienes guardaespaldas activos a los que ceder municion.", 2500);
                return;
            }

            Weapon weapon = Weapon.Unarmed;
            try {
                weapon = Player.Character.Weapons.CurrentType;
            } catch {
            }
            if (!IsAmmoWeapon(weapon)) {
                ShowMessage("Equipa un arma que use municion para ceder balas.", 3000);
                return;
            }

            GTA.value.Weapon playerSlot = null;
            try {
                playerSlot = Player.Character.Weapons.FromType(weapon);
            } catch {
            }
            if (playerSlot == null || !playerSlot.isPresent) {
                ShowMessage("No tienes esa arma equipada.", 3000);
                return;
            }

            int playerAmmo = Math.Max(0, playerSlot.Ammo);
            if (playerAmmo <= 0) {
                ShowMessage("No te queda municion de " + GetShortWeaponName(weapon) + ".", 3000);
                return;
            }

            int requested = ammoShareMax;
            if (requested < 1) {
                ShowMessage("La cantidad de balas a ceder esta desactivada en el INI.", 3000);
                return;
            }

            GuardEntry g = GetSelectedGuard();
            if (g == null) {
                if (activeGuards.Count == 1) {
                    selectedGuardIndex = 0;
                    g = activeGuards[0];
                } else {
                    ShowMessage("Selecciona primero al companero con " + keySelectGuard + " para cederle municion.", 3200);
                    return;
                }
            }
            if (!IsGuardAvailable(g)) {
                ShowMessage("No puedes ceder municion a " + g.Contact.Name + " en este momento.", 3000);
                return;
            }

            int guardAmmo = ReadWeaponAmmoRaw(g.Ped, weapon);
            if (guardAmmo < 0) {
                ShowMessage(g.Contact.Name + " no tiene " + GetShortWeaponName(weapon) + ". Cambia de companero con " + keySelectGuard + " o dale el arma en Equipo > Arsenal.", 3800);
                return;
            }

            int currentAmmo = guardAmmo;
            int capacity = Math.Max(0, GetMaxAmmoForWeapon(weapon) - currentAmmo);
            int give = Math.Min(requested, Math.Min(capacity, playerAmmo));
            if (give <= 0) {
                ShowMessage(g.Contact.Name + " ya tiene la municion llena.", 3000);
                return;
            }

            try {
                playerSlot.Ammo = playerAmmo - give;
            } catch {
                ShowMessage("No se pudo descontar la municion del jugador.", 3000);
                return;
            }

            int finalAmmo = currentAmmo + give;
            ApplyWeaponAmmo(g.Ped, weapon, finalAmmo);

            GuardWeapon shared = FindArsenalWeapon(g.Contact, weapon);
            if (shared != null) shared.Ammo = finalAmmo;
            if (g.Contact.PrimaryWeapon == weapon) {
                g.Contact.Ammo = finalAmmo;
            }
            if (g.Contact.SecondaryWeapon == weapon) {
                g.Contact.SecondaryAmmo = finalAmmo;
            }

            // Animacion de entrega: guarda armas 1.6s para que la postura de disparo no bloquee la animacion.
            PlayAmmoTransferAnim(g, weapon);
            AdjustGuardLoyalty(g, loyaltyDeltaAmmo, false);
            GuardBanter(g, PickBanter(BanterAmmoLines), "GENERIC_THANKS");

            SaveRosterIfEnabled();
            ShowMessage("Cediste " + give + " balas de " + GetShortWeaponName(weapon) + " a " + g.Contact.Name + " | Te quedan " + (playerAmmo - give) + ".", 4200);
        }

        private void PlayAmmoTransferAnim(GuardEntry g, Weapon sharedWeapon) {
            if (g == null || !Exists(g.Ped) || g.Ped.isDead) return;
            if (g.Ped.isInVehicle() || Player.Character.isInVehicle()) return;

            StopHoldIdleAnim(g);
            ammoAnimPlayerWeapon = sharedWeapon;
            try { ammoAnimGuardWeapon = g.Ped.Weapons.CurrentType; } catch { ammoAnimGuardWeapon = g.Contact.PrimaryWeapon; }

            try {
                if (giveAnimSet == null) {
                    giveAnimSet = new AnimationSet(string.IsNullOrEmpty(animMedicSetName) ? "amb@smoking_spliff" : animMedicSetName);
                }
            } catch {
                giveAnimSet = null;
            }
            try {
                if (patientAnimSet == null) {
                    patientAnimSet = new AnimationSet(string.IsNullOrEmpty(animPatientSetName) ? "amb@drugd_def" : animPatientSetName);
                }
            } catch {
                patientAnimSet = null;
            }

            string giverClip = string.IsNullOrEmpty(animMedicClipName) ? "create_spliff" : animMedicClipName;
            string receiverClip = string.IsNullOrEmpty(animPatientClipName) ? "DrugD_Default" : animPatientClipName;

            try {
                // Guardar brevemente el arma de Niko para que la postura de disparo no bloquee la animacion de manos.
                Player.Character.Weapons.Select(Weapon.Unarmed);
                if (giveAnimSet != null) {
                    Player.Character.Task.PlayAnimation(giveAnimSet, giverClip, 4.0f, upperBodyAnimFlags);
                }
            } catch { }

            try {
                // El guardia guarda brevemente su arma, recibe el cargador y vuelve a equipar en 1.6s.
                g.Ped.Task.ClearAll();
                g.Ped.Weapons.Select(Weapon.Unarmed);
                if (patientAnimSet != null) {
                    g.Ped.Task.PlayAnimation(patientAnimSet, receiverClip, 4.0f, AnimationFlags.None);
                } else if (giveAnimSet != null) {
                    g.Ped.Task.PlayAnimation(giveAnimSet, giverClip, 4.0f, AnimationFlags.None);
                }
                ammoAnimGuard = g;
                ammoAnimRemainingMs = 1600.0;
            } catch {
                ammoAnimGuard = null;
                ammoAnimRemainingMs = 0.0;
            }
        }

        private void TryBuySelectedWeaponPack() {
            CleanupGuards();
            if (playerMeleeActive) {
                ShowMessage("Termina la pelea cuerpo a cuerpo antes de cambiar armas.", 3000);
                return;
            }
            if (activeGuards.Count == 0) {
                ShowMessage("No tienes guardaespaldas para equipar.", 2500);
                return;
            }
            if (weaponPacks.Count == 0) return;

            WeaponPack wp = weaponPacks[selectedWeaponPack];
            int totalCost = wp.CostPerGuard * activeGuards.Count;
            if (!CanAfford(totalCost)) return;

            Player.Money -= totalCost;
            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                int packAmmo = GetInitialAmmoForWeapon(wp.Primary);
                AddWeaponToArsenal(g.Contact, wp.Primary, packAmmo);
                GiveWeaponWithAmmo(g.Ped, wp.Primary, true, packAmmo);
            }
            SaveRosterIfEnabled();
            ShowMessage("Equipados con " + wp.Label + " (-$" + totalCost + ").", 3500);
        }

        private void DismissAllGuards() {
            CleanupGuards();
            CancelMedicHeal();
            if (activeGuards.Count == 0) {
                ShowMessage("No tienes guardaespaldas que despedir.", 2500);
                return;
            }

            SyncActiveContacts();
            int count = activeGuards.Count;
            for (int i = activeGuards.Count - 1; i >= 0; i--) {
                ReleaseGuardPed(activeGuards[i]);
            }
            activeGuards.Clear();
            SaveRosterIfEnabled();

            if (enablePersistence) {
                ShowMessage(count + " guardia(s) en reserva. Usa " + keyCall + " o " + keyMenu + " > Agenda para llamarlos.", 3500);
            } else {
                ShowMessage("Has despedido a " + count + " guardaespaldas.", 3000);
            }
        }

        private void DismissClosestGuard() {
            CleanupGuards();
            if (activeGuards.Count == 0) {
                ShowMessage("No tienes guardaespaldas que despedir.", 2500);
                return;
            }

            EnsureSelectedGuardValid();
            if (selectedGuardIndex >= 0 && selectedGuardIndex < activeGuards.Count) {
                DismissSpecificGuard(selectedGuardIndex);
                return;
            }

            int bestIdx = -1;
            float bestDist = float.MaxValue;
            Vector3 playerPos = Player.Character.Position;
            for (int i = 0; i < activeGuards.Count; i++) {
                float d = activeGuards[i].Ped.Position.DistanceTo(playerPos);
                if (d < bestDist) {
                    bestDist = d;
                    bestIdx = i;
                }
            }

            if (bestIdx >= 0) {
                DismissSpecificGuard(bestIdx);
            }
        }

        private void DismissSpecificGuard(int index) {
            CleanupGuards();
            if (index < 0 || index >= activeGuards.Count) {
                ShowMessage("Ese guardia ya no esta activo.", 2500);
                return;
            }
            GuardEntry g = activeGuards[index];
            if (healMedic == g || healTargetGuard == g) {
                CancelMedicHeal();
            }
            if (reviveVictim == g || reviveRescuer == g) {
                CancelRevive(false);
            }
            SyncActiveContacts();
            if (IsGuardWounded(g.Contact.Health, g.Contact.MaxHealth)) {
                AdjustContactLoyalty(g.Contact, -6);
            }
            string name = g.Contact.Name;
            ReleaseGuardPed(g);
            activeGuards.RemoveAt(index);
            SaveRosterIfEnabled();
            if (menuSelectedGuardIndex >= activeGuards.Count) menuSelectedGuardIndex = activeGuards.Count - 1;
            if (selectedGuardIndex >= activeGuards.Count) selectedGuardIndex = activeGuards.Count - 1;
            if (selectedGuardIndex < 0 && activeGuards.Count > 0) selectedGuardIndex = 0;
            if (enablePersistence) {
                ShowMessage(name + " en reserva (" + keyMenu + " > Agenda / " + keyCall + " para llamar) | Activos: " + activeGuards.Count + "/" + maxGuards, 3500);
            } else {
                ShowMessage(name + " despedido | Activos: " + activeGuards.Count + "/" + maxGuards, 3000);
            }
            if (menuOpen && menuView == "guard_actions") {
                menuView = "equipo";
                menuSelectedIndex = Math.Max(0, menuSelectedGuardIndex);
                BuildMenuEntries();
            }
        }

        private void OrderGuardComeToPlayer(int index) {
            CleanupGuards();
            if (index < 0 || index >= activeGuards.Count) return;
            GuardEntry g = activeGuards[index];
            if (!Exists(g.Ped) || g.Ped.isDead || g.Downed) {
                ShowMessage("No puedes dar orden a ese guardia ahora.", 2500);
                return;
            }
            g.IndividualHold = false;
            try {
                if (!Player.Group.isMember(g.Ped)) Player.Group.AddMember(g.Ped, true);
                g.Ped.BlockPermanentEvents = false;
                g.Ped.Task.ClearAll();
                g.Ped.Task.RunTo(Player.Character.Position, true);
            } catch { }
            ShowMessage(g.Contact.Name + " va hacia ti.", 2000);
            BuildMenuEntries();
        }

        private void OrderGuardHoldHere(int index) {
            CleanupGuards();
            if (index < 0 || index >= activeGuards.Count) return;
            GuardEntry g = activeGuards[index];
            if (!Exists(g.Ped) || g.Ped.isDead || g.Downed) {
                ShowMessage("No puedes dar orden a ese guardia ahora.", 2500);
                return;
            }
            g.IndividualHold = true;
            ApplyTacticToGuard(g, TacticMode.Hold);
            // No romper la tactica global del resto del grupo.
            if (currentTactic != TacticMode.Hold) {
                try { SetGroupFollowNever(false); } catch { }
                try {
                    if (currentTactic == TacticMode.Follow) { Player.Group.SeparationRange = 40.0f; Player.Group.FormationSpacing = 2.0f; }
                    else if (currentTactic == TacticMode.Aggressive) { Player.Group.SeparationRange = 65.0f; Player.Group.FormationSpacing = 3.0f; }
                    else { Player.Group.SeparationRange = 35.0f; Player.Group.FormationSpacing = 2.0f; }
                } catch { }
            }
            ShowMessage(g.Contact.Name + " mantiene esta posicion.", 2500);
            BuildMenuEntries();
        }

        private void OrderGuardResumeGlobal(int index) {
            CleanupGuards();
            if (index < 0 || index >= activeGuards.Count) return;
            GuardEntry g = activeGuards[index];
            if (!Exists(g.Ped) || g.Ped.isDead || g.Downed) {
                ShowMessage("No puedes dar orden a ese guardia ahora.", 2500);
                return;
            }
            g.IndividualHold = false;
            ApplyTacticToGuard(g, currentTactic);
            ShowMessage(g.Contact.Name + " vuelve a la tactica global (" + GetTacticLabel(currentTactic) + ").", 2500);
            BuildMenuEntries();
        }

        private void OrderHealSpecificGuard(int index) {
            CleanupGuards();
            if (index < 0 || index >= activeGuards.Count) return;
            GuardEntry target = activeGuards[index];
            if (!Exists(target.Ped) || target.Ped.isDead || target.Downed) {
                ShowMessage("Ese guardia no puede ser curado ahora.", 2500);
                return;
            }
            if (target.Ped.Health >= target.Contact.MaxHealth) {
                ShowMessage(target.Contact.Name + " ya esta al maximo de vida.", 2500);
                return;
            }
            TryStartMedicHealForTarget(target, false);
            BuildMenuEntries();
        }

        private void ReleaseGuardPed(GuardEntry g) {
            SafeDeleteBlip(g.Blip);
            if (!Exists(g.Ped)) return;
            try {
                if (Player.Group.isMember(g.Ped)) {
                    Player.Group.RemoveMember(g.Ped);
                }
                g.Ped.LeaveGroup();
                g.Ped.ChangeRelationship(RelationshipGroup.Player, Relationship.Like);
                g.Ped.CantBeDamagedByRelationshipGroup(RelationshipGroup.Player, false);
                g.Ped.PriorityTargetForEnemies = false;
                g.Ped.isRequiredForMission = false;
                g.Ped.Task.ClearAll();
                g.Ped.Task.WanderAround();
                g.Ped.NoLongerNeeded();
            } catch {
            }
        }

        private void UpdateIndividualSalaries(double deltaMs) {
            double intervalMs = salaryIntervalMinutes * 60000.0;
            bool anyProcessed = false;

            for (int i = activeGuards.Count - 1; i >= 0; i--) {
                if (i >= activeGuards.Count) continue;
                GuardEntry g = activeGuards[i];
                if (!Exists(g.Ped) || g.Ped.isDead) continue;

                g.SalaryElapsedMs += deltaMs;

                if (warnBeforeSalary && !g.SalaryWarningShown && intervalMs >= 90000.0 && g.SalaryElapsedMs >= (intervalMs - 60000.0)) {
                    g.SalaryWarningShown = true;
                    int eff = GetEffectiveSalary(g.Contact);
                    if (eff > 0) {
                        ShowMessage("Sueldo de " + g.Contact.Name + " en 1 min: $" + eff, 3500);
                    }
                }

                if (g.SalaryElapsedMs >= intervalMs) {
                    g.SalaryElapsedMs = 0.0;
                    g.SalaryWarningShown = false;
                    ProcessIndividualSalary(g, i);
                    anyProcessed = true;
                }
            }

            if (anyProcessed) {
                SaveRosterIfEnabled();
            }
        }

        private void ProcessIndividualSalary(GuardEntry g, int index) {
            if (g == null || g.Contact == null) return;
            SyncActiveContacts();

            int effectiveSalary = GetEffectiveSalary(g.Contact);
            if (effectiveSalary <= 0) {
                if (!g.Downed) {
                    AwardGuardXp(g, xpPerSalaryCycle);
                    AdjustGuardLoyalty(g, loyaltyDeltaSalary, false);
                }
                return;
            }

            if (Player.Money >= effectiveSalary) {
                Player.Money -= effectiveSalary;
                if (!g.Downed) {
                    AwardGuardXp(g, xpPerSalaryCycle);
                    AdjustGuardLoyalty(g, loyaltyDeltaSalary, false);
                }
                ShowMessage("Sueldo pagado a " + g.Contact.Name + ": -$" + effectiveSalary + ".", 3200);
                if (IsGuardAvailable(g)) GuardBanter(g, PickBanter(BanterSalaryLines), "GENERIC_THANKS");
            } else {
                AdjustContactLoyalty(g.Contact, -15);
                if (healMedic == g || healTargetGuard == g) {
                    CancelMedicHeal();
                }
                if (reviveVictim == g || reviveRescuer == g) {
                    CancelRevive(false);
                }
                string name = g.Contact.Name;
                ReleaseGuardPed(g);
                if (index >= 0 && index < activeGuards.Count && activeGuards[index] == g) {
                    activeGuards.RemoveAt(index);
                } else {
                    activeGuards.Remove(g);
                }
                if (selectedGuardIndex >= activeGuards.Count) selectedGuardIndex = activeGuards.Count - 1;
                ShowMessage(name + " se fue por falta de pago ($" + effectiveSalary + ").", 4000);
            }
        }

        private int GetTotalSalary() {
            int total = 0;
            for (int i = 0; i < activeGuards.Count; i++) {
                total += GetEffectiveSalary(activeGuards[i].Contact);
            }
            return total;
        }

        private void CleanupGuards() {
            int deadCount = 0;
            string lastDeadName = "";

            for (int i = activeGuards.Count - 1; i >= 0; i--) {
                GuardEntry g = activeGuards[i];
                bool isDead = false;
                bool missing = false;
                try {
                    if (!Exists(g.Ped)) {
                        missing = true;
                    } else if (g.Ped.isDead) {
                        isDead = true;
                    }
                } catch {
                    missing = true;
                }

                if (isDead || missing) {
                    if (reviveVictim == g || reviveRescuer == g) {
                        CancelRevive(false);
                    }
                    if (healMedic == g || healTargetGuard == g) {
                        ResetHealState();
                    }
                    if (ammoAnimGuard == g) {
                        ammoAnimGuard = null;
                        ammoAnimRemainingMs = 0.0;
                    }
                    SafeDeleteBlip(g.Blip);
                    try {
                        if (Exists(g.Ped)) {
                            if (Player.Group.isMember(g.Ped)) {
                                Player.Group.RemoveMember(g.Ped);
                            }
                            g.Ped.isRequiredForMission = false;
                            g.Ped.NoLongerNeeded();
                        }
                    } catch {
                    }

                    activeGuards.RemoveAt(i);

                    if (isDead) {
                        lastDeadName = g.Contact.Name;
                        deadCount++;
                        // Registrar en memorial y quitar de roster en memoria; se persiste en disco solo en el proximo guardado del juego.
                        RecordFallenGuard(g.Contact);
                        roster.Remove(g.Contact);
                    }
                }
            }

            // No guardar roster automaticamente (se guarda al detectar guardado del juego).

            if (deadCount == 1) {
                ShowMessage(lastDeadName + " ha caido (no se guarda agenda hasta que el juego guarde) | Quedan: " + activeGuards.Count + "/" + maxGuards, 4000);
            } else if (deadCount > 1) {
                ShowMessage(deadCount + " guardaespaldas cayeron (no se guarda agenda hasta que el juego guarde) | Quedan: " + activeGuards.Count + "/" + maxGuards, 4000);
            }
        }

        private void ShowStatus() {
            CleanupGuards();
            int reserveCount = GetReserveContacts().Count;
            int totalKits = 0;
            int medicCount = 0;
            for (int i = 0; i < activeGuards.Count; i++) {
                if (CanDoMedical(activeGuards[i].Contact)) {
                    medicCount++;
                    totalKits += activeGuards[i].Contact.Medkits;
                }
            }

            string medicInfo = (medicCount > 0) ? (" | Kits:" + totalKits) : "";
            string ammoInfo = "";
            if (enableLimitedAmmo && activeGuards.Count > 0) {
                int totalAmmo = 0;
                for (int i = 0; i < activeGuards.Count; i++) {
                    totalAmmo += Math.Max(0, activeGuards[i].Contact.Ammo);
                }
                ammoInfo = " | Mun:" + totalAmmo;
            }
            string salaryInfo = "";
            if (enableSalary && activeGuards.Count > 0) {
                double maxElapsed = 0.0;
                GuardEntry nextDue = activeGuards[0];
                for (int i = 0; i < activeGuards.Count; i++) {
                    if (activeGuards[i].SalaryElapsedMs > maxElapsed) {
                        maxElapsed = activeGuards[i].SalaryElapsedMs;
                        nextDue = activeGuards[i];
                    }
                }
                int secsLeft = (int)Math.Max(0, (salaryIntervalMinutes * 60000.0 - maxElapsed) / 1000.0);
                int mins = secsLeft / 60;
                int secs = secsLeft % 60;
                salaryInfo = " | Prox pago " + nextDue.Contact.Name + " $" + GetEffectiveSalary(nextDue.Contact) + " " + mins + "m" + secs + "s";
            }

            string msg = "Act " + activeGuards.Count + "/" + maxGuards
                + " | Ag:" + reserveCount
                + medicInfo
                + " | " + GetTacticLabel(currentTactic)
                + ammoInfo
                + salaryInfo
                + " | " + keyMenu + ":Menu "
                + keyRecruit + ":Recl(apuntar) "
                + keyShareAmmo + ":Ceder "
                + keyBuyAmmo + ":Mun+ "
                + keyMedicHeal + ":Medico "
                + keyTactic + ":Tactica "
                + keyCall + ":Llamar "
                + keyRevive + ":Reanimar";
            ShowMessage(msg, 6500);
        }

        private string GetTacticLabel(TacticMode mode) {
            if (mode == TacticMode.Hold) return "Defender";
            if (mode == TacticMode.Aggressive) return "Agresivo";
            if (mode == TacticMode.Passive) return "Pasivo";
            return "Seguir";
        }

        private BlipColor GetBlipColorForGuard(GuardContact c, TacticMode mode) {
            if (mode == TacticMode.Hold) return blipHold;
            if (mode == TacticMode.Aggressive) return blipAggressive;
            if (mode == TacticMode.Passive) return blipPassive;
            if (CanDoMedical(c)) return BlipColor.Green;
            return blipFollow;
        }

        private string GetShortWeaponName(Weapon w) {
            switch (w) {
                case Weapon.Handgun_Glock: return "Glock";
                case Weapon.Handgun_DesertEagle: return "Deagle";
                case Weapon.SMG_Uzi: return "Uzi";
                case Weapon.SMG_MP5: return "MP5";
                case Weapon.Shotgun_Basic: return "Escopeta";
                case Weapon.Shotgun_Baretta: return "Escopeta C.";
                case Weapon.Rifle_AK47: return "AK-47";
                case Weapon.Rifle_M4: return "M4";
                case Weapon.SniperRifle_Basic: return "Francotir.";
                case Weapon.SniperRifle_M40A1: return "M40A1";
                case Weapon.Melee_BaseballBat: return "Bate";
                case Weapon.Melee_Knife: return "Cuchillo";
                case Weapon.Unarmed:
                case Weapon.None: return "Sin arma";
                default: return w.ToString();
            }
        }

        private static bool IsEquippableWeapon(Weapon w) {
            if (w == Weapon.Unarmed || w == Weapon.None) return false;
            string name = w.ToString();
            if (name.StartsWith("Misc_")) return false;
            return true;
        }

        private static bool IsAmmoWeapon(Weapon w) {
            if (!IsEquippableWeapon(w)) return false;
            return !w.ToString().StartsWith("Melee_");
        }

        private int GetRecruitCostByTier(GuardTier tier) {
            if (tier == GuardTier.Medic) return costRecruitMedic;
            if (tier == GuardTier.Cop) return costRecruitProfessional;
            if (tier == GuardTier.Fireman) return costRecruitFireman;
            if (tier == GuardTier.Gang) return costRecruitGang;
            if (tier == GuardTier.Troop) return costHireTroop;
            if (tier == GuardTier.CombatMedic) return costHireCombatMedic;
            if (tier == GuardTier.Heavy) return costHireHeavy;
            if (tier == GuardTier.Sniper) return costHireSniper;
            if (tier == GuardTier.Elite) return costHireElite;
            return costRecruitCivilian;
        }

        private bool CanDoMedical(GuardContact c) {
            if (c == null) return false;
            return c.Tier == GuardTier.Medic || c.Tier == GuardTier.CombatMedic || c.Tier == GuardTier.Elite;
        }

        private static string SanitizeValue(string s) {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("=", "").Replace("\r", "").Replace("\n", "").Trim();
        }

        private static string SafeTrim(string s) {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Trim();
        }

        #endregion

        #region Utilidades

        private void ShowMessage(string text, int durationMs) {
            try {
                Game.DisplayText(text, durationMs);
            } catch {
            }
        }

        private void SafeDeleteBlip(Blip b) {
            try {
                if (b != null && b.Exists()) {
                    b.Delete();
                }
            } catch {
            }
        }

        private void SafeDeletePed(Ped p) {
            try {
                if (Exists(p)) {
                    p.isRequiredForMission = false;
                    p.Delete();
                }
            } catch {
            }
        }

        private static Model ParseModel(string raw, string fallbackName) {
            if (string.IsNullOrEmpty(raw)) return new Model(fallbackName);
            string s = raw.Trim();
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) {
                uint hash;
                if (uint.TryParse(s.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out hash)) {
                    return new Model(unchecked((int)hash));
                }
            }
            return new Model(s);
        }

        private static Weapon ParseWeapon(string raw, Weapon fallback) {
            if (string.IsNullOrEmpty(raw)) return fallback;
            try {
                return (Weapon)Enum.Parse(typeof(Weapon), raw.Trim(), true);
            } catch {
                return fallback;
            }
        }

        private static BlipColor ParseBlipColor(string raw, BlipColor fallback) {
            if (string.IsNullOrEmpty(raw)) return fallback;
            try {
                return (BlipColor)Enum.Parse(typeof(BlipColor), raw.Trim(), true);
            } catch {
                return fallback;
            }
        }

        private static int ClampInt(int val, int min, int max) {
            if (val < min) return min;
            if (val > max) return max;
            return val;
        }

        private static float ClampFloat(float val, float min, float max) {
            if (val < min) return min;
            if (val > max) return max;
            return val;
        }

        #endregion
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
