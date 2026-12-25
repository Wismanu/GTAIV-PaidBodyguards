# PaidBodyguards (GTA IV)

Mod de guardaespaldas de pago para **Grand Theft Auto IV: Complete Edition** hecho en C# para **ScriptHookDotNet (1.2.0.59)**.

Recluta peatones de la calle o contrata especialistas tácticos, gestiona su arsenal y munición, cúralos o estabilízalos en combate, sube su nivel con experiencia, cuida su moral/lealtad, consulta el memorial de caídos y conserva a los sobrevivientes en una agenda persistente sincronizada con tus partidas guardadas.

---

## Características principales

- **Reclutamiento callejero y contratación especializada**:
  - **En la calle (`NumPad0`)**: Civil (\$250), Pandillero (\$500), Bombero (\$600, inmune al fuego), Médico (\$750, cura y reanima), Policía (\$1000).
  - **Menú `Reclutar y Contratar`**: Tropa (\$1500), Médico de Combate (\$1800, 4 botiquines), Pesado (\$2400, escopeta + casco + 750 HP), Francotirador (\$2600, M40A1 + 95 precisión), Élite (\$3000, M4 + Desert Eagle + cura/reanima).
- **Menú overlay por teclado reorganizado en 9 categorías (`F10`)**:
  - Sin ventanas de Windows (`GTA.Forms`) y sin mouse: `Equipo`, `Agenda`, `Reclutar y Contratar`, `Ordenes y Combate`, `Vehiculos`, `Suministros`, `Ajustes del mod`, `Info y Controles` y `Cerrar` (acceso directo con `1`–`9`).
- **HUD flotante encima de cada compañero (sin parpadeo)**:
  - Muestra sobre cada guardia su nombre, nivel, estado (`OK`, `HERIDO` solo bajo el 50% de vida efectiva, `CAIDO`), HP, chaleco, munición, XP, lealtad, bajas, derribados y **+150 diálogos contextuales** (diferenciados entre pelea melee, tiroteo armado, coche, moto y lancha/helicóptero). Alternable con `F9`.
- **Sistema de Niveles, XP y Hoja de Servicio (1–10)**:
  - Curva `500 * nivel` con progresión realista; bonos por nivel (`+15 HP`, `+5` precisión, `+5` blindaje y `-10%` sueldo desde Lv.5).
  - Rangos visuales (`Novato`, `Veterano`, `Experto`, `Leyenda`) y conteo independiente de **Bajas**, **Derribados**, **Curas** y **Caídas**.
  - **Memorial de Caídos en combate** (`F10 > Info y Controles > Caidos en combate`): guarda el historial y stats finales de cada compañero fallecido.
- **Sistema de Moral y Lealtad (0–100)** y **Sueldos individuales (cada 15 min)**:
  - Cada guardia tiene su propio reloj individual de sueldo (15 min) con aviso previo de 1 min.
  - Lealtad alta (`>= 80%`): `+5` precisión efectiva y frases leales; lealtad baja (`< 30%`): quejas; `0%`: abandona el equipo.
- **Estilo de combate e inmersión en modo Defender**:
  - Alterna en caliente entre **Ambos**, **A distancia** y **Melee** con `*` (`Multiply` del NumPad).
  - En modo **Defender** sin combate, los guardias esperan en su punto con animaciones ambientales (teléfono móvil, fumar, postura relajada o recostarse en paredes, columnas y coches aparcados reales).
- **Vehículos y compatibilidad con misiones**:
  - Asientos (`NumPad8`), poner guardia como conductor (`NumPad5`), retomar el volante (`NumPad4`), conducir al waypoint (`NumPad2`) y **alternar conducción Normal / Rápida estilo taxi apurado (`+` del NumPad)**.
  - Cesión automática de asiento/grupo para NPCs de historia (Roman, Little Jacob, etc.), pausa en cinemáticas de misión y protección contra spawn en interiores.
- **Arsenal múltiple, munición y médico**:
  - Hasta 4 armas de fuego + 1 melee por guardia, cambio automático de arma al quedarse sin balas, cesión de munición al guardia seleccionado (`NumPad7`) con animación de entrega, y estabilización de caídos (`J`) que los deja incapacitados 15 min en la agenda en lugar de morir.
- **Economía progresiva opcional (`[Economia]`, apagada por defecto)**:
  - Reduce pagas grandes de misiones por tramos escalonados (`0%` hasta \$1,000, `-35%` hasta \$5,000, `-55%` hasta \$25,000, `-75%` sobre \$25,000) con `+3` lealtad al equipo activo por reparto de botín.
- **Persistencia sincronizada con el juego**:
  - La agenda y el memorial (`PaidBodyguards_Roster.ini`) solo se escriben a disco cuando GTA IV guarda partida (autosave, piso franco o quicksave).

---

## Instalación

1. Asegúrate de tener instalado **ScriptHookDotNet** (compatible con GTA IV Complete Edition).
2. Descarga la última versión desde [Releases](https://github.com/Wismanu/GTAIV-PaidBodyguards/releases) (o copia **`PaidBodyguards.cs`** y **`PaidBodyguards.ini`** del repositorio).
3. Coloca ambos archivos dentro de la carpeta `scripts\` de tu instalación de GTA IV:
   ```text
   Grand Theft Auto IV\GTAIV\scripts\
   ```
4. Inicia GTA IV (o recarga scripts). Todos los parámetros se pueden personalizar en `PaidBodyguards.ini`.

---

## Controles principales (configurables en `PaidBodyguards.ini`)

| Tecla | Acción |
|---|---|
| `F10` | Abrir / cerrar menú principal (`1`–`9` salto rápido) |
| `F9` | Mostrar / ocultar HUD flotante sobre los compañeros |
| `F8` | Desbugear jugador (emergencia) |
| `NumPad0` | Reclutar peatón apuntado (1ª pulsación: info, 2ª: confirmar) |
| `NumPad1` | Llamar contacto de la agenda |
| `NumPad3` | Cambiar táctica global (Seguir / Defender / Agresivo / Pasivo) |
| `.` (`Decimal`) | Seleccionar siguiente guardia activo |
| `/` (`Divide`) | Cambiar táctica individual del guardia seleccionado |
| `*` (`Multiply`) | Cambiar estilo de combate (Ambos / A distancia / Melee) |
| `NumPad6` | Pedir curación a Médico / Élite |
| `J` | Estabilizar guardia caído cercano |
| `NumPad7` | Ceder munición de tu arma actual al guardia seleccionado |
| `NumPad9` | Comprar munición para el equipo |
| `NumPad8` / `5` / `4` / `2` | Vehículo: cambiar asiento / poner conductor / tomar volante / ir al waypoint |
| `+` (`Add`) | Alternar conducción Normal / Rápida (estilo taxi apurado) |
| `F12` / `F11` | Contratar Tropa / Élite rápidamente |

---

## Compilación de verificación (opcional)

ScriptHookDotNet compila `PaidBodyguards.cs` al cargar el juego. Para verificar manualmente con `csc`:

```powershell
$csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
& $csc /nologo /warn:4 /target:library /out:PaidBodyguardsCheck.dll `
  /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll `
  /r:'..\ScriptHookDotNet.asi' PaidBodyguards.cs
```

---

## Licencia

Distribuido bajo licencia **MIT**. Consulta [LICENSE](LICENSE) para más detalles.
