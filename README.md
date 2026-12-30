# PaidBodyguards v2.6.0 (GTA IV Complete Edition)

Mod avanzado e inmersivo de guardaespaldas de pago, reclutadores, encargos infinitos y garaje personal para **Grand Theft Auto IV Complete Edition (`1.2.0.59`)** usando **ScriptHookDotNet**.  
Soporte **multi-idioma automático (Español / Inglés)** según el idioma de tu juego (`GET_CURRENT_LANGUAGE`), configurable en `PaidBodyguards.ini`.

---

## Novedades de v2.6.0

### Showroom 3D en Vivo de Vehículos y Compañeros (0 KB extra)
- **Concesionario 3D en tiempo real (`E > Vehiculos`)**: al recorrer el catálogo verás el coche o moto real de GTA IV girando en 3D con pintura en vivo (`Izq / Der`), ficha técnica coloreada con estadísticas reales de `handling.dat` (`Vel. max`, `Traccion`, `Peso`, `Marchas` y barras coloreadas de `Aceleracion`, `Manejo` y `Frenos`) y **selector de variantes/extras de carrocería** (`Tab / Espacio / NumPad5`, ej. supercargador del Imponte Dukes, alerones, techos o alforjas) con guardado permanente en tu partida.
- **Reclutamiento 3D por facciones y variantes (`E > Contratar personal`)**: previsualiza al compañero en 3D con su arma principal y casco girando bajo su ficha coloreada de combate (`Salud`, `Chaleco`, `Precision`, sueldo y kits).
- **Sub-clasificación de skins por facción/categoría (+90 skins reales de `peds.ide`)**: `Pandillero` ahora agrupa **10 facciones completas (44 skins reales)** — *Albaneses, Mafia Rusa, Jamaicanos, Moteros Lost / AoD, Irlandeses, Latinos (Spanish Lords), Hustlers, Triada, Mafia Italiana y Coreanos* — junto con categorías en `Civil`, `Francotirador` y `Elite`.
- **Variantes de ropa, rostro y accesorios (`Tab / Espacio / NumPad5`) con persistencia**: alterna hasta 8 estilos reales por skin en vivo; la apariencia exacta elegida (`AppearanceData`) se conserva al llegar en taxi, al entregar tu vehículo y al recargar tu partida.
- **Punto de Showroom 3D personalizable por isla**: elige el lugar y ángulo exacto desde `F10 > Ajustes del mod > Fijar showroom 3D aqui (<Isla>)` (se guarda en `[ShowroomVehiculos]` de `PaidBodyguards.ini`).
- **Streaming 100% asíncrono sin congelaciones**: carga de modelos por `REQUEST_MODEL` / `HAS_MODEL_LOADED` con liberación inmediata (`MARK_MODEL_AS_NO_LONGER_NEEDED`), pausa de escaneos pesados mientras el menú está abierto y eliminación de reconstrucciones redundantes.

### Garaje Personal Doble (1 Coche + 1 Moto) y Entrega por Mecánico NPC
- **Dos slots personales independientes (`[VehiculoPersonal]` y `[MotoPersonal]`)**: ahora puedes poseer **1 coche y 1 moto personal a la vez** sin que uno reemplace al otro; cada uno conserva su propio icono en el mapa, pintura, extras, estado de motor y últimas coordenadas de aparcado tras recargar partida (con migración automática de partidas anteriores).
- **Entrega de compras nuevas por Mecánico NPC con frase flotante**: al comprar un vehículo nuevo, siempre lo entrega el **Mecánico NPC del concesionario**, suelta una frase flotante con voz ambiental al bajar y se marcha a pie. Al pedir entregas posteriores desde `F10 > Vehiculos > Mis vehiculos personales`, sigue trayéndolo un compañero libre (que se une al equipo) o el Mecánico externo si el equipo está lleno.

### Rediseño Unificado de Todo el Menú `F10`
- **Estilo visual unificado en todas las vistas**: encabezados dorados, barra de ayuda celeste, contorno negro (`FontEffect.Edge`, cero parpadeo), resaltado dorado de selección, interruptores `ON/OFF` y tácticas coloreadas, y panel derecho estructurado `Clave: Valor` con colores semánticos y pie de acción consistente.

---

## Características principales

### Garaje Personal (Coche + Moto) y Rol Mecánico
- **52 vehículos distribuidos por isla (13 por isla)** en los Reclutadores (`E > Vehiculos`) con precios progresivos realistas, vista previa 3D, **12 colores**, **variantes/extras persistentes**, intercambio (*trade-in* 55% por slot) y restauración automática anti-duplicados junto a pisos francos.
- **Reparaciones inmersivas frente al capó**: pulsa **`K`** (o `F10 > Vehiculos`) para que tu compañero **Mecánico** abra el capó, se coloque centrado delante del motor y repare durante `5.5 s` con la animación oficial de GTA IV, ganando XP/Lealtad; o llama al **Mecánico externo** en furgoneta. Si un vehículo personal se destruye, puedes recuperarlo por un 12% de su valor base.

### Reclutadores por isla y progresión inmersiva
- **4 Reclutadores en callejones** (1 por isla: **Broker**, **Bohan**, **Algonquin** y **Alderney**) con escoltas patrullando libremente (`3–12 m`), diálogos y tienda completa (`E`).
- **12 roles con progresión por isla**, sub-categorías por facción, **+90 skins verificadas** de `peds.ide` con variantes de ropa/rostro guardadas y precios/cargadores de munición 1:1 con las tiendas de armas de GTA IV (`WeaponInfo.xml`).
- **Editor in-game de Reclutadores, Showroom 3D y Zonas de Encargos (`F10 > Ajustes del mod`)** + **Auto-actualizador desde GitHub (`F10 > Actualizaciones`)** que conserva intactos tu agenda y vehículos personales.

### Encargos y contratos infinitos (6 tipos)
Aceptables desde cualquier Reclutador (**`E > Encargos y contratos`**), escalados por isla con progresión de armas enemigas, racha (hasta `+40%`) y bonos tácticos:
1. **Entrega de contrabando**: intercambio animado con el comprador, escoltas reactivos, emboscadas o redadas policiales.
2. **Limpieza de zona rival**: bandos en callejones/patios que patrullan su zona, líder que intenta huir y botín físico (`E`).
3. **Escolta VIP**: traslada a un VIP pasivo que se une temporalmente al grupo y busca cobertura mientras coches rivales te persiguen.
4. **Defender cargamento**: protege una mercancía durante 90 segundos contra 3 oleadas.
5. **Robo de vehículo**: entrega un coche objetivo al receptor del Reclutador (pago proporcional al estado del vehículo).
6. **Intercepción de convoy**: embosca convoyes de 3–4 vehículos de 4 puertas en cadena; al descubrirte el transporte huye mientras la escolta ataca y llegan refuerzos.

### Sistema completo de escuadrón y persistencia
- **Agendas, Memorial de Caídos y Garaje doble aislados por ranura de guardado (`SGTA4xx`)** en `scripts\PaidBodyguards_Slots\SGTA4xx.ini`.
- **Niveles y XP (1–10)**, **Moral y Lealtad (0–100%)**, **HUD configurable (Sobre compañero / Abajo derecha)**, **cobertura táctica y agachado**, **+150 diálogos contextuales**, **recolección automática de armas sin bucles**, **escolta en vehículo robado** y **estabilización con CPR (`J`)**.

---

## Instalación (Recomendada: `.net.dll` precompilado)

1. Instala **ScriptHookDotNet** en tu carpeta principal de GTA IV (`GTAIV\`).
2. Copia **`PaidBodyguards.net.dll`** y **`PaidBodyguards.ini`** dentro de `GTAIV\scripts\`.
   - *Nota: no copies archivos `.cs` sueltos dentro de `GTAIV\scripts\` junto a `PaidBodyguards.net.dll` o ScriptHookDotNet los compilaría en paralelo.*
3. Si ya tenías `v2.4.0` o `v2.5.0`, puedes actualizar directamente desde **`F10 > Actualizaciones`** (conservando tu agenda, coche y moto personales intactos).
4. *(Opcional — Compilar desde el código fuente)*: copia la carpeta `src\` y `build.ps1` en `GTAIV\scripts\` y ejecuta `.\build.ps1` en PowerShell para generar `PaidBodyguards.net.dll`.

---

## Controles principales (configurables en `PaidBodyguards.ini`)

| Tecla | Acción |
|---|---|
| `F10` | Abrir / cerrar menú principal (incluye `Ajustes` y `Actualizaciones`) |
| `E` | Hablar con Reclutador / Entregar paquete o coche / Recoger botín |
| `Izq / Der` (`NumPad4/6`) | Cambiar pintura (Concesionario) o skin (Reclutamiento 3D) en vivo |
| `Tab / Espacio / NumPad5` | Cambiar variante/extras de coche o ropa/rostro de compañero en vivo |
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
