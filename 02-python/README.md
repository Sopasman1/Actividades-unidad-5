# 02 - Python (Software Libre): FastAPI (RESTful) + WSGI SOAP + Zeep

## Stack
- **RESTful**: FastAPI + Uvicorn en puerto `8083`, con generación automática de OpenAPI 3.0 y Swagger UI en `/docs`.
- **SOAP**: Servidor WSGI SOAP 1.1 con contrato WSDL en puerto `8084` (`/soap?wsdl`).
- **Cliente**: `httpx` (REST) + `zeep` (SOAP con lectura dinámica de WSDL).

## Requisitos
- Python 3.10+

## Ejecución
```bash
cd "02-python"
pip install -r requirements.txt

# Terminal 1: Servidor RESTful (puerto 8083 + Swagger en http://localhost:8083/docs)
python rest_server.py

# Terminal 2: Servidor SOAP (puerto 8084 + WSDL en http://localhost:8084/soap?wsdl)
python soap_server.py

# Terminal 3: Cliente REST + SOAP (Zeep)
python client.py
```
