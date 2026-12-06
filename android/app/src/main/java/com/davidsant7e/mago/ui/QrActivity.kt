package com.davidsant7e.mago.ui

import android.Manifest
import android.annotation.SuppressLint
import android.app.Activity
import android.content.Intent
import android.content.pm.PackageManager
import android.graphics.ImageFormat
import android.graphics.SurfaceTexture
import android.hardware.camera2.CameraCaptureSession
import android.hardware.camera2.CameraCharacteristics
import android.hardware.camera2.CameraDevice
import android.hardware.camera2.CameraManager
import android.hardware.camera2.CaptureRequest
import android.media.Image
import android.media.ImageReader
import android.os.Bundle
import android.os.Handler
import android.os.HandlerThread
import android.util.Size
import android.view.Gravity
import android.view.Surface
import android.view.TextureView
import android.view.ViewGroup
import android.widget.FrameLayout
import android.widget.TextView
import android.widget.Toast
import com.davidsant7e.mago.red.Invitacion
import com.davidsant7e.mago.registro.Registro
import com.google.zxing.BinaryBitmap
import com.google.zxing.PlanarYUVLuminanceSource
import com.google.zxing.ReaderException
import com.google.zxing.common.HybridBinarizer
import com.google.zxing.qrcode.QRCodeReader

/** Lee con la cámara el QR que muestra El Mago en el PC y lo devuelve en [TEXTO]. Nada sale del celular. */
class QrActivity : Activity(), TextureView.SurfaceTextureListener {

    private lateinit var vista: TextureView
    private lateinit var lbl: TextView
    private var hilo: HandlerThread? = null
    private var camara: CameraDevice? = null
    private var lector: ImageReader? = null
    private var visible = false
    private var abriendo = false
    private var pidiendo = false
    @Volatile private var listo = false

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        vista = TextureView(this).apply { surfaceTextureListener = this@QrActivity }
        lbl = Vistas.texto(this, "Apunta al QR de El Mago en el PC", 16f, Vistas.CREMA, true).apply {
            gravity = Gravity.CENTER
            setBackgroundColor(Vistas.NOCHE)
            val p = Vistas.dp(this@QrActivity, 24)
            setPadding(p, p, p, p * 2)
        }
        setContentView(FrameLayout(this).apply {
            setBackgroundColor(Vistas.NOCHE)
            addView(vista, FrameLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT, Gravity.CENTER))
            addView(lbl, FrameLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT, Gravity.BOTTOM))
        })
    }

    override fun onStart() {
        super.onStart()
        EnApp.entra()
    }

    override fun onStop() {
        EnApp.sale()
        super.onStop()
    }

    private fun conPermiso() = checkSelfPermission(Manifest.permission.CAMERA) == PackageManager.PERMISSION_GRANTED

    override fun onResume() {
        super.onResume()
        visible = true
        if (conPermiso()) abrir()
        else if (!pidiendo) { pidiendo = true; requestPermissions(arrayOf(Manifest.permission.CAMERA), 1) }
    }

    override fun onPause() {
        visible = false
        cerrar()
        super.onPause()
    }

    override fun onRequestPermissionsResult(codigo: Int, permisos: Array<out String>, r: IntArray) {
        pidiendo = false
        if (r.firstOrNull() == PackageManager.PERMISSION_GRANTED) { if (visible) abrir() }
        else salir("Sin permiso de cámara no se puede leer el QR. Puedes usar «Buscar PC» o «Escribir IP».")
    }

    private fun salir(m: String) {
        Toast.makeText(this, m, Toast.LENGTH_LONG).show()
        finish()
    }

    override fun onSurfaceTextureAvailable(s: SurfaceTexture, w: Int, h: Int) { if (visible && conPermiso()) abrir() }
    override fun onSurfaceTextureSizeChanged(s: SurfaceTexture, w: Int, h: Int) {}
    override fun onSurfaceTextureDestroyed(s: SurfaceTexture) = true
    override fun onSurfaceTextureUpdated(s: SurfaceTexture) {}

    @SuppressLint("MissingPermission")
    private fun abrir() {
        if (abriendo || !vista.isAvailable) return
        abriendo = true
        try {
            val cm = getSystemService(CameraManager::class.java)
            val id = cm.cameraIdList.firstOrNull { cm.getCameraCharacteristics(it).get(CameraCharacteristics.LENS_FACING) == CameraCharacteristics.LENS_FACING_BACK }
                ?: cm.cameraIdList.firstOrNull() ?: return salir("Este celular no tiene cámara.")
            val mapa = cm.getCameraCharacteristics(id).get(CameraCharacteristics.SCALER_STREAM_CONFIGURATION_MAP)!!
            val previa = mapa.getOutputSizes(SurfaceTexture::class.java).toSet()
            val comunes = mapa.getOutputSizes(ImageFormat.YUV_420_888).filter { it in previa }
            val tam = comunes.filter { it.width <= 1280 && it.height <= 960 }.maxByOrNull { it.width * it.height }
                ?: comunes.minBy { it.width * it.height }
            ajustar(tam)
            val h = HandlerThread("Mago-qr").also { it.start(); hilo = it }
            lector = ImageReader.newInstance(tam.width, tam.height, ImageFormat.YUV_420_888, 2).apply {
                setOnImageAvailableListener({ r -> r.acquireLatestImage()?.use { mirar(it) } }, Handler(h.looper))
            }
            // Las respuestas de la cámara llegan al hilo principal: solo él toca `camara` y `lector`.
            cm.openCamera(id, object : CameraDevice.StateCallback() {
                override fun onOpened(c: CameraDevice) { if (!visible || lector == null) c.close() else { camara = c; mostrar(c, tam) } }
                override fun onDisconnected(c: CameraDevice) { c.close() }
                override fun onError(c: CameraDevice, e: Int) { c.close(); if (visible) salir("La cámara no respondió (error $e).") }
            }, Handler(mainLooper))
        } catch (e: Exception) {
            Registro.error("QR", e)
            salir("No se pudo abrir la cámara.")
        }
    }

    /** La vista toma la proporción de la cámara (que está girada: su ancho es el alto de la pantalla) sin deformar. */
    private fun ajustar(t: Size) {
        val ancho = resources.displayMetrics.widthPixels
        vista.layoutParams = FrameLayout.LayoutParams(ancho, ancho * t.width / t.height, Gravity.CENTER)
    }

    @Suppress("DEPRECATION")
    private fun mostrar(c: CameraDevice, t: Size) {
        val textura = vista.surfaceTexture ?: return
        val imagenes = lector?.surface ?: return
        textura.setDefaultBufferSize(t.width, t.height)
        val pantalla = Surface(textura)
        try {
            c.createCaptureSession(listOf(pantalla, imagenes), object : CameraCaptureSession.StateCallback() {
                override fun onConfigured(s: CameraCaptureSession) {
                    if (camara !== c) return
                    try {
                        s.setRepeatingRequest(c.createCaptureRequest(CameraDevice.TEMPLATE_PREVIEW).apply {
                            addTarget(pantalla)
                            addTarget(imagenes)
                            set(CaptureRequest.CONTROL_AF_MODE, CaptureRequest.CONTROL_AF_MODE_CONTINUOUS_PICTURE)
                        }.build(), null, null)
                    } catch (e: Exception) {
                        Registro.error("QR", e)
                    }
                }
                override fun onConfigureFailed(s: CameraCaptureSession) { if (visible) salir("La cámara no se pudo preparar.") }
            }, Handler(mainLooper))
        } catch (e: Exception) {
            Registro.error("QR", e)
            salir("No se pudo usar la cámara.")
        }
    }

    /** Busca un QR en la imagen (solo la luminosidad; da igual cómo esté girada). */
    private fun mirar(img: Image) {
        if (listo) return
        val plano = img.planes[0]
        val datos = ByteArray(plano.rowStride * img.height)
        plano.buffer.let { it.get(datos, 0, minOf(it.remaining(), datos.size)) }
        val fuente = PlanarYUVLuminanceSource(datos, plano.rowStride, img.height, 0, 0, img.width, img.height, false)
        val texto = try { QRCodeReader().decode(BinaryBitmap(HybridBinarizer(fuente))).text } catch (_: ReaderException) { return }
        if (Invitacion.leer(texto) == null) {
            runOnUiThread { lbl.text = "Ese QR no es de El Mago. En el PC pulsa «Emparejar celular (QR)»." }
            return
        }
        listo = true
        runOnUiThread { setResult(RESULT_OK, Intent().putExtra(TEXTO, texto)); finish() }
    }

    private fun cerrar() {
        abriendo = false
        camara?.close(); camara = null
        // Se cierra en su propio hilo, para no soltarlo mientras se mira una imagen.
        val l = lector
        lector = null
        hilo?.let { h -> Handler(h.looper).post { l?.close() }; h.quitSafely() }
        hilo = null
    }

    companion object { const val TEXTO = "texto" }
}
