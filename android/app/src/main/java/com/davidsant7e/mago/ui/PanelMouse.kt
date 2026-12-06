package com.davidsant7e.mago.ui

import android.annotation.SuppressLint
import android.content.Context
import android.view.Gravity
import android.view.MotionEvent
import android.view.View
import android.view.ViewGroup
import android.widget.LinearLayout
import com.davidsant7e.mago.red.GestosMouse
import com.davidsant7e.mago.red.Mouse
import com.davidsant7e.mago.ui.Vistas.dp

/** Panel táctil y los botones del mouse. [mover] y [clic] mandan el mensaje al PC. */
@SuppressLint("ClickableViewAccessibility", "ViewConstructor")
class PanelMouse(c: Context, mover: (String) -> Unit, private val clic: (String) -> Unit) : LinearLayout(c) {

    init {
        orientation = VERTICAL
        val gestos = GestosMouse(resources.displayMetrics.density, mover, clic)
        addView(Vistas.texto(c, "Mueve el dedo aquí\nToque: clic · Dos dedos: clic derecho o rueda", 13f, Vistas.GRIS).apply {
            gravity = Gravity.CENTER
            background = Vistas.fondo(c, Vistas.NOCHE_CLARA, 12)
            setOnTouchListener { _, ev -> tocar(gestos, ev); true }
        }, LayoutParams(LayoutParams.MATCH_PARENT, dp(c, 220)))
        val botones = Vistas.fila(c)
        botones.addView(boton("Clic izq.", "izq", 3f))
        botones.addView(boton("●", "medio", 1f).also { it.contentDescription = "Botón del medio" })
        botones.addView(boton("Clic der.", "der", 3f))
        addView(Vistas.margen(botones, c, arriba = 8))
    }

    /** El botón baja y sube con el dedo: mantenerlo y mover con otro dedo en el panel arrastra en el PC. */
    private fun boton(texto: String, b: String, peso: Float): View = Vistas.tecla(context, texto) {}.apply {
        layoutParams = LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, peso).apply { setMargins(dp(context, 2), 0, dp(context, 2), 0) }
        minHeight = dp(context, 56)
        setOnTouchListener { v, ev ->
            when (ev.actionMasked) {
                MotionEvent.ACTION_DOWN -> { v.alpha = 0.6f; clic(Mouse.bajar(b)) }
                MotionEvent.ACTION_UP, MotionEvent.ACTION_CANCEL -> { v.alpha = 1f; clic(Mouse.subir(b)) }
            }
            true
        }
    }

    private fun tocar(g: GestosMouse, ev: MotionEvent) {
        val sube = if (ev.actionMasked == MotionEvent.ACTION_POINTER_UP) ev.actionIndex else -1
        val dedos = (0 until ev.pointerCount).filter { it != sube }
        val x = dedos.map { ev.getX(it) }.average().toFloat()
        val y = dedos.map { ev.getY(it) }.average().toFloat()
        when (ev.actionMasked) {
            MotionEvent.ACTION_DOWN -> g.abajo(x, y, ev.eventTime)
            MotionEvent.ACTION_POINTER_DOWN, MotionEvent.ACTION_POINTER_UP -> g.dedos(dedos.size, x, y)
            MotionEvent.ACTION_MOVE -> g.mueve(dedos.size, x, y)
            MotionEvent.ACTION_UP -> g.arriba(ev.eventTime)
        }
    }
}
