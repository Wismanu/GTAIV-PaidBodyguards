using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GTA;

namespace PaidBodyguardsMod {

    public partial class PaidBodyguards : Script {


        // Runtime state
        private List<GuardEntry> activeGuards = new List<GuardEntry>();
        private List<GuardContact> roster = new List<GuardContact>();
        private List<FallenGuardRecord> fallenRoster = new List<FallenGuardRecord>();
        private List<TaxiArrival> taxiArrivals = new List<TaxiArrival>();
        private int nextContactId = 1;
        private int selectedReserveIndex = 0;
        private TacticMode currentTactic = TacticMode.Follow;
        private CombatStyleMode combatStyle = CombatStyleMode.Both;
        private List<WeaponPack> weaponPacks = new List<WeaponPack>();
        private DateTime lastTickUtc = DateTime.UtcNow;
        private bool startupNoticeShown = false;
        private double startupNoticeElapsedMs = 0.0;
        private double mainTickAccumMs = 0.0;
        private double scavengeObjectsCooldownMs = 0.0;
        private readonly object saveScanLock = new object();
        private bool saveScanInFlight = false;
        private DateTime bgLatestSaveWriteUtc = DateTime.MinValue;
        private string bgLatestSaveSlot = "";
        private bool callPending = false;
        private double callRemainingMs = 0.0;
        private List<GuardContact> pendingCallContacts = new List<GuardContact>();
        private List<int> agendaQueuedContactIds = new List<int>();
        private int agendaContactsStartIndex = 2;
        private bool recruiterCallPending = false;
        private double recruiterCallRemainingMs = 0.0;
        private List<GuardContact> recruiterCallingContacts = new List<GuardContact>();
        private List<PendingHireItem> fixerHireCart = new List<PendingHireItem>();
        private FixerZone recruiterCallingZone = null;
        private bool playerMeleeActive = false;
        private double meleeScanMs = 0.0;
        private double defensiveRefreshElapsedMs = 0.0;
        private Random rng = new Random();
        private string rosterPath = "";
        private string rosterSlotsDir = "";
        private string activeRosterSlot = "Default";
        private bool slotAutoMatchedForLoad = false;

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
        private Keys keyMechanicRepair = Keys.K;
        private bool fastDrivingMode = false;
        private Keys keyToggleHud = Keys.F9;
        private Keys keyMenu = Keys.F10;
        private Keys keyInteractFixer = Keys.E;
        private Keys keySelectGuard = Keys.Decimal;
        private Keys keyTacticSelected = Keys.Divide;
        private Keys keyCombatStyle = Keys.Multiply;
        private Keys keyUnbug = Keys.F8;

        // Menu (overlay por teclado, sin mouse)
        private bool menuOpen = false;
        private int menuSelectedIndex = 0;
        private int confirmPendingIndex = -1;
        private string menuView = "main"; // main, agenda, suministros, acciones, vehiculos, ajustes, info, caidos, equipo, estado, guard_actions, fixer_main, fixer_hire, fixer_supplies
        private int menuSelectedGuardIndex = -1;
        private List<MenuEntry> menuEntries = new List<MenuEntry>();
        private MenuEntry[] menuEntriesSnapshot = new MenuEntry[0];
        private string cachedMenuStatusLine = "";
        private int cachedMenuPlayerMoney = 0;
        private double menuStatusRefreshMs = 0.0;
        private bool menuControlLocked = false;

        // Zonas de Fixers / Reclutadores (1 por isla) + catalogo de skins por tier
        private List<FixerZone> fixerZones = new List<FixerZone>();
        private FixerZone activeFixerZone = null;
        private GuardTier fixerSelectedTier = GuardTier.Civilian;
        private int fixerSupplyGuardIndex = -1;
        private double fixerScanMs = 0.0;
        private Dictionary<GuardTier, SkinOption[]> tierSkins = new Dictionary<GuardTier, SkinOption[]>();
        private Dictionary<GuardTier, List<SkinGroup>> tierSkinGroups = new Dictionary<GuardTier, List<SkinGroup>>();
        private Dictionary<GuardTier, int> selectedSkinIndexByTier = new Dictionary<GuardTier, int>();
        private int fixerSelectedSkinGroupIndex = 0;
        private Dictionary<string, int> selectedSkinIndexByGroup = new Dictionary<string, int>();
        private ActiveContract activeContract = null;
        private double contractScanMs = 0.0;
        private int contractDeliveryMinutes = 8;
        private int contractXpDelivery = 35;
        private int contractXpAssault = 50;
        private int contractLoyaltyBonus = 4;
        private int contractStreakBonusPct = 10;
        private int contractMaxStreakBonusPct = 40;
        private int contractTacticalBonusPct = 20;
        private int contractsCompleted = 0;
        private int contractStreak = 0;
        private Dictionary<string, List<ContractSpot>> combatSpotsByZone = new Dictionary<string, List<ContractSpot>>();
        private Dictionary<string, List<ContractSpot>> deliverySpotsByZone = new Dictionary<string, List<ContractSpot>>();
        private Dictionary<string, ContractSpot> theftDropoffByZone = new Dictionary<string, ContractSpot>();
        private Blip previewSpotBlip = null;
        private string spotEditorZoneId = "Broker";
        private string spotEditorCategory = "combat"; // "combat" o "delivery"
        private int spotEditorSelectedIndex = -1;
        private int spotListStartIndex = 3;
        private List<PendingCarDriveOff> pendingCarDriveOffs = new List<PendingCarDriveOff>();

        // Seleccion de guardia activo (para ordenes rapidas)
        private int selectedGuardIndex = -1;

        // HUD de companeros
        private bool showGuardHud = true;
        private bool hudGuardBottomRight = false;
        private bool hideGuardHudForVehicleAim = false;
        private double vehicleAimHudHideMs = 0.0;
        private double vehSelectHeadHudMs = 0.0;
        private int maxArsenal = 4;
        private bool fireDisciplineEnabled = true;
        private bool vehicleDisciplineEnabled = true;
        private double vehicleThreatGraceMs = 0.0;
        private double vehDisciplineScanMs = 0.0;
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
        private GTA.Font guardHudVehFont = null;
        private GTA.Font guardDialogueFont = null;

        // Ceder asiento / grupo a personajes de historia (Roman, Little Jacob, etc.)
        private double storyYieldScanMs = 0.0;
        private double storyControlLockMs = 0.0;
        private double cinematicGraceMs = 0.0;
        private bool isCinematicActive = false;
        private bool interiorFadeDetached = false;
        private bool isGamePaused = false;
        private bool isPlayerReady = false;
        private bool playerWasDownOrNotPlaying = false;
        private bool anyFixerSpawned = false;
        private List<System.Drawing.RectangleF> hudDrawnBoxes = new List<System.Drawing.RectangleF>(4);

        // Cache de camara por frame para WorldToScreen (evita llamar 6 nativas por cada ped en PerFrameDrawing)
        private bool frameCamValid = false;
        private Vector3 frameCamPos = Vector3.Zero;
        private Vector3 frameCamForward = Vector3.Zero;
        private Vector3 frameCamRight = Vector3.Zero;
        private Vector3 frameCamUp = Vector3.Zero;
        private float frameCamTanHalfH = 0.5f;
        private float frameCamTanHalfV = 0.5f;

        // IA de combate: cambio automatico de arma sin municion y auto-reagrupe de rezagados
        private bool enableAutoRegroup = true;
        private float autoRegroupDistance = 260.0f;
        private bool enableEscortVehicles = true;
        private float escortRegroupDistance = 140.0f;
        private float driveSpeedNormal = 22.0f;
        private float driveSpeedFast = 36.0f;
        private float driveSpeedStraightMax = 45.0f;
        private double weaponSwitchScanMs = 0.0;
        private double scavengeScanMs = 0.0;
        private List<Ped> lootedDeadPeds = new List<Ped>();
        private List<int> ignoredEmptyWeaponObjHandles = new List<int>();
        private List<Vector3> lootedGroundWeaponPositions = new List<Vector3>();
        private Dictionary<int, Weapon> lastKnownPedWeapon = new Dictionary<int, Weapon>();
        private List<int> lastKnownPedWeaponOrder = new List<int>();
        private Dictionary<int, Weapon> groundWeaponModelHashes = null;
        private double rangedHoldScanMs = 0.0;
        private double autoRegroupScanMs = 0.0;
        private double escortScanMs = 0.0;

        private Vehicle lastEscortPlayerVehicle = null;

        // Economia realista progresiva (apagada por defecto)
        private bool enableMissionEconomy = false;
        private int economyFreeTierMax = 1500;
        private int economyMidTierMax = 5000;
        private int economyMidTierCutPct = 20;
        private int economyHighTierMax = 25000;
        private int economyHighTierCutPct = 35;
        private int economyTopTierCutPct = 50;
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
        private List<GuardEntry> ammoAnimLockedBystanders = new List<GuardEntry>();
        private AnimationSet leanAnimSet = null;

        // Prices
        private int costRecruitBum = 100;
        private int costRecruitCivilian = 250;
        private int costRecruitMechanic = 650;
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
        private int costRepairKit = 200;
        private int initialRepairKits = 3;
        private string repairAnimSetName = "amb@default";
        private string repairAnimClipName = "Boot_Default";
        private float repairDurationSec = 5.5f;
        private int destroyedRecoveryPct = 12;
        private int vehicleTradeInPct = 55;
        private int xpPerMechanicRepair = 20;
        private int loyaltyDeltaRepair = 6;
        private AnimationSet mechanicAnimSet = null;

        // Vehiculos personales (2 slots: 0 = Coche, 1 = Moto) + Mecanico (estado runtime)
        private const int PersonalSlotCar = 0;
        private const int PersonalSlotBike = 1;
        private PersonalVehicleData[] personalVehicles = new PersonalVehicleData[] { new PersonalVehicleData(), new PersonalVehicleData() };
        private Vehicle[] activePersonalVehicles = new Vehicle[2];
        private Blip[] personalVehicleBlips = new Blip[2];
        private PersonalVehicleDelivery activeVehicleDelivery = null;
        private int pendingDeliverySlot = PersonalSlotCar;
        private List<int> deliveryQueuedContactIds = new List<int>();
        private Dictionary<string, List<VehicleCatalogItem>> fixerVehicleCatalog = new Dictionary<string, List<VehicleCatalogItem>>();
        private Dictionary<string, int> handlingValuesByModel = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, VehicleHandlingSpecs> handlingSpecsByModel = new Dictionary<string, VehicleHandlingSpecs>(StringComparer.OrdinalIgnoreCase);
        private List<VehicleColorOption> vehicleColorPalette = new List<VehicleColorOption>();
        private int selectedVehicleColorIndex = 0;
        // Vista previa 3D en vivo (Showroom) en E > Vehiculos
        private Dictionary<string, Vector3> customShowroomPosByZone = new Dictionary<string, Vector3>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, float> customShowroomCamAngleByZone = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private Camera showroomCamera = null;
        private Vehicle showroomPreviewVehicle = null;
        private Vector3 showroomSpotPos = Vector3.Zero;
        private float showroomCamAngleRad = 0.0f;
        private float showroomHeading = 215.0f;
        private string showroomActiveModel = "";
        private string showroomDesiredModel = "";
        private int showroomLoadingModelHash = 0;
        private string showroomLoadingModelName = "";
        private double showroomLoadingElapsedMs = 0.0;
        private double showroomSwitchDebounceMs = 0.0;
        private List<int> showroomExtraPresets = new List<int>();
        private List<string> showroomExtraPresetLabels = new List<string>();
        private int showroomExtraPresetIndex = 0;
        // Vista previa 3D en vivo de companeros (E > Contratar personal / Apariencia)
        private Ped guardShowroomPed = null;
        private string guardShowroomActiveModel = "";
        private string guardShowroomDesiredModel = "";
        private Weapon guardShowroomDesiredWeapon = Weapon.Unarmed;
        private bool guardShowroomDesiredHelmet = false;
        private Weapon guardShowroomActiveWeapon = Weapon.Unarmed;
        private bool guardShowroomActiveHelmet = false;
        private int guardShowroomLoadingHash = 0;
        private string guardShowroomLoadingModelName = "";
        private double guardShowroomLoadingElapsedMs = 0.0;
        private double guardShowroomSwitchDebounceMs = 0.0;
        private float guardShowroomHeading = 205.0f;
        private List<string> guardShowroomVariantPresets = new List<string>();
        private int guardShowroomVariantIndex = 0;
        // Dialogo flotante del Mecanico externo al entregar vehiculo
        private Ped externalDeliveryTalkPed = null;
        private string externalDeliveryDialogue = "";
        private double externalDeliveryDialogueMs = 0.0;
        private Vector3 cachedExtDeliveryPos = Vector3.Zero;
        private bool cachedExtDeliveryValid = false;
        private int menuBuildGeneration = 0;
        private double personalVehScanMs = 0.0;
        private double saveReloadFadeMs = 0.0;
        private int lastPlayerPedHandle = 0;
        private bool policeHateActive = false;
        private double policeCombatScanMs = 0.0;
        private double tacticCombatScanMs = 0.0;
        private double lethalCombatGraceMs = 0.0;

        // Estado de reparacion (companero Mecanico o Mecanico externo en furgoneta)
        private RepairStage repairStage = RepairStage.None;
        private bool repairIsExternal = false;
        private GuardEntry repairGuard = null;
        private Ped repairExternalPed = null;
        private Vehicle repairExternalVan = null;
        private Blip repairExternalBlip = null;
        private Vehicle repairTargetVehicle = null;
        private bool repairTargetLockedByUs = false;
        private int repairPendingCost = 0;
        private bool repairConsumeKit = false;
        private bool repairGuardWasInGroup = false;
        private double repairStageElapsedMs = 0.0;
        private Vector3 repairHoodPos = Vector3.Zero;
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
        private int ammoCostUzi = 100;
        private int ammoCostSMG = 150;
        private int ammoCostShotgun = 100;
        private int ammoCostCombatShotgun = 200;
        private int ammoCostAK47 = 80;
        private int ammoCostM4 = 100;
        private int ammoCostSniper = 800;
        private int ammoCostCombatSniper = 500;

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
        private string animGiveSetName = "amb@atm";
        private string animGiveClipName = "m_putwalletaway_pocket";

        // Salary
        private bool enableSalary = true;
        private int salaryIntervalMinutes = 15;
        private int salaryBum = 25;
        private int salaryCivilian = 50;
        private int salaryMechanic = 90;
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
        private Weapon weaponBum = Weapon.Melee_BaseballBat;
        private Weapon weaponCivilian = Weapon.Handgun_Glock;
        private Weapon weaponMechanic = Weapon.Handgun_Glock;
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

        private int healthBum = 150;
        private int armorBum = 0;
        private int healthCivilian = 180;
        private int armorCivilian = 0;
        private int healthMechanic = 220;
        private int armorMechanic = 20;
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

        private int accuracyBum = 25;
        private int accuracyCivilian = 35;
        private int accuracyMechanic = 55;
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
                rosterSlotsDir = Path.Combine(Game.InstallFolder, "scripts\\PaidBodyguards_Slots");
                LoadConfig();
                InitTierSkins();
                InitFixerZones();
                InitContractSpots();
                InitPersonalVehicleCatalog();
                LoadShowroomSpotsFromIni();
                LoadHandlingValuesFromGameData();
                // No precargar PaidBodyguards_Roster.ini global: esperar a que TryAutoSelectRosterSlotByFingerprint()
                // identifique la ranura SGTA4xx exacta de la partida cargada (o inicie vacia si es una partida antigua).
                InitSaveMonitor();
                if (enableUpdateCheck) {
                    StartUpdateCheckAsync(false);
                }
            } catch (Exception ex) {
                try { Game.DisplayText("PaidBodyguards: error de config: " + ex.Message, 6000); } catch { }
            }
            // Intervalo corto (40ms) para que ScriptHookDotNet despache OnKeyDown al instante (menu y teclas rapidas);
            // la logica pesada de OnTick mantiene su cadencia eficiente de 200ms mediante acumulador.
            Interval = 40;
            this.KeyDown += new GTA.KeyEventHandler(this.OnKeyDown);
            this.Tick += new EventHandler(this.OnTick);
            this.PerFrameDrawing += new GTA.GraphicsEventHandler(this.OnPerFrameDrawing);
        }

        protected override void Dispose(bool disposing) {
            if (disposing) {
                try { CloseMenu(); } catch { }
                try { SafeDeleteBlip(previewSpotBlip); previewSpotBlip = null; } catch { }
                try { CleanupPersonalVehicleTransientEntities(); } catch { }
                try { if (activeContract != null) CancelActiveContract(""); } catch { }
                try {
                    for (int i = 0; i < fixerZones.Count; i++) {
                        FixerZone z = fixerZones[i];
                        if (z == null) continue;
                        DespawnFixerZone(z);
                        SafeDeleteBlip(z.MapBlip);
                        z.MapBlip = null;
                    }
                } catch { }
                try {
                    for (int i = 0; i < taxiArrivals.Count; i++) {
                        TaxiArrival ta = taxiArrivals[i];
                        if (ta == null) continue;
                        SafeReleasePed(ta.Driver);
                        SafeReleaseVehicle(ta.Taxi);
                    }
                    taxiArrivals.Clear();
                } catch { }
                try { pendingCarDriveOffs.Clear(); } catch { }
            }
            base.Dispose(disposing);
        }

        private void LoadConfig() {
            SettingsFile cfg = this.Settings;

            // Idioma (auto detecta GET_CURRENT_LANGUAGE de GTA IV; es / en fuerza idioma)
            languageConfig = SafeTrim(cfg.GetValueString("Idioma", "Idioma", "auto"));
            DetectGameLanguage();

            LoadKeysAndPricesConfig(cfg);
            LoadMedicAndSalaryConfig(cfg);
            LoadSquadAndEquipmentConfig(cfg);
            LoadProgressionAndWorldConfig(cfg);
        }

        private void LoadKeysAndPricesConfig(SettingsFile cfg) {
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
            keyMechanicRepair = cfg.GetValueKey("RepararVehiculo", "Teclas", Keys.K);
            keyToggleHud = cfg.GetValueKey("AlternarHUD", "Teclas", Keys.F9);
            keyMenu = cfg.GetValueKey("Menu", "Teclas", Keys.F10);
            keyInteractFixer = cfg.GetValueKey("InteractuarFixer", "Teclas", Keys.E);
            keySelectGuard = cfg.GetValueKey("SeleccionarGuardiaSiguiente", "Teclas", Keys.Decimal);
            keyTacticSelected = cfg.GetValueKey("CambiarTacticaSeleccionado", "Teclas", Keys.Divide);
            keyCombatStyle = cfg.GetValueKey("CambiarEstiloCombate", "Teclas", Keys.Multiply);
            keyUnbug = cfg.GetValueKey("DesbugearJugador", "Teclas", Keys.F8);

            // Prices
            costRecruitBum = Math.Max(0, cfg.GetValueInteger("ReclutarVagabundo", "Precios", 100));
            costRecruitCivilian = Math.Max(0, cfg.GetValueInteger("ReclutarCivil", "Precios", 250));
            costRecruitMechanic = Math.Max(0, cfg.GetValueInteger("ReclutarMecanico", "Precios", 650));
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
            costRepairKit = Math.Max(0, cfg.GetValueInteger("CostoKitReparacion", "Precios", 200));
            costRecall = Math.Max(0, cfg.GetValueInteger("CostoLlamada", "Precios", 0));
            costAmmoPack = Math.Max(0, cfg.GetValueInteger("CostoPaqueteMunicion", "Precios", 100));

            // Ammo
            enableLimitedAmmo = cfg.GetValueBool("ActivarMunicionLimitada", "Municion", true);
            ammoMax = ClampInt(cfg.GetValueInteger("MunicionMaxima", "Municion", 360), 1, 30000);
            ammoInitial = ClampInt(cfg.GetValueInteger("MunicionInicial", "Municion", 60), 0, ammoMax);
            ammoPerPurchase = ClampInt(cfg.GetValueInteger("MunicionPorPaquete", "Municion", 60), 1, ammoMax);
            ammoShareMax = ClampInt(cfg.GetValueInteger("MaxBalasCeder", "Municion", 30), 0, ammoMax);

            // Capacidad por familia (fallback a los valores globales).
            ammoMaxPistol = ClampInt(cfg.GetValueInteger("MunicionMaximaPistola", "Municion", 240), 1, 30000);
            ammoMaxSMG = ClampInt(cfg.GetValueInteger("MunicionMaximaSMG", "Municion", 500), 1, 30000);
            ammoMaxShotgun = ClampInt(cfg.GetValueInteger("MunicionMaximaEscopeta", "Municion", 120), 1, 30000);
            ammoMaxRifle = ClampInt(cfg.GetValueInteger("MunicionMaximaRifle", "Municion", 600), 1, 30000);
            ammoMaxSniper = ClampInt(cfg.GetValueInteger("MunicionMaximaSniper", "Municion", 80), 1, 30000);
            ammoCostPistol = Math.Max(0, cfg.GetValueInteger("CostoMunicionPistola", "Municion", 35));
            ammoCostDeagle = Math.Max(0, cfg.GetValueInteger("CostoMunicionDesertEagle", "Municion", 100));
            ammoCostUzi = Math.Max(0, cfg.GetValueInteger("CostoMunicionUzi", "Municion", 100));
            ammoCostSMG = Math.Max(0, cfg.GetValueInteger("CostoMunicionSMG", "Municion", 150));
            ammoCostShotgun = Math.Max(0, cfg.GetValueInteger("CostoMunicionEscopeta", "Municion", 100));
            ammoCostCombatShotgun = Math.Max(0, cfg.GetValueInteger("CostoMunicionEscopetaCombate", "Municion", 200));
            ammoCostAK47 = Math.Max(0, cfg.GetValueInteger("CostoMunicionAK47", "Municion", 80));
            ammoCostM4 = Math.Max(0, cfg.GetValueInteger("CostoMunicionM4", "Municion", 100));
            ammoCostSniper = Math.Max(0, cfg.GetValueInteger("CostoMunicionSniper", "Municion", 800));
            ammoCostCombatSniper = Math.Max(0, cfg.GetValueInteger("CostoMunicionSniperCombate", "Municion", 500));

            // Precios armas (referencia tienda de armas clandestina GTA IV)
            int costPistol = Math.Max(0, cfg.GetValueInteger("ArmaPistola", "Precios", 600));
            int costDeagle = Math.Max(0, cfg.GetValueInteger("ArmaDesertEagle", "Precios", 1500));
            int costSMG = Math.Max(0, cfg.GetValueInteger("ArmaSMG", "Precios", 2500));
            int costShotgun = Math.Max(0, cfg.GetValueInteger("ArmaEscopeta", "Precios", 2500));
            int costAK47 = Math.Max(0, cfg.GetValueInteger("ArmaAK47", "Precios", 3500));
            int costM4 = Math.Max(0, cfg.GetValueInteger("ArmaM4", "Precios", 5000));
            costMeleeBat = Math.Max(0, cfg.GetValueInteger("ArmaPalo", "Precios", 100));
            costMeleeKnife = Math.Max(0, cfg.GetValueInteger("ArmaCuchillo", "Precios", 100));

            weaponPacks.Clear();
            weaponPacks.Add(new WeaponPack(L("Pistola Glock", "Glock Pistol"), Weapon.Handgun_Glock, costPistol));
            weaponPacks.Add(new WeaponPack("Desert Eagle", Weapon.Handgun_DesertEagle, costDeagle));
            weaponPacks.Add(new WeaponPack(L("Subfusil MP5", "MP5 SMG"), Weapon.SMG_MP5, costSMG));
            weaponPacks.Add(new WeaponPack(L("Escopeta de combate", "Combat Shotgun"), Weapon.Shotgun_Baretta, costShotgun));
            weaponPacks.Add(new WeaponPack(L("Rifle AK-47", "AK-47 Rifle"), Weapon.Rifle_AK47, costAK47));
            weaponPacks.Add(new WeaponPack(L("Rifle M4", "M4 Carbine"), Weapon.Rifle_M4, costM4));
        }

        private void LoadMedicAndSalaryConfig(SettingsFile cfg) {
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
            animGiveSetName = SafeTrim(cfg.GetValueString("AnimCederSet", "Municion", "amb@atm"));
            animGiveClipName = SafeTrim(cfg.GetValueString("AnimCederClip", "Municion", "m_putwalletaway_pocket"));
            if (animGiveSetName.Length > 0) {
                try { giveAnimSet = new AnimationSet(animGiveSetName); } catch { giveAnimSet = null; }
            }

            // Salary
            enableSalary = cfg.GetValueBool("ActivarSueldo", "Sueldos", true);
            salaryIntervalMinutes = Math.Max(1, cfg.GetValueInteger("IntervaloMinutos", "Sueldos", 15));
            salaryBum = Math.Max(0, cfg.GetValueInteger("SueldoVagabundo", "Sueldos", 25));
            salaryCivilian = Math.Max(0, cfg.GetValueInteger("SueldoCivil", "Sueldos", 50));
            salaryMechanic = Math.Max(0, cfg.GetValueInteger("SueldoMecanico", "Sueldos", 90));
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
        }

        private void LoadSquadAndEquipmentConfig(SettingsFile cfg) {
            // Squad
            maxGuards = ClampInt(cfg.GetValueInteger("MaximoGuardias", "Equipo", 3), 1, 7);

            weaponBum = ParseWeapon(cfg.GetValueString("ArmaVagabundo", "Equipo", "Melee_BaseballBat"), Weapon.Melee_BaseballBat);
            weaponCivilian = ParseWeapon(cfg.GetValueString("ArmaCivil", "Equipo", "Handgun_Glock"), Weapon.Handgun_Glock);
            weaponMechanic = ParseWeapon(cfg.GetValueString("ArmaMecanico", "Equipo", "Handgun_Glock"), Weapon.Handgun_Glock);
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

            healthBum = ClampInt(cfg.GetValueInteger("VidaVagabundo", "Equipo", 150), 120, 2000);
            armorBum = ClampInt(cfg.GetValueInteger("BlindajeVagabundo", "Equipo", 0), 0, 200);
            healthCivilian = ClampInt(cfg.GetValueInteger("VidaCivil", "Equipo", 180), 130, 2000);
            armorCivilian = ClampInt(cfg.GetValueInteger("BlindajeCivil", "Equipo", 0), 0, 200);
            healthMechanic = ClampInt(cfg.GetValueInteger("VidaMecanico", "Equipo", 220), 130, 2000);
            armorMechanic = ClampInt(cfg.GetValueInteger("BlindajeMecanico", "Equipo", 20), 0, 200);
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

            accuracyBum = ClampInt(cfg.GetValueInteger("PrecisionVagabundo", "Equipo", 25), 0, 100);
            accuracyCivilian = ClampInt(cfg.GetValueInteger("PrecisionCivil", "Equipo", 35), 0, 100);
            accuracyMechanic = ClampInt(cfg.GetValueInteger("PrecisionMecanico", "Equipo", 55), 0, 100);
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
            hudGuardBottomRight = cfg.GetValueBool("HudInfoAbajoDerecha", "Equipo", false);
            fireDisciplineEnabled = cfg.GetValueBool("DisciplinaDeFuego", "Equipo", true);
            vehicleDisciplineEnabled = cfg.GetValueBool("DisciplinaVehicular", "Equipo", true);
            banterEnabled = cfg.GetValueBool("BanterGuardias", "Equipo", true);
            maxArsenal = ClampInt(cfg.GetValueInteger("MaximoArmasGuardia", "Equipo", 4), 1, 7);
            groupFormation = ClampInt(cfg.GetValueInteger("FormacionEquipo", "Equipo", -1), -1, 2);
            groupFormationSpacing = cfg.GetValueFloat("EspaciadoFormacion", "Equipo", 3.0f);
            enableAutoRegroup = cfg.GetValueBool("AutoReagruparRezagados", "Equipo", true);
            autoRegroupDistance = ClampFloat(cfg.GetValueFloat("DistanciaAutoReagrupe", "Equipo", 260.0f), 60.0f, 500.0f);
            enableEscortVehicles = cfg.GetValueBool("EscoltaEnVehiculoRobado", "Equipo", true);
            escortRegroupDistance = ClampFloat(cfg.GetValueFloat("DistanciaReagrupeEscoltaVehiculo", "Equipo", 140.0f), 60.0f, 500.0f);
            driveSpeedNormal = ClampFloat(cfg.GetValueFloat("VelocidadConduccionNormal", "Equipo", 22.0f), 12.0f, 34.0f);
            driveSpeedFast = ClampFloat(cfg.GetValueFloat("VelocidadConduccionRapida", "Equipo", 36.0f), 20.0f, 50.0f);
            driveSpeedStraightMax = ClampFloat(cfg.GetValueFloat("VelocidadConduccionRectaMax", "Equipo", 45.0f), driveSpeedFast, 60.0f);
            guardHudMaxDistance = ClampFloat(cfg.GetValueFloat("DistanciaInfoGuardias", "Equipo", 35.0f), 5.0f, 120.0f);

            showStartupHelp = cfg.GetValueBool("MostrarAyudaAlIniciar", "Equipo", true);
        }

        private void LoadProgressionAndWorldConfig(SettingsFile cfg) {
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
            economyFreeTierMax = ClampInt(cfg.GetValueInteger("TramoLibreHasta", "Economia", 1500), 100, 100000);
            economyMidTierMax = ClampInt(cfg.GetValueInteger("TramoMedioHasta", "Economia", 5000), economyFreeTierMax + 100, 500000);
            economyMidTierCutPct = ClampInt(cfg.GetValueInteger("RecorteTramoMedioPct", "Economia", 20), 0, 90);
            economyHighTierMax = ClampInt(cfg.GetValueInteger("TramoAltoHasta", "Economia", 25000), economyMidTierMax + 100, 2000000);
            economyHighTierCutPct = ClampInt(cfg.GetValueInteger("RecorteTramoAltoPct", "Economia", 35), 0, 90);
            economyTopTierCutPct = ClampInt(cfg.GetValueInteger("RecorteTramoMuyAltoPct", "Economia", 50), 0, 95);
            economyLoyaltyBonus = ClampInt(cfg.GetValueInteger("BonoLealtadReparto", "Economia", 3), 0, 25);

            // Encargos infinitos de Reclutadores
            contractDeliveryMinutes = ClampInt(cfg.GetValueInteger("MinutosEntrega", "Encargos", 8), 2, 30);
            contractXpDelivery = ClampInt(cfg.GetValueInteger("XpPorEntrega", "Encargos", 35), 0, 500);
            contractXpAssault = ClampInt(cfg.GetValueInteger("XpPorAsalto", "Encargos", 50), 0, 500);
            contractLoyaltyBonus = ClampInt(cfg.GetValueInteger("LealtadPorEncargo", "Encargos", 4), 0, 25);
            contractStreakBonusPct = ClampInt(cfg.GetValueInteger("BonoRachaPct", "Encargos", 10), 0, 50);
            contractMaxStreakBonusPct = ClampInt(cfg.GetValueInteger("MaxBonoRachaPct", "Encargos", 40), 0, 200);
            contractTacticalBonusPct = ClampInt(cfg.GetValueInteger("BonoTacticoPct", "Encargos", 20), 0, 100);

            // Mecanico y Vehiculo personal
            initialRepairKits = ClampInt(cfg.GetValueInteger("KitsReparacionIniciales", "Mecanico", 3), 1, 10);
            repairDurationSec = ClampFloat(cfg.GetValueFloat("DuracionReparacionSeg", "Mecanico", 5.5f), 2.0f, 15.0f);
            repairAnimSetName = SafeTrim(cfg.GetValueString("AnimRepararSet", "Mecanico", "amb@default"));
            repairAnimClipName = SafeTrim(cfg.GetValueString("AnimRepararClip", "Mecanico", "Boot_Default"));
            // Auto-migrar configuracion antigua (amb@broken_d_def no contiene clips directos en Ambient.dat; el diccionario real es amb@default).
            if (string.Equals(repairAnimSetName, "amb@broken_d_def", StringComparison.OrdinalIgnoreCase)) {
                repairAnimSetName = "amb@default";
                if (string.Equals(repairAnimClipName, "Broken_D_Default", StringComparison.OrdinalIgnoreCase)) {
                    repairAnimClipName = "Boot_Default";
                }
            }
            xpPerMechanicRepair = ClampInt(cfg.GetValueInteger("XpPorReparar", "Mecanico", 20), 0, 500);
            loyaltyDeltaRepair = ClampInt(cfg.GetValueInteger("LealtadPorReparacion", "Mecanico", 6), -25, 50);
            if (repairAnimSetName.Length > 0) {
                try { mechanicAnimSet = new AnimationSet(repairAnimSetName); } catch { mechanicAnimSet = null; }
            }
            destroyedRecoveryPct = ClampInt(cfg.GetValueInteger("PorcentajeRecuperacionDestruido", "VehiculoPersonal", 12), 3, 50);
            vehicleTradeInPct = ClampInt(cfg.GetValueInteger("PorcentajeIntercambio", "VehiculoPersonal", 55), 10, 85);

            // Actualizaciones en GitHub
            enableUpdateCheck = cfg.GetValueBool("ComprobarActualizaciones", "Actualizaciones", true);
        }



        private void DetectSaveReloadAndMatchSlot(double deltaMs) {
            // Detectar cambio de partida cargada desde el menu de pausa (handle de ped nuevo o fundido largo).
            int curPedHandle = 0;
            try { curPedHandle = Player.Character.GetHashCode(); } catch { }
            if (lastPlayerPedHandle != 0 && curPedHandle != 0 && curPedHandle != lastPlayerPedHandle) {
                slotAutoMatchedForLoad = false;
                economyWarmupMs = 0.0;
                if (activeContract != null) CancelActiveContract("");
                CleanupPersonalVehicleTransientEntities();
                SafeDeleteBlip(previewSpotBlip);
                previewSpotBlip = null;
                pendingCarDriveOffs.Clear();
            }
            if (curPedHandle != 0) lastPlayerPedHandle = curPedHandle;

            bool screenFadedOutNow = false;
            try { screenFadedOutNow = GTA.Native.Function.Call<bool>("IS_SCREEN_FADED_OUT"); } catch { }
            if (screenFadedOutNow) {
                saveReloadFadeMs += deltaMs;
            } else {
                if (saveReloadFadeMs >= 2000.0 && !IsPlayerInInterior() && activeGuards.Count == 0) {
                    slotAutoMatchedForLoad = false;
                    economyWarmupMs = 0.0;
                }
                saveReloadFadeMs = 0.0;
            }

            if (enablePersistence && !slotAutoMatchedForLoad && economyWarmupMs >= 1200.0) {
                slotAutoMatchedForLoad = true;
                TryAutoSelectRosterSlotByFingerprint();
            }
        }

        private void UpdateGuardHudCache(double deltaMs) {
            // Ocultar momentaneamente el HUD de companeros cuando Niko apunta/dispara desde un vehiculo (vista despejada para drive-by).
            bool aimingInVeh = false;
            try {
                if (Player.Character.isInVehicle()) {
                    bool mouseAim = (Control.MouseButtons & (MouseButtons.Right | MouseButtons.Left)) != MouseButtons.None;
                    bool freeAim = false;
                    bool ctrlAim = false;
                    try { freeAim = GTA.Native.Function.Call<bool>("IS_PLAYER_TARGETTING_ANYTHING", 0); } catch { }
                    try { ctrlAim = GTA.Native.Function.Call<bool>("IS_CONTROL_PRESSED", 0, 6) || GTA.Native.Function.Call<bool>("IS_CONTROL_PRESSED", 0, 4); } catch { }
                    if (mouseAim || freeAim || ctrlAim || Player.Character.isShooting) {
                        aimingInVeh = true;
                    }
                }
            } catch { }
            if (aimingInVeh) {
                vehicleAimHudHideMs = 450.0;
            } else if (vehicleAimHudHideMs > 0.0) {
                vehicleAimHudHideMs = Math.Max(0.0, vehicleAimHudHideMs - deltaMs);
            }
            hideGuardHudForVehicleAim = (vehicleAimHudHideMs > 0.0);

            if (vehSelectHeadHudMs > 0.0) {
                vehSelectHeadHudMs = Math.Max(0.0, vehSelectHeadHudMs - deltaMs);
            }

            // Cachear estado ligero para DrawGuardHud (evita llamadas nativas cross-thread a 60-240 FPS en PerFrameDrawing).
            for (int hi = 0; hi < activeGuards.Count; hi++) {
                GuardEntry hg = activeGuards[hi];
                if (hg == null) continue;
                bool alive = false;
                try {
                    alive = Exists(hg.Ped) && !hg.Ped.isDead;
                    hg.HudAlive = alive;
                    if (alive) {
                        hg.HudInVehicle = hg.Ped.isInVehicle();
                        hg.HudHealth = Math.Max(0, hg.Ped.Health);
                        hg.HudArmor = Math.Max(0, hg.Ped.Armor);
                        if (hg.HudInVehicle) {
                            try {
                                Vehicle hv = hg.Ped.CurrentVehicle;
                                if (Exists(hv)) {
                                    hg.HudVehicle = hv;
                                    bool isBike = false;
                                    try { isBike = hv.Model.isBike; } catch { }
                                    Vector3 seatOff;
                                    if (IsPedDriver(hg.Ped, hv)) {
                                        seatOff = isBike ? new Vector3(0.0f, 0.15f, 1.05f) : new Vector3(-0.65f, 0.35f, 1.05f);
                                    } else {
                                        int maxPass = GetMaxPassengerSeats(hv);
                                        Ped rf = null;
                                        Ped lr = null;
                                        Ped rr = null;
                                        try { if (maxPass > 0) rf = hv.GetPedOnSeat(VehicleSeat.RightFront); } catch { }
                                        try { if (maxPass > 1) lr = hv.GetPedOnSeat(VehicleSeat.LeftRear); } catch { }
                                        try { if (maxPass > 2) rr = hv.GetPedOnSeat(VehicleSeat.RightRear); } catch { }
                                        if (isBike) {
                                            seatOff = new Vector3(0.0f, -0.55f, 0.95f);
                                        } else if (rf != null && IsSamePed(rf, hg.Ped)) {
                                            seatOff = new Vector3(0.65f, 0.35f, 1.05f);
                                        } else if (lr != null && IsSamePed(lr, hg.Ped)) {
                                            seatOff = new Vector3(-0.65f, -0.85f, 0.82f);
                                        } else if (rr != null && IsSamePed(rr, hg.Ped)) {
                                            seatOff = new Vector3(0.65f, -0.85f, 0.82f);
                                        } else {
                                            seatOff = new Vector3((hi % 2 == 0) ? -0.65f : 0.65f, -0.35f, 0.95f);
                                        }
                                    }
                                    hg.HudHeadOffset = seatOff;
                                    hg.HudHeadValid = true;
                                } else {
                                    hg.HudVehicle = null;
                                    hg.HudHeadValid = false;
                                }
                            } catch {
                                hg.HudVehicle = null;
                                hg.HudHeadValid = false;
                            }
                        } else {
                            hg.HudVehicle = null;
                            hg.HudHeadValid = false;
                        }
                    } else {
                        hg.HudVehicle = null;
                        hg.HudHeadValid = false;
                    }
                } catch {
                    hg.HudAlive = false;
                    hg.HudVehicle = null;
                    hg.HudHeadValid = false;
                }
            }
        }

        private void HandlePlayerDeathOrArrestCleanup() {
            StopVehicleShowroomPreview(true);
            StopGuardShowroomPreview(true);
            if (menuOpen) CloseMenu();
            CancelPendingCall();
            CancelMedicHeal();
            if (activeContract != null) {
                CancelActiveContract(L("Encargo fallido (has caido).", "Job failed (you died/busted)."));
            }
            lastObservedMoney = -1;
            economyWarmupMs = 0.0;
        }

        private void OnTick(object sender, EventArgs e) {
            try {
                DateTime now = DateTime.UtcNow;
                double deltaMs = (now - lastTickUtc).TotalMilliseconds;
                lastTickUtc = now;

                // Clamp delta so pauses/alt-tabs never accumulate billing or timers
                if (deltaMs < 0.0) deltaMs = 0.0;
                if (deltaMs > 2000.0) deltaMs = 2000.0;

                bool playerCharExists = Exists(Player.Character);
                bool playerAliveNow = false;
                if (playerCharExists) {
                    try {
                        playerAliveNow = Player.Character.isAlive && !Player.Character.isDead;
                    } catch { playerAliveNow = false; }
                }

                // Durante muerte/arresto/pantalla de hospital/carga (!isPlaying o !isAlive), NO tocar entidades ni blips
                // para evitar bloqueos del motor RAGE; solo marcar la bandera y limpiar limpiamente al reaparecer vivo.
                if (!Player.isPlaying || !playerCharExists || !playerAliveNow) {
                    isPlayerReady = false;
                    playerWasDownOrNotPlaying = true;
                    slotAutoMatchedForLoad = false;
                    saveReloadFadeMs = 0.0;
                    lastPlayerPedHandle = 0;
                    if (menuOpen) CloseMenu();
                    lastObservedMoney = -1;
                    economyWarmupMs = 0.0;
                    return;
                }
                isPlayerReady = true;

                if (playerWasDownOrNotPlaying) {
                    playerWasDownOrNotPlaying = false;
                    HandlePlayerDeathOrArrestCleanup();
                }

                try {
                    isGamePaused = GTA.Native.Function.Call<bool>("IS_PAUSE_MENU_ACTIVE");
                } catch {
                    isGamePaused = false;
                }
                if (isGamePaused) {
                    return;
                }

                // Vista previa 3D en vivo del concesionario de vehiculos o reclutamiento de companeros (rotacion fluida a 25Hz).
                if (menuOpen && menuView == "fixer_vehicles") {
                    if (guardShowroomPed != null || guardShowroomLoadingHash != 0) StopGuardShowroomPreview(false);
                    UpdateVehicleShowroomPreview(deltaMs);
                } else if (menuOpen && (menuView == "fixer_hire" || menuView == "fixer_skin_group" || menuView == "fixer_skin")) {
                    if (showroomPreviewVehicle != null || showroomLoadingModelHash != 0) StopVehicleShowroomPreview(false);
                    UpdateGuardShowroomPreview(deltaMs);
                } else {
                    if (showroomPreviewVehicle != null || showroomLoadingModelHash != 0) StopVehicleShowroomPreview(true);
                    if (guardShowroomPed != null || guardShowroomLoadingHash != 0) StopGuardShowroomPreview(true);
                    if (showroomCamera != null) {
                        try { if (showroomCamera.isActive) showroomCamera.Deactivate(); } catch { }
                        try { showroomCamera.Delete(); } catch { }
                        showroomCamera = null;
                        showroomSpotPos = Vector3.Zero;
                    }
                }

                // Acumular ticks rapidos de 40ms (para teclado instantaneo) y ejecutar la logica pesada cada 200ms.
                mainTickAccumMs += deltaMs;
                if (mainTickAccumMs < 200.0) {
                    return;
                }
                double stepMs = mainTickAccumMs;
                mainTickAccumMs = 0.0;

                DetectSaveReloadAndMatchSlot(stepMs);

                if (menuOpen) {
                    menuStatusRefreshMs += stepMs;
                    if (menuStatusRefreshMs >= 1500.0) {
                        menuStatusRefreshMs = 0.0;
                        cachedMenuStatusLine = BuildMenuStatusLine();
                    }
                } else {
                    UpdateGuardHudCache(stepMs);
                }

                if (showStartupHelp && !startupNoticeShown) {
                    startupNoticeElapsedMs += stepMs;
                    if (startupNoticeElapsedMs >= 5000.0) {
                        startupNoticeShown = true;
                        int savedCount = GetReserveContacts().Count;
                        if (enablePersistence && savedCount > 0) {
                            ShowMessage(L("PaidBodyguards activo | " + savedCount + " contacto(s) en agenda | " + keyMenu + ": menu | " + keyCall + ": llamar", "PaidBodyguards active | " + savedCount + " contact(s) in roster | " + keyMenu + ": menu | " + keyCall + ": call"), 5500);
                        } else {
                            ShowMessage(L("PaidBodyguards activo | " + keyMenu + ": menu | " + keyInteractFixer + ": hablar con Reclutador | " + keyMedicHeal + ": medico", "PaidBodyguards active | " + keyMenu + ": menu | " + keyInteractFixer + ": talk to Recruiter | " + keyMedicHeal + ": medic"), 5000);
                        }
                    }
                }

                // Clean up dead or removed bodyguards (permadeath removes them from agenda)
                CleanupGuards();

                if (!Player.Character.isAlive) {
                    HandlePlayerDeathOrArrestCleanup();
                    return;
                }

                if (medicCooldownMs > 0.0) {
                    medicCooldownMs = Math.Max(0.0, medicCooldownMs - stepMs);
                }

                // Pending phone call completion
                UpdatePendingCallTimers(stepMs);

                // Field medic healing state machine
                if (healStage != HealStage.None) {
                    UpdateMedicHeal(stepMs);
                } else if (!menuOpen && enableAutoMedicHeal && medicCooldownMs <= 0.0 && Player.Character.Health > 100 && Player.Character.Health <= emergencyHealthThreshold) {
                    TryStartMedicHeal(true);
                }

                // Reanimacion de guardias caidos y cooldown del jugador
                if (playerReviveCooldownMs > 0.0) {
                    playerReviveCooldownMs = Math.Max(0.0, playerReviveCooldownMs - stepMs);
                }

                // Restaurar armas y tactica tras animacion de ceder municion
                UpdateAmmoTransferAnimation(stepMs);

                UpdateDownedGuards(stepMs);
                UpdateRevive(stepMs);

                if (!menuOpen) {
                    // Melee fists and Defender cover are refreshed while guards are active
                    UpdateMeleeCombat(stepMs);
                    if (!playerMeleeActive) {
                        UpdateDefensiveMode(stepMs);
                    }
                    UpdateCinematicState();
                    UpdateDrivingGuards(stepMs);
                    UpdateStoryNpcVehicleYield(stepMs);
                    UpdateFireDiscipline();
                    UpdateVehicleCombatDiscipline(stepMs);
                    UpdateTacticalCombatBrain(stepMs);
                    UpdateWantedPoliceCombat(stepMs);
                    UpdateGuardBanter(stepMs);
                    UpdateGuardProgression(stepMs);
                    UpdateGuardLoyalty(stepMs);
                    UpdateCombatWeaponSwitch(stepMs);
                    UpdateGuardGroundScavenge(stepMs);
                    UpdateRangedNoGunBehavior(stepMs);
                    UpdateGuardEscortVehicles(stepMs);
                    UpdateAutoRegroupStragglers(stepMs);
                }

                // Guardar agenda solo cuando el juego guarda partida (autosave/casa).
                if (enablePersistence) {
                    CheckGameSaveAndPersist(stepMs);
                }

                UpdateIncapacitatedRecoveries();
                if (!menuOpen) {
                    UpdateMissionEconomy(stepMs);
                    UpdateFixerZones(stepMs);
                    UpdateActiveContract(stepMs);
                    UpdateTheftReceiverDriveOff(stepMs);
                    UpdatePersonalVehicleState(stepMs);
                }
                UpdateTaxiArrivals(stepMs);
                UpdatePersonalVehicleDelivery(stepMs);
                UpdateExternalDeliveryDialogue(stepMs);
                UpdateMechanicRepair(stepMs);
                UpdateAutoUpdaterTick(stepMs);

                // Sincronizar estado real (HP/armadura/municion) para HUD y agenda.
                if (!menuOpen && activeGuards.Count > 0) {
                    syncElapsedMs += stepMs;
                    double syncIntervalMs = autoSaveIntervalSec * 1000.0;
                    if (syncIntervalMs < 1000.0) syncIntervalMs = 1000.0;
                    if (syncElapsedMs >= syncIntervalMs) {
                        syncElapsedMs = 0.0;
                        SyncActiveContacts();
                    }
                } else if (activeGuards.Count == 0) {
                    syncElapsedMs = 0.0;
                }

                // Salary processing (individual per guard) only while active guards exist
                if (activeGuards.Count == 0) {
                    return;
                }

                if (enableSalary) {
                    UpdateIndividualSalaries(stepMs);
                }
            } catch {
                // Prevent transient game errors from killing the script thread
            }
        }

        private void OnKeyDown(object sender, GTA.KeyEventArgs e) {
            try {
                if (e == null) return;
                Keys key = e.Key & Keys.KeyCode;
                if (key == Keys.None) return;
                if (isGamePaused) return;
                if (key == keyUnbug) { TryUnbugPlayer(); return; }
                if (menuOpen && (key == keyMenu || key == Keys.Escape)) {
                    HandleMenuKeyDown(key);
                    return;
                }
                if (!Player.isPlaying || !Exists(Player.Character) || !Player.Character.isAlive) return;
                if (menuOpen) {
                    HandleMenuKeyDown(key);
                    return;
                }
                HandleGameplayKeyDown(key);
            } catch (Exception ex) {
                ShowMessage(L("Error PaidBodyguards: ", "PaidBodyguards Error: ") + ex.Message, 4000);
            }
        }

        private void NavigateMenuBack() {
            confirmPendingIndex = -1;
            if (menuView == "fixer_skin") {
                if (HasMultipleSkinGroups(fixerSelectedTier)) NavigateMenuTo("fixer_skin_group");
                else NavigateMenuTo("fixer_hire");
            }
            else if (menuView == "fixer_skin_group") NavigateMenuTo("fixer_hire");
            else if (menuView == "fixer_guard_weapons") NavigateMenuTo("fixer_supplies");
            else if (menuView == "fixer_hire" || menuView == "fixer_supplies" || menuView == "fixer_contracts" || menuView == "fixer_vehicles") NavigateMenuTo("fixer_main");
            else if (menuView == "fixer_main") CloseMenu();
            else if (menuView == "personal_vehicle_delivery") { deliveryQueuedContactIds.Clear(); NavigateMenuTo("personal_vehicle"); }
            else if (menuView == "personal_vehicle") NavigateMenuTo("vehiculos");
            else if (menuView == "contract_spots_item") NavigateMenuTo("contract_spots_list");
            else if (menuView == "contract_spots_list" || menuView == "contract_spots_theft") NavigateMenuTo("contract_spots_root");
            else if (menuView == "contract_spots_root") NavigateMenuTo("ajustes_mapa");
            else if (menuView == "ajustes_hud" || menuView == "ajustes_ia" || menuView == "ajustes_mapa") NavigateMenuTo("ajustes");
            else if (menuView == "updates") NavigateMenuTo(string.IsNullOrEmpty(updatesMenuReturnView) ? "ajustes" : updatesMenuReturnView);
            else if (menuView == "agenda_slots") NavigateMenuTo("agenda");
            else if (menuView == "controles" || menuView == "estado" || menuView == "caidos") NavigateMenuTo("info");
            else if (menuView != "main") NavigateMenuTo("main");
            else CloseMenu();
        }

        private void HandleMenuKeyDown(Keys key) {
            if (key == keyUnbug) { TryUnbugPlayer(); return; }
            if (key == keyMenu) { CloseMenu(); return; }
            if ((key == Keys.Tab || key == Keys.Space || key == Keys.NumPad5) && menuView == "fixer_vehicles") { CycleShowroomVehicleExtraPreset(1); return; }
            if ((key == Keys.Tab || key == Keys.Space || key == Keys.NumPad5) && (menuView == "fixer_hire" || menuView == "fixer_skin_group" || menuView == "fixer_skin")) { CycleGuardShowroomVariant(1); return; }
            if (key == Keys.Escape || key == Keys.Space || key == Keys.Back) { NavigateMenuBack(); return; }
            if (key == Keys.Up || key == Keys.NumPad8) { MoveMenuSelection(-1); return; }
            if (key == Keys.Down || key == Keys.NumPad2) { MoveMenuSelection(1); return; }
            if ((key == Keys.Left || key == Keys.NumPad4) && menuView == "fixer_vehicles") { CycleSelectedVehicleColor(-1); return; }
            if ((key == Keys.Right || key == Keys.NumPad6) && menuView == "fixer_vehicles") { CycleSelectedVehicleColor(1); return; }
            if ((key == Keys.Left || key == Keys.NumPad4) && (menuView == "fixer_hire" || menuView == "fixer_skin_group")) { CycleSelectedRoleSkinInHireMenu(-1); return; }
            if ((key == Keys.Right || key == Keys.NumPad6) && (menuView == "fixer_hire" || menuView == "fixer_skin_group")) { CycleSelectedRoleSkinInHireMenu(1); return; }
            if (key == Keys.Enter || key == Keys.Return) { ExecuteSelectedMenuEntry(); return; }
            if (key == Keys.Delete && menuView == "agenda") { DeleteSelectedAgendaContact(); return; }
            if (key == Keys.Delete && menuView == "caidos") { DeleteSelectedFallenRecord(); return; }
            if (key == Keys.Delete && menuView == "contract_spots_list") { DeleteSelectedContractSpotFromMenu(); return; }
            if (key >= Keys.D1 && key <= Keys.D9) {
                int idx = (int)(key - Keys.D1);
                if (idx < menuEntries.Count) {
                    menuSelectedIndex = idx;
                    confirmPendingIndex = -1;
                    RefreshMenuEntryInfo();
                    if (menuView == "fixer_vehicles") RequestShowroomPreviewForCurrentMenuSelection(false);
                    else if (menuView == "fixer_hire" || menuView == "fixer_skin_group" || menuView == "fixer_skin") RequestGuardShowroomPreviewForSelection(false);
                }
            }
        }

        private void HandleGameplayKeyDown(Keys key) {
            if (key == keyMenu) OpenMenu();
            else if (key == keyInteractFixer) { if (!TryDeliverActiveContract()) TryInteractWithNearbyFixer(); }
            else if (key == keyRevive) TryPlayerRevive();
            else if (key == keyRecruit || key == keyBuyAmmo || key == keyHireTroop || key == keyHireElite || key == keyBuyWeapon || key == keyCycleWeapon)
                ShowMessage(L("Visita un Reclutador en el mapa (icono de persona) y pulsa " + keyInteractFixer + " para contratar o comprar.", "Visit a Recruiter on the map (person icon) and press " + keyInteractFixer + " to hire or buy."), 3200);
            else if (key == keyShareAmmo) TryShareAmmo();
            else if (key == keyMedicHeal) TryStartMedicHeal(false);
            else if (key == keyTactic) CycleTactic();
            else if (key == keySelectGuard) CycleSelectedGuard();
            else if (key == keyTacticSelected) CycleSelectedGuardTactic();
            else if (key == keyCombatStyle) CycleCombatStyle();
            else if (key == keyCall) StartCallSelectedContact();
            else if (key == keyChangeSeat) TryChangeSeat();
            else if (key == keyMakeDriver) TryMakeDriverHotkey();
            else if (key == keyTakeWheel) TryTakeWheelHotkey();
            else if (key == keyDriveWaypoint) TryDriveWaypointHotkey();
            else if (key == keyDriveSpeed) ToggleDrivingSpeed();
            else if (key == keyMechanicRepair) TryMechanicRepairHotkey();
            else if (key == keyToggleHud) ToggleGuardHud();
            else if (key == keyUnbug) TryUnbugPlayer();
        }


        private void PersistIniSetting(string section, string key, string value) {
            // Escritura manual de solo esa clave para no perder comentarios del INI (si falta la clave, la inserta en la seccion).
            try {
                string path = Path.Combine(Game.InstallFolder, "scripts\\PaidBodyguards.ini");
                if (!File.Exists(path)) return;
                List<string> lines = new List<string>(File.ReadAllLines(path));
                bool inSection = false;
                int lastSectionLine = -1;
                for (int i = 0; i < lines.Count; i++) {
                    string t = lines[i].Trim();
                    if (t.StartsWith("[")) {
                        inSection = t.Equals("[" + section + "]", StringComparison.OrdinalIgnoreCase);
                        if (inSection) lastSectionLine = i;
                        continue;
                    }
                    if (inSection) {
                        lastSectionLine = i;
                        if (t.StartsWith(key + "=", StringComparison.OrdinalIgnoreCase)) {
                            lines[i] = key + "=" + value;
                            File.WriteAllLines(path, lines.ToArray());
                            return;
                        }
                    }
                }
                if (lastSectionLine >= 0) {
                    lines.Insert(lastSectionLine + 1, key + "=" + value);
                    File.WriteAllLines(path, lines.ToArray());
                } else {
                    lines.Add("");
                    lines.Add("[" + section + "]");
                    lines.Add(key + "=" + value);
                    File.WriteAllLines(path, lines.ToArray());
                }
            } catch { }
        }

        private void ToggleGuardHud() {
            showGuardHud = !showGuardHud;
            ShowMessage(showGuardHud ? L("HUD de equipo: visible.", "Squad HUD: visible.") : L("HUD de equipo: oculto.", "Squad HUD: hidden."), 1800);
            PersistIniSetting("Equipo", "MostrarInfoGuardias", showGuardHud ? "true" : "false");
        }

        private void ToggleGuardHudLayout() {
            hudGuardBottomRight = !hudGuardBottomRight;
            ShowMessage(hudGuardBottomRight
                ? L("HUD de equipo: abajo a la derecha (solo nombre encima).", "Squad HUD: bottom-right (name-only overhead).")
                : L("HUD de equipo: informacion completa encima del companero.", "Squad HUD: full info above each guard."), 2400);
            PersistIniSetting("Equipo", "HudInfoAbajoDerecha", hudGuardBottomRight ? "true" : "false");
        }


        private void TryUnbugPlayer() {
            try {
                // Cerrar vista previa 3D, menu y restaurar control primero.
                try { StopVehicleShowroomPreview(true); } catch { }
                try { StopGuardShowroomPreview(true); } catch { }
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

                ShowMessage(L("Jugador reseteado (control restaurado).", "Player unstuck (control restored)."), 2000);
            } catch (Exception ex) {
                try { Player.CanControlCharacter = true; } catch { }
                ShowMessage(L("No se pudo desbugear: ", "Could not unbug player: ") + ex.Message, 3000);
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
                        ShowMessage(L("Sueldo de " + g.Contact.Name + " en 1 min: $" + eff, g.Contact.Name + "'s salary due in 1 min: $" + eff), 3500);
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
                ShowMessage(L("Sueldo pagado a " + g.Contact.Name + ": -$" + effectiveSalary + ".", "Paid salary to " + g.Contact.Name + ": -$" + effectiveSalary + "."), 3200);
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
                ShowMessage(L(name + " se fue por falta de pago ($" + effectiveSalary + ").", name + " quit due to unpaid salary ($" + effectiveSalary + ")."), 4000);
            }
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
                ShowMessage(L(lastDeadName + " ha caido (no se guarda agenda hasta que el juego guarde) | Quedan: " + activeGuards.Count + "/" + maxGuards, lastDeadName + " was KIA (roster saves on game save) | Remaining: " + activeGuards.Count + "/" + maxGuards), 4000);
            } else if (deadCount > 1) {
                ShowMessage(L(deadCount + " guardaespaldas cayeron (no se guarda agenda hasta que el juego guarde) | Quedan: " + activeGuards.Count + "/" + maxGuards, deadCount + " bodyguards KIA (roster saves on game save) | Remaining: " + activeGuards.Count + "/" + maxGuards), 4000);
            }
        }

        private string GetTacticLabel(TacticMode mode) {
            if (mode == TacticMode.Hold) return L("Defender", "Hold");
            if (mode == TacticMode.Aggressive) return L("Agresivo", "Aggressive");
            if (mode == TacticMode.Passive) return L("Pasivo", "Passive");
            return L("Seguir", "Follow");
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
                case Weapon.Shotgun_Basic: return L("Escopeta", "Shotgun");
                case Weapon.Shotgun_Baretta: return L("Escopeta C.", "Combat Shotg.");
                case Weapon.Rifle_AK47: return "AK-47";
                case Weapon.Rifle_M4: return "M4";
                case Weapon.SniperRifle_Basic: return L("Francotir.", "Sniper");
                case Weapon.SniperRifle_M40A1: return "M40A1";
                case Weapon.Melee_BaseballBat: return L("Bate", "Bat");
                case Weapon.Melee_Knife: return L("Cuchillo", "Knife");
                case Weapon.Unarmed:
                case Weapon.None: return L("Sin arma", "Unarmed");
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
            if (tier == GuardTier.Bum) return costRecruitBum;
            if (tier == GuardTier.Mechanic) return costRecruitMechanic;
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

        private void SafeReleasePed(Ped p) {
            try {
                if (Exists(p)) {
                    p.isRequiredForMission = false;
                    p.NoLongerNeeded();
                }
            } catch {
            }
        }

        private void SafeDeleteVehicle(Vehicle v) {
            try {
                if (Exists(v)) {
                    v.isRequiredForMission = false;
                    v.Delete();
                }
            } catch {
            }
        }

        private void SafeReleaseVehicle(Vehicle v) {
            try {
                if (Exists(v)) {
                    v.isRequiredForMission = false;
                    v.NoLongerNeeded();
                }
            } catch {
            }
        }

        private static void HeadingToForward2D(float headingDeg, out float fx, out float fy) {
            double rad = headingDeg * (Math.PI / 180.0);
            fx = -(float)Math.Sin(rad);
            fy = (float)Math.Cos(rad);
        }

        private bool FindStreetSpawnFacingPoint(Vector3 targetPos, float minDist, float maxDist, float fallbackRadius, out Vector3 spawnPos, out float spawnHeading) {
            if (TryFindOpenRoadNodeFacingTarget(targetPos, minDist, maxDist, true, targetPos, out spawnPos, out spawnHeading)) {
                return true;
            }
            spawnPos = World.GetNextPositionOnStreet(targetPos.Around(fallbackRadius));
            if (spawnPos == Vector3.Zero) {
                spawnHeading = 0.0f;
                return false;
            }
            spawnHeading = ComputeHeadingFromDelta(targetPos.X - spawnPos.X, targetPos.Y - spawnPos.Y);
            if (spawnHeading < 0.0f) spawnHeading += 360.0f;
            return true;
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

        private void UpdatePendingCallTimers(double deltaMs) {
            if (callPending) {
                callRemainingMs -= deltaMs;
                if (callRemainingMs <= 0.0) {
                    CompletePendingCall();
                }
            }
            if (recruiterCallPending) {
                recruiterCallRemainingMs -= deltaMs;
                if (recruiterCallRemainingMs <= 0.0) {
                    CompletePendingRecruiterCall();
                }
            }
        }

        private void ReleaseAmmoAnimLockedBystanders() {
            for (int i = 0; i < ammoAnimLockedBystanders.Count; i++) {
                GuardEntry bg = ammoAnimLockedBystanders[i];
                if (bg == null || !Exists(bg.Ped) || bg.Ped.isDead) continue;
                try {
                    if (!bg.MeleeWeaponHidden) bg.Ped.BlockWeaponSwitching = false;
                } catch { }
            }
            ammoAnimLockedBystanders.Clear();
        }

        private void UpdateAmmoTransferAnimation(double deltaMs) {
            if (ammoAnimRemainingMs <= 0.0) return;
            ammoAnimRemainingMs -= deltaMs;
            if (ammoAnimRemainingMs > 0.0) return;

            FinishAmmoTransferAnimationNow();
        }

        private void FinishAmmoTransferAnimationNow() {
            GuardEntry ag = ammoAnimGuard;
            Weapon restorePlayerW = ammoAnimPlayerWeapon;
            Weapon restoreGuardW = ammoAnimGuardWeapon;
            ammoAnimGuard = null;
            ammoAnimRemainingMs = 0.0;
            ammoAnimPlayerWeapon = Weapon.Unarmed;
            ammoAnimGuardWeapon = Weapon.Unarmed;
            ReleaseAmmoAnimLockedBystanders();
            try {
                if (restorePlayerW != Weapon.Unarmed && !Player.Character.isInVehicle()) {
                    Player.Character.Weapons.Select(restorePlayerW);
                }
            } catch { }
            if (ag != null && Exists(ag.Ped) && !ag.Ped.isDead) {
                try {
                    ag.Ped.BlockPermanentEvents = (currentTactic == TacticMode.Passive);
                    ag.Ped.Task.ClearAll();
                    if (combatStyle != CombatStyleMode.Melee && IsEquippableWeapon(restoreGuardW)) {
                        ag.Ped.Weapons.Select(restoreGuardW);
                    }
                    ApplyTacticToGuard(ag, ag.IndividualHold ? TacticMode.Hold : currentTactic);
                } catch { }
            }
        }

        private static WeaponFamily GetWeaponFamily(Weapon w) {
            string n = w.ToString();
            if (n.StartsWith("Handgun_")) return WeaponFamily.Handgun;
            if (n.StartsWith("SMG_")) return WeaponFamily.SMG;
            if (n.StartsWith("Shotgun_")) return WeaponFamily.Shotgun;
            if (n.StartsWith("Rifle_")) return WeaponFamily.Rifle;
            if (n.StartsWith("SniperRifle_")) return WeaponFamily.Sniper;
            return WeaponFamily.None;
        }

        private void EnsureGuardInPlayerGroup(GuardEntry g, int maxMembers) {
            if (g == null || !Exists(g.Ped) || g.Ped.isDead) return;
            try {
                if (Player.Group.MemberCount < maxMembers && !Player.Group.isMember(g.Ped)) {
                    Player.Group.AddMember(g.Ped, true);
                }
            } catch { }
        }

        private void RemoveGuardFromPlayerGroup(GuardEntry g) {
            if (g == null || !Exists(g.Ped)) return;
            try {
                if (Player.Group.isMember(g.Ped)) {
                    Player.Group.RemoveMember(g.Ped);
                }
            } catch { }
        }

        private void PlayUpperBodyGiveAnim(Ped p) {
            if (!Exists(p) || p.isDead) return;
            try {
                if (giveAnimSet != null && animGiveClipName.Length > 0) {
                    GTA.Native.Function.Call("REQUEST_ANIMS", animGiveSetName);
                    p.Task.PlayAnimation(giveAnimSet, animGiveClipName, 4.0f, upperBodyAnimFlags);
                }
            } catch { }
        }

        private static float ClampFloat(float val, float min, float max) {
            if (val < min) return min;
            if (val > max) return max;
            return val;
        }


    }
}
