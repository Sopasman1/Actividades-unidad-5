# Marco Teórico: Servicios Web SOAP y RESTful

## 1. Introducción a los Servicios Web

Un **servicio web** es un componente de software accesible a través de una red (habitualmente HTTP/HTTPS) que permite la interoperabilidad entre aplicaciones heterogéneas desarrolladas en distintos lenguajes de programación y sistemas operativos. En esta práctica se aborda un problema real común: la **Gestión de Inventario y Cotizaciones de una Tienda Tecnológica (`TechStore`)**, resuelto simultáneamente mediante dos arquitecturas dominantes: **RESTful** y **SOAP**.

---

## 2. Arquitectura RESTful (Representational State Transfer)

Definida por Roy Fielding en el año 2000, REST es un **estilo arquitectónico** basado en los principios de la Web y el protocolo HTTP.

### Características principales
- **Orientado a recursos**: Cada entidad del dominio (p. ej. `/api/v1/productos/{id}`) se identifica mediante una URI única.
- **Interfaz uniforme**: Utiliza la semántica estándar de los métodos HTTP (`GET`, `POST`, `PUT`, `PATCH`, `DELETE`) y códigos de estado (`200`, `201`, `204`, `400`, `401`, `403`, `404`, `409`, `500`).
- **Sin estado (Stateless)**: Cada solicitud contiene toda la información necesaria para ser procesada (incluyendo credenciales como un token Bearer/JWT). El servidor no almacena estado de sesión del cliente.
- **Cacheable**: Las respuestas pueden declararse explícitamente cacheables (`Cache-Control`, `ETag`).
- **Representaciones múltiples**: Principalmente **JSON** por su ligereza, aunque soporta XML, YAML o texto plano mediante negociación de contenido (`Accept`, `Content-Type`).

### Ventajas
- Ligero y de bajo consumo de ancho de banda (JSON vs XML).
- Integración nativa con navegadores web, aplicaciones móviles y microservicios.
- Curva de aprendizaje baja y documentación interactiva estándar mediante **OpenAPI / Swagger**.
- Escalabilidad horizontal sencilla gracias a la ausencia de estado.

### Desventajas
- No existe un contrato formal estricto integrado en el protocolo (depende de especificaciones externas como OpenAPI/JSON Schema).
- No incluye estándares integrados de transacciones distribuidas ni mensajería confiable (a diferencia de WS-AtomicTransaction o WS-ReliableMessaging).
- Depende casi exclusivamente de HTTP/HTTPS como capa de transporte.

---

## 3. Protocolo SOAP (Simple Object Access Protocol)

SOAP es un **protocolo formal basado en XML** estandarizado por el W3C para el intercambio de mensajes estructurados en entornos distribuidos.

### Características principales
- **Basado en contratos formales (WSDL)**: Un documento **WSDL (Web Services Description Language)** describe las operaciones, los tipos de datos (XSD), el enlace de transporte y la dirección del servicio.
- **Estructura de sobre XML (`Envelope`)**: Cada mensaje consta de:
  - `<soapenv:Envelope>`: Elemento raíz.
  - `<soapenv:Header>`: Metadatos opcionales (autenticación WS-Security, trazabilidad, transacciones).
  - `<soapenv:Body>`: Carga útil con la operación invocada o la respuesta.
  - `<soapenv:Fault>`: Estructura estandarizada para reportar errores (`faultcode`, `faultstring`, `detail`).
- **Independiente del transporte**: Aunque comúnmente se usa sobre HTTP (`POST`), puede operar sobre SMTP, JMS o TCP.
- **Estándares empresariales (WS-*)**: Soporte maduro para `WS-Security`, `WS-Addressing`, `WS-ReliableMessaging` y `WS-Policy`.

### Ventajas
- Tipado estricto validable mediante esquemas XML (XSD) antes de ejecutar la lógica de negocio.
- Generación automática de clientes (stubs/proxies) a partir del WSDL en múltiples lenguajes.
- Estándares robustos de seguridad a nivel de mensaje (firma y cifrado XML) ideales para banca, gobierno y ERP.
- Manejo uniforme de errores mediante `SOAP Fault`.

### Desventajas
- Mayor sobrecarga (overhead) por la verbosidad de XML y el parseo DOM/SAX.
- Menor agilidad ante cambios frecuentes de esquema; modificar el WSDL impacta a los clientes generados.
- Más complejo de depurar manualmente en comparación con JSON sobre HTTP.

---

## 4. Comparativa Conceptual: SOAP vs RESTful

| Criterio | SOAP | RESTful |
| :--- | :--- | :--- |
| **Naturaleza** | Protocolo estricto (W3C) | Estilo arquitectónico sobre HTTP |
| **Formato de datos** | Exclusivamente **XML** | **JSON** (principal), XML, texto, binario |
| **Contrato / Documentación** | **WSDL** + **XSD** (formal y obligatorio) | **OpenAPI 3.0 / Swagger** (recomendado) |
| **Transporte** | HTTP, SMTP, JMS, TCP | HTTP / HTTPS |
| **Operaciones** | Definidas en el cuerpo XML / `SOAPAction` | Verbos HTTP (`GET`, `POST`, `PUT`, `PATCH`, `DELETE`) |
| **Estado** | Puede ser con estado o sin estado | Estrictamente sin estado (*stateless*) |
| **Seguridad** | HTTPS + **WS-Security** (nivel de mensaje) | HTTPS + **JWT / OAuth 2.0 / API Keys** (nivel de transporte) |
| **Caché** | No utiliza caché HTTP nativa (usa `POST`) | Soporte nativo de caché HTTP en `GET` |
| **Rendimiento / Payload** | Mayor tamaño y costo de serialización | Ligero y rápido de serializar/deserializar |
| **Casos de uso típicos** | Banca, facturación electrónica, gobierno, ERP | APIs públicas, SPA, apps móviles, microservicios |

---

## 5. Principales APIs y Frameworks por Lenguaje

| Tipo | Lenguaje | APIs / Frameworks RESTful | APIs / Frameworks SOAP |
| :--- | :--- | :--- | :--- |
| **Software Libre** | **Java** | Jakarta RESTful Web Services (JAX-RS / Jersey, RESTEasy, Spring Web) | Jakarta XML Web Services (JAX-WS, Apache CXF) |
| **Software Libre** | **Python** | FastAPI, Flask, Django REST Framework | Spyne (servidor), Zeep / Suds (cliente) |
| **Software Libre** | **PHP** | Slim Framework, Laravel, Symfony | Extensión nativa `ext-soap` (`SoapServer`, `SoapClient`) |
| **Software Libre** | **Ruby** | Sinatra, Ruby on Rails (API mode) | WashOut / Rack SOAP (servidor), Savon (cliente) |
| **Propietario** | **C# / .NET** | ASP.NET Core Web API / Minimal APIs | WCF / CoreWCF / SoapCore |
| **Propietario** | **Visual Basic .NET** | ASP.NET Core Web API / ASP.NET Web API | WCF / CoreWCF / servicios ASMX-SOAP |

---

## 6. Diseño del Problema Real Implementado

Todas las implementaciones en los 6 lenguajes exponen el mismo dominio funcional **TechStore**:

1. **API RESTful (`/api/v1/productos`, JSON)**:
   - `GET /api/v1/health`: Verificación de disponibilidad.
   - `POST /api/v1/auth/login`: Emisión de token Bearer (JWT HS256) con roles `admin` y `viewer`.
   - `GET /api/v1/productos`: Listado de productos (filtro opcional `?categoria=`).
   - `GET /api/v1/productos/{id}`: Detalle de un producto.
   - `POST /api/v1/productos`: Alta de producto (rol `admin`).
   - `PUT /api/v1/productos/{id}`: Reemplazo completo de producto (rol `admin`).
   - `PATCH /api/v1/productos/{id}`: Actualización parcial de precio/stock/nombre (rol `admin`).
   - `DELETE /api/v1/productos/{id}`: Baja de producto (rol `admin`).
2. **Servicio SOAP (`/soap` y `/soap?wsdl`, XML)**:
   - `ConsultarStock(productoId)`: Devuelve nombre, precio unitario y existencias actuales.
   - `CalcularCotizacion(productoId, cantidad, tasaIva)`: Calcula subtotal, IVA y total en XML.
   - `RegistrarMovimientoStock(productoId, deltaCantidad, motivo)`: Ajusta inventario validando autenticación en el encabezado SOAP (`AuthHeader` con `ApiKey` y `Usuario`).
