# 03 - PHP (Software Libre): Slim 4 (RESTful) + PHP `ext-soap`

## Stack
- **RESTful**: Slim Framework 4 + PSR-7 en `public/index.php` (puerto `8085`).
- **SOAP**: Extensión nativa `SoapServer` en `public/soap.php` sirviendo el contrato WSDL en `/soap.php?wsdl`.
- **Cliente**: `cURL` (REST) + `SoapClient` nativo (SOAP).

## Requisitos
- PHP 8.1+ con extensión `ext-soap` habilitada y Composer.

## Ejecución
```bash
cd "03-php"
composer install

# Terminal 1: Servidor HTTP embebido en puerto 8085
php -S localhost:8085 -t public

# Terminal 2: Cliente REST + SOAP
php client.php
```
