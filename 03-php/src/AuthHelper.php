<?php
declare(strict_types=1);

class AuthHelper {
    public const SOAP_API_KEY = 'SOAP-SECRET-KEY-2026';
    private const JWT_SECRET = 'TechStore-Super-Secret-Key-2026-Unidad5!';

    private const USERS = [
        'admin'  => ['password' => 'admin123',  'role' => 'admin'],
        'viewer' => ['password' => 'viewer123', 'role' => 'viewer'],
    ];

    public static function authenticate(string $username, string $password): ?string {
        if (!isset(self::USERS[$username])) return null;
        return self::USERS[$username]['password'] === $password ? self::USERS[$username]['role'] : null;
    }

    public static function getRole(string $username): ?string {
        return self::USERS[$username]['role'] ?? null;
    }

    public static function generateJwt(string $username, string $role): string {
        $header = self::b64Url(json_encode(['alg' => 'HS256', 'typ' => 'JWT']));
        $payload = self::b64Url(json_encode(['sub' => $username, 'role' => $role, 'exp' => time() + 3600]));
        $sig = self::b64Url(hash_hmac('sha256', "$header.$payload", self::JWT_SECRET, true));
        return "$header.$payload.$sig";
    }

    public static function validateBearer(?string $authHeader): ?array {
        if (!$authHeader || !str_starts_with($authHeader, 'Bearer ')) return null;
        $parts = explode('.', trim(substr($authHeader, 7)));
        if (count($parts) !== 3) return null;
        $expected = self::b64Url(hash_hmac('sha256', "{$parts[0]}.{$parts[1]}", self::JWT_SECRET, true));
        if (!hash_equals($expected, $parts[2])) return null;
        $claims = json_decode(base64_decode(strtr($parts[1], '-_', '+/')), true);
        if (!$claims || ($claims['exp'] ?? 0) < time()) return null;
        return $claims;
    }

    private static function b64Url(string $data): string {
        return rtrim(strtr(base64_encode($data), '+/', '-_'), '=');
    }
}
