## Arquitectura del Sistema (Modelo C4)
 
Esta sección documenta la arquitectura completa de la solución **Lab_OIDC_PKCE_Web** utilizando los cuatro niveles de abstracción de la metodología **C4** mediante diagramas como código (**Mermaid.js**).
 
### Nivel 1: Diagrama de Contexto del Sistema (C1)
Muestra la interacción de alto nivel entre los actores, el sistema principal y los servicios externos de identidad y almacenamiento.
 
```mermaid
C4Context
    title Diagrama de Contexto - Sistema Lab_OIDC_PKCE_Web
 
    Person(usuario, "Usuario / Estudiante", "Consulta registros de autores y ejecuta pruebas de seguridad.")
    System(sistemaWeb, "Lab_OIDC_PKCE_Web", "Aplicación web en VB.NET 9 con controles de seguridad contra inyección SQL y autenticación OIDC.")
    System_Ext(idp, "Proveedor de Identidad (OIDC)", "Gestiona la autenticación de usuarios mediante flujo Authorization Code + PKCE.")
    SystemDb(sqlServer, "SQL Server (CornucopiaLabsDB)", "Almacena la información de autores y procedimientos almacenados.")
 
    Rel(usuario, sistemaWeb, "Interactúa mediante navegador web", "HTTPS")
    Rel(sistemaWeb, idp, "Autentica usuarios y valida tokens", "OIDC / PKCE")
    Rel(sistemaWeb, sqlServer, "Consulta datos mediante parámetros tipados", "TDS / SqlClient")
```
 
---
 
### Nivel 2: Diagrama de Contenedores (C2)
Detalla las unidades ejecutables, capas de validación y almacenes de datos que conforman internamente la solución.
 
```mermaid
C4Container
    title Diagrama de Contenedores - Lab_OIDC_PKCE_Web
 
    Person(usuario, "Usuario", "Ingresa parámetros de búsqueda desde el navegador.")
 
    Container_Boundary(c1, "Solución .NET 9 (Windows)") {
        Container(webApp, "Aplicación Web", "Visual Basic .NET 9", "Recibe las peticiones HTTP, sanitiza entradas con Integer.TryParse y renderiza la interfaz.")
        Container(testSuite, "Suite de Pruebas", "MSTest / .NET 9", "Ejecuta pruebas unitarias aisladas (seguridad SQLi) y pruebas de integración.")
    }
 
    ContainerDb(db, "Base de Datos Relacional", "SQL Server / LocalDB", "Base de datos CornucopiaLabsDB con procedimientos almacenados parametrizados.")
 
    Rel(usuario, webApp, "Envía ID de autor", "HTTPS / POST")
    Rel(webApp, db, "Ejecuta Procedimiento Almacenado", "Microsoft.Data.SqlClient")
    Rel(testSuite, webApp, "Valida reglas de negocio y bloqueos", "Referencias de proyecto")
```
 
---
 
### Nivel 3: Diagrama de Componentes (C3)
Descompone el interior de la aplicación web en sus módulos funcionales, separando la presentación UX accesible, la validación de seguridad y el acceso a datos.
 
```mermaid
C4Component
    title Diagrama de Componentes - Aplicación Web Lab_OIDC_PKCE_Web
 
    Person(usuario, "Usuario", "Navegador Web")
 
    Container_Boundary(webBoundary, "Proyecto Lab_OIDC_PKCE_Web (VB.NET 9)") {
        Component(uiUx, "Vista UX Segura", "BuscarAutorPage.RenderizarHtml", "Renderiza formulario HTML5/Bootstrap 5 con atributos ARIA y bloqueo de doble envío.")
        Component(ctrlSeguridad, "Controlador de Validación", "BuscarAutorPage.BuscarAutorSeguro", "Valida entrada con TryParse, codifica salidas (HtmlEncode) y oculta excepciones técnicas.")
        Component(dalRepo, "Repositorio de Datos", "OIDC_Vulnerable", "Gestiona la conexión SqlConnection y ejecuta el procedimiento almacenado parametrizado.")
    }
 
    ContainerDb(db, "CornucopiaLabsDB", "SQL Server", "Tabla de autores y SP dbo.VE5_BuscarAutorPorId.")
 
    Rel(usuario, uiUx, "Solicita formulario", "HTTP GET /")
    Rel(uiUx, ctrlSeguridad, "Envía ID en formato JSON", "HTTP POST /buscar-autor")
    Rel(ctrlSeguridad, dalRepo, "Invoca BuscarAutorInseguro(id)", "Llamada interna")
    Rel(dalRepo, db, "Ejecuta SP con parámetro tipado", "SqlCommand")
```
 
---
 
### Nivel 4: Diagrama de Código (C4)
Representa el detalle estructural a nivel de clases, propiedades, métodos y relaciones reales implementadas en Visual Basic .NET 9 y MSTest.
 
```mermaid
classDiagram
    class BuscarAutorPage {
        +RenderizarHtml()\$ String
        +BuscarAutorSeguro(idComentarioTexto As String)\$ ResultadoBusquedaAutor
    }
 
    class ResultadoBusquedaAutor {
        +Boolean Correcto
        +String Mensaje
        +String Autor
    }
 
    class OIDC_Vulnerable {
        +BuscarAutorInseguro(idComentario As String)\$ String
    }
 
    class OIDC_VulnerableTests {
        +BuscarAutorInseguro_IdDiez_EjecutaSinError()
        +BuscarAutorInseguro_InyeccionSql_DevuelveNothingSinConsultarLaBaseDeDatos()
    }
 
    BuscarAutorPage ..> ResultadoBusquedaAutor : retorna
    BuscarAutorPage --> OIDC_Vulnerable : invoca validación y consulta
    OIDC_VulnerableTests ..> OIDC_Vulnerable : verifica seguridad SQLi
```

### Diagrama de Secuencia: Búsqueda Segura de Autor

```mermaid
sequenceDiagram
    actor Usuario
    participant Web as Interfaz Web
    participant Ruta as HTTP / Program.vb
    participant Pagina as BuscarAutorPage
    participant Validacion as Integer.TryParse
    participant OIDC as OIDC_Vulnerable
    participant SQL as SQL Server

    Usuario->>Ruta: GET /
    Ruta->>Pagina: RenderizarHtml()
    Pagina-->>Web: HTML del formulario
    Web-->>Usuario: Presenta el formulario accesible

    Usuario->>Web: Ingresa el ID y envía el formulario
    Web->>Web: Valida type=number, min=1 y required
    Web->>Web: Deshabilita el botón para evitar envíos duplicados
    Web->>Ruta: POST /buscar-autor (idAutor)
    Ruta->>Pagina: BuscarAutorSeguro(idAutor)
    Pagina->>Validacion: Integer.TryParse(idAutor, ...)

    alt ID inválido o menor que 1
        Validacion-->>Pagina: Fallo de conversión o ID no positivo
        Pagina->>Pagina: Prepara mensaje de validación
        Pagina-->>Ruta: Renderiza HTML con estado de advertencia
    else ID válido
        Validacion-->>Pagina: ID entero positivo
        Pagina->>OIDC: BuscarAutorInseguro(ID convertido a texto)
        OIDC->>Validacion: Integer.TryParse(idComentario, ...)
        Validacion-->>OIDC: ID entero
        OIDC->>SQL: Ejecuta dbo.VE5_BuscarAutorPorId(@Id INT)
        Note over OIDC,SQL: CommandType.StoredProcedure; SqlConnection y SqlCommand se liberan con Using

        alt Autor encontrado
            SQL-->>OIDC: Valor Autor
            OIDC-->>Pagina: Nombre del autor
            Pagina->>Pagina: Codifica el mensaje con HtmlEncode
            Pagina-->>Ruta: Renderiza HTML con estado de éxito
        else No existe el ID o Autor es NULL
            SQL-->>OIDC: Sin resultado
            OIDC-->>Pagina: Nothing
            Pagina->>Pagina: Prepara mensaje amigable de no encontrado
            Pagina-->>Ruta: Renderiza HTML con estado de advertencia
        else Error de SQL
            SQL-->>OIDC: SqlException
            OIDC->>OIDC: Devuelve mensaje genérico sin detalles técnicos
            OIDC-->>Pagina: Mensaje de consulta fallida
            Pagina->>Pagina: Codifica el mensaje con HtmlEncode
            Pagina-->>Ruta: Renderiza HTML con estado de error
        end
    end

    Ruta-->>Web: Respuesta HTML (text/html; charset=utf-8)
    Web-->>Usuario: Anuncia el estado accesible y muestra el resultado