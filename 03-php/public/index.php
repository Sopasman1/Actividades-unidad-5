<?php
declare(strict_types=1);

require __DIR__ . '/../vendor/autoload.php';
require __DIR__ . '/../src/AuthHelper.php';
require __DIR__ . '/../src/InventarioStore.php';

use Psr\Http\Message\ResponseInterface as Response;
use Psr\Http\Message\ServerRequestInterface as Request;
use Slim\Factory\AppFactory;

$app = AppFactory::create();
$app->addBodyParsingMiddleware();
$store = new InventarioStore();

function jsonResponse(Response $res, mixed $data, int $status = 200): Response {
    $res->getBody()->write(json_encode($data, JSON_UNESCAPED_UNICODE));
    return $res->withHeader('Content-Type', 'application/json')->withStatus($status);
}

$app->get('/api/v1/health', fn(Request $req, Response $res) => jsonResponse($res, [
    'status' => 'ok', 'service' => 'techstore-api', 'language' => 'PHP (Slim 4 / ext-soap)'
]));

$app->post('/api/v1/auth/login', function (Request $req, Response $res) {
    $body = (array)$req->getParsedBody();
    $role = AuthHelper::authenticate($body['username'] ?? '', $body['password'] ?? '');
    if (!$role) return jsonResponse($res, ['error' => 'Credenciales invalidas'], 401);
    return jsonResponse($res, [
        'token' => AuthHelper::generateJwt($body['username'], $role),
        'tokenType' => 'Bearer',
        'role' => $role,
        'expiresIn' => 3600,
    ]);
});

$app->get('/api/v1/productos', function (Request $req, Response $res) use ($store) {
    if (!AuthHelper::validateBearer($req->getHeaderLine('Authorization'))) {
        return jsonResponse($res, ['error' => 'No autenticado'], 401);
    }
    $cat = $req->getQueryParams()['categoria'] ?? null;
    return jsonResponse($res, $store->findAll($cat));
});

$app->get('/api/v1/productos/{id}', function (Request $req, Response $res, array $args) use ($store) {
    if (!AuthHelper::validateBearer($req->getHeaderLine('Authorization'))) {
        return jsonResponse($res, ['error' => 'No autenticado'], 401);
    }
    $item = $store->findById((int)$args['id']);
    return $item ? jsonResponse($res, $item) : jsonResponse($res, ['error' => 'No encontrado'], 404);
});

$app->post('/api/v1/productos', function (Request $req, Response $res) use ($store) {
    $claims = AuthHelper::validateBearer($req->getHeaderLine('Authorization'));
    if (!$claims) return jsonResponse($res, ['error' => 'No autenticado'], 401);
    if ($claims['role'] !== 'admin') return jsonResponse($res, ['error' => 'Requiere rol admin'], 403);
    return jsonResponse($res, $store->create((array)$req->getParsedBody()), 201);
});

$app->put('/api/v1/productos/{id}', function (Request $req, Response $res, array $args) use ($store) {
    $claims = AuthHelper::validateBearer($req->getHeaderLine('Authorization'));
    if (!$claims) return jsonResponse($res, ['error' => 'No autenticado'], 401);
    if ($claims['role'] !== 'admin') return jsonResponse($res, ['error' => 'Requiere rol admin'], 403);
    $item = $store->replace((int)$args['id'], (array)$req->getParsedBody());
    return $item ? jsonResponse($res, $item) : jsonResponse($res, ['error' => 'No encontrado'], 404);
});

$app->patch('/api/v1/productos/{id}', function (Request $req, Response $res, array $args) use ($store) {
    $claims = AuthHelper::validateBearer($req->getHeaderLine('Authorization'));
    if (!$claims) return jsonResponse($res, ['error' => 'No autenticado'], 401);
    if ($claims['role'] !== 'admin') return jsonResponse($res, ['error' => 'Requiere rol admin'], 403);
    $item = $store->patch((int)$args['id'], (array)$req->getParsedBody());
    return $item ? jsonResponse($res, $item) : jsonResponse($res, ['error' => 'No encontrado'], 404);
});

$app->delete('/api/v1/productos/{id}', function (Request $req, Response $res, array $args) use ($store) {
    $claims = AuthHelper::validateBearer($req->getHeaderLine('Authorization'));
    if (!$claims) return jsonResponse($res, ['error' => 'No autenticado'], 401);
    if ($claims['role'] !== 'admin') return jsonResponse($res, ['error' => 'Requiere rol admin'], 403);
    return $store->delete((int)$args['id'])
        ? $res->withStatus(204)
        : jsonResponse($res, ['error' => 'No encontrado'], 404);
});

$app->run();
