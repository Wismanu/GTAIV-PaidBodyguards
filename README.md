# PaidBodyguards v2.6.1 (GTA IV Complete Edition)

Mod avanzado e inmersivo de guardaespaldas de pago, reclutadores, encargos infinitos y garaje personal para **Grand Theft Auto IV Complete Edition (`1.2.0.59`)** usando **ScriptHookDotNet**.  
Soporte **multi-idioma automático 100% bilingüe (Español / Inglés)** según el idioma de tu juego (`GET_CURRENT_LANGUAGE`), configurable en `PaidBodyguards.ini`.

---

## Novedades de v2.6.1

### Entrega de Vehículo Personal a Elección + Diálogos Propios para Motos
- **Selector de entrega (`F10 > Vehiculos > Mis vehiculos personales`)**: al pedir tu coche o tu moto, ahora eliges si quieres que te lo traiga el **Mecánico externo (NPC)** gratis (entrega y se marcha sin ocupar hueco) o **1 a varios compañeros de tu agenda** (selección múltiple hasta el límite de plazas del vehículo y huecos libres del equipo: máx. 2 en moto/coupé, máx. 3 en 4 puertas; prioriza a tu Mecánico al volante y todos se unen al llegar).
- **Frases bilingües separadas para Motos vs. Coches (ES / EN)**: el Mecánico NPC y tus compañeros usan comentarios específicos al entregar o reparar motos (cadena, frenos, neumáticos, motor) y ya no mencionan guantera ni abrir el capó en motos.

### Garaje Doble, Blips y Zonas Calibradas en las 4 Islas
- **Restauración de coche y moto aparcados juntos**: corregida la reaparición al recargar partida cuando aparcas tu moto al lado de tu coche o en plazas de piso franco (radio compacto, detección de hueco adyacente y espera fuera de interiores).
- **Iconos diferenciados en el mapa**: corregido el color de los blips personales — **Coche personal en celeste (`Cyan`)** y **Moto personal en naranja (`Orange`)** — para distinguirlos al instante entre sí y del Pay 'n' Spray.
- **Reclutadores más limpios**: eliminada la etiqueta `[RECLUTADOR]` sobre la cabeza para mostrar solo el nombre limpio (`Hector 'El Jefe'`, etc.).
- **Localizaciones completas de las 4 islas en `PaidBodyguards.ini`**: Broker, Bohan, Algonquin y Alderney con sus 4 Reclutadores, 4 Showrooms 3D, 34 zonas de combate, 28 zonas de entrega y 4 puntos de entrega de vehículos robados.

### Menú de Ajustes Reorganizado + Auditoría de Nativas y Refactor
- **`F10 > Ajustes del mod` categorizado con confirmación doble**: agrupado en **`HUD y Dialogos`**, **`Combate y Escolta IA`** y **`Editor del mapa`**, exigiendo doble `Enter` para mover Reclutadores, fijar el Showroom 3D o sobrescribir zonas de encargos.
- **Corrección de crash en `Formacion equipo`**: eliminada la llamada nativa `SET_GROUP_FORMATION` (que lanzaba `AccessViolationException` en GTA IV `1.2.0.59`) y sustituida por presets seguros de espaciado (`Auto / Cerrada 1.5m / Normal / Abierta 5.0m`).
- **Auditoría completa de nativas y ciclo de vida**: verificadas las 92 nativas GTA IV, corregido el parámetro `float` (`-1.0f`) en `TASK_CAR_DRIVE_TO_COORD`, añadido `Dispose(bool)` para limpieza sin fugas al recargar scripts (`reloadscripts`), refactor de métodos extensos y traducción al inglés de los 150 avisos `ShowMessage` restantes.

---

## Características principales

### Showroom 3D, Garaje Personal (Coche + Moto) y Rol Mecánico
- **Concesionario 3D en tiempo real (`E > Vehiculos`)**: 52 vehículos distribuidos por isla (13 por isla) con ficha técnica real desde `handling.dat`, **12 colores**, **variantes/extras de carrocería** (`Tab / Espacio / NumPad5`) persistentes y **2 slots independientes** (`[VehiculoPersonal]` y `[MotoPersonal]`).
- **Reparaciones inmersivas**: pulsa **`K`** (o `F10 > Vehiculos`) para que tu compañero **Mecánico** repare tu vehículo con animación frente al motor ganando XP/Lealtad, o llama al **Mecánico externo** en furgoneta.

### Reclutadores por isla y Reclutamiento 3D
- **4 Reclutadores en callejones** (Broker, Bohan, Algonquin y Alderney) con escoltas patrullando (`3–12 m`), diálogos y tienda completa (`E`).
- **12 roles**, sub-clasificación por facción (**+90 skins reales de `peds.ide`**, 10 facciones completas para Pandillero) y **variantes de ropa/rostro/accesorios** (`Tab / Espacio / NumPad5`) persistentes en tu partida.
- **Editor in-game del mapa (`F10 > Ajustes del mod > Editor del mapa`)** + **Auto-actualizador desde GitHub (`F10 > Actualizaciones`)** que conserva intactos tu agenda y vehículos personales.

### Encargos y contratos infinitos (6 tipos)
Aceptables desde cualquier Reclutador (**`E > Encargos y contratos`**), escalados por isla con racha (hasta `+40%`) y bonos tácticos:
1. **Entrega de contrabando**
2. **Limpieza de zona rival**
3. **Escolta VIP**
4. **Defender cargamento**
5. **Robo de vehículo**
6. **Intercepción de convoy**

### Sistema completo de escuadrón y persistencia
- **Agendas, Memorial de Caídos y Garaje doble aislados por ranura (`SGTA4xx`)** en `scripts\PaidBodyguards_Slots\SGTA4xx.ini`.
- **Niveles y XP (1–10)**, **Moral y Lealtad (0–100%)**, **HUD configurable (Sobre compañero / Abajo derecha)**, **cobertura táctica**, **+150 diálogos contextuales**, **recolección de armas sin bucles**, **escolta en vehículo robado** y **estabilización con CPR (`J`)**.

---

## Instalación (Recomendada: `.net.dll` precompilado)

1. Instala **ScriptHookDotNet** en tu carpeta principal de GTA IV (`GTAIV\`).
2. Copia **`PaidBodyguards.net.dll`** y **`PaidBodyguards.ini`** dentro de `GTAIV\scripts\`.
   - *Nota: no copies archivos `.cs` sueltos dentro de `GTAIV\scripts\` junto a `PaidBodyguards.net.dll`.*
3. Si ya tenías `v2.4.0`–`v2.6.0`, puedes actualizar directamente desde **`F10 > Actualizaciones`** (conservando tu agenda, coche y moto personales intactos).
4. *(Opcional — Compilar desde el código fuente)*: copia la carpeta `src\` y `build.ps1` en `GTAIV\scripts\` y ejecuta `.\build.ps1` en PowerShell.

---

## Controles principales (configurables en `PaidBodyguards.ini`)

| Tecla | Acción |
|---|---|
| `F10` | Abrir / cerrar menú principal (incluye `Ajustes` y `Actualizaciones`) |
| `E` | Hablar con Reclutador / Entregar paquete o coche / Recoger botín |
| `Izq / Der` (`NumPad4/6`) | Cambiar pintura (Concesionario) o skin (Reclutamiento 3D) en vivo |
| `Tab / Espacio / NumPad5` | Cambiar variante/extras de coche o ropa/rostro de compañero en vivo |
| `K` | Pedir reparación al compañero Mecánico |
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
