package com.davidsant7e.mago.red

import kotlin.math.hypot

/** Mensajes de mouse para el PC. El botón es "izq", "der" o "medio". */
object Mouse {
    fun mover(x: Int, y: Int) = """{"t":"mover","x":$x,"y":$y}"""
    fun rueda(y: Int) = """{"t":"rueda","y":$y}"""
    fun clic(boton: String) = """{"t":"boton","b":"$boton","a":"clic"}"""
    fun bajar(boton: String) = """{"t":"boton","b":"$boton","a":"bajar"}"""
    fun subir(boton: String) = """{"t":"boton","b":"$boton","a":"subir"}"""
}

/**
 * Convierte los dedos sobre el panel en mensajes de mouse. Kotlin puro: se prueba sin Android.
 *  - Un dedo mueve el puntero; un toque corto es clic izquierdo.
 *  - Dos dedos mueven la rueda; un toque corto con dos dedos es clic derecho.
 *
 * Las posiciones son el centro de los dedos apoyados, en píxeles; [densidad] = píxeles por dp.
 */
class GestosMouse(private val densidad: Float, private val mover: (String) -> Unit, private val clic: (String) -> Unit) {
    private var x = 0f
    private var y = 0f
    private var inicio = 0L
    private var recorrido = 0f
    private var maxDedos = 0
    private var restoX = 0f
    private var restoY = 0f
    private var restoRueda = 0f

    private val arrastra get() = recorrido > UMBRAL_DP * densidad

    fun abajo(x: Float, y: Float, ms: Long) {
        inicio = ms
        recorrido = 0f
        maxDedos = 0
        restoX = 0f; restoY = 0f; restoRueda = 0f
        dedos(1, x, y)
    }

    /** Cambió cuántos dedos hay: se toma el nuevo centro sin mover nada. */
    fun dedos(n: Int, x: Float, y: Float) {
        maxDedos = maxOf(maxDedos, n)
        this.x = x; this.y = y
    }

    fun mueve(n: Int, x: Float, y: Float) {
        val dx = x - this.x
        val dy = y - this.y
        this.x = x; this.y = y
        recorrido += hypot(dx, dy)
        if (!arrastra) return // temblor del dedo en un toque
        if (n >= 2) rueda(dy) else if (maxDedos == 1) puntero(dx, dy)
    }

    fun arriba(ms: Long) {
        if (arrastra || ms - inicio > TOQUE_MS) return
        when (maxDedos) {
            1 -> clic(Mouse.clic("izq"))
            2 -> clic(Mouse.clic("der"))
        }
    }

    private fun puntero(dx: Float, dy: Float) {
        restoX += dx / densidad * PUNTERO_POR_DP
        restoY += dy / densidad * PUNTERO_POR_DP
        val px = restoX.toInt()
        val py = restoY.toInt()
        if (px == 0 && py == 0) return
        restoX -= px; restoY -= py
        mover(Mouse.mover(px, py))
    }

    private fun rueda(dy: Float) {
        restoRueda += dy / densidad * RUEDA_POR_DP
        val pasos = (restoRueda / PASO_RUEDA).toInt()
        if (pasos == 0) return
        restoRueda -= pasos * PASO_RUEDA
        mover(Mouse.rueda(pasos * PASO_RUEDA))
    }

    companion object {
        const val UMBRAL_DP = 6f
        const val TOQUE_MS = 300L
        const val PUNTERO_POR_DP = 2.5f
        const val RUEDA_POR_DP = 4f
        const val PASO_RUEDA = 40 // un tercio de paso de rueda
    }
}
