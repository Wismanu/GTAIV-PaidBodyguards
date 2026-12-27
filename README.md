# PaidBodyguards v2.3.0 (GTA IV Complete Edition)

Mod avanzado e inmersivo de guardaespaldas de pago para **Grand Theft Auto IV Complete Edition (`1.2.0.59`)** usando **ScriptHookDotNet**.  
Soporte **multi-idioma automático (Español / Inglés)** según el idioma de tu juego (`GET_CURRENT_LANGUAGE`), configurable en `PaidBodyguards.ini`.

---

## Novedades de v2.3.0
- **Sistema de Vehículo Personal único + Rol Mecánico**:
  - **Catálogo de vehículos por isla** en los Reclutadores (`E > Vehiculos`) con precios reales leídos desde `handling.dat`, selector de **12 colores** e intercambio (*trade-in* 55%) manteniendo 1 único vehículo personal.
  - **Entrega inteligente**: si tienes hueco en el equipo y contactos libres en Agenda, te lo trae un compañero (priorizando al **Mecánico**) que se une al escuadrón; si el equipo está lleno, lo entrega un **Mecánico externo** que se marcha después.
  - **Reparaciones inmersivas con capó y llave inglesa (`AMB_SPANNER`)**: pulsa **`K`** (o `F10 > Vehiculos`) para que tu compañero **Mecánico** abra el capó, repare el motor durante `5.5 s`, gane XP/Lealtad y consuma un kit; o llama al **Mecánico externo** (llega en furgoneta y cobra tarifas realistas según `handling.dat` y el daño real). Si el vehículo personal se destruye, puedes recuperarlo por un 12% de su valor base.
- **Aislamiento estricto por ranura de guardado (`SGTA4xx`)**:
  - Eliminada la fuga de agendas entre partidas: huella estricta por dinero + ranura para que partidas antiguas o nuevas sin uso previo del mod arranquen limpias, detección de carga desde el menú de pausa, guardado por slot de `[VehiculoPersonal]`/`RepairKits` y botón manual *"Vaciar agenda actual"*.
- **Rediseño de Reclutadores por isla**:
  - 3 skins únicas y coherentes por isla (Broker, Bohan con *Hector 'El Jefe'*, Algonquin y Alderney — cero clones), progresión de roles balanceada y patrulla libre de escoltas (`3–12 m`, animaciones dinámicas).
- **Editor in-game de Zonas de Encargos + Receptor en Robo de Vehículo + Spawneo seguro en callejones**:
  - Nuevo editor en `F10 > Ajustes del mod > Editor de zonas de encargos` para ver coordenadas, añadir tu posición actual, mover, marcar GPS, teletransportarte y borrar puntos en **`[ZonasCombate]`**, **`[ZonasEntregas]`** y **`[EntregaRoboVehiculo]`** (con validación anti-agua).
  - **Receptor en Robo de Vehículo**: espera en el punto marcado junto al Reclutador, recibe el coche y se lo lleva conduciendo por Liberty City.
  - **Spawneo sin bugs en callejones**: respeto exacto a tus coordenadas guardadas, vehículos y cobertura con comprobación geométrica de paredes/orientación paralela al callejón, y enemigos que nacen en el punto seguro y se dispersan caminando en radio limitado (`2–8.5 m`) con animaciones naturales.
- **Persecuciones estilo GTA IV base y Convoy dinámico**:
  - Los vehículos perseguidores enemigos (4 puertas, drive-by de pasajeros, rubber-banding y recolocación anti-atasco detrás de Niko) ahora te persiguen con la misma intensidad que en el juego base.
  - **Intercepción de convoy renovada**: el objetivo es eliminar a todos los ocupantes; al descubrirte, el camión/furgoneta **huye a toda velocidad** mientras el coche escolta rompe formación para atacarte y llegan **1–2 oleadas de refuerzos**.
- **Convoy de escolta compacto y mejoras de HUD/UX**:
  - Reagrupe vehicular de compañeros ajustado a **`140 m`** con catch-up más ágil.
  - El HUD de compañeros se oculta automáticamente al apuntar/disparar desde un vehículo; al pulsar `.` dentro de un coche, sus etiquetas se fijan temporalmente sobre sus cabezas en tiempo real (`3.5 s`); y la animación de ceder munición (`NumPad7`) es exclusiva del compañero seleccionado.
- **Arquitectura modular de 12 archivos (`src/` + `build.ps1`)**:
  - Nuevo módulo `PaidBodyguards.PersonalVehicle.cs` y `PaidBodyguards.ContractSpots.cs`, limpieza completa de código muerto y descomposición de métodos extensos.

---

## Características principales

### Reclutadores por isla y progresión inmersiva
- **4 Reclutadores en callejones** (1 por isla: **Broker**, **Bohan**, **Algonquin** y **Alderney**) con 3 skins distintas por zona, escoltas que patrullan libremente y ejecutan animaciones, icono en el mapa por isla y diálogos al vender.
- **Contratación y compras 100% presenciales**: acércate a un Reclutador y pulsa **`E`** para contratar personal (carrito hasta 3 en un mismo taxi), comprar tu vehículo personal, armas/munición/botiquines/kits de reparación o aceptar encargos.
- **12 roles con progresión por isla**, desde **Vagabundo** (`$100`) y **Mecánico** hasta **Pesado**, **Francotirador** y **Élite**.
- **Selector dedicado de skins (58 modelos verificados)** categorizados estrictamente por rol + nombres únicos coherentes por origen/skin.
- **Precios de armas y munición 1:1 con GTA IV** + menú de suministros por compañero.
- **Mover Reclutadores y Zonas de Encargos desde el juego**: todo se guarda en `PaidBodyguards.ini` sin perder tus comentarios.

### Encargos y contratos infinitos (6 tipos)
Aceptables desde cualquier Reclutador (**`E > Encargos y contratos`**), escalados por isla con racha (hasta `+40%`) y bonos tácticos:
1. **Entrega de contrabando**: intercambio animado con el comprador, escoltas reactivos, posibles emboscadas o redadas policiales.
2. **Limpieza de zona rival**: bandos en callejones, muelles y patios que patrullan su zona, coberturas seguras, líder que intenta huir y botín físico (`E`).
3. **Escolta VIP**: traslada a un VIP mientras coches rivales te persiguen (ideal para drive-by).
4. **Defender cargamento**: protege una mercancía durante 90 segundos contra 3 oleadas (ideal para táctica **Defender / HOLD**).
5. **Robo de vehículo**: localiza y entrega un vehículo objetivo al receptor del Reclutador lidiando con alarma policial o persecución rival.
6. **Intercepción de convoy**: embosca una furgoneta o blindado Stockade con escolta armada que te ataca mientras el transporte huye y pide refuerzos.

### Sistema completo de escuadrón y persistencia
- **Agendas y Vehículo Personal independientes por ranura de guardado (`SGTA4xx`)** en `scripts\PaidBodyguards_Slots\SGTA4xx.ini` con aislamiento estricto y selector manual en `F10 > Agenda > Ranura de guardado`.
- **Niveles y XP (1–10)** (*Novato / Veterano / Experto / Leyenda*) con mejoras de vida, precisión, chaleco y descuento de sueldo al nivel 5.
- **Moral y Lealtad (0–100%)** persistente con bono de precisión, quejas, penalización por fuego amigo y deserción.
- **HUD flotante sin parpadeo** encima de cada compañero (ocultación automática al apuntar desde coche + fijado sobre cabezas al seleccionar con `.`) + **+150 diálogos contextuales** en Español e Inglés.
- **Recolección automática de armas del suelo**, **escolta en vehículo robado (`/CAR`)**, **estilos de combate** (`*`), **velocidad de conducción** (`+`), **cesión de munición** (`NumPad7`), **estabilización con CPR** (`J`) y **Memorial de Caídos**.

---

## Instalación (Recomendada: `.net.dll` precompilado)

1. Instala **ScriptHookDotNet** en tu carpeta principal de GTA IV (`GTAIV\`).
2. Copia **`PaidBodyguards.net.dll`** y **`PaidBodyguards.ini`** dentro de `GTAIV\scripts\`.
   - *Nota: no copies archivos `.cs` sueltos dentro de `GTAIV\scripts\` junto a `PaidBodyguards.net.dll` o ScriptHookDotNet los compilaría en paralelo.*
3. *(Opcional — Compilar desde el código fuente)*: copia la carpeta `src\` y `build.ps1` en `GTAIV\scripts\` y ejecuta `.\build.ps1` en PowerShell para generar `PaidBodyguards.net.dll`.

---

## Controles principales (configurables en `PaidBodyguards.ini`)

| Tecla | Acción |
|---|---|
| `F10` | Abrir / cerrar menú principal |
| `E` | Hablar con Reclutador / Entregar paquete o coche / Recoger botín |
| `K` | Pedir reparación al compañero Mecánico (animación de capó y motor) |
| `NumPad1` | Llamar contacto de la Agenda (pulsarlo varias veces en 3 s suma hasta 3 en el mismo taxi) |
| `.` (Decimal) | Seleccionar siguiente compañero (en coche muestra etiquetas sobre sus cabezas 3.5 s) |
| `NumPad3` / `/` | Cambiar táctica global / táctica individual (Seguir / Defender / Agresivo / Pasivo) |
| `*` (Multiply) | Cambiar estilo de combate (Ambos / A distancia / Melee) |
| `NumPad6` | Pedir curación a Médico / Élite |
| `J` | Estabilizar compañero caído |
| `NumPad7` | Ceder munición al compañero seleccionado (con animación exclusiva) |
| `NumPad8 / 5 / 4 / 2 / +` | Asiento / Poner conductor / Tomar volante / Conducir al waypoint / Velocidad Normal-Rápida |
| `F9` | Mostrar / ocultar HUD flotante |
| `F8` | Desbugear jugador (emergencia) |
