# Práctica Unidad 5: Servicios Web SOAP y RESTful en 6 Lenguajes

Implementación completa, publicada y documentada de servicios web **RESTful (JSON + OpenAPI/Swagger + JWT/RBAC)** y **SOAP 1.1 (XML + WSDL 1.1 + AuthHeader)** orientados a un problema real común: **TechStore — Sistema de Gestión de Inventario y Cotizaciones**.

---

## Arquitectura del Proyecto

| # | Categoría | Lenguaje | Stack RESTful / SOAP | Puerto(s) | Directorio |
|---|-----------|----------|----------------------|-----------|------------|
| 1 | Software Libre | **Java** | Jakarta REST (JAX-RS / Jersey) + JAX-WS (`Endpoint.publish`) | `8081` / `8082` | `01-java/` |
| 2 | Software Libre | **Python** | FastAPI (Swagger `/docs`) + WSGI SOAP + Zeep | `8083` / `8084` | `02-python/` |
| 3 | Software Libre | **PHP** | Slim 4 + PHP `SoapServer` / `SoapClient` | `8085` | `03-php/` |
| 4 | Software Libre | **Ruby** | Sinatra 4 + SOAP/WSDL + Savon | `8086` | `04-ruby/` |
| 5 | Propietario | **C# / .NET** | ASP.NET Core Web API + Swagger + SOAP/WSDL | `8087` | `05-csharp-dotnet/` |
| 6 | Propietario | **Visual Basic .NET** | ASP.NET Core Web API + Swagger + SOAP/WSDL | `8088` | `06-vb-dotnet/` |

---

## Documentación y Artefactos Incluidos

- **Marco teórico SOAP vs RESTful**: `docs/01-marco-teorico-soap-rest.md`
- **Especificación OpenAPI 3.0 (Swagger)**: `docs/02-especificacion-openapi.yaml`
- **Contrato WSDL 1.1 (SOAP)**: `docs/03-contrato-inventario.wsdl`
- **Seguridad, autenticación y mapa de puertos**: `docs/04-seguridad-y-despliegue.md`
- **Comparativa técnica entre los 6 lenguajes**: `docs/05-comparativa-tecnica.md`
- **Ejemplos de pruebas con cURL, Postman y SoapUI**: `docs/06-pruebas-curl-postman-soapui.md`
- **Colección Postman importable (REST + SOAP)**: `postman/TechStore_WebServices.postman_collection.json`

---

## Credenciales de Prueba

- **RESTful (`POST /api/v1/auth/login`)**:
  - Administrador (CRUD completo): `admin` / `admin123`
  - Consulta (solo `GET`): `viewer` / `viewer123`
- **SOAP (`<inv:AuthHeader>`)**:
  - `ApiKey`: `SOAP-SECRET-KEY-2026`
  - `Usuario`: `admin` (lectura y escritura) o `viewer` (solo lectura)
