# PaidBodyguards v2.1.0 (GTA IV Complete Edition)

Mod avanzado e inmersivo de guardaespaldas de pago para **Grand Theft Auto IV Complete Edition (`1.2.0.59`)** usando **ScriptHookDotNet**.  
Soporte **multi-idioma automático (Español / Inglés)** según el idioma de tu juego (`GET_CURRENT_LANGUAGE`), configurable en `PaidBodyguards.ini`.

---

## Novedades de v2.1.0
- **Agendas independientes por ranura de guardado (`SGTA4xx`)**: cada ranura de GTA IV guarda su propia agenda y memorial de caídos en `scripts\PaidBodyguards_Slots\SGTA4xx.ini`. Al cargar una partida anterior, el mod detecta automáticamente la ranura correspondiente por huella de partida (dinero y ubicación), además de incluir un selector manual en **`F10 > Agenda > Ranura de guardado`**.
- **Nombres coherentes por origen/skin**: al contratar, los nombres se asignan según el origen del modelo elegido (ruso/este-europeo, balcánico, italiano, jamaicano, chino/tríada, coreano, latino, irlandés, afroamericano y general de Liberty City), evitando duplicados en tu agenda y memorial.

---

## Características principales

### Reclutadores por isla y progresión inmersiva
- **4 Reclutadores en callejones** (1 por isla: **Broker**, **Bohan**, **Algonquin** y **Alderney**) con escoltas armados, icono de persona por proximidad en el mapa (`<= 320m`) y diálogos al vender.
- **Contratación y compras 100% presenciales**: acércate a un Reclutador y pulsa **`E`** para contratar personal, comprar armas/munición/botiquines o aceptar encargos.
- **11 roles con progresión por isla**, incluyendo **Vagabundo** (`$100`), hasta **Pesado**, **Francotirador** y **Elite**.
- **Selector dedicado de skins (54 modelos verificados)** categorizados estrictamente por rol + nombres únicos por origen.
- **Llegada realista en taxi**: al contratar en un Reclutador (que hace la llamada por teléfono) o al llamar a un contacto desde tu Agenda (`NumPad1`), tu compañero llega como pasajero en un taxi amarillo a la avenida más cercana.
- **Precios de armas y munición 1:1 con GTA IV** + menú de suministros por compañero.
- **Mover Reclutadores desde el juego**: `F10 > Ajustes del mod > Mover Reclutador cercano aqui` guarda la posición exacta en `[Reclutadores]` del INI.

### Encargos y contratos infinitos (estilo Little Jacob / Vigilante)
Aceptables desde cualquier Reclutador (**`E > Encargos y contratos`**), escalados por isla en enemigos y pago:
1. **Entrega de contrabando**: intercambio animado frente a frente con el comprador, escoltas que reaccionan si apuntas o disparas, posibles emboscadas con refuerzos en coche o redadas policiales.
2. **Limpieza de zona rival**: bandos enemigos fuera de la carretera (en callejones, muelles y patios con coberturas físicas y escena natural fumando/hablando/teléfono), líder que intenta huir en coche, refuerzos y **botín físico** a recoger con `E`.
3. **Escolta VIP**: sube a un VIP a tu vehículo y llévalo a salvo mientras coches rivales te persiguen (ideal para drive-by con tu equipo).
4. **Defender cargamento**: protege una mercancía durante 90 segundos contra 3 oleadas de atacantes (ideal para usar la táctica **Defender / HOLD**).

### Sistema completo de escuadrón
- **Niveles y XP (1–10)** con rangos (*Novato / Veterano / Experto / Leyenda*), bonificaciones de vida, precisión, chaleco y descuento de sueldo al nivel 5.
- **Moral y Lealtad (0–100%)** persistente: bono de precisión con lealtad alta, quejas con baja, penalización por fuego amigo y deserción al llegar a 0%.
- **HUD flotante sin parpadeo** encima de cada compañero (compacto y con anti-solapamiento en vehículos) + **+150 diálogos contextuales** en Español e Inglés.
- **Estilos de combate** (`*`: Ambos / A distancia / Melee), **velocidad de conducción** (`+`: Normal / Rápida estilo taxi), **animaciones en modo Defender** y **animación de ceder munición** (`NumPad7`).
- **Supervivencia y Memorial de Caídos**: estabiliza a compañeros caídos con `J` (incapacitados 15 min) o consulta el historial en `F10 > Info y Controles > Caidos en combate`.
- **Economía progresiva de misiones (opcional, apagada por defecto)**: ajustable en `[Economia]` o desde `F10 > Ajustes del mod`.

---

## Instalación (Recomendada: `.net.dll` precompilado)

1. Instala **ScriptHookDotNet** en tu carpeta principal de GTA IV (`GTAIV\`).
2. Copia **`PaidBodyguards.net.dll`** y **`PaidBodyguards.ini`** dentro de `GTAIV\scripts\`.
   - *Nota: no pongas `PaidBodyguards.cs` junto a `PaidBodyguards.net.dll` dentro de `scripts\` o el juego lo cargaría doble.*
3. *(Opcional)* Si quieres compilar tú mismo desde el código fuente, `PaidBodyguards.cs` está incluido en este repositorio.

---

## Controles principales (configurables en `PaidBodyguards.ini`)

| Tecla | Acción |
|---|---|
| `F10` | Abrir / cerrar menú principal |
| `E` | Hablar con Reclutador / Entregar paquete / Recoger botín |
| `NumPad1` | Llamar contacto de la Agenda (llega en taxi) |
| `.` (Decimal) | Seleccionar siguiente compañero |
| `NumPad3` / `/` | Cambiar táctica global / táctica individual (Seguir / Defender / Agresivo / Pasivo) |
| `*` (Multiply) | Cambiar estilo de combate (Ambos / A distancia / Melee) |
| `NumPad6` | Pedir curación a Médico / Elite |
| `J` | Estabilizar compañero caído |
| `NumPad7` | Ceder munición al compañero seleccionado (con animación) |
| `NumPad8 / 5 / 4 / 2 / +` | Asiento / Poner conductor / Tomar volante / Conducir al waypoint / Velocidad Normal-Rápida |
| `F9` | Mostrar / ocultar HUD flotante |
| `F8` | Desbugear jugador (emergencia) |
