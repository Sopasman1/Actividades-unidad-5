package com.techstore.server;

import com.techstore.rest.ProductoResource;
import com.techstore.soap.InventarioSoapServiceImpl;
import jakarta.xml.ws.Endpoint;
import org.glassfish.grizzly.http.server.HttpServer;
import org.glassfish.jersey.grizzly2.httpserver.GrizzlyHttpServerFactory;
import org.glassfish.jersey.server.ResourceConfig;

import java.net.URI;

public class WebServicesServer {
    public static final String REST_URI = "http://localhost:8081/";
    public static final String SOAP_URI = "http://localhost:8082/soap/inventario";

    public static void main(String[] args) throws Exception {
        ResourceConfig rc = new ResourceConfig(ProductoResource.class);
        HttpServer restServer = GrizzlyHttpServerFactory.createHttpServer(URI.create(REST_URI), rc);
        Endpoint soapEndpoint = Endpoint.publish(SOAP_URI, new InventarioSoapServiceImpl());

        System.out.println("====================================================");
        System.out.println("  TechStore Java Server activo");
        System.out.println("  RESTful (JAX-RS): " + REST_URI + "api/v1/productos");
        System.out.println("  SOAP (JAX-WS)   : " + SOAP_URI + "?wsdl");
        System.out.println("====================================================");
        System.out.println("Presione ENTER para detener...");
        System.in.read();

        soapEndpoint.stop();
        restServer.shutdownNow();
    }
}
