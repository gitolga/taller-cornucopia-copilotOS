Imports Lab_OIDC_PKCE_Web
Imports Microsoft.VisualStudio.TestTools.UnitTesting

<TestClass>
Public Class BuscarAutorInseguroTests

    <TestMethod>
    Public Sub BuscarAutorInseguro_ConId10_SeEjecutaSinExcepcion()
        Call OIDC_Vulnerable.BuscarAutorInseguro("10")
    End Sub

    <TestMethod>
    Public Sub BuscarAutorInseguro_ConEntradaSqlInjection_DevuelveNothing()
        Dim resultado As String = OIDC_Vulnerable.BuscarAutorInseguro("1 OR 1=1")

        Assert.IsNull(resultado)
    End Sub

End Class
