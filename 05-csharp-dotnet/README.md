# 05 - C# / .NET (Tecnología Propietaria): ASP.NET Core Web API + SOAP/WSDL

## Stack
- **RESTful**: ASP.NET Core Minimal APIs sobre servidor **Kestrel** en puerto `8087`, con autenticación JWT HS256, RBAC y documentación OpenAPI/Swagger (`/swagger`).
- **SOAP**: Endpoint SOAP 1.1 (`/soap`) y contrato WSDL 1.1 (`/soap?wsdl`) con validación de `AuthHeader` y respuestas `SOAP Fault`.
- **Cliente**: Aplicación de consola .NET con `HttpClient` consumiendo REST (JSON) y SOAP (XML).

## Ejecución
```powershell
# Terminal 1: Servidor C# (.NET 10)
cd "05-csharp-dotnet\Server"
dotnet run

# Terminal 2: Cliente C# (puede apuntar a cualquier puerto, por defecto 8087)
cd "05-csharp-dotnet\Client"
dotnet run
```
