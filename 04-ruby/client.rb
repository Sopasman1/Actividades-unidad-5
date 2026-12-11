# frozen_string_literal: true

require "net/http"
require "json"
require "uri"
require "savon"

REST_BASE = "http://localhost:8086/api/v1"
WSDL_URL = "http://localhost:8086/soap?wsdl"

def rest_request(method, path, body: nil, token: nil)
  uri = URI("#{REST_BASE}#{path}")
  req_class = {
    get: Net::HTTP::Get, post: Net::HTTP::Post,
    put: Net::HTTP::Put, patch: Net::HTTP::Patch, delete: Net::HTTP::Delete
  }[method]
  req = req_class.new(uri)
  req["Content-Type"] = "application/json"
  req["Authorization"] = "Bearer #{token}" if token
  req.body = body.to_json if body
  Net::HTTP.start(uri.hostname, uri.port) { |http| http.request(req) }
end

puts "=== 1. CONSUMO RESTful (Ruby Net::HTTP) ==="
login_res = rest_request(:post, "/auth/login", body: { username: "admin", password: "admin123" })
token = JSON.parse(login_res.body)["token"]
puts "LOGIN (#{login_res.code}) OK"

list_res = rest_request(:get, "/productos", token: token)
puts "GET /productos (#{list_res.code}): #{list_res.body}"

post_res = rest_request(:post, "/productos", token: token, body: {
  sku: "MON-4K-27", nombre: "Monitor 4K 27", categoria: "Monitores", precio: 7499.5, stock: 8
})
created = JSON.parse(post_res.body)
puts "POST /productos (#{post_res.code}): #{created}"

patch_res = rest_request(:patch, "/productos/#{created['id']}", token: token, body: { stock: 15 })
puts "PATCH /productos (#{patch_res.code}): #{patch_res.body}"

del_res = rest_request(:delete, "/productos/#{created['id']}", token: token)
puts "DELETE /productos (#{del_res.code})"

puts "\n=== 2. CONSUMO SOAP (Ruby Savon + WSDL) ==="
soap = Savon.client(
  wsdl: WSDL_URL,
  soap_header: {
    "inv:AuthHeader" => { "inv:ApiKey" => "SOAP-SECRET-KEY-2026", "inv:Usuario" => "admin" }
  }
)

puts "ConsultarStock: #{soap.call(:consultar_stock, message: { productoId: 1 }).body}"
puts "CalcularCotizacion: #{soap.call(:calcular_cotizacion, message: { productoId: 1, cantidad: 2, tasaIva: 0.16 }).body}"
puts "RegistrarMovimientoStock: #{soap.call(:registrar_movimiento_stock, message: { productoId: 1, deltaCantidad: -1, motivo: 'Venta Ruby Savon' }).body}"
