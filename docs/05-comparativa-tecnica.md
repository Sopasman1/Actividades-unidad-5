# Comparativa Técnica: Desarrollo y Consumo de Servicios SOAP y RESTful en 6 Lenguajes

## 1. Matriz Comparativa General

| Criterio | **Java** (Software Libre) | **Python** (Software Libre) | **PHP** (Software Libre) | **Ruby** (Software Libre) | **C# / .NET** (Propietario) | **Visual Basic .NET** (Propietario) |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **Stack RESTful** | Jakarta REST (JAX-RS / Jersey + Grizzly) | FastAPI + Pydantic + Uvicorn | Slim 4 + PSR-7 | Sinatra 4 + Puma | ASP.NET Core Minimal APIs + Kestrel | ASP.NET Core Minimal APIs + Kestrel |
| **Stack SOAP** | Jakarta XML Web Services (JAX-WS) | WSGI SOAP + Zeep (cliente) | Extensión nativa `ext-soap` (`SoapServer`/`SoapClient`) | Rack/Nokogiri SOAP + Savon (cliente) | ASP.NET Core SOAP/WSDL (`XDocument` / CoreWCF) | ASP.NET Core SOAP/WSDL (`XDocument` / CoreWCF) |
| **Tipado** | Estático fuerte | Dinámico con *type hints* validados (Pydantic) | Dinámico con `strict_types=1` opcional | Dinámico puro | Estático fuerte + *records* inmutables | Estático fuerte (`Option Strict On`) |
| **OpenAPI / Swagger** | Requiere anotaciones adicionales (MicroProfile / Swagger) | **Nativo y automático** (`/docs`, `/openapi.json`) | Manual o mediante anotaciones (`swagger-php`) | Manual (`openapi.yaml`) | Excelente soporte (`Microsoft.AspNetCore.OpenApi` / Swashbuckle) | Compatible con ecosistema ASP.NET Core OpenAPI |
| **Generación WSDL** | **Automática** desde `@WebService` (code-first) | Requiere librería (Spyne) o contrato WSDL explícito | **Contract-first** nativo (`new SoapServer($wsdl)`) | Contract-first o gema WashOut | Contract-first o automático con CoreWCF | Contract-first o automático con WCF/CoreWCF |
| **Verbosidad / Sintaxis** | Alta (clases, interfaces, anotaciones) | Muy baja (concisa y expresiva) | Media-baja (directa para web) | Muy baja (DSL elegante en Sinatra) | Baja-media (muy limpia con Minimal APIs) | Media-alta (palabras clave explícitas `Function`/`End Function`) |
| **Rendimiento HTTP** | Muy alto (JVM JIT + Grizzly/Netty) | Alto en I/O asíncrono (ASGI/Uvicorn), limitado en CPU (GIL) | Medio-alto (PHP-FPM + OPcache) | Medio (Puma multi-hilo, limitado por GVL) | **Muy alto** (Kestrel + JIT/AOT en .NET 10) | **Muy alto** (mismo runtime CLR/Kestrel que C#) |
| **Consumo Cliente SOAP** | Proxy tipado dinámico (`Service.create` + interfaz) | **Zeep**: excelente introspección WSDL y validación XSD | **`SoapClient`**: nativo, cero dependencias externas | **Savon**: DSL idiomático basado en hashes Ruby | `HttpClient` / `svcutil` / `dotnet-svcutil` | `HttpClient` / `dotnet-svcutil` |
| **Seguridad** | Madura (Jakarta Security, WS-Security en CXF/Metro) | Muy sencilla en REST (Depends/OAuth2/JWT); manual en SOAP | Rápida en JWT/HMAC; `SoapHeader` nativo en SOAP | Sencilla con helpers/Rack middleware | Empresarial (ASP.NET Core Identity, JWT, Policy RBAC, WS-Security) | Idéntica a C# (comparte BCL y ASP.NET Core) |

---

## 2. Análisis por Dimensión

### A. Sintaxis y Facilidad de Implementación
- **RESTful**: **Python (FastAPI)** y **Ruby (Sinatra)** permiten levantar una API completa en menos de 150 líneas. **C# (.NET Minimal APIs)** logra una concisión casi equivalente manteniendo tipado estático fuerte. **Visual Basic .NET** comparte exactamente las mismas APIs de ASP.NET Core que C#, pero con sintaxis más verbosa (`Async Function ... End Function`). **Java (JAX-RS)** ofrece una separación arquitectónica muy estructurada (modelos, repositorios, recursos) ideal para equipos grandes, a costa de mayor código *boilerplate*. **PHP (Slim 4)** resulta muy familiar para despliegues web tradicionales.
- **SOAP**: **Java (JAX-WS)** y **PHP (`ext-soap`)** destacan por su soporte histórico de primera clase: Java genera el WSDL automáticamente a partir de anotaciones `@WebService` / `@WebMethod`, mientras que PHP permite instanciar `SoapServer` y `SoapClient` directamente a partir del archivo `.wsdl` sin instalar dependencias de terceros. En **Python** y **Ruby**, el ecosistema moderno prioriza REST, por lo que SOAP se apoya en clientes especializados (**Zeep** y **Savon**) y servidores WSGI/Rack. En **.NET**, WCF fue reemplazado en .NET moderno por **CoreWCF** o endpoints XML sobre ASP.NET Core.

### B. Rendimiento y Consumo de Recursos
1. **C# / .NET y Visual Basic .NET** (servidor **Kestrel** sobre .NET 10): encabezan el rendimiento bruto en solicitudes por segundo y baja latencia tanto en JSON (`System.Text.Json`) como en XML (`XDocument`).
2. **Java (Grizzly + Jackson)**: rendimiento sostenido excelente tras el calentamiento del compilador JIT, aunque con mayor consumo base de memoria RAM.
3. **Python (FastAPI + Uvicorn)**: excelente para cargas I/O-bound gracias a `asyncio`, con validación Pydantic compilada en Rust (`pydantic-core`).
4. **PHP y Ruby**: muy adecuados para APIs empresariales estándar; en PHP el modelo *share-nothing* por petición (PHP-FPM) exige persistencia externa (JSON/BD/Redis) en lugar de memoria compartida del proceso.

### C. Interoperabilidad
- Al definir **un único contrato OpenAPI 3.0 (`02-especificacion-openapi.yaml`)** y **un único contrato WSDL 1.1 (`03-contrato-inventario.wsdl`)**, cualquier cliente implementado en cualquiera de los 6 lenguajes puede consumir a cualquiera de los 6 servidores simplemente cambiando la URL base y el puerto (`8081`–`8088`).
- Por ejemplo, el cliente de **C#** (`05-csharp-dotnet/Client`) puede invocar tanto al servidor de **C#** (`:8087`) como al servidor de **Visual Basic .NET** (`:8088`) o **Python** (`:8083`) sin modificar una sola línea de código.

### D. Mecanismos de Seguridad
- **RESTful**: Uso uniforme de **JWT HS256** en el encabezado `Authorization: Bearer <token>` con verificación de firma en tiempo constante y expiración (`exp`), más control de acceso basado en roles (**RBAC**: `admin` vs `viewer`).
- **SOAP**: Autenticación embebida en el sobre XML mediante `<soapenv:Header><inv:AuthHeader>` (`ApiKey` + `Usuario`), reflejando el paradigma de seguridad a nivel de mensaje propio de **WS-Security**, con rechazo estandarizado mediante `<soapenv:Fault>`.

---

## 3. Conclusiones y Recomendaciones de Uso
- **Elegir RESTful (JSON + OpenAPI)** para aplicaciones web modernas, móviles, microservicios e integraciones públicas por su ligereza, facilidad de prueba con cURL/Postman y documentación automática.
- **Elegir SOAP (XML + WSDL)** en integraciones bancarias, gubernamentales, facturación electrónica o sistemas legados (ERP) donde el contrato XSD estricto y los estándares WS-* son requisito obligatorio.
- **Software Libre vs Propietario**: Las alternativas de software libre (Java, Python, PHP, Ruby) ofrecen flexibilidad total de despliegue en Linux/contenedores y ecosistemas maduros sin costos de licencia; las tecnologías de Microsoft (.NET con C# y VB.NET, hoy también con runtime open-source multiplataforma) destacan por su integración empresarial, rendimiento de Kestrel y productividad en entornos corporativos Windows/Azure.
