# frozen_string_literal: true

require "sinatra"
require "json"
require "base64"
require "openssl"
require "nokogiri"

set :bind, "0.0.0.0"
set :port, 8086

JWT_SECRET = ENV.fetch("TECHSTORE_JWT_SECRET", "TechStore-Super-Secret-Key-2026-Unidad5!")
SOAP_API_KEY = ENV.fetch("TECHSTORE_SOAP_API_KEY", "SOAP-SECRET-KEY-2026")
WSDL_FILE = File.expand_path("../docs/03-contrato-inventario.wsdl", __dir__)

USERS = {
  "admin" => { password: "admin123", role: "admin" },
  "viewer" => { password: "viewer123", role: "viewer" }
}.freeze

INVENTARIO = {
  1 => { id: 1, sku: "LAP-PRO-15", nombre: "Laptop Pro 15", categoria: "Computo", precio: 18500.00, stock: 12 },
  2 => { id: 2, sku: "MOU-ERG-01", nombre: "Mouse Ergonomico Wireless", categoria: "Perifericos", precio: 890.00, stock: 35 },
  3 => { id: 3, sku: "TEC-MEC-RGB", nombre: "Teclado Mecanico RGB", categoria: "Perifericos", precio: 1650.00, stock: 20 }
}
$next_id = 4

helpers do
  def b64url(str)
    Base64.urlsafe_encode64(str, padding: false)
  end

  def generate_jwt(username, role)
    header = b64url({ alg: "HS256", typ: "JWT" }.to_json)
    payload = b64url({ sub: username, role: role, exp: Time.now.to_i + 3600 }.to_json)
    sig = b64url(OpenSSL::HMAC.digest("SHA256", JWT_SECRET, "#{header}.#{payload}"))
    "#{header}.#{payload}.#{sig}"
  end

  def authenticate_bearer!
    auth = request.env["HTTP_AUTHORIZATION"].to_s
    halt 401, { error: "Token Bearer requerido" }.to_json unless auth.start_with?("Bearer ")
    parts = auth.sub("Bearer ", "").strip.split(".")
    halt 401, { error: "Token malformado" }.to_json unless parts.length == 3
    expected = b64url(OpenSSL::HMAC.digest("SHA256", JWT_SECRET, "#{parts[0]}.#{parts[1]}"))
    halt 401, { error: "Firma invalida" }.to_json unless expected == parts[2]
    claims = JSON.parse(Base64.urlsafe_decode64(parts[1]))
    halt 401, { error: "Token expirado" }.to_json if claims["exp"].to_i < Time.now.to_i
    claims
  end

  def require_admin!
    claims = authenticate_bearer!
    halt 403, { error: "Requiere rol admin" }.to_json unless claims["role"] == "admin"
    claims
  end

  def json_body
    JSON.parse(request.body.read)
  end

  def soap_envelope(body_xml)
    %(<?xml version="1.0" encoding="utf-8"?>
<soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/" xmlns:inv="http://techstore.example.com/soap/inventario">
  <soapenv:Body>#{body_xml}</soapenv:Body>
</soapenv:Envelope>)
  end

  def soap_fault(code, message)
    status 500
    soap_envelope("<soapenv:Fault><faultcode>#{code}</faultcode><faultstring>#{message}</faultstring></soapenv:Fault>")
  end
end

# ==================== RESTful API (JSON) ====================
get "/api/v1/health" do
  content_type :json
  { status: "ok", service: "techstore-api", language: "Ruby (Sinatra + Savon)" }.to_json
end

post "/api/v1/auth/login" do
  content_type :json
  data = json_body
  user = USERS[data["username"]]
  halt 401, { error: "Credenciales invalidas" }.to_json unless user && user[:password] == data["password"]
  { token: generate_jwt(data["username"], user[:role]), tokenType: "Bearer", role: user[:role], expiresIn: 3600 }.to_json
end

get "/api/v1/productos" do
  content_type :json
  authenticate_bearer!
  items = INVENTARIO.values
  if params["categoria"]
    items = items.select { |p| p[:categoria].casecmp?(params["categoria"]) }
  end
  items.to_json
end

get "/api/v1/productos/:id" do
  content_type :json
  authenticate_bearer!
  item = INVENTARIO[params[:id].to_i]
  halt 404, { error: "Producto no encontrado" }.to_json unless item
  item.to_json
end

post "/api/v1/productos" do
  content_type :json
  require_admin!
  data = json_body
  id = $next_id
  $next_id += 1
  item = {
    id: id, sku: data["sku"], nombre: data["nombre"],
    categoria: data["categoria"], precio: data["precio"].to_f, stock: data["stock"].to_i
  }
  INVENTARIO[id] = item
  status 201
  item.to_json
end

put "/api/v1/productos/:id" do
  content_type :json
  require_admin!
  id = params[:id].to_i
  halt 404, { error: "Producto no encontrado" }.to_json unless INVENTARIO.key?(id)
  data = json_body
  INVENTARIO[id] = {
    id: id, sku: data["sku"], nombre: data["nombre"],
    categoria: data["categoria"], precio: data["precio"].to_f, stock: data["stock"].to_i
  }
  INVENTARIO[id].to_json
end

patch "/api/v1/productos/:id" do
  content_type :json
  require_admin!
  id = params[:id].to_i
  item = INVENTARIO[id]
  halt 404, { error: "Producto no encontrado" }.to_json unless item
  data = json_body
  item[:nombre] = data["nombre"] if data.key?("nombre")
  item[:categoria] = data["categoria"] if data.key?("categoria")
  item[:precio] = data["precio"].to_f if data.key?("precio")
  item[:stock] = data["stock"].to_i if data.key?("stock")
  item.to_json
end

delete "/api/v1/productos/:id" do
  content_type :json
  require_admin!
  id = params[:id].to_i
  halt 404, { error: "Producto no encontrado" }.to_json unless INVENTARIO.delete(id)
  status 204
  ""
end

# ==================== SOAP 1.1 + WSDL ====================
get "/soap" do
  content_type "text/xml; charset=utf-8"
  File.read(WSDL_FILE).gsub("http://localhost:8087/soap", "http://localhost:8086/soap")
end

post "/soap" do
  content_type "text/xml; charset=utf-8"
  doc = Nokogiri::XML(request.body.read)
  api_key = doc.at_xpath("//*[local-name()='ApiKey']")&.text&.strip
  usuario = doc.at_xpath("//*[local-name()='Usuario']")&.text&.strip
  return soap_fault("soapenv:Client.Unauthorized", "ApiKey SOAP invalida") unless api_key == SOAP_API_KEY
  user = USERS[usuario]
  return soap_fault("soapenv:Client.Unauthorized", "Usuario SOAP invalido") unless user

  op_node = doc.at_xpath("//*[local-name()='Body']/*[1]")
  op_name = op_node&.name

  case op_name
  when "ConsultarStockRequest"
    pid = op_node.at_xpath(".//*[local-name()='productoId']")&.text.to_i
    p = INVENTARIO[pid]
    return soap_fault("soapenv:Client.NotFound", "Producto no encontrado") unless p
    soap_envelope(
      "<inv:ConsultarStockResponse>" \
      "<inv:productoId>#{p[:id]}</inv:productoId><inv:sku>#{p[:sku]}</inv:sku>" \
      "<inv:nombre>#{p[:nombre]}</inv:nombre><inv:precioUnitario>#{format('%.2f', p[:precio])}</inv:precioUnitario>" \
      "<inv:stockDisponible>#{p[:stock]}</inv:stockDisponible></inv:ConsultarStockResponse>"
    )
  when "CalcularCotizacionRequest"
    pid = op_node.at_xpath(".//*[local-name()='productoId']")&.text.to_i
    qty = op_node.at_xpath(".//*[local-name()='cantidad']")&.text.to_i
    iva_rate = op_node.at_xpath(".//*[local-name()='tasaIva']")&.text.to_f
    p = INVENTARIO[pid]
    return soap_fault("soapenv:Client.NotFound", "Producto no encontrado") unless p
    sub = p[:precio] * qty
    iva = sub * iva_rate
    soap_envelope(
      "<inv:CalcularCotizacionResponse>" \
      "<inv:productoId>#{p[:id]}</inv:productoId><inv:nombre>#{p[:nombre]}</inv:nombre>" \
      "<inv:cantidad>#{qty}</inv:cantidad><inv:subtotal>#{format('%.2f', sub)}</inv:subtotal>" \
      "<inv:iva>#{format('%.2f', iva)}</inv:iva><inv:total>#{format('%.2f', sub + iva)}</inv:total>" \
      "<inv:stockSuficiente>#{p[:stock] >= qty}</inv:stockSuficiente></inv:CalcularCotizacionResponse>"
    )
  when "RegistrarMovimientoStockRequest"
    return soap_fault("soapenv:Client.Forbidden", "Requiere rol admin") unless user[:role] == "admin"
    pid = op_node.at_xpath(".//*[local-name()='productoId']")&.text.to_i
    delta = op_node.at_xpath(".//*[local-name()='deltaCantidad']")&.text.to_i
    motivo = op_node.at_xpath(".//*[local-name()='motivo']")&.text.to_s
    p = INVENTARIO[pid]
    return soap_fault("soapenv:Client.NotFound", "Producto no encontrado") unless p
    anterior = p[:stock]
    nuevo = anterior + delta
    return soap_fault("soapenv:Client.BusinessRule", "Stock insuficiente") if nuevo < 0
    p[:stock] = nuevo
    soap_envelope(
      "<inv:RegistrarMovimientoStockResponse>" \
      "<inv:productoId>#{p[:id]}</inv:productoId><inv:stockAnterior>#{anterior}</inv:stockAnterior>" \
      "<inv:stockNuevo>#{nuevo}</inv:stockNuevo><inv:motivo>#{motivo}</inv:motivo>" \
      "<inv:estado>ACTUALIZADO</inv:estado></inv:RegistrarMovimientoStockResponse>"
    )
  else
    soap_fault("soapenv:Client", "Operacion desconocida: #{op_name}")
  end
end
