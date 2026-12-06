package com.davidsant7e.mago.ui

/** ¿Hay alguna pantalla de El Mago a la vista? La burbuja solo sale cuando no. Se usa en el hilo principal. */
object EnApp {
    private var abiertas = 0
    val visible get() = abiertas > 0

    /** Avisa al servicio de la burbuja cuando se entra o se sale de la app. */
    var alCambiar: (() -> Unit)? = null

    fun entra() { if (abiertas++ == 0) alCambiar?.invoke() }
    fun sale() { if (--abiertas == 0) alCambiar?.invoke() }
}
