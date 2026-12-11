using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

var baseUrl = args.Length > 0 ? args[0].TrimEnd('/') : "http://localhost:8087";
using var http = new HttpClient();

Console.WriteLine($"=== 1. CONSUMO RESTful (C# HttpClient -> {baseUrl}) ===");
var health = await http.GetStringAsync($"{baseUrl}/api/v1/health");
Console.WriteLine($"GET /health: {health}");

var loginRes = await http.PostAsJsonAsync($"{baseUrl}/api/v1/auth/login", new { username = "admin", password = "admin123" });
loginRes.EnsureSuccessStatusCode();
using var loginJson = JsonDocument.Parse(await loginRes.Content.ReadAsStringAsync());
var token = loginJson.RootElement.GetProperty("token").GetString()!;
http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
Console.WriteLine($"LOGIN OK (role={loginJson.RootElement.GetProperty("role").GetString()})");

Console.WriteLine("GET /productos: " + await http.GetStringAsync($"{baseUrl}/api/v1/productos"));

var postRes = await http.PostAsJsonAsync($"{baseUrl}/api/v1/productos", new
{
    sku = "MON-4K-27", nombre = "Monitor 4K 27 pulgadas", categoria = "Monitores", precio = 7499.50, stock = 8
});
var createdBody = await postRes.Content.ReadAsStringAsync();
Console.WriteLine($"POST /productos ({(int)postRes.StatusCode}): {createdBody}");
int createdId = JsonDocument.Parse(createdBody).RootElement.GetProperty("id").GetInt32();

var putRes = await http.PutAsJsonAsync($"{baseUrl}/api/v1/productos/{createdId}", new
{
    sku = "MON-4K-27-PRO", nombre = "Monitor 4K 27 Pro HDR", categoria = "Monitores", precio = 8199.00, stock = 10
});
Console.WriteLine($"PUT /productos/{createdId} ({(int)putRes.StatusCode}): {await putRes.Content.ReadAsStringAsync()}");

var patchReq = new HttpRequestMessage(HttpMethod.Patch, $"{baseUrl}/api/v1/productos/{createdId}")
{
    Content = new StringContent("{\"stock\":15}", Encoding.UTF8, "application/json")
};
var patchRes = await http.SendAsync(patchReq);
Console.WriteLine($"PATCH /productos/{createdId} ({(int)patchRes.StatusCode}): {await patchRes.Content.ReadAsStringAsync()}");

var delRes = await http.DeleteAsync($"{baseUrl}/api/v1/productos/{createdId}");
Console.WriteLine($"DELETE /productos/{createdId} ({(int)delRes.StatusCode})");

Console.WriteLine($"\n=== 2. CONSUMO SOAP 1.1 + WSDL (C# -> {baseUrl}/soap) ===");
var wsdl = await http.GetStringAsync($"{baseUrl}/soap?wsdl");
Console.WriteLine($"GET /soap?wsdl OK ({wsdl.Length} bytes)");

async Task<string> CallSoapAsync(string action, string bodyXml)
{
    var envelope = $"""
        <?xml version="1.0" encoding="utf-8"?>
        <soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/" xmlns:inv="http://techstore.example.com/soap/inventario">
          <soapenv:Header>
            <inv:AuthHeader>
              <inv:ApiKey>SOAP-SECRET-KEY-2026</inv:ApiKey>
              <inv:Usuario>admin</inv:Usuario>
            </inv:AuthHeader>
          </soapenv:Header>
          <soapenv:Body>{bodyXml}</soapenv:Body>
        </soapenv:Envelope>
        """;
    using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/soap");
    req.Headers.Add("SOAPAction", $"\"http://techstore.example.com/soap/inventario/{action}\"");
    req.Content = new StringContent(envelope, Encoding.UTF8, "text/xml");
    var res = await http.SendAsync(req);
    return $"HTTP {(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}";
}

Console.WriteLine("ConsultarStock -> " + await CallSoapAsync("ConsultarStock", "<inv:ConsultarStockRequest><inv:productoId>1</inv:productoId></inv:ConsultarStockRequest>"));
Console.WriteLine("CalcularCotizacion -> " + await CallSoapAsync("CalcularCotizacion", "<inv:CalcularCotizacionRequest><inv:productoId>1</inv:productoId><inv:cantidad>2</inv:cantidad><inv:tasaIva>0.16</inv:tasaIva></inv:CalcularCotizacionRequest>"));
Console.WriteLine("RegistrarMovimientoStock -> " + await CallSoapAsync("RegistrarMovimientoStock", "<inv:RegistrarMovimientoStockRequest><inv:productoId>1</inv:productoId><inv:deltaCantidad>-1</inv:deltaCantidad><inv:motivo>Venta C# Client</inv:motivo></inv:RegistrarMovimientoStockRequest>"));
