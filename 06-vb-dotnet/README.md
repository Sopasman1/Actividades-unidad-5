# 06 - Visual Basic .NET (Tecnología Propietaria): ASP.NET Core + SOAP/WSDL

## Stack
- **RESTful**: ASP.NET Core Web API en **Visual Basic .NET** sobre servidor **Kestrel** (puerto `8088`), con autenticación JWT HS256, RBAC y Swagger UI (`/swagger`).
- **SOAP**: Endpoint SOAP 1.1 (`/soap`) y contrato WSDL 1.1 (`/soap?wsdl`) con `XDocument` y `AuthHeader`.
- **Cliente**: Aplicación de consola VB.NET con `HttpClient` consumiendo REST (JSON) y SOAP (XML).

## Ejecución
```powershell
# Terminal 1: Servidor VB.NET (.NET 10)
cd "06-vb-dotnet\Server"
dotnet run

# Terminal 2: Cliente VB.NET (por defecto apunta a :8088)
cd "06-vb-dotnet\Client"
dotnet run
```
