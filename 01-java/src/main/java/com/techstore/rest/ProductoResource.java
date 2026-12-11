package com.techstore.rest;

import com.techstore.model.Producto;
import com.techstore.repository.InventarioRepository;
import com.techstore.security.AuthService;
import jakarta.ws.rs.*;
import jakarta.ws.rs.core.*;
import java.util.*;

@Path("/api/v1")
@Produces(MediaType.APPLICATION_JSON)
@Consumes(MediaType.APPLICATION_JSON)
public class ProductoResource {
    private final InventarioRepository repo = InventarioRepository.getInstance();

    @GET
    @Path("/health")
    public Response health() {
        return Response.ok(Map.of("status", "ok", "service", "techstore-api", "language", "Java (JAX-RS / JAX-WS)")).build();
    }

    @POST
    @Path("/auth/login")
    public Response login(Map<String, String> body) {
        String user = body.get("username");
        String pass = body.get("password");
        String role = AuthService.authenticate(user, pass);
        if (role == null) {
            return Response.status(Response.Status.UNAUTHORIZED).entity(Map.of("error", "Credenciales invalidas")).build();
        }
        String token = AuthService.generateJwt(user, role);
        return Response.ok(Map.of("token", token, "tokenType", "Bearer", "role", role, "expiresIn", 3600)).build();
    }

    @GET
    @Path("/productos")
    public Response listar(@HeaderParam("Authorization") String auth, @QueryParam("categoria") String categoria) {
        if (AuthService.validateAndGetRole(auth) == null) return unauthorized();
        return Response.ok(repo.findAll(categoria)).build();
    }

    @GET
    @Path("/productos/{id}")
    public Response obtener(@HeaderParam("Authorization") String auth, @PathParam("id") int id) {
        if (AuthService.validateAndGetRole(auth) == null) return unauthorized();
        return repo.findById(id)
                .map(p -> Response.ok(p).build())
                .orElse(Response.status(Response.Status.NOT_FOUND).entity(Map.of("error", "Producto no encontrado")).build());
    }

    @POST
    @Path("/productos")
    public Response crear(@HeaderParam("Authorization") String auth, Producto p) {
        String role = AuthService.validateAndGetRole(auth);
        if (role == null) return unauthorized();
        if (!"admin".equals(role)) return forbidden();
        Producto created = repo.create(p);
        return Response.status(Response.Status.CREATED).entity(created).build();
    }

    @PUT
    @Path("/productos/{id}")
    public Response reemplazar(@HeaderParam("Authorization") String auth, @PathParam("id") int id, Producto p) {
        String role = AuthService.validateAndGetRole(auth);
        if (role == null) return unauthorized();
        if (!"admin".equals(role)) return forbidden();
        return repo.replace(id, p)
                .map(updated -> Response.ok(updated).build())
                .orElse(Response.status(Response.Status.NOT_FOUND).entity(Map.of("error", "Producto no encontrado")).build());
    }

    @PATCH
    @Path("/productos/{id}")
    public Response actualizarParcial(@HeaderParam("Authorization") String auth, @PathParam("id") int id, Map<String, Object> fields) {
        String role = AuthService.validateAndGetRole(auth);
        if (role == null) return unauthorized();
        if (!"admin".equals(role)) return forbidden();
        return repo.patch(id, fields)
                .map(updated -> Response.ok(updated).build())
                .orElse(Response.status(Response.Status.NOT_FOUND).entity(Map.of("error", "Producto no encontrado")).build());
    }

    @DELETE
    @Path("/productos/{id}")
    public Response eliminar(@HeaderParam("Authorization") String auth, @PathParam("id") int id) {
        String role = AuthService.validateAndGetRole(auth);
        if (role == null) return unauthorized();
        if (!"admin".equals(role)) return forbidden();
        if (!repo.delete(id)) {
            return Response.status(Response.Status.NOT_FOUND).entity(Map.of("error", "Producto no encontrado")).build();
        }
        return Response.noContent().build();
    }

    private Response unauthorized() {
        return Response.status(Response.Status.UNAUTHORIZED).entity(Map.of("error", "Token Bearer requerido o invalido")).build();
    }

    private Response forbidden() {
        return Response.status(Response.Status.FORBIDDEN).entity(Map.of("error", "Permisos insuficientes (requiere rol admin)")).build();
    }
}
