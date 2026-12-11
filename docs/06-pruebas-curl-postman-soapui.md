# Guía de Pruebas con cURL, Postman y SoapUI

> Todos los ejemplos utilizan el puerto `8087` (**C# / .NET**). Para probar otro lenguaje, sustituya el puerto:
> - Java: REST `8081` / SOAP `8082/soap/inventario`
> - Python: REST `8083` / SOAP `8084/soap`
> - PHP: `8085` (SOAP en `/soap.php`)
> - Ruby: `8086`
> - C# / .NET: `8087`
> - Visual Basic .NET: `8088`

---

## 1. Pruebas RESTful con cURL

### 1.1 Verificar estado del servicio (`GET /api/v1/health`)
```bash
curl -s http://localhost:8087/api/v1/health
```
**Respuesta esperada (`200 OK`):**
```json
{"status":"ok","service":"techstore-api","language":"C# / .NET (ASP.NET Core)"}
```

### 1.2 Autenticación y obtención de token JWT (`POST /api/v1/auth/login`)
```bash
curl -s -X POST http://localhost:8087/api/v1/auth/login \
  -H "Content-Type: application/json" \
  -d "{\"username\":\"admin\",\"password\":\"admin123\"}"
```
**Respuesta esperada (`200 OK`):**
```json
{"token":"eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...","tokenType":"Bearer","role":"admin","expiresIn":3600}
```

### 1.3 Acceso sin token (`401 Unauthorized`)
```bash
curl -i http://localhost:8087/api/v1/productos
```

### 1.4 Listar productos (`GET /api/v1/productos`)
```bash
curl -s http://localhost:8087/api/v1/productos \
  -H "Authorization: Bearer <TOKEN>"
```

### 1.5 Crear producto (`POST /api/v1/productos` -> `201 Created`)
```bash
curl -s -X POST http://localhost:8087/api/v1/productos \
  -H "Authorization: Bearer <TOKEN>" \
  -H "Content-Type: application/json" \
  -d "{\"sku\":\"MON-4K-27\",\"nombre\":\"Monitor 4K 27 pulgadas\",\"categoria\":\"Monitores\",\"precio\":7499.50,\"stock\":8}"
```

### 1.6 Reemplazar producto (`PUT /api/v1/productos/4` -> `200 OK`)
```bash
curl -s -X PUT http://localhost:8087/api/v1/productos/4 \
  -H "Authorization: Bearer <TOKEN>" \
  -H "Content-Type: application/json" \
  -d "{\"sku\":\"MON-4K-27-PRO\",\"nombre\":\"Monitor 4K 27 Pro HDR\",\"categoria\":\"Monitores\",\"precio\":8199.00,\"stock\":10}"
```

### 1.7 Actualización parcial (`PATCH /api/v1/productos/4` -> `200 OK`)
```bash
curl -s -X PATCH http://localhost:8087/api/v1/productos/4 \
  -H "Authorization: Bearer <TOKEN>" \
  -H "Content-Type: application/json" \
  -d "{\"stock\":15}"
```

### 1.8 Eliminar producto (`DELETE /api/v1/productos/4` -> `204 No Content`)
```bash
curl -i -X DELETE http://localhost:8087/api/v1/productos/4 \
  -H "Authorization: Bearer <TOKEN>"
```

---

## 2. Pruebas SOAP con cURL y SoapUI

### 2.1 Descargar el contrato WSDL (`GET /soap?wsdl`)
```bash
curl -s "http://localhost:8087/soap?wsdl"
```

### 2.2 Operación `ConsultarStock`
```bash
curl -s -X POST http://localhost:8087/soap \
  -H "Content-Type: text/xml; charset=utf-8" \
  -H "SOAPAction: \"http://techstore.example.com/soap/inventario/ConsultarStock\"" \
  -d "<?xml version=\"1.0\" encoding=\"utf-8\"?><soapenv:Envelope xmlns:soapenv=\"http://schemas.xmlsoap.org/soap/envelope/\" xmlns:inv=\"http://techstore.example.com/soap/inventario\"><soapenv:Header><inv:AuthHeader><inv:ApiKey>SOAP-SECRET-KEY-2026</inv:ApiKey><inv:Usuario>admin</inv:Usuario></inv:AuthHeader></soapenv:Header><soapenv:Body><inv:ConsultarStockRequest><inv:productoId>1</inv:productoId></inv:ConsultarStockRequest></soapenv:Body></soapenv:Envelope>"
```
**Respuesta esperada (`200 OK`, XML):**
```xml
<soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/" xmlns:inv="http://techstore.example.com/soap/inventario">
  <soapenv:Body>
    <inv:ConsultarStockResponse>
      <inv:productoId>1</inv:productoId>
      <inv:sku>LAP-PRO-15</inv:sku>
      <inv:nombre>Laptop Pro 15</inv:nombre>
      <inv:precioUnitario>18500.00</inv:precioUnitario>
      <inv:stockDisponible>12</inv:stockDisponible>
    </inv:ConsultarStockResponse>
  </soapenv:Body>
</soapenv:Envelope>
```

### 2.3 Operación `CalcularCotizacion`
```xml
<inv:CalcularCotizacionRequest>
  <inv:productoId>1</inv:productoId>
  <inv:cantidad>2</inv:cantidad>
  <inv:tasaIva>0.16</inv:tasaIva>
</inv:CalcularCotizacionRequest>
```

### 2.4 Operación `RegistrarMovimientoStock` (solo rol `admin`)
Si se envía `Usuario=viewer` o una `ApiKey` incorrecta, el servicio responde con un `SOAP Fault`:
```xml
<soapenv:Fault>
  <faultcode>soapenv:Client.Forbidden</faultcode>
  <faultstring>Requiere rol admin</faultstring>
</soapenv:Fault>
```

---

## 3. Uso con Postman y SoapUI
1. **Postman**: Importe el archivo `postman/TechStore_WebServices.postman_collection.json`. La petición **Login** guarda automáticamente el JWT en la variable `{{jwtToken}}` para el resto de pruebas REST.
2. **SoapUI**: Cree un nuevo proyecto SOAP (`File -> New SOAP Project`) e indique como *Initial WSDL* la URL `http://localhost:8087/soap?wsdl` (o el archivo local `docs/03-contrato-inventario.wsdl`). SoapUI generará automáticamente las plantillas XML para `ConsultarStock`, `CalcularCotizacion` y `RegistrarMovimientoStock`.
