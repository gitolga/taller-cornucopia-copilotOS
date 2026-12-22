## Arquitectura del Sistema (Modelo C4)
 
Esta sección documenta la arquitectura de la solución **Lab_OIDC_PKCE_Web** utilizando la metodología **C4** mediante diagramas como código (**Mermaid.js**).
 
### Nivel 1: Diagrama de Contexto del Sistema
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
 
### Nivel 2: Diagrama de Contenedores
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
