Imports System
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Net.Http.Json
Imports System.Text
Imports System.Text.Json
Imports System.Threading.Tasks

Module Program
    Sub Main(args As String())
        RunAsync(args).GetAwaiter().GetResult()
    End Sub

    Async Function RunAsync(args As String()) As Task
        Dim baseUrl = If(args.Length > 0, args(0).TrimEnd("/"c), "http://localhost:8088")
        Using http As New HttpClient()
            Console.WriteLine($"=== 1. CONSUMO RESTful (VB.NET HttpClient -> {baseUrl}) ===")
            Console.WriteLine("GET /health: " & Await http.GetStringAsync($"{baseUrl}/api/v1/health"))

            Dim loginRes = Await http.PostAsJsonAsync($"{baseUrl}/api/v1/auth/login", New With {.username = "admin", .password = "admin123"})
            loginRes.EnsureSuccessStatusCode()
            Dim loginText = Await loginRes.Content.ReadAsStringAsync()
            Dim token = JsonDocument.Parse(loginText).RootElement.GetProperty("token").GetString()
            http.DefaultRequestHeaders.Authorization = New AuthenticationHeaderValue("Bearer", token)
            Console.WriteLine("LOGIN OK (JWT recibido)")

            Console.WriteLine("GET /productos: " & Await http.GetStringAsync($"{baseUrl}/api/v1/productos"))

            Dim postRes = Await http.PostAsJsonAsync($"{baseUrl}/api/v1/productos", New With {
                .sku = "MON-4K-27", .nombre = "Monitor 4K 27 pulgadas", .categoria = "Monitores", .precio = 7499.5D, .stock = 8
            })
            Dim createdBody = Await postRes.Content.ReadAsStringAsync()
            Console.WriteLine($"POST /productos ({CInt(postRes.StatusCode)}): {createdBody}")
            Dim createdId = JsonDocument.Parse(createdBody).RootElement.GetProperty("id").GetInt32()

            Dim patchReq As New HttpRequestMessage(HttpMethod.Patch, $"{baseUrl}/api/v1/productos/{createdId}") With {
                .Content = New StringContent("{""stock"":19}", Encoding.UTF8, "application/json")
            }
            Dim patchRes = Await http.SendAsync(patchReq)
            Console.WriteLine($"PATCH /productos/{createdId} ({CInt(patchRes.StatusCode)}): {Await patchRes.Content.ReadAsStringAsync()}")

            Dim delRes = Await http.DeleteAsync($"{baseUrl}/api/v1/productos/{createdId}")
            Console.WriteLine($"DELETE /productos/{createdId} ({CInt(delRes.StatusCode)})")

            Console.WriteLine(vbLf & $"=== 2. CONSUMO SOAP 1.1 + WSDL (VB.NET -> {baseUrl}/soap) ===")
            Dim wsdl = Await http.GetStringAsync($"{baseUrl}/soap?wsdl")
            Console.WriteLine($"GET /soap?wsdl OK ({wsdl.Length} bytes)")

            Console.WriteLine("ConsultarStock -> " & Await CallSoapAsync(http, baseUrl, "ConsultarStock", "<inv:ConsultarStockRequest><inv:productoId>1</inv:productoId></inv:ConsultarStockRequest>"))
            Console.WriteLine("CalcularCotizacion -> " & Await CallSoapAsync(http, baseUrl, "CalcularCotizacion", "<inv:CalcularCotizacionRequest><inv:productoId>1</inv:productoId><inv:cantidad>2</inv:cantidad><inv:tasaIva>0.16</inv:tasaIva></inv:CalcularCotizacionRequest>"))
            Console.WriteLine("RegistrarMovimientoStock -> " & Await CallSoapAsync(http, baseUrl, "RegistrarMovimientoStock", "<inv:RegistrarMovimientoStockRequest><inv:productoId>1</inv:productoId><inv:deltaCantidad>-1</inv:deltaCantidad><inv:motivo>Venta VB.NET Client</inv:motivo></inv:RegistrarMovimientoStockRequest>"))
        End Using
    End Function

    Async Function CallSoapAsync(http As HttpClient, baseUrl As String, action As String, bodyXml As String) As Task(Of String)
        Dim envelope = $"<?xml version=""1.0"" encoding=""utf-8""?><soapenv:Envelope xmlns:soapenv=""http://schemas.xmlsoap.org/soap/envelope/"" xmlns:inv=""http://techstore.example.com/soap/inventario""><soapenv:Header><inv:AuthHeader><inv:ApiKey>SOAP-SECRET-KEY-2026</inv:ApiKey><inv:Usuario>admin</inv:Usuario></inv:AuthHeader></soapenv:Header><soapenv:Body>{bodyXml}</soapenv:Body></soapenv:Envelope>"
        Using req As New HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/soap")
            req.Headers.Add("SOAPAction", $"""http://techstore.example.com/soap/inventario/{action}""")
            req.Content = New StringContent(envelope, Encoding.UTF8, "text/xml")
            Dim res = Await http.SendAsync(req)
            Return $"HTTP {CInt(res.StatusCode)}: {Await res.Content.ReadAsStringAsync()}"
        End Using
    End Function
End Module
