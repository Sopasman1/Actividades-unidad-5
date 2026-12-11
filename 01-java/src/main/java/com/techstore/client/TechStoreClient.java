package com.techstore.client;

import com.techstore.soap.InventarioSoapService;
import jakarta.xml.ws.Service;

import javax.xml.namespace.QName;
import java.net.URI;
import java.net.URL;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;

public class TechStoreClient {
    private static final String REST_BASE = "http://localhost:8081/api/v1";
    private static final String WSDL_URL = "http://localhost:8082/soap/inventario?wsdl";

    public static void main(String[] args) throws Exception {
        HttpClient http = HttpClient.newHttpClient();

        System.out.println("=== 1. CONSUMO RESTful (Java HttpClient) ===");
        HttpRequest loginReq = HttpRequest.newBuilder(URI.create(REST_BASE + "/auth/login"))
                .header("Content-Type", "application/json")
                .POST(HttpRequest.BodyPublishers.ofString("{\"username\":\"admin\",\"password\":\"admin123\"}"))
                .build();
        HttpResponse<String> loginRes = http.send(loginReq, HttpResponse.BodyHandlers.ofString());
        System.out.println("LOGIN (" + loginRes.statusCode() + "): " + loginRes.body());
        String token = loginRes.body().split("\"token\":\"")[1].split("\"")[0];

        HttpRequest listReq = HttpRequest.newBuilder(URI.create(REST_BASE + "/productos"))
                .header("Authorization", "Bearer " + token)
                .GET().build();
        System.out.println("GET /productos: " + http.send(listReq, HttpResponse.BodyHandlers.ofString()).body());

        HttpRequest postReq = HttpRequest.newBuilder(URI.create(REST_BASE + "/productos"))
                .header("Authorization", "Bearer " + token)
                .header("Content-Type", "application/json")
                .POST(HttpRequest.BodyPublishers.ofString(
                        "{\"sku\":\"MON-4K-27\",\"nombre\":\"Monitor 4K 27\",\"categoria\":\"Monitores\",\"precio\":7499.5,\"stock\":8}"))
                .build();
        System.out.println("POST /productos: " + http.send(postReq, HttpResponse.BodyHandlers.ofString()).body());

        System.out.println("\n=== 2. CONSUMO SOAP (JAX-WS Dynamic Proxy) ===");
        Service service = Service.create(
                new URL(WSDL_URL),
                new QName("http://techstore.example.com/soap/inventario", "InventarioSoapService")
        );
        InventarioSoapService port = service.getPort(InventarioSoapService.class);
        System.out.println("ConsultarStock: " + port.consultarStock("SOAP-SECRET-KEY-2026", "admin", 1));
        System.out.println("CalcularCotizacion: " + port.calcularCotizacion("SOAP-SECRET-KEY-2026", "viewer", 1, 2, 0.16));
        System.out.println("RegistrarMovimientoStock: " + port.registrarMovimientoStock("SOAP-SECRET-KEY-2026", "admin", 1, -1, "Venta Java Client"));
    }
}
