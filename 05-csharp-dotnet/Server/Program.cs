using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:8087");

var app = builder.Build();

const string JwtSecret = "TechStore-Super-Secret-Key-2026-Unidad5!";
const string SoapApiKey = "SOAP-SECRET-KEY-2026";

var users = new Dictionary<string, (string Password, string Role)>
{
    ["admin"] = ("admin123", "admin"),
    ["viewer"] = ("viewer123", "viewer")
};

var inventario = new ConcurrentDictionary<int, Producto>();
inventario[1] = new Producto(1, "LAP-PRO-15", "Laptop Pro 15", "Computo", 18500.00m, 12);
inventario[2] = new Producto(2, "MOU-ERG-01", "Mouse Ergonomico Wireless", "Perifericos", 890.00m, 35);
inventario[3] = new Producto(3, "TEC-MEC-RGB", "Teclado Mecanico RGB", "Perifericos", 1650.00m, 20);
int nextId = 3;

static string Base64UrlEncode(byte[] bytes) =>
    Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

static byte[] Base64UrlDecode(string input)
{
    string padded = input.Replace('-', '+').Replace('_', '/');
    padded += (padded.Length % 4) switch { 2 => "==", 3 => "=", _ => "" };
    return Convert.FromBase64String(padded);
}

static string HmacSha256(string data)
{
    using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(JwtSecret));
    return Base64UrlEncode(hmac.ComputeHash(Encoding.UTF8.GetBytes(data)));
}

static string GenerateJwt(string username, string role)
{
    var header = Base64UrlEncode(Encoding.UTF8.GetBytes("{\"alg\":\"HS256\",\"typ\":\"JWT\"}"));
    var exp = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds();
    var payload = Base64UrlEncode(Encoding.UTF8.GetBytes(
        JsonSerializer.Serialize(new { sub = username, role, exp })));
    var sig = HmacSha256($"{header}.{payload}");
    return $"{header}.{payload}.{sig}";
}

static (bool Ok, string? Role) ValidateBearer(HttpRequest req)
{
    var auth = req.Headers.Authorization.ToString();
    if (!auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return (false, null);
    var parts = auth[7..].Trim().Split('.');
    if (parts.Length != 3) return (false, null);
    if (!CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(HmacSha256($"{parts[0]}.{parts[1]}")),
            Encoding.UTF8.GetBytes(parts[2])))
        return (false, null);

    using var doc = JsonDocument.Parse(Base64UrlDecode(parts[1]));
    if (doc.RootElement.TryGetProperty("exp", out var expEl) &&
        expEl.GetInt64() < DateTimeOffset.UtcNow.ToUnixTimeSeconds())
        return (false, null);

    var role = doc.RootElement.TryGetProperty("role", out var rEl) ? rEl.GetString() : null;
    return (role is not null, role);
}

// ==================== OPENAPI / SWAGGER ====================
app.MapGet("/swagger/v1/openapi.yaml", () =>
{
    var path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "docs", "02-especificacion-openapi.yaml"));
    if (!File.Exists(path)) path = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "docs", "02-especificacion-openapi.yaml"));
    return File.Exists(path)
        ? Results.Text(File.ReadAllText(path), "application/yaml")
        : Results.NotFound(new { error = "Especificacion OpenAPI no encontrada" });
});

app.MapGet("/swagger", () => Results.Content("""
<!DOCTYPE html>
<html lang="es">
<head>
  <meta charset="utf-8" />
  <title>TechStore C# API - Swagger UI</title>
  <link rel="stylesheet" href="https://unpkg.com/swagger-ui-dist@5/swagger-ui.css" />
</head>
<body>
  <div id="swagger-ui"></div>
  <script src="https://unpkg.com/swagger-ui-dist@5/swagger-ui-bundle.js"></script>
  <script>
    SwaggerUIBundle({ url: '/swagger/v1/openapi.yaml', dom_id: '#swagger-ui' });
  </script>
</body>
</html>
""", "text/html"));

// ==================== RESTful API (JSON) ====================
app.MapGet("/api/v1/health", () => Results.Ok(new
{
    status = "ok",
    service = "techstore-api",
    language = "C# / .NET (ASP.NET Core)"
}));

app.MapPost("/api/v1/auth/login", (LoginRequest req) =>
{
    if (!users.TryGetValue(req.Username, out var u) || u.Password != req.Password)
        return Results.Json(new { error = "Credenciales invalidas" }, statusCode: 401);

    return Results.Ok(new
    {
        token = GenerateJwt(req.Username, u.Role),
        tokenType = "Bearer",
        role = u.Role,
        expiresIn = 3600
    });
});

app.MapGet("/api/v1/productos", (HttpRequest req, string? categoria) =>
{
    var (ok, _) = ValidateBearer(req);
    if (!ok) return Results.Json(new { error = "Token Bearer requerido o invalido" }, statusCode: 401);

    var list = inventario.Values
        .Where(p => string.IsNullOrWhiteSpace(categoria) || p.Categoria.Equals(categoria, StringComparison.OrdinalIgnoreCase))
        .OrderBy(p => p.Id)
        .ToList();
    return Results.Ok(list);
});

app.MapGet("/api/v1/productos/{id:int}", (HttpRequest req, int id) =>
{
    var (ok, _) = ValidateBearer(req);
    if (!ok) return Results.Json(new { error = "No autenticado" }, statusCode: 401);

    return inventario.TryGetValue(id, out var p)
        ? Results.Ok(p)
        : Results.NotFound(new { error = "Producto no encontrado" });
});

app.MapPost("/api/v1/productos", (HttpRequest req, ProductoInput input) =>
{
    var (ok, role) = ValidateBearer(req);
    if (!ok) return Results.Json(new { error = "No autenticado" }, statusCode: 401);
    if (role != "admin") return Results.Json(new { error = "Requiere rol admin" }, statusCode: 403);

    var id = Interlocked.Increment(ref nextId);
    var p = new Producto(id, input.Sku, input.Nombre, input.Categoria, input.Precio, input.Stock);
    inventario[id] = p;
    return Results.Created($"/api/v1/productos/{id}", p);
});

app.MapPut("/api/v1/productos/{id:int}", (HttpRequest req, int id, ProductoInput input) =>
{
    var (ok, role) = ValidateBearer(req);
    if (!ok) return Results.Json(new { error = "No autenticado" }, statusCode: 401);
    if (role != "admin") return Results.Json(new { error = "Requiere rol admin" }, statusCode: 403);
    if (!inventario.ContainsKey(id)) return Results.NotFound(new { error = "Producto no encontrado" });

    var updated = new Producto(id, input.Sku, input.Nombre, input.Categoria, input.Precio, input.Stock);
    inventario[id] = updated;
    return Results.Ok(updated);
});

app.MapPatch("/api/v1/productos/{id:int}", (HttpRequest req, int id, ProductoPatch patch) =>
{
    var (ok, role) = ValidateBearer(req);
    if (!ok) return Results.Json(new { error = "No autenticado" }, statusCode: 401);
    if (role != "admin") return Results.Json(new { error = "Requiere rol admin" }, statusCode: 403);
    if (!inventario.TryGetValue(id, out var p)) return Results.NotFound(new { error = "Producto no encontrado" });

    var updated = p with
    {
        Nombre = patch.Nombre ?? p.Nombre,
        Categoria = patch.Categoria ?? p.Categoria,
        Precio = patch.Precio ?? p.Precio,
        Stock = patch.Stock ?? p.Stock
    };
    inventario[id] = updated;
    return Results.Ok(updated);
});

app.MapDelete("/api/v1/productos/{id:int}", (HttpRequest req, int id) =>
{
    var (ok, role) = ValidateBearer(req);
    if (!ok) return Results.Json(new { error = "No autenticado" }, statusCode: 401);
    if (role != "admin") return Results.Json(new { error = "Requiere rol admin" }, statusCode: 403);

    return inventario.TryRemove(id, out _)
        ? Results.NoContent()
        : Results.NotFound(new { error = "Producto no encontrado" });
});

// ==================== SOAP 1.1 + WSDL ====================
static string SoapEnvelope(string bodyXml) =>
    $"""<?xml version="1.0" encoding="utf-8"?><soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/" xmlns:inv="http://techstore.example.com/soap/inventario"><soapenv:Body>{bodyXml}</soapenv:Body></soapenv:Envelope>""";

static IResult SoapFault(string code, string message) =>
    Results.Content(
        SoapEnvelope($"<soapenv:Fault><faultcode>{code}</faultcode><faultstring>{System.Security.SecurityElement.Escape(message)}</faultstring></soapenv:Fault>"),
        "text/xml; charset=utf-8",
        statusCode: 500);

app.MapGet("/soap", (HttpRequest req) =>
{
    var wsdlPath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "docs", "03-contrato-inventario.wsdl"));
    if (!File.Exists(wsdlPath))
        wsdlPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "docs", "03-contrato-inventario.wsdl"));
    if (!File.Exists(wsdlPath))
        return Results.NotFound("WSDL no encontrado");

    var wsdl = File.ReadAllText(wsdlPath);
    return Results.Content(wsdl, "text/xml; charset=utf-8");
});

app.MapPost("/soap", async (HttpRequest req) =>
{
    using var reader = new StreamReader(req.Body, Encoding.UTF8);
    var xml = await reader.ReadToEndAsync();
    try
    {
        var doc = XDocument.Parse(xml);
        string? LocalVal(XContainer container, string name) =>
            container.Descendants().FirstOrDefault(e => e.Name.LocalName == name)?.Value.Trim();

        var apiKey = LocalVal(doc, "ApiKey");
        var usuario = LocalVal(doc, "Usuario");
        if (apiKey != SoapApiKey)
            return SoapFault("soapenv:Client.Unauthorized", "ApiKey SOAP invalida");
        if (usuario is null || !users.TryGetValue(usuario, out var userRec))
            return SoapFault("soapenv:Client.Unauthorized", "Usuario SOAP invalido");

        var bodyEl = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Body");
        var opEl = bodyEl?.Elements().FirstOrDefault();
        if (opEl is null) return SoapFault("soapenv:Client", "Cuerpo SOAP vacio");

        var inv = CultureInfo.InvariantCulture;
        switch (opEl.Name.LocalName)
        {
            case "ConsultarStockRequest":
            {
                int pid = int.Parse(LocalVal(opEl, "productoId") ?? "0", inv);
                if (!inventario.TryGetValue(pid, out var p))
                    return SoapFault("soapenv:Client.NotFound", $"Producto {pid} no encontrado");
                var body = $"<inv:ConsultarStockResponse><inv:productoId>{p.Id}</inv:productoId><inv:sku>{p.Sku}</inv:sku><inv:nombre>{p.Nombre}</inv:nombre><inv:precioUnitario>{p.Precio.ToString("F2", inv)}</inv:precioUnitario><inv:stockDisponible>{p.Stock}</inv:stockDisponible></inv:ConsultarStockResponse>";
                return Results.Content(SoapEnvelope(body), "text/xml; charset=utf-8");
            }
            case "CalcularCotizacionRequest":
            {
                int pid = int.Parse(LocalVal(opEl, "productoId") ?? "0", inv);
                int qty = int.Parse(LocalVal(opEl, "cantidad") ?? "0", inv);
                decimal tasa = decimal.Parse(LocalVal(opEl, "tasaIva") ?? "0.16", inv);
                if (!inventario.TryGetValue(pid, out var p))
                    return SoapFault("soapenv:Client.NotFound", $"Producto {pid} no encontrado");
                decimal sub = p.Precio * qty;
                decimal iva = Math.Round(sub * tasa, 2);
                decimal total = sub + iva;
                string suf = p.Stock >= qty ? "true" : "false";
                var body = $"<inv:CalcularCotizacionResponse><inv:productoId>{p.Id}</inv:productoId><inv:nombre>{p.Nombre}</inv:nombre><inv:cantidad>{qty}</inv:cantidad><inv:subtotal>{sub.ToString("F2", inv)}</inv:subtotal><inv:iva>{iva.ToString("F2", inv)}</inv:iva><inv:total>{total.ToString("F2", inv)}</inv:total><inv:stockSuficiente>{suf}</inv:stockSuficiente></inv:CalcularCotizacionResponse>";
                return Results.Content(SoapEnvelope(body), "text/xml; charset=utf-8");
            }
            case "RegistrarMovimientoStockRequest":
            {
                if (userRec.Role != "admin")
                    return SoapFault("soapenv:Client.Forbidden", "Requiere rol admin");
                int pid = int.Parse(LocalVal(opEl, "productoId") ?? "0", inv);
                int delta = int.Parse(LocalVal(opEl, "deltaCantidad") ?? "0", inv);
                string motivo = LocalVal(opEl, "motivo") ?? "";
                if (!inventario.TryGetValue(pid, out var p))
                    return SoapFault("soapenv:Client.NotFound", $"Producto {pid} no encontrado");
                int nuevo = p.Stock + delta;
                if (nuevo < 0) return SoapFault("soapenv:Client.BusinessRule", "Stock insuficiente");
                inventario[pid] = p with { Stock = nuevo };
                var body = $"<inv:RegistrarMovimientoStockResponse><inv:productoId>{p.Id}</inv:productoId><inv:stockAnterior>{p.Stock}</inv:stockAnterior><inv:stockNuevo>{nuevo}</inv:stockNuevo><inv:motivo>{System.Security.SecurityElement.Escape(motivo)}</inv:motivo><inv:estado>ACTUALIZADO</inv:estado></inv:RegistrarMovimientoStockResponse>";
                return Results.Content(SoapEnvelope(body), "text/xml; charset=utf-8");
            }
            default:
                return SoapFault("soapenv:Client", $"Operacion desconocida: {opEl.Name.LocalName}");
        }
    }
    catch (Exception ex)
    {
        return SoapFault("soapenv:Server", ex.Message);
    }
});

Console.WriteLine("====================================================");
Console.WriteLine("  TechStore C# / .NET Server activo en :8087");
Console.WriteLine("  RESTful : http://localhost:8087/api/v1/productos");
Console.WriteLine("  Swagger : http://localhost:8087/swagger");
Console.WriteLine("  SOAP    : http://localhost:8087/soap?wsdl");
Console.WriteLine("====================================================");

app.Run();

record LoginRequest(string Username, string Password);
record Producto(int Id, string Sku, string Nombre, string Categoria, decimal Precio, int Stock);
record ProductoInput(string Sku, string Nombre, string Categoria, decimal Precio, int Stock);
record ProductoPatch(string? Nombre, string? Categoria, decimal? Precio, int? Stock);
