<?php
declare(strict_types=1);

$restBase = 'http://localhost:8085/api/v1';
$wsdlUrl  = 'http://localhost:8085/soap.php?wsdl';

function httpJson(string $method, string $url, ?array $body = null, ?string $token = null): array {
    $ch = curl_init($url);
    $headers = ['Content-Type: application/json'];
    if ($token) $headers[] = "Authorization: Bearer $token";
    curl_setopt_array($ch, [
        CURLOPT_CUSTOMREQUEST => $method,
        CURLOPT_HTTPHEADER => $headers,
        CURLOPT_RETURNTRANSFER => true,
    ]);
    if ($body !== null) curl_setopt($ch, CURLOPT_POSTFIELDS, json_encode($body));
    $resp = curl_exec($ch);
    $code = curl_getinfo($ch, CURLINFO_HTTP_CODE);
    curl_close($ch);
    return [$code, json_decode($resp ?: 'null', true)];
}

echo "=== 1. CONSUMO RESTful (PHP cURL) ===\n";
[$code, $login] = httpJson('POST', "$restBase/auth/login", ['username' => 'admin', 'password' => 'admin123']);
$token = $login['token'];
echo "LOGIN ($code) role={$login['role']}\n";

[$code, $list] = httpJson('GET', "$restBase/productos", null, $token);
echo "GET /productos ($code): " . count($list) . " productos\n";

[$code, $created] = httpJson('POST', "$restBase/productos", [
    'sku' => 'MON-4K-27', 'nombre' => 'Monitor 4K 27', 'categoria' => 'Monitores', 'precio' => 7499.5, 'stock' => 8
], $token);
echo "POST /productos ($code): ID={$created['id']}\n";

[$code, $patched] = httpJson('PATCH', "$restBase/productos/{$created['id']}", ['stock' => 11], $token);
echo "PATCH /productos ($code): nuevo stock={$patched['stock']}\n";

[$code] = httpJson('DELETE', "$restBase/productos/{$created['id']}", null, $token);
echo "DELETE /productos ($code)\n";

echo "\n=== 2. CONSUMO SOAP (PHP SoapClient nativo) ===\n";
$client = new SoapClient($wsdlUrl, ['trace' => true, 'cache_wsdl' => WSDL_CACHE_NONE]);
$authHeader = new SoapHeader(
    'http://techstore.example.com/soap/inventario',
    'AuthHeader',
    ['ApiKey' => 'SOAP-SECRET-KEY-2026', 'Usuario' => 'admin']
);
$client->__setSoapHeaders([$authHeader]);

print_r($client->ConsultarStock(['productoId' => 1]));
print_r($client->CalcularCotizacion(['productoId' => 1, 'cantidad' => 2, 'tasaIva' => 0.16]));
print_r($client->RegistrarMovimientoStock(['productoId' => 1, 'deltaCantidad' => -1, 'motivo' => 'Venta PHP SoapClient']));
