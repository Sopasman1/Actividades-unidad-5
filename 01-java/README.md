# 01 - Java (Software Libre): Jakarta REST (JAX-RS) y Jakarta XML Web Services (JAX-WS)

## Stack
- **RESTful**: Jakarta RESTful Web Services (JAX-RS / Jersey 3) sobre servidor embebido **Grizzly HTTP** en puerto `8081`.
- **SOAP**: Jakarta XML Web Services (JAX-WS 4) publicado con `Endpoint.publish()` en puerto `8082` con generación automática de WSDL (`/soap/inventario?wsdl`).
- **Cliente**: `java.net.http.HttpClient` (REST) + proxy dinámico `jakarta.xml.ws.Service` (SOAP).

## Requisitos
- JDK 17+ y Apache Maven 3.8+

## Ejecución
```bash
# Terminal 1: Compilar y arrancar servidor REST (8081) + SOAP (8082)
cd "01-java"
mvn compile exec:java

# Terminal 2: Ejecutar cliente Java (REST + SOAP)
mvn exec:java -Dexec.mainClass="com.techstore.client.TechStoreClient"
```
