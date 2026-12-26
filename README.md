# PaidBodyguards v2.2.0 (GTA IV Complete Edition)

Mod avanzado e inmersivo de guardaespaldas de pago para **Grand Theft Auto IV Complete Edition (`1.2.0.59`)** usando **ScriptHookDotNet**.  
Soporte **multi-idioma automático (Español / Inglés)** según el idioma de tu juego (`GET_CURRENT_LANGUAGE`), configurable en `PaidBodyguards.ini`.

---

## Novedades de v2.2.0
- **Escolta en vehículo robado (estilo GTA IV base)**: si arrancas en coche/moto y algún compañero no alcanza a subir o no cabe, busca un vehículo cercano y te escolta detrás en convoy (con etiqueta `/CAR` en el HUD y soporte para que varios rezagados compartan el coche de escolta).
- **Conducción inteligente a waypoint + reagrupe ampliado**: control adaptativo de velocidad en curvas, tráfico y llegada al destino (sin estrellarse en modo rápido), rango de auto-reagrupe ampliado (`260 m` a pie / `380 m` en escolta) y protección contra apilamiento de guardias al guardar partida en piso franco.
- **2 nuevos encargos infinitos + rachas y bonos tácticos**:
  - **Robo de vehículo** (modelos de lujo por isla, posible alarma policial o persecución rival y pago según el estado del coche).
  - **Intercepción de convoy** (furgoneta o blindado Stockade con escolta armada y saqueo trasero con `E`).
  - **Racha persistente por partida (`SGTA4xx`)** hasta `+40%` y **bonos tácticos** (`+20%`/`+25%` por vehículo intacto, cero bajas o limpieza rápida).
- **Taxis compartidos (hasta 3 compañeros en 1 taxi)**: selección múltiple y *"Llamar equipo disponible"* en `F10 > Agenda`, loteo rápido al pulsar `NumPad1` varias veces y carrito de contratación en el Reclutador para que todo el pedido llegue junto en el mismo taxi.
- **Reclutadores mejorados**: escoltas con patrulla real y animaciones ambientales, icono en el mapa filtrado por isla (estilo piso franco) y nombres limpios.
- **Recolección automática de armas del suelo + Munición x2 + Modo `A distancia` estricto**:
  - Capacidad máxima de munición duplicada por familia de arma.
  - Los guardias sin munición o solo-melee (como Vagabundos con bate) detectan armas de fuego tiradas en el suelo (`w_glock`..`w_psg1` y cadáveres), corren a recogerlas sin ser interrumpidos, las equipan al instante y las conservan en su arsenal/agenda.
  - En estilo **`A distancia`**, los guardias sin arma de fuego guardan el bate y se resguardan junto a Niko hasta recoger un arma del suelo en lugar de cargar cuerpo a cuerpo.
  - Corregido el falso aviso de *"Disciplina de fuego: guardias en espera"* en medio de tiroteos activos.
- **Arquitectura modular (`src/` + `build.ps1`)**: código fuente refactorizado en 10 módulos `partial class` dentro de `src/` con compilación en un comando (`.\build.ps1`) hacia un único `PaidBodyguards.net.dll`.

---

## Características principales

### Reclutadores por isla y progresión inmersiva
- **4 Reclutadores en callejones** (1 por isla: **Broker**, **Bohan**, **Algonquin** y **Alderney**) con escoltas que patrullan y ejecutan animaciones, icono en el mapa por isla y diálogos al vender.
- **Contratación y compras 100% presenciales**: acércate a un Reclutador y pulsa **`E`** para contratar personal (carrito hasta 3 en un mismo taxi), comprar armas/munición/botiquines o aceptar encargos.
- **11 roles con progresión por isla**, desde **Vagabundo** (`$100`) hasta **Pesado**, **Francotirador** y **Elite**.
- **Selector dedicado de skins (54 modelos verificados)** categorizados estrictamente por rol + nombres únicos coherentes por origen/skin.
- **Precios de armas y munición 1:1 con GTA IV** + menú de suministros por compañero.
- **Mover Reclutadores desde el juego**: `F10 > Ajustes del mod > Mover Reclutador cercano aqui` guarda la posición exacta en `[Reclutadores]` del INI.

### Encargos y contratos infinitos (6 tipos)
Aceptables desde cualquier Reclutador (**`E > Encargos y contratos`**), escalados por isla con racha y bonos tácticos:
1. **Entrega de contrabando**: intercambio animado con el comprador, escoltas reactivos, posibles emboscadas o redadas policiales.
2. **Limpieza de zona rival**: bandos en callejones, muelles y patios con coberturas, escena natural, líder que intenta huir y botín físico (`E`).
3. **Escolta VIP**: traslada a un VIP mientras coches rivales te persiguen (ideal para drive-by).
4. **Defender cargamento**: protege una mercancía durante 90 segundos contra 3 oleadas (ideal para táctica **Defender / HOLD**).
5. **Robo de vehículo**: localiza y entrega un vehículo objetivo lidiando con alarma policial o persecución rival.
6. **Intercepción de convoy**: detén un convoy blindado/furgoneta con escoltas armados y saquea la carga trasera (`E`).

### Sistema completo de escuadrón y persistencia
- **Agendas independientes por ranura de guardado (`SGTA4xx`)** en `scripts\PaidBodyguards_Slots\SGTA4xx.ini` con detección automática y selector manual en `F10 > Agenda > Ranura de guardado`.
- **Niveles y XP (1–10)** (*Novato / Veterano / Experto / Leyenda*) con mejoras de vida, precisión, chaleco y descuento de sueldo al nivel 5.
- **Moral y Lealtad (0–100%)** persistente con bono de precisión, quejas, penalización por fuego amigo y deserción.
- **HUD flotante sin parpadeo** encima de cada compañero (compacto y con anti-solapamiento en vehículos) + **+150 diálogos contextuales** en Español e Inglés.
- **Estilos de combate** (`*`: Ambos / A distancia / Melee), **velocidad de conducción** (`+`: Normal / Rápida), **animaciones en Defender**, **cesión de munición** (`NumPad7`), **estabilización con CPR** (`J`) y **Memorial de Caídos**.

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
| `E` | Hablar con Reclutador / Entregar paquete / Recoger botín |
| `NumPad1` | Llamar contacto de la Agenda (pulsarlo varias veces en 3 s suma hasta 3 en el mismo taxi) |
| `.` (Decimal) | Seleccionar siguiente compañero |
| `NumPad3` / `/` | Cambiar táctica global / táctica individual (Seguir / Defender / Agresivo / Pasivo) |
| `*` (Multiply) | Cambiar estilo de combate (Ambos / A distancia / Melee) |
| `NumPad6` | Pedir curación a Médico / Elite |
| `J` | Estabilizar compañero caído |
| `NumPad7` | Ceder munición al compañero seleccionado (con animación) |
| `NumPad8 / 5 / 4 / 2 / +` | Asiento / Poner conductor / Tomar volante / Conducir al waypoint / Velocidad Normal-Rápida |
| `F9` | Mostrar / ocultar HUD flotante |
| `F8` | Desbugear jugador (emergencia) |
