"""
TechStore Servicio SOAP 1.1 + WSDL en Python (servidor WSGI puro compatible con Zeep y SoapUI)
Puerto: 8084 (/soap y /soap?wsdl)
"""
from __future__ import annotations

import os
from pathlib import Path
from wsgiref.simple_server import make_server
import xml.etree.ElementTree as ET

SOAP_NS = "http://schemas.xmlsoap.org/soap/envelope/"
TNS = "http://techstore.example.com/soap/inventario"
SOAP_API_KEY = os.getenv("TECHSTORE_SOAP_API_KEY", "SOAP-SECRET-KEY-2026")
ROLES = {"admin": "admin", "viewer": "viewer"}

INVENTARIO = {
    1: {"id": 1, "sku": "LAP-PRO-15", "nombre": "Laptop Pro 15", "precio": 18500.00, "stock": 12},
    2: {"id": 2, "sku": "MOU-ERG-01", "nombre": "Mouse Ergonomico Wireless", "precio": 890.00, "stock": 35},
    3: {"id": 3, "sku": "TEC-MEC-RGB", "nombre": "Teclado Mecanico RGB", "precio": 1650.00, "stock": 20},
}

WSDL_PATH = Path(__file__).resolve().parent.parent / "docs" / "03-contrato-inventario.wsdl"


def soap_envelope(body_xml: str) -> bytes:
    return (
        '<?xml version="1.0" encoding="utf-8"?>'
        f'<soapenv:Envelope xmlns:soapenv="{SOAP_NS}" xmlns:inv="{TNS}">'
        f"<soapenv:Body>{body_xml}</soapenv:Body>"
        "</soapenv:Envelope>"
    ).encode("utf-8")


def soap_fault(code: str, message: str) -> bytes:
    return soap_envelope(
        f"<soapenv:Fault><faultcode>{code}</faultcode><faultstring>{message}</faultstring></soapenv:Fault>"
    )


def find_local(elem: ET.Element | None, name: str) -> ET.Element | None:
    if elem is None:
        return None
    for child in elem.iter():
        if child.tag.split("}")[-1] == name:
            return child
    return None


def validate_auth(root: ET.Element, require_admin: bool = False) -> tuple[bool, str]:
    header = find_local(root, "AuthHeader")
    api_key = (find_local(header, "ApiKey").text or "").strip() if find_local(header, "ApiKey") is not None else ""
    usuario = (find_local(header, "Usuario").text or "").strip() if find_local(header, "Usuario") is not None else ""
    if api_key != SOAP_API_KEY:
        return False, "SOAP Unauthorized: ApiKey invalida"
    role = ROLES.get(usuario)
    if not role:
        return False, "SOAP Unauthorized: Usuario invalido"
    if require_admin and role != "admin":
        return False, "SOAP Forbidden: Requiere rol admin"
    return True, role


def soap_app(environ, start_response):
    method = environ.get("REQUEST_METHOD", "GET")
    query = environ.get("QUERY_STRING", "")

    if method == "GET" and "wsdl" in query.lower():
        wsdl = WSDL_PATH.read_text(encoding="utf-8").replace("http://localhost:8087/soap", "http://localhost:8084/soap")
        start_response("200 OK", [("Content-Type", "text/xml; charset=utf-8")])
        return [wsdl.encode("utf-8")]

    if method != "POST":
        start_response("405 Method Not Allowed", [("Content-Type", "text/plain")])
        return [b"Use POST para invocar operaciones SOAP o GET ?wsdl"]

    length = int(environ.get("CONTENT_LENGTH") or 0)
    raw = environ["wsgi.input"].read(length)
    try:
        root = ET.fromstring(raw)
        body = find_local(root, "Body")
        op_elem = list(body)[0]
        op_name = op_elem.tag.split("}")[-1]

        require_admin = op_name == "RegistrarMovimientoStockRequest"
        ok, err_or_role = validate_auth(root, require_admin=require_admin)
        if not ok:
            start_response("500 Internal Server Error", [("Content-Type", "text/xml; charset=utf-8")])
            return [soap_fault("soapenv:Client.Auth", err_or_role)]

        if op_name == "ConsultarStockRequest":
            pid = int(find_local(op_elem, "productoId").text)
            p = INVENTARIO.get(pid)
            if not p:
                raise KeyError(f"Producto {pid} no encontrado")
            res = (
                "<inv:ConsultarStockResponse>"
                f"<inv:productoId>{p['id']}</inv:productoId>"
                f"<inv:sku>{p['sku']}</inv:sku>"
                f"<inv:nombre>{p['nombre']}</inv:nombre>"
                f"<inv:precioUnitario>{p['precio']:.2f}</inv:precioUnitario>"
                f"<inv:stockDisponible>{p['stock']}</inv:stockDisponible>"
                "</inv:ConsultarStockResponse>"
            )
            start_response("200 OK", [("Content-Type", "text/xml; charset=utf-8")])
            return [soap_envelope(res)]

        if op_name == "CalcularCotizacionRequest":
            pid = int(find_local(op_elem, "productoId").text)
            cantidad = int(find_local(op_elem, "cantidad").text)
            tasa_iva = float(find_local(op_elem, "tasaIva").text)
            p = INVENTARIO.get(pid)
            if not p:
                raise KeyError(f"Producto {pid} no encontrado")
            subtotal = p["precio"] * cantidad
            iva = subtotal * tasa_iva
            total = subtotal + iva
            suficiente = "true" if p["stock"] >= cantidad else "false"
            res = (
                "<inv:CalcularCotizacionResponse>"
                f"<inv:productoId>{p['id']}</inv:productoId>"
                f"<inv:nombre>{p['nombre']}</inv:nombre>"
                f"<inv:cantidad>{cantidad}</inv:cantidad>"
                f"<inv:subtotal>{subtotal:.2f}</inv:subtotal>"
                f"<inv:iva>{iva:.2f}</inv:iva>"
                f"<inv:total>{total:.2f}</inv:total>"
                f"<inv:stockSuficiente>{suficiente}</inv:stockSuficiente>"
                "</inv:CalcularCotizacionResponse>"
            )
            start_response("200 OK", [("Content-Type", "text/xml; charset=utf-8")])
            return [soap_envelope(res)]

        if op_name == "RegistrarMovimientoStockRequest":
            pid = int(find_local(op_elem, "productoId").text)
            delta = int(find_local(op_elem, "deltaCantidad").text)
            motivo = find_local(op_elem, "motivo").text or ""
            p = INVENTARIO.get(pid)
            if not p:
                raise KeyError(f"Producto {pid} no encontrado")
            anterior = p["stock"]
            nuevo = anterior + delta
            if nuevo < 0:
                raise ValueError("Stock insuficiente")
            p["stock"] = nuevo
            res = (
                "<inv:RegistrarMovimientoStockResponse>"
                f"<inv:productoId>{p['id']}</inv:productoId>"
                f"<inv:stockAnterior>{anterior}</inv:stockAnterior>"
                f"<inv:stockNuevo>{nuevo}</inv:stockNuevo>"
                f"<inv:motivo>{motivo}</inv:motivo>"
                "<inv:estado>ACTUALIZADO</inv:estado>"
                "</inv:RegistrarMovimientoStockResponse>"
            )
            start_response("200 OK", [("Content-Type", "text/xml; charset=utf-8")])
            return [soap_envelope(res)]

        raise ValueError(f"Operacion SOAP desconocida: {op_name}")
    except Exception as exc:
        start_response("500 Internal Server Error", [("Content-Type", "text/xml; charset=utf-8")])
        return [soap_fault("soapenv:Server", str(exc))]


if __name__ == "__main__":
    print("TechStore Python SOAP Server activo en http://localhost:8084/soap?wsdl")
    with make_server("0.0.0.0", 8084, soap_app) as httpd:
        httpd.serve_forever()
