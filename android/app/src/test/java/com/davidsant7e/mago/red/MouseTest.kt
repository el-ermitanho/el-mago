package com.davidsant7e.mago.red

import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test

class MouseTest {
    private val movs = ArrayList<String>()
    private val clics = ArrayList<String>()
    private val g = GestosMouse(1f, { movs += it }, { clics += it })

    @Test fun toqueEsClicIzquierdo() {
        g.abajo(10f, 10f, 0); g.mueve(1, 12f, 11f); g.arriba(100)
        assertEquals(listOf(Mouse.clic("izq")), clics)
        assertTrue(movs.isEmpty())
    }

    @Test fun toqueConDosDedosEsClicDerecho() {
        g.abajo(10f, 10f, 0); g.dedos(2, 60f, 10f); g.dedos(1, 110f, 10f); g.arriba(150)
        assertEquals(listOf(Mouse.clic("der")), clics)
        assertTrue(movs.isEmpty())
    }

    @Test fun toqueLargoNoHaceClic() {
        g.abajo(10f, 10f, 0); g.arriba(800)
        assertTrue(clics.isEmpty())
    }

    @Test fun arrastrarMueveYNoHaceClic() {
        g.abajo(0f, 0f, 0); g.mueve(1, 10f, -10f); g.arriba(100)
        assertEquals(listOf(Mouse.mover(25, -25)), movs)
        assertTrue(clics.isEmpty())
    }

    @Test fun losMovimientosPequenosSeAcumulan() {
        g.abajo(0f, 0f, 0)
        g.mueve(1, 10f, 0f)
        movs.clear()
        for (i in 1..100) g.mueve(1, 10f + i * 0.1f, 0f)
        val total = movs.sumOf { Regex("\"x\":(-?\\d+)").find(it)!!.groupValues[1].toInt() }
        assertTrue("total $total", total in 24..25)
    }

    @Test fun dosDedosMuevenLaRueda() {
        g.abajo(0f, 0f, 0); g.dedos(2, 0f, 0f); g.mueve(2, 0f, 30f)
        assertEquals(listOf(Mouse.rueda(120)), movs)
        g.mueve(2, 0f, 0f)
        assertEquals(Mouse.rueda(-120), movs.last())
        // Al levantar un dedo, el otro no mueve el puntero.
        g.dedos(1, 50f, 0f); g.mueve(1, 90f, 0f)
        assertEquals(2, movs.size)
    }

    @Test fun atajos() {
        assertEquals("ctrl+d", Atajo.armar(setOf("ctrl"), "d"))
        assertEquals("ctrl+shift+f5", Atajo.armar(linkedSetOf("shift", "ctrl"), "f5"))
        assertEquals(Protocolo.combo("ctrl+d"), Atajo.mensaje("ctrl+d"))
        assertEquals(Protocolo.tecla("f5"), Atajo.mensaje("f5"))
        assertEquals("Ctrl+D", Atajo.mostrar("ctrl+d"))
        assertEquals("Ctrl++", Atajo.mostrar("ctrl+plus"))
        assertTrue(Atajo.INICIALES.all { Atajo.valido(it) })
        assertFalse(Atajo.valido(""))
        assertFalse(Atajo.valido("hack+d"))
    }
}
