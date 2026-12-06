import org.jetbrains.kotlin.gradle.dsl.JvmTarget

plugins {
    alias(libs.plugins.android.application)
}

android {
    namespace = "com.davidsant7e.mago"
    compileSdk = 37

    defaultConfig {
        applicationId = "com.davidsant7e.mago"
        minSdk = 26
        targetSdk = 36
        versionCode = 3
        versionName = "0.3.0"
    }

    buildTypes {
        release {
            isMinifyEnabled = false
        }
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }
}

kotlin {
    compilerOptions {
        jvmTarget.set(JvmTarget.JVM_17)
    }
}

// Solo Android y Kotlin (red con sockets, JSON con org.json), más ZXing para leer el QR.
dependencies {
    implementation(libs.zxing.core)
    testImplementation(libs.junit)
}
