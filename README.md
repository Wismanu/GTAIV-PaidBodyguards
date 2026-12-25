# PaidBodyguards (GTA IV)

Mod de guardaespaldas de pago para **Grand Theft Auto IV: Complete Edition** hecho en C# para **ScriptHookDotNet (1.2.0.59)**.

Recluta peatones de la calle o contrata especialistas tácticos, gestiona su arsenal y munición, cúralos o estabilízalos en combate, sube su nivel con experiencia, cuida su moral/lealtad y conserva a los sobrevivientes en una agenda persistente sincronizada con tus partidas guardadas.

---

## Características principales

- **Reclutamiento callejero y contratación especializada**:
  - **En la calle (`NumPad0`)**: Civil (\$250), Pandillero (\$500), Bombero (\$600, inmune al fuego), Médico (\$750, cura y reanima), Policía (\$1000).
  - **Menú Contratar (`F10 > Contratar`)**: Tropa (\$1500), Médico de Combate (\$1800, 4 botiquines), Pesado (\$2400, escopeta + casco + 750 HP), Francotirador (\$2600, M40A1 + 95 precisión), Élite (\$3000, M4 + Desert Eagle + cura/reanima).
- **Menú overlay por teclado (`F10`)**:
  - Sin ventanas de Windows (`GTA.Forms`) y sin mouse: navegación fluida con `Arriba/Abajo`, `Enter`, `Esc/Backspace`, `1-9` y `Supr` en Agenda.
- **HUD flotante encima de cada compañero (sin parpadeo)**:
  - Muestra sobre la cabeza de cada guardia su nombre, nivel, rango, estado, HP, chaleco, munición, XP, lealtad, bajas y **+150 diálogos contextuales y ambientales** en amarillo. Alternable con `F9`.
- **Sistema de Niveles y XP (1–10)**:
  - Curva `500 * nivel` con progresión realista (servicio, combate, bajas exactas por compañero, curaciones, estabilizaciones y ciclos de sueldo).
  - Bonos por nivel: `+15 HP`, `+5` precisión (tope 100), `+5` blindaje (tope 100) y `-10%` de sueldo a partir de Nivel 5.
  - Rangos visuales (`Novato`, `Veterano`, `Experto`, `Leyenda`) y hoja de servicio persistente (`Bajas`, `Curas`, `Caídas`).
- **Sistema de Moral y Lealtad (0–100)**:
  - Sube al pagar sueldos, curar, estabilizar, ceder munición y subir de nivel; baja por fuego amigo, caídas, despido estando herido o impago.
  - Lealtad alta (`>= 80%`): `+5` precisión efectiva y diálogos leales. Lealtad baja (`< 30%`): quejas; si llega a `0%`, el guardia abandona el equipo.
- **Médico, caídos y estabilización**:
  - Los guardias caídos pueden ser estabilizados (`J`) o atendidos por un Médico/Médico de Combate/Élite (`NumPad6`). Al estabilizarse quedan incapacitados 15 minutos en la agenda en lugar de morir.
- **Arsenal múltiple e IA de combate**:
  - Hasta 4 armas de fuego + 1 espacio melee por guardia, munición limitada por familia de arma, cesión de balas (`NumPad7`), compra estilo Ammu-Nation (`NumPad9`), cambio automático de arma al quedarse sin balas y combate melee inteligente.
- **Vehículos y compatibilidad con la historia**:
  - Control de asientos (`NumPad8`), poner guardia como conductor (`NumPad5`), retomar el volante (`NumPad4`) y conducir al waypoint (`NumPad2`).
  - Cesión automática de asiento/grupo para no bloquear encuentros o misiones con personajes de historia (Roman, Little Jacob, etc.), protección contra spawn en interiores y auto-reagrupe de guardias rezagados.
- **Persistencia sincronizada con el juego**:
  - La agenda (`PaidBodyguards_Roster.ini`) solo se escribe a disco cuando GTA IV guarda partida (autosave o piso franco).

---

## Instalación

1. Asegúrate de tener instalado **ScriptHookDotNet** (compatible con GTA IV Complete Edition).
2. Copia **`PaidBodyguards.cs`** y **`PaidBodyguards.ini`** dentro de la carpeta `scripts\` de tu instalación de GTA IV:
   ```text
   Grand Theft Auto IV\GTAIV\scripts\
   ```
3. Inicia GTA IV (o recarga scripts). Todos los parámetros se pueden personalizar en `PaidBodyguards.ini`.

---

## Controles principales (configurables en `PaidBodyguards.ini`)

| Tecla | Acción |
|---|---|
| `F10` | Abrir / cerrar menú principal |
| `F9` | Mostrar / ocultar HUD flotante sobre los compañeros |
| `F8` | Desbugear jugador (emergencia) |
| `NumPad0` | Reclutar peatón apuntado (1ª pulsación: info, 2ª: confirmar) |
| `NumPad1` | Llamar contacto de la agenda |
| `NumPad3` | Cambiar táctica global (Seguir / Defender / Agresivo / Pasivo) |
| `.` (`Decimal`) | Seleccionar siguiente guardia activo |
| `/` (`Divide`) | Cambiar táctica individual del guardia seleccionado |
| `NumPad6` | Pedir curación a Médico / Élite |
| `J` | Estabilizar guardia caído cercano |
| `NumPad7` | Ceder munición de tu arma actual |
| `NumPad9` | Comprar munición para el equipo |
| `NumPad8` / `5` / `4` / `2` | Vehículo: cambiar asiento / poner conductor / tomar volante / ir al waypoint |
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
