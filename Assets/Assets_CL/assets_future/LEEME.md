# Assets_CL

Texturas y modelos generados por script (sin imágenes de terceros). Los scripts están en `docs/generadores_texturas/`.

## Suelos de planetas (carpeta `Assets_CL/`)

Pensados para verse de cerca: cada textura representa unos **4 m de terreno**.

| Archivo | Uso |
| :--- | :--- |
| `<Planeta>_albedo.png` (2048) | Color. Va en *Diffuse* del Terrain Layer. |
| `<Planeta>_normal.png` (2048) | Relieve. Marca *Texture Type = Normal map*. |
| `<Planeta>_mask.png` (1024) | R = metal, G = oclusión, B = altura, A = suavidad. Va en *Mask Map*. Desmarca *sRGB*. |
| `Jupiter_emission.png`, `Neptuno_emission.png` | Brillo de grietas y vetas, para materiales de malla (el Terrain no usa emisión). |

En el Terrain Layer pon **Tiling Size entre 4 y 6**. Con valores más grandes el suelo se ve borroso de cerca.

## `assets_future/`

### Superficies (1024, tileables)

| Textura | Para qué |
| :--- | :--- |
| `Roca`, `Grava`, `Arena` | Segunda y tercera capa del terreno (pendientes, caminos, zonas planas). Son neutras: se tiñen con el color del material. |
| `Metal_Panel`, `Metal_Antideslizante` | Plataforma segura, nave, zona de extracción, base del mortero. |
| `Franjas_Peligro` | Bordes de la zona de extracción y de los nidos de mortero. |
| `Barrera_Hex` (con transparencia) | Paredes de la jaula como campo de fuerza. Material *Transparent*, y la misma textura en *Emission*. |
| `Jaula_Malla` (con transparencia) | Paredes de la jaula como reja metálica. Material con *Alpha Clipping*. |
| `Lava` | Zonas de peligro en Venus y Júpiter. Usa `Lava_emission` en *Emission*. |
| `Ruido_Detalle`, `Ruido_Macro` | Máscaras en escala de grises para shaders (variación y detalle). |

### Decals (con transparencia)

| Textura | Para qué |
| :--- | :--- |
| `Quemadura_01..03` | *Scorch Prefab* del proyectil de mortero y de las granadas. |
| `Crater_albedo` + `Crater_normal` | Cráter de impacto (va con `CraterNavMesh`). |
| `Grietas_Impacto` | Grietas alrededor del impacto. |
| `Anillo_Aviso`, `Anillo_Relleno` | Indicador de impacto. Son blancos: el color lo pone el material. |
| `Zona_Extraccion` | Marca en el suelo de la zona de la nave. |
| `Huella_Bota` | Huellas del astronauta. |

### Particulas (con transparencia, blancas para teñir)

`Humo_01`, `Humo_02`, `Polvo`, `Destello`, `Flare_Estrella`, `Chispa`, `Onda_Choque`, `Fuego` y `Explosion_Hoja_4x4`.

La hoja de explosión tiene 16 cuadros: en el Particle System activa *Texture Sheet Animation* con *Tiles* X = 4, Y = 4.

### UI

| Textura | Para qué |
| :--- | :--- |
| `Estado_Patrulla / Alerta / Perseguir / Atacar / Buscar` | Icono sobre el enemigo según el estado de su FSM. |
| `Reticula_Granada`, `Marcador_Objetivo` | Puntería del lanzador de granadas y marca del dron observador. |
| `Icono_Moneda / Combustible / Oxigeno / Vida / Granada / Tiempo` | HUD. |
| `Mapa_Jugador / Enemigo / Dron / Nave` | Minimapa del HUD táctico. |
| `Panel_SciFi`, `Boton_SciFi`, `Barra_Marco`, `Barra_Relleno` | Menús y barras. En el Sprite Editor pon un borde de 40 px para que se estiren bien (9-slice). |

Importa las de UI con *Texture Type = Sprite (2D and UI)*.

### Modelos (`.obj`, 1 unidad = 1 m, pivote en la base)

| Modelo | Para qué |
| :--- | :--- |
| `Roca_01..05` | Obstáculos y cobertura. Usa la textura `Roca` o el suelo del planeta. |
| `Cristal_01..03` | Decoración para Urano y Neptuno. Material con emisión. |
| `Moneda` | Moneda recolectable (ya está de pie para girar sobre Y). Texturas en `Modelos/Texturas`. |
| `Celda_Combustible` | Recurso de combustible. Texturas `Celda_albedo` y `Celda_emission`. |
| `Caja_Suministros` | Caja de 1 m. Texturas `Caja_albedo` y `Caja_normal`. |
| `Pilar_Barrera` | Poste de 3 m para las esquinas o tramos de la jaula. |
| `Plataforma_Hex` | Plataforma de 6 m para la zona de extracción. Usa `Metal_Panel`. |

Los modelos no traen colisionador: añade un *Mesh Collider* (marca *Convex* en las rocas) si deben bloquear el paso o el NavMesh.
