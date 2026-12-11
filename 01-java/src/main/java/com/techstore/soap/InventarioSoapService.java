package com.techstore.soap;

import jakarta.jws.WebMethod;
import jakarta.jws.WebParam;
import jakarta.jws.WebService;
import jakarta.jws.soap.SOAPBinding;

@WebService(targetNamespace = "http://techstore.example.com/soap/inventario", name = "InventarioSoapPortType")
@SOAPBinding(style = SOAPBinding.Style.DOCUMENT)
public interface InventarioSoapService {

    @WebMethod(action = "http://techstore.example.com/soap/inventario/ConsultarStock")
    String consultarStock(
            @WebParam(name = "apiKey", header = true) String apiKey,
            @WebParam(name = "usuario", header = true) String usuario,
            @WebParam(name = "productoId") int productoId
    );

    @WebMethod(action = "http://techstore.example.com/soap/inventario/CalcularCotizacion")
    String calcularCotizacion(
            @WebParam(name = "apiKey", header = true) String apiKey,
            @WebParam(name = "usuario", header = true) String usuario,
            @WebParam(name = "productoId") int productoId,
            @WebParam(name = "cantidad") int cantidad,
            @WebParam(name = "tasaIva") double tasaIva
    );

    @WebMethod(action = "http://techstore.example.com/soap/inventario/RegistrarMovimientoStock")
    String registrarMovimientoStock(
            @WebParam(name = "apiKey", header = true) String apiKey,
            @WebParam(name = "usuario", header = true) String usuario,
            @WebParam(name = "productoId") int productoId,
            @WebParam(name = "deltaCantidad") int deltaCantidad,
            @WebParam(name = "motivo") String motivo
    );
}
