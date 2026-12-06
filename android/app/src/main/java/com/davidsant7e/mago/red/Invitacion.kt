package com.davidsant7e.mago.red

/** Lo que dice el QR del PC (windows/src/Qr.cs): sus direcciones y el código de un solo uso. */
data class Invitacion(val ips: List<String>, val puerto: Int, val codigo: String) {
    companion object {
        private const val INICIO = "elmago://par?"
        private const val MAX_IPS = 3

        /** null si ese QR no es una invitación válida de El Mago. */
        fun leer(texto: String): Invitacion? {
            if (!texto.startsWith(INICIO)) return null
            val campos = texto.removePrefix(INICIO).split("&").associate { it.substringBefore("=") to it.substringAfter("=", "") }
            if (campos["v"] != Protocolo.VERSION.toString()) return null
            val puerto = campos["p"] ?: return null
            val dirs = campos["ip"].orEmpty().split(",").take(MAX_IPS).map { Protocolo.leerDireccion("$it:$puerto") ?: return null }
            val codigo = campos["c"]?.takeIf { Codigo.valido(it) } ?: return null
            return Invitacion(dirs.map { it.first }, dirs.first().second, Codigo.normalizar(codigo))
        }
    }
}
