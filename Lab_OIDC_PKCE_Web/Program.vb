Imports System.Net
Imports System.Net.Http
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Globalization
Imports Microsoft.AspNetCore.Builder
Imports Microsoft.AspNetCore.Http

Module Program
    Private ClienteStateActual As String = ""
    Private ClienteCodeVerifierActual As String = ""

    Sub Main(args As String())
        Dim builder = WebApplication.CreateBuilder(args)
        Dim app = builder.Build()

        ' Pantalla inicial
        app.MapGet("/", Async Function(context As HttpContext)
                            Dim totalComentarios As Integer = OIDC_Vulnerable.ContarRegistros()
                            context.Response.ContentType = "text/html; charset=utf-8"
                            Await context.Response.WriteAsync(GenerarHtml("JPerez", "", totalComentarios))
                        End Function)

        app.MapGet("/benchmark", Async Function(context As HttpContext)
                                     Const cantidadComentarios As Integer = 25000
                                     Dim comentarios As New List(Of String)(cantidadComentarios)

                                     For indice As Integer = 1 To cantidadComentarios
                                         comentarios.Add($"Comentario de prueba número {indice}")
                                     Next

                                     OIDC_Vulnerable.GenerarReporteSinOptimizar(comentarios)
                                     OIDC_Vulnerable.GenerarReporteOptimizado(comentarios)

                                     GC.Collect()
                                     GC.WaitForPendingFinalizers()
                                     GC.Collect()

                                     Dim reloj As Stopwatch = Stopwatch.StartNew()
                                     Dim memoriaInicial As Long = GC.GetAllocatedBytesForCurrentThread()
                                     Dim reporteSinOptimizar As String = OIDC_Vulnerable.GenerarReporteSinOptimizar(comentarios)
                                     Dim memoriaSinOptimizar As Long = GC.GetAllocatedBytesForCurrentThread() - memoriaInicial
                                     reloj.Stop()
                                     Dim tiempoSinOptimizar As Long = reloj.ElapsedMilliseconds

                                     GC.Collect()
                                     GC.WaitForPendingFinalizers()
                                     GC.Collect()

                                     reloj = Stopwatch.StartNew()
                                     memoriaInicial = GC.GetAllocatedBytesForCurrentThread()
                                     Dim reporteLento As String = OIDC_Vulnerable.GenerarReporteOptimizado(comentarios)
                                     Dim memoriaLento As Long = GC.GetAllocatedBytesForCurrentThread() - memoriaInicial
                                     reloj.Stop()
                                     Dim tiempoLento As Long = reloj.ElapsedMilliseconds

                                     Dim html As String = $"<!DOCTYPE html>
        <html>
        <head><title>Benchmark de generación de reportes</title></head>
        <body style='font-family: Arial; margin: 30px;'>
            <h2>Benchmark de generación de reportes</h2>
            <p>Medición en ejecución con <b>{cantidadComentarios:N0}</b> comentarios de prueba.</p>
            <table border='1' cellpadding='8' cellspacing='0'>
                <thead>
                    <tr><th>Implementación</th><th>Tiempo (ms)</th><th>Memoria asignada (KB)</th><th>Resultado (caracteres)</th></tr>
                </thead>
                <tbody>
                    <tr><td>GenerarReporteSinOptimizar</td><td>{tiempoSinOptimizar}</td><td>{(memoriaSinOptimizar / 1024.0).ToString("F2", CultureInfo.InvariantCulture)}</td><td>{reporteSinOptimizar.Length}</td></tr>
                    <tr><td>GenerarReporteOptimizado</td><td>{tiempoLento}</td><td>{(memoriaLento / 1024.0).ToString("F2", CultureInfo.InvariantCulture)}</td><td>{reporteLento.Length}</td></tr>
                </tbody>
            </table>
            <p><a href='/'>Volver al laboratorio</a></p>
        </body>
        </html>"

                                     context.Response.ContentType = "text/html; charset=utf-8"
                                     Await context.Response.WriteAsync(html)
                                 End Function)

        ' --- 1. INICIAR LOGIN OIDC VULNERABLE (Sin PKCE) ---
        app.MapPost("/iniciar-vulnerable", Async Function(context As HttpContext)
                                               Dim form = Await context.Request.ReadFormAsync()
                                               Dim usuario As String = form("usuario").ToString()
                                               Dim code = OIDC_Vulnerable.EmitirCodigoVulnerable(usuario)

                                               Dim html As String
                                               If code Is Nothing Then
                                                   html = $"<p style='color:red;'>El usuario <b>{WebUtility.HtmlEncode(usuario)}</b> no existe en <code>dbo.VE5_Comentarios</code>.</p>"
                                               Else
                                                   html = $"<div style='border:1px solid #d9534f; padding:15px;'>
                                                       <h3 style='color:#d9534f;'>[VULNERABLE] Endpoint /authorize devolvió el Code sin PKCE</h3>
                                                       <p>Usuario validado en <code>CornucopiaLabsDB</code>: <b>{WebUtility.HtmlEncode(usuario)}</b></p>
                                                       <p>URL de retorno interceptable: <code>/callback?code={code}</code></p>
                                                       <form method='post' action='/canjear-vulnerable'>
                                                           <input type='hidden' name='code' value='{code}' />
                                                           <button type='submit' style='background:#d9534f; color:white; padding:8px 14px; border:none; cursor:pointer;'>Simular Atacante: Canjear Code robado en /token</button>
                                                       </form>
                                                   </div>"
                                               End If

                                               context.Response.ContentType = "text/html; charset=utf-8"
                                               Await context.Response.WriteAsync(GenerarHtml(usuario, html))
                                           End Function)

        app.MapPost("/canjear-vulnerable", Async Function(context As HttpContext)
                                               Dim form = Await context.Request.ReadFormAsync()
                                               Dim code As String = form("code").ToString()
                                               Dim token = OIDC_Vulnerable.CanjearTokenVulnerable(code)

                                               Dim res As String = If(token IsNot Nothing,
                                                   $"<div style='background:#f2dede; padding:12px; color:#a94442;'><b>¡VULNERABILIDAD EXPLOTADA!</b> El atacante canjeó el código interceptado y obtuvo el token: <code>{token}</code></div>",
                                                   "<p>Código inválido o ya utilizado.</p>")

                                               context.Response.ContentType = "text/html; charset=utf-8"
                                               Await context.Response.WriteAsync(GenerarHtml("JPerez", res))
                                           End Function)

        ' --- 2. INICIAR LOGIN OIDC SUBSANADO (Con PKCE + State) ---
        app.MapPost("/iniciar-pkce", Async Function(context As HttpContext)
                                         Dim form = Await context.Request.ReadFormAsync()
                                         Dim usuario As String = form("usuario").ToString()

                                         ' Cliente crea el secreto code_verifier y su hash SHA-256 (code_challenge)
                                         ClienteCodeVerifierActual = OIDC_Subsanado.GenerarCodeVerifier()
                                         Dim challenge = OIDC_Subsanado.GenerarCodeChallenge(ClienteCodeVerifierActual)
                                         ClienteStateActual = Guid.NewGuid().ToString("N").Substring(0, 10)

                                         Dim code = OIDC_Subsanado.EmitirCodigoConPKCE(usuario, challenge)

                                         Dim html As String
                                         If code Is Nothing Then
                                             html = $"<p style='color:red;'>El usuario <b>{WebUtility.HtmlEncode(usuario)}</b> no existe en <code>dbo.VE5_Comentarios</code>.</p>"
                                         Else
                                             html = $"<div style='border:1px solid #5cb85c; padding:15px;'>
                                                 <h3 style='color:#5cb85c;'>[SUBSANADO] Endpoint /authorize devolvió Code vinculado a PKCE</h3>
                                                 <ul>
                                                     <li><b>Usuario (CornucopiaLabsDB):</b> {WebUtility.HtmlEncode(usuario)}</li>
                                                     <li><b>Code emitido:</b> <code>{code}</code></li>
                                                     <li><b>State (Anti-CSRF):</b> <code>{ClienteStateActual}</code></li>
                                                     <li><b>Code Challenge (SHA-256 enviado al IdP):</b> <code>{challenge}</code></li>
                                                     <li><b>Code Verifier (secreto retenido por el Cliente):</b> <code>{ClienteCodeVerifierActual}</code></li>
                                                 </ul>
                                                 <form method='post' action='/canjear-pkce' style='display:inline;'>
                                                     <input type='hidden' name='code' value='{code}' />
                                                     <input type='hidden' name='state' value='{ClienteStateActual}' />
                                                     <input type='hidden' name='verifier' value='{ClienteCodeVerifierActual}' />
                                                     <button type='submit' style='background:#5cb85c; color:white; padding:8px 14px; border:none; cursor:pointer;'>Cliente Legítimo: Canjear en /token con Verifier Real</button>
                                                 </form>
                                                 <form method='post' action='/canjear-pkce' style='display:inline; margin-left:10px;'>
                                                     <input type='hidden' name='code' value='{code}' />
                                                     <input type='hidden' name='state' value='{ClienteStateActual}' />
                                                     <input type='hidden' name='verifier' value='SECRET_FALSO_DEL_ATACANTE' />
                                                     <button type='submit' style='background:#f0ad4e; color:black; padding:8px 14px; border:none; cursor:pointer;'>Simular Atacante: Canjear en /token sin Verifier</button>
                                                 </form>
                                             </div>"
                                         End If

                                         context.Response.ContentType = "text/html; charset=utf-8"
                                         Await context.Response.WriteAsync(GenerarHtml(usuario, html))
                                     End Function)

        app.MapPost("/canjear-pkce", Async Function(context As HttpContext)
                                         Dim form = Await context.Request.ReadFormAsync()
                                         Dim code As String = form("code").ToString()
                                         Dim stateRecibido As String = form("state").ToString()
                                         Dim verifierRecibido As String = form("verifier").ToString()

                                         If stateRecibido <> ClienteStateActual Then
                                             context.Response.ContentType = "text/html; charset=utf-8"
                                             Await context.Response.WriteAsync(GenerarHtml("JPerez", "<p style='color:red;'><b>BLOQUEADO (CSRF):</b> Parámetro state inválido.</p>"))
                                             Return
                                         End If

                                         Dim token = OIDC_Subsanado.CanjearTokenConPKCE(code, verifierRecibido)
                                         Dim res As String = If(token IsNot Nothing,
                                             $"<div style='background:#dff0d8; padding:12px; color:#3c763d;'><b>AUTENTICACIÓN SEGURA EXITOSA:</b> SHA256(verifier) coincide con challenge. Token emitido: <code>{token}</code></div>",
                                             "<div style='background:#fcf8e3; padding:12px; color:#8a6d3b;'><b>ATAQUE BLOQUEADO POR PKCE:</b> El servidor rechazó el canje porque el <code>code_verifier</code> no coincide con el <code>code_challenge</code> inicial.</div>")

                                         context.Response.ContentType = "text/html; charset=utf-8"
                                         Await context.Response.WriteAsync(GenerarHtml("JPerez", res))
                                     End Function)

        app.Run()
    End Sub
    'Private Function GenerarHtml(usuarioVal As String, contenido As String) As String
    '    Return $"<!DOCTYPE html>
    '    <html>
    '    <head><title>Lab OIDC + PKCE - CornucopiaLabsDB</title></head>
    '    <body style='font-family: Arial; margin: 30px;'>
    '        <h2>Laboratorio Web: Autenticación OIDC y Protección PKCE</h2>
    '        <p>Ingresa un usuario existente en <code>CornucopiaLabsDB</code> (ej. <b>JPerez</b> o <b>Cgarcia</b>):</p>
    '        <form method='post'>
    '            <input type='text' name='usuario' value='{WebUtility.HtmlEncode(usuarioVal)}' style='padding:7px; width:200px;' required />
    '            <button type='submit' formaction='/iniciar-vulnerable' style='background:#d9534f; color:white; padding:8px 14px; border:none; cursor:pointer;'>1. Login OIDC (VULNERABLE)</button>
    '            <button type='submit' formaction='/iniciar-pkce' style='background:#5cb85c; color:white; padding:8px 14px; border:none; cursor:pointer;'>2. Login OIDC + PKCE (SUBSANADO)</button>
    '        </form>
    '        <div style='margin-top:20px;'>
    '            {contenido}
    '        </div>
    '    </body>
    '    </html>"
    'End Function

    Private Function GenerarHtml(usuarioVal As String, contenido As String, Optional totalComentarios As Integer = -1) As String
        Dim resumenComentarios As String = ""

        If totalComentarios >= 0 Then
            resumenComentarios = $"<p><b>Total de comentarios registrados:</b> {totalComentarios}</p>"
        End If

        Return $"<!DOCTYPE html>
        <html>
        <head><title>Lab OIDC + PKCE - CornucopiaLabsDB</title></head>
        <body style='font-family: Arial; margin: 30px;'>
            <h2>Laboratorio Web: Autenticación OIDC y Protección PKCE</h2>
            {resumenComentarios}
            <p>Ingresa un usuario existente en <code>CornucopiaLabsDB</code> (ej. <b>JPerez</b> o <b>Cgarcia</b>):</p>
            <form method='post'>
                <input type='text' name='usuario' value='{WebUtility.HtmlEncode(usuarioVal)}' style='padding:7px; width:200px;' required />
                <button type='submit' formaction='/iniciar-vulnerable' style='background:#d9534f; color:white; padding:8px 14px; border:none; cursor:pointer;'>1. Login OIDC (VULNERABLE)</button>
                <button type='submit' formaction='/iniciar-pkce' style='background:#5cb85c; color:white; padding:8px 14px; border:none; cursor:pointer;'>2. Login OIDC + PKCE (SUBSANADO)</button>
            </form>
            <div style='margin-top:20px;'>
                {contenido}
            </div>
        </body>
        </html>"
    End Function
End Module


