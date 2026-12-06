package com.davidsant7e.mago.red

import com.google.zxing.BinaryBitmap
import com.google.zxing.RGBLuminanceSource
import com.google.zxing.common.HybridBinarizer
import com.google.zxing.qrcode.QRCodeReader
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Test
import java.io.File

class InvitacionTest {
    private val ejemplo = "elmago://par?v=2&ip=192.168.1.142,10.0.0.7&p=47800&c=ABCDEFGHJKMNPQRS"

    /** El QR que dibuja Windows (Pruebas.cs comprueba que es el mismo) se lee igual que con la cámara. */
    @Test fun leeElQrDeWindows() {
        val filas = File("../../windows/tests/qr-ejemplo.txt").readLines().filter { it.isNotBlank() }
        val cuadro = 6
        val lado = (filas.size + 8) * cuadro
        val px = IntArray(lado * lado) { i ->
            val f = filas.getOrNull(i / lado / cuadro - 4)
            if (f?.getOrNull(i % lado / cuadro - 4) == '1') 0x000000 else 0xffffff
        }
        val r = QRCodeReader().decode(BinaryBitmap(HybridBinarizer(RGBLuminanceSource(lado, lado, px))))
        assertEquals(ejemplo, r.text)
    }

    @Test fun invitacionValida() =
        assertEquals(Invitacion(listOf("192.168.1.142", "10.0.0.7"), 47800, "ABCDEFGHJKMNPQRS"), Invitacion.leer(ejemplo))

    @Test fun invitacionesMalas() {
        listOf("", "https://example.com", "elmago://par?", ejemplo.replace("v=2", "v=3"), ejemplo.replace("p=47800", "p=99999"),
            ejemplo.replace("&p=47800", ""), ejemplo.replace("10.0.0.7", "evil.com"), ejemplo.replace("ABCDEFGHJKMNPQRS", "ABC"),
            ejemplo.replace("192.168.1.142,10.0.0.7", "")).forEach { assertNull(it, Invitacion.leer(it)) }
    }
}
