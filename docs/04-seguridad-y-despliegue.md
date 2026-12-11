# Configuración de Seguridad, Puertos y Despliegue

## 1. Mecanismos de Autenticación y Autorización

### A. APIs RESTful (JWT Bearer + RBAC)
Todas las implementaciones RESTful protegen las rutas `/api/v1/productos*` mediante **JSON Web Tokens (JWT)** firmados con **HMAC-SHA256 (`HS256`)**:

1. **Autenticación (`POST /api/v1/auth/login`)**:
   - Usuarios precargados para pruebas:
     - `admin` / `admin123` -> Rol: `admin` (acceso total: `GET`, `POST`, `PUT`, `PATCH`, `DELETE`).
     - `viewer` / `viewer123` -> Rol: `viewer` (solo lectura: `GET`).
   - El servidor emite un token firmado con secreto compartido (`TECHSTORE_JWT_SECRET`, valor por defecto en práctica: `TechStore-Super-Secret-Key-2026-Unidad5!`) con vigencia de 1 hora (`exp`).
2. **Autorización (RBAC)**:
   - Encabezado requerido: `Authorization: Bearer <token>`.
   - Si falta el token o la firma/expiración es inválida -> `401 Unauthorized`.
   - Si un usuario con rol `viewer` intenta `POST`, `PUT`, `PATCH` o `DELETE` -> `403 Forbidden`.

### B. Servicios SOAP (SOAP Header `AuthHeader` / WS-Security simplificado)
Los servicios SOAP exigen credenciales en el encabezado XML `<soapenv:Header>` (o en su defecto, encabezado HTTP `X-SOAP-API-Key` como respaldo interoperable):

```xml
<soapenv:Header>
  <inv:AuthHeader xmlns:inv="http://techstore.example.com/soap/inventario">
    <inv:ApiKey>SOAP-SECRET-KEY-2026</inv:ApiKey>
    <inv:Usuario>admin</inv:Usuario>
  </inv:AuthHeader>
</soapenv:Header>
```

- Operaciones de lectura (`ConsultarStock`, `CalcularCotizacion`): requieren `ApiKey` válida (`SOAP-SECRET-KEY-2026`) y cualquier usuario registrado (`admin` o `viewer`).
- Operaciones de escritura (`RegistrarMovimientoStock`): requieren `ApiKey` válida y usuario con rol `admin`. En caso de fallo se devuelve un **`SOAP Fault`** con `faultcode: soapenv:Client.Unauthorized` o `soapenv:Client.Forbidden` y código HTTP `401`/`403`/`500` según estándar SOAP 1.1.

> **Recomendación para producción**: Publicar siempre detrás de un proxy inverso (Nginx, Caddy, IIS o API Gateway) con **TLS 1.3 (HTTPS)**, rotación de secretos mediante variables de entorno/vault, limitación de tasa (*rate limiting*) y CORS restringido a orígenes confiables.

---

## 2. Mapa de Puertos, Rutas y Servidores Web

Cada lenguaje se ha configurado en un puerto distinto para poder ejecutarse simultáneamente en el mismo servidor sin colisiones:

| # | Lenguaje | Servidor Web Embebido | Puerto REST | Endpoint REST | Endpoint OpenAPI/Swagger | Endpoint SOAP / WSDL |
|---|----------|-----------------------|-------------|---------------|--------------------------|----------------------|
| 1 | **Java** | Grizzly HTTP + JDK `HttpServer` (JAX-WS) | `8081` | `http://localhost:8081/api/v1/productos` | `http://localhost:8081/openapi.yaml` | `http://localhost:8082/soap/inventario?wsdl` |
| 2 | **Python** | Uvicorn (ASGI) + Werkzeug/WSGI | `8083` | `http://localhost:8083/api/v1/productos` | `http://localhost:8083/docs` | `http://localhost:8084/soap?wsdl` |
| 3 | **PHP** | PHP Built-in Server / Apache / Nginx+FPM | `8085` | `http://localhost:8085/api/v1/productos` | `http://localhost:8085/openapi.yaml` | `http://localhost:8085/soap.php?wsdl` |
| 4 | **Ruby** | Puma / WEBrick (Rack) | `8086` | `http://localhost:8086/api/v1/productos` | `http://localhost:8086/openapi.yaml` | `http://localhost:8086/soap?wsdl` |
| 5 | **C# / .NET** | Kestrel (ASP.NET Core) | `8087` | `http://localhost:8087/api/v1/productos` | `http://localhost:8087/swagger` | `http://localhost:8087/soap?wsdl` |
| 6 | **Visual Basic .NET** | Kestrel (ASP.NET Core) | `8088` | `http://localhost:8088/api/v1/productos` | `http://localhost:8088/swagger` | `http://localhost:8088/soap?wsdl` |
