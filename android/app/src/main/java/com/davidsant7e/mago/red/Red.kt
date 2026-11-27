package com.davidsant7e.mago.red

import android.content.Context
import android.net.ConnectivityManager
import android.net.Network
import android.net.NetworkCapabilities
import org.json.JSONObject
import java.io.BufferedReader
import java.io.InputStreamReader
import java.io.OutputStreamWriter
import java.net.DatagramPacket
import java.net.DatagramSocket
import java.net.Inet4Address
import java.net.InetAddress
import java.net.InetSocketAddress
import java.net.Socket
import java.net.SocketTimeoutException

/** Utilidades de red: siempre por el Wi-Fi (aunque los datos móviles estén encendidos). */
object Red {

    /** La red Wi-Fi conectada, o null. */
    fun wifi(c: Context): Network? {
        val cm = c.getSystemService(ConnectivityManager::class.java) ?: return null
        @Suppress("DEPRECATION")
        return cm.allNetworks.firstOrNull { n ->
            cm.getNetworkCapabilities(n)?.hasTransport(NetworkCapabilities.TRANSPORT_WIFI) == true
        }
    }

    /** IPv4 del celular en el Wi-Fi y su prefijo (ej. 192.168.1.37 /24). */
    fun miIp(c: Context, n: Network): Pair<Inet4Address, Int>? {
        val cm = c.getSystemService(ConnectivityManager::class.java) ?: return null
        val la = cm.getLinkProperties(n)?.linkAddresses ?: return null
        val a = la.firstOrNull { it.address is Inet4Address } ?: return null
        return (a.address as Inet4Address) to a.prefixLength
    }

    /** Socket TCP por el Wi-Fi con tiempos de espera razonables. */
    fun conectar(n: Network, ip: String, puerto: Int, espera: Int = 3000): Socket {
        val s = n.socketFactory.createSocket()
        try {
            s.tcpNoDelay = true
            s.connect(InetSocketAddress(InetAddress.getByName(ip), puerto), espera)
            return s
        } catch (e: Exception) {
            runCatching { s.close() }
            throw e
        }
    }

    /**
     * Busca PCs con El Mago abierto: pregunta por difusión en la red y junta respuestas durante [ms].
     * Si el router aísla los equipos (red de invitados), no encontrará nada: entonces se escribe la IP a mano.
     */
    fun buscar(c: Context, ms: Int = 1500): List<Pc> {
        val n = wifi(c) ?: return emptyList()
        val encontrados = LinkedHashMap<String, Pc>()
        DatagramSocket().use { s ->
            n.bindSocket(s)
            s.broadcast = true
            s.soTimeout = 250
            val datos = Protocolo.PREGUNTA.toByteArray(Charsets.UTF_8)
            val destinos = ArrayList<InetAddress>()
            destinos += InetAddress.getByName("255.255.255.255")
            miIp(c, n)?.let { (ip, pre) -> destinos += InetAddress.getByAddress(Protocolo.difusion(ip.address, pre)) }
            val fin = System.currentTimeMillis() + ms
            var envios = 0
            val buf = ByteArray(2048)
            while (System.currentTimeMillis() < fin) {
                if (envios < 3) { // tres veces por si se pierde algún paquete
                    destinos.forEach { d -> runCatching { s.send(DatagramPacket(datos, datos.size, d, Protocolo.PUERTO_DESCUBRIR)) } }
                    envios++
                }
                try {
                    val pk = DatagramPacket(buf, buf.size)
                    s.receive(pk)
                    val j = JSONObject(String(pk.data, 0, pk.length, Charsets.UTF_8))
                    if (j.optString("t") != "pc") continue
                    val ip = pk.address.hostAddress ?: continue
                    val pc = Pc(j.optString("nombre", "PC").take(40), ip, j.optInt("puerto", Protocolo.PUERTO_TCP), j.optString("id"))
                    encontrados[pc.id.ifEmpty { ip }] = pc
                } catch (_: SocketTimeoutException) {
                } catch (_: Exception) {
                }
            }
        }
        return encontrados.values.toList()
    }

    /**
     * [motivo]: código (p. ej. "no-emparejado"); [mensaje]: texto fijo de la app para la persona.
     * Un rechazo llega antes de que el PC demuestre quién es: nunca se muestra su texto tal cual.
     */
    class Rechazo(val motivo: String, val mensaje: String = motivo) : Exception(mensaje)

    private fun rechazoDelPc(m: String): Rechazo = Rechazo(m, when {
        m == "emparejar-cerrado" -> "En el PC pulsa «Emparejar celular» y escribe el código que aparece."
        m == "version" -> "El PC espera otra versión de El Mago: actualiza la app."
        m == "no-emparejado" || m == "llave-invalida" -> "El PC no reconoce este celular: empareja otra vez con el código del PC."
        m.startsWith("Código incorrecto") -> "Código incorrecto. Revisa el código que muestra el PC."
        m.startsWith("Demasiados intentos") -> "Demasiados intentos desde este celular. Espera un minuto."
        else -> "El PC rechazó la conexión."
    })

    /** Conexión abierta, autenticada en los dos sentidos y cifrada con el PC. */
    class Sesion(val socket: Socket, val entrada: BufferedReader, private val salida: OutputStreamWriter, private val canal: Canal, val pcId: String, val pcNombre: String) {
        /** Manda un mensaje (se cifra y se firma). */
        fun enviar(linea: String) = synchronized(salida) { salida.write(canal.cerrar(linea)); salida.write("\n"); salida.flush() }

        /** Siguiente mensaje del PC en claro, o null si cerró. Lanza [CanalRoto] si alguien lo cambió. */
        fun leer(): String? {
            val l = entrada.readLine() ?: return null
            val j = runCatching { JSONObject(l) }.getOrNull() ?: throw CanalRoto("Mensaje dañado")
            return canal.abrir(j.optString("t"), if (j.has("q")) j.optLong("q") else null,
                j.optString("iv", null), j.optString("c", null), j.optString("m", null))
        }

        fun cerrar() = runCatching { socket.close() }
    }

    private class Saludo(val s: Socket, val ent: BufferedReader, val sal: OutputStreamWriter, val reto: String, val pcId: String, val pcNombre: String)

    private fun saludar(n: Network, pc: Pc): Saludo {
        val s = conectar(n, pc.ip, pc.puerto)
        try {
            s.soTimeout = 8000
            val ent = BufferedReader(InputStreamReader(s.getInputStream(), Charsets.UTF_8))
            val sal = OutputStreamWriter(s.getOutputStream(), Charsets.UTF_8)
            val reto = JSONObject(ent.readLine() ?: throw Rechazo("El PC cerró la conexión"))
            if (reto.optString("t") != "reto") throw Rechazo("Eso no parece El Mago")
            if (reto.optInt("v", 1) < Protocolo.VERSION) throw Rechazo("El Mago del PC es una versión vieja: actualízalo (git pull e Instalar.bat).")
            val pcId = reto.optString("id")
            // Si ya conocemos el PC, el que contesta debe decir que es ese mismo (y luego demostrarlo).
            if (pc.id.isNotEmpty() && pcId != pc.id) throw Rechazo("Ese no es tu PC (otro equipo contestó en ${pc.ip}).")
            return Saludo(s, ent, sal, reto.getString("n"), pcId, reto.optString("pc", pc.nombre))
        } catch (e: Exception) {
            runCatching { s.close() }
            throw e
        }
    }

    private fun responder(h: Saludo, tipo: String, clave: String, idCel: String, nombreCel: String, nonce: String): JSONObject {
        val firma = Cifra.firmar(clave, if (tipo == "par") "par1" else "cel", h.reto, nonce, h.pcId, idCel)
        h.sal.write(Protocolo.autenticar(tipo, idCel, nombreCel, nonce, firma) + "\n")
        h.sal.flush()
        val r = JSONObject(h.ent.readLine() ?: throw Rechazo("El PC cerró la conexión"))
        when (r.optString("t")) {
            "ok" -> {
                // El PC también demuestra que tiene el código (al emparejar) o la llave (al conectar).
                val esperada = Cifra.firmar(clave, if (tipo == "par") "par2" else "pc", h.reto, nonce, h.pcId, idCel)
                if (!Cifra.iguales(esperada, r.optString("h"))) throw Rechazo("Ese no es tu PC: no pudo demostrar quién es.")
                return r
            }
            "rechazo" -> throw rechazoDelPc(r.optString("m", ""))
            else -> throw Rechazo("Respuesta desconocida")
        }
    }

    /**
     * Empareja con el [codigo] que muestra el PC. Devuelve la llave (derivada, no viaja por la red)
     * y el PC con su id verificado. Cierra la conexión al terminar.
     */
    fun emparejar(n: Network, pc: Pc, almacen: Almacen, codigo: String): Pair<Pc, String> {
        val cod = Codigo.normalizar(codigo)
        if (cod.length != Codigo.LARGO) throw Rechazo("El código tiene ${Codigo.LARGO} letras y números (como ABCD-EFGH-JKMN-PQRS).")
        val h = saludar(n, pc.copy(id = ""))
        try {
            val nonce = Cifra.aleatorio(16)
            responder(h, "par", cod, almacen.idCelular, almacen.nombreCelular, nonce)
            val llave = Cifra.llaveDesdeCodigo(cod, h.reto, nonce, h.pcId, almacen.idCelular)
            return Pc(h.pcNombre.ifBlank { pc.nombre }, pc.ip, pc.puerto, h.pcId) to llave
        } finally {
            runCatching { h.s.close() }
        }
    }

    /** Abre la sesión con la [llave] guardada: autenticación en los dos sentidos y canal cifrado. */
    fun abrir(n: Network, pc: Pc, almacen: Almacen, llave: String): Sesion {
        val h = saludar(n, pc)
        try {
            val nonce = Cifra.aleatorio(16)
            responder(h, "auth", llave, almacen.idCelular, almacen.nombreCelular, nonce)
            return Sesion(h.s, h.ent, h.sal, Canal(llave, h.reto, nonce, false), h.pcId, h.pcNombre)
        } catch (e: Exception) {
            runCatching { h.s.close() }
            throw e
        }
    }
}
