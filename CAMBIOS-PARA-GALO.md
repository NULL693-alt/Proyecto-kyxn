# Cambios en Proyecto-kyxn, para Galo

Actualizado el 25 de diciembre de 2026. Incluye tu último commit, `9d6c706` ("Para Luisillo Actualizado").

**Si ya leíste la versión anterior, lo nuevo está en «Novedades del 25 de diciembre».**

> **Importante**
> - Estos cambios ya están en `main`, en GitHub.
> - **No edites `SampleScene` ni el prefab `Jugador`** hasta que hagas pull. Cambiaron mucho, y si los tocas antes habrá un conflicto difícil de arreglar.

## Resumen

`SampleScene` ya se puede jugar: controlas al soldado en primera persona, disparas y te agachas, y hay 12 zombies que persiguen y atacan. También tiene HUD, pausa, pantalla de derrota y colisiones en el mapa. Y ahora hay una misión completa, con forma de ganar.

## Novedades del 25 de diciembre

### Misión «Última frecuencia»: `Assets/Mision/Mision.prefab`
1. **Encuentra la tarjeta azul.** Sale en un sitio al azar entre 18: 13 casas y 5 campamentos del bosque.
2. **Abre la puerta de la base** con la tarjeta.
3. **Pide rescate por la radio** del edificio central. Llegan 5 zombies más y todos se enfurecen: te persiguen y corren un 60 % más rápido.
4. **Llega al helicóptero** para ganar.

El objetivo actual aparece en pantalla.

### Zombies
- **Oyen los disparos** a 20 m. Se cambia en `Jugador` > `Camara` > `Weapon Raycast` > *Noise Radius*. Hazlo en el prefab: cambiar solo el script no sirve.
- **La primera muerte trae refuerzos:** 4 zombies aparecen fuera de tu vista. Se ajusta en `Horde Controller`, en el objeto `Mision`.

### Bosque
- Tiene 5 campamentos, cada uno con tienda, farol, 30 balas y un botiquín que cura 40.

### Linterna y brazos
- La linterna del arma se enciende y se apaga con **F**.
- Los brazos y el arma siguen a la cámara al mirar arriba y abajo.

### Materiales
- **Arma:** la `GLOCK19` lleva acero y polímero (`Arma_Acero` y `Arma_Polimero`), porque sus texturas no están en el proyecto.
- **Tus vallas:** ahora se ven como alambre y por las dos caras. Usan `Valla_malla`, asignado en `chainlink_fences.fbx.meta`. El `.fbx` no se tocó.
- **Tu garaje:** las paredes ya se ven también por dentro. En `Brushed Metal 1` se activaron las dos caras.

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
| E | Interactuar: tarjeta, puerta y radio |
| F | Encender o apagar la linterna |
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
- Te detectan a 14 m si no hay nada en medio, si oyen un disparo a 20 m o si les das.
- Tienen 100 de vida (4 disparos) y cada golpe quita 15.
- Al empezar hay 12: 4 en las calles, 2 en el camino, 4 en la base y 2 en el garaje. Los demás llegan durante la misión.

### Interfaz: `Assets/Interfaz/Interfaz.prefab`
- Barra de vida, munición, punto de mira, objetivos, menú de pausa y pantallas de derrota y victoria.
- También contiene el `GameManager`, que controla la pausa y la derrota.

### Colisiones en `SampleScene`
- Son sólidos el mapa, la base, el suelo del bosque, los 735 pinos, el puente, las vallas, las cajas, los contenedores, el garaje, los estantes, las tanquetas, el helicóptero, los erizos y la fuente.
- Las vallas frenan al jugador, pero dejan pasar las balas.

### Scripts: `Assets/Scripts/`
Hay varios escritos que **todavía no están colocados** en la escena: generador, torreta, EMP y audio. El resto ya se usa.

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

- **Sonido.**
- **Texturas originales de la `GLOCK19`:** Galo, están en tu PC, en `Documents\Blender Pistola\TEXTURES` (`glock_4K_BaseColor`, `Metallic` y `Roughness`). Súbelas si quieres usarlas en lugar de los materiales de ahora.
- **Fuente invisible en la base:** la escena usa un modelo `fbxFount` cuyo archivo no está en el proyecto desde el primer commit. **Galo, si tienes el original, súbelo junto con su `.meta`.** Si no, se puede borrar; la otra fuente sí se ve.
- **Agacharse caminando:** no hay animación, así que el cuerpo se desliza de rodillas.
- **En `Prueba`:** el arma cuelga del cuerpo y no de la mano, así que flota al correr.

## Qué se probó

Se probó de forma automática en una copia del proyecto:
- **Misión:** completa, de la tarjeta al helicóptero.
- **Jugador:** movimiento, agacharse, disparo, linterna, HUD, pausa, derrota y reinicio.
- **Zombies:** persecución, oído, refuerzos y furia.
- **Mapa:** las colisiones, y que nadie cruza las 56 vallas.
- **FPS:** unos 120 de media a 1080p en un PC con una Intel Arc B580, con los zombies quietos.

A veces sale un aviso amarillo al darle a Play: «Ran out of Graphics Ring Buffer space». No sabemos la causa exacta. Si solo sale al empezar, se puede ignorar.

**Sin comprobar:** los FPS en PC menos potentes, la dificultad jugando de verdad y el juego compilado (solo se probó en el editor).
