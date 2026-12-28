# PaidBodyguards v2.4.0 (GTA IV Complete Edition)

Mod avanzado e inmersivo de guardaespaldas de pago para **Grand Theft Auto IV Complete Edition (`1.2.0.59`)** usando **ScriptHookDotNet**.  
Soporte **multi-idioma automático (Español / Inglés)** según el idioma de tu juego (`GET_CURRENT_LANGUAGE`), configurable en `PaidBodyguards.ini`.

---

## Novedades de v2.4.0
- **Sistema de Notificación y Auto-Actualización desde GitHub (`F10 > Actualizaciones`)**:
  - **Comprobación automática en segundo plano (sin lag ni caída de FPS)**: al iniciar GTA IV consulta el último Release publicado en GitHub mediante HTTPS/TLS 1.2 (si estás sin internet falla en silencio y se puede activar/desactivar desde `F10` o `[Actualizaciones] ComprobarActualizaciones` en `PaidBodyguards.ini`).
  - **Aviso en pantalla + menú dedicado**: si existe una versión más nueva, muestra un aviso breve de 6 segundos al iniciar partida y añade un acceso destacado en el menú principal **`F10`** con las novedades del Release.
  - **Auto-actualización segura al cerrar GTA IV**: desde `F10 > Actualizaciones` puedes elegir **"Descargar y aplicar al cerrar GTA IV"** (valida la integridad de `PaidBodyguards.net.dll` y `PaidBodyguards.ini`, crea copias `.prev` y sustituye ambos archivos automáticamente al salir de `GTAIV.exe` para que recibas también nuevas ubicaciones de Reclutadores y zonas de encargos) o **"Abrir página del Release en navegador"**.
  - **Tu progreso se conserva intacto al 100%**: la agenda de compañeros, sus niveles, armas, lealtad, memorial de caídos y tu vehículo personal comprado (`PaidBodyguards_Slots\SGTA4xx.ini` y `PaidBodyguards_Roster.ini`) nunca se tocan al actualizar.
- **Arquitectura modular de 13 archivos (`src/` + `build.ps1`)**: nuevo módulo `PaidBodyguards.Updater.cs` sin dependencias externas.

---

## Características principales

### Vehículo Personal único y Rol Mecánico
- **Catálogo de vehículos por isla** en los Reclutadores (`E > Vehiculos`) con precios reales leídos desde `handling.dat`, selector de **12 colores** e intercambio (*trade-in* 55%) manteniendo 1 único vehículo personal.
- **Entrega inteligente**: si tienes hueco en el equipo y contactos libres en Agenda, te lo trae un compañero (priorizando al **Mecánico**) que se une al escuadrón; si el equipo está lleno, lo entrega un **Mecánico externo** que se marcha después.
- **Reparaciones inmersivas con capó y llave inglesa (`AMB_SPANNER`)**: pulsa **`K`** (o `F10 > Vehiculos`) para que tu compañero **Mecánico** abra el capó, repare el motor durante `5.5 s`, gane XP/Lealtad y consuma un kit; o llama al **Mecánico externo** (llega en furgoneta y cobra tarifas realistas según `handling.dat` y el daño real). Si el vehículo personal se destruye, puedes recuperarlo por un 12% de su valor base.

### Reclutadores por isla y progresión inmersiva
- **4 Reclutadores en callejones** (1 por isla: **Broker**, **Bohan**, **Algonquin** y **Alderney**) con 3 skins únicas por zona (cero clones), escoltas que patrullan libremente (`3–12 m`) con animaciones ambientales, icono en el mapa por isla y diálogos al vender.
- **Contratación y compras 100% presenciales**: acércate a un Reclutador y pulsa **`E`** para contratar personal (carrito hasta 3 en un mismo taxi), comprar tu vehículo personal, armas/munición/botiquines/kits de reparación o aceptar encargos.
- **12 roles con progresión por isla**, desde **Vagabundo** (`$100`) y **Mecánico** hasta **Pesado**, **Francotirador** y **Élite**.
- **Selector dedicado de skins (58 modelos verificados)** categorizados estrictamente por rol + nombres únicos coherentes por origen/skin.
- **Precios de armas y munición 1:1 con GTA IV** + menú de suministros por compañero.
- **Editor in-game de Reclutadores y Zonas de Encargos (`F10 > Ajustes del mod`)**: mueve Reclutadores o gestiona `[ZonasCombate]`, `[ZonasEntregas]` y `[EntregaRoboVehiculo]` (ver coordenadas, añadir tu posición, mover, GPS, teletransporte y borrar) con validación anti-agua.

### Encargos y contratos infinitos (6 tipos)
Aceptables desde cualquier Reclutador (**`E > Encargos y contratos`**), escalados por isla con racha (hasta `+40%`), bonos tácticos, spawneo seguro en callejones (alineación paralela de vehículos/cobertura y patrulla de banda en radio limitado `2–8.5 m`) y persecuciones enemigas estilo GTA IV base:
1. **Entrega de contrabando**: intercambio animado con el comprador, escoltas reactivos, posibles emboscadas o redadas policiales.
2. **Limpieza de zona rival**: bandos en callejones, muelles y patios que patrullan su zona, coberturas seguras, líder que intenta huir y botín físico (`E`).
3. **Escolta VIP**: traslada a un VIP mientras coches rivales te persiguen (ideal para drive-by).
4. **Defender cargamento**: protege una mercancía durante 90 segundos contra 3 oleadas (ideal para táctica **Defender / HOLD**).
5. **Robo de vehículo**: localiza y entrega un vehículo objetivo al receptor del Reclutador (que se lo lleva conduciendo) lidiando con alarma policial o persecución rival.
6. **Intercepción de convoy**: embosca una furgoneta o blindado Stockade; al descubrirte, el transporte huye mientras la escolta rompe formación para atacarte y llegan refuerzos.

### Sistema completo de escuadrón y persistencia
- **Agendas y Vehículo Personal con aislamiento estricto por ranura de guardado (`SGTA4xx`)** en `scripts\PaidBodyguards_Slots\SGTA4xx.ini` (partidas antiguas/nuevas sin uso previo arrancan limpias) y selector manual en `F10 > Agenda > Ranura de guardado`.
- **Niveles y XP (1–10)** (*Novato / Veterano / Experto / Leyenda*) con mejoras de vida, precisión, chaleco y descuento de sueldo al nivel 5.
- **Moral y Lealtad (0–100%)** persistente con bono de precisión, quejas, penalización por fuego amigo y deserción.
- **HUD flotante sin parpadeo** encima de cada compañero (ocultación automática al apuntar desde coche + fijado sobre cabezas al seleccionar con `.`) + **+150 diálogos contextuales** en Español e Inglés.
- **Recolección automática de armas del suelo**, **escolta en vehículo robado (`/CAR`, reagrupe `140 m`)**, **estilos de combate** (`*`), **velocidad de conducción** (`+`), **cesión de munición** (`NumPad7`), **estabilización con CPR** (`J`) y **Memorial de Caídos**.

---

## Instalación (Recomendada: `.net.dll` precompilado)

1. Instala **ScriptHookDotNet** en tu carpeta principal de GTA IV (`GTAIV\`).
2. Copia **`PaidBodyguards.net.dll`** y **`PaidBodyguards.ini`** dentro de `GTAIV\scripts\`.
   - *Nota: no copies archivos `.cs` sueltos dentro de `GTAIV\scripts\` junto a `PaidBodyguards.net.dll` o ScriptHookDotNet los compilaría en paralelo.*
3. A partir de esta versión (`v2.4.0`), el mod te avisará automáticamente de futuras versiones y te permitirá actualizarlas desde **`F10 > Actualizaciones`**.
4. *(Opcional — Compilar desde el código fuente)*: copia la carpeta `src\` y `build.ps1` en `GTAIV\scripts\` y ejecuta `.\build.ps1` en PowerShell para generar `PaidBodyguards.net.dll`.

---

## Controles principales (configurables en `PaidBodyguards.ini`)

| Tecla | Acción |
|---|---|
| `F10` | Abrir / cerrar menú principal (incluye `Actualizaciones`) |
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
