# PaidBodyguards v2.5.0 (GTA IV Complete Edition)

Mod avanzado e inmersivo de guardaespaldas de pago para **Grand Theft Auto IV Complete Edition (`1.2.0.59`)** usando **ScriptHookDotNet**.  
Soporte **multi-idioma automático (Español / Inglés)** según el idioma de tu juego (`GET_CURRENT_LANGUAGE`), configurable en `PaidBodyguards.ini`.

---

## Novedades de v2.5.0

### Auditoría 100% Nativas Oficiales de GTA IV y Estabilidad
- **Auditoría completa de nativas (0 nativas de GTA SA / GTA V / ABI rotas)**: reemplazadas las llamadas incompatibles (`IS_LINE_OF_SIGHT_CLEAR`, `PLACE_OBJECT_ON_GROUND_PROPERLY`, `IS_PLAYER_FREE_AIMING`, `GET_ROOM_KEY_FROM_CHAR`) y corregidas 4 firmas `out Pointer` en vehículos (`GET_DRIVER_OF_CAR`, `GET_CHAR_IN_CAR_PASSENGER_SEAT`, `GET_MAXIMUM_NUMBER_OF_PASSENGERS`, `GET_BLIP_COORDS`). Verificadas contra los 2,844 hashes oficiales de GTA IV.
- **Respuesta instantánea del menú y teclas rápidas**: intervalo del script reducido de `250 ms` a `40 ms` (manteniendo la lógica pesada cada `200 ms`), monitor de guardados `SGTA*` movido a segundo plano (`ThreadPool`), render del menú 100% libre de nativas (`menuEntriesSnapshot` + barra cacheada), `World.GetAllObjects()` limitado a cada `2.5 s` y normalización de modificadores en `OnKeyDown`.
- **Reparaciones de Mecánico sin crashes ni desapariciones**: solucionado el CTD en coches de la calle (eliminado `FixTire(CenterLeft/CenterRight)` y el prop sin precarga), corregida la comparación de handles (`IsSameVehicle`) que podía borrar el vehículo personal, posición estrictamente centrada frente al capó abierto y animación oficial de GTA IV (`Vehicle_InspectingBrokenDownVehicle` / `amb@default` `Boot_Default`).

### Combate Táctico Realista, Cobertura, Melee y Recolección
- **4 Tácticas diferenciadas + Cobertura real y agachado**: activadas `SET_CHAR_WILL_USE_COVER`, `SET_CHAR_ALLOWED_TO_DUCK`, `SET_CHAR_PROVIDE_COVERING_FIRE` y `BLOCK_COWERING_IN_COVER` en `Seguir`, `Defender` (sin sacar al guardia de cobertura al recargar) y `Agresivo`, mientras `Pasivo` enfunda el arma y se cubre sin disparar incluso con 2+ estrellas.
- **Combate obligatorio contra policía (2+ estrellas)** en `Seguir`, `Defender` y `Agresivo` + **disciplina anti-atropellos y anti-fuego a civiles desarmados** (`CLEAR_CHAR_LAST_DAMAGE_ENTITY` / `CLEAR_CHAR_LAST_WEAPON_DAMAGE` y disciplina vehicular).
- **Combate cuerpo a cuerpo corregido**: `BlockPermanentEvents = false` en melee, protección frente a borrados de tarea al bajar de coches, recuperación automática si un guardia queda bloqueado en guardia recibiendo golpes y reparto inteligente de objetivos (priorizando al agresor que acaba de golpearlo).
- **Recolección de armas del suelo sin bucles**: animación de agacharse (`SET_CHAR_DUCKING_TIMED`) + recogida, desaparición física del arma (`SET_OBJECT_VISIBLE` + hundido + `Delete()`), propiedad estricta por cadáver (`<= 2.6 m`, 1 cadáver = máximo 1 recogida) y bloqueo inmediato de armas recién vaciadas por guardias propios.

### Conducción, Escolta, Vehículo Personal y Encargos
- **Escolta en coche robado y convoyes mejorados**: teletransporte estrictamente detrás de Niko (nunca delante), seguimiento directo detrás de Niko y convoyes de 3–4 coches de 4 puertas en cadena continua (`TASK_CAR_MISSION_COORS_TARGET`) sin frenarse en semáforos; taxis y entregas orientados siempre hacia Niko y velocidades aumentadas (`22 / 36 / 45 m/s`).
- **Catálogo ampliado a 52 vehículos personales (13 por isla)** con precios progresivos realistas y **restauración automática anti-duplicados** al aparcar junto a pisos francos y recargar partida.
- **Progresión de armas enemigas por isla** en encargos (Broker → Bohan → Algonquin → Alderney) acorde al juego base, daño progresivo en Robo de Vehículo y protección de misiones al morir.
- **Precios de munición 1:1 con las tiendas clandestinas de GTA IV** (`WeaponInfo.xml`: cargadores y precios exactos por arma, cobro proporcional por balas faltantes y desglose por guardia en Suministros).
- **Selector de posición del HUD en `F10 > Ajustes del mod`**: elige entre **`Sobre companero`** (info completa flotante) o **`Abajo derecha`** (fichas apiladas en la esquina inferior derecha y solo el nombre sobre cada compañero).

---

## Características principales

### Vehículo Personal único y Rol Mecánico
- **52 vehículos distribuidos por isla** en los Reclutadores (`E > Vehiculos`) con precios progresivos realistas, selector de **12 colores**, intercambio (*trade-in* 55%) y restauración automática tras guardar junto a pisos francos.
- **Entrega inteligente**: si tienes hueco en el equipo y contactos libres en Agenda, te lo trae un compañero (priorizando al **Mecánico**) que se une al escuadrón; si el equipo está lleno, lo entrega un **Mecánico externo** que se marcha después.
- **Reparaciones inmersivas frente al capó**: pulsa **`K`** (o `F10 > Vehiculos`) para que tu compañero **Mecánico** abra el capó, se coloque centrado delante del motor y repare durante `5.5 s` con la animación oficial de inspección, ganando XP/Lealtad; o llama al **Mecánico externo** (llega en furgoneta con tarifas realistas). Si el vehículo personal se destruye, puedes recuperarlo por un 12% de su valor base.

### Reclutadores por isla y progresión inmersiva
- **4 Reclutadores en callejones** (1 por isla: **Broker**, **Bohan**, **Algonquin** y **Alderney**) con 3 skins únicas por zona, escoltas que patrullan libremente (`3–12 m`) con animaciones ambientales y diálogos al vender.
- **Contratación y compras presenciales (`E`)**: contrata hasta 3 en un mismo taxi, compra tu vehículo personal, armas/munición (precios y cargadores 1:1 con GTA IV), botiquines, kits de reparación o acepta encargos.
- **12 roles con progresión por isla** + **58 skins verificadas** categorizadas por rol y nombres coherentes.
- **Editor in-game de Reclutadores y Zonas de Encargos (`F10 > Ajustes del mod`)** + **Auto-actualizador desde GitHub (`F10 > Actualizaciones`)** que conserva intactos tu agenda y vehículo personal.

### Encargos y contratos infinitos (6 tipos)
Aceptables desde cualquier Reclutador (**`E > Encargos y contratos`**), escalados por isla con progresión de armas enemigas, racha (hasta `+40%`) y bonos tácticos:
1. **Entrega de contrabando**: intercambio animado con el comprador, escoltas reactivos, emboscadas o redadas policiales.
2. **Limpieza de zona rival**: bandos en callejones/patios que patrullan su zona, líder que intenta huir y botín físico (`E`).
3. **Escolta VIP**: traslada a un VIP pasivo que se une temporalmente al grupo y busca cobertura mientras coches rivales te persiguen.
4. **Defender cargamento**: protege una mercancía durante 90 segundos contra 3 oleadas.
5. **Robo de vehículo**: entrega un coche objetivo al receptor del Reclutador (pago proporcional al estado del vehículo).
6. **Intercepción de convoy**: embosca convoyes de 3–4 vehículos de 4 puertas en cadena; al descubrirte el transporte huye mientras la escolta ataca y llegan refuerzos.

### Sistema completo de escuadrón y persistencia
- **Agendas y Vehículo Personal aislados por ranura de guardado (`SGTA4xx`)** en `scripts\PaidBodyguards_Slots\SGTA4xx.ini`.
- **Niveles y XP (1–10)**, **Moral y Lealtad (0–100%)**, **HUD configurable (Sobre compañero / Abajo derecha)**, **+150 diálogos contextuales** (Español / Inglés), **recolección automática de armas del suelo**, **escolta en vehículo robado**, **estabilización con CPR (`J`)** y **Memorial de Caídos**.

---

## Instalación (Recomendada: `.net.dll` precompilado)

1. Instala **ScriptHookDotNet** en tu carpeta principal de GTA IV (`GTAIV\`).
2. Copia **`PaidBodyguards.net.dll`** y **`PaidBodyguards.ini`** dentro de `GTAIV\scripts\`.
   - *Nota: no copies archivos `.cs` sueltos dentro de `GTAIV\scripts\` junto a `PaidBodyguards.net.dll` o ScriptHookDotNet los compilaría en paralelo.*
3. Si ya tenías `v2.4.0`, puedes actualizar directamente desde **`F10 > Actualizaciones`** (conservando tu agenda y vehículo personal intactos).
4. *(Opcional — Compilar desde el código fuente)*: copia la carpeta `src\` y `build.ps1` en `GTAIV\scripts\` y ejecuta `.\build.ps1` en PowerShell para generar `PaidBodyguards.net.dll`.

---

## Controles principales (configurables en `PaidBodyguards.ini`)

| Tecla | Acción |
|---|---|
| `F10` | Abrir / cerrar menú principal (incluye `Ajustes` y `Actualizaciones`) |
| `E` | Hablar con Reclutador / Entregar paquete o coche / Recoger botín |
| `K` | Pedir reparación al compañero Mecánico (capó + animación de motor) |
| `NumPad1` | Llamar contacto de la Agenda (pulsarlo varias veces en 3 s suma hasta 3 en el mismo taxi) |
| `.` (Decimal) | Seleccionar siguiente compañero (en coche muestra etiquetas sobre sus cabezas 3.5 s) |
| `NumPad3` / `/` | Cambiar táctica global / táctica individual (Seguir / Defender / Agresivo / Pasivo) |
| `*` (Multiply) | Cambiar estilo de combate (Ambos / A distancia / Melee) |
| `NumPad6` | Pedir curación a Médico / Élite |
| `J` | Estabilizar compañero caído |
| `NumPad7` | Ceder munición al compañero seleccionado |
| `NumPad8 / 5 / 4 / 2 / +` | Asiento / Poner conductor / Tomar volante / Conducir al waypoint / Velocidad Normal-Rápida |
| `F9` | Mostrar / ocultar HUD de equipo |
| `F8` | Desbugear jugador (emergencia) |
