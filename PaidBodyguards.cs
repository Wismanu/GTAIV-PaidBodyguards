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
            Bum,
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
            public bool HudInVehicle;
            public bool HudAlive;
            public int HudHealth;
            public int HudArmor;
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

        private class TaxiArrival {
            public GuardEntry Guard;
            public Vehicle Taxi;
            public Ped Driver;
            public Vector3 TargetPos;
            public double ElapsedMs;
            public double StuckMs;
            public bool Exiting;
            public double ExitWaitMs;
        }

        private enum ContractType {
            None,
            Delivery,
            ClearZone,
            VipEscort,
            DefendCargo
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
        }

        private class ContractSpot {
            public string Label;
            public Vector3 Pos;

            public ContractSpot(string label, float x, float y, float z) {
                Label = label;
                Pos = new Vector3(x, y, z);
            }
        }

        private class FixerZone {
            public string Id;
            public string District;
            public string FixerName;
            public string Subtitle;
            public Vector3 Position;
            public float Heading;
            public string FixerModel;
            public string EscortModel;
            public Weapon EscortWeapon;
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
        private static readonly string[] BanterRegroupLines = new string[] {
            "Ya te alcance, jefe.",
            "Perdon por el retraso, ya estoy aqui.",
            "Reagrupado y listo.",
            "Aqui estoy de nuevo, jefe."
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
        private static readonly string[] BanterRegroupLinesEn = new string[] {
            "Caught up with you, boss.", "Sorry for the delay, I'm here.",
            "Regrouped and ready.", "Back with you, boss."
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
            if (esPool == BanterRegroupLines) return BanterRegroupLinesEn;
            if (esPool == RecruiterSaleLines) return RecruiterSaleLinesEn;
            return esPool;
        }

        #region Estado y configuracion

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
        private int startupWaitTicks = 0;
        private bool callPending = false;
        private double callRemainingMs = 0.0;
        private GuardContact callingContact = null;
        private bool recruiterCallPending = false;
        private double recruiterCallRemainingMs = 0.0;
        private GuardContact recruiterCallingContact = null;
        private FixerZone recruiterCallingZone = null;
        private string recruiterCallingSkinLabel = "";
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
        private bool menuControlLocked = false;

        // Zonas de Fixers / Reclutadores (1 por isla) + catalogo de skins por tier
        private List<FixerZone> fixerZones = new List<FixerZone>();
        private FixerZone activeFixerZone = null;
        private GuardTier fixerSelectedTier = GuardTier.Civilian;
        private int fixerSupplyGuardIndex = -1;
        private double fixerScanMs = 0.0;
        private Dictionary<GuardTier, SkinOption[]> tierSkins = new Dictionary<GuardTier, SkinOption[]>();
        private Dictionary<GuardTier, int> selectedSkinIndexByTier = new Dictionary<GuardTier, int>();
        private ActiveContract activeContract = null;
        private double contractScanMs = 0.0;
        private int contractDeliveryMinutes = 8;
        private int contractXpDelivery = 35;
        private int contractXpAssault = 50;
        private int contractLoyaltyBonus = 4;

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
        private GTA.Font guardHudVehFont = null;
        private GTA.Font guardDialogueFont = null;

        // Ceder asiento / grupo a personajes de historia (Roman, Little Jacob, etc.)
        private double storyYieldScanMs = 0.0;
        private double storyControlLockMs = 0.0;
        private double cinematicGraceMs = 0.0;
        private bool isCinematicActive = false;
        private bool isGamePaused = false;
        private bool isPlayerReady = false;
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
        private float autoRegroupDistance = 160.0f;
        private double weaponSwitchScanMs = 0.0;
        private double autoRegroupScanMs = 0.0;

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
        private AnimationSet leanAnimSet = null;

        // Prices
        private int costRecruitBum = 100;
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
        private string animGiveSetName = "amb@atm";
        private string animGiveClipName = "m_putwalletaway_pocket";

        // Salary
        private bool enableSalary = true;
        private int salaryIntervalMinutes = 15;
        private int salaryBum = 25;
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
        private Weapon weaponBum = Weapon.Melee_BaseballBat;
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

        private int healthBum = 150;
        private int armorBum = 0;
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

        private int accuracyBum = 25;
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
                rosterSlotsDir = Path.Combine(Game.InstallFolder, "scripts\\PaidBodyguards_Slots");
                LoadConfig();
                InitTierSkins();
                InitFixerZones();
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

            // Idioma (auto detecta GET_CURRENT_LANGUAGE de GTA IV; es / en fuerza idioma)
            languageConfig = SafeTrim(cfg.GetValueString("Idioma", "Idioma", "auto"));
            DetectGameLanguage();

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
            keyInteractFixer = cfg.GetValueKey("InteractuarFixer", "Teclas", Keys.E);
            keySelectGuard = cfg.GetValueKey("SeleccionarGuardiaSiguiente", "Teclas", Keys.Decimal);
            keyTacticSelected = cfg.GetValueKey("CambiarTacticaSeleccionado", "Teclas", Keys.Divide);
            keyCombatStyle = cfg.GetValueKey("CambiarEstiloCombate", "Teclas", Keys.Multiply);
            keyUnbug = cfg.GetValueKey("DesbugearJugador", "Teclas", Keys.F8);

            // Prices
            costRecruitBum = Math.Max(0, cfg.GetValueInteger("ReclutarVagabundo", "Precios", 100));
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

            weaponBum = ParseWeapon(cfg.GetValueString("ArmaVagabundo", "Equipo", "Melee_BaseballBat"), Weapon.Melee_BaseballBat);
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

            healthBum = ClampInt(cfg.GetValueInteger("VidaVagabundo", "Equipo", 150), 120, 2000);
            armorBum = ClampInt(cfg.GetValueInteger("BlindajeVagabundo", "Equipo", 0), 0, 200);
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

            accuracyBum = ClampInt(cfg.GetValueInteger("PrecisionVagabundo", "Equipo", 25), 0, 100);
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
            autoRegroupDistance = ClampFloat(cfg.GetValueFloat("DistanciaAutoReagrupe", "Equipo", 160.0f), 35.0f, 350.0f);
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
                    isPlayerReady = false;
                    slotAutoMatchedForLoad = false;
                    if (menuOpen) CloseMenu();
                    lastObservedMoney = -1;
                    economyWarmupMs = 0.0;
                    return;
                }
                isPlayerReady = true;

                if (enablePersistence && !slotAutoMatchedForLoad && economyWarmupMs >= 1500.0) {
                    slotAutoMatchedForLoad = true;
                    TryAutoSelectRosterSlotByFingerprint();
                }

                try {
                    isGamePaused = GTA.Native.Function.Call<bool>("IS_PAUSE_MENU_ACTIVE");
                } catch {
                    isGamePaused = false;
                }
                if (isGamePaused) {
                    return;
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
                        }
                    } catch {
                        hg.HudAlive = false;
                    }
                }

                if (showStartupHelp && !startupNoticeShown) {
                    startupWaitTicks++;
                    if (startupWaitTicks >= 20) {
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
                    if (menuOpen) CloseMenu();
                    CancelPendingCall();
                    CancelMedicHeal();
                    if (activeContract != null) CancelActiveContract("Encargo fallido (has caido).");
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
                if (recruiterCallPending) {
                    recruiterCallRemainingMs -= deltaMs;
                    if (recruiterCallRemainingMs <= 0.0) {
                        CompletePendingRecruiterCall();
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
                                ag.Ped.BlockPermanentEvents = (currentTactic == TacticMode.Passive);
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
                UpdateFixerZones(deltaMs);
                UpdateTaxiArrivals(deltaMs);
                UpdateActiveContract(deltaMs);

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
                        if (menuView == "fixer_skin") {
                            menuView = "fixer_hire";
                            menuSelectedIndex = 0;
                            RefreshMenuEntryInfo();
                        } else if (menuView == "fixer_guard_weapons") {
                            menuView = "fixer_supplies";
                            menuSelectedIndex = 0;
                            RefreshMenuEntryInfo();
                        } else if (menuView == "fixer_hire" || menuView == "fixer_supplies" || menuView == "fixer_contracts") {
                            menuView = "fixer_main";
                            menuSelectedIndex = 0;
                            RefreshMenuEntryInfo();
                        } else if (menuView == "fixer_main") {
                            CloseMenu();
                        } else if (menuView == "agenda_slots") {
                            menuView = "agenda";
                            menuSelectedIndex = 0;
                            RefreshMenuEntryInfo();
                        } else if (menuView == "controles" || menuView == "estado" || menuView == "caidos") {
                            menuView = "info";
                            menuSelectedIndex = 0;
                            RefreshMenuEntryInfo();
                        } else if (menuView != "main") {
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
                } else if (e.Key == keyInteractFixer) {
                    if (!TryDeliverActiveContract()) {
                        TryInteractWithNearbyFixer();
                    }
                } else if (e.Key == keyRevive) {
                    TryPlayerRevive();
                } else if (e.Key == keyRecruit || e.Key == keyBuyAmmo || e.Key == keyHireTroop || e.Key == keyHireElite || e.Key == keyBuyWeapon || e.Key == keyCycleWeapon) {
                    ShowMessage("Visita un Reclutador en el mapa (icono de persona) y pulsa " + keyInteractFixer + " para contratar o comprar.", 3200);
                } else if (e.Key == keyShareAmmo) {
                    TryShareAmmo();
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
            if (useEnglish) lines = GetEnglishBanterPool(lines);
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
            if (loyalty >= loyaltyHighThreshold) return L("Alta (+" + loyaltyHighAccuracyBonus + " Prec)", "High (+" + loyaltyHighAccuracyBonus + " Acc)");
            if (loyalty < loyaltyLowThreshold) return L("Baja", "Low");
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
            if (level >= 9) return L("Leyenda", "Legend");
            if (level >= 6) return L("Experto", "Expert");
            if (level >= 3) return L("Veterano", "Veteran");
            return L("Novato", "Rookie");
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
            if (guardHudVehFont == null) {
                guardHudVehFont = new GTA.Font(0.0108f, FontScaling.ScreenUnits);
                guardHudVehFont.Effect = FontEffect.Edge;
                guardHudVehFont.EffectSize = 1;
                guardHudVehFont.EffectColor = System.Drawing.Color.Black;
            }
            if (guardDialogueFont == null) {
                guardDialogueFont = new GTA.Font(0.0175f, FontScaling.ScreenUnits);
                guardDialogueFont.Effect = FontEffect.Edge;
                guardDialogueFont.EffectSize = 1;
                guardDialogueFont.EffectColor = System.Drawing.Color.Black;
            }
        }

        private void BeginFrameCameraCache() {
            frameCamValid = false;
            try {
                Camera cam = Game.CurrentCamera;
                if (cam == null) return;

                frameCamPos = cam.Position;
                Vector3 forward = cam.Direction;
                if (forward.Length() < 0.0001f) return;
                forward.Normalize();

                Vector3 worldUp = new Vector3(0.0f, 0.0f, 1.0f);
                Vector3 right = Vector3.Cross(forward, worldUp);
                if (right.Length() < 0.0001f) return;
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

                float fovDeg = cam.FOV;
                if (fovDeg < 10.0f || fovDeg > 140.0f) fovDeg = 45.0f;
                float tanHalfV = (float)Math.Tan((fovDeg * (Math.PI / 180.0)) * 0.5);
                System.Drawing.Size res = Game.Resolution;
                float aspect = (res.Height > 0) ? ((float)res.Width / (float)res.Height) : (16.0f / 9.0f);

                frameCamForward = forward;
                frameCamRight = right;
                frameCamUp = up;
                frameCamTanHalfV = tanHalfV;
                frameCamTanHalfH = tanHalfV * aspect;
                frameCamValid = true;
            } catch {
                frameCamValid = false;
            }
        }

        private bool WorldToScreen(Vector3 worldPos, out float sx, out float sy, out float dist) {
            sx = 0.0f;
            sy = 0.0f;
            dist = 0.0f;
            if (!frameCamValid) return false;
            try {
                Vector3 rel = worldPos - frameCamPos;
                float depth = Vector3.Dot(rel, frameCamForward);
                if (depth <= 0.15f) return false;

                float xCam = Vector3.Dot(rel, frameCamRight);
                float yCam = Vector3.Dot(rel, frameCamUp);

                sx = 0.5f + (xCam / (depth * frameCamTanHalfH)) * 0.5f;
                sy = 0.5f - (yCam / (depth * frameCamTanHalfV)) * 0.5f;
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
            hudDrawnBoxes.Clear();

            // Info y dialogos flotantes encima de cada companero (solo DrawText con borde, cero rectangulos = cero parpadeo).
            int guardCount = activeGuards.Count;
            for (int i = 0; i < guardCount; i++) {
                if (i >= activeGuards.Count) break;
                GuardEntry g = activeGuards[i];
                if (g == null || !g.HudAlive || g.HudSpawnGraceMs > 0.0) continue;

                bool inVeh = g.HudInVehicle;

                // Usar Position + offset en Z en lugar de GetBonePosition desde PerFrameDrawing
                // para evitar crashes intermitentes en peds recien spawneados bajo DXVK.
                Vector3 headPos;
                try {
                    headPos = g.Ped.Position;
                    headPos.Z += inVeh ? 0.85f : 1.05f;
                } catch {
                    continue;
                }

                float sx, sy, dist;
                if (!WorldToScreen(headPos, out sx, out sy, out dist)) continue;
                if (dist > guardHudMaxDistance) continue;

                int hp = (g.HudHealth > 0) ? g.HudHealth : Math.Max(0, g.Contact.Health);
                int maxHp = Math.Max(1, g.Contact.MaxHealth);
                int armor = Math.Max(0, g.HudArmor);

                string ammoText = enableLimitedAmmo ? (Math.Max(0, g.Contact.Ammo).ToString() + "/" + GetMaxAmmoForWeapon(g.Contact.PrimaryWeapon).ToString()) : "inf";
                bool wounded = IsGuardWounded(hp, maxHp);
                string status = g.Downed ? L("CAIDO", "DOWNED") : (wounded ? L("HERIDO", "WOUNDED") : "OK");
                if (g.IndividualHold && !g.Downed) status += "/HOLD";
                if (g.DrivingToWaypoint) status += "/WP";

                int lv = ClampInt(g.Contact.Level, 1, maxLevel);
                string sel = (i == selectedGuardIndex) ? "> " : "";
                string lvTag = enableLevels ? (" Lv." + lv) : "";
                string line1 = inVeh
                    ? (sel + g.Contact.Name + lvTag + " [" + status + "]")
                    : (sel + g.Contact.Name + lvTag + " (" + g.Contact.RoleName + ") [" + status + "]");
                string line2 = "HP " + hp + "/" + maxHp + "  " + L("CH ", "AR ") + armor + "/" + g.Contact.MaxArmor + "  " + L("Mun ", "Ammo ") + ammoText;
                string line3 = "";
                if (!inVeh) {
                    if (enableLevels) {
                        line3 = "XP " + ((lv >= maxLevel) ? "MAX" : (Math.Max(0, g.Contact.XP) + "/" + GetXpForNextLevel(lv)));
                    }
                    if (enableLoyalty) {
                        int loy = ClampInt(g.Contact.Loyalty, 0, 100);
                        string loyTag = L("Leal ", "Loy ") + loy + "%" + (loy >= loyaltyHighThreshold ? "*" : "");
                        line3 = (line3.Length > 0) ? (line3 + "  " + loyTag) : loyTag;
                    }
                    if (g.Contact.Kills > 0) {
                        string killTag = L("Bajas ", "Kills ") + g.Contact.Kills;
                        line3 = (line3.Length > 0) ? (line3 + "  " + killTag) : killTag;
                    }
                    if (g.Contact.Knockdowns > 0) {
                        string kdTag = L("Derrib ", "KO ") + g.Contact.Knockdowns;
                        line3 = (line3.Length > 0) ? (line3 + "  " + kdTag) : kdTag;
                    }
                }
                bool hasLine3 = line3.Length > 0;

                GTA.Font activeFont = inVeh ? guardHudVehFont : guardHudFont;
                float boxW = inVeh ? 0.24f : 0.34f;
                float lineH = inVeh ? 0.0110f : 0.0132f;
                float dialogueLineH = inVeh ? 0.0145f : 0.0185f;

                bool hasDialogue = !string.IsNullOrEmpty(g.FloatingDialogue) && g.FloatingDialogueMs > 0.0;
                int infoLines = 2 + (hasLine3 ? 1 : 0);
                float totalH = (infoLines * lineH) + (hasDialogue ? dialogueLineH : 0.0f);
                float topY = sy - totalH;
                float leftX = sx - (boxW * 0.5f);

                // Anti-solapamiento: si dos companeros (especialmente en vehiculo) se proyectan cerca en pantalla,
                // desplazar verticalmente la etiqueta para que nunca se monten una encima de otra.
                System.Drawing.RectangleF myBox = new System.Drawing.RectangleF(leftX, topY, boxW, totalH + 0.004f);
                for (int tries = 0; tries < 6; tries++) {
                    bool overlaps = false;
                    for (int bi = 0; bi < hudDrawnBoxes.Count; bi++) {
                        System.Drawing.RectangleF other = hudDrawnBoxes[bi];
                        bool horizOverlap = Math.Abs((myBox.X + myBox.Width * 0.5f) - (other.X + other.Width * 0.5f)) < ((myBox.Width + other.Width) * 0.36f);
                        bool vertOverlap = (myBox.Y < other.Y + other.Height) && (myBox.Y + myBox.Height > other.Y);
                        if (horizOverlap && vertOverlap) {
                            overlaps = true;
                            topY = other.Y - totalH - 0.006f;
                            myBox = new System.Drawing.RectangleF(leftX, topY, boxW, totalH + 0.004f);
                            break;
                        }
                    }
                    if (!overlaps) break;
                }
                hudDrawnBoxes.Add(myBox);

                System.Drawing.Color headerColor = System.Drawing.Color.FromArgb(255, 110, 240, 110);
                if (g.Downed) headerColor = System.Drawing.Color.FromArgb(255, 255, 90, 80);
                else if (wounded) headerColor = System.Drawing.Color.FromArgb(255, 255, 220, 90);
                if (i == selectedGuardIndex && !g.Downed) headerColor = System.Drawing.Color.FromArgb(255, 110, 225, 255);

                float curY = topY;
                if (hasDialogue) {
                    e.Graphics.DrawText("\"" + g.FloatingDialogue + "\"", new System.Drawing.RectangleF(leftX, curY, boxW, dialogueLineH + 0.004f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(255, 255, 240, 120), inVeh ? guardHudFont : guardDialogueFont);
                    curY += dialogueLineH;
                }
                e.Graphics.DrawText(line1, new System.Drawing.RectangleF(leftX, curY, boxW, lineH + 0.003f), TextAlignment.Center | TextAlignment.Top, headerColor, activeFont);
                curY += lineH;
                e.Graphics.DrawText(line2, new System.Drawing.RectangleF(leftX, curY, boxW, lineH + 0.003f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.White, activeFont);
                curY += lineH;
                if (hasLine3) {
                    System.Drawing.Color line3Color = System.Drawing.Color.FromArgb(255, 165, 215, 255);
                    if (enableLoyalty && g.Contact.Loyalty < loyaltyLowThreshold) line3Color = System.Drawing.Color.FromArgb(255, 255, 150, 120);
                    e.Graphics.DrawText(line3, new System.Drawing.RectangleF(leftX, curY, boxW, lineH + 0.003f), TextAlignment.Center | TextAlignment.Top, line3Color, activeFont);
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
            string money = "0";
            try { money = Player.Money.ToString(); } catch { }
            string selName = "-";
            GuardEntry sel = GetSelectedGuard();
            if (sel != null) selName = sel.Contact.Name;
            return "$" + money + " | " + L("Activos ", "Active ") + activeGuards.Count + "/" + maxGuards + " | " + L("Reserva ", "Reserve ") + reserveCount + " (Incap " + incapCount + ") | " + L("Tactica ", "Tactic ") + GetTacticLabel(currentTactic) + " | Sel " + selName + " | Kits " + kits;
        }

        private void OnPerFrameDrawing(object sender, GTA.GraphicsEventArgs e) {
            try {
                if (isGamePaused || !isPlayerReady) return;

                bool needWorldHud = !menuOpen && !isCinematicActive
                    && ((showGuardHud && activeGuards.Count > 0) || anyFixerSpawned || (activeContract != null && (activeContract.WaitingLootPickup || (activeContract.EncounterSpawned && activeContract.BuyerPed != null))));
                if (needWorldHud) {
                    BeginFrameCameraCache();
                } else {
                    frameCamValid = false;
                }

                if (showGuardHud && activeGuards.Count > 0) DrawGuardHud(e);
                if (anyFixerSpawned) DrawFixerHud(e);
                if (activeContract != null) DrawContractHud(e);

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
                if (menuView == "agenda") title = L("PAID BODYGUARDS - AGENDA", "PAID BODYGUARDS - ROSTER");
                else if (menuView == "agenda_slots") title = L("PAID BODYGUARDS - RANURAS DE GUARDADO", "PAID BODYGUARDS - SAVE SLOTS");
                else if (menuView == "acciones") title = L("PAID BODYGUARDS - ORDENES Y COMBATE", "PAID BODYGUARDS - ORDERS & COMBAT");
                else if (menuView == "vehiculos") title = L("PAID BODYGUARDS - VEHICULOS", "PAID BODYGUARDS - VEHICLES");
                else if (menuView == "ajustes") title = L("PAID BODYGUARDS - AJUSTES DEL MOD", "PAID BODYGUARDS - MOD SETTINGS");
                else if (menuView == "info") title = L("PAID BODYGUARDS - INFO Y CONTROLES", "PAID BODYGUARDS - INFO & CONTROLS");
                else if (menuView == "caidos") title = L("PAID BODYGUARDS - CAIDOS EN COMBATE", "PAID BODYGUARDS - FALLEN MEMORIAL");
                else if (menuView == "fixer_main") title = L("RECLUTADOR - ", "RECRUITER - ") + (activeFixerZone != null ? activeFixerZone.District.ToUpperInvariant() : L("CONTACTO", "CONTACT"));
                else if (menuView == "fixer_hire") title = L("RECLUTADOR - CONTRATAR PERSONAL", "RECRUITER - HIRE CREW");
                else if (menuView == "fixer_skin") title = L("RECLUTADOR - ELEGIR APARIENCIA", "RECRUITER - CHOOSE APPEARANCE");
                else if (menuView == "fixer_supplies") title = L("RECLUTADOR - SUMINISTROS", "RECRUITER - SUPPLIES");
                else if (menuView == "fixer_contracts") title = L("RECLUTADOR - ENCARGOS Y CONTRATOS", "RECRUITER - CONTRACTS & JOBS");
                else if (menuView == "fixer_guard_weapons") {
                    string gName = (fixerSupplyGuardIndex >= 0 && fixerSupplyGuardIndex < activeGuards.Count) ? activeGuards[fixerSupplyGuardIndex].Contact.Name.ToUpperInvariant() : L("GUARDIA", "GUARD");
                    title = L("RECLUTADOR - ARMAS PARA ", "RECRUITER - WEAPONS FOR ") + gName;
                }
                else if (menuView == "equipo") title = L("PAID BODYGUARDS - EQUIPO", "PAID BODYGUARDS - SQUAD");
                else if (menuView == "guard_actions") {
                    title = L("PAID BODYGUARDS - ORDEN INDIVIDUAL", "PAID BODYGUARDS - GUARD ORDERS");
                    try {
                        if (menuSelectedGuardIndex >= 0 && menuSelectedGuardIndex < activeGuards.Count) {
                            title += " > " + activeGuards[menuSelectedGuardIndex].Contact.Name;
                        }
                    } catch { }
                }
                else if (menuView == "arsenal") title = L("PAID BODYGUARDS - ARSENAL", "PAID BODYGUARDS - LOADOUT");
                else if (menuView == "controles") title = L("PAID BODYGUARDS - CONTROLES", "PAID BODYGUARDS - CONTROLS");
                else if (menuView == "estado") title = L("PAID BODYGUARDS - RESUMEN", "PAID BODYGUARDS - SUMMARY");
                e.Graphics.DrawText(title, new System.Drawing.RectangleF(innerX, panelY + MenuTitleY, innerW, MenuTitleH), TextAlignment.Left | TextAlignment.VerticalCenter, menuTitleFont);

                string status = BuildMenuStatusLine();
                e.Graphics.DrawText(status, new System.Drawing.RectangleF(innerX, panelY + MenuStatusY, innerW, MenuStatusH), TextAlignment.Left | TextAlignment.VerticalCenter, menuHintFont);

                string help = L("Arriba/Abajo mover (1-9 salta)  |  Enter seleccionar  |  Esc/Back volver  |  F10 cerrar", "Up/Down move (1-9 jump)  |  Enter select  |  Esc/Back return  |  F10 close");
                if (menuView == "agenda") help = L("Arriba/Abajo mover  |  Enter llamar  |  Supr borrar  |  Esc/Back volver  |  F10 cerrar", "Up/Down move  |  Enter call  |  Del remove  |  Esc/Back return  |  F10 close");
                else if (menuView == "caidos") help = L("Arriba/Abajo mover  |  Supr borrar registro  |  Esc/Back volver  |  F10 cerrar", "Up/Down move  |  Del remove entry  |  Esc/Back return  |  F10 close");
                else if (menuView == "fixer_hire") help = L("Arriba/Abajo rol  |  Enter elegir apariencia/skin  |  Esc volver", "Up/Down role  |  Enter choose skin  |  Esc back");
                else if (menuView == "fixer_skin") help = L("Arriba/Abajo skin  |  Enter contratar con esta skin  |  Esc volver", "Up/Down skin  |  Enter hire with this skin  |  Esc back");
                else if (menuView == "fixer_guard_weapons") help = L("Arriba/Abajo arma  |  Enter comprar para este companero  |  Esc volver", "Up/Down weapon  |  Enter buy for this guard  |  Esc back");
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
                        label = prefix + L("CONFIRMAR: ", "CONFIRM: ") + TruncateMenuText(entry.Label ?? "", 24);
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
                if (selectedEntry.IsAction) infoText += L("\n\nEnter: ejecutar", "\n\nEnter: execute");
                if (selectedEntry.RequiresConfirm) {
                    infoText += (confirmPendingIndex == menuSelectedIndex) ? L("\n\nEnter de nuevo para CONFIRMAR (Esc cancela).", "\n\nPress Enter again to CONFIRM (Esc cancels).") : L("\n\nRequiere confirmacion.", "\n\nRequires confirmation.");
                }
                e.Graphics.DrawText(infoText, new System.Drawing.RectangleF(infoX, infoY, infoW, infoH), TextAlignment.Left | TextAlignment.Top, menuInfoFont);

                if (total > maxVisible) {
                    string scrollText = L("Mostrando ", "Showing ") + (start + 1) + "-" + (start + maxVisible) + L(" de ", " of ") + total;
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
            } else if (menuView == "agenda_slots") {
                BuildAgendaSlotsMenuEntries();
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
            } else if (menuView == "fixer_main") {
                BuildFixerMainMenuEntries();
            } else if (menuView == "fixer_hire") {
                BuildFixerHireMenuEntries();
            } else if (menuView == "fixer_skin") {
                BuildFixerSkinMenuEntries();
            } else if (menuView == "fixer_supplies") {
                BuildFixerSuppliesMenuEntries();
            } else if (menuView == "fixer_contracts") {
                BuildFixerContractsMenuEntries();
            } else if (menuView == "fixer_guard_weapons") {
                BuildFixerGuardWeaponsMenuEntries();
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
            string equipoLabel = L("Equipo (", "Squad (") + activeGuards.Count + "/" + maxGuards + ")";
            string agendaLabel = L("Agenda (", "Roster (") + reserveCount + ")";

            AddMenuEntry(equipoLabel, L("Guardias activos, stats, arsenal y ordenes individuales.", "Active guards, stats, loadout, and individual orders."), true, () => NavigateMenuTo("equipo"));
            AddMenuEntry(agendaLabel, L("Contactos en reserva (Enter llamar, Supr borrar). Incapacitados: ", "Reserve contacts (Enter call, Del delete). Incapacitated: ") + incapCount + ".", true, () => NavigateMenuTo("agenda"));
            AddMenuEntry(L("Ordenes y Combate", "Orders & Combat"), L("Tactica global, estilo de combate, formacion, curacion, estabilizar, reagrupar y despedir.", "Global tactic, combat style, formation, healing, stabilize, regroup, and dismiss."), true, () => NavigateMenuTo("acciones"));
            AddMenuEntry(L("Vehiculos", "Vehicles"), L("Asientos, poner conductor, retomar volante, velocidad normal/rapida y waypoint.", "Seats, assign driver, take wheel, normal/fast driving, and waypoint."), true, () => NavigateMenuTo("vehiculos"));
            AddMenuEntry(L("Ajustes del mod", "Mod Settings"), L("HUD, disciplina de fuego, comentarios, auto-reagrupe, economia de misiones y desbugear.", "HUD, fire discipline, banter, auto-regroup, mission economy, and unbug."), true, () => NavigateMenuTo("ajustes"));
            AddMenuEntry(L("Info y Controles", "Info & Controls"), L("Resumen del equipo, registro de caidos en combate (" + fallenRoster.Count + ") y teclas rapidas.\nPara contratar o comprar suministros, visita un Reclutador (icono de persona en el mapa).", "Squad summary, fallen memorial (" + fallenRoster.Count + "), and hotkeys.\nVisit a Recruiter (person icon on map) to hire crew, buy gear, or take jobs."), true, () => NavigateMenuTo("info"));
            AddMenuEntry(L("Cerrar", "Close"), L("Cerrar el menu (F10 / Esc).", "Close menu (F10 / Esc)."), true, CloseMenu);
        }

        private void BuildAgendaMenuEntries() {
            List<GuardContact> res = GetReserveContacts();
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu principal (Esc/Backspace).", "Return to main menu (Esc/Backspace)."), true, () => NavigateMenuTo("main"));
            AddMenuEntry(L("Ranura de guardado: ", "Save slot: ") + activeRosterSlot, L("Cada ranura de GTA IV (SGTA4xx) guarda su propia agenda independiente.\nPulsa Enter para cambiar manualmente a la agenda de otra ranura guardada.", "Each GTA IV save slot (SGTA4xx) stores its own independent roster.\nPress Enter to manually switch to another saved slot's roster."), true, () => NavigateMenuTo("agenda_slots"), System.Drawing.Color.FromArgb(255, 160, 235, 255));

            if (res.Count == 0) {
                AddMenuEntry(L("(Agenda vacia)", "(Roster empty)"), L("No hay contactos en reserva. Los guardias despedidos/sobrevivientes aparecen aqui.", "No reserve contacts. Dismissed/surviving guards appear here."), false, null);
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
                string loyInfo = enableLoyalty ? (L("\nLealtad: ", "\nLoyalty: ") + ClampInt(c.Loyalty, 0, 100) + "% (" + GetLoyaltyLabel(c.Loyalty) + ")") : "";
                string lvInfo = enableLevels ? (L("\nNivel: ", "\nLevel: ") + BuildLevelXpText(c) + L(" | Prec: ", " | Acc: ") + GetEffectiveAccuracy(c) + "%") : (L("\nPrec: ", "\nAcc: ") + GetEffectiveAccuracy(c) + "%");
                string label = (idx + 1) + ". " + c.Name + lvTag + " (" + c.RoleName + ")" + (incap ? " [INCAP " + remaining + "]" : " [$" + costRecall + "]");
                string info = (incap
                    ? L("Estado: INCAPACITADO\nDisponible en: " + remaining + "\nNo se puede llamar hasta recuperarse.\nSupr: eliminar contacto.\nEsc/Backspace: volver.\n\n", "Status: INCAPACITATED\nAvailable in: " + remaining + "\nCannot be called until recovered.\nDel: remove contact.\nEsc/Backspace: back.\n\n")
                    : L("Enter: llamar (costo $" + costRecall + ").\nSupr: eliminar contacto.\nEsc/Backspace: volver.\n\n", "Enter: call (cost $" + costRecall + ").\nDel: remove contact.\nEsc/Backspace: back.\n\n"))
                    + c.Name + " (" + c.RoleName + ")" + lvInfo + loyInfo
                    + "\nHP " + c.Health + "/" + c.MaxHealth
                    + L(" | Chal ", " | Armor ") + c.Armor + "/" + c.MaxArmor
                    + kitText
                    + L("\nArma: ", "\nWeapons: ") + armas
                    + L("\nMunicion: ", "\nAmmo: ") + (enableLimitedAmmo ? (c.Ammo + "/" + GetMaxAmmoForWeapon(c.PrimaryWeapon)) : "inf")
                    + L("\nSueldo: $", "\nSalary: $") + GetEffectiveSalary(c)
                    + L("\nHistorial: Bajas " + c.Kills + " | Derribados " + c.Knockdowns + " | Curas " + c.HealsDone + " | Caidas " + c.TimesDowned, "\nRecord: Kills " + c.Kills + " | KOs " + c.Knockdowns + " | Heals " + c.HealsDone + " | Downed " + c.TimesDowned);
                AddMenuEntry(label, info, true, () => { CallReserveContactByIndex(idx); }, incap ? System.Drawing.Color.FromArgb(255, 255, 110, 110) : System.Drawing.Color.White);
            }
        }

        private void BuildAccionesMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu principal.", "Return to main menu."), true, () => NavigateMenuTo("main"));
            AddMenuEntry(L("Tactica global: ", "Global tactic: ") + GetTacticLabel(currentTactic), L("Cicla tactica (Seguir / Defender / Agresivo / Pasivo). Tecla rapida: ", "Cycle tactic (Follow / Hold / Aggressive / Passive). Hotkey: ") + keyTactic + ".", true, () => { CycleTactic(); BuildMenuEntries(); });
            AddMenuEntry(L("Estilo de combate: ", "Combat style: ") + GetCombatStyleLabel(combatStyle), L("Cicla el estilo de pelea del equipo: Ambos / A distancia / Melee. Tecla rapida: ", "Cycle squad combat style: Both / Ranged / Melee. Hotkey: ") + keyCombatStyle + ".", true, () => { CycleCombatStyle(); BuildMenuEntries(); });
            AddMenuEntry(L("Formacion equipo: ", "Squad formation: ") + GetFormationLabel(), L("Cicla la formacion nativa del grupo (Auto / 0-4). Aplica a la tactica Seguir.", "Cycle native group formation (Auto / 0-4). Applies to Follow."), true, CycleGroupFormation);
            AddMenuEntry(L("Reagrupar equipo (desatascar)", "Regroup squad (unstuck)"), L("Trae a todos los guardias activos cerca de ti (o los sube a tu coche si hay espacio). Util si se quedan trabados.", "Brings all active guards next to you (or into your vehicle). Useful if stuck."), true, () => { CloseMenu(); RegroupGuards(-1); });
            AddMenuEntry(L("Pedir curacion (medico/elite)", "Request healing (medic/elite)"), L("Solicita curacion medica a distancia. Tecla rapida: ", "Request field healing from a Medic/Elite. Hotkey: ") + keyMedicHeal + ".", true, () => TryStartMedicHeal(false));
            AddMenuEntry(L("Curar equipo", "Heal squad"), L("Un medico o elite cura a alguien (tu o guardia mas herido). Tecla rapida: ", "A medic/elite heals wounded squad members. Hotkey: ") + keyHeal + ".", true, TryHealSquad);
            AddMenuEntry(L("Estabilizar guardia caido", "Stabilize downed guard"), L("Estabiliza al guardia caido cercano para que no muera (incapacitado 15 min). Tecla rapida: ", "Stabilize a nearby downed guard so they survive (incapacitated 15 min). Hotkey: ") + keyRevive + ".", true, TryPlayerRevive);
            AddMenuEntry(L("Despedir seleccionado", "Dismiss selected"), L("Despide al guardaespaldas seleccionado/cercano (vuelve a la agenda). Tecla: ", "Dismiss selected/closest guard back to roster. Hotkey: ") + keyDismiss + ".", true, DismissClosestGuard, System.Drawing.Color.FromArgb(255, 255, 160, 120), true);
            AddMenuEntry(L("Despedir todos", "Dismiss all"), L("Despide a todos los guardaespaldas activos (vuelven a la agenda).", "Dismiss all active guards back to your roster."), true, DismissAllGuards, System.Drawing.Color.FromArgb(255, 255, 160, 120), true);
            if (activeContract != null) {
                AddMenuEntry(L("Cancelar encargo actual", "Cancel active contract"), L("Abandona el encargo en curso (", "Abandon current contract (") + activeContract.LocationLabel + ").", true, () => { CancelActiveContract(L("Encargo cancelado.", "Contract cancelled.")); BuildMenuEntries(); }, System.Drawing.Color.FromArgb(255, 255, 130, 130), true);
            }
        }

        private void BuildVehiculosMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu principal.", "Return to main menu."), true, () => NavigateMenuTo("main"));
            AddMenuEntry(L("Cambiar asiento", "Switch seat"), L("Mueve al guardia seleccionado (o uno del coche) al siguiente asiento libre. Tecla: ", "Move selected guard to the next free passenger seat. Hotkey: ") + keyChangeSeat + ".", true, () => { CloseMenu(); TryChangeSeat(); });
            AddMenuEntry(L("Poner guardia como conductor", "Set guard as driver"), L("Intercambia asientos y pone al guardia seleccionado al volante. Tecla: ", "Swap seats and put selected guard at the wheel. Hotkey: ") + keyMakeDriver + ".", true, () => { CloseMenu(); TryMakeDriverHotkey(); });
            AddMenuEntry(L("Tomar el volante", "Take the wheel"), L("Vuelves al asiento de conductor y el guardia pasa a pasajero. Tecla: ", "Return to driver seat and move guard to passenger. Hotkey: ") + keyTakeWheel + ".", true, () => { CloseMenu(); TryTakeWheelHotkey(); });
            AddMenuEntry(L("Conducir al waypoint", "Drive to waypoint"), L("El guardia conductor conduce al punto marcado en el mapa. Tecla: ", "Guard driver drives to your map waypoint. Hotkey: ") + keyDriveWaypoint + ".", true, () => { CloseMenu(); TryDriveSelectedToWaypoint(); });
            AddMenuEntry(L("Velocidad conduccion: ", "Driving speed: ") + (fastDrivingMode ? L("Rapida", "Fast") : "Normal"), L("Alterna entre conduccion normal (respeta trafico) y rapida (estilo taxi apurado). Tecla: ", "Toggle normal (obeys traffic) vs fast (rush taxi style) driving. Hotkey: ") + keyDriveSpeed + ".", true, () => { ToggleDrivingSpeed(); BuildMenuEntries(); });
            AddMenuEntry(L("Cancelar conduccion", "Cancel driving"), L("Detiene la conduccion al waypoint del guardia seleccionado.", "Stop waypoint driving for the selected guard."), true, () => { CancelSelectedGuardDriving(true); BuildMenuEntries(); });
        }

        private void BuildAjustesMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu principal.", "Return to main menu."), true, () => NavigateMenuTo("main"));
            AddMenuEntry(L("HUD sobre companeros: ", "Overhead Guard HUD: ") + (showGuardHud ? "ON" : "OFF"), L("Muestra u oculta la info y dialogos flotantes encima de cada guardia. Tecla: ", "Show or hide floating info and dialogues above each guard. Hotkey: ") + keyToggleHud + ".", true, () => { ToggleGuardHud(); BuildMenuEntries(); });
            AddMenuEntry(L("Disciplina de fuego: ", "Fire discipline: ") + (fireDisciplineEnabled ? "ON" : "OFF"), L("Si apuntas a un civil desarmado, los guardias contienen el fuego.", "Guards hold fire if you aim at an unarmed civilian."), true, ToggleFireDiscipline);
            AddMenuEntry(L("Comentarios y dialogos: ", "Guard banter & dialogues: ") + (banterEnabled ? "ON" : "OFF"), L("Frases flotantes y voces al combatir, curarse, patrullar o cobrar.", "Floating lines and voices during combat, healing, patrol, and payday."), true, ToggleBanter);
            AddMenuEntry(L("Auto-reagrupar rezagados: ", "Auto-regroup stragglers: ") + (enableAutoRegroup ? "ON" : "OFF"), L("Si un guardia queda a mas de " + (int)autoRegroupDistance + "m (fuera de HOLD, cinematicas e interiores), se reagrupa solo.", "If a guard falls behind over " + (int)autoRegroupDistance + "m (outside Hold/cutscenes/interiors), they regroup automatically."), true, ToggleAutoRegroup);
            AddMenuEntry(L("Economia misiones (progresiva): ", "Mission economy (progressive): ") + (enableMissionEconomy ? "ON" : "OFF"), L("Tramos progresivos: 0% hasta $" + economyFreeTierMax + " | -" + economyMidTierCutPct + "% hasta $" + economyMidTierMax + " | -" + economyHighTierCutPct + "% hasta $" + economyHighTierMax + " | -" + economyTopTierCutPct + "% mas de $" + economyHighTierMax + " (+" + economyLoyaltyBonus + " lealtad al equipo activo). Apagado por defecto.", "Progressive brackets: 0% up to $" + economyFreeTierMax + " | -" + economyMidTierCutPct + "% up to $" + economyMidTierMax + " | -" + economyHighTierCutPct + "% up to $" + economyHighTierMax + " | -" + economyTopTierCutPct + "% above $" + economyHighTierMax + " (+" + economyLoyaltyBonus + " squad loyalty). OFF by default."), true, ToggleMissionEconomy);
            AddMenuEntry(L("Mover Reclutador cercano aqui", "Move closest Recruiter here"), L("Coloca al Reclutador mas cercano (de tu isla actual) exactamente donde estas parado y guarda las coordenadas en el INI.", "Moves the closest Recruiter (current island) to your exact position/heading and saves it to the INI."), true, () => { CloseMenu(); MoveClosestRecruiterHere(); }, System.Drawing.Color.FromArgb(255, 160, 235, 255));
            AddMenuEntry(L("Desbugear jugador (emergencia)", "Unbug player (emergency)"), L("Restaura control del jugador y limpia tareas si quedaste trabado. Tecla: ", "Restores player control and clears tasks if stuck. Hotkey: ") + keyUnbug + ".", true, TryUnbugPlayer, System.Drawing.Color.FromArgb(255, 255, 210, 120));
        }

        private void BuildInfoMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu principal.", "Return to main menu."), true, () => NavigateMenuTo("main"));
            AddMenuEntry(L("Resumen del equipo", "Squad summary"), L("Estado general: dinero, activos, reserva, sueldos y armas.", "General status: money, active guards, reserve, salaries, and weapons."), true, () => NavigateMenuTo("estado"));
            AddMenuEntry(L("Caidos en combate (", "Fallen memorial (") + fallenRoster.Count + ")", L("Memorial de companeros fallecidos con sus estadisticas finales (se guarda con tu partida).", "Memorial of fallen bodyguards and their final stats (saved with your game)."), true, () => NavigateMenuTo("caidos"), System.Drawing.Color.FromArgb(255, 255, 160, 150));
            AddMenuEntry(L("Controles y teclas rapidas", "Controls & hotkeys"), L("Lista completa de todas las teclas configuradas en PaidBodyguards.ini.", "Complete list of hotkeys configured in PaidBodyguards.ini."), true, () => NavigateMenuTo("controles"));
        }

        private void BuildCaidosMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver a Info y Controles.", "Return to Info & Controls."), true, () => NavigateMenuTo("info"));
            if (fallenRoster.Count == 0) {
                AddMenuEntry(L("(Sin caidos registrados)", "(No fallen recorded)"), L("Aun no ha muerto ningun companero en servicio.", "No bodyguard has fallen in action yet."), false, null);
                return;
            }
            for (int i = 0; i < fallenRoster.Count; i++) {
                FallenGuardRecord f = fallenRoster[i];
                int lv = ClampInt(f.Level, 1, maxLevel);
                string rank = GetGuardRankTitle(lv);
                string label = (i + 1) + ". " + f.Name + " Lv." + lv + " (" + f.RoleName + ") | " + L("Bajas ", "Kills ") + f.Kills;
                string dateLine = string.IsNullOrEmpty(f.FallenDate) ? "" : (L("\nFecha: ", "\nDate: ") + f.FallenDate);
                string info = f.Name + " (" + f.RoleName + ") - " + L("CAIDO EN COMBATE", "FALLEN IN ACTION") + dateLine
                    + L("\nNivel final: Lv.", "\nFinal level: Lv.") + lv + " " + rank + " (" + f.XP + " XP)"
                    + L("\nStats finales: HP Max " + f.MaxHealth + " | Chal " + f.MaxArmor + " | Prec " + f.Accuracy + "% | Leal " + f.Loyalty + "%", "\nFinal stats: Max HP " + f.MaxHealth + " | Armor " + f.MaxArmor + " | Acc " + f.Accuracy + "% | Loy " + f.Loyalty + "%")
                    + L("\nHistorial: Bajas " + f.Kills + " | Derribados " + f.Knockdowns + " | Curas " + f.HealsDone + " | Veces caido " + f.TimesDowned, "\nRecord: Kills " + f.Kills + " | KOs " + f.Knockdowns + " | Heals " + f.HealsDone + " | Downed " + f.TimesDowned)
                    + L("\nArmamento: ", "\nWeapons: ") + f.WeaponsSummary
                    + L("\n\nSupr: borrar este registro (se persiste al guardar partida).", "\n\nDel: remove this record (persisted on next game save).");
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

        #endregion

        #region Reclutadores y selector de skins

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
                new SkinOption("M_Y_Mechanic_02", "Mecanico", false),
                new SkinOption("M_Y_construct_01", "Obrero", false),
                new SkinOption("F_Y_street_02", "Chica de barrio", true),
                new SkinOption("F_Y_PEastEuro_01", "Vecina Broker", true)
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

            // 1) Broker (Callejon enfrente de Hove Beach) - Nivel basico / callejero
            FixerZone broker = new FixerZone();
            broker.Id = "Broker";
            broker.District = L("Broker (Callejon Hove Beach)", "Broker (Hove Beach Alley)");
            broker.FixerName = L("Boris 'El Contacto'", "Boris 'The Contact'");
            broker.Subtitle = L("Reclutas basicos y suministros iniciales", "Entry-level muscle and starter gear");
            broker.Position = new Vector3(929.4f, -511.9f, 14.9f);
            broker.Heading = 266.5f;
            broker.FixerModel = "M_O_GRus_Hi_01";
            broker.EscortModel = "M_Y_GRus_Lo_01";
            broker.EscortWeapon = Weapon.SMG_Uzi;
            broker.AvailableTiers = new GuardTier[] { GuardTier.Bum, GuardTier.Civilian, GuardTier.Gang, GuardTier.Fireman, GuardTier.Medic };
            broker.MaxWeaponPackIndex = 2; // Pistola, Deagle, SMG
            fixerZones.Add(broker);

            // 2) Bohan (Callejon South Bohan) - Nivel intermedio
            FixerZone bohan = new FixerZone();
            bohan.Id = "Bohan";
            bohan.District = L("Bohan (Callejon South Bohan)", "Bohan (South Bohan Alley)");
            bohan.FixerName = L("Dante 'El Viejo'", "Dante 'The Vet'");
            bohan.Subtitle = L("Especialistas intermedios y armamento medio", "Mid-tier specialists and heavier gear");
            bohan.Position = new Vector3(573.5f, 1425.0f, 14.3f);
            bohan.Heading = 180.0f;
            bohan.FixerModel = "M_Y_bouncer_01";
            bohan.EscortModel = "M_Y_bouncer_02";
            bohan.EscortWeapon = Weapon.SMG_MP5;
            bohan.AvailableTiers = new GuardTier[] { GuardTier.Gang, GuardTier.Cop, GuardTier.Troop, GuardTier.CombatMedic };
            bohan.MaxWeaponPackIndex = 4; // hasta Escopeta y AK-47
            fixerZones.Add(bohan);

            // 3) Algonquin (Callejon Chinatown) - Nivel profesional y elite
            FixerZone algonquin = new FixerZone();
            algonquin.Id = "Algonquin";
            algonquin.District = L("Algonquin (Callejon Chinatown)", "Algonquin (Chinatown Alley)");
            algonquin.FixerName = L("Marco 'El Trajeado'", "Marco 'The Suit'");
            algonquin.Subtitle = L("Operadores tacticos, Elite y arsenal completo", "Tactical operators, Elite, and full arsenal");
            algonquin.Position = new Vector3(114.5f, -582.0f, 14.8f);
            algonquin.Heading = 270.0f;
            algonquin.FixerModel = "M_Y_GMaf_Hi_01";
            algonquin.EscortModel = "M_Y_GMaf_Hi_02";
            algonquin.EscortWeapon = Weapon.Rifle_M4;
            algonquin.AvailableTiers = new GuardTier[] { GuardTier.Troop, GuardTier.CombatMedic, GuardTier.Heavy, GuardTier.Sniper, GuardTier.Elite };
            algonquin.MaxWeaponPackIndex = 99; // todos los paquetes
            fixerZones.Add(algonquin);

            // 4) Alderney (Callejon industrial Acter) - Operaciones pesadas y elite
            FixerZone alderney = new FixerZone();
            alderney.Id = "Alderney";
            alderney.District = L("Alderney (Callejon Acter)", "Alderney (Acter Industrial Alley)");
            alderney.FixerName = L("Sergei 'El Tactico'", "Sergei 'The Tactician'");
            alderney.Subtitle = L("Fuerza pesada, Francotiradores y Elite", "Heavy hitters, Snipers, and Elite crew");
            alderney.Position = new Vector3(-1265.0f, 240.0f, 10.2f);
            alderney.Heading = 0.0f;
            alderney.FixerModel = "M_M_FBI";
            alderney.EscortModel = "M_Y_Swat";
            alderney.EscortWeapon = Weapon.Rifle_M4;
            alderney.AvailableTiers = new GuardTier[] { GuardTier.Troop, GuardTier.CombatMedic, GuardTier.Heavy, GuardTier.Sniper, GuardTier.Elite };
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

            FixerZone closest = fixerZones[0];
            float bestDist = pos.DistanceTo(closest.Position);
            for (int i = 1; i < fixerZones.Count; i++) {
                float d = pos.DistanceTo(fixerZones[i].Position);
                if (d < bestDist) {
                    bestDist = d;
                    closest = fixerZones[i];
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

            for (int i = 0; i < fixerZones.Count; i++) {
                FixerZone z = fixerZones[i];
                float dist = playerPos.DistanceTo(z.Position);

                // Blip por proximidad (<= 320m aparece con icono de persona; >= 380m desaparece).
                if (dist <= 320.0f) {
                    try {
                        if (z.MapBlip == null || !z.MapBlip.Exists()) {
                            Blip b = Blip.AddBlip(z.Position);
                            if (b != null) {
                                b.Icon = BlipIcon.Person_Male;
                                b.Color = BlipColor.Yellow;
                                SafeSetBlipName(b, L("Reclutador ", "Recruiter ") + z.Id);
                                b.Friendly = true;
                                z.MapBlip = b;
                            }
                        }
                    } catch { }
                } else if (dist >= 380.0f && z.MapBlip != null) {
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
                p.Heading = heading;
                p.Invincible = isBoss;
                p.BlockPermanentEvents = true;
                p.RelationshipGroup = RelationshipGroup.Player;
                p.ChangeRelationship(RelationshipGroup.Player, Relationship.Companion);
                p.CantBeDamagedByRelationshipGroup(RelationshipGroup.Player, true);
                p.isRequiredForMission = true;
                if (!isBoss && IsEquippableWeapon(w)) {
                    GiveWeaponWithAmmo(p, w, true, 120);
                    p.Task.GuardCurrentPosition();
                } else if (isBoss) {
                    p.Task.StandStill(-1);
                }
            } catch { }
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

                Model escModel = ParseModel(z.EscortModel, "M_Y_BOUNCER_02");
                Vector3 leftPos = boss.GetOffsetPosition(new Vector3(-1.5f, -0.4f, 0.0f));
                Vector3 rightPos = boss.GetOffsetPosition(new Vector3(1.5f, -0.4f, 0.0f));
                Ped e1 = SpawnPedWithFallback(escModel, leftPos);
                Ped e2 = SpawnPedWithFallback(escModel, rightPos);
                ConfigureFixerNpc(e1, z.EscortWeapon, z.Heading, false);
                ConfigureFixerNpc(e2, z.EscortWeapon, z.Heading, false);

                z.FixerPed = boss;
                z.Escort1 = e1;
                z.Escort2 = e2;
                z.Spawned = true;
                z.HudGraceMs = 600.0;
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

        private void DrawFixerHud(GTA.GraphicsEventArgs e) {
            if (menuOpen || isCinematicActive) return;
            if (fixerZones.Count == 0) return;

            EnsureGuardHudFont();
            e.Graphics.Scaling = FontScaling.ScreenUnits;
            float boxW = 0.42f;
            float lineH = 0.0145f;

            for (int i = 0; i < fixerZones.Count; i++) {
                FixerZone z = fixerZones[i];
                if (!z.Spawned || z.HudGraceMs > 0.0 || !Exists(z.FixerPed)) continue;
                Vector3 pos;
                try {
                    pos = z.FixerPed.Position;
                    pos.Z += 1.08f;
                } catch { continue; }

                float sx, sy, dist;
                if (!WorldToScreen(pos, out sx, out sy, out dist)) continue;
                if (dist > 22.0f) continue;

                bool inRange = dist <= 3.8f;
                bool hasDialogue = !string.IsNullOrEmpty(z.FloatingDialogue) && z.FloatingDialogueMs > 0.0;
                string l1 = L("[RECLUTADOR] ", "[RECRUITER] ") + z.FixerName + " - " + z.District;
                string l2 = z.Subtitle;
                string l3 = inRange ? (L("Pulsa [", "Press [") + keyInteractFixer + L("] para hablar", "] to talk")) : L("Acercate para contratar o comprar", "Get closer to hire, buy gear, or take jobs");

                float topY = sy - ((hasDialogue ? 4.2f : 3.0f) * lineH);
                float leftX = sx - (boxW * 0.5f);
                float curY = topY;
                if (hasDialogue) {
                    e.Graphics.DrawText("\"" + z.FloatingDialogue + "\"", new System.Drawing.RectangleF(leftX, curY, boxW, 0.020f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(255, 255, 245, 130), guardDialogueFont);
                    curY += 0.019f;
                }
                e.Graphics.DrawText(l1, new System.Drawing.RectangleF(leftX, curY, boxW, lineH + 0.004f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(255, 255, 215, 80), guardDialogueFont);
                e.Graphics.DrawText(l2, new System.Drawing.RectangleF(leftX, curY + lineH + 0.003f, boxW, lineH + 0.003f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.White, guardHudFont);
                System.Drawing.Color promptCol = inRange ? System.Drawing.Color.FromArgb(255, 110, 255, 130) : System.Drawing.Color.FromArgb(255, 190, 190, 190);
                e.Graphics.DrawText(l3, new System.Drawing.RectangleF(leftX, curY + (2.0f * lineH) + 0.003f, boxW, lineH + 0.003f), TextAlignment.Center | TextAlignment.Top, promptCol, guardHudFont);
            }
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
                if (Exists(z.FixerPed)) z.FixerPed.SayAmbientSpeech("GENERIC_HI");
            } catch { }
        }

        private void BuildFixerMainMenuEntries() {
            if (activeFixerZone == null) { CloseMenu(); return; }
            FixerZone z = activeFixerZone;
            AddMenuEntry(L("Contratar personal (", "Hire crew (") + z.AvailableTiers.Length + L(" roles)", " roles)"), z.FixerName + " (" + z.District + ")\n" + z.Subtitle + L("\n\nEnter: ver personal disponible y elegir apariencia/skin.", "\n\nEnter: browse available crew and pick their skin."), true, () => NavigateMenuTo("fixer_hire"), System.Drawing.Color.FromArgb(255, 140, 235, 255));
            AddMenuEntry(L("Comprar suministros y armamento", "Buy weapons & supplies"), L("Compra armas de esta zona para tus companeros, municion y botiquines.", "Buy local weapons for your guards, ammo refills, and medkits."), true, () => NavigateMenuTo("fixer_supplies"), System.Drawing.Color.FromArgb(255, 255, 220, 130));
            string contractTag = (activeContract != null) ? L(" [ACTIVO]", " [ACTIVE]") : L(" (infinitos)", " (endless)");
            AddMenuEntry(L("Encargos y contratos", "Contracts & Jobs") + contractTag, L("Trabajos infinitos estilo Little Jacob en " + z.Id + ": entregas de contrabando (con posibles emboscadas/redadas) y asaltos a bandas.\nGana dinero, XP y lealtad para tu equipo.", "Endless Little Jacob-style jobs in " + z.Id + ": contraband deliveries (with possible ambushes/raids) and gang clearouts.\nEarn cash, XP, and loyalty for your crew."), true, () => NavigateMenuTo("fixer_contracts"), System.Drawing.Color.FromArgb(255, 140, 255, 165));
            AddMenuEntry(L("Despedirse / Cerrar", "Leave / Close"), L("Cerrar conversacion con ", "End conversation with ") + z.FixerName + ".", true, CloseMenu);
        }

        private void GetTierPreviewStats(GuardTier tier, out string roleName, out int cost, out int maxHp, out int maxArm, out int acc, out int sal, out int kits, out Weapon w1, out Weapon w2, out bool helmet, out string extra) {
            roleName = L("Civil", "Civilian"); cost = costRecruitCivilian; maxHp = healthCivilian; maxArm = armorCivilian; acc = accuracyCivilian; sal = salaryCivilian; kits = 0; w1 = weaponCivilian; w2 = Weapon.Unarmed; helmet = false; extra = L("Basico", "Basic");
            switch (tier) {
                case GuardTier.Bum:
                    roleName = L("Vagabundo", "Bum"); cost = costRecruitBum; maxHp = healthBum; maxArm = armorBum; acc = accuracyBum; sal = salaryBum; w1 = weaponBum; w2 = Weapon.Unarmed; extra = L("El mas barato (melee)", "Cheapest muscle (melee)"); break;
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
                    + "\n\nHP " + maxHp + L(" | Chaleco ", " | Armor ") + maxArm + L(" | Prec ", " | Acc ") + acc + "%"
                    + L("\nSueldo: $" + sal + " cada " + salaryIntervalMinutes + " min", "\nSalary: $" + sal + " every " + salaryIntervalMinutes + " min")
                    + L("\nArmas: ", "\nWeapons: ") + weaponsText
                    + L("\n\nPulsa Enter para elegir la skin y contratar.", "\n\nPress Enter to pick a skin and hire.");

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

            string weaponsText = GetShortWeaponName(w1) + (IsEquippableWeapon(w2) ? (" + " + GetShortWeaponName(w2)) : "");
            for (int i = 0; i < skins.Length; i++) {
                SkinOption sk = skins[i];
                int capturedIdx = i;
                GuardTier capturedTier = fixerSelectedTier;
                FixerZone capturedZone = activeFixerZone;
                string genderLabel = sk.IsFemale ? L("Femenina", "Female") : L("Masculina", "Male");
                string label = (i + 1) + ". " + sk.Label + " ($" + cost + ")";
                string info = L("Contratar ", "Hire ") + roleName + " - " + sk.Label
                    + L("\nModelo: ", "\nModel: ") + sk.ModelName + " (" + genderLabel + ")"
                    + "\n\nHP " + maxHp + L(" | Chaleco ", " | Armor ") + maxArm + L(" | Prec ", " | Acc ") + acc + "%"
                    + L("\nSueldo: $" + sal + " cada " + salaryIntervalMinutes + " min", "\nSalary: $" + sal + " every " + salaryIntervalMinutes + " min")
                    + L("\nArmas: ", "\nWeapons: ") + weaponsText;
                AddMenuEntry(label, info, true, () => {
                    selectedSkinIndexByTier[capturedTier] = capturedIdx;
                    TryHireGuardFromFixer(capturedTier, capturedZone);
                }, System.Drawing.Color.FromArgb(255, 175, 235, 255), true);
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
            int totalAmmoCost = GetTotalAmmoPackCost();
            int missingKits = CountMissingMedkits();
            int totalKitCost = missingKits * costMedkitRefill;

            if (activeGuards.Count == 0) {
                AddMenuEntry(L("(Sin companeros activos)", "(No active guards)"), L("Contrata o llama a un companero para comprarle armas en esta zona.", "Hire or call a bodyguard to buy local weapons for them."), false, null, System.Drawing.Color.FromArgb(255, 190, 190, 190));
            } else {
                for (int i = 0; i < activeGuards.Count; i++) {
                    GuardEntry g = activeGuards[i];
                    int capturedIdx = i;
                    string label = (i + 1) + ". " + g.Contact.Name + " (" + g.Contact.RoleName + ")";
                    string info = L("Comprar armas para ", "Buy weapons for ") + g.Contact.Name + L(" en ", " in ") + activeFixerZone.District
                        + L("\nArsenal actual: ", "\nCurrent loadout: ") + BuildArsenalSummary(g.Contact)
                        + L("\nEspacios de fuego: ", "\nFirearm slots: ") + (g.Contact.Arsenal != null ? g.Contact.Arsenal.Count : 0) + "/" + maxArsenal
                        + L("\n\nPulsa Enter para ver las armas disponibles en esta zona.", "\n\nPress Enter to browse available weapons in this district.");
                    AddMenuEntry(label, info, true, () => {
                        fixerSupplyGuardIndex = capturedIdx;
                        NavigateMenuTo("fixer_guard_weapons");
                    }, System.Drawing.Color.FromArgb(255, 160, 235, 255));
                }
            }

            AddMenuEntry(L("Comprar municion ($", "Buy ammo ($") + totalAmmoCost + ")", L("Repone municion al equipo (precio por arma). Necesitan: ", "Refill ammo for your squad (priced per weapon). Needing: ") + CountGuardsNeedingAmmo() + ".", true, () => ExecuteRecruiterPurchase(TryBuyAmmo, false), System.Drawing.Color.White, true);
            AddMenuEntry(L("Recargar botiquines ($", "Refill medkits ($") + totalKitCost + ")", L("Recarga botiquines de medicos/elites. Faltan: ", "Refill medkits for medics/elites. Missing: ") + missingKits + ".", true, () => ExecuteRecruiterPurchase(TryRefillMedkits, false), System.Drawing.Color.White, true);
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
            AddMenuEntry(L("Arsenal: ", "Loadout: ") + BuildArsenalSummary(g.Contact), g.Contact.Name + " (" + g.Contact.RoleName + ")" + L("\nArmas de fuego: ", "\nFirearms: ") + g.Contact.Arsenal.Count + "/" + maxArsenal + " | Melee: " + meleeSlot + L("\nZona: ", "\nDistrict: ") + activeFixerZone.District, false, null, System.Drawing.Color.FromArgb(255, 255, 225, 140));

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

        private void TryHireGuardFromFixer(GuardTier tier, FixerZone zone) {
            if (recruiterCallPending) {
                ShowMessage("El Reclutador ya esta llamando a un contacto...", 2400);
                return;
            }
            if (!HasFreeSlot()) return;
            string roleName, extra;
            int cost, maxHp, maxArm, acc, sal, kits;
            Weapon w1, w2;
            bool helmet;
            GetTierPreviewStats(tier, out roleName, out cost, out maxHp, out maxArm, out acc, out sal, out kits, out w1, out w2, out helmet, out extra);
            if (!CanAfford(cost)) return;

            SkinOption skin = GetSelectedSkinForTier(tier);
            Model model = ParseModel(skin.ModelName, "M_Y_BOUNCER_02");
            if (!model.isValid) model = new Model("M_Y_BOUNCER_02");

            GuardContact contact = new GuardContact();
            contact.Id = nextContactId++;
            contact.Name = GenerateUniqueName(skin.ModelName, skin.IsFemale ? Gender.Female : Gender.Male);
            contact.Tier = tier;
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
            contact.PrimaryWeapon = w1;
            contact.SecondaryWeapon = w2;
            contact.Ammo = GetInitialAmmoForWeapon(w1);
            contact.SecondaryAmmo = IsEquippableWeapon(w2) ? GetInitialAmmoForWeapon(w2) : 0;

            Player.Money -= cost;
            AddContactToRosterIfFits(contact);
            SaveRosterIfEnabled();

            recruiterCallingContact = contact;
            recruiterCallingZone = zone;
            recruiterCallingSkinLabel = skin.Label;
            recruiterCallPending = true;
            recruiterCallRemainingMs = 2500.0;

            CloseMenu();

            try {
                if (zone != null && Exists(zone.FixerPed) && !zone.FixerPed.isDead) {
                    zone.FixerPed.Task.ClearAll();
                    zone.FixerPed.Task.UseMobilePhone(2800);
                }
            } catch { }

            RecruiterSpeak(zone, "Dame un segundo, llamo a " + contact.Name + " para que venga en taxi.", "GENERIC_YES");
            ShowMessage((zone != null ? zone.FixerName : "Reclutador") + " esta llamando a " + contact.Name + " (" + roleName + " - " + skin.Label + ") -$" + cost, 3500);
        }

        private void CompletePendingRecruiterCall() {
            GuardContact c = recruiterCallingContact;
            FixerZone zone = recruiterCallingZone;
            recruiterCallPending = false;
            recruiterCallRemainingMs = 0.0;
            recruiterCallingContact = null;
            recruiterCallingZone = null;
            recruiterCallingSkinLabel = "";

            try {
                if (zone != null && Exists(zone.FixerPed) && !zone.FixerPed.isDead) {
                    zone.FixerPed.Task.StandStill(-1);
                }
            } catch { }

            if (c == null) return;
            if (!Player.isPlaying || !Exists(Player.Character) || !Player.Character.isAlive) return;

            Vector3 playerPos = Player.Character.Position;
            if (TrySpawnContactInTaxi(c, playerPos, false, true)) {
                RecruiterSpeak(zone, PickBanter(RecruiterSaleLines), "GENERIC_THANKS");
                return;
            }

            // Fallback a pie si no hay calle abierta cerca para el taxi.
            Vector3 spawnPos = FindRecallSpawnPosition(playerPos);
            Model model = new Model(c.ModelHash);
            Ped spawned = SpawnPedWithFallback(model, spawnPos);
            if (!Exists(spawned)) {
                ShowMessage(c.Name + " quedo guardado en tu agenda (" + keyCall + " para llamarlo).", 3500);
                return;
            }

            GiveGuardArsenal(spawned, c, true);
            GuardEntry entry = ActivateGuardPed(spawned, c, true);
            if (entry == null) {
                SafeDeletePed(spawned);
                return;
            }
            entry.HudSpawnGraceMs = 500.0;
            ShowMessage(c.Name + " (" + c.RoleName + ") llego y se unio a tu equipo.", 3800);
            RecruiterSpeak(zone, PickBanter(RecruiterSaleLines), "GENERIC_THANKS");
            GuardBanter(entry, PickBanter(BanterHiredLines), "GENERIC_THANKS");
        }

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
            return L("Encargo", "Job");
        }

        private void BuildFixerContractsMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu del Reclutador.", "Return to Recruiter menu."), true, () => NavigateMenuTo("fixer_main"));
            if (activeFixerZone == null) return;

            if (activeContract != null) {
                string typeText = GetContractTypeTitle(activeContract.Type);
                AddMenuEntry(L("Encargo activo: ", "Active job: ") + typeText, L("Destino: " + activeContract.LocationLabel + " (" + activeContract.ZoneId + ")\nRecompensa: $" + activeContract.Reward + " | +" + activeContract.XpReward + " XP al equipo.\n\nTermina este encargo o cancelalo para aceptar otro.", "Target: " + activeContract.LocationLabel + " (" + activeContract.ZoneId + ")\nPayout: $" + activeContract.Reward + " | +" + activeContract.XpReward + " squad XP.\n\nFinish or cancel this job to take another."), false, null, System.Drawing.Color.FromArgb(255, 255, 225, 130));
                AddMenuEntry(L("Cancelar encargo actual", "Cancel current job"), L("Abandona el encargo en curso sin penalizacion.", "Abandon the active job with no penalty."), true, () => {
                    CancelActiveContract(L("Encargo cancelado.", "Job cancelled."));
                    BuildMenuEntries();
                }, System.Drawing.Color.FromArgb(255, 255, 140, 140), true);
                return;
            }

            int dMin, dMax, dEn, aMin, aMax, aEn, vMin, vMax, vEn, fMin, fMax, fEn;
            GetContractPayoutRange(activeFixerZone.Id, ContractType.Delivery, out dMin, out dMax, out dEn);
            GetContractPayoutRange(activeFixerZone.Id, ContractType.ClearZone, out aMin, out aMax, out aEn);
            GetContractPayoutRange(activeFixerZone.Id, ContractType.VipEscort, out vMin, out vMax, out vEn);
            GetContractPayoutRange(activeFixerZone.Id, ContractType.DefendCargo, out fMin, out fMax, out fEn);

            FixerZone capturedZone = activeFixerZone;
            AddMenuEntry(L("Entrega de contrabando ($", "Contraband delivery ($") + dMin + "-$" + dMax + ")", L("Estilo Little Jacob (infinito).\nEntrega en " + capturedZone.Id + " (< " + contractDeliveryMinutes + " min). El comprador lleva escoltas: guarda el arma o el trato se rompe. Posible emboscada con refuerzos o redada policial.\nPaga: $" + dMin + "-$" + dMax + " + " + contractXpDelivery + " XP.", "Little Jacob-style (endless).\nDeliver in " + capturedZone.Id + " (< " + contractDeliveryMinutes + " min). Buyer has escorts: holster your gun or the deal blows up. Possible ambush with reinforcements or police sting.\nPay: $" + dMin + "-$" + dMax + " + " + contractXpDelivery + " XP."), true, () => {
                CloseMenu();
                StartRecruiterContract(capturedZone, ContractType.Delivery);
            }, System.Drawing.Color.FromArgb(255, 140, 255, 165));

            AddMenuEntry(L("Limpieza de zona rival ($", "Rival gang clearout ($") + aMin + "-$" + aMax + ")", L("Asalto tactico (infinito).\nElimina a " + aEn + " rivales + jefe de banda (puede intentar huir en coche) y refuerzos en " + capturedZone.Id + ". Recoge el botin fisico al terminar.\nPaga: $" + aMin + "-$" + aMax + " + " + contractXpAssault + " XP.", "Tactical assault (endless).\nEliminate " + aEn + " rivals + gang boss (may try to flee by car) and reinforcements in " + capturedZone.Id + ". Pick up the physical loot crate to cash in.\nPay: $" + aMin + "-$" + aMax + " + " + contractXpAssault + " XP."), true, () => {
                CloseMenu();
                StartRecruiterContract(capturedZone, ContractType.ClearZone);
            }, System.Drawing.Color.FromArgb(255, 255, 185, 130));

            AddMenuEntry(L("Escolta VIP ($", "VIP Escort ($") + vMin + "-$" + vMax + ")", L("Traslado con persecucion (infinito).\nRecoge a un VIP aqui y llevalo a salvo a su destino en " + capturedZone.Id + " mientras coches rivales te persiguen (ideal para drive-by con tu equipo).\nPaga: $" + vMin + "-$" + vMax + " + " + contractXpAssault + " XP.", "High-speed escort (endless).\nPick up a VIP here and drive them safely to their drop-off in " + capturedZone.Id + " while rival cars chase you (great for squad drive-bys).\nPay: $" + vMin + "-$" + vMax + " + " + contractXpAssault + " XP."), true, () => {
                CloseMenu();
                StartRecruiterContract(capturedZone, ContractType.VipEscort);
            }, System.Drawing.Color.FromArgb(255, 140, 220, 255));

            AddMenuEntry(L("Defender cargamento ($", "Defend cargo ($") + fMin + "-$" + fMax + ")", L("Supervivencia por oleadas (infinito).\nCustodia un cargamento en " + capturedZone.Id + " durante 90s contra 3 oleadas de atacantes. Ideal para colocar a tus guardias en modo Defender (HOLD).\nPaga: $" + fMin + "-$" + fMax + " + " + contractXpAssault + " XP.", "Wave defense (endless).\nGuard a cargo drop in " + capturedZone.Id + " for 90s against 3 waves of attackers. Perfect for positioning your squad in Hold mode.\nPay: $" + fMin + "-$" + fMax + " + " + contractXpAssault + " XP."), true, () => {
                CloseMenu();
                StartRecruiterContract(capturedZone, ContractType.DefendCargo);
            }, System.Drawing.Color.FromArgb(255, 255, 225, 130));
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

            if (type == ContractType.Delivery) {
                int roll = rng.Next(100);
                if (roll < 40) c.Twist = DeliveryTwist.Clean;
                else if (roll < 80) c.Twist = DeliveryTwist.Ambush;
                else c.Twist = DeliveryTwist.PoliceRaid;
            }

            if (type == ContractType.VipEscort) {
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

            // Desplazar el encuentro a un callejon/patio real fuera de la carretera antes de spawnear.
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
                return;
            }

            int minPay, maxPay, enemyCount;
            GetContractPayoutRange(c.ZoneId, c.Type, out minPay, out maxPay, out enemyCount);

            if (c.Type == ContractType.Delivery && c.Twist != DeliveryTwist.Ambush) {
                try {
                    Model buyerModel = ParseModel("M_Y_Dealer", "M_Y_GenStreet_11");
                    Vector3 bPos = c.TargetPos;
                    try {
                        Vector3 pav = World.GetNextPositionOnPavement(c.TargetPos);
                        if (pav != Vector3.Zero && pav.DistanceTo(c.TargetPos) <= 18.0f) bPos = pav;
                    } catch { }
                    Ped buyer = World.CreatePed(buyerModel, bPos);
                    if (Exists(buyer)) {
                        buyer.BlockPermanentEvents = true;
                        buyer.Invincible = true;
                        buyer.isRequiredForMission = true;
                        buyer.Task.StandStill(-1);
                        c.BuyerPed = buyer;
                        c.TargetPos = buyer.Position;

                        // 2 escoltas del comprador: tranquilos si Niko llega sin arma en mano; hostiles si apuntas o disparas.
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
                    }
                } catch { }
                return;
            }

            // Emboscada de entrega o Asalto a zona rival: vehiculos + coberturas fisicas + enemigos naturales (+ lider en Asalto).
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

            SpawnContractCoverProps(c);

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
                        if (eStreet != Vector3.Zero && ePos.DistanceTo(eStreet) < 10.0f) {
                            ePos = c.TargetPos.Around(2.0f);
                        }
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
                        if (toCenter.Length() > 0.1f) {
                            enemy.Heading = ComputeHeadingFromDelta(toCenter.X, toCenter.Y);
                        }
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

            if (c.Type == ContractType.Delivery && c.Twist == DeliveryTwist.Ambush) {
                ShowMessage(L("Es una emboscada! Elimina a los rivales en " + c.LocationLabel + " y recoge el pago!", "It's an ambush! Take out the rivals at " + c.LocationLabel + " and grab the stash!"), 4500);
                if (activeGuards.Count > 0) {
                    GuardBanter(activeGuards[0], PickBanter(BanterCombatLines), "GENERIC_INSULT");
                }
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

        private void UpdateActiveContract(double deltaMs) {
            if (activeContract == null) return;
            ActiveContract c = activeContract;

            if (c.HudGraceMs > 0.0) {
                c.HudGraceMs = Math.Max(0.0, c.HudGraceMs - deltaMs);
            }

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

            if (c.PursuitCooldownMs > 0.0) {
                c.PursuitCooldownMs = Math.Max(0.0, c.PursuitCooldownMs - deltaMs);
            }

            contractScanMs += deltaMs;
            if (contractScanMs < 500.0) return;
            contractScanMs = 0.0;

            Vector3 playerPos;
            try { playerPos = Player.Character.Position; } catch { return; }
            float dist = playerPos.DistanceTo(c.TargetPos);
            c.CachedDistMeters = (int)Math.Max(0.0f, dist);

            // 1) ESCOLTA VIP
            if (c.Type == ContractType.VipEscort) {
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
                                if (occ == null || !Exists(occ)) {
                                    c.VipPed.Task.EnterVehicle(pVeh, (VehicleSeat)s);
                                    break;
                                }
                            }
                        } catch { }
                    } else if (!playerInCar && c.VipPed.Position.DistanceTo(playerPos) > 5.0f) {
                        try { c.VipPed.Task.RunTo(playerPos, true); } catch { }
                    }
                    return;
                }

                // VIP a bordo: lanzar hasta 2 coches perseguidores en ruta y comprobar llegada.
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
                return;
            }

            // 2) SPAWN ENCUENTRO AL ACERCARSE (<= 70m)
            if (!c.EncounterSpawned && dist <= 70.0f) {
                SpawnContractEncounter(c);
            }

            if (!c.EncounterSpawned) return;

            // 3) DEFENDER CARGAMENTO (90s + 3 oleadas)
            if (c.Type == ContractType.DefendCargo) {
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
                return;
            }

            // 4) ENTREGA: comprobar tension con escoltas del comprador o redada policial
            if (c.Type == ContractType.Delivery && c.Twist != DeliveryTwist.Ambush && !c.DealBlown) {
                if (c.Twist == DeliveryTwist.PoliceRaid && !c.TwistTriggered && dist <= 32.0f) {
                    c.TwistTriggered = true;
                    try {
                        int stars = (c.ZoneId == "Algonquin" || c.ZoneId == "Alderney") ? 3 : 2;
                        if (Player.WantedLevel < stars) Player.WantedLevel = stars;
                    } catch { }
                    ShowMessage(L("Redada policial! Entrega el paquete rapido con [" + keyInteractFixer + "] y escapa!", "Police sting! Hand over the package fast with [" + keyInteractFixer + "] and escape!"), 4500);
                    if (activeGuards.Count > 0) {
                        GuardBanter(activeGuards[0], PickBanter(BanterCombatLines), "GENERIC_CURSE");
                    }
                }

                // Si Niko dispara cerca o saca un arma de fuego pegado al comprador (<= 10m), el trato se rompe!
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
                if (playerAggro) {
                    BlowDeliveryDeal(c);
                }
                return;
            }

            // 5) ASALTO / EMBOSCADA: alerta, refuerzos, huida del lider y recogida de botin
            if (c.WaitingLootPickup) {
                c.CachedDistMeters = (int)Math.Max(0.0f, playerPos.DistanceTo(c.CachedLootPos));
                return;
            }

            if (c.Type == ContractType.ClearZone || (c.Type == ContractType.Delivery && c.Twist == DeliveryTwist.Ambush)) {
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
                    if (triggerAlert) {
                        AlertContractEnemies(c);
                    }
                }

                int alive = CountAliveContractEnemies(c);
                c.CachedAliveEnemies = alive;

                // Refuerzos en coche al caer la mitad del grupo.
                if (c.EnemiesAlerted && !c.ReinforcementsSpawned && c.InitialEnemyCount >= 4 && alive > 0 && alive <= (c.InitialEnemyCount / 2)) {
                    c.ReinforcementsSpawned = true;
                    SpawnContractReinforcementCar(c, c.TargetPos, false);
                }

                // Lider de banda intenta huir en coche al caer la mitad de su grupo (solo ClearZone).
                if (c.Type == ContractType.ClearZone && c.EnemiesAlerted && !c.BossFleeing && Exists(c.BossPed) && !c.BossPed.isDead && alive <= Math.Max(2, c.InitialEnemyCount / 2)) {
                    c.BossFleeing = true;
                    try {
                        c.BossPed.Task.ClearAll();
                        Vehicle escapeCar = null;
                        for (int vi = 0; vi < c.PropVehicles.Count; vi++) {
                            if (Exists(c.PropVehicles[vi]) && c.PropVehicles[vi].isDriveable) { escapeCar = c.PropVehicles[vi]; break; }
                        }
                        if (escapeCar != null) {
                            c.BossPed.Task.EnterVehicle(escapeCar, VehicleSeat.Driver);
                        } else {
                            c.BossPed.Task.FleeFromChar(Player.Character);
                        }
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
                    if (giveAnimSet != null && animGiveClipName.Length > 0) {
                        GTA.Native.Function.Call("REQUEST_ANIMS", animGiveSetName);
                        Player.Character.Task.PlayAnimation(giveAnimSet, animGiveClipName, 4.0f, upperBodyAnimFlags);
                    }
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
                if (giveAnimSet != null && animGiveClipName.Length > 0) {
                    GTA.Native.Function.Call("REQUEST_ANIMS", animGiveSetName);
                    if (Exists(c.BuyerPed)) {
                        Vector3 toBuyer = c.BuyerPed.Position - Player.Character.Position;
                        if (toBuyer.Length() > 0.1f) Player.Character.Heading = ComputeHeadingFromDelta(toBuyer.X, toBuyer.Y);
                        Vector3 toPlayer = Player.Character.Position - c.BuyerPed.Position;
                        if (toPlayer.Length() > 0.1f) c.BuyerPed.Heading = ComputeHeadingFromDelta(toPlayer.X, toPlayer.Y);
                        c.BuyerPed.Task.ClearAll();
                        c.BuyerPed.Task.PlayAnimation(giveAnimSet, animGiveClipName, 4.0f, upperBodyAnimFlags);
                        c.BuyerPed.SayAmbientSpeech("GENERIC_THANKS");
                    }
                    Player.Character.Task.PlayAnimation(giveAnimSet, animGiveClipName, 4.0f, upperBodyAnimFlags);
                }
            } catch { }

            CompleteActiveContract();
            return true;
        }

        private void CompleteActiveContract() {
            if (activeContract == null) return;
            ActiveContract c = activeContract;
            int reward = c.Reward;
            int xp = c.XpReward;
            string loc = c.LocationLabel;
            string typeLabel = GetContractTypeTitle(c.Type);

            CleanupContractEntities(c);
            activeContract = null;

            try {
                Player.Money += reward;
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

            string teamMsg = (rewardedGuards > 0) ? (L(" | Equipo +" + xp + " XP, +" + contractLoyaltyBonus + " lealtad", " | Squad +" + xp + " XP, +" + contractLoyaltyBonus + " loyalty")) : "";
            ShowMessage(typeLabel + L(" completado en ", " completed at ") + loc + "! +$" + reward + teamMsg, 5000);
            if (activeGuards.Count > 0 && IsGuardAvailable(activeGuards[0])) {
                GuardBanter(activeGuards[0], PickBanter(BanterSalaryLines), "GENERIC_YES");
            }
        }

        private void CancelActiveContract(string reason) {
            if (activeContract == null) return;
            CleanupContractEntities(activeContract);
            activeContract = null;
            if (!string.IsNullOrEmpty(reason)) {
                ShowMessage(reason, 3500);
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

        private void DrawContractHud(GTA.GraphicsEventArgs e) {
            if (activeContract == null || menuOpen || isCinematicActive) return;
            ActiveContract c = activeContract;

            EnsureGuardHudFont();
            e.Graphics.Scaling = FontScaling.ScreenUnits;

            // Banner discreto arriba-centro (solo valores cacheados en OnTick, cero llamadas nativas mutantes en PerFrameDrawing).
            string header;
            if (c.WaitingLootPickup) {
                header = L("BOTIN LISTO: Recogelo en " + c.LocationLabel + " (" + c.CachedDistMeters + "m) con [" + keyInteractFixer + "] | $" + c.Reward, "LOOT READY: Pick it up at " + c.LocationLabel + " (" + c.CachedDistMeters + "m) with [" + keyInteractFixer + "] | $" + c.Reward);
            } else if (c.Type == ContractType.VipEscort) {
                header = c.VipBoarded
                    ? L("ESCOLTA VIP: Lleva al VIP a " + c.LocationLabel + " (" + c.CachedDistMeters + "m) | $" + c.Reward, "VIP ESCORT: Drive VIP to " + c.LocationLabel + " (" + c.CachedDistMeters + "m) | $" + c.Reward)
                    : L("ESCOLTA VIP: Sube al VIP a un coche | Destino: " + c.LocationLabel + " | $" + c.Reward, "VIP ESCORT: Get VIP into a car | Drop-off: " + c.LocationLabel + " | $" + c.Reward);
            } else if (c.Type == ContractType.DefendCargo) {
                if (!c.DefendStarted) {
                    header = L("DEFENSA: Ve al cargamento en " + c.LocationLabel + " (" + c.CachedDistMeters + "m) | $" + c.Reward, "DEFEND: Go to cargo at " + c.LocationLabel + " (" + c.CachedDistMeters + "m) | $" + c.Reward);
                } else {
                    int dSecs = (int)Math.Max(0, Math.Ceiling(c.DefendRemainingMs / 1000.0));
                    string dTime = (dSecs / 60).ToString("00") + ":" + (dSecs % 60).ToString("00");
                    header = L("DEFENSA: Aguanta " + dTime + " | Oleada " + c.DefendWavesSpawned + "/3 | Rivales: " + c.CachedAliveEnemies, "DEFEND: Hold " + dTime + " | Wave " + c.DefendWavesSpawned + "/3 | Hostiles: " + c.CachedAliveEnemies);
                }
            } else if (c.Type == ContractType.Delivery) {
                int secs = (int)Math.Max(0, Math.Ceiling(c.RemainingMs / 1000.0));
                string timeStr = (secs / 60).ToString("00") + ":" + (secs % 60).ToString("00");
                if (c.EncounterSpawned && (c.Twist == DeliveryTwist.Ambush || c.DealBlown)) {
                    header = L("ENCARGO: EMBOSCADA en " + c.LocationLabel + " | Rivales: " + c.CachedAliveEnemies + " | " + timeStr, "JOB: AMBUSH at " + c.LocationLabel + " | Hostiles: " + c.CachedAliveEnemies + " | " + timeStr);
                } else {
                    header = L("ENCARGO: Entrega en " + c.LocationLabel + " (" + c.CachedDistMeters + "m) | $" + c.Reward + " | " + timeStr, "JOB: Delivery at " + c.LocationLabel + " (" + c.CachedDistMeters + "m) | $" + c.Reward + " | " + timeStr);
                }
            } else {
                if (c.EncounterSpawned) {
                    string bossTag = c.BossFleeing ? L(" [LIDER HUYENDO!]", " [BOSS FLEEING!]") : "";
                    header = L("ASALTO: " + c.LocationLabel + " | Rivales: " + c.CachedAliveEnemies + bossTag + " | $" + c.Reward, "ASSAULT: " + c.LocationLabel + " | Hostiles: " + c.CachedAliveEnemies + bossTag + " | $" + c.Reward);
                } else {
                    header = L("ASALTO: " + c.LocationLabel + " (" + c.CachedDistMeters + "m) | $" + c.Reward, "ASSAULT: " + c.LocationLabel + " (" + c.CachedDistMeters + "m) | $" + c.Reward);
                }
            }

            e.Graphics.DrawText(header, new System.Drawing.RectangleF(0.15f, 0.025f, 0.70f, 0.024f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(255, 255, 230, 110), guardDialogueFont);

            // Etiqueta flotante sobre el botin fisico.
            if (c.WaitingLootPickup && frameCamValid) {
                Vector3 lPos = c.CachedLootPos;
                lPos.Z += 0.75f;
                float sx, sy, dist;
                if (WorldToScreen(lPos, out sx, out sy, out dist) && dist <= 25.0f) {
                    bool inRange = dist <= 3.8f;
                    float boxW = 0.36f;
                    float leftX = sx - (boxW * 0.5f);
                    e.Graphics.DrawText(L("[BOTIN DEL ENCARGO]", "[CONTRACT LOOT]"), new System.Drawing.RectangleF(leftX, sy - 0.036f, boxW, 0.018f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(255, 110, 255, 140), guardDialogueFont);
                    string prompt = inRange ? (L("Pulsa [", "Press [") + keyInteractFixer + L("] para recoger $" + c.Reward, "] to grab $" + c.Reward)) : L("Acercate para recoger el botin", "Get closer to pick up loot");
                    e.Graphics.DrawText(prompt, new System.Drawing.RectangleF(leftX, sy - 0.017f, boxW, 0.016f), TextAlignment.Center | TextAlignment.Top, inRange ? System.Drawing.Color.FromArgb(255, 140, 255, 160) : System.Drawing.Color.White, guardHudFont);
                }
                return;
            }

            // Etiqueta flotante encima del contacto comprador en entregas.
            if (c.Type == ContractType.Delivery && c.EncounterSpawned && c.Twist != DeliveryTwist.Ambush && !c.DealBlown && c.HudGraceMs <= 0.0 && Exists(c.BuyerPed)) {
                Vector3 pos;
                try {
                    pos = c.BuyerPed.Position;
                    pos.Z += 1.05f;
                } catch { return; }
                float sx, sy, dist;
                if (WorldToScreen(pos, out sx, out sy, out dist) && dist <= 25.0f) {
                    bool inRange = dist <= 4.2f;
                    float boxW = 0.36f;
                    float leftX = sx - (boxW * 0.5f);
                    e.Graphics.DrawText(L("[CONTACTO DE ENTREGA]", "[DELIVERY CONTACT]"), new System.Drawing.RectangleF(leftX, sy - 0.036f, boxW, 0.018f), TextAlignment.Center | TextAlignment.Top, System.Drawing.Color.FromArgb(255, 255, 225, 100), guardDialogueFont);
                    string prompt = inRange ? (L("Pulsa [", "Press [") + keyInteractFixer + L("] para entregar paquete", "] to hand over package")) : L("Acercate sin apuntar para entregar", "Approach calmly to hand over package");
                    System.Drawing.Color col = inRange ? System.Drawing.Color.FromArgb(255, 110, 255, 130) : System.Drawing.Color.White;
                    e.Graphics.DrawText(prompt, new System.Drawing.RectangleF(leftX, sy - 0.017f, boxW, 0.016f), TextAlignment.Center | TextAlignment.Top, col, guardHudFont);
                }
            }
        }

        #endregion

        #region Menus de equipo, arsenal e info

        private void BuildEquipoMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu principal.", "Return to main menu."), true, () => NavigateMenuTo("main"));
            CleanupGuards();
            if (activeGuards.Count == 0) {
                AddMenuEntry(L("(Sin guardaespaldas activos)", "(No active bodyguards)"), L("No hay guardias activos. Contrata en un Reclutador o llama desde la agenda.", "No active guards. Hire at a Recruiter or call from your roster."), false, null);
                return;
            }

            bool anyOverride = false;
            for (int i = 0; i < activeGuards.Count; i++) { if (activeGuards[i].IndividualHold) { anyOverride = true; break; } }
            if (anyOverride) {
                AddMenuEntry(L("Quitar overrides individuales", "Clear individual overrides"), L("Devuelve a todos los guardias a la tactica global actual.", "Return all guards to the global tactic."), true, () => {
                    for (int i = 0; i < activeGuards.Count; i++) { activeGuards[i].IndividualHold = false; ApplyTacticToGuard(activeGuards[i], currentTactic); }
                    ShowMessage(L("Overrides individuales quitados.", "Individual overrides cleared."), 2000);
                    BuildMenuEntries();
                });
            }

            for (int i = 0; i < activeGuards.Count; i++) {
                GuardEntry g = activeGuards[i];
                int idx = i;
                string label = (i + 1) + ". " + BuildGuardShortLabel(g);
                string info = BuildGuardDetailInfo(g) + L("\n\nEnter: ver ordenes individuales para este guardia.", "\n\nEnter: open individual orders for this guard.");
                AddMenuEntry(label, info, true, () => { menuSelectedGuardIndex = idx; NavigateMenuTo("guard_actions"); }, GetGuardStateColor(g));
            }
        }

        private void BuildGuardActionsMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver a la lista del equipo.", "Return to squad list."), true, () => { menuView = "equipo"; menuSelectedIndex = Math.Max(0, menuSelectedGuardIndex); BuildMenuEntries(); });
            CleanupGuards();
            if (menuSelectedGuardIndex < 0 || menuSelectedGuardIndex >= activeGuards.Count) {
                AddMenuEntry(L("(Guardia no disponible)", "(Guard unavailable)"), L("Ese guardia ya no esta activo.", "That guard is no longer active."), false, null);
                return;
            }
            GuardEntry g = activeGuards[menuSelectedGuardIndex];
            AddMenuEntry("Info: " + BuildGuardShortLabel(g), BuildGuardDetailInfo(g), false, null);
            AddMenuEntry(L("Arsenal: ", "Loadout: ") + BuildArsenalSummary(g.Contact), L("Armas del guardia. Enter para darle tu arma actual o recuperar armas (para comprar armas nuevas, visita a un Reclutador).", "Guard weapons. Enter to give your current weapon or take weapons back (buy new weapons at a Recruiter)."), true, () => NavigateMenuTo("arsenal"));
            AddMenuEntry(L("Ven a mi", "Come to me"), L("Le ordena reagruparse hacia tu posicion.", "Orders this guard to run to your position."), true, () => { OrderGuardComeToPlayer(menuSelectedGuardIndex); });
            AddMenuEntry(L("Reagrupar / traer aqui (desatascar)", "Regroup / warp here (unstuck)"), L("Teletransporta a este guardia cerca de ti (o lo sube al coche) si se quedo atascado.", "Brings this guard right next to you (or into your car) if stuck."), true, () => { int gi = menuSelectedGuardIndex; CloseMenu(); RegroupGuards(gi); });
            AddMenuEntry(L("Mantener posicion aqui (solo este)", "Hold position here (solo)"), L("Este guardia defiende su posicion actual (override individual).", "This guard holds their current spot (individual override)."), true, () => { OrderGuardHoldHere(menuSelectedGuardIndex); });
            AddMenuEntry(L("Reanudar tactica global (este)", "Resume global tactic (solo)"), L("Quita override individual y vuelve a la tactica global.", "Clear individual override and return to global tactic."), true, () => { OrderGuardResumeGlobal(menuSelectedGuardIndex); });
            AddMenuEntry(L("Curar a este", "Heal this guard"), L("Pide a un medico/elite que atienda a este guardia.", "Ask a medic/elite to heal this guard."), true, () => { OrderHealSpecificGuard(menuSelectedGuardIndex); });
            AddMenuEntry(L("Poner como conductor", "Set as driver"), L("Pone a este guardia como conductor del vehiculo actual (intercambia asientos).", "Put this guard in the driver seat (swaps seats)."), true, () => { menuSelectedGuardIndex = Math.Max(-1, menuSelectedGuardIndex); selectedGuardIndex = menuSelectedGuardIndex; TryMakeSelectedGuardDriver(); BuildMenuEntries(); });
            AddMenuEntry(L("Volver a conducir (tomar volante)", "Take the wheel"), L("Tu vuelves al asiento de conductor y el guardia pasa a pasajero.", "Return to driver seat and move guard to passenger."), true, () => { selectedGuardIndex = menuSelectedGuardIndex; TryTakeBackDriverSeat(); BuildMenuEntries(); });
            AddMenuEntry(L("Conducir al waypoint", "Drive to waypoint"), L("El guardia (conductor) conduce al punto marcado en el mapa.", "Guard driver drives to your map waypoint."), true, () => { selectedGuardIndex = menuSelectedGuardIndex; TryDriveSelectedToWaypoint(); BuildMenuEntries(); });
            AddMenuEntry(L("Velocidad conduccion: ", "Driving speed: ") + (fastDrivingMode ? L("Rapida", "Fast") : "Normal"), L("Alterna entre conduccion normal y rapida (estilo taxi apurado). Tecla: ", "Toggle normal vs fast driving speed. Hotkey: ") + keyDriveSpeed + ".", true, () => { ToggleDrivingSpeed(); BuildMenuEntries(); });
            AddMenuEntry(L("Cancelar conduccion", "Cancel driving"), L("Cancela la conduccion al waypoint de este guardia.", "Cancel waypoint driving for this guard."), true, () => { selectedGuardIndex = menuSelectedGuardIndex; CancelSelectedGuardDriving(true); BuildMenuEntries(); });
            AddMenuEntry(L("Despedir este", "Dismiss guard"), L("Despide a este guardia (vuelve a la agenda).", "Dismiss this guard back to your roster."), true, () => { DismissSpecificGuard(menuSelectedGuardIndex); }, System.Drawing.Color.FromArgb(255, 255, 160, 120), true);
        }

        private void BuildArsenalMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver a las ordenes del guardia.", "Return to guard orders."), true, () => { menuView = "guard_actions"; menuSelectedIndex = 0; BuildMenuEntries(); });
            CleanupGuards();
            if (menuSelectedGuardIndex < 0 || menuSelectedGuardIndex >= activeGuards.Count) {
                AddMenuEntry(L("(Guardia no disponible)", "(Guard unavailable)"), L("Ese guardia ya no esta activo.", "That guard is no longer active."), false, null);
                return;
            }
            GuardEntry g = activeGuards[menuSelectedGuardIndex];
            EnsureArsenalFromLegacy(g.Contact);

            string meleeSlot = IsEquippableWeapon(g.Contact.MeleeWeapon) ? GetShortWeaponName(g.Contact.MeleeWeapon) : L("vacio", "empty");
            AddMenuEntry(L("Resumen: ", "Summary: ") + BuildArsenalSummary(g.Contact), L("Armas de fuego: max " + maxArsenal + " (una por tipo). Espacio melee: " + meleeSlot + ".", "Firearms: max " + maxArsenal + " (one per type). Melee slot: " + meleeSlot + "."), false, null);

            Weapon current = Weapon.Unarmed;
            int curAmmo = 0;
            try {
                current = Player.Character.Weapons.CurrentType;
                GTA.value.Weapon slot = Player.Character.Weapons.FromType(current);
                if (slot != null && slot.isPresent) curAmmo = Math.Max(0, slot.Ammo);
            } catch { }
            string curName = IsEquippableWeapon(current) ? GetShortWeaponName(current) : L("(ninguna)", "(none)");
            AddMenuEntry(L("Dar mi arma actual: ", "Give my current weapon: ") + curName, L("Le entregas " + curName + " (" + curAmmo + ") al guardia y TU LA PIERDES.", "Hand over " + curName + " (" + curAmmo + ") to this guard (you lose it)."), true, () => { GivePlayerWeaponToGuard(menuSelectedGuardIndex); BuildMenuEntries(); }, System.Drawing.Color.White, true);

            for (int i = 0; i < g.Contact.Arsenal.Count; i++) {
                GuardWeapon gw = g.Contact.Arsenal[i];
                if (gw == null) continue;
                Weapon w = gw.Type;
                AddMenuEntry(L("Recuperar ", "Take back ") + GetShortWeaponName(w) + " (" + gw.Ammo + ")", L("Le quitas esa arma al guardia y la recuperas tu.", "Take this weapon back from the guard."), true, () => { TakeWeaponFromGuard(menuSelectedGuardIndex, w); BuildMenuEntries(); });
            }
            if (IsEquippableWeapon(g.Contact.MeleeWeapon)) {
                AddMenuEntry(L("Recuperar ", "Take back ") + GetShortWeaponName(g.Contact.MeleeWeapon) + " (melee)", L("Recuperas el arma melee del guardia.", "Take back this guard's melee weapon."), true, () => { TakeMeleeFromGuard(menuSelectedGuardIndex); BuildMenuEntries(); });
            }
            AddMenuEntry(L("Comprar armas nuevas", "Buy new weapons"), L("Para comprar armas, municion o botiquines, visita a un Reclutador en los callejones (icono de persona en el mapa).", "Visit a Recruiter in the alleys (person icon on map) to buy weapons, ammo, or medkits."), false, null, System.Drawing.Color.FromArgb(255, 190, 190, 190));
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
            if (g.Downed) state = L("CAIDO", "DOWNED");
            else if (IsGuardWounded(hp, maxHp)) state = L("HERIDO", "WOUNDED");
            if (g.IndividualHold) state += "/HOLD";
            string ammoText = enableLimitedAmmo ? (ammo.ToString() + "/" + GetMaxAmmoForWeapon(g.Contact.PrimaryWeapon).ToString()) : "inf";
            string lvTag = enableLevels ? (" Lv." + ClampInt(g.Contact.Level, 1, maxLevel)) : "";
            return g.Contact.Name + lvTag + " (" + g.Contact.RoleName + ") [" + state + "] HP" + hp + L(" Mun", " Ammo") + ammoText;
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
            string ammoText = enableLimitedAmmo ? (ammo.ToString() + "/" + GetMaxAmmoForWeapon(g.Contact.PrimaryWeapon).ToString()) : "inf";
            string kits = CanDoMedical(g.Contact) ? (" | Kits " + g.Contact.Medkits + "/" + g.Contact.MaxMedkits) : "";
            string loyText = enableLoyalty ? (L("\nLealtad: ", "\nLoyalty: ") + ClampInt(g.Contact.Loyalty, 0, 100) + "% (" + GetLoyaltyLabel(g.Contact.Loyalty) + ")") : "";
            string salTime = "";
            if (enableSalary) {
                int secsLeft = (int)Math.Max(0, (salaryIntervalMinutes * 60000.0 - g.SalaryElapsedMs) / 1000.0);
                salTime = L(" (en ", " (in ") + (secsLeft / 60) + "m" + (secsLeft % 60).ToString("00") + "s)";
            }
            string lvLine = enableLevels ? (L("\nNivel: ", "\nLevel: ") + BuildLevelXpText(g.Contact) + L(" | Prec: ", " | Acc: ") + GetEffectiveAccuracy(g.Contact) + L("% | Sueldo: $", "% | Salary: $") + GetEffectiveSalary(g.Contact) + salTime) : (L("\nPrec: ", "\nAcc: ") + GetEffectiveAccuracy(g.Contact) + L("% | Sueldo: $", "% | Salary: $") + GetEffectiveSalary(g.Contact) + salTime);
            string down = g.Downed ? (L("\nEstado: CAIDO (", "\nStatus: DOWNED (") + Math.Max(0, (int)Math.Ceiling(g.DownedRemainingMs / 1000.0)) + L("s para estabilizar)", "s to stabilize)")) : "";
            string ovr = g.IndividualHold ? L("\nOverride: Mantener posicion (individual)", "\nOverride: Hold position (solo)") : (L("\nTactica global: ", "\nGlobal tactic: ") + GetTacticLabel(currentTactic));
            return g.Contact.Name + " (" + g.Contact.RoleName + ")" + lvLine + loyText
                + L("\nHistorial: Bajas " + g.Contact.Kills + " | Derribados " + g.Contact.Knockdowns + " | Curas " + g.Contact.HealsDone + " | Caidas " + g.Contact.TimesDowned, "\nRecord: Kills " + g.Contact.Kills + " | KOs " + g.Contact.Knockdowns + " | Heals " + g.Contact.HealsDone + " | Downed " + g.Contact.TimesDowned)
                + "\nHP: " + hp + "/" + maxHp
                + L(" | Chaleco: ", " | Armor: ") + armor + "/" + maxArmor
                + L("\nArma: ", "\nWeapons: ") + weapon + L(" | Municion: ", " | Ammo: ") + ammoText + kits
                + down + ovr;
        }

        private void BuildControlesMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu principal.", "Return to main menu."), true, () => NavigateMenuTo("main"));

            AddMenuEntry("Menu: " + keyMenu, L("Abre o cierra este menu.", "Open or close this menu."), false, null);
            AddMenuEntry(L("Hablar con Reclutador: ", "Talk to Recruiter: ") + keyInteractFixer, L("Habla con un Reclutador en los callejones (iconos de persona en el mapa) para contratar personal, comprar suministros o aceptar encargos.", "Talk to a Recruiter in the alleys (person icons on map) to hire crew, buy gear, or take endless jobs."), false, null);
            AddMenuEntry(L("Navegacion menu", "Menu navigation"), L("Arriba/Abajo (o NumPad8/NumPad2): mover seleccion.\n1-9: saltar a opcion.\nEnter: seleccionar/ejecutar.\nEsc/Backspace: volver.\nSupr (en Agenda): borrar contacto.\n" + keyMenu + ": cerrar menu.", "Up/Down (or NumPad8/2): move.\n1-9: quick jump.\nEnter: select/execute.\nEsc/Backspace: back.\nDel (Roster/Fallen): delete.\n" + keyMenu + ": close."), false, null);
            AddMenuEntry(L("Desbugear jugador: ", "Unbug player: ") + keyUnbug, L("Tecla de emergencia: cierra el menu, restaura control del jugador y limpia tareas si quedaste bugueado.", "Emergency key: restores player control and clears tasks if stuck."), false, null);
            AddMenuEntry(L("Seleccionar guardia: ", "Select guard: ") + keySelectGuard, L("Cicla el guardia seleccionado. El HUD lo marca con '>'.\nLas ordenes rapidas priorizan al guardia seleccionado.", "Cycles selected guard (marked with '>'). Quick orders prioritize them."), false, null);
            AddMenuEntry(L("Tactica global: ", "Global tactic: ") + keyTactic, L("Cambia la tactica global del equipo: Seguir / Defender / Agresivo / Pasivo.", "Cycles squad tactic: Follow / Hold / Aggressive / Passive."), false, null);
            AddMenuEntry(L("Tactica individual: ", "Solo tactic: ") + keyTacticSelected, L("Cambia la tactica solo del guardia seleccionado (ciclo individual).", "Cycles tactic for the selected guard only."), false, null);
            AddMenuEntry(L("Estilo de combate: ", "Combat style: ") + keyCombatStyle, L("Cicla el estilo de pelea del equipo: Ambos / A distancia / Melee.", "Cycles squad combat style: Both / Ranged / Melee."), false, null);
            AddMenuEntry(L("Llamar contacto: ", "Call contact: ") + keyCall, L("Llama al contacto seleccionado de la agenda/reserva (llega en taxi).", "Calls selected reserve contact from roster (arrives by taxi)."), false, null);
            AddMenuEntry(L("Pedir curacion: ", "Request heal: ") + keyMedicHeal, L("Pide curacion a un Medico/Elite cercano (te cura a ti o a un guardia herido).", "Calls a nearby Medic/Elite to heal you or a wounded guard."), false, null);
            AddMenuEntry(L("Ceder municion: ", "Share ammo: ") + keyShareAmmo, L("Cede municion de tu arma actual al guardia seleccionado que la use.", "Hands ammo from your current gun to the selected guard."), false, null);
            AddMenuEntry(L("Cambiar asiento: ", "Switch seat: ") + keyChangeSeat, L("Mueve al guardia seleccionado (o uno del coche) al siguiente asiento libre.", "Moves selected guard to the next free seat."), false, null);
            AddMenuEntry(L("Poner como conductor: ", "Set driver: ") + keyMakeDriver, L("Pone al guardia del coche como conductor (intercambia asientos con el conductor actual).", "Puts selected guard at the wheel."), false, null);
            AddMenuEntry(L("Tomar el volante: ", "Take wheel: ") + keyTakeWheel, L("Vuelves al asiento de conductor y el guardia pasa a pasajero.", "You take back the driver seat."), false, null);
            AddMenuEntry(L("Conducir al waypoint: ", "Drive to waypoint: ") + keyDriveWaypoint, L("El guardia conductor va al punto marcado. Si ya va, cancela la conduccion.", "Guard driver drives to your map waypoint (or cancels)."), false, null);
            AddMenuEntry(L("Velocidad conduccion: ", "Driving speed: ") + keyDriveSpeed, L("Alterna entre conduccion Normal (trafico) y Rapida (estilo taxi apurado).", "Toggles Normal (traffic) vs Fast (rush taxi) driving."), false, null);
            AddMenuEntry(L("Mostrar/ocultar HUD: ", "Toggle HUD: ") + keyToggleHud, L("Muestra u oculta la info flotante sobre cada guardia (se recuerda entre sesiones).", "Shows or hides floating overhead guard info."), false, null);
            AddMenuEntry(L("Estabilizar/reanimar: ", "Stabilize/revive: ") + keyRevive, L("Estabiliza a un guardia caido cercano. Queda incapacitado 15 min (no muere).", "Stabilizes a nearby downed guard so they survive (incapacitated 15 min)."), false, null);
            AddMenuEntry(L("Curar equipo: ", "Heal squad: ") + keyHeal, L("Curacion rapida del equipo (requiere Medico/Elite con botiquines).", "Quick squad heal (requires Medic/Elite with medkits)."), false, null);
            AddMenuEntry(L("Despedir guardia: ", "Dismiss guard: ") + keyDismiss, L("Despide al guardia seleccionado (o mas cercano) y lo envia a la agenda.", "Dismisses selected guard back to roster."), false, null);
            AddMenuEntry(L("Nota", "Note"), L("Puedes cambiar teclas e idioma en PaidBodyguards.ini ([Idioma] y [Teclas]).", "You can customize hotkeys and language in PaidBodyguards.ini ([Idioma] and [Teclas])."), false, null);
        }

        private void BuildEstadoMenuEntries() {
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu principal.", "Return to main menu."), true, () => NavigateMenuTo("main"));
            AddMenuEntry(L("Resumen", "Summary"), BuildEstadoInfo() + L("\n\nEquipo:\n", "\n\nSquad:\n") + BuildEquipoInfo() + L("\n\nTeclas rapidas: " + keyInteractFixer + " reclutador, " + keyShareAmmo + " ceder municion, " + keyMedicHeal + " medico, " + keyTactic + " tactica, " + keyCombatStyle + " estilo combate, " + keyCall + " llamar contacto, " + keyRevive + " estabilizar, " + keyMenu + " menu.", "\n\nHotkeys: " + keyInteractFixer + " recruiter, " + keyShareAmmo + " share ammo, " + keyMedicHeal + " medic, " + keyTactic + " tactic, " + keyCombatStyle + " combat style, " + keyCall + " call contact, " + keyRevive + " stabilize, " + keyMenu + " menu."), false, null);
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
            // menuSelectedIndex 0 = "< Volver", 1 = "Ranura de guardado", contactos empiezan en 2
            int reserveIndex = menuSelectedIndex - 2;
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
                        ShowMessage("Sin botiquines. Recargalos con un Reclutador en los callejones ($" + costMedkitRefill + " c/u).", 3800);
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
                kitInfo = " (sin botiquines! Recarga con un Reclutador)";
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
            int effectiveCount = activeGuards.Count + (callPending ? 1 : 0) + (recruiterCallPending ? 1 : 0);
            if (effectiveCount >= maxGuards) {
                ShowMessage("Equipo lleno (" + activeGuards.Count + "/" + maxGuards + "). Despide uno desde " + keyMenu + " > Equipo.", 3500);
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
                SafeSetBlipName(b, contact.Name);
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
                if (!IsContactActive(roster[i]) && roster[i] != callingContact && roster[i] != recruiterCallingContact) {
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

            Vector3 playerPos = Player.Character.Position;
            // Intentar llegada realista de pasajero en taxi; si no hay calle valida cerca, fallback a pie.
            if (TrySpawnContactInTaxi(c, playerPos, true, false)) {
                selectedReserveIndex = 0;
                return;
            }

            Vector3 spawnPos = FindRecallSpawnPosition(playerPos);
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

            string costText = (costRecall > 0) ? (" (-$" + costRecall + ")") : "";
            string kitText = CanDoMedical(c) ? (" | Kits " + c.Medkits + "/" + c.MaxMedkits) : "";
            ShowMessage(c.Name + " llego" + costText + " | HP " + c.Health + "/" + c.MaxHealth + " Chal " + c.Armor + kitText + " | " + GetShortWeaponName(c.PrimaryWeapon), 4200);
            GuardBanter(entry, PickBanter(BanterHiredLines), "GENERIC_HI");
            selectedReserveIndex = 0;
        }

        private bool IsOpenStreetForVehicle(Vector3 pos, bool checkNearbyVehicles) {
            try {
                if (checkNearbyVehicles) {
                    Vehicle nearV = World.GetClosestVehicle(pos, 7.0f);
                    if (nearV != null && Exists(nearV)) return false;
                }
                float z = pos.Z + 0.9f;
                int clearDirs = 0;
                float[] dxs = new float[] { 5.5f, -5.5f, 0.0f, 0.0f };
                float[] dys = new float[] { 0.0f, 0.0f, 5.5f, -5.5f };
                for (int k = 0; k < 4; k++) {
                    bool clear = GTA.Native.Function.Call<bool>(
                        "IS_LINE_OF_SIGHT_CLEAR",
                        pos.X, pos.Y, z,
                        pos.X + dxs[k], pos.Y + dys[k], z,
                        true, false, false, true, false);
                    if (clear) clearDirs++;
                }
                // Exigir las 4 direcciones libres a 5.5m para asegurar avenida/calle ancha (nunca callejones ni patios).
                return clearDirs == 4;
            } catch {
                return false;
            }
        }

        private bool TryFindOpenRoadNode(Vector3 refPos, float minDist, float maxDist, bool checkVehicles, out Vector3 nodePos, out float nodeHeading) {
            nodePos = Vector3.Zero;
            nodeHeading = 0.0f;
            int attempts = (minDist <= 1.0f) ? 8 : 14;
            for (int attempt = 0; attempt < attempts; attempt++) {
                Vector3 probe;
                if (minDist <= 1.0f && attempt == 0) {
                    probe = refPos;
                } else {
                    float radius = (minDist <= 1.0f) ? (8.0f + attempt * 5.0f) : (Math.Max(minDist + 8.0f, 42.0f) + (attempt % 5) * 9.0f);
                    double ang = (attempt * (Math.PI * 2.0 / Math.Max(4, attempts))) + (rng.NextDouble() * 0.6);
                    probe = new Vector3(
                        refPos.X + (float)(Math.Cos(ang) * radius),
                        refPos.Y + (float)(Math.Sin(ang) * radius),
                        refPos.Z);
                }

                Vector3 candidate = Vector3.Zero;
                float heading = 0.0f;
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
                        heading = (float)ph;
                    }
                } catch { }

                if (candidate == Vector3.Zero) {
                    try { candidate = World.GetNextPositionOnStreet(probe); } catch { }
                }
                if (candidate == Vector3.Zero) continue;

                float d = candidate.DistanceTo(refPos);
                if (d < minDist || d > maxDist) continue;
                if (Math.Abs(candidate.Z - refPos.Z) > 5.0f) continue;
                if (!IsOpenStreetForVehicle(candidate, checkVehicles)) continue;

                nodePos = candidate;
                nodeHeading = heading;
                return true;
            }
            return false;
        }

        private bool TrySpawnContactInTaxi(GuardContact c, Vector3 playerPos, bool chargeRecallCost, bool isFreshContract) {
            Vehicle taxi = null;
            Ped driver = null;
            Ped guardPed = null;
            try {
                Vector3 streetPos;
                float streetHeading;
                if (!TryFindOpenRoadNode(playerPos, 30.0f, 95.0f, true, out streetPos, out streetHeading)) {
                    return false;
                }

                Model taxiModel = new Model("TAXI");
                if (!taxiModel.isValid) taxiModel = new Model("CABBY");
                if (!taxiModel.isValid) return false;

                taxi = World.CreateVehicle(taxiModel, streetPos);
                if (!Exists(taxi)) return false;

                try {
                    // Alinear el taxi con el sentido real del carril (evita quedar atravesado contra muros).
                    taxi.Heading = streetHeading;
                    GTA.Native.Function.Call("SET_CAR_ON_GROUND_PROPERLY", taxi);
                } catch { }

                Model driverModel = new Model("M_M_Taxidriver");
                if (!driverModel.isValid) driverModel = new Model("M_Y_GenStreet_11");
                driver = World.CreatePed(driverModel, streetPos.Around(2.0f));
                if (!Exists(driver)) {
                    try { taxi.Delete(); } catch { }
                    return false;
                }
                driver.WarpIntoVehicle(taxi, VehicleSeat.Driver);
                driver.BlockPermanentEvents = true;

                Model guardModel = new Model(c.ModelHash);
                guardPed = SpawnPedWithFallback(guardModel, streetPos.Around(2.5f));
                if (!Exists(guardPed)) {
                    SafeDeletePed(driver);
                    try { taxi.Delete(); } catch { }
                    return false;
                }

                GiveGuardArsenal(guardPed, c, true);
                GuardEntry entry = ActivateGuardPed(guardPed, c, isFreshContract);
                if (entry == null) {
                    SafeDeletePed(guardPed);
                    SafeDeletePed(driver);
                    try { taxi.Delete(); } catch { }
                    return false;
                }
                entry.HudSpawnGraceMs = 600.0;
                entry.VehicleYieldMs = 25000.0; // Mantenerlo tranquilo dentro del taxi hasta que llegue

                try {
                    if (Player.Group.isMember(guardPed)) Player.Group.RemoveMember(guardPed);
                    guardPed.BlockPermanentEvents = true;
                    guardPed.WarpIntoVehicle(taxi, VehicleSeat.RightRear);
                } catch { }

                Vector3 dropOff;
                float dropHeading;
                if (!TryFindOpenRoadNode(playerPos, 0.0f, 45.0f, false, out dropOff, out dropHeading)) {
                    dropOff = World.GetNextPositionOnStreet(playerPos);
                    if (dropOff == Vector3.Zero || dropOff.DistanceTo(playerPos) > 45.0f) {
                        dropOff = playerPos;
                    }
                }

                try {
                    driver.Task.DriveTo(taxi, dropOff, 18.0f, true);
                } catch {
                    try {
                        GTA.Native.Function.Call("TASK_CAR_DRIVE_TO_COORD", driver, taxi, dropOff.X, dropOff.Y, dropOff.Z, 18.0f, 0, 0, 1, 8.0f, -1);
                    } catch { }
                }

                if (chargeRecallCost && costRecall > 0) {
                    Player.Money -= costRecall;
                }

                TaxiArrival arr = new TaxiArrival();
                arr.Guard = entry;
                arr.Taxi = taxi;
                arr.Driver = driver;
                arr.TargetPos = dropOff;
                arr.ElapsedMs = 0.0;
                arr.StuckMs = 0.0;
                arr.Exiting = false;
                arr.ExitWaitMs = 0.0;
                taxiArrivals.Add(arr);

                string costText = (chargeRecallCost && costRecall > 0) ? (" (-$" + costRecall + ")") : "";
                ShowMessage(c.Name + " viene en taxi hacia ti" + costText + "...", 3800);
                return true;
            } catch {
                SafeDeletePed(guardPed);
                SafeDeletePed(driver);
                try { if (Exists(taxi)) taxi.Delete(); } catch { }
                return false;
            }
        }

        private void UpdateTaxiArrivals(double deltaMs) {
            if (taxiArrivals.Count == 0) return;

            Vector3 playerPos;
            try { playerPos = Player.Character.Position; } catch { return; }

            for (int i = taxiArrivals.Count - 1; i >= 0; i--) {
                TaxiArrival arr = taxiArrivals[i];
                if (arr == null || arr.Guard == null || !Exists(arr.Guard.Ped) || arr.Guard.Ped.isDead) {
                    ReleaseTaxiResources(arr);
                    taxiArrivals.RemoveAt(i);
                    continue;
                }

                arr.ElapsedMs += deltaMs;

                if (!arr.Exiting) {
                    bool taxiValid = Exists(arr.Taxi) && Exists(arr.Driver) && !arr.Driver.isDead;
                    bool guardInTaxi = false;
                    try { guardInTaxi = taxiValid && arr.Guard.Ped.isInVehicle(arr.Taxi); } catch { }

                    float distToPlayer = 999f;
                    float distToDrop = 999f;
                    try { distToPlayer = arr.Guard.Ped.Position.DistanceTo(playerPos); } catch { }
                    try { distToDrop = arr.Guard.Ped.Position.DistanceTo(arr.TargetPos); } catch { }

                    // Detectar si el taxi quedo atascado en trafico/obstaculo para bajar rapido en vez de esperar 20s.
                    if (taxiValid && arr.ElapsedMs > 2500.0) {
                        float spd = 0.0f;
                        try { spd = arr.Taxi.Speed; } catch { }
                        if (spd < 0.8f) arr.StuckMs += deltaMs;
                        else arr.StuckMs = 0.0;
                    }

                    if (!taxiValid || !guardInTaxi || distToPlayer <= 14.0f || distToDrop <= 11.0f || arr.StuckMs >= 3500.0 || arr.ElapsedMs >= 20000.0) {
                        arr.Exiting = true;
                        arr.ExitWaitMs = 0.0;
                        arr.Guard.VehicleYieldMs = 0.0;
                        try {
                            if (Exists(arr.Driver) && !arr.Driver.isDead && Exists(arr.Taxi)) {
                                arr.Driver.Task.ClearAll();
                            }
                        } catch { }
                        try {
                            arr.Guard.Ped.BlockPermanentEvents = false;
                            if (guardInTaxi && Exists(arr.Taxi)) {
                                arr.Guard.Ped.Task.LeaveVehicle(arr.Taxi, true);
                            }
                        } catch { }
                    }
                } else {
                    arr.ExitWaitMs += deltaMs;
                    bool stillInTaxi = false;
                    try { stillInTaxi = Exists(arr.Taxi) && arr.Guard.Ped.isInVehicle(arr.Taxi); } catch { }

                    if (!stillInTaxi || arr.ExitWaitMs >= 3000.0) {
                        if (stillInTaxi && Exists(arr.Taxi)) {
                            try {
                                Vector3 outPos = arr.Taxi.GetOffsetPosition(new Vector3(2.4f, -0.5f, 0.1f));
                                GTA.Native.Function.Call("WARP_CHAR_FROM_CAR_TO_COORD", arr.Guard.Ped, outPos.X, outPos.Y, outPos.Z);
                            } catch { }
                        }

                        arr.Guard.VehicleYieldMs = 0.0;
                        try {
                            arr.Guard.Ped.BlockPermanentEvents = false;
                            if (currentTactic != TacticMode.Hold && Player.Group.MemberCount < 6 && !Player.Group.isMember(arr.Guard.Ped)) {
                                Player.Group.AddMember(arr.Guard.Ped, true);
                            }
                        } catch { }
                        ApplyTacticToGuard(arr.Guard, currentTactic);
                        GuardBanter(arr.Guard, PickBanter(BanterHiredLines), "GENERIC_HI");
                        ShowMessage(arr.Guard.Contact.Name + L(" bajo del taxi y se unio a ti.", " stepped out of the taxi and joined you."), 3000);

                        ReleaseTaxiResources(arr);
                        taxiArrivals.RemoveAt(i);
                    }
                }
            }
        }

        private void ReleaseTaxiResources(TaxiArrival arr) {
            if (arr == null) return;
            try {
                if (Exists(arr.Driver) && !arr.Driver.isDead) {
                    arr.Driver.BlockPermanentEvents = false;
                    if (Exists(arr.Taxi) && arr.Driver.isInVehicle(arr.Taxi)) {
                        arr.Driver.Task.CruiseWithVehicle(arr.Taxi, 16.0f, true);
                    }
                    arr.Driver.NoLongerNeeded();
                }
            } catch { }
            try {
                if (Exists(arr.Taxi)) {
                    arr.Taxi.NoLongerNeeded();
                }
            } catch { }
        }

        private void CancelPendingCall() {
            callPending = false;
            callRemainingMs = 0.0;
            callingContact = null;
            recruiterCallPending = false;
            recruiterCallRemainingMs = 0.0;
            recruiterCallingContact = null;
            recruiterCallingZone = null;
            recruiterCallingSkinLabel = "";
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

                string initSlot;
                lastKnownGameSaveWriteUtc = GetLatestGameSaveWriteUtc(out initSlot);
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

        private DateTime GetLatestGameSaveWriteUtc(out string latestSlotName) {
            DateTime latest = DateTime.MinValue;
            latestSlotName = "";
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
                        if (wt > latest) {
                            latest = wt;
                            latestSlotName = Path.GetFileNameWithoutExtension(name).ToUpperInvariant();
                        }
                    }
                } catch {
                }
            }
            return latest;
        }

        private string GetSlotFilePath(string slotName) {
            if (string.IsNullOrEmpty(slotName) || slotName == "Default") return rosterPath;
            string safe = SanitizeValue(slotName).Replace("\\", "").Replace("/", "").Replace(":", "");
            if (safe.Length == 0) return rosterPath;
            return Path.Combine(rosterSlotsDir, safe + ".ini");
        }

        private bool ReadSlotMetadata(string filePath, out string slotName, out int savedMoney, out Vector3 savedPos, out bool hasPos, out string savedAt, out int contactCount) {
            slotName = Path.GetFileNameWithoutExtension(filePath);
            savedMoney = -1;
            savedPos = Vector3.Zero;
            hasPos = false;
            savedAt = "";
            contactCount = 0;
            if (!File.Exists(filePath)) return false;
            try {
                string[] lines = File.ReadAllText(filePath, Encoding.ASCII).Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None);
                bool inMeta = false;
                float px = 0f, py = 0f, pz = 0f;
                bool hasX = false, hasY = false, hasZ = false;
                for (int i = 0; i < lines.Length; i++) {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line.StartsWith(";")) continue;
                    if (line.StartsWith("[") && line.EndsWith("]")) {
                        string sec = line.Substring(1, line.Length - 2).Trim();
                        inMeta = (sec == "Meta");
                        if (sec.StartsWith("Contacto_")) contactCount++;
                        continue;
                    }
                    if (!inMeta) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();
                    if (key == "SlotName" && val.Length > 0) slotName = val;
                    else if (key == "SavedMoney") int.TryParse(val, out savedMoney);
                    else if (key == "SavedPosX") hasX = float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out px);
                    else if (key == "SavedPosY") hasY = float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out py);
                    else if (key == "SavedPosZ") hasZ = float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out pz);
                    else if (key == "SavedAt") savedAt = val;
                }
                if (hasX && hasY && hasZ) {
                    savedPos = new Vector3(px, py, pz);
                    hasPos = true;
                }
                return true;
            } catch {
                return false;
            }
        }

        private void TryAutoSelectRosterSlotByFingerprint() {
            if (!enablePersistence || activeGuards.Count > 0) return;
            if (string.IsNullOrEmpty(rosterSlotsDir) || !Directory.Exists(rosterSlotsDir)) return;

            int curMoney = -1;
            Vector3 curPos = Vector3.Zero;
            try {
                curMoney = Player.Money;
                curPos = Player.Character.Position;
            } catch { return; }

            string[] files = null;
            try { files = Directory.GetFiles(rosterSlotsDir, "*.ini"); } catch { return; }
            if (files == null || files.Length == 0) return;

            string bestFile = null;
            string bestSlot = null;
            int bestScore = 0;

            for (int i = 0; i < files.Length; i++) {
                string sName, sAt;
                int sMoney, sContacts;
                Vector3 sPos;
                bool hasPos;
                if (!ReadSlotMetadata(files[i], out sName, out sMoney, out sPos, out hasPos, out sAt, out sContacts)) continue;

                int score = 0;
                if (sMoney >= 0 && sMoney == curMoney) {
                    score += 100;
                }
                if (hasPos) {
                    float d = curPos.DistanceTo(sPos);
                    if (d <= 28.0f) score += 50;
                    else if (d <= 120.0f) score += 20;
                }

                if (score > bestScore) {
                    bestScore = score;
                    bestFile = files[i];
                    bestSlot = sName;
                }
            }

            if (bestFile != null && bestScore >= 50) {
                LoadRosterFromFile(bestFile, bestSlot);
                ShowMessage(L("Agenda cargada (", "Roster loaded (") + bestSlot + "): " + roster.Count + L(" contacto(s).", " contact(s)."), 3000);
            }
        }

        private void BuildAgendaSlotsMenuEntries() {
            AddMenuEntry(L("< Volver a Agenda", "< Back to Roster"), L("Volver a la lista de contactos.", "Return to roster contacts."), true, () => NavigateMenuTo("agenda"));
            AddMenuEntry(L("Ranura activa: ", "Active slot: ") + activeRosterSlot, L("Al guardar partida en GTA IV, el mod guarda automaticamente en el archivo de esa ranura (SGTA4xx).", "When GTA IV saves, the mod automatically saves to that exact save slot file (SGTA4xx)."), false, null, System.Drawing.Color.FromArgb(255, 255, 225, 130));

            List<string> slotFiles = new List<string>();
            try {
                if (!string.IsNullOrEmpty(rosterSlotsDir) && Directory.Exists(rosterSlotsDir)) {
                    string[] found = Directory.GetFiles(rosterSlotsDir, "*.ini");
                    if (found != null) slotFiles.AddRange(found);
                }
            } catch { }

            if (slotFiles.Count == 0) {
                AddMenuEntry(L("(Sin ranuras guardadas aun)", "(No saved slots yet)"), L("Guarda partida en GTA IV (piso franco o autosave) para crear el primer perfil por ranura.", "Save your game in GTA IV (safehouse or autosave) to create your first per-slot roster."), false, null, System.Drawing.Color.FromArgb(255, 190, 190, 190));
                return;
            }

            slotFiles.Sort(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < slotFiles.Count; i++) {
                string fp = slotFiles[i];
                string sName, sAt;
                int sMoney, sContacts;
                Vector3 sPos;
                bool hasPos;
                if (!ReadSlotMetadata(fp, out sName, out sMoney, out sPos, out hasPos, out sAt, out sContacts)) continue;
                string capturedPath = fp;
                string capturedSlot = sName;
                bool isCurrent = string.Equals(activeRosterSlot, sName, StringComparison.OrdinalIgnoreCase);
                string label = sName + " (" + sContacts + L(" cont.)", " cnt.)") + (isCurrent ? " *" : "");
                string info = L("Ranura: ", "Slot: ") + sName
                    + L("\nContactos: ", "\nContacts: ") + sContacts
                    + (sMoney >= 0 ? (L("\nDinero al guardar: $", "\nMoney at save: $") + sMoney) : "")
                    + (!string.IsNullOrEmpty(sAt) ? (L("\nGuardado: ", "\nSaved: ") + sAt) : "")
                    + L("\n\nPulsa Enter para cargar esta agenda.", "\n\nPress Enter to load this slot's roster.");
                AddMenuEntry(label, info, true, () => {
                    if (activeGuards.Count > 0) DismissAllGuards();
                    LoadRosterFromFile(capturedPath, capturedSlot);
                    ShowMessage(L("Agenda cambiada a ranura ", "Switched roster to slot ") + capturedSlot + " (" + roster.Count + ").", 3000);
                    NavigateMenuTo("agenda");
                }, isCurrent ? System.Drawing.Color.FromArgb(255, 140, 255, 165) : System.Drawing.Color.White);
            }
        }

        private void CheckGameSaveAndPersist(double deltaMs) {
            if (!enablePersistence) return;
            if (!saveMonitorInitialized) InitSaveMonitor();

            saveCheckElapsedMs += deltaMs;
            if (saveCheckElapsedMs < 2000.0) return;
            saveCheckElapsedMs = 0.0;

            string latestSlot;
            DateTime latest = GetLatestGameSaveWriteUtc(out latestSlot);
            if (latest == DateTime.MinValue) return;

            if (lastKnownGameSaveWriteUtc == DateTime.MinValue) {
                lastKnownGameSaveWriteUtc = latest;
                return;
            }

            if (latest > lastKnownGameSaveWriteUtc) {
                lastKnownGameSaveWriteUtc = latest;
                try {
                    SyncActiveContacts();
                    if (!string.IsNullOrEmpty(latestSlot)) {
                        activeRosterSlot = latestSlot;
                    }
                    SaveRoster(activeRosterSlot);
                    ShowMessage(L("Agenda guardada en ranura ", "Roster saved to slot ") + activeRosterSlot + ".", 2200);
                } catch {
                }
            }
        }

        private void SaveRoster() {
            SaveRoster(activeRosterSlot);
        }

        private void SaveRoster(string slotName) {
            try {
                int curMoney = -1;
                Vector3 curPos = Vector3.Zero;
                bool hasPos = false;
                try {
                    if (Player.isPlaying && Exists(Player.Character)) {
                        curMoney = Player.Money;
                        curPos = Player.Character.Position;
                        hasPos = true;
                    }
                } catch { }

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("; Agenda persistente de PaidBodyguards (no editar mientras juegas)");
                sb.AppendLine("[Meta]");
                sb.AppendLine("NextId=" + nextContactId);
                sb.AppendLine("SlotName=" + SanitizeValue(string.IsNullOrEmpty(slotName) ? "Default" : slotName));
                if (curMoney >= 0) sb.AppendLine("SavedMoney=" + curMoney);
                if (hasPos) {
                    sb.AppendLine("SavedPosX=" + curPos.X.ToString("0.0", CultureInfo.InvariantCulture));
                    sb.AppendLine("SavedPosY=" + curPos.Y.ToString("0.0", CultureInfo.InvariantCulture));
                    sb.AppendLine("SavedPosZ=" + curPos.Z.ToString("0.0", CultureInfo.InvariantCulture));
                }
                sb.AppendLine("SavedAt=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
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

                string content = sb.ToString();
                // Guardar copia global de respaldo + copia independiente por ranura SGTA4xx.
                File.WriteAllText(rosterPath, content, Encoding.ASCII);
                if (!string.IsNullOrEmpty(slotName) && slotName != "Default" && !string.IsNullOrEmpty(rosterSlotsDir)) {
                    try {
                        if (!Directory.Exists(rosterSlotsDir)) Directory.CreateDirectory(rosterSlotsDir);
                        File.WriteAllText(GetSlotFilePath(slotName), content, Encoding.ASCII);
                    } catch { }
                }
            } catch {
            }
        }

        private void LoadRoster() {
            LoadRosterFromFile(rosterPath, "Default");
        }

        private void LoadRosterFromFile(string path, string slotName) {
            roster.Clear();
            fallenRoster.Clear();
            activeRosterSlot = string.IsNullOrEmpty(slotName) ? "Default" : slotName;
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;

            try {
                string[] lines = File.ReadAllText(path, Encoding.ASCII).Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None);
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

        private static readonly string[] NamesRussianMale = new string[] {
            "Viktor", "Alexei", "Ivan", "Sergei", "Dimitri", "Andrei", "Nikolai", "Pavel",
            "Vasily", "Oleg", "Maxim", "Artem", "Kirill", "Yuri", "Boris", "Piotr",
            "Marek", "Anton", "Vlad", "Roman", "Kamil", "Sasha"
        };
        private static readonly string[] NamesRussianFemale = new string[] {
            "Nadia", "Katya", "Tania", "Irina", "Vera", "Anya", "Daria", "Olga",
            "Svetlana", "Yulia", "Alina", "Mila", "Nina", "Polina", "Zoya"
        };
        private static readonly string[] NamesBalkanMale = new string[] {
            "Bledar", "Dragan", "Zoran", "Stefan", "Filip", "Ilija", "Goran", "Luka",
            "Bogdan", "Milan", "Dardan", "Arben"
        };
        private static readonly string[] NamesItalianMale = new string[] {
            "Vito", "Sal", "Enzo", "Lorenzo", "Fabio", "Matteo", "Gianni", "Rocco",
            "Carmine", "Vinny", "Frankie", "Johnny", "Tommy", "Joey", "Paulie", "Sonny",
            "Marco", "Bruno", "Dante"
        };
        private static readonly string[] NamesJamaicanMale = new string[] {
            "Devon", "Desmond", "Errol", "Winston", "Delroy", "Lloyd", "Cedric", "Neville",
            "Rohan", "Carlton", "Barrington", "Marlon", "Orville", "Donovan"
        };
        private static readonly string[] NamesChineseMale = new string[] {
            "Wei", "Chen", "Ming", "Jun", "Bao", "Hao", "Liang", "Tao",
            "Zhen", "Bo", "Ping", "Feng", "Kai", "Jian"
        };
        private static readonly string[] NamesKoreanMale = new string[] {
            "Min-Jun", "Joon", "Hyun", "Tae", "Sang", "Jin", "Seung", "Dae",
            "Ho-Jin", "Young", "Ji-Hoon", "Dong-Hyun"
        };
        private static readonly string[] NamesLatinoMale = new string[] {
            "Javier", "Rafael", "Hector", "Miguel", "Luis", "Andres", "Gabriel", "Emilio",
            "Esteban", "Raul", "Oscar", "Cesar", "Arturo", "Ruben", "Sergio", "Diego",
            "Mateo", "Carlos", "Rico", "Tomas", "Hugo"
        };
        private static readonly string[] NamesIrishMale = new string[] {
            "Sean", "Liam", "Connor", "Kieran", "Declan", "Brendan", "Ronan", "Shane",
            "Owen", "Nolan", "Patrick", "Seamus"
        };
        private static readonly string[] NamesAfricanAmericanMale = new string[] {
            "Marcus", "Andre", "Darius", "Malik", "Darnell", "Lamar", "DeShawn", "Terrell",
            "Kendrick", "Trayvon", "Jermaine", "Tyrone"
        };
        private static readonly string[] NamesGeneralMale = new string[] {
            "Trevor", "Garrett", "Caleb", "Nathan", "Cole", "Damian", "Eddie", "Ray",
            "Danny", "Mickey", "Leo", "Milo", "Jack", "Ryan", "Kevin", "Scott", "Kyle", "Brad"
        };
        private static readonly string[] NamesGeneralFemale = new string[] {
            "Rachel", "Erin", "Fiona", "Siobhan", "Maeve", "Sarah", "Emily", "Jessica",
            "Lauren", "Ashley", "Hannah", "Claire", "Elena", "Sofia", "Clara", "Valeria"
        };

        private string[] GetNamePoolForSkin(string modelName, Gender gender) {
            string m = (modelName ?? "").ToUpperInvariant();
            if (gender == Gender.Female) {
                if (m.Contains("PEASTEURO")) return NamesRussianFemale;
                return NamesGeneralFemale;
            }
            if (m.Contains("GRUS") || m.Contains("EE_HEAVY")) return NamesRussianMale;
            if (m.Contains("GALB")) return NamesBalkanMale;
            if (m.Contains("GMAF") || m.Contains("FATMOB") || m.Contains("MPMOBBOSS")) return NamesItalianMale;
            if (m.Contains("GJAM")) return NamesJamaicanMale;
            if (m.Contains("GTRI")) return NamesChineseMale;
            if (m.Contains("GKOR")) return NamesKoreanMale;
            if (m.Contains("GLAT")) return NamesLatinoMale;
            if (m.Contains("GIRI")) return NamesIrishMale;
            if (m.Contains("GAFR") || m.Contains("TRAMPBLACK") || m.Contains("LOONYBLACK")) return NamesAfricanAmericanMale;
            return NamesGeneralMale;
        }

        private string GenerateUniqueName(string modelName, Gender gender) {
            string[] pool = GetNamePoolForSkin(modelName, gender);
            List<string> available = new List<string>();
            for (int i = 0; i < pool.Length; i++) {
                if (!IsNameUsed(pool[i])) {
                    available.Add(pool[i]);
                }
            }
            if (available.Count > 0) {
                return available[rng.Next(available.Count)];
            }
            // Fallback al pool general del mismo genero si se agotaron todos los nombres de ese origen.
            string[] fallback = (gender == Gender.Female) ? FemaleNames : MaleNames;
            for (int i = 0; i < fallback.Length; i++) {
                if (!IsNameUsed(fallback[i])) available.Add(fallback[i]);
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
            for (int i = 0; i < fallenRoster.Count; i++) {
                if (string.Equals(fallenRoster[i].Name, name, StringComparison.OrdinalIgnoreCase)) return true;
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
            RestoreGlobalGroupSettingsIfNotHold();
            ShowMessage(g.Contact.Name + " -> " + GetTacticLabel(next) + " (individual)", 2200);
        }

        private void RestoreGlobalGroupSettingsIfNotHold() {
            if (currentTactic == TacticMode.Hold) return;
            try { SetGroupFollowNever(false); } catch { }
            try {
                if (currentTactic == TacticMode.Follow) { Player.Group.SeparationRange = 40.0f; Player.Group.FormationSpacing = 2.0f; }
                else if (currentTactic == TacticMode.Aggressive) { Player.Group.SeparationRange = 65.0f; Player.Group.FormationSpacing = 3.0f; }
                else { Player.Group.SeparationRange = 35.0f; Player.Group.FormationSpacing = 2.0f; }
            } catch { }
        }

        private static float ComputeHeadingFromDelta(float dx, float dy) {
            return (float)(Math.Atan2(-dx, dy) * (180.0 / Math.PI));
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
            if (style == CombatStyleMode.Ranged) return L("A distancia", "Ranged");
            if (style == CombatStyleMode.Melee) return "Melee";
            return L("Ambos", "Both");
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
                        faceAwayHeading = ComputeHeadingFromDelta(away.X, away.Y);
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
                    faceAwayHeading = ComputeHeadingFromDelta(-dx, -dy);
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
                    if (medicAnimSet == null) {
                        medicAnimSet = new AnimationSet(string.IsNullOrEmpty(animMedicSetName) ? "amb@smoking_spliff" : animMedicSetName);
                    }
                    string clip = string.IsNullOrEmpty(animMedicClipName) ? "create_spliff" : animMedicClipName;
                    g.Ped.Task.PlayAnimation(medicAnimSet, clip, 4.0f, AnimationFlags.Unknown05);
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

            string giverSetName = string.IsNullOrEmpty(animGiveSetName) ? "amb@atm" : animGiveSetName;
            string giverClip = string.IsNullOrEmpty(animGiveClipName) ? "m_putwalletaway_pocket" : animGiveClipName;

            try {
                GTA.Native.Function.Call("REQUEST_ANIMS", giverSetName);
            } catch { }

            try {
                if (giveAnimSet == null) giveAnimSet = new AnimationSet(giverSetName);
            } catch {
                giveAnimSet = null;
            }

            try {
                // Guardar brevemente el arma de Niko, orientarlo hacia el guardia y hacer gesto de sacar/entregar del bolsillo.
                Player.Character.Weapons.Select(Weapon.Unarmed);
                try {
                    Vector3 toGuard = g.Ped.Position - Player.Character.Position;
                    if (toGuard.Length() > 0.1f) {
                        Player.Character.Heading = ComputeHeadingFromDelta(toGuard.X, toGuard.Y);
                    }
                } catch { }
                if (giveAnimSet != null) {
                    Player.Character.Task.PlayAnimation(giveAnimSet, giverClip, 4.0f, upperBodyAnimFlags);
                }
            } catch { }

            try {
                // El guardia guarda brevemente su arma, se orienta hacia Niko, bloquea IA de grupo 1.8s y guarda la municion recibida.
                g.Ped.BlockPermanentEvents = true;
                g.Ped.Task.ClearAll();
                g.Ped.Weapons.Select(Weapon.Unarmed);
                try {
                    Vector3 toPlayer = Player.Character.Position - g.Ped.Position;
                    if (toPlayer.Length() > 0.1f) {
                        g.Ped.Heading = ComputeHeadingFromDelta(toPlayer.X, toPlayer.Y);
                    }
                } catch { }
                if (giveAnimSet != null) {
                    g.Ped.Task.PlayAnimation(giveAnimSet, giverClip, 4.0f, upperBodyAnimFlags);
                }
                ammoAnimGuard = g;
                ammoAnimRemainingMs = 1800.0;
            } catch {
                ammoAnimGuard = null;
                ammoAnimRemainingMs = 0.0;
            }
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
            RestoreGlobalGroupSettingsIfNotHold();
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
