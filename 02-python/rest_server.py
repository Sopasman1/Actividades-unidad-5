"""
TechStore API RESTful en Python con FastAPI (OpenAPI/Swagger automatico en /docs)
Puerto: 8083
"""
from __future__ import annotations

import base64
import hashlib
import hmac
import json
import os
import time
from typing import Dict, List, Optional

from fastapi import Depends, FastAPI, Header, HTTPException, status
from pydantic import BaseModel, Field

JWT_SECRET = os.getenv("TECHSTORE_JWT_SECRET", "TechStore-Super-Secret-Key-2026-Unidad5!")

USERS = {
    "admin": ("admin123", "admin"),
    "viewer": ("viewer123", "viewer"),
}

app = FastAPI(
    title="TechStore Inventory API (Python / FastAPI)",
    version="1.0.0",
    description="API RESTful en Python con autenticacion JWT HS256, RBAC y documentacion OpenAPI/Swagger.",
)


class LoginRequest(BaseModel):
    username: str
    password: str


class ProductoInput(BaseModel):
    sku: str = Field(..., examples=["MON-4K-27"])
    nombre: str = Field(..., examples=["Monitor 4K 27 pulgadas"])
    categoria: str = Field(..., examples=["Monitores"])
    precio: float = Field(..., gt=0, examples=[7499.50])
    stock: int = Field(..., ge=0, examples=[8])


class Producto(ProductoInput):
    id: int


class ProductoPatch(BaseModel):
    nombre: Optional[str] = None
    categoria: Optional[str] = None
    precio: Optional[float] = Field(default=None, gt=0)
    stock: Optional[int] = Field(default=None, ge=0)


# Almacenamiento en memoria
inventario: Dict[int, Producto] = {
    1: Producto(id=1, sku="LAP-PRO-15", nombre="Laptop Pro 15", categoria="Computo", precio=18500.00, stock=12),
    2: Producto(id=2, sku="MOU-ERG-01", nombre="Mouse Ergonomico Wireless", categoria="Perifericos", precio=890.00, stock=35),
    3: Producto(id=3, sku="TEC-MEC-RGB", nombre="Teclado Mecanico RGB", categoria="Perifericos", precio=1650.00, stock=20),
}
next_id = 4


def _b64url(data: bytes) -> str:
    return base64.urlsafe_b64encode(data).rstrip(b"=").decode("utf-8")


def _b64url_decode(segment: str) -> bytes:
    padding = "=" * (-len(segment) % 4)
    return base64.urlsafe_b64decode(segment + padding)


def create_jwt(username: str, role: str) -> str:
    header = _b64url(json.dumps({"alg": "HS256", "typ": "JWT"}, separators=(",", ":")).encode())
    payload = _b64url(
        json.dumps({"sub": username, "role": role, "exp": int(time.time()) + 3600}, separators=(",", ":")).encode()
    )
    sig = hmac.new(JWT_SECRET.encode(), f"{header}.{payload}".encode(), hashlib.sha256).digest()
    return f"{header}.{payload}.{_b64url(sig)}"


def require_auth(authorization: Optional[str] = Header(default=None)) -> dict:
    if not authorization or not authorization.startswith("Bearer "):
        raise HTTPException(status_code=status.HTTP_401_UNAUTHORIZED, detail="Token Bearer requerido")
    token = authorization.split(" ", 1)[1].strip()
    parts = token.split(".")
    if len(parts) != 3:
        raise HTTPException(status_code=status.HTTP_401_UNAUTHORIZED, detail="Token malformado")
    expected_sig = _b64url(
        hmac.new(JWT_SECRET.encode(), f"{parts[0]}.{parts[1]}".encode(), hashlib.sha256).digest()
    )
    if not hmac.compare_digest(expected_sig, parts[2]):
        raise HTTPException(status_code=status.HTTP_401_UNAUTHORIZED, detail="Firma JWT invalida")
    claims = json.loads(_b64url_decode(parts[1]))
    if claims.get("exp", 0) < time.time():
        raise HTTPException(status_code=status.HTTP_401_UNAUTHORIZED, detail="Token expirado")
    return claims


def require_admin(claims: dict = Depends(require_auth)) -> dict:
    if claims.get("role") != "admin":
        raise HTTPException(status_code=status.HTTP_403_FORBIDDEN, detail="Requiere rol admin")
    return claims


@app.get("/api/v1/health", tags=["Salud"])
def health():
    return {"status": "ok", "service": "techstore-api", "language": "Python (FastAPI)"}


@app.post("/api/v1/auth/login", tags=["Autenticacion"])
def login(req: LoginRequest):
    record = USERS.get(req.username)
    if not record or record[0] != req.password:
        raise HTTPException(status_code=status.HTTP_401_UNAUTHORIZED, detail="Credenciales invalidas")
    token = create_jwt(req.username, record[1])
    return {"token": token, "tokenType": "Bearer", "role": record[1], "expiresIn": 3600}


@app.get("/api/v1/productos", response_model=List[Producto], tags=["Productos"])
def listar_productos(categoria: Optional[str] = None, _claims: dict = Depends(require_auth)):
    items = list(inventario.values())
    if categoria:
        items = [p for p in items if p.categoria.lower() == categoria.lower()]
    return items


@app.get("/api/v1/productos/{producto_id}", response_model=Producto, tags=["Productos"])
def obtener_producto(producto_id: int, _claims: dict = Depends(require_auth)):
    prod = inventario.get(producto_id)
    if not prod:
        raise HTTPException(status_code=404, detail="Producto no encontrado")
    return prod


@app.post("/api/v1/productos", response_model=Producto, status_code=201, tags=["Productos"])
def crear_producto(payload: ProductoInput, _claims: dict = Depends(require_admin)):
    global next_id
    prod = Producto(id=next_id, **payload.model_dump())
    inventario[next_id] = prod
    next_id += 1
    return prod


@app.put("/api/v1/productos/{producto_id}", response_model=Producto, tags=["Productos"])
def reemplazar_producto(producto_id: int, payload: ProductoInput, _claims: dict = Depends(require_admin)):
    if producto_id not in inventario:
        raise HTTPException(status_code=404, detail="Producto no encontrado")
    prod = Producto(id=producto_id, **payload.model_dump())
    inventario[producto_id] = prod
    return prod


@app.patch("/api/v1/productos/{producto_id}", response_model=Producto, tags=["Productos"])
def actualizar_parcial(producto_id: int, payload: ProductoPatch, _claims: dict = Depends(require_admin)):
    prod = inventario.get(producto_id)
    if not prod:
        raise HTTPException(status_code=404, detail="Producto no encontrado")
    updated = prod.model_copy(update=payload.model_dump(exclude_none=True))
    inventario[producto_id] = updated
    return updated


@app.delete("/api/v1/productos/{producto_id}", status_code=204, tags=["Productos"])
def eliminar_producto(producto_id: int, _claims: dict = Depends(require_admin)):
    if producto_id not in inventario:
        raise HTTPException(status_code=404, detail="Producto no encontrado")
    del inventario[producto_id]
    return None


if __name__ == "__main__":
    import uvicorn
    uvicorn.run(app, host="0.0.0.0", port=8083)
