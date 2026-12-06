package com.davidsant7e.mago.ui

import android.annotation.SuppressLint
import android.content.Context
import android.view.View
import android.view.ViewGroup
import android.widget.HorizontalScrollView
import android.widget.LinearLayout
import android.widget.ScrollView
import android.widget.TextView
import android.widget.Toast
import com.davidsant7e.mago.red.Almacen
import com.davidsant7e.mago.red.Atajo
import com.davidsant7e.mago.ui.Vistas.dp

/**
 * Atajos: los guardados (un toque los manda) y un armador: elige Ctrl/Alt/Shift/Win y toca una tecla.
 * Con ★ la tecla se guarda en vez de mandarse; mantener presionado un guardado lo quita.
 */
@SuppressLint("ViewConstructor")
class PanelAtajos(c: Context, private val almacen: Almacen, private val mandar: (String) -> Unit) : LinearLayout(c) {

    private val mods = HashSet<String>()
    private val botones = HashMap<String, TextView>()
    private val guardados = Vistas.columna(c)
    private var guardando = false
    private val estrella = Vistas.tecla(c, "★") { guardando = !guardando; pintar() }

    init {
        orientation = VERTICAL
        addView(ScrollView(c).apply { addView(guardados) }, LayoutParams(LayoutParams.MATCH_PARENT, dp(c, 130)))
        addView(Vistas.margen(Vistas.texto(c, "Arma un atajo: elige y toca la tecla. Con ★ se guarda; mantén presionado uno guardado para quitarlo.", 12f, Vistas.GRIS), c, arriba = 8, abajo = 6))

        val fm = Vistas.fila(c)
        Atajo.MODIFICADORES.forEach { m ->
            val b = Vistas.tecla(c, Atajo.mostrar(m)) { if (!mods.remove(m)) mods += m; pintar() }
            botones[m] = b
            fm.addView(b, peso())
        }
        estrella.contentDescription = "Guardar atajo"
        fm.addView(estrella, peso())
        addView(fm)

        // En filas que se deslizan: letras; números y F; las demás
        Atajo.TECLAS.keys.groupBy { k -> if (k.length == 1 && k[0].isLetter()) 0 else if (k.matches(Regex("\\d|f\\d+"))) 1 else 2 }
            .toSortedMap().values.forEach { grupo ->
                val fila = Vistas.fila(c)
                grupo.forEach { k -> fila.addView(Vistas.tecla(c, Atajo.TECLAS.getValue(k)) { tecla(k) }, ajustado()) }
                addView(Vistas.margen(HorizontalScrollView(c).apply { isHorizontalScrollBarEnabled = false; addView(fila) }, c, arriba = 6))
            }
        pintar()
        listar()
    }

    private fun peso() = LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f).apply { marginEnd = dp(context, 4) }
    private fun ajustado() = LayoutParams(ViewGroup.LayoutParams.WRAP_CONTENT, ViewGroup.LayoutParams.WRAP_CONTENT).apply { marginEnd = dp(context, 6) }

    private fun tecla(k: String) {
        val atajo = Atajo.armar(mods, k)
        if (guardando) {
            almacen.atajos = (almacen.atajos + atajo).distinct()
            Toast.makeText(context, "Guardado: ${Atajo.mostrar(atajo)}", Toast.LENGTH_SHORT).show()
            listar()
        } else mandar(Atajo.mensaje(atajo))
        mods.clear()
        guardando = false
        pintar()
    }

    private fun marcar(v: TextView, si: Boolean) {
        v.background = Vistas.fondo(context, if (si) Vistas.DURAZNO else Vistas.NOCHE_CLARA, 10)
        v.setTextColor(if (si) Vistas.NOCHE else Vistas.CREMA)
    }

    private fun pintar() {
        botones.forEach { (m, b) -> marcar(b, m in mods) }
        marcar(estrella, guardando)
    }

    private fun listar() {
        guardados.removeAllViews()
        almacen.atajos.chunked(POR_FILA).forEach { grupo ->
            val fila = Vistas.fila(context)
            grupo.forEach { a ->
                fila.addView(Vistas.tecla(context, Atajo.mostrar(a)) { mandar(Atajo.mensaje(a)) }.apply {
                    setOnLongClickListener { almacen.atajos = almacen.atajos - a; listar(); true }
                }, peso())
            }
            repeat(POR_FILA - grupo.size) { fila.addView(View(context), peso()) }
            guardados.addView(Vistas.margen(fila, context, abajo = 6))
        }
    }

    private companion object { const val POR_FILA = 4 }
}
