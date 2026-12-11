# 04 - Ruby (Software Libre): Sinatra (RESTful) + SOAP/WSDL + Savon

## Stack
- **RESTful**: Sinatra 4 sobre Puma en puerto `8086`.
- **SOAP**: Endpoint `/soap` (XML con Nokogiri) y contrato WSDL en `/soap?wsdl`.
- **Cliente**: `Net::HTTP` (REST) + `Savon` (SOAP basado en WSDL).

## Requisitos
- Ruby 3.2+ y Bundler.

## Ejecución
```bash
cd "04-ruby"
bundle install

# Terminal 1: Servidor Sinatra REST + SOAP (puerto 8086)
bundle exec ruby server.rb

# Terminal 2: Cliente REST + SOAP (Savon)
bundle exec ruby client.rb
```
