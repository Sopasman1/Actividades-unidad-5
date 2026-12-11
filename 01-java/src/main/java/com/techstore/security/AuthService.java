package com.techstore.security;

import javax.crypto.Mac;
import javax.crypto.spec.SecretKeySpec;
import java.nio.charset.StandardCharsets;
import java.time.Instant;
import java.util.Base64;
import java.util.Map;

public class AuthService {
    private static final String JWT_SECRET = System.getenv().getOrDefault(
            "TECHSTORE_JWT_SECRET", "TechStore-Super-Secret-Key-2026-Unidad5!");
    public static final String SOAP_API_KEY = System.getenv().getOrDefault(
            "TECHSTORE_SOAP_API_KEY", "SOAP-SECRET-KEY-2026");

    private static final Map<String, String[]> USERS = Map.of(
            "admin", new String[]{"admin123", "admin"},
            "viewer", new String[]{"viewer123", "viewer"}
    );

    public static String authenticate(String username, String password) {
        String[] record = USERS.get(username);
        if (record == null || !record[0].equals(password)) return null;
        return record[1];
    }

    public static String getRole(String username) {
        String[] record = USERS.get(username);
        return record == null ? null : record[1];
    }

    public static String generateJwt(String username, String role) {
        long exp = Instant.now().getEpochSecond() + 3600;
        String header = b64Url("{\"alg\":\"HS256\",\"typ\":\"JWT\"}");
        String payload = b64Url("{\"sub\":\"" + username + "\",\"role\":\"" + role + "\",\"exp\":" + exp + "}");
        String signature = hmacSha256(header + "." + payload);
        return header + "." + payload + "." + signature;
    }

    public static String validateAndGetRole(String authHeader) {
        if (authHeader == null || !authHeader.startsWith("Bearer ")) return null;
        String token = authHeader.substring(7).trim();
        String[] parts = token.split("\\.");
        if (parts.length != 3) return null;
        if (!hmacSha256(parts[0] + "." + parts[1]).equals(parts[2])) return null;
        String payloadJson = new String(Base64.getUrlDecoder().decode(parts[1]), StandardCharsets.UTF_8);
        if (payloadJson.contains("\"role\":\"admin\"")) return "admin";
        if (payloadJson.contains("\"role\":\"viewer\"")) return "viewer";
        return null;
    }

    private static String b64Url(String text) {
        return Base64.getUrlEncoder().withoutPadding().encodeToString(text.getBytes(StandardCharsets.UTF_8));
    }

    private static String hmacSha256(String data) {
        try {
            Mac mac = Mac.getInstance("HmacSHA256");
            mac.init(new SecretKeySpec(JWT_SECRET.getBytes(StandardCharsets.UTF_8), "HmacSHA256"));
            return Base64.getUrlEncoder().withoutPadding().encodeToString(mac.doFinal(data.getBytes(StandardCharsets.UTF_8)));
        } catch (Exception e) {
            throw new RuntimeException(e);
        }
    }
}
