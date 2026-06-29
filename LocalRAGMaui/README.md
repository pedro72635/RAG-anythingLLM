# LocalRAGMaui

Cliente multiplataforma (.NET MAUI) para interactuar con AnythingLLM mediante RAG (Retrieval-Augmented Generation). Permite gestionar workspaces, indexar documentos propios y chatear con un modelo de lenguaje que responde basándose en el contenido de tus archivos.

---

## Indice

1. [Descripción del proyecto](#descripción-del-proyecto)
2. [Que es RAG](#que-es-rag)
3. [Requisitos previos](#requisitos-previos)
4. [Instalación](#instalación)
5. [Configuración de la conexión](#configuración-de-la-conexión)
6. [Uso de la aplicación](#uso-de-la-aplicación)
7. [Modos de interacción](#modos-de-interacción)
8. [Arquitectura del proyecto](#arquitectura-del-proyecto)
9. [Modelos de dominio](#modelos-de-dominio)
10. [API REST utilizada](#api-rest-utilizada)
11. [Dependencias](#dependencias)
12. [Plataformas soportadas](#plataformas-soportadas)
13. [Solución de problemas](#solución-de-problemas)

---

## Descripción del proyecto

LocalRAGMaui es una aplicación .NET MAUI que actúa como frontend nativo para una instancia local (o en Docker) de AnythingLLM. La aplicación se comunica con AnythingLLM mediante su API REST y ofrece una interfaz unificada para:

- Gestionar workspaces de conocimiento.
- Subir y organizar documentos que serán vectorizados.
- Enviar preguntas al LLM en dos modos: conversacional o consulta documental estricta.
- Visualizar los fragmentos de documento que el sistema usó para construir cada respuesta.
- Gestionar hilos de conversación (threads) independientes por workspace.

La aplicación está diseñada para funcionar en entornos locales o de red privada, sin enviar datos a servicios externos más allá del propio LLM que el usuario configure en AnythingLLM.

---

## Que es RAG

RAG (Retrieval-Augmented Generation) es una técnica que combina búsqueda semántica en documentos propios con generación de texto mediante un LLM:

1. Los documentos subidos se fragmentan y se convierten en vectores numéricos (embeddings) que capturan su significado semántico.
2. Cuando el usuario formula una pregunta, el sistema busca en la base de datos vectorial los fragmentos más similares semánticamente a esa pregunta.
3. Esos fragmentos relevantes se envían al LLM junto con la pregunta, de modo que el modelo pueda generar una respuesta fundamentada en el contenido real de los documentos.

Esto permite hacer preguntas sobre documentos PDF, páginas web, libros técnicos, manuales o cualquier otro texto, y obtener respuestas precisas basadas en ese contenido específico en lugar de en el conocimiento genérico del modelo.

---

## Requisitos previos

### AnythingLLM (backend obligatorio)

LocalRAGMaui no incluye el LLM ni el motor de embeddings. Necesitas una instancia de AnythingLLM funcionando antes de ejecutar la aplicación.

**Opción A: Aplicación de escritorio**

Descarga e instala AnythingLLM Desktop desde https://anythingllm.com/desktop. Al ejecutarla, levantará automáticamente el servidor en http://localhost:3001.

**Opción B: Docker**

```
docker pull mintplexlabs/anythingllm

docker run -d ^
  -p 3001:3001 ^
  -v %USERPROFILE%\anythingllm:/app/server/storage ^
  --name anythingllm ^
  mintplexlabs/anythingllm
```

En Linux/macOS sustituye `%USERPROFILE%` por `$HOME`.

### Configurar AnythingLLM

Una vez AnythingLLM esté en marcha, accede a http://localhost:3001 y:

1. En **Settings > LLM Preference**, selecciona y configura el proveedor LLM que vayas a usar (Ollama, LM Studio, OpenAI, etc.).
2. En **Settings > Embedding Preference**, selecciona el modelo de embeddings (puedes usar el integrado de AnythingLLM o uno externo).
3. En **Settings > API Keys**, crea una API Key si quieres autenticación. En entornos locales es opcional.

### SDK y herramientas de desarrollo

- .NET 9 SDK: https://dotnet.microsoft.com/download/dotnet/9.0
- Visual Studio 2022 (versión 17.8 o superior) con la carga de trabajo ".NET MAUI" instalada.

Para compilar en iOS o macOS es necesario un agente Mac con Xcode. Para Windows y Android basta con Visual Studio en Windows.

---

## Instalación

**1. Clonar el repositorio**

```
git clone https://github.com/tu-usuario/LocalRAGMaui.git
cd LocalRAGMaui
```

**2. Restaurar dependencias**

```
dotnet restore
```

**3. Compilar para Windows**

```
dotnet build -f net9.0-windows10.0.19041.0
```

**4. Ejecutar**

```
dotnet run -f net9.0-windows10.0.19041.0
```

O abre `LocalRAGMaui.sln` en Visual Studio 2022, selecciona el framework de destino en la barra de herramientas y presiona F5.

---

## Configuración de la conexión

La primera vez que abras la aplicación, o si necesitas cambiar de instancia AnythingLLM, accede a la pantalla de configuración:

1. Pulsa el botón "Configuración" en la barra de herramientas de la pantalla principal.
2. En el campo **URL Base de la API**, introduce la dirección de tu servidor AnythingLLM.
   - Valor por defecto: `http://localhost:3001`
   - Si usas Docker con un puerto diferente, cambia el 3001 por el puerto correspondiente.
   - Si AnythingLLM está en otra máquina de la red local, sustituye `localhost` por la IP de esa máquina.
3. En el campo **API Key**, introduce la clave que generaste en AnythingLLM.
   - Si no configuraste autenticación, deja este campo vacío.
4. Pulsa **Guardar Configuración**.

La configuración se guarda localmente en el dispositivo mediante `Preferences` de .NET MAUI y se carga automáticamente en cada inicio de la aplicación.

---

## Uso de la aplicación

### Pantalla principal: Workspaces

Al arrancar, la app carga la lista de workspaces existentes en tu instancia AnythingLLM.

**Crear un workspace**
- Escribe el nombre en el campo de texto superior y pulsa "Crear".
- Los workspaces son contenedores de documentos y conversaciones. Puedes crear uno por proyecto, materia o base de conocimiento.

**Entrar a un workspace**
- Pulsa "Entrar" en la tarjeta del workspace que quieras usar.
- Se abrirá la pantalla de chat, donde se cargarán los documentos y conversaciones de ese workspace.

**Renombrar un workspace**
- Pulsa "Renombrar" en la tarjeta. Aparecerá un cuadro de diálogo para introducir el nuevo nombre.

**Eliminar un workspace**
- Pulsa "Borrar". La operación elimina el workspace y sus documentos de AnythingLLM.

**Refrescar la lista**
- Desliza hacia abajo en la lista para forzar la recarga desde el servidor.

---

### Pantalla de Chat

La pantalla está dividida en dos áreas:

#### Area izquierda: Chat principal

**Barra superior de herramientas**

- **Selector de modo** (desplegable a la izquierda): Elige entre `chat` y `query`. Ver sección "Modos de interacción" para la diferencia.
- **System Prompt**: Campo de texto donde defines el comportamiento del asistente (por ejemplo: "Eres un experto en derecho laboral. Responde siempre en español"). Pulsa el botón de flecha circular para aplicar el prompt al workspace.
- **Botón "+ Doc"**: Abre el explorador de archivos del sistema para seleccionar y subir un documento local al workspace.
- **Campo URL**: Introduce una URL de página web o vídeo de YouTube. Al pulsar "Extraer", AnythingLLM descargará y procesará el contenido de esa URL.

**Area de mensajes**

Los mensajes del usuario aparecen alineados a la derecha con fondo azul. Las respuestas del asistente aparecen a la izquierda con fondo oscuro.

Las respuestas que incluyen fuentes documentales muestran un botón "Ver fuentes" debajo del mensaje. Al pulsarlo, se despliega una lista de los fragmentos de documento que el sistema utilizó, mostrando para cada uno:
- Título del documento.
- Puntuación de similitud (por ejemplo: "78%" indica que ese fragmento es un 78% similar semánticamente a la pregunta).
- Número de página (si el documento original tiene paginación).
- Fragmento de texto exacto que se envió al LLM como contexto.

**Campo de entrada**

Escribe tu mensaje y pulsa el botón de envío. Mientras el LLM procesa la respuesta, aparece un indicador de actividad y el botón de envío queda desactivado.

#### Area derecha: Panel lateral

**Panel de Conversaciones (Threads)**

Muestra los hilos de conversación del workspace activo.

- Al entrar a un workspace, si ya existe al menos un thread, se selecciona el primero automáticamente y se carga su historial.
- Si no existe ningún thread, la app crea uno nuevo automáticamente al enviar el primer mensaje.
- Pulsa "+" para crear un nuevo thread en blanco.
- Pulsa "×" junto a un thread para eliminarlo.
- Pulsa sobre cualquier thread de la lista para cargar su historial de mensajes.

Cada thread mantiene su propio historial conversacional independiente. Esto permite tener conversaciones paralelas sobre distintos temas dentro del mismo workspace.

**Panel Explorador de Archivos**

Muestra los documentos actualmente indexados en el workspace.

Para cada documento hay dos botones:
- **Flecha diagonal (mover)**: Permite mover el documento a otro workspace. Se mostrará una lista de los workspaces disponibles para elegir el destino.
- **X (eliminar)**: Desasigna el documento del workspace (pedirá confirmación).

El botón de actualizar (flecha circular) en la cabecera del panel abre un selector para añadir al workspace un documento que ya existe en el servidor global de AnythingLLM pero que aún no está asignado a este workspace.

---

### Subir documentos

**Archivo local**

1. Pulsa "+ Doc" en la barra superior de la pantalla de chat.
2. Se abrirá el explorador de archivos nativo del sistema operativo.
3. Selecciona el archivo (PDF, DOCX, TXT, MD, etc.).
4. La app sube el archivo a AnythingLLM, espera a que se indexe (aproximadamente 2 segundos) y refresca automáticamente la lista de documentos.

**URL externa**

1. Escribe o pega la URL en el campo de texto junto al botón "Extraer".
2. Pulsa "Extraer".
3. AnythingLLM descarga el contenido de la página y lo procesa como documento.
4. Funciona con páginas web convencionales y con URLs de YouTube (extrae la transcripción del vídeo si está disponible).

**Documento global existente**

Si previamente subiste un documento desde otro workspace o directamente a AnythingLLM, puedes asignarlo a este workspace sin subirlo de nuevo:
1. Pulsa el botón de actualizar (flecha circular) en la cabecera del panel de archivos.
2. Aparecerá una lista con todos los documentos disponibles en el servidor.
3. Selecciona el que quieres añadir.

---

## Modos de interacción

### Modo "chat"

En este modo el LLM mantiene el historial de la conversación actual. Cada mensaje que envías incluye los N turnos anteriores como contexto (configurable en AnythingLLM mediante el parámetro "History").

El LLM puede combinar información de los documentos del workspace con su conocimiento general. El system prompt que definas en la app se sincroniza con el workspace antes de cada envío, por lo que puedes cambiarlo entre mensajes.

Este modo es adecuado para conversaciones exploratorias, asistencia general o cuando quieres que el asistente recuerde lo que has comentado antes en la sesión.

### Modo "query"

En este modo el sistema realiza una consulta estrictamente documental. Cada pregunta se evalúa de forma independiente, sin contexto conversacional previo.

Internamente, cuando se activa este modo la aplicación:

1. Lee la configuración actual del workspace para poder restaurarla después.
2. Ajusta temporalmente el workspace con estos parámetros:
   - Umbral de similitud: 0.45 (más estricto que el valor por defecto de 0.25).
   - Historial: 0 (sin memoria conversacional).
   - Modo de chat del workspace: "query".
   - Respuesta de rechazo: texto estándar en español.
3. Envía la consulta.
4. Restaura la configuración original del workspace independientemente del resultado.

Además, la app aplica un segundo filtro en el cliente: si ninguna fuente devuelta tiene una puntuación de similitud igual o superior a 0.55, la respuesta del LLM se descarta y se muestra el mensaje "No he encontrado información relevante en los documentos del workspace para responder esta pregunta". Esto evita que el sistema devuelva respuestas fabricadas cuando la pregunta no tiene respaldo documental.

Este modo es adecuado para consultas sobre documentación técnica, normativa, contratos o cualquier contenido en el que necesites certeza de que la respuesta proviene de tus documentos y no del conocimiento preentrenado del modelo.

---

## Arquitectura del proyecto

El proyecto sigue el patrón MVVM (Model-View-ViewModel) con inyección de dependencias nativa de .NET MAUI.

```
LocalRAGMaui/
|-- Models/
|   |-- ChatMessage.cs        Mensaje de chat con fuentes de documento
|   |-- ChatThread.cs         Hilo de conversacion (thread)
|   |-- Document.cs           Documento indexado en el workspace
|   |-- SourceChunk.cs        Fragmento de documento devuelto por el motor RAG
|   `-- Workspace.cs          Workspace de AnythingLLM
|
|-- Services/
|   |-- IAnythingLLMService.cs    Interfaz del servicio (contrato)
|   `-- AnythingLLMService.cs     Implementacion HTTP de la API REST
|
|-- ViewModels/
|   |-- MainViewModel.cs      Logica de la pantalla de workspaces
|   |-- ChatViewModel.cs      Logica del chat, documentos y threads
|   `-- SettingsViewModel.cs  Persistencia de configuracion
|
|-- Views/
|   |-- ChatPage.xaml/.cs     Pantalla de chat
|   `-- SettingsPage.xaml/.cs Pantalla de configuracion
|
|-- MainPage.xaml/.cs         Pantalla de seleccion de workspaces
|-- AppShell.xaml             Shell de navegacion
|-- MauiProgram.cs            Arranque de la app e inyeccion de dependencias
`-- LocalRAGMaui.csproj       Proyecto multitarget (.NET 9)
```

### Inyeccion de dependencias

En `MauiProgram.cs` se registran los servicios y ViewModels:

```csharp
// Servicio como Singleton: una sola instancia de HttpClient compartida
builder.Services.AddSingleton<IAnythingLLMService, AnythingLLMService>();

// ViewModels y vistas como Transient: nueva instancia en cada navegacion
builder.Services.AddTransient<MainViewModel>();
builder.Services.AddTransient<MainPage>();
builder.Services.AddTransient<ChatViewModel>();
builder.Services.AddTransient<SettingsViewModel>();
builder.Services.AddTransient<SettingsPage>();
```

### Flujo de datos

```
Vista (XAML)
    |
    | Data Binding
    v
ViewModel (ObservableObject, CommunityToolkit.Mvvm)
    |
    | IAnythingLLMService
    v
AnythingLLMService (HttpClient + System.Text.Json)
    |
    | HTTP REST
    v
AnythingLLM (servidor local o Docker en puerto 3001)
```

---

## Modelos de dominio

### Workspace

Representa un espacio de trabajo en AnythingLLM.

| Propiedad | Tipo | Descripcion |
|---|---|---|
| Id | int | Identificador numerico interno |
| Name | string | Nombre visible del workspace |
| Slug | string | Identificador unico usado en las URLs de la API |
| OpenAiPrompt | string | System prompt configurado en el workspace |
| SimilarityThreshold | double | Umbral de similitud vectorial (0.0 a 1.0, por defecto 0.25) |
| ChatMode | string | Modo del workspace: "chat" o "query" |
| OpenAiHistory | int | Numero de turnos de historial que se incluyen en el contexto |

### Document

Documento indexado en un workspace.

| Propiedad | Tipo | Descripcion |
|---|---|---|
| Id | string | Identificador del documento |
| Title | string | Titulo del documento |
| Filename | string | Nombre del archivo |
| Location | string | Ruta relativa usada por la API de embeddings |
| DocPath | string | Ruta interna del documento en el servidor |
| DisplayTitle | string | Titulo calculado con fallbacks (Title > metadata > Filename) |
| EmbedLocation | string | Ruta efectiva para operaciones de update-embeddings |

### ChatMessage

Un mensaje del historial de chat.

| Propiedad | Tipo | Descripcion |
|---|---|---|
| Role | string | "user" o "assistant" |
| Content | string | Texto del mensaje |
| Sources | List de SourceChunk | Fragmentos de documento usados (solo en respuestas del asistente) |
| IsUser | bool | true si el rol es "user" |
| IsAssistant | bool | true si el rol es "assistant" |
| HasSources | bool | true si hay fuentes disponibles para mostrar |
| ShowSources | bool | Controla si el panel de fuentes esta visible en la UI |

### SourceChunk

Fragmento de documento devuelto por el motor RAG.

| Propiedad | Tipo | Descripcion |
|---|---|---|
| Title | string | Titulo del documento origen |
| Score | double | Puntuacion de similitud semantica (0.0 a 1.0) |
| Text | string | Texto del fragmento (puede incluir cabecera de metadatos interna) |
| Url | string | URL de origen si el documento proviene de una web |
| DocSource | string | Nombre de la fuente del documento |
| Metadata.Page | int nullable | Numero de pagina del fragmento si el documento tiene paginacion |
| CleanText | string | Texto limpio sin la cabecera de metadatos interna de AnythingLLM |
| ScoreLabel | string | Score formateado como porcentaje (ej. "78%") |

### ChatThread

Hilo de conversacion dentro de un workspace.

| Propiedad | Tipo | Descripcion |
|---|---|---|
| Id | string | Identificador del thread |
| Slug | string | Identificador unico para la API |
| Name | string | Nombre visible del thread |

---

## API REST utilizada

El servicio `AnythingLLMService` consume los siguientes endpoints de la API de AnythingLLM:

| Metodo | Endpoint | Descripcion |
|---|---|---|
| GET | /api/v1/workspaces | Listar todos los workspaces |
| POST | /api/v1/workspace/new | Crear un workspace nuevo |
| DELETE | /api/v1/workspace/{slug} | Eliminar un workspace |
| POST | /api/v1/workspace/{slug}/update | Actualizar nombre, system prompt o configuracion del workspace |
| GET | /api/v1/workspace/{slug} | Obtener datos del workspace, incluyendo documentos y threads |
| GET | /api/v1/documents | Listar todos los documentos del servidor (arbol global) |
| POST | /api/v1/document/upload | Subir un archivo local al servidor |
| POST | /api/v1/document/upload-link | Extraer y procesar el contenido de una URL |
| POST | /api/v1/workspace/{slug}/update-embeddings | Asignar o desasignar documentos del workspace |
| POST | /api/v1/workspace/{slug}/thread/new | Crear un nuevo thread |
| DELETE | /api/v1/workspace/{slug}/thread/{threadSlug} | Eliminar un thread |
| GET | /api/v1/workspace/{slug}/thread/{threadSlug}/chats | Obtener el historial de mensajes de un thread |
| POST | /api/v1/workspace/{slug}/chat | Enviar un mensaje sin thread (usado en modo query) |
| POST | /api/v1/workspace/{slug}/thread/{threadSlug}/chat | Enviar un mensaje en un thread especifico |

Todas las peticiones incluyen la cabecera `Authorization: Bearer {apiKey}` cuando se ha configurado una API Key.

---

## Dependencias

| Paquete | Version | Uso |
|---|---|---|
| Microsoft.Maui.Controls | 9.0 (via MauiVersion) | Framework multiplataforma |
| CommunityToolkit.Mvvm | 8.4.0 | MVVM con generacion automatica de codigo (ObservableProperty, RelayCommand) |
| Whisper.net | 1.7.5 | Transcripcion de audio a texto (voz a texto) |
| Whisper.net.Runtime | 1.7.5 | Runtime nativo de Whisper para la plataforma objetivo |
| Microsoft.Extensions.Logging.Debug | 9.0.5 | Logging en modo Debug |

---

## Plataformas soportadas

| Plataforma | Version minima |
|---|---|
| Windows | Windows 10 build 17763 (versión 1809) |
| Android | API 21 (Android 5.0) |
| iOS | iOS 15.0 |
| macOS | macOS 15.0 (Mac Catalyst) |

El archivo de proyecto está configurado como Single Project multitarget, lo que significa que el mismo codigo base genera los binarios para todas las plataformas.

---

## Solución de problemas

### La app muestra "Error HTTP" o la lista de workspaces aparece vacía

- Comprueba que AnythingLLM está en ejecucion. Abre un navegador y accede a http://localhost:3001 para verificarlo.
- Verifica que la URL configurada en la app coincide exactamente con la dirección del servidor.
- Si hay un cortafuegos o regla de red entre la app y el servidor, asegúrate de que el puerto 3001 (o el que hayas configurado) está abierto.

### "Error: Acceso denegado. Revisa tu API Key"

- La API Key introducida en Configuracion no es válida o ha expirado.
- Si no configuraste autenticación en AnythingLLM, deja el campo API Key vacío en la app.

### Los documentos no aparecen en el explorador de archivos después de subirlos

- AnythingLLM necesita unos segundos para vectorizar el documento. La app espera 2 segundos antes de refrescar, pero en documentos grandes puede tardar más.
- Pulsa el botón de actualizar en la cabecera del panel de archivos para forzar la recarga.

### El modo Query siempre responde "No he encontrado información relevante"

- El filtro client-side requiere que al menos una fuente tenga un score mayor o igual a 0.55. Esto significa que la pregunta no es lo suficientemente similar semánticamente a ningun fragmento de tus documentos.
- Reformula la pregunta usando términos y vocabulario más cercanos al texto de los documentos.
- Asegúrate de que el documento que contiene la respuesta está correctamente asignado al workspace (aparece en el explorador de archivos).
- Comprueba en AnythingLLM que el modelo de embeddings está configurado y funcionando correctamente.

### El botón "Ver fuentes" no aparece en las respuestas

- Las fuentes solo se muestran si el LLM devolvió chunks documentales junto con la respuesta.
- En modo "chat" con preguntas generales que no requieren búsqueda documental, AnythingLLM puede no devolver fuentes.
- En modo "query" siempre se intenta la búsqueda documental.

### Error al compilar para iOS o macOS

- La compilacion para iOS y macOS requiere un agente Mac con Xcode instalado.
- Para desarrollo en Windows, usa los targets `net9.0-windows10.0.19041.0` o `net9.0-android`.
