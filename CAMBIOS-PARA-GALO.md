# Cambios en Proyecto-kyxn, para Galo

Fecha: 24 de diciembre de 2026. Parte de tu commit `316388b` ("Modificado").

> **Importante**
> - Estos cambios ya están en `main`, en GitHub.
> - **No edites `SampleScene`** hasta que hagas pull. Cambió mucho, y si la tocas antes habrá un conflicto difícil de arreglar.

## Resumen

`SampleScene` ya se puede jugar: controlas al soldado en primera persona, disparas y te agachas, y hay 12 zombies que persiguen y atacan. También tiene HUD, pausa, pantalla de derrota y colisiones en el mapa.

## Controles

| Tecla | Acción |
|---|---|
| WASD | Moverse |
| Ratón | Mirar |
| Clic izquierdo | Disparar |
| R | Recargar |
| Shift | Correr |
| Espacio | Saltar |
| C (mantener) | Agacharse |
| E | Interactuar (aún no hay nada con qué hacerlo) |
| Q | EMP (bloqueado hasta recogerlo; aún no está en la escena) |
| Esc | Pausa |

## Qué cambió de lo tuyo

- **Tu `Soldado` en `SampleScene`:** se sustituyó por el prefab `Jugador`, en el mismo sitio. `Soldado.fbx` no tiene huesos y no se podía animar, así que el jugador usa el soldado que viene dentro de `Pistol Idle.fbx`, con tus animaciones de pistola.
- **El zombie de la escena:** era solo el modelo. Ahora es el prefab `Zombie`, con IA y tus animaciones.
- **`Main Camera`:** está desactivada, no borrada, porque el jugador lleva su propia cámara.
- **Animaciones:** se activó la repetición (*Loop Time*) en `idle1`, `walk` y `run` del zombie, y en `Pistol Idle`, `Run`, `Strafe`, `Walk Backward` y `Kneeling Idle`.
- **Modelos del mapa:** se activó *Generate Colliders* en los que se atravesaban. No cambió su aspecto.

Los archivos `.fbx` no se modificaron, solo su configuración de importación (`.meta`).

## Qué hay nuevo

### Jugador: `Assets/Materiales/Soldado/Jugador.prefab`
- Camina, corre, salta, se agacha y dispara.
- Tiene 100 de vida, un cargador de 20 balas y 80 de reserva. Cada bala quita 25.
- En `SampleScene` lleva la `GLOCK19` unida a la mano derecha. El arma está puesta en la escena, no dentro del prefab.

### Zombies: `Assets/Materiales/Zombie/Zombie.prefab`
- Te detectan a 14 m si no hay nada en medio, y también si les disparas.
- Tienen 100 de vida (4 disparos) y cada golpe quita 15.
- Hay 12: 4 en las calles, 2 en el camino, 4 en la base y 2 en el garaje.

### Interfaz: `Assets/Interfaz/Interfaz.prefab`
- Barra de vida, munición, punto de mira, menú de pausa y pantalla de derrota.
- También contiene el `GameManager`, que controla la pausa y la derrota.

### Colisiones en `SampleScene`
- Son sólidos el mapa, la base, el suelo del bosque, los 735 pinos, el puente, las vallas, las cajas, los contenedores, el garaje, los estantes, las tanquetas, el helicóptero, los erizos y la fuente.
- Las vallas frenan al jugador, pero dejan pasar las balas.

### Scripts: `Assets/Scripts/`
Movimiento, cámara, arma, vida, IA del zombie, HUD y menús ya se usan en la escena. Hay otros escritos que **todavía no están colocados**: puertas, tarjetas, terminales, objetos para recoger, generador, torreta, EMP, objetivos y audio.

### Escena `Prueba`
Es una escena pequeña con suelo, jugador y zombie, para probar cosas sin tocar `SampleScene`.

## Cómo trabajar con esto

- **Cambiar todos los zombies a la vez:** edita `Zombie.prefab` (vida, daño, velocidad, detección).
- **Añadir un zombie:** duplica uno con Ctrl+D y déjalo sobre la zona azul (el NavMesh, por donde pueden caminar).
- **Si mueves o añades edificios, árboles u objetos grandes:** selecciona el objeto `NavMesh` y pulsa **Bake**. Si no, los zombies intentarán atravesarlos.
- **Añadir pinos:** duplica uno de los que ya están, para que lleve la colisión.
- **Modelos nuevos del mapa:** activa *Generate Colliders* en su importación, o se atravesarán.

## Cómo recibir los cambios

1. Si tienes cambios sin subir, avisa antes de hacer pull.
2. **Cierra Unity.**
3. Haz pull en `main`. Necesitas Git LFS instalado, porque los `.fbx` y `.tga` van por ahí.
4. Abre Unity y espera: la primera vez tardará, porque reimporta varios modelos.
5. Abre `Assets/Scenes/SampleScene.unity` y pulsa Play.

Si el zombie sale rosa, haz clic derecho en su modelo `Base mesh fbx` y elige **Reimport**.

Para no pisarnos: trabaja en `main`, que no editemos los dos `SampleScene` a la vez, y nunca uses `push --force`.

## Lo que falta

- **Munición y botiquines** en el mapa.
- **Objetivos y final:** aún no hay forma de ganar.
- **Sonido.**
- **Texturas de la `GLOCK19`:** se ve blanca.
- **Fuente invisible en la base:** la escena usa un modelo `fbxFount` cuyo archivo no está en el proyecto desde el primer commit. **Galo, si tienes el original, súbelo junto con su `.meta`.** Si no, se puede borrar; la otra fuente sí se ve.
- **Agacharse caminando:** no hay animación, así que el cuerpo se desliza de rodillas.
- **En `Prueba`:** el arma cuelga del cuerpo y no de la mano, así que flota al correr.

## Qué se probó

Se probó de forma automática en una copia del proyecto: movimiento, agacharse, disparo, HUD, pausa, derrota, reinicio, colisiones y los 12 zombies uno por uno.

**Sin comprobar:** los FPS, el ataque de varios zombies a la vez y el juego compilado (solo se probó en el editor).
