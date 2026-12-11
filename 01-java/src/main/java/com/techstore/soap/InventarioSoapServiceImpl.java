package com.techstore.soap;

import com.techstore.model.Producto;
import com.techstore.repository.InventarioRepository;
import com.techstore.security.AuthService;
import jakarta.jws.WebService;

@WebService(
        endpointInterface = "com.techstore.soap.InventarioSoapService",
        serviceName = "InventarioSoapService",
        portName = "InventarioSoapPort",
        targetNamespace = "http://techstore.example.com/soap/inventario"
)
public class InventarioSoapServiceImpl implements InventarioSoapService {
    private final InventarioRepository repo = InventarioRepository.getInstance();

    private void validarAuth(String apiKey, String usuario, boolean requireAdmin) {
        if (!AuthService.SOAP_API_KEY.equals(apiKey)) {
            throw new SecurityException("SOAP Unauthorized: ApiKey invalida");
        }
        String role = AuthService.getRole(usuario);
        if (role == null) {
            throw new SecurityException("SOAP Unauthorized: Usuario desconocido");
        }
        if (requireAdmin && !"admin".equals(role)) {
            throw new SecurityException("SOAP Forbidden: Se requiere rol admin");
        }
    }

    @Override
    public String consultarStock(String apiKey, String usuario, int productoId) {
        validarAuth(apiKey, usuario, false);
        Producto p = repo.findById(productoId)
                .orElseThrow(() -> new IllegalArgumentException("Producto no encontrado: " + productoId));
        return String.format("ID=%d | SKU=%s | Nombre=%s | Precio=%.2f | Stock=%d",
                p.getId(), p.getSku(), p.getNombre(), p.getPrecio(), p.getStock());
    }

    @Override
    public String calcularCotizacion(String apiKey, String usuario, int productoId, int cantidad, double tasaIva) {
        validarAuth(apiKey, usuario, false);
        Producto p = repo.findById(productoId)
                .orElseThrow(() -> new IllegalArgumentException("Producto no encontrado: " + productoId));
        double subtotal = p.getPrecio() * cantidad;
        double iva = subtotal * tasaIva;
        double total = subtotal + iva;
        boolean suficiente = p.getStock() >= cantidad;
        return String.format("Producto=%s | Cantidad=%d | Subtotal=%.2f | IVA=%.2f | Total=%.2f | StockSuficiente=%b",
                p.getNombre(), cantidad, subtotal, iva, total, suficiente);
    }

    @Override
    public String registrarMovimientoStock(String apiKey, String usuario, int productoId, int deltaCantidad, String motivo) {
        validarAuth(apiKey, usuario, true);
        Producto p = repo.findById(productoId)
                .orElseThrow(() -> new IllegalArgumentException("Producto no encontrado: " + productoId));
        int anterior = p.getStock();
        int nuevo = anterior + deltaCantidad;
        if (nuevo < 0) throw new IllegalArgumentException("Stock insuficiente para realizar el movimiento");
        p.setStock(nuevo);
        return String.format("OK | Producto=%d | Anterior=%d | Nuevo=%d | Motivo=%s",
                productoId, anterior, nuevo, motivo);
    }
}
