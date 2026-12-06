package com.davidsant7e.mago.red

/** Atajos de teclado ("ctrl+d", "f5") que se mandan al PC. */
object Atajo {
    val MODIFICADORES = listOf("ctrl", "alt", "shift", "win")

    /** Teclas del PC y cómo se muestran (las mismas que acepta Traductor en Protocolo.cs). */
    val TECLAS: Map<String, String> = LinkedHashMap<String, String>().apply {
        ('a'..'z').forEach { put(it.toString(), it.uppercase()) }
        ('0'..'9').forEach { put(it.toString(), it.toString()) }
        (1..12).forEach { put("f$it", "F$it") }
        putAll(listOf(
            "enter" to "⏎", "tab" to "Tab", "esc" to "Esc", "space" to "Espacio", "backspace" to "⌫", "delete" to "Supr",
            "insert" to "Ins", "left" to "←", "right" to "→", "up" to "↑", "down" to "↓", "home" to "Inicio", "end" to "Fin",
            "pgup" to "RePág", "pgdn" to "AvPág", "win" to "Win", "plus" to "+", "minus" to "−", "printscreen" to "ImpPnt",
            "mute" to "Silencio", "voldown" to "Vol −", "volup" to "Vol +", "playpause" to "⏯",
        ))
    }

    val INICIALES = listOf("ctrl+d", "ctrl+c", "ctrl+v", "ctrl+x", "ctrl+z", "ctrl+a", "ctrl+s", "ctrl+f", "ctrl+w", "ctrl+t",
        "alt+tab", "alt+f4", "win+d", "win+e", "f5")

    /** Siempre en el mismo orden (ctrl, alt, shift, win), para no guardar dos veces el mismo. */
    fun armar(mods: Set<String>, tecla: String): String = (MODIFICADORES.filter { it in mods } + tecla).joinToString("+")

    fun mensaje(atajo: String): String = if ('+' in atajo) Protocolo.combo(atajo) else Protocolo.tecla(atajo)

    /** "ctrl+d" → "Ctrl+D" */
    fun mostrar(atajo: String): String = atajo.split("+").joinToString("+") { p ->
        if (p in MODIFICADORES) p.replaceFirstChar { it.uppercase() } else TECLAS[p] ?: p
    }

    fun valido(atajo: String): Boolean {
        val p = atajo.split("+")
        return p.last() in TECLAS && p.dropLast(1).all { it in MODIFICADORES }
    }
}
