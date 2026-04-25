# InfoGames

InfoGames es una aplicacion web MVC desarrollada con C# y .NET que permite explorar videojuegos, plataformas y generos usando datos de servicios web externos.

El proyecto consume principalmente la API de RAWG para obtener videojuegos, consolas, generos, imagenes, fichas de detalle y sinopsis. Tambien integra una API de traduccion para mostrar la sinopsis de los juegos en espanol cuando se abre la ficha de detalle.

## Justificacion y motivacion

La idea del proyecto nace de crear una web sencilla pero visual para consultar informacion de videojuegos. El objetivo no es solo listar datos, sino ofrecer una experiencia clara: buscar por nombre, filtrar por consola o genero, ver juegos destacados y acceder a una ficha completa con informacion del juego.

El tema elegido encaja bien con el consumo de APIs porque los videojuegos tienen muchos datos relacionados: plataformas, generos, imagenes, fechas, valoraciones, desarrolladores y descripciones. Esto permite demostrar el uso de modelos, controladores, vistas Razor y maquetacion con HTML, CSS y JavaScript.

## Tecnologias utilizadas

- C#
- .NET MVC
- Razor
- HTML
- CSS
- JavaScript
- Bootstrap
- Newtonsoft.Json
- RAWG Video Games Database API
- MyMemory Translation API

## Arquitectura MVC

El proyecto sigue la arquitectura Modelo-Vista-Controlador.

```text
Usuario
  |
  v
Views/Home/*.cshtml
  |
  v
HomeController.cs
  |
  v
RAWG API / MyMemory API
  |
  v
Models/*.cs
```

### Modelos

Los modelos se encuentran en la carpeta `Models`.

- `DatosApiViewModel.cs`: agrupa los datos necesarios para la vista principal: plataformas, generos, juegos, resultados de busqueda y filtros activos.
- `clasesGames.cs`: contiene las clases usadas para deserializar los datos de juegos de RAWG, incluyendo resultados, plataformas, generos y detalle del juego.
- `clasesConsolas.cs`: contiene clases relacionadas con plataformas/consolas.
- `clasesGeneros.cs`: contiene clases relacionadas con generos.
- `ErrorViewModel.cs`: modelo basico de errores del template MVC.

### Controlador

El controlador principal es `HomeController.cs`.

Funciones principales:

- `Index`: carga datos desde RAWG y muestra la pagina principal.
- `IndexPost`: redirige al metodo `GET` para evitar el mensaje de reenvio de formulario al recargar.
- `Details`: carga la ficha completa de un juego concreto.
- `CargarDatosApi`: consume endpoints de RAWG para plataformas, generos y juegos.
- `CargarBusqueda`: filtra resultados segun nombre, consola o genero.
- `CargarDetalleJuego`: consulta la ficha completa de un juego en RAWG.
- `TraducirDescripcion`: traduce la sinopsis con MyMemory y usa cache en memoria para no repetir la misma traduccion durante la ejecucion de la app.

### Vistas

Las vistas principales estan en `Views/Home`.

- `Index.cshtml`: pagina principal con carrusel, buscador, juegos destacados, aside de consolas, aside de generos y aside de juegos.
- `Details.cshtml`: ficha de detalle de un juego con portada, sinopsis traducida, rating, metacritic, plataformas, generos, desarrolladores y publisher.
- `Privacy.cshtml`: vista incluida por el template.

La plantilla compartida esta en `Views/Shared/_Layout.cshtml`, donde se define el navbar, el logo InfoGames, los iconos de plataformas, el boton de modo noche y el footer.

## Consumo de servicios web

### RAWG API

RAWG se usa para obtener:

- Lista de plataformas.
- Lista de generos.
- Lista de juegos.
- Juegos filtrados por plataforma.
- Juegos filtrados por genero.
- Detalle individual de cada juego.
- Imagenes de portada.
- Sinopsis original.
- Rating, Metacritic, fecha de lanzamiento y otros datos.

Ejemplos de endpoints usados:

```text
https://api.rawg.io/api/platforms
https://api.rawg.io/api/genres
https://api.rawg.io/api/games
https://api.rawg.io/api/games/{id}
```

### MyMemory Translation API

MyMemory se usa como segundo servicio web para traducir la sinopsis del ingles al espanol.

La traduccion se aplica en la ficha de detalle del juego. Si la API de traduccion falla, la aplicacion mantiene la sinopsis original para evitar errores en la web.

## Funcionalidades implementadas

- Carrusel principal con imagenes de juegos.
- Buscador por consola, genero y nombre de juego.
- Resultados con tarjetas de portada y nombre.
- Filtros desde el aside de consolas.
- Filtros desde el aside de generos.
- Aside de juegos con enlaces a la ficha de detalle.
- Vista de detalle por juego.
- Traduccion automatica de sinopsis.
- Modo noche con persistencia en `localStorage`.
- Scroll personalizado en los asides.
- Logo personalizado de InfoGames.
- Footer centrado.
- Evita el reenvio de formulario usando busquedas por `GET`.
- Al recargar una pagina con resultados, vuelve al home limpiando los filtros.

## Maquetacion y estilo

La maquetacion se ha trabajado en `wwwroot/css/site.css`.

Elementos destacados:

- Layout principal con dos asides laterales y contenido central.
- Tarjetas de juegos con portada, hover y tamanos estables.
- Modo noche en tonos negro y gris.
- Scrollbars personalizados.
- Buscador moderno integrado.
- Diseno responsive para adaptar la web a pantallas pequenas.

## Configuracion

El archivo `appsettings.json` incluye la configuracion de traduccion:

```json
"Translation": {
  "Enabled": true,
  "MaxCharacters": 3500
}
```

`Enabled` permite activar o desactivar la traduccion automatica.

`MaxCharacters` limita la longitud de texto que se envia a traducir para evitar respuestas demasiado lentas.

## Como ejecutar el proyecto

Desde la carpeta del proyecto:

```powershell
dotnet restore
dotnet run --urls http://localhost:5099
```

Luego abrir:

```text
http://localhost:5099
```

## Propuestas de mejora

- Mover la API key de RAWG a `appsettings.json` o variables de entorno.
- Crear paginacion para cargar mas juegos.
- Configurar el aside de juegos con busqueda o filtros propios.
- Anadir favoritos guardados en base de datos.
- Crear usuarios y autenticacion.
- Guardar traducciones en base de datos para no depender de cache en memoria.
- Anadir una vista de comparacion entre juegos.
- Mejorar la ficha de detalle con capturas, trailers y tiendas.
- Crear tests unitarios para el filtrado y consumo de API.

## Autor

Proyecto individual desarrollado para el modulo MP5, Introduccion al diseno orientado a objetos.
