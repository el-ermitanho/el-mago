package com.davidsant7e.mago.red

import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotEquals
import org.junit.Assert.assertTrue
import org.junit.Assert.fail
import org.junit.Test

/** Seguridad del protocolo 2: mismos vectores que windows/tests/Pruebas.cs. */
class CifraTest {
    private val reto = "00112233445566778899aabbccddeeff"
    private val nonce = "ffeeddccbbaa99887766554433221100"

    @Test fun vectoresIgualesQueWindows() {
        assertEquals("3a4c33df0fee8038d06883b93d4872987a35209d8f2288f92740df977071ef44",
            Cifra.firmar("ABCDEFGHJKMNPQRS", "par1", reto, nonce, "pc000001", "celular01"))
        assertEquals("17539013a53ca921621122d4a01572afe7342c8397be5b99f70e54ffcd072dd3",
            Cifra.llaveDesdeCodigo("ABCDEFGHJKMNPQRS", reto, nonce, "pc000001", "celular01"))
    }

    @Test fun codigoNormalizado() {
        assertEquals("ABCDEFGH0110123", Codigo.normalizar("abcd-efgh oil 0123"))
        assertTrue(Codigo.valido("abcd-efgh-jkmn-pqrs"))
        assertFalse(Codigo.valido("123456"))
    }

    @Test fun autenticarLlevaVersionYNonce() {
        val m = Protocolo.autenticar("auth", "cel", "Moto", nonce, "ff")
        assertTrue(m.contains("\"v\":2") && m.contains("\"nc\":\"$nonce\""))
    }

    private fun abrir(c: Canal, marco: String): String {
        val j = Regex("\"(\\w+)\":(\"[^\"]*\"|\\d+)").findAll(marco).associate { it.groupValues[1] to it.groupValues[2].trim('"') }
        return c.abrir(j["t"], j["q"]?.toLong(), j["iv"], j["c"], j["m"])
    }

    private fun rechaza(f: () -> Unit) { try { f(); fail("debía rechazarse") } catch (_: CanalRoto) { } }

    @Test fun canalIdaYVuelta() {
        val pc = Canal("llave", reto, nonce, true)
        val cel = Canal("llave", reto, nonce, false)
        val m1 = cel.cerrar("""{"t":"texto","s":"Hola ñ 😀"}""")
        assertFalse(m1.contains("Hola"))
        assertEquals("""{"t":"texto","s":"Hola ñ 😀"}""", abrir(pc, m1))
        assertEquals("""{"t":"pong"}""", abrir(cel, pc.cerrar("""{"t":"pong"}""")))
    }

    @Test fun canalRechazaRepetidoDesordenadoCambiadoYReflejado() {
        val pc = Canal("llave", reto, nonce, true)
        val cel = Canal("llave", reto, nonce, false)
        val m1 = cel.cerrar("a"); abrir(pc, m1)
        rechaza { abrir(pc, m1) }
        cel.cerrar("b"); val m3 = cel.cerrar("c")
        rechaza { abrir(pc, m3) }
        val otro = Canal("llave", reto, nonce, false)
        rechaza { abrir(otro, otro.cerrar("eco")) }
        val cambiado = Canal("llave", reto, nonce, false).cerrar("abc").replace(Regex("\"c\":\"[^\"]*\""), "\"c\":\"AAAAAAAAAAAAAAAAAAAAAA==\"")
        rechaza { abrir(Canal("llave", reto, nonce, true), cambiado) }
        rechaza { abrir(Canal("otra", reto, nonce, true), Canal("llave", reto, nonce, false).cerrar("z")) }
        rechaza { abrir(Canal("llave", "r2", nonce, true), Canal("llave", reto, nonce, false).cerrar("z")) }
        rechaza { abrir(Canal("llave", reto, nonce, true), """{"t":"texto","s":"x"}""") }
    }

    @Test fun cadaMensajeLlevaIvDistinto() {
        val c = Canal("llave", reto, nonce, false)
        assertNotEquals(c.cerrar("igual"), c.cerrar("igual"))
    }
}
