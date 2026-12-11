Imports System
Imports System.Collections.Concurrent
Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Security
Imports System.Security.Cryptography
Imports System.Text
Imports System.Text.Json
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Xml.Linq
Imports Microsoft.AspNetCore.Builder
Imports Microsoft.AspNetCore.Hosting
Imports Microsoft.AspNetCore.Http

Public Class Producto
    Public Property Id As Integer
    Public Property Sku As String = ""
    Public Property Nombre As String = ""
    Public Property Categoria As String = ""
    Public Property Precio As Decimal
    Public Property Stock As Integer
End Class

Public Class LoginRequest
    Public Property Username As String = ""
    Public Property Password As String = ""
End Class

Public Class ProductoPatch
    Public Property Nombre As String
    Public Property Categoria As String
    Public Property Precio As Decimal?
    Public Property Stock As Integer?
End Class

Module Program
    Private Const JwtSecret As String = "TechStore-Super-Secret-Key-2026-Unidad5!"
    Private Const SoapApiKey As String = "SOAP-SECRET-KEY-2026"

    Private ReadOnly Users As New Dictionary(Of String, (Password As String, Role As String)) From {
        {"admin", ("admin123", "admin")},
        {"viewer", ("viewer123", "viewer")}
    }

    Private ReadOnly Inventario As New ConcurrentDictionary(Of Integer, Producto)()
    Private NextId As Integer = 3

    Private ReadOnly JsonOpts As New JsonSerializerOptions With {
        .PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        .PropertyNameCaseInsensitive = True
    }

    Sub Main(args As String())
        Inventario(1) = New Producto With {.Id = 1, .Sku = "LAP-PRO-15", .Nombre = "Laptop Pro 15", .Categoria = "Computo", .Precio = 18500D, .Stock = 12}
        Inventario(2) = New Producto With {.Id = 2, .Sku = "MOU-ERG-01", .Nombre = "Mouse Ergonomico Wireless", .Categoria = "Perifericos", .Precio = 890D, .Stock = 35}
        Inventario(3) = New Producto With {.Id = 3, .Sku = "TEC-MEC-RGB", .Nombre = "Teclado Mecanico RGB", .Categoria = "Perifericos", .Precio = 1650D, .Stock = 20}

        Dim builder = WebApplication.CreateBuilder(args)
        builder.WebHost.UseUrls("http://localhost:8088")
        Dim app = builder.Build()

        ' ==================== OPENAPI / SWAGGER ====================
        app.MapGet("/swagger/v1/openapi.yaml", Function() As IResult
            Dim p = FindDocsFile("02-especificacion-openapi.yaml")
            If p Is Nothing Then Return Results.NotFound(New With {.error = "OpenAPI no encontrado"})
            Return Results.Text(File.ReadAllText(p), "application/yaml")
        End Function)

        app.MapGet("/swagger", Function() As IResult
            Dim html = "<!DOCTYPE html><html><head><meta charset='utf-8'/><title>TechStore VB.NET API - Swagger</title>" &
                       "<link rel='stylesheet' href='https://unpkg.com/swagger-ui-dist@5/swagger-ui.css'/></head>" &
                       "<body><div id='swagger-ui'></div><script src='https://unpkg.com/swagger-ui-dist@5/swagger-ui-bundle.js'></script>" &
                       "<script>SwaggerUIBundle({url:'/swagger/v1/openapi.yaml',dom_id:'#swagger-ui'});</script></body></html>"
            Return Results.Content(html, "text/html")
        End Function)

        ' ==================== RESTful API (JSON) ====================
        app.MapGet("/api/v1/health", Function() As IResult
            Return Results.Ok(New With {.status = "ok", .service = "techstore-api", .language = "Visual Basic .NET (ASP.NET Core)"})
        End Function)

        app.MapPost("/api/v1/auth/login", Async Function(ctx As HttpContext) As Task
            Dim req = Await JsonSerializer.DeserializeAsync(Of LoginRequest)(ctx.Request.Body, JsonOpts)
            If req Is Nothing OrElse Not Users.ContainsKey(req.Username) OrElse Users(req.Username).Password <> req.Password Then
                Await Results.Json(New With {.error = "Credenciales invalidas"}, statusCode:=401).ExecuteAsync(ctx)
                Return
            End If
            Dim role = Users(req.Username).Role
            Await Results.Ok(New With {.token = GenerateJwt(req.Username, role), .tokenType = "Bearer", .role = role, .expiresIn = 3600}).ExecuteAsync(ctx)
        End Function)

        app.MapGet("/api/v1/productos", Function(ctx As HttpContext) As IResult
            Dim auth = ValidateBearer(ctx.Request)
            If Not auth.Ok Then Return Results.Json(New With {.error = "No autenticado"}, statusCode:=401)
            Dim cat = ctx.Request.Query("categoria").ToString()
            Dim items = Inventario.Values.Where(Function(p) String.IsNullOrWhiteSpace(cat) OrElse p.Categoria.Equals(cat, StringComparison.OrdinalIgnoreCase)).OrderBy(Function(p) p.Id).ToList()
            Return Results.Ok(items)
        End Function)

        app.MapGet("/api/v1/productos/{id:int}", Function(ctx As HttpContext, id As Integer) As IResult
            Dim auth = ValidateBearer(ctx.Request)
            If Not auth.Ok Then Return Results.Json(New With {.error = "No autenticado"}, statusCode:=401)
            Dim prod As Producto = Nothing
            If Not Inventario.TryGetValue(id, prod) Then Return Results.NotFound(New With {.error = "Producto no encontrado"})
            Return Results.Ok(prod)
        End Function)

        app.MapPost("/api/v1/productos", Async Function(ctx As HttpContext) As Task
            Dim auth = ValidateBearer(ctx.Request)
            If Not auth.Ok Then
                Await Results.Json(New With {.error = "No autenticado"}, statusCode:=401).ExecuteAsync(ctx)
                Return
            End If
            If auth.Role <> "admin" Then
                Await Results.Json(New With {.error = "Requiere rol admin"}, statusCode:=403).ExecuteAsync(ctx)
                Return
            End If
            Dim input = Await JsonSerializer.DeserializeAsync(Of Producto)(ctx.Request.Body, JsonOpts)
            If input Is Nothing Then
                Await Results.BadRequest(New With {.error = "Payload invalido"}).ExecuteAsync(ctx)
                Return
            End If
            input.Id = Interlocked.Increment(NextId)
            Inventario(input.Id) = input
            Await Results.Created($"/api/v1/productos/{input.Id}", input).ExecuteAsync(ctx)
        End Function)

        app.MapPut("/api/v1/productos/{id:int}", Async Function(ctx As HttpContext) As Task
            Dim id = Integer.Parse(ctx.Request.RouteValues("id").ToString(), CultureInfo.InvariantCulture)
            Dim auth = ValidateBearer(ctx.Request)
            If Not auth.Ok Then
                Await Results.Json(New With {.error = "No autenticado"}, statusCode:=401).ExecuteAsync(ctx)
                Return
            End If
            If auth.Role <> "admin" Then
                Await Results.Json(New With {.error = "Requiere rol admin"}, statusCode:=403).ExecuteAsync(ctx)
                Return
            End If
            If Not Inventario.ContainsKey(id) Then
                Await Results.NotFound(New With {.error = "Producto no encontrado"}).ExecuteAsync(ctx)
                Return
            End If
            Dim input = Await JsonSerializer.DeserializeAsync(Of Producto)(ctx.Request.Body, JsonOpts)
            If input Is Nothing Then
                Await Results.BadRequest(New With {.error = "Payload invalido"}).ExecuteAsync(ctx)
                Return
            End If
            input.Id = id
            Inventario(id) = input
            Await Results.Ok(input).ExecuteAsync(ctx)
        End Function)

        app.MapPatch("/api/v1/productos/{id:int}", Async Function(ctx As HttpContext) As Task
            Dim id = Integer.Parse(ctx.Request.RouteValues("id").ToString(), CultureInfo.InvariantCulture)
            Dim auth = ValidateBearer(ctx.Request)
            If Not auth.Ok Then
                Await Results.Json(New With {.error = "No autenticado"}, statusCode:=401).ExecuteAsync(ctx)
                Return
            End If
            If auth.Role <> "admin" Then
                Await Results.Json(New With {.error = "Requiere rol admin"}, statusCode:=403).ExecuteAsync(ctx)
                Return
            End If
            Dim prod As Producto = Nothing
            If Not Inventario.TryGetValue(id, prod) Then
                Await Results.NotFound(New With {.error = "Producto no encontrado"}).ExecuteAsync(ctx)
                Return
            End If
            Dim patch = Await JsonSerializer.DeserializeAsync(Of ProductoPatch)(ctx.Request.Body, JsonOpts)
            If patch IsNot Nothing Then
                If patch.Nombre IsNot Nothing Then prod.Nombre = patch.Nombre
                If patch.Categoria IsNot Nothing Then prod.Categoria = patch.Categoria
                If patch.Precio.HasValue Then prod.Precio = patch.Precio.Value
                If patch.Stock.HasValue Then prod.Stock = patch.Stock.Value
            End If
            Await Results.Ok(prod).ExecuteAsync(ctx)
        End Function)

        app.MapDelete("/api/v1/productos/{id:int}", Function(ctx As HttpContext, id As Integer) As IResult
            Dim auth = ValidateBearer(ctx.Request)
            If Not auth.Ok Then Return Results.Json(New With {.error = "No autenticado"}, statusCode:=401)
            If auth.Role <> "admin" Then Return Results.Json(New With {.error = "Requiere rol admin"}, statusCode:=403)
            Dim removed As Producto = Nothing
            If Not Inventario.TryRemove(id, removed) Then Return Results.NotFound(New With {.error = "Producto no encontrado"})
            Return Results.NoContent()
        End Function)

        ' ==================== SOAP 1.1 + WSDL ====================
        app.MapGet("/soap", Function() As IResult
            Dim wsdlPath = FindDocsFile("03-contrato-inventario.wsdl")
            If wsdlPath Is Nothing Then Return Results.NotFound("WSDL no encontrado")
            Dim wsdl = File.ReadAllText(wsdlPath).Replace("http://localhost:8087/soap", "http://localhost:8088/soap")
            Return Results.Content(wsdl, "text/xml; charset=utf-8")
        End Function)

        app.MapPost("/soap", Async Function(ctx As HttpContext) As Task
            Dim result As IResult
            Using reader As New StreamReader(ctx.Request.Body, Encoding.UTF8)
                Dim xml = Await reader.ReadToEndAsync()
                Try
                    Dim doc = XDocument.Parse(xml)
                    Dim apiKey = LocalVal(doc, "ApiKey")
                    Dim usuario = LocalVal(doc, "Usuario")
                    If apiKey <> SoapApiKey Then
                        result = SoapFault("soapenv:Client.Unauthorized", "ApiKey SOAP invalida")
                    ElseIf usuario Is Nothing OrElse Not Users.ContainsKey(usuario) Then
                        result = SoapFault("soapenv:Client.Unauthorized", "Usuario SOAP invalido")
                    Else
                        Dim bodyEl = doc.Descendants().FirstOrDefault(Function(e) e.Name.LocalName = "Body")
                        Dim opEl = bodyEl?.Elements().FirstOrDefault()
                        If opEl Is Nothing Then
                            result = SoapFault("soapenv:Client", "Cuerpo SOAP vacio")
                        Else
                            Dim inv = CultureInfo.InvariantCulture
                            Select Case opEl.Name.LocalName
                                Case "ConsultarStockRequest"
                                    Dim pid = Integer.Parse(If(LocalVal(opEl, "productoId"), "0"), inv)
                                    Dim p As Producto = Nothing
                                    If Not Inventario.TryGetValue(pid, p) Then
                                        result = SoapFault("soapenv:Client.NotFound", $"Producto {pid} no encontrado")
                                    Else
                                        Dim body = $"<inv:ConsultarStockResponse><inv:productoId>{p.Id}</inv:productoId><inv:sku>{p.Sku}</inv:sku><inv:nombre>{p.Nombre}</inv:nombre><inv:precioUnitario>{p.Precio.ToString("F2", inv)}</inv:precioUnitario><inv:stockDisponible>{p.Stock}</inv:stockDisponible></inv:ConsultarStockResponse>"
                                        result = Results.Content(SoapEnvelope(body), "text/xml; charset=utf-8")
                                    End If

                                Case "CalcularCotizacionRequest"
                                    Dim pid = Integer.Parse(If(LocalVal(opEl, "productoId"), "0"), inv)
                                    Dim qty = Integer.Parse(If(LocalVal(opEl, "cantidad"), "0"), inv)
                                    Dim tasa = Decimal.Parse(If(LocalVal(opEl, "tasaIva"), "0.16"), inv)
                                    Dim p As Producto = Nothing
                                    If Not Inventario.TryGetValue(pid, p) Then
                                        result = SoapFault("soapenv:Client.NotFound", $"Producto {pid} no encontrado")
                                    Else
                                        Dim subTotal = p.Precio * qty
                                        Dim iva = Math.Round(subTotal * tasa, 2)
                                        Dim total = subTotal + iva
                                        Dim suf = If(p.Stock >= qty, "true", "false")
                                        Dim body = $"<inv:CalcularCotizacionResponse><inv:productoId>{p.Id}</inv:productoId><inv:nombre>{p.Nombre}</inv:nombre><inv:cantidad>{qty}</inv:cantidad><inv:subtotal>{subTotal.ToString("F2", inv)}</inv:subtotal><inv:iva>{iva.ToString("F2", inv)}</inv:iva><inv:total>{total.ToString("F2", inv)}</inv:total><inv:stockSuficiente>{suf}</inv:stockSuficiente></inv:CalcularCotizacionResponse>"
                                        result = Results.Content(SoapEnvelope(body), "text/xml; charset=utf-8")
                                    End If

                                Case "RegistrarMovimientoStockRequest"
                                    If Users(usuario).Role <> "admin" Then
                                        result = SoapFault("soapenv:Client.Forbidden", "Requiere rol admin")
                                    Else
                                        Dim pid = Integer.Parse(If(LocalVal(opEl, "productoId"), "0"), inv)
                                        Dim delta = Integer.Parse(If(LocalVal(opEl, "deltaCantidad"), "0"), inv)
                                        Dim motivo = If(LocalVal(opEl, "motivo"), "")
                                        Dim p As Producto = Nothing
                                        If Not Inventario.TryGetValue(pid, p) Then
                                            result = SoapFault("soapenv:Client.NotFound", $"Producto {pid} no encontrado")
                                        Else
                                            Dim anterior = p.Stock
                                            Dim nuevo = anterior + delta
                                            If nuevo < 0 Then
                                                result = SoapFault("soapenv:Client.BusinessRule", "Stock insuficiente")
                                            Else
                                                p.Stock = nuevo
                                                Dim body = $"<inv:RegistrarMovimientoStockResponse><inv:productoId>{p.Id}</inv:productoId><inv:stockAnterior>{anterior}</inv:stockAnterior><inv:stockNuevo>{nuevo}</inv:stockNuevo><inv:motivo>{SecurityElement.Escape(motivo)}</inv:motivo><inv:estado>ACTUALIZADO</inv:estado></inv:RegistrarMovimientoStockResponse>"
                                                result = Results.Content(SoapEnvelope(body), "text/xml; charset=utf-8")
                                            End If
                                        End If
                                    End If

                                Case Else
                                    result = SoapFault("soapenv:Client", $"Operacion desconocida: {opEl.Name.LocalName}")
                            End Select
                        End If
                    End If
                Catch ex As Exception
                    result = SoapFault("soapenv:Server", ex.Message)
                End Try
            End Using
            Await result.ExecuteAsync(ctx)
        End Function)

        Console.WriteLine("====================================================")
        Console.WriteLine("  TechStore Visual Basic .NET Server activo en :8088")
        Console.WriteLine("  RESTful : http://localhost:8088/api/v1/productos")
        Console.WriteLine("  Swagger : http://localhost:8088/swagger")
        Console.WriteLine("  SOAP    : http://localhost:8088/soap?wsdl")
        Console.WriteLine("====================================================")

        app.Run()
    End Sub

    Private Function FindDocsFile(fileName As String) As String
        Dim candidates = {
            Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "docs", fileName)),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "docs", fileName))
        }
        Return candidates.FirstOrDefault(Function(p) File.Exists(p))
    End Function

    Private Function LocalVal(container As XContainer, name As String) As String
        Return container.Descendants().FirstOrDefault(Function(e) e.Name.LocalName = name)?.Value.Trim()
    End Function

    Private Function SoapEnvelope(bodyXml As String) As String
        Return $"<?xml version=""1.0"" encoding=""utf-8""?><soapenv:Envelope xmlns:soapenv=""http://schemas.xmlsoap.org/soap/envelope/"" xmlns:inv=""http://techstore.example.com/soap/inventario""><soapenv:Body>{bodyXml}</soapenv:Body></soapenv:Envelope>"
    End Function

    Private Function SoapFault(code As String, message As String) As IResult
        Return Results.Content(
            SoapEnvelope($"<soapenv:Fault><faultcode>{code}</faultcode><faultstring>{SecurityElement.Escape(message)}</faultstring></soapenv:Fault>"),
            "text/xml; charset=utf-8",
            statusCode:=500)
    End Function

    Private Function Base64UrlEncode(bytes As Byte()) As String
        Return Convert.ToBase64String(bytes).TrimEnd("="c).Replace("+"c, "-"c).Replace("/"c, "_"c)
    End Function

    Private Function Base64UrlDecode(input As String) As Byte()
        Dim padded = input.Replace("-"c, "+"c).Replace("_"c, "/"c)
        Select Case padded.Length Mod 4
            Case 2 : padded &= "=="
            Case 3 : padded &= "="
        End Select
        Return Convert.FromBase64String(padded)
    End Function

    Private Function HmacSha256(data As String) As String
        Using hmac As New HMACSHA256(Encoding.UTF8.GetBytes(JwtSecret))
            Return Base64UrlEncode(hmac.ComputeHash(Encoding.UTF8.GetBytes(data)))
        End Using
    End Function

    Private Function GenerateJwt(username As String, role As String) As String
        Dim header = Base64UrlEncode(Encoding.UTF8.GetBytes("{""alg"":""HS256"",""typ"":""JWT""}"))
        Dim exp = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds()
        Dim payload = Base64UrlEncode(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(New With {.sub = username, .role = role, .exp = exp})))
        Dim sig = HmacSha256($"{header}.{payload}")
        Return $"{header}.{payload}.{sig}"
    End Function

    Private Function ValidateBearer(req As HttpRequest) As (Ok As Boolean, Role As String)
        Dim auth = req.Headers.Authorization.ToString()
        If Not auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) Then Return (False, Nothing)
        Dim parts = auth.Substring(7).Trim().Split("."c)
        If parts.Length <> 3 Then Return (False, Nothing)
        Dim expected = HmacSha256($"{parts(0)}.{parts(1)}")
        If Not CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(parts(2))) Then
            Return (False, Nothing)
        End If
        Using doc = JsonDocument.Parse(Base64UrlDecode(parts(1)))
            Dim expEl As JsonElement
            If doc.RootElement.TryGetProperty("exp", expEl) AndAlso expEl.GetInt64() < DateTimeOffset.UtcNow.ToUnixTimeSeconds() Then
                Return (False, Nothing)
            End If
            Dim roleEl As JsonElement
            If doc.RootElement.TryGetProperty("role", roleEl) Then
                Return (True, roleEl.GetString())
            End If
        End Using
        Return (False, Nothing)
    End Function
End Module
