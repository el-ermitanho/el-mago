package com.davidsant7e.mago.red

import java.security.MessageDigest
import java.security.SecureRandom
import java.util.Base64
import javax.crypto.Cipher
import javax.crypto.Mac
import javax.crypto.spec.IvParameterSpec
import javax.crypto.spec.SecretKeySpec

/**
 * Seguridad del protocolo 2 (igual que windows/src/Protocolo.cs: Codigo, Cifra, Canal).
 * Solo Kotlin puro: se prueba en el JVM con los mismos vectores que Windows.
 *
 * - Emparejar: código de 16 caracteres (80 bits) que el PC muestra 2 minutos y sirve una vez.
 *   La llave no viaja: los dos la derivan del código.
 * - Autenticación en los dos sentidos, atada a la conexión (reto del PC + nonce del celular).
 * - Después, cada mensaje va cifrado (AES-256-CBC) y firmado (HMAC-SHA256) con número de orden.
 */
object Codigo {
    const val ALFABETO = "0123456789ABCDEFGHJKMNPQRSTVWXYZ"
    const val LARGO = 16

    /** Lo que escribió la persona → código canónico (mayúsculas, sin guiones; O→0, I/L→1). */
    fun normalizar(s: String): String = buildString {
        for (c0 in s.uppercase()) {
            val c = when (c0) { 'O' -> '0'; 'I', 'L' -> '1'; else -> c0 }
            if (ALFABETO.indexOf(c) >= 0) append(c)
        }
    }

    fun valido(s: String) = normalizar(s).length == LARGO
}

object Cifra {
    private val azar = SecureRandom()

    fun hmac(clave: ByteArray, mensaje: String): ByteArray {
        val mac = Mac.getInstance("HmacSHA256")
        mac.init(SecretKeySpec(clave, "HmacSHA256"))
        return mac.doFinal(mensaje.toByteArray(Charsets.UTF_8))
    }

    fun hex(b: ByteArray) = b.joinToString("") { "%02x".format(it) }

    fun aleatorio(bytes: Int) = hex(ByteArray(bytes).also { azar.nextBytes(it) })

    fun transcripcion(etiqueta: String, retoPc: String, nonceCel: String, idPc: String, idCel: String) =
        "$etiqueta|$retoPc|$nonceCel|$idPc|$idCel"

    /** Firma en hexadecimal con una clave de texto (código o llave). Igual que Cifra.Firmar en Windows. */
    fun firmar(clave: String, etiqueta: String, retoPc: String, nonceCel: String, idPc: String, idCel: String): String =
        hex(hmac(clave.toByteArray(Charsets.UTF_8), transcripcion(etiqueta, retoPc, nonceCel, idPc, idCel)))

    fun llaveDesdeCodigo(codigo: String, retoPc: String, nonceCel: String, idPc: String, idCel: String) =
        firmar(codigo, "llave", retoPc, nonceCel, idPc, idCel)

    /** Comparación en tiempo constante. */
    fun iguales(a: String?, b: String?): Boolean =
        a != null && b != null && MessageDigest.isEqual(a.toByteArray(Charsets.UTF_8), b.toByteArray(Charsets.UTF_8))
}

class CanalRoto(m: String) : Exception(m)

/** Canal cifrado y firmado de una sesión. Mismo formato que Canal en Windows. */
class Canal(llave: String, retoPc: String, nonceCel: String, soyPc: Boolean) {
    private val cifrar: ByteArray
    private val firmar: ByteArray
    private val dirSalida = if (soyPc) "pc>cel" else "cel>pc"
    private val dirEntrada = if (soyPc) "cel>pc" else "pc>cel"
    private var qSalida = 0L
    private var qEntrada = 0L
    private val azar = SecureRandom()

    init {
        val sesion = Cifra.hmac(llave.toByteArray(Charsets.UTF_8), "sesion|$retoPc|$nonceCel")
        cifrar = Cifra.hmac(sesion, "cifrar")
        firmar = Cifra.hmac(sesion, "firmar")
    }

    private fun mac(dir: String, q: Long, iv: String, c: String) = Cifra.hex(Cifra.hmac(firmar, "$dir|$q|$iv|$c"))

    @Synchronized fun cerrar(plano: String): String {
        val iv = ByteArray(16).also { azar.nextBytes(it) }
        val ci = Cipher.getInstance("AES/CBC/PKCS5Padding")
        ci.init(Cipher.ENCRYPT_MODE, SecretKeySpec(cifrar, "AES"), IvParameterSpec(iv))
        val c = Base64.getEncoder().encodeToString(ci.doFinal(plano.toByteArray(Charsets.UTF_8)))
        val q = ++qSalida
        val ivHex = Cifra.hex(iv)
        return """{"t":"s","q":$q,"iv":"$ivHex","c":"$c","m":"${mac(dirSalida, q, ivHex, c)}"}"""
    }

    /** [t], [q], [iv], [c], [m] del marco recibido. Devuelve el mensaje en claro o lanza [CanalRoto]. */
    @Synchronized fun abrir(t: String?, q: Long?, ivHex: String?, c: String?, m: String?): String {
        if (t != "s") throw CanalRoto("Mensaje sin cifrar en una sesión cifrada")
        if (q == null || ivHex == null || c == null || m == null) throw CanalRoto("Mensaje incompleto")
        if (!Cifra.iguales(mac(dirEntrada, q, ivHex, c), m)) throw CanalRoto("Firma inválida")
        if (q != qEntrada + 1) throw CanalRoto("Mensaje fuera de orden")
        qEntrada = q
        if (ivHex.length != 32) throw CanalRoto("IV inválido")
        val iv = ByteArray(16) { ivHex.substring(2 * it, 2 * it + 2).toInt(16).toByte() }
        val ci = Cipher.getInstance("AES/CBC/PKCS5Padding")
        ci.init(Cipher.DECRYPT_MODE, SecretKeySpec(cifrar, "AES"), IvParameterSpec(iv))
        return String(ci.doFinal(Base64.getDecoder().decode(c)), Charsets.UTF_8)
    }
}
