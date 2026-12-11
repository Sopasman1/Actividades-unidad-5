<?php
declare(strict_types=1);

require __DIR__ . '/../src/AuthHelper.php';
require __DIR__ . '/../src/InventarioStore.php';

$wsdlPath = __DIR__ . '/../../docs/03-contrato-inventario.wsdl';

if ($_SERVER['REQUEST_METHOD'] === 'GET' && isset($_GET['wsdl'])) {
    header('Content-Type: text/xml; charset=utf-8');
    echo str_replace('http://localhost:8087/soap', 'http://localhost:8085/soap.php', file_get_contents($wsdlPath));
    exit;
}

class InventarioSoapHandler {
    private InventarioStore $store;
    private ?string $authenticatedRole = null;

    public function __construct() {
        $this->store = new InventarioStore();
    }

    public function AuthHeader(object $header): void {
        if (($header->ApiKey ?? '') !== AuthHelper::SOAP_API_KEY) {
            throw new SoapFault('Client.Unauthorized', 'ApiKey SOAP invalida');
        }
        $role = AuthHelper::getRole((string)($header->Usuario ?? ''));
        if (!$role) {
            throw new SoapFault('Client.Unauthorized', 'Usuario SOAP invalido');
        }
        $this->authenticatedRole = $role;
    }

    private function ensureRole(bool $requireAdmin = false): void {
        if (!$this->authenticatedRole) {
            throw new SoapFault('Client.Unauthorized', 'AuthHeader requerido');
        }
        if ($requireAdmin && $this->authenticatedRole !== 'admin') {
            throw new SoapFault('Client.Forbidden', 'Se requiere rol admin');
        }
    }

    public function ConsultarStock(object $req): array {
        $this->ensureRole(false);
        $p = $this->store->findById((int)$req->productoId);
        if (!$p) throw new SoapFault('Client.NotFound', 'Producto no encontrado');
        return [
            'productoId' => $p['id'],
            'sku' => $p['sku'],
            'nombre' => $p['nombre'],
            'precioUnitario' => $p['precio'],
            'stockDisponible' => $p['stock'],
        ];
    }

    public function CalcularCotizacion(object $req): array {
        $this->ensureRole(false);
        $p = $this->store->findById((int)$req->productoId);
        if (!$p) throw new SoapFault('Client.NotFound', 'Producto no encontrado');
        $subtotal = $p['precio'] * (int)$req->cantidad;
        $iva = $subtotal * (float)$req->tasaIva;
        return [
            'productoId' => $p['id'],
            'nombre' => $p['nombre'],
            'cantidad' => (int)$req->cantidad,
            'subtotal' => round($subtotal, 2),
            'iva' => round($iva, 2),
            'total' => round($subtotal + $iva, 2),
            'stockSuficiente' => $p['stock'] >= (int)$req->cantidad,
        ];
    }

    public function RegistrarMovimientoStock(object $req): array {
        $this->ensureRole(true);
        $p = $this->store->findById((int)$req->productoId);
        if (!$p) throw new SoapFault('Client.NotFound', 'Producto no encontrado');
        $anterior = $p['stock'];
        $nuevo = $anterior + (int)$req->deltaCantidad;
        if ($nuevo < 0) throw new SoapFault('Client.BusinessRule', 'Stock insuficiente');
        $this->store->patch((int)$req->productoId, ['stock' => $nuevo]);
        return [
            'productoId' => $p['id'],
            'stockAnterior' => $anterior,
            'stockNuevo' => $nuevo,
            'motivo' => (string)$req->motivo,
            'estado' => 'ACTUALIZADO',
        ];
    }
}

$server = new SoapServer($wsdlPath, ['cache_wsdl' => WSDL_CACHE_NONE]);
$server->setClass(InventarioSoapHandler::class);
$server->handle();
