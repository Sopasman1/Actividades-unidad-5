package com.techstore.repository;

import com.techstore.model.Producto;
import java.util.*;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.atomic.AtomicInteger;
import java.util.stream.Collectors;

public class InventarioRepository {
    private static final InventarioRepository INSTANCE = new InventarioRepository();
    private final Map<Integer, Producto> store = new ConcurrentHashMap<>();
    private final AtomicInteger seq = new AtomicInteger(0);

    private InventarioRepository() {
        create(new Producto(0, "LAP-PRO-15", "Laptop Pro 15", "Computo", 18500.00, 12));
        create(new Producto(0, "MOU-ERG-01", "Mouse Ergonomico Wireless", "Perifericos", 890.00, 35));
        create(new Producto(0, "TEC-MEC-RGB", "Teclado Mecanico RGB", "Perifericos", 1650.00, 20));
    }

    public static InventarioRepository getInstance() {
        return INSTANCE;
    }

    public List<Producto> findAll(String categoria) {
        return store.values().stream()
                .filter(p -> categoria == null || categoria.isBlank()
                        || p.getCategoria().equalsIgnoreCase(categoria))
                .sorted(Comparator.comparingInt(Producto::getId))
                .collect(Collectors.toList());
    }

    public Optional<Producto> findById(int id) {
        return Optional.ofNullable(store.get(id));
    }

    public Producto create(Producto p) {
        int id = seq.incrementAndGet();
        p.setId(id);
        store.put(id, p);
        return p;
    }

    public Optional<Producto> replace(int id, Producto p) {
        if (!store.containsKey(id)) return Optional.empty();
        p.setId(id);
        store.put(id, p);
        return Optional.of(p);
    }

    public Optional<Producto> patch(int id, Map<String, Object> fields) {
        Producto existing = store.get(id);
        if (existing == null) return Optional.empty();
        if (fields.containsKey("nombre")) existing.setNombre(String.valueOf(fields.get("nombre")));
        if (fields.containsKey("categoria")) existing.setCategoria(String.valueOf(fields.get("categoria")));
        if (fields.containsKey("precio")) existing.setPrecio(((Number) fields.get("precio")).doubleValue());
        if (fields.containsKey("stock")) existing.setStock(((Number) fields.get("stock")).intValue());
        return Optional.of(existing);
    }

    public boolean delete(int id) {
        return store.remove(id) != null;
    }
}
