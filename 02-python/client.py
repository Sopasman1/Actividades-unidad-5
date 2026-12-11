"""
Cliente Python que consume la API RESTful (httpx) y el servicio SOAP con WSDL (Zeep).
"""
import httpx
from zeep import Client as SoapClient

REST_BASE = "http://localhost:8083/api/v1"
WSDL_URL = "http://localhost:8084/soap?wsdl"


def demo_rest():
    print("=== 1. CONSUMO RESTful (Python httpx) ===")
    with httpx.Client(base_url=REST_BASE) as client:
        r = client.post("/auth/login", json={"username": "admin", "password": "admin123"})
        r.raise_for_status()
        token = r.json()["token"]
        headers = {"Authorization": f"Bearer {token}"}
        print("LOGIN OK -> role:", r.json()["role"])

        print("GET /productos:", client.get("/productos", headers=headers).json())

        created = client.post(
            "/productos",
            headers=headers,
            json={
                "sku": "MON-4K-27",
                "nombre": "Monitor 4K 27 pulgadas",
                "categoria": "Monitores",
                "precio": 7499.50,
                "stock": 8,
            },
        ).json()
        print("POST /productos:", created)
        pid = created["id"]

        patched = client.patch(f"/productos/{pid}", headers=headers, json={"stock": 14}).json()
        print("PATCH /productos:", patched)

        deleted = client.delete(f"/productos/{pid}", headers=headers)
        print("DELETE /productos status:", deleted.status_code)


def demo_soap():
    print("\n=== 2. CONSUMO SOAP (Python Zeep + WSDL) ===")
    soap = SoapClient(wsdl=WSDL_URL)
    auth_header = {"AuthHeader": {"ApiKey": "SOAP-SECRET-KEY-2026", "Usuario": "admin"}}

    stock = soap.service.ConsultarStock(productoId=1, _soapheaders=auth_header)
    print("ConsultarStock:", stock)

    cot = soap.service.CalcularCotizacion(productoId=1, cantidad=2, tasaIva=0.16, _soapheaders=auth_header)
    print("CalcularCotizacion:", cot)

    mov = soap.service.RegistrarMovimientoStock(
        productoId=1, deltaCantidad=-1, motivo="Venta Python Zeep", _soapheaders=auth_header
    )
    print("RegistrarMovimientoStock:", mov)


if __name__ == "__main__":
    demo_rest()
    demo_soap()
